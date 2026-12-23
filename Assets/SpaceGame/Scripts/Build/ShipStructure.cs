using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace SpaceGame
{
    /// <summary>
    /// Builds the ship from its plan, saves it, and keeps everything that depends on the ship's size up to date.
    /// The front stays where it is and the rear moves back to make space for added rooms.
    /// </summary>
    [DefaultExecutionOrder(-90)]
    public class ShipStructure : MonoBehaviour
    {
        const int UndoSteps = 50;

        public ShipKit kit;
        public Material stripMaterial;
        [Tooltip("Everything behind the front cabin.")]
        public Transform rear;
        public Transform addedRooms;
        [Tooltip("In the order of RoomKind.")]
        public RoomView[] originalRooms;

        [Header("Adapts to the size of the ship")]
        public PlayerController player;
        public ShipFlight flight;
        public ChaseView chaseView;
        public Ufo ufo;
        public ReflectionProbe reflections;
        [Tooltip("The windows of the original ship, in ship space: first those of the cockpit, then the two in the rear cabin.")]
        public Vector3[] windows;

        readonly Dictionary<int, RoomView> views = new Dictionary<int, RoomView>();
        readonly List<string> history = new List<string>();
        ShipPlan plan;
        float lightLevel = 1f;

        public ShipPlan Plan => plan;
        /// <summary>Null in the airlock.</summary>
        public RoomData PlayerRoom => plan.RoomAt(transform.InverseTransformPoint(player.transform.position));
        public static string SavePath => Path.Combine(Application.persistentDataPath, "ship.json");

        void Awake()
        {
            plan = ShipPlan.Default();
            ShipPlan saved = Load();
            WithPlayer(() =>
            {
                if (saved == null) return;
                plan = saved;
                // Furniture may have changed size since it was saved.
                foreach (RoomData room in plan.rooms) Space(room).Tidy(new List<string>());
            });
        }

        void Start() => reflections.RenderProbe();

        /// <summary>Shows the original ship while editing the scene.</summary>
        public void Preview()
        {
            plan = ShipPlan.Default();
            Build();
        }

        public RoomSpace Space(RoomData room) => new RoomSpace(plan, room, kit);

        // ---------------------------------------------------------------- Changing

        /// <summary>Changes furniture or colours in some rooms. Can be undone.</summary>
        public void Decorate(Action change, params RoomData[] rooms)
        {
            Remember();
            change();
            foreach (RoomData room in rooms) Refresh(room);
            Physics.SyncTransforms();
            Save();
        }

        /// <returns>The names of furniture that no longer fits anywhere.</returns>
        public List<string> AddRoom(int column, int row, RoomPreset preset) =>
            Rebuild(() => plan.Add(column, row, preset));

        public List<string> RemoveRoom(RoomData room) => Rebuild(() => plan.Remove(room));

        public List<string> SetWall(RoomData room, Side side, WallKind kind) =>
            Rebuild(() => plan.SetWall(room, side, kind));

        List<string> Rebuild(Action change)
        {
            var removed = new List<string>();
            Remember();
            WithPlayer(() =>
            {
                Dictionary<int, string> before = plan.rooms.ToDictionary(room => room.id, Doors);
                change();
                foreach (RoomData room in plan.rooms)
                {
                    RoomSpace space = Space(room);
                    space.Tidy(removed);
                    // Leaves alone what the player has blocked in other rooms.
                    if (!before.TryGetValue(room.id, out string doors) || doors != Doors(room)) space.ClearTheWay(removed);
                }
            });
            reflections.RenderProbe();
            Save();
            return removed;
        }

        string Doors(RoomData room)
        {
            string doors = "";
            for (int i = 0; i < 4; i++) doors += plan.Neighbour(room, (Side)i) == null ? "-" : plan.Wall(room, (Side)i).ToString();
            return doors;
        }

        public bool Undo()
        {
            if (history.Count == 0) return false;
            string before = history[history.Count - 1];
            history.RemoveAt(history.Count - 1);
            WithPlayer(() => plan = JsonUtility.FromJson<ShipPlan>(before));
            reflections.RenderProbe();
            Save();
            return true;
        }

        void Remember()
        {
            history.Add(plan.ToJson());
            if (history.Count > UndoSteps) history.RemoveAt(0);
        }

        /// <summary>Rebuilds the ship, with the player staying in the same place in the same room if there is still space.</summary>
        void WithPlayer(Action change)
        {
            Vector3 place = transform.InverseTransformPoint(player.transform.position);
            RoomData room = PlayerRoom;
            int id = room != null ? room.id : -1;
            if (room != null) place -= plan.Origin(room);

            change();
            Build();
            if (id < 0) return; // in the airlock, which does not move

            room = plan.Get(id);
            if (room == null)
            {
                room = plan.Get(RoomKind.RearCabin);
                place = new Vector3(0f, 0.05f, -2.9f);
            }
            RoomSpace space = Space(room);
            if (room.kind != RoomKind.Cockpit && !space.CanStand(place)) place = space.FindStandingRoom(place);
            player.Teleport(transform.TransformPoint(plan.Origin(room) + place));
        }

        public void SetLightLevel(float level)
        {
            lightLevel = level;
            foreach (RoomData room in plan.rooms) views[room.id].Paint(room, kit, lightLevel);
        }

        /// <summary>The visible copy of a piece of furniture.</summary>
        public Fitting Find(RoomData room, FittingData data)
        {
            foreach (Fitting fitting in views[room.id].fittings.GetComponentsInChildren<Fitting>(true))
                if (fitting.Data == data) return fitting;
            return null;
        }

        // ---------------------------------------------------------------- Building

        void Build()
        {
            rear.localPosition = plan.Origin(plan.Get(RoomKind.RearCabin));
            Clear(addedRooms);
            views.Clear();
            foreach (RoomData room in plan.rooms)
            {
                RoomView view = room.kind == RoomKind.Added ? BuildRoom(room) : originalRooms[(int)room.kind];
                views[room.id] = view;
                view.ShowSeam(plan.Rows == 0 ? null : plan.Wall(room, room.kind == RoomKind.FrontCabin ? Side.Back : Side.Front));
                Refresh(room);
            }
            FitShip();
            Physics.SyncTransforms();
        }

        void Refresh(RoomData room)
        {
            RoomView view = views[room.id];
            view.Paint(room, kit, lightLevel);
            Clear(view.fittings);
            foreach (FittingData data in room.fittings) Instantiate(kit.Find(data.item), view.fittings).Show(data, kit);
        }

        static void Clear(Transform parent)
        {
            for (int i = parent.childCount - 1; i >= 0; i--)
            {
                GameObject child = parent.GetChild(i).gameObject;
                child.transform.SetParent(null); // Destroy only happens at the end of the frame
                child.SetActive(false);
                Destroy(child);
            }
        }

        RoomView BuildRoom(RoomData room)
        {
            Transform root = Child(addedRooms, room.name);
            root.localPosition = plan.Origin(room);

            Part(kit.shell, root, Vector3.zero, 0f).GetComponentInChildren<TetherSpot>().label = room.name;
            Part(kit.sides[(int)plan.Wall(room, Side.Right)], root, Vector3.zero, 0f);
            Part(kit.sides[(int)plan.Wall(room, Side.Left)], root, Vector3.zero, 180f);
            BuildEnd(room, root, Side.Front, 0f);
            BuildEnd(room, root, Side.Back, 180f);
            if (plan.Wall(room, Side.Right) == WallKind.Door)
                Part(kit.door, root, Vector3.right * (ShipPlan.RoomWidth * 0.5f), 90f);

            var surfaces = new List<Renderer>();
            var strips = new List<Renderer>();
            foreach (MeshRenderer part in root.GetComponentsInChildren<MeshRenderer>())
                (part.sharedMaterial == stripMaterial ? strips : surfaces).Add(part);

            var view = root.gameObject.AddComponent<RoomView>();
            view.surfaces = surfaces.ToArray();
            view.strips = strips.ToArray();
            view.lights = root.GetComponentsInChildren<Light>();
            view.fittings = Child(root, "Furniture");
            view.seam = new GameObject[0];
            return view;
        }

        void BuildEnd(RoomData room, Transform root, Side side, float turn)
        {
            RoomData next = plan.Neighbour(room, side);
            WallKind kind = plan.Wall(room, side);
            Part((next == null ? kit.ends : kit.partitions)[(int)kind], root, Vector3.zero, turn);
            // Of two rooms behind each other, the rear one has the door.
            if (kind == WallKind.Door && (side == Side.Front || next.kind != RoomKind.Added))
                Part(kit.door, root, Vector3.forward * ((side == Side.Front ? 0.5f : -0.5f) * ShipPlan.RoomLength), 0f);
        }

        static GameObject Part(GameObject original, Transform parent, Vector3 position, float turn)
        {
            GameObject copy = Instantiate(original, parent);
            copy.transform.localPosition = position;
            copy.transform.localRotation = Quaternion.Euler(0f, turn, 0f);
            return copy;
        }

        static Transform Child(Transform parent, string name)
        {
            Transform child = new GameObject(name).transform;
            child.SetParent(parent, false);
            return child;
        }

        // ---------------------------------------------------------------- What depends on the size

        void FitShip()
        {
            float length = plan.AddedLength;
            var spans = new List<HullSpan> { new HullSpan { tail = flight.tail - length, nose = flight.nose } };
            int widest = 0;
            for (int column = -ShipPlan.MaxColumn; column <= ShipPlan.MaxColumn; column++)
            {
                List<RoomData> rooms = plan.rooms.FindAll(room => room.kind == RoomKind.Added && room.column == column);
                if (column == 0 || rooms.Count == 0) continue;
                widest = Mathf.Max(widest, Mathf.Abs(column));
                var span = new HullSpan { x = column * ShipPlan.RoomWidth, tail = float.MaxValue, nose = float.MinValue };
                foreach (RoomData room in rooms)
                {
                    span.tail = Mathf.Min(span.tail, plan.Origin(room).z);
                    span.nose = Mathf.Max(span.nose, plan.Origin(room).z);
                }
                spans.Add(span);
            }
            float width = widest * ShipPlan.RoomWidth;
            flight.Fit(spans.ToArray(), width, length);
            chaseView.Fit(width, length);
            ufo.windows = FindWindows();

            reflections.center = new Vector3(0f, 0f, -length * 0.5f);
            reflections.size = new Vector3(4.6f + 2f * width, 3f, 15.5f + length);
        }

        /// <summary>The windows on both sides with a clear view, for things that want to be seen.</summary>
        Vector3[] FindWindows()
        {
            var found = new List<Vector3>();
            int rows = plan.Rows;
            for (int i = 0; i < windows.Length; i++)
            {
                bool cabin = i >= windows.Length - 2;
                if (!cabin) found.Add(windows[i]);
                else if (plan.At(windows[i].x < 0f ? -1 : 1, rows - 1) == null) found.Add(windows[i] + Vector3.back * plan.AddedLength);
            }
            foreach (RoomData room in plan.rooms)
            {
                if (room.kind != RoomKind.Added) continue;
                foreach (Side side in new[] { Side.Left, Side.Right })
                {
                    int outward = side == Side.Left ? -1 : 1;
                    if (plan.Wall(room, side) != WallKind.Window || room.column * outward < 0) continue;
                    bool blocked = plan.rooms.Exists(other => other.kind == RoomKind.Added &&
                        Mathf.Abs(other.row - room.row) <= 1 && other.column * outward > room.column * outward);
                    if (!blocked) found.Add(plan.Origin(room) + new Vector3(outward * 2.17f, 1.36f, 0f));
                }
            }
            return found.ToArray();
        }

        // ---------------------------------------------------------------- Saving

        ShipPlan Load()
        {
            try
            {
                if (!File.Exists(SavePath)) return null;
                ShipPlan saved = ShipPlan.FromJson(File.ReadAllText(SavePath), kit);
                if (saved != null) return saved;
                Debug.LogWarning($"{SavePath} is damaged, so the ship starts as new. The file is kept as ship.damaged.json.");
                File.Copy(SavePath, Path.ChangeExtension(SavePath, ".damaged.json"), true);
            }
            catch (Exception error) when (error is IOException || error is UnauthorizedAccessException)
            {
                Debug.LogWarning($"The saved ship could not be read: {error.Message}");
            }
            return null;
        }

        void Save()
        {
            try
            {
                // Write a new file first, so a crash halfway never damages the old one.
                string fresh = SavePath + ".new";
                File.WriteAllText(fresh, plan.ToJson());
                File.Copy(fresh, SavePath, true);
                File.Delete(fresh);
            }
            catch (Exception error) when (error is IOException || error is UnauthorizedAccessException)
            {
                Debug.LogWarning($"The ship could not be saved: {error.Message}");
            }
        }
    }
}

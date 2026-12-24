using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace SpaceGame
{
    /// <summary>
    /// Builds the ship from its plan, saves it, and keeps everything that depends on its parts up to date.
    /// The cockpit is always there. Rooms, engines and so on are copied from the kit, and the airlock is moved to its place.
    /// </summary>
    [DefaultExecutionOrder(-90)]
    public class ShipStructure : MonoBehaviour
    {
        const int UndoSteps = 50;
        const float HalfWidth = ShipPlan.RoomWidth * 0.5f, HalfLength = ShipPlan.RoomLength * 0.5f;

        public ShipKit kit;
        public Material stripMaterial;
        [Tooltip("Everything that is built onto the cockpit.")]
        public Transform parts;
        public RoomView cockpit;
        [Tooltip("The whole module. Its door is at the origin and its hatch on the left.")]
        public Transform airlock;

        [Header("Adapts to the parts of the ship")]
        public PlayerController player;
        public ShipFlight flight;
        public ShipEffects effects;
        public ChaseView chaseView;
        public ShipyardView yardView;
        public Ufo ufo;
        public ReflectionProbe reflections;
        [Tooltip("The windows of the cockpit, in ship space.")]
        public Vector3[] windows;

        readonly Dictionary<int, RoomView> views = new Dictionary<int, RoomView>();
        readonly List<string> history = new List<string>();
        ShipPlan plan;

        public ShipPlan Plan => plan;
        public RoomData PlayerRoom => plan.RoomAt(transform.InverseTransformPoint(player.transform.position));
        /// <summary>The saved ship was from before it was made of parts.</summary>
        public bool Converted { get; private set; }
        /// <summary>0 to 1, from the light switch.</summary>
        public float LightLevel { get; private set; } = 1f;
        public static string SavePath => Path.Combine(Application.persistentDataPath, "ship.json");

        void Awake()
        {
            plan = ShipPlan.New();
            ShipPlan saved = Load();
            WithPlayer(() =>
            {
                if (saved == null) return;
                plan = saved;
                foreach (RoomData room in Rooms)
                {
                    RoomSpace space = Space(room);
                    space.Tidy(new List<string>()); // furniture may have changed size since it was saved
                    if (Converted) space.ClearTheWay(new List<string>()); // and so have the rooms
                }
            });
        }

        void Start() => reflections.RenderProbe();

        /// <summary>Shows a new ship while editing the scene.</summary>
        public void Preview()
        {
            plan = ShipPlan.New();
            Build();
        }

        public RoomSpace Space(RoomData room) => new RoomSpace(plan, room, kit);

        IEnumerable<RoomData> Rooms => plan.rooms.Where(room => room.IsRoom);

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

        // These return what the player should know about the change, or null.

        public string Add(ShipPart part, int column, int row) => Rebuild(() => plan.Add(part.kind, column, row, part.preset));

        public string Remove(RoomData room) => Rebuild(() => plan.Remove(room));

        public string SetWall(RoomData room, Side side, WallKind kind) => Rebuild(() => plan.SetWall(room, side, kind));

        public string SetFloor(RoomData room, bool glass) => Rebuild(() => room.glassFloor = glass);

        public string SetCeiling(RoomData room, bool glass) => Rebuild(() => room.skylight = glass);

        public string SetGear(RoomData room, bool gear) => Rebuild(() => room.gear = gear);

        /// <summary>Starts over with another ship. This can be undone too.</summary>
        public string Replace(ShipPlan other) => Rebuild(() =>
        {
            foreach (RoomData room in other.rooms) room.id += plan.nextId; // none of the old numbers
            other.nextId += plan.nextId;
            plan = other;
        });

        string Rebuild(Action change)
        {
            Dictionary<int, string> before = plan.rooms.ToDictionary(room => room.id, Doors);
            var removed = new List<string>();
            Remember();
            string problem = WithPlayer(() =>
            {
                change();
                foreach (RoomData room in Rooms)
                {
                    RoomSpace space = Space(room);
                    space.Tidy(removed);
                    // Leaves alone what the player has blocked in other rooms.
                    if (!before.TryGetValue(room.id, out string doors) || doors != Doors(room)) space.ClearTheWay(removed);
                }
            });
            if (problem != null) history.RemoveAt(history.Count - 1);
            else Changed();
            return problem ?? (removed.Count > 0 ? $"No space left for: {string.Join(", ", removed).ToLower()}. Undo with Z." : null);
        }

        string Doors(RoomData room)
        {
            string doors = "";
            for (int i = 0; i < 4; i++) doors += plan.Neighbour(room, (Side)i) == null ? "-" : plan.Wall(room, (Side)i).ToString();
            return doors;
        }

        public string Undo()
        {
            if (history.Count == 0) return "Nothing to undo";
            string before = history[history.Count - 1];
            string problem = WithPlayer(() => plan = JsonUtility.FromJson<ShipPlan>(before));
            if (problem != null) return problem;
            history.RemoveAt(history.Count - 1);
            Changed();
            return null;
        }

        void Remember()
        {
            history.Add(plan.ToJson());
            if (history.Count > UndoSteps) history.RemoveAt(0);
        }

        void Changed()
        {
            reflections.RenderProbe();
            Save();
        }

        /// <summary>
        /// Rebuilds the ship, with the player staying in the same place in the same room if there is still space.
        /// Returns why it can't be done, or null.
        /// </summary>
        string WithPlayer(Action change)
        {
            if (flight.docking.Active) return "The ship is docked. Leave the station to change it.";
            Vector3 place = transform.InverseTransformPoint(player.transform.position);
            RoomData room = PlayerRoom;
            if (room != null) place -= plan.Origin(room);
            string before = plan.ToJson();

            change();
            if (flight.gear.Landed && !plan.HasGear)
            {
                plan = JsonUtility.FromJson<ShipPlan>(before);
                return "The ship is standing on its landing gear. Take off first.";
            }
            Build();

            if (room != null) room = room.kind == RoomKind.Cockpit ? plan.Cockpit : plan.Get(room.id);
            if (room == null || !room.IsRoom && room.kind != RoomKind.Airlock)
            {
                room = plan.Cockpit;
                place = new Vector3(0f, 0.05f, 2.75f);
            }
            if (room.IsRoom)
            {
                RoomSpace space = Space(room);
                if (!space.CanStand(place)) place = space.FindStandingRoom(place);
            }
            player.Teleport(transform.TransformPoint(plan.Origin(room) + place));
            return null;
        }

        public void SetLightLevel(float level)
        {
            LightLevel = level;
            foreach (RoomData room in Rooms) views[room.id].Paint(room, kit, level);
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
            Clear(parts);
            views.Clear();
            var engines = new List<ShipEngine>();
            foreach (RoomData room in plan.rooms)
            {
                if (room.IsRoom)
                {
                    views[room.id] = room.kind == RoomKind.Cockpit ? cockpit : BuildRoom(room);
                    Refresh(room);
                }
                else if (room.kind == RoomKind.Engine)
                {
                    engines.Add(BuildEngine(room));
                }
                else if (room.kind == RoomKind.Wing)
                {
                    GameObject wing = plan.Mount(room) == Side.Left ? kit.rightWing : kit.leftWing;
                    Part(wing, parts, plan.Origin(room), 0f).GetComponentInChildren<TetherSpot>().label = "Wing";
                }
            }
            cockpit.ShowBack(plan.Wall(plan.Cockpit, Side.Back));
            PlaceAirlock();
            BuildGear();
            effects.engines = engines.ToArray();
            FitShip(engines.Count);
            Physics.SyncTransforms();
        }

        void Refresh(RoomData room)
        {
            RoomView view = views[room.id];
            view.Paint(room, kit, LightLevel);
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
            Transform root = Child(parts, room.name);
            root.localPosition = plan.Origin(room);

            Part(kit.floors[room.glassFloor ? 1 : 0], root, Vector3.zero, 0f);
            Part(kit.ceilings[room.skylight ? 1 : 0], root, Vector3.zero, 0f).GetComponentInChildren<TetherSpot>().label = room.name;
            Part(kit.sides[(int)plan.Wall(room, Side.Right)], root, Vector3.zero, 0f);
            Part(kit.sides[(int)plan.Wall(room, Side.Left)], root, Vector3.zero, 180f);
            BuildEnd(room, root, Side.Front, 0f);
            BuildEnd(room, root, Side.Back, 180f);
            // Of two rooms beside each other the left one has the door, of two behind each other the rear one.
            if (HasDoor(room, Side.Right)) Part(kit.door, root, Vector3.right * HalfWidth, 90f);
            if (HasDoor(room, Side.Front)) Part(kit.door, root, Vector3.forward * HalfLength, 0f);

            var surfaces = new List<Renderer>();
            var strips = new List<Renderer>();
            foreach (MeshRenderer part in root.GetComponentsInChildren<MeshRenderer>())
                (part.sharedMaterial == stripMaterial ? strips : surfaces).Add(part);

            var view = root.gameObject.AddComponent<RoomView>();
            view.surfaces = surfaces.ToArray();
            view.strips = strips.ToArray();
            view.lights = root.GetComponentsInChildren<Light>();
            view.fittings = Child(root, "Furniture");
            return view;
        }

        void BuildEnd(RoomData room, Transform root, Side side, float turn) =>
            Part((plan.Neighbour(room, side) == null ? kit.ends : kit.partitions)[(int)plan.Wall(room, side)], root, Vector3.zero, turn);

        /// <summary>The airlock brings its own.</summary>
        bool HasDoor(RoomData room, Side side) =>
            plan.Wall(room, side) == WallKind.Door && plan.Neighbour(room, side).kind != RoomKind.Airlock;

        ShipEngine BuildEngine(RoomData room)
        {
            Transform root = Part(kit.engine.gameObject, parts, plan.Origin(room), 0f).transform;
            if (IsRoom(Side.Front)) Part(kit.engineMountFront, root, Vector3.zero, 0f);
            if (IsRoom(Side.Right)) Part(kit.engineMountSide, root, Vector3.zero, 0f);
            if (IsRoom(Side.Left)) Part(kit.engineMountSide, root, Vector3.zero, 180f);
            return root.GetComponent<ShipEngine>();

            bool IsRoom(Side side)
            {
                RoomData next = plan.Beside(room, side);
                return next != null && next.IsRoom;
            }
        }

        void PlaceAirlock()
        {
            RoomData room = plan.Airlock;
            airlock.gameObject.SetActive(room != null);
            if (room == null) return;
            float side = plan.Mount(room) == Side.Right ? 1f : -1f; // where the ship is
            airlock.localPosition = plan.Origin(room) + Vector3.right * (side * HalfWidth);
            airlock.localRotation = Quaternion.Euler(0f, side > 0f ? 0f : 180f, 0f);
        }

        /// <summary>Two legs under each room with landing gear, and one under the nose.</summary>
        void BuildGear()
        {
            var places = new List<Vector3>();
            foreach (RoomData room in Rooms)
            {
                if (!room.gear) continue;
                if (places.Count == 0) places.Add(new Vector3(0f, -0.5f, 4.7f));
                Vector3 place = room.kind == RoomKind.Cockpit ? new Vector3(1.2f, -0.55f, 2.7f) : new Vector3(1.55f, -0.6f, 0f);
                foreach (float side in new[] { -1f, 1f }) places.Add(plan.Origin(room) + new Vector3(place.x * side, place.y, place.z));
            }

            LandingGear gear = flight.gear;
            gear.legs = places.ConvertAll(place =>
            {
                Part(kit.gearHousing, parts, place, 0f);
                return Part(kit.leg.gameObject, parts, place, 0f).GetComponent<LandingLeg>();
            }).ToArray();
            if (places.Count > 0) gear.bellyLamp.localPosition = new Vector3(0f, -0.8f, places[places.Count - 1].z);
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

        void FitShip(int engines)
        {
            // Seen from above
            Rect outline = Rect.MinMaxRect(-HalfWidth, ShipPlan.CockpitRear, HalfWidth, 7.5f);
            var spans = new List<HullSpan>();
            foreach (IGrouping<int, RoomData> column in plan.rooms.GroupBy(room => room.column))
            {
                var span = new HullSpan { x = column.Key * ShipPlan.RoomWidth, tail = float.MaxValue, nose = float.MinValue };
                foreach (RoomData room in column)
                {
                    Vector3 middle = plan.Origin(room);
                    if (room.kind == RoomKind.Cockpit) middle.z = flight.cockpit;
                    span.tail = Mathf.Min(span.tail, middle.z);
                    span.nose = Mathf.Max(span.nose, middle.z);
                    if (room.kind == RoomKind.Cockpit) continue;
                    outline.min = Vector2.Min(outline.min, new Vector2(middle.x - HalfWidth, middle.z - HalfLength));
                    outline.max = Vector2.Max(outline.max, new Vector2(middle.x + HalfWidth, middle.z + HalfLength));
                }
                spans.Add(span);
            }

            flight.Fit(spans.ToArray(), outline, engines, plan.Power);
            flight.gear.Fit(outline, airlock.gameObject.activeSelf ? airlock : null);
            chaseView.Fit(outline);
            yardView.Fit(outline);
            ufo.windows = FindWindows();

            reflections.center = new Vector3(outline.center.x, 0f, outline.center.y);
            reflections.size = new Vector3(outline.width, 3f, outline.height);
        }

        /// <summary>The windows on both sides with a clear view, for things that want to be seen.</summary>
        Vector3[] FindWindows()
        {
            var found = new List<Vector3>(windows);
            foreach (RoomData room in Rooms)
            {
                if (room.kind == RoomKind.Cockpit) continue;
                foreach (Side side in new[] { Side.Left, Side.Right })
                {
                    int outward = side == Side.Left ? -1 : 1;
                    WallKind wall = plan.Wall(room, side);
                    if (wall != WallKind.Window && wall != WallKind.Panorama || room.column * outward < 0) continue;
                    bool blocked = plan.rooms.Exists(other =>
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
                ShipPlan saved = ShipPlan.FromJson(File.ReadAllText(SavePath), kit, out bool converted);
                Converted = converted;
                if (converted) File.Copy(SavePath, Path.ChangeExtension(SavePath, ".old.json"), true);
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

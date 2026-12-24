using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace SpaceGame
{
    /// <summary>
    /// Lets the player change the room they are looking at: furniture, colours and walls.
    /// The ship itself is built on the <see cref="DeckPlan"/>, which opens from here.
    /// </summary>
    [DefaultExecutionOrder(10)] // after the player has moved
    public class BuildMode : MonoBehaviour
    {
        const float Grid = 0.1f, TurnStep = 45f, WallReach = 0.9f;

        public PlayerController player;
        public ShipStructure structure;
        public DeckPlan deckPlan;
        public Airlock airlock;
        public Hud hud;
        public AudioSource sound;

        /// <summary>What the player is looking at. Everything is relative to the room.</summary>
        struct Target
        {
            public RoomData room;
            public RoomSpace space;
            public Vector3 eye, direction;
            public Surface surface;
            public Vector3 point;
            public FittingData item;
            public Vector3 itemPoint; // at the height of the item's top
        }

        static readonly List<Vector2> Nudges = MakeNudges();

        // In hand: a new item, or one that is being moved
        Fitting held;
        FittingData source;
        RoomData sourceRoom;
        List<FittingData> load;
        float turn;
        bool turnedByHand;
        int color;

        int catalogueIndex;
        Transform ghost;
        FittingData ghostOf;
        Fitting ghostType;
        bool ghostBlocked;

        public bool Active { get; private set; }
        /// <summary>What can be done with what the player looks at.</summary>
        public string Prompt { get; private set; } = "";
        /// <summary>The furniture to choose from.</summary>
        public string Catalogue { get; private set; } = "";

        ShipKit Kit => structure.kit;

        void Start()
        {
            if (structure.Converted) hud.ShowMessage("Your ship is made of parts now. Press B to change it. N there starts a new one from just the cockpit.", 12f);
            else if (structure.Plan.rooms.Count == 1) hud.ShowMessage("All you have is a cockpit. Press B to build the rest of the ship.", 12f);
        }

        void Update()
        {
            if (GameSession.Paused || Time.deltaTime <= 0f) return;
            if (!player.ControlEnabled || !airlock.Idle)
            {
                if (Active) SetActive(false);
                return;
            }
            if (GameInput.BuildPressed) SetActive(!Active);
            if (!Active) return;

            if (deckPlan.IsOpen)
            {
                deckPlan.Tick();
                player.Busy = deckPlan.IsOpen;
            }
            else if (GameInput.DeckPlanPressed)
            {
                EmptyHand();
                OpenDeckPlan();
            }
            else
            {
                Work();
            }
        }

        void OpenDeckPlan()
        {
            deckPlan.Open();
            player.Busy = true;
        }

        void SetActive(bool active)
        {
            Active = active;
            EmptyHand();
            deckPlan.Close();
            player.Busy = false;
            if (!active) return;
            // There is nothing to furnish in the cockpit.
            if (structure.PlayerRoom?.kind == RoomKind.Cockpit) OpenDeckPlan();
            else hud.ShowMessage("Scroll to choose furniture. Tab opens the deck plan to build the ship.", 6f);
        }

        void Work()
        {
            ChooseFromCatalogue();
            if (GameInput.UndoPressed)
            {
                EmptyHand();
                Tell(structure.Undo());
            }

            RoomData here = structure.PlayerRoom;
            if (here == null || !here.IsRoom)
            {
                HideGhost();
                Prompt = "Step into a room to build";
            }
            else if (held != null)
            {
                WorkWithItem(Look(here));
            }
            else
            {
                WorkEmptyHanded(Look(here));
            }
        }

        Vector3 ShipPosition(Vector3 world) => structure.transform.InverseTransformPoint(world);

        // ---------------------------------------------------------------- Looking

        /// <summary>Follows the line of sight, also into the next rooms where there is no wall between them.</summary>
        Target Look(RoomData room)
        {
            ShipPlan plan = structure.Plan;
            Vector3 eye = ShipPosition(player.head.position);
            Vector3 direction = ShipPosition(structure.transform.position + player.head.forward);
            var target = new Target { direction = direction };
            for (int i = 0; ; i++)
            {
                target.room = room;
                target.space = structure.Space(room);
                target.eye = eye - plan.Origin(room);
                target.surface = target.space.Look(target.eye, direction, out target.point);
                target.item = target.space.Find(target.eye, direction, IsCounted, out float distance, out float top);
                if (target.item != null)
                {
                    target.itemPoint = target.eye + direction * distance;
                    target.itemPoint.y = top;
                    return target;
                }
                if (i == 3 || target.surface > Surface.LeftWall) return target;

                var side = (Side)target.surface;
                RoomData next = plan.Neighbour(room, side);
                if (next == null || !next.IsRoom || plan.Wall(room, side) != WallKind.Open || !RoomSpace.ThroughOpening(side, target.point)) return target;
                if (!structure.Space(next).CanSee(eye - plan.Origin(next), direction)) return target;
                room = next;
            }
        }

        /// <summary>What is being moved is not in its own way.</summary>
        bool IsCounted(FittingData item) => item != source && (load == null || !load.Contains(item));

        // ---------------------------------------------------------------- With empty hands

        void WorkEmptyHanded(Target target)
        {
            if (target.item != null) WorkOnFurniture(target);
            else WorkOnRoom(target);
        }

        void WorkOnFurniture(Target target)
        {
            RoomData room = target.room;
            FittingData item = target.item;
            Fitting type = Kit.Find(item.item);
            ShowGhost(type, room, item.position, item.turn, false, item);
            Prompt = type.label + (type.mount == Mount.Wall
                ? "\n[Click] move    [C] colour    [X] remove"
                : "\n[Click] move    [R] turn    [C] colour    [X] remove");

            if (GameInput.PlacePressed)
            {
                source = item;
                sourceRoom = room;
                load = target.space.OnTopOf(item);
                held = type;
                turn = item.turn;
                turnedByHand = true;
                color = item.color;
                ShowOriginals(false);
                HideGhost(); // it now has to show what stands on it too
                ShowGhost(type, room, item.position, item.turn, false, item);
                sound.Play();
            }
            else if (GameInput.TurnPressed && type.mount != Mount.Wall)
            {
                Turn(target, type);
            }
            else if (GameInput.PaintPressed)
            {
                Decorate(() => item.color = (item.color + 1) % Kit.itemColors.Length, room);
            }
            else if (GameInput.RemovePressed)
            {
                Remove(room, item);
            }
        }

        void Turn(Target target, Fitting type)
        {
            FittingData item = target.item;
            List<FittingData> onTop = target.space.OnTopOf(item);
            for (float step = TurnStep; step < 360f; step += TurnStep)
            {
                float next = Mathf.Repeat(item.turn + step, 360f);
                Vector3 position = target.space.Clamp(type, item.position, next);
                if (!target.space.Fits(type, position, next, item, onTop) || IsOnPlayer(target.room, type, position, next)) continue;
                Decorate(() => target.space.Move(item, position, next), target.room);
                return;
            }
            hud.ShowMessage("There is no room to turn it", 2f);
        }

        void Remove(RoomData room, FittingData item)
        {
            HideGhost();
            Decorate(() =>
            {
                room.fittings.Remove(item);
                structure.Space(room).Settle();
            }, room);
        }

        void WorkOnRoom(Target target)
        {
            HideGhost();
            RoomData room = target.room;
            bool cockpit = room.kind == RoomKind.Cockpit;
            switch (target.surface)
            {
                case Surface.Floor:
                    Prompt = $"Floor: {Kit.floorStyles[room.floorStyle].name}\n[C] colour";
                    if (GameInput.PaintPressed) Decorate(() => room.floorStyle = (room.floorStyle + 1) % Kit.floorStyles.Length, room);
                    if (cockpit) break;
                    Prompt += room.glassFloor ? "    [Click] close the floor" : "    [Click] make a glass floor";
                    if (GameInput.PlacePressed) Tell(structure.SetFloor(room, !room.glassFloor));
                    break;
                case Surface.Ceiling:
                    Prompt = $"Lights: {Kit.lightStyles[room.lightStyle].name}\n[C] colour";
                    if (GameInput.PaintPressed) Decorate(() => room.lightStyle = (room.lightStyle + 1) % Kit.lightStyles.Length, room);
                    if (cockpit) break;
                    Prompt += room.skylight ? "    [Click] close the ceiling" : "    [Click] make a skylight";
                    if (GameInput.PlacePressed) Tell(structure.SetCeiling(room, !room.skylight));
                    break;
                default:
                    WorkOnWall(room, (Side)target.surface);
                    if (GameInput.PaintPressed) Decorate(() => room.wallStyle = (room.wallStyle + 1) % Kit.wallStyles.Length, room);
                    break;
            }
        }

        void WorkOnWall(RoomData room, Side side)
        {
            Prompt = $"Walls: {Kit.wallStyles[room.wallStyle].name}\n[C] colour";
            WallKind[] options = structure.Plan.WallOptions(room, side);
            if (options == null) return;
            WallKind next = options[(Array.IndexOf(options, structure.Plan.Wall(room, side)) + 1) % options.Length];
            Prompt += next switch
            {
                WallKind.Door => "    [Click] make a door",
                WallKind.Open => "    [Click] make an open passage",
                WallKind.Window => "    [Click] make a window",
                WallKind.Panorama => "    [Click] make a big window",
                _ => "    [Click] close the wall"
            };
            if (!GameInput.PlacePressed) return;
            Tell(structure.SetWall(room, side, next));
        }

        /// <param name="message">What the ship says about a change, or null.</param>
        void Tell(string message)
        {
            if (message != null) hud.ShowMessage(message, 5f);
            sound.Play();
        }

        // ---------------------------------------------------------------- With something in hand

        void ChooseFromCatalogue()
        {
            int items = GameInput.NextItem, groups = GameInput.NextGroup;
            Fitting[] all = Kit.fittings;
            if (items != 0 || groups != 0)
            {
                // The first turn of the wheel picks up what was chosen last.
                bool started = held != null && source == null;
                if (groups != 0) catalogueIndex = GroupStart(catalogueIndex, groups);
                else if (started) catalogueIndex = (catalogueIndex + items + all.Length) % all.Length;
                EmptyHand();
                held = all[catalogueIndex];
                turnedByHand = false;
            }
            Catalogue = Describe(all);
        }

        int GroupStart(int index, int step)
        {
            Fitting[] all = Kit.fittings;
            string group = all[index].category;
            while (all[index].category == group) index = (index + step + all.Length) % all.Length;
            group = all[index].category;
            while (index > 0 && all[index - 1].category == group) index--;
            return index;
        }

        string Describe(Fitting[] all)
        {
            var groups = new StringBuilder();
            var items = new StringBuilder();
            string current = all[catalogueIndex].category, last = null;
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i].category != last)
                {
                    last = all[i].category;
                    Add(groups, last.ToUpper(), last == current);
                }
                if (last == current) Add(items, all[i].label, held == all[i]);
            }
            return $"<size=18>{groups}</size>\n{items}";

            void Add(StringBuilder text, string word, bool selected)
            {
                if (text.Length > 0) text.Append("     ");
                text.Append(selected ? $"<color=#ffb060>{word}</color>" : word);
            }
        }

        void WorkWithItem(Target target)
        {
            if (GameInput.TurnPressed && held.mount != Mount.Wall)
            {
                turn = Mathf.Repeat(Mathf.Round(turn / TurnStep + 1f) * TurnStep, 360f);
                turnedByHand = true;
            }
            if (GameInput.PaintPressed) color = (color + 1) % Kit.itemColors.Length;

            bool fits = FindPlace(target, out Vector3 position);
            ShowGhost(held, target.room, position, turn, !fits, source);
            string turning = held.mount == Mount.Wall ? "" : "    [R] turn";
            Prompt = $"{held.label}: {Kit.itemColors[color].name}\n" +
                     (fits ? "[Click] place" : target.room.kind == RoomKind.Cockpit ? "There is no space in the cockpit" : "Does not fit here") +
                     turning + (source == null ? "    [C] colour    [Right click] cancel" : "    [C] colour    [X] remove    [Right click] put back");

            if (GameInput.CancelPressed)
            {
                EmptyHand();
            }
            else if (GameInput.RemovePressed)
            {
                FittingData item = source;
                RoomData room = sourceRoom;
                EmptyHand();
                if (item != null) Remove(room, item);
            }
            else if (GameInput.PlacePressed && fits)
            {
                Place(target.room, position);
            }
        }

        /// <summary>Where the item in hand goes. Looks around a little if it does not fit exactly there.</summary>
        bool FindPlace(Target target, out Vector3 position)
        {
            RoomSpace space = target.space;
            Side wall = Side.Back;
            Vector3 point = target.point;
            if (held.mount == Mount.Wall)
            {
                if (target.surface > Surface.LeftWall)
                {
                    // Looking at the floor or the ceiling: use the wall behind it.
                    float height = point.y;
                    var level = new Vector3(target.direction.x, 0f, target.direction.z);
                    if (level.sqrMagnitude < 0.0001f) level = player.transform.forward;
                    target.surface = space.Look(target.eye, level.normalized, out point);
                    point.y = height;
                }
                wall = (Side)target.surface;
                turn = RoomSpace.TurnFrom(wall);
            }
            else
            {
                point.y = 0f;
                if (target.item != null)
                {
                    point = target.itemPoint + new Vector3(target.direction.x, 0f, target.direction.z) * 0.1f;
                    if (!held.small || Kit.Find(target.item.item).mount != Mount.Floor) point.y = 0f;
                }
                if (!turnedByHand)
                {
                    Side nearest = space.NearestWall(point, out float distance);
                    if (distance < WallReach) turn = RoomSpace.TurnFrom(nearest);
                }
            }

            point.x = Mathf.Round(point.x / Grid) * Grid;
            if (held.mount == Mount.Wall) point.y = Mathf.Round(point.y / Grid) * Grid;
            point.z = Mathf.Round(point.z / Grid) * Grid;
            foreach (Vector2 nudge in Nudges)
            {
                Vector3 offset = held.mount != Mount.Wall ? new Vector3(nudge.x, 0f, nudge.y)
                    : wall == Side.Front || wall == Side.Back ? new Vector3(nudge.x, nudge.y, 0f) : new Vector3(0f, nudge.y, nudge.x);
                position = space.Clamp(held, point + offset, turn, wall);
                if (space.Fits(held, position, turn, source, load) && !IsOnPlayer(target.room, held, position, turn)) return true;
                if (point.y > 0f && held.mount != Mount.Wall) break; // on top of something: exactly there or not at all
            }
            position = space.Clamp(held, point, turn, wall);
            return false;
        }

        static List<Vector2> MakeNudges()
        {
            var nudges = new List<Vector2>();
            for (int x = -3; x <= 3; x++)
                for (int y = -3; y <= 3; y++)
                    if (x * x + y * y <= 9) nudges.Add(new Vector2(x, y) * Grid);
            nudges.Sort((a, b) => a.sqrMagnitude.CompareTo(b.sqrMagnitude));
            return nudges;
        }

        bool IsOnPlayer(RoomData room, Fitting type, Vector3 position, float turn) =>
            RoomSpace.IsInTheWay(type, position, turn, ShipPosition(player.transform.position) - structure.Plan.Origin(room));

        void Place(RoomData room, Vector3 position)
        {
            if (source == null)
            {
                var item = new FittingData { item = held.id, position = position, turn = turn, color = color };
                Decorate(() => room.fittings.Add(item), room);
                return; // keeps another one in hand
            }

            FittingData moved = source;
            RoomData from = sourceRoom;
            List<FittingData> along = load;
            float newTurn = turn;
            int newColor = color;
            EmptyHand();
            Decorate(() =>
            {
                foreach (FittingData item in along)
                {
                    RoomSpace.Carry(item, moved, position, newTurn);
                    from.fittings.Remove(item);
                    room.fittings.Add(item);
                }
                from.fittings.Remove(moved);
                room.fittings.Add(moved);
                moved.position = position;
                moved.turn = newTurn;
                moved.color = newColor;
            }, from, room);
        }

        void EmptyHand()
        {
            if (source != null) ShowOriginals(true);
            held = null;
            source = null;
            sourceRoom = null;
            load = null;
            HideGhost();
        }

        void ShowOriginals(bool visible)
        {
            structure.Find(sourceRoom, source).gameObject.SetActive(visible);
            foreach (FittingData item in load) structure.Find(sourceRoom, item).gameObject.SetActive(visible);
        }

        void Decorate(Action change, params RoomData[] rooms)
        {
            structure.Decorate(change, rooms);
            sound.Play();
        }

        // ---------------------------------------------------------------- Preview

        /// <param name="original">The furniture this is a preview of, to show what stands on it too. Null for something new.</param>
        void ShowGhost(Fitting type, RoomData room, Vector3 position, float turn, bool blocked, FittingData original)
        {
            if (ghost == null || ghostType != type || ghostOf != original)
            {
                HideGhost();
                ghost = new GameObject("Preview").transform;
                ghost.SetParent(structure.transform, false);
                ghostType = type;
                ghostOf = original;
                AddToGhost(type, Vector3.zero, 0f);
                if (original != null && load != null)
                    foreach (FittingData item in load)
                    {
                        FittingData copy = item.Copy();
                        RoomSpace.Carry(copy, original, Vector3.zero, 0f);
                        AddToGhost(Kit.Find(item.item), copy.position, copy.turn);
                    }
                ghostBlocked = !blocked;
            }
            ghost.localPosition = structure.Plan.Origin(room) + position;
            ghost.localRotation = Quaternion.Euler(0f, turn, 0f);
            if (ghostBlocked == blocked) return;
            ghostBlocked = blocked;
            foreach (Fitting part in ghost.GetComponentsInChildren<Fitting>())
                part.SetMaterial(blocked ? Kit.blockedMaterial : Kit.ghostMaterial);
        }

        void AddToGhost(Fitting type, Vector3 position, float turn)
        {
            Fitting copy = Instantiate(type, ghost);
            copy.transform.localPosition = position;
            copy.transform.localRotation = Quaternion.Euler(0f, turn, 0f);
            copy.MakeGhost();
        }

        void HideGhost()
        {
            if (ghost == null) return;
            ghost.gameObject.SetActive(false);
            Destroy(ghost.gameObject);
            ghost = null;
        }
    }
}

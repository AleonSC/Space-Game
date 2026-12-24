using System;
using System.Collections.Generic;
using UnityEngine;

namespace SpaceGame
{
    /// <summary>What a part of the ship is. The numbers are saved. 1 to 3 were rooms of the ship before it was made of parts.</summary>
    public enum RoomKind { Cockpit = 0, Room = 4, Airlock = 5, Engine = 6, Wing = 7 }

    public enum Side { Front, Right, Back, Left }

    public enum WallKind { Wall, Window, Door, Open, Panorama }

    /// <summary>A piece of furniture in a room.</summary>
    [Serializable]
    public sealed class FittingData
    {
        public string item;
        [Tooltip("Relative to the room.")]
        public Vector3 position;
        [Tooltip("Degrees. At 0 its back is to the rear of the ship.")]
        public float turn;
        public int color;

        public FittingData Copy() => (FittingData)MemberwiseClone();
    }

    /// <summary>One part of the ship: a room, or something that is attached to one.</summary>
    [Serializable]
    public sealed class RoomData
    {
        public int id;
        public RoomKind kind;
        public string name;
        [Tooltip("Column 0 is the middle of the ship, 1 is to its right. Row 0 is behind the cockpit, which is row -1.")]
        public int column, row;
        [Tooltip("In the order of Side.")]
        public WallKind[] walls = new WallKind[4];
        public bool skylight, glassFloor;
        [Tooltip("Has landing gear underneath.")]
        public bool gear;
        public int wallStyle, floorStyle, lightStyle;
        public List<FittingData> fittings = new List<FittingData>();

        /// <summary>The player can live in it, and other parts can be attached to it.</summary>
        public bool IsRoom => kind == RoomKind.Cockpit || kind == RoomKind.Room;
    }

    /// <summary>
    /// The layout of the ship: which parts there are and what is in them. This is what gets saved.
    /// Everything is built onto the cockpit, on a grid behind it. Only rooms carry other parts.
    /// </summary>
    [Serializable]
    public sealed class ShipPlan
    {
        public const float RoomWidth = 4.7f, RoomLength = 3.6f;
        /// <summary>The back wall of the cockpit, where the grid begins.</summary>
        public const float CockpitRear = 2f;
        public const int MaxRows = 12, MaxColumn = 3;
        /// <summary>One engine moves this many rooms at full speed.</summary>
        public const int RoomsPerEngine = 4;
        const int CurrentVersion = 2;

        static readonly Side[] AllSides = { Side.Front, Side.Right, Side.Back, Side.Left };

        public int version;
        public int nextId;
        public List<RoomData> rooms = new List<RoomData>();

        // ---------------------------------------------------------------- Ships to start with

        /// <summary>Just the cockpit.</summary>
        public static ShipPlan New()
        {
            var plan = new ShipPlan { version = CurrentVersion };
            plan.Create(RoomKind.Cockpit, "Cockpit", 0, -1);
            return plan;
        }

        /// <summary>A small ship with everything it needs.</summary>
        public static ShipPlan ReadyMade()
        {
            ShipPlan plan = New();
            RoomData cabin = plan.Add(RoomKind.Room, 0, 0, RoomPreset.Find("Empty room"));
            cabin.name = "Cabin";
            Furnish(cabin, ("workstation", 1.6f, -0.65f, -90f), ("locker", 1.75f, 1.05f, -90f),
                ("armchair", -1.5f, 1.14f, 180f), ("tallplant", -1.68f, -1.3f, 0f));
            RoomData quarters = plan.Add(RoomKind.Room, 0, 1, RoomPreset.Find("Empty room"));
            quarters.name = "Quarters";
            Furnish(quarters, ("bunks", -1.5f, 0f, 90f), ("galley", 1.62f, -0.85f, -90f), ("fridge", 1.62f, 0.95f, -90f));
            plan.Add(RoomKind.Room, 0, 2, RoomPreset.Find("Engine room")).gear = true;
            plan.Add(RoomKind.Airlock, -1, 0);
            foreach (int side in new[] { -1, 1 })
            {
                plan.Add(RoomKind.Wing, side, 1);
                plan.Add(RoomKind.Engine, side, 2);
            }
            plan.Add(RoomKind.Engine, 0, 3);
            return plan;
        }

        static void Furnish(RoomData room, params (string item, float x, float z, float turn)[] fittings)
        {
            foreach (var (item, x, z, turn) in fittings)
                room.fittings.Add(new FittingData { item = item, position = new Vector3(x, 0f, z), turn = turn });
        }

        RoomData Create(RoomKind kind, string name, int column, int row)
        {
            var room = new RoomData { id = nextId++, kind = kind, name = name, column = column, row = row };
            rooms.Add(room);
            return room;
        }

        // ---------------------------------------------------------------- Looking things up

        public RoomData Cockpit => rooms.Find(room => room.kind == RoomKind.Cockpit);
        public RoomData Airlock => rooms.Find(room => room.kind == RoomKind.Airlock);
        public RoomData Get(int id) => rooms.Find(room => room.id == id);
        public RoomData At(int column, int row) => rooms.Find(room => room.column == column && room.row == row);
        public int Count(RoomKind kind) => rooms.FindAll(room => room.kind == kind).Count;
        public bool HasGear => rooms.Exists(room => room.gear);

        /// <summary>How fast the engines can move the ship, 0 to 1.</summary>
        public float Power
        {
            get
            {
                int engines = Count(RoomKind.Engine);
                return engines == 0 ? 0f : Mathf.Clamp(engines * RoomsPerEngine / Mathf.Max(1f, Count(RoomKind.Room)), 0.25f, 1f);
            }
        }

        /// <summary>Where the part's own coordinates start, in ship space: the middle of its floor.</summary>
        public Vector3 Origin(RoomData room) => room.kind == RoomKind.Cockpit ? Vector3.zero : Origin(room.column, room.row);

        public static Vector3 Origin(int column, int row) => new Vector3(column * RoomWidth, 0f, CockpitRear - (row + 0.5f) * RoomLength);

        /// <summary>The part at a place in the ship, or null.</summary>
        public RoomData RoomAt(Vector3 place) => place.z > CockpitRear
            ? Cockpit
            : At(Mathf.RoundToInt(place.x / RoomWidth), Mathf.FloorToInt((CockpitRear - place.z) / RoomLength));

        public static Side Opposite(Side side) => (Side)(((int)side + 2) % 4);

        /// <summary>The part on that side, connected or not. Null for space.</summary>
        public RoomData Beside(RoomData room, Side side)
        {
            Step(side, out int column, out int row);
            return At(room.column + column, room.row + row);
        }

        static void Step(Side side, out int column, out int row)
        {
            column = side == Side.Right ? 1 : side == Side.Left ? -1 : 0;
            row = side == Side.Back ? 1 : side == Side.Front ? -1 : 0;
        }

        /// <summary>The room or the airlock on the other side of a wall. Null if the wall is on the outside.</summary>
        public RoomData Neighbour(RoomData room, Side side)
        {
            RoomData other = Beside(room, side);
            if (other == null) return null;
            if (room.IsRoom && other.IsRoom) return other;
            if (room.kind == RoomKind.Airlock) return other.IsRoom && Mount(room) == side ? other : null;
            return room.IsRoom && other.kind == RoomKind.Airlock && Mount(other) == Opposite(side) ? other : null;
        }

        // ---------------------------------------------------------------- Attaching

        /// <summary>The side of an airlock or a wing where the room is that carries it, or null.</summary>
        public Side? Mount(RoomData part) => Mount(part.column, part.row);

        Side? Mount(int column, int row)
        {
            bool left = IsRoom(column - 1, row), right = IsRoom(column + 1, row);
            return left == right ? (Side?)null : left ? Side.Left : Side.Right;
        }

        bool IsRoom(int column, int row)
        {
            RoomData room = At(column, row);
            return room != null && room.IsRoom;
        }

        /// <summary>True if a part of this kind works in this place, with everything else where it is.</summary>
        bool Holds(RoomKind kind, int column, int row)
        {
            switch (kind)
            {
                case RoomKind.Room:
                    return IsRoom(column, row - 1) || IsRoom(column, row + 1) || IsRoom(column - 1, row) || IsRoom(column + 1, row);
                case RoomKind.Engine:
                    // Nothing in its exhaust
                    return (IsRoom(column, row - 1) || IsRoom(column - 1, row) || IsRoom(column + 1, row)) &&
                           !rooms.Exists(other => other.column == column && other.row > row);
                case RoomKind.Wing:
                    return Mount(column, row) != null;
                case RoomKind.Airlock:
                    // The hatch needs space for the ramp
                    Side? mount = Mount(column, row);
                    return mount != null && !rooms.Exists(other => other.row == row && (mount == Side.Left ? other.column > column : other.column < column));
                default:
                    return true;
            }
        }

        public bool CanAdd(RoomKind kind, int column, int row)
        {
            if (Mathf.Abs(column) > MaxColumn || row < 0 || row >= MaxRows) return false;
            RoomData there = At(column, row);
            if (there != null && (kind != RoomKind.Room || !CanPush(there)) || !Holds(RoomKind.Room, column, row)) return false;

            // Try it out: everything has to work, also what is there already.
            ShipPlan after = Outline();
            after.Place(kind, null, column, row);
            return after.Loose().Count == 0;
        }

        /// <summary>
        /// An engine behind a room moves back when another room is put there. A room in the middle of the ship also
        /// does, together with everything beside and behind it.
        /// </summary>
        bool CanPush(RoomData part) => part.kind == RoomKind.Engine
            ? IsRoom(part.column, part.row - 1) && part.row + 1 < MaxRows
            : part.kind == RoomKind.Room && part.column == 0 && rooms.TrueForAll(other => other.row + 1 < MaxRows);

        RoomData Place(RoomKind kind, string name, int column, int row)
        {
            RoomData there = At(column, row);
            foreach (RoomData part in rooms)
                if (part == there || there != null && there.IsRoom && part.row >= row) part.row++; // pushed back
            if (kind == RoomKind.Airlock) rooms.Remove(Airlock); // there is only one, so it moves
            return Create(kind, name, column, row);
        }

        /// <summary>A copy that only knows where the parts are.</summary>
        ShipPlan Outline()
        {
            var copy = new ShipPlan { nextId = nextId };
            foreach (RoomData room in rooms)
                copy.rooms.Add(new RoomData { id = room.id, kind = room.kind, column = room.column, row = room.row });
            return copy;
        }

        // ---------------------------------------------------------------- Walls

        public WallKind Wall(RoomData room, Side side) => room.walls[(int)side];

        /// <summary>What a wall can be turned into, or null if something is attached to it.</summary>
        public WallKind[] WallOptions(RoomData room, Side side)
        {
            if (!room.IsRoom || room.kind == RoomKind.Cockpit && side != Side.Back) return null;
            RoomData next = Neighbour(room, side), beside = Beside(room, side);
            if (next != null) return next.IsRoom ? new[] { WallKind.Door, WallKind.Open, WallKind.Wall } : null;
            return beside != null && beside.kind == RoomKind.Engine ? null : new[] { WallKind.Wall, WallKind.Window, WallKind.Panorama };
        }

        public void SetWall(RoomData room, Side side, WallKind kind)
        {
            room.walls[(int)side] = kind;
            RoomData next = Neighbour(room, side);
            if (next != null) next.walls[(int)Opposite(side)] = kind;
        }

        /// <summary>Makes both sides of every wall agree, after parts have come, moved or gone.</summary>
        void MatchWalls()
        {
            foreach (RoomData room in rooms)
                foreach (Side side in AllSides)
                {
                    RoomData next = Neighbour(room, side);
                    WallKind[] options = WallOptions(room, side);
                    WallKind kind = room.walls[(int)side];
                    if (options == null)
                        kind = next != null ? WallKind.Door : WallKind.Wall;
                    else if (next != null && kind != next.walls[(int)Opposite(side)] || Array.IndexOf(options, kind) < 0)
                        kind = next != null ? WallKind.Door : side == Side.Left || side == Side.Right ? WallKind.Window : WallKind.Wall;
                    SetWall(room, side, kind);
                }
        }

        // ---------------------------------------------------------------- Adding and removing

        /// <param name="preset">Only for a room.</param>
        public RoomData Add(RoomKind kind, int column, int row, RoomPreset preset = null)
        {
            RoomData room = Place(kind, preset != null ? preset.name : kind.ToString(), column, row);
            if (preset != null)
            {
                room.wallStyle = preset.wallStyle;
                room.floorStyle = preset.floorStyle;
                room.lightStyle = preset.lightStyle;
                room.skylight = preset.outside == WallKind.Panorama;
                // Presets have their entrance on the left. On the left of the ship they are mirrored.
                float mirror = column < 0 ? -1f : 1f;
                foreach (FittingData fitting in preset.fittings)
                {
                    FittingData copy = fitting.Copy();
                    copy.position.x *= mirror;
                    copy.turn *= mirror;
                    room.fittings.Add(copy);
                }
                foreach (Side side in AllSides)
                    SetWall(room, side, Neighbour(room, side) != null ? WallKind.Door : side == Side.Right || side == Side.Left ? preset.outside : WallKind.Wall);
            }
            MatchWalls();
            return room;
        }

        /// <summary>Null if the part can be removed, otherwise the reason why not.</summary>
        public string WhyNotRemove(RoomData room)
        {
            if (room.kind == RoomKind.Cockpit) return "The ship is built onto the cockpit";
            ShipPlan after = Outline();
            after.Remove(after.Get(room.id));
            return after.Loose().Count == 0 ? null : "Remove what is attached to it first";
        }

        /// <summary>If nothing else is in its row, what is behind it moves forward.</summary>
        public void Remove(RoomData room)
        {
            rooms.Remove(room);
            if (!rooms.Exists(other => other.row == room.row))
                foreach (RoomData other in rooms)
                    if (other.row > room.row) other.row--;
            MatchWalls();
        }

        /// <summary>Everything that is not attached to the cockpit in the right way.</summary>
        List<RoomData> Loose()
        {
            var connected = new HashSet<RoomData>();
            var open = new Stack<RoomData>();
            open.Push(Cockpit);
            while (open.Count > 0)
            {
                RoomData room = open.Pop();
                if (!connected.Add(room)) continue;
                foreach (Side side in AllSides)
                {
                    RoomData next = Beside(room, side);
                    if (next != null && next.IsRoom) open.Push(next);
                }
            }
            return rooms.FindAll(part => !(part.IsRoom ? connected.Contains(part) : Holds(part.kind, part.column, part.row)));
        }

        // ---------------------------------------------------------------- Saving

        public string ToJson() => JsonUtility.ToJson(this);

        /// <summary>Reads a saved plan and repairs what does not add up. Null if it is not a plan at all.</summary>
        /// <param name="converted">It was saved before the ship was made of parts.</param>
        public static ShipPlan FromJson(string json, ShipKit kit, out bool converted)
        {
            converted = false;
            ShipPlan plan;
            try
            {
                plan = JsonUtility.FromJson<ShipPlan>(json);
            }
            catch (ArgumentException)
            {
                return null;
            }
            if (plan == null || plan.rooms == null) return null;
            plan.rooms.RemoveAll(room => room == null);
            if (plan.Cockpit == null) return null;
            if (plan.version < CurrentVersion)
            {
                plan = plan.Convert();
                converted = true;
            }

            // One cockpit, one airlock, and at most one part in a place
            RoomData cockpit = plan.Cockpit, airlock = plan.Airlock;
            cockpit.column = 0;
            cockpit.row = -1;
            var places = new HashSet<(int, int)>();
            plan.rooms.RemoveAll(room => room != cockpit && (!Enum.IsDefined(typeof(RoomKind), room.kind) || room.kind == RoomKind.Cockpit ||
                room.kind == RoomKind.Airlock && room != airlock || Mathf.Abs(room.column) > MaxColumn || room.row < 0 || room.row >= MaxRows ||
                !places.Add((room.column, room.row))));
            for (List<RoomData> loose = plan.Loose(); loose.Count > 0; loose = plan.Loose())
                plan.rooms.RemoveAll(loose.Contains);

            plan.nextId = 0;
            foreach (RoomData room in plan.rooms)
            {
                room.id = plan.nextId++;
                if (room.walls == null || room.walls.Length != 4) room.walls = new WallKind[4];
                room.gear &= room.IsRoom;
                room.wallStyle = InRange(room.wallStyle, kit.wallStyles.Length);
                room.floorStyle = InRange(room.floorStyle, kit.floorStyles.Length);
                room.lightStyle = InRange(room.lightStyle, kit.lightStyles.Length);
                if (room.fittings == null) room.fittings = new List<FittingData>();
                room.fittings.RemoveAll(fitting => fitting == null || kit.Find(fitting.item) == null);
                foreach (FittingData fitting in room.fittings) fitting.color = InRange(fitting.color, kit.itemColors.Length);
            }
            plan.MatchWalls();
            return plan;
        }

        static int InRange(int index, int count) => index >= 0 && index < count ? index : 0;

        /// <summary>
        /// The same ship, made of parts. It used to have a front cabin, a rear cabin and an engine room, with the
        /// player's own rooms between the cabins.
        /// </summary>
        ShipPlan Convert()
        {
            const RoomKind frontCabin = (RoomKind)1, rearCabin = (RoomKind)2, engineRoom = (RoomKind)3;
            RoomData Old(RoomKind kind) => rooms.Find(room => room.kind == kind);
            int added = 0;
            while (rooms.Exists(room => room.kind == RoomKind.Room && room.column == 0 && room.row == added)) added++;

            ShipPlan plan = New();
            Paint(plan.Cockpit, Old(RoomKind.Cockpit));
            Move(frontCabin, 0, 0.84f, "Empty room");
            foreach (RoomData room in rooms)
            {
                if (room.kind != RoomKind.Room) continue;
                room.id = plan.nextId++;
                room.row++;
                plan.rooms.Add(room);
            }
            Move(rearCabin, added + 1, -2.54f, "Empty room");
            RoomData last = Move(engineRoom, added + 2, -6.86f, "Engine room");
            last.gear = true;
            plan.Add(RoomKind.Airlock, -1, 0);
            foreach (int side in new[] { -1, 1 })
            {
                plan.Add(RoomKind.Wing, side, added + 1);
                plan.Add(RoomKind.Engine, side, added + 2);
            }
            plan.Add(RoomKind.Engine, 0, added + 3);
            return plan;

            // The old rooms had their origin in the middle of the ship. This is where their own middle was.
            RoomData Move(RoomKind kind, int row, float middle, string preset)
            {
                RoomData room = plan.Create(RoomKind.Room, preset, 0, row), old = Old(kind);
                room.fittings.AddRange(RoomPreset.Find(preset).fittings.ConvertAll(fitting => fitting.Copy()));
                room.walls[(int)Side.Right] = room.walls[(int)Side.Left] = WallKind.Window;
                room.walls[(int)Side.Front] = room.walls[(int)Side.Back] = WallKind.Door;
                if (old == null) return room;
                room.name = old.name;
                Paint(room, old);
                foreach (FittingData fitting in old.fittings ?? new List<FittingData>())
                {
                    if (fitting == null) continue;
                    fitting.position.z -= middle;
                    room.fittings.Add(fitting);
                }
                return room;
            }

            void Paint(RoomData room, RoomData old)
            {
                room.wallStyle = old.wallStyle;
                room.floorStyle = old.floorStyle;
                room.lightStyle = old.lightStyle;
            }
        }
    }
}

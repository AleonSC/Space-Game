using System;
using System.Collections.Generic;
using UnityEngine;

namespace SpaceGame
{
    /// <summary>The ship comes with the first four. The player adds the rest.</summary>
    public enum RoomKind { Cockpit, FrontCabin, RearCabin, EngineRoom, Added }

    public enum Side { Front, Right, Back, Left }

    public enum WallKind { Wall, Window, Door, Open }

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

    [Serializable]
    public sealed class RoomData
    {
        public int id;
        public RoomKind kind;
        public string name;
        [Tooltip("Added rooms only. Column 0 is the middle of the ship, 1 is to its right. Row 0 is behind the front cabin.")]
        public int column, row;
        [Tooltip("Added rooms only, in the order of Side.")]
        public WallKind[] walls = new WallKind[4];
        public int wallStyle, floorStyle, lightStyle;
        public List<FittingData> fittings = new List<FittingData>();
    }

    /// <summary>
    /// The layout of the ship: which rooms there are and what is in them. This is what gets saved.
    /// Rooms are added between the front and the rear cabin, where the ship comes apart. Behind each other they make
    /// the ship longer, and each of those rows can grow to both sides.
    /// </summary>
    [Serializable]
    public sealed class ShipPlan
    {
        public const float RoomWidth = 4.7f, RoomLength = 3.6f;
        /// <summary>Where the ship comes apart.</summary>
        public const float SplitZ = -0.2f;
        public const int MaxRows = 8, MaxColumn = 3;

        public int nextId;
        public List<RoomData> rooms = new List<RoomData>();

        public static ShipPlan Default()
        {
            var plan = new ShipPlan();
            plan.Create(RoomKind.Cockpit, "Cockpit");
            plan.Create(RoomKind.FrontCabin, "Front cabin", ("workstation", 1.6f, 0.85f, -90f));
            plan.Create(RoomKind.RearCabin, "Rear cabin", ("bunks", -1.5f, -3.65f, 90f), ("dinette", -1.45f, -1.36f, 90f),
                ("galley", 1.62f, -4.15f, -90f), ("counter", 1.6f, -2.0f, -90f));
            plan.Create(RoomKind.EngineRoom, "Engine room");
            return plan;
        }

        RoomData Create(RoomKind kind, string name, params (string item, float x, float z, float turn)[] fittings)
        {
            var room = new RoomData { id = nextId++, kind = kind, name = name };
            foreach (var (item, x, z, turn) in fittings)
                room.fittings.Add(new FittingData { item = item, position = new Vector3(x, 0f, z), turn = turn });
            rooms.Add(room);
            return room;
        }

        // ---------------------------------------------------------------- Looking things up

        /// <summary>How many rooms were added behind each other. The rear of the ship moves back by one room for each.</summary>
        public int Rows
        {
            get
            {
                int rows = 0;
                foreach (RoomData room in rooms)
                    if (room.kind == RoomKind.Added && room.column == 0) rows++;
                return rows;
            }
        }

        public float AddedLength => Rows * RoomLength;

        public RoomData Get(RoomKind kind) => rooms.Find(room => room.kind == kind);
        public RoomData Get(int id) => rooms.Find(room => room.id == id);
        public RoomData At(int column, int row) =>
            rooms.Find(room => room.kind == RoomKind.Added && room.column == column && room.row == row);

        /// <summary>Where the room's own coordinates start, in ship space.</summary>
        public Vector3 Origin(RoomData room)
        {
            switch (room.kind)
            {
                case RoomKind.Added: return new Vector3(room.column * RoomWidth, 0f, SplitZ - (room.row + 0.5f) * RoomLength);
                case RoomKind.RearCabin:
                case RoomKind.EngineRoom: return new Vector3(0f, 0f, -AddedLength);
                default: return Vector3.zero;
            }
        }

        /// <summary>The room at a place inside the ship, or null in the airlock.</summary>
        public RoomData RoomAt(Vector3 place)
        {
            if (place.z > 2f) return Get(RoomKind.Cockpit);
            if (place.z > SplitZ) return place.x > -1.5f ? Get(RoomKind.FrontCabin) : null;
            float behind = SplitZ - place.z;
            if (behind < AddedLength) return At(Mathf.RoundToInt(place.x / RoomWidth), Mathf.FloorToInt(behind / RoomLength));
            return Get(place.z + AddedLength > -5f ? RoomKind.RearCabin : RoomKind.EngineRoom);
        }

        public static Side Opposite(Side side) => (Side)(((int)side + 2) % 4);

        /// <summary>The room on the other side of a wall, or null for space.</summary>
        public RoomData Neighbour(RoomData room, Side side)
        {
            switch (room.kind)
            {
                case RoomKind.Cockpit: return side == Side.Back ? Get(RoomKind.FrontCabin) : null;
                case RoomKind.EngineRoom: return side == Side.Front ? Get(RoomKind.RearCabin) : null;
                case RoomKind.FrontCabin:
                    return side == Side.Front ? Get(RoomKind.Cockpit) : side == Side.Back ? At(0, 0) ?? Get(RoomKind.RearCabin) : null;
                case RoomKind.RearCabin:
                    return side == Side.Back ? Get(RoomKind.EngineRoom) : side == Side.Front ? At(0, Rows - 1) ?? Get(RoomKind.FrontCabin) : null;
            }
            int column = room.column + (side == Side.Right ? 1 : side == Side.Left ? -1 : 0);
            int row = room.row + (side == Side.Back ? 1 : side == Side.Front ? -1 : 0);
            if (column == 0 && row < 0) return Get(RoomKind.FrontCabin);
            if (column == 0 && row >= Rows) return Get(RoomKind.RearCabin);
            return At(column, row);
        }

        // ---------------------------------------------------------------- Walls

        public WallKind Wall(RoomData room, Side side)
        {
            if (room.kind == RoomKind.Added) return room.walls[(int)side];
            RoomData next = Neighbour(room, side);
            if (next == null) return WallKind.Wall;
            if (next.kind == RoomKind.Added) return next.walls[(int)Opposite(side)];
            return Joined(room, side) ? WallKind.Open : WallKind.Door;
        }

        /// <summary>With nothing in between, the front and the rear cabin are one space.</summary>
        public bool Joined(RoomData room, Side side) => Rows == 0 &&
            (room.kind == RoomKind.FrontCabin && side == Side.Back || room.kind == RoomKind.RearCabin && side == Side.Front);

        /// <summary>What a wall can be turned into, or null if it is part of the original ship.</summary>
        public WallKind[] WallOptions(RoomData room, Side side)
        {
            RoomData next = Neighbour(room, side);
            if (room.kind != RoomKind.Added && (next == null || next.kind != RoomKind.Added)) return null;
            if (next == null) return new[] { WallKind.Wall, WallKind.Window };
            // Always leave a way through to the engine room.
            bool lengthwise = (side == Side.Front || side == Side.Back) && room.column == 0;
            return lengthwise
                ? new[] { WallKind.Door, WallKind.Open }
                : new[] { WallKind.Door, WallKind.Open, WallKind.Wall };
        }

        public void SetWall(RoomData room, Side side, WallKind kind)
        {
            RoomData next = Neighbour(room, side);
            if (room.kind == RoomKind.Added) room.walls[(int)side] = kind;
            if (next != null && next.kind == RoomKind.Added) next.walls[(int)Opposite(side)] = kind;
        }

        // ---------------------------------------------------------------- Adding and removing rooms

        public bool CanAdd(int column, int row)
        {
            if (Mathf.Abs(column) > MaxColumn || row < 0 || row >= MaxRows || At(column, row) != null) return false;
            if (column == 0) return row == Rows;
            if (row >= Rows) return false; // the wings are there
            foreach (var (c, r) in new[] { (column - 1, row), (column + 1, row), (column, row - 1), (column, row + 1) })
                if (At(c, r) != null) return true;
            return false;
        }

        public RoomData Add(int column, int row, RoomPreset preset)
        {
            RoomData room = Create(RoomKind.Added, preset.name);
            room.column = column;
            room.row = row;
            room.wallStyle = preset.wallStyle;
            room.floorStyle = preset.floorStyle;
            room.lightStyle = preset.lightStyle;
            // Presets have their entrance on the left. On the left of the ship they are mirrored.
            float mirror = column < 0 ? -1f : 1f;
            foreach (FittingData fitting in preset.fittings)
            {
                FittingData copy = fitting.Copy();
                copy.position.x *= mirror;
                copy.turn *= mirror;
                room.fittings.Add(copy);
            }
            foreach (Side side in new[] { Side.Front, Side.Right, Side.Back, Side.Left })
            {
                bool window = preset.windows && (side == Side.Right || side == Side.Left);
                SetWall(room, side, Neighbour(room, side) != null ? WallKind.Door : window ? WallKind.Window : WallKind.Wall);
            }
            return room;
        }

        /// <summary>Null if the room can be removed, otherwise the reason why not.</summary>
        public string WhyNotRemove(RoomData room)
        {
            if (room.kind != RoomKind.Added) return "This room is part of the ship";
            if (room.column == 0)
                return rooms.Exists(other => other.kind == RoomKind.Added && other.column != 0 && other.row == room.row)
                    ? "Remove the rooms beside it first" : null;
            return Reachable(room).Count == AddedCount() - 1 ? null : "Remove the rooms behind it first";
        }

        public void Remove(RoomData room)
        {
            rooms.Remove(room);
            if (room.column == 0)
                foreach (RoomData other in rooms)
                    if (other.kind == RoomKind.Added && other.row > room.row) other.row--;
            MatchWalls();
        }

        int AddedCount() => rooms.FindAll(room => room.kind == RoomKind.Added).Count;

        /// <summary>The added rooms that are connected to the middle of the ship when <paramref name="without"/> is gone.</summary>
        HashSet<RoomData> Reachable(RoomData without)
        {
            var found = new HashSet<RoomData>();
            var open = new Stack<RoomData>();
            foreach (RoomData room in rooms)
                if (room.kind == RoomKind.Added && room.column == 0 && room != without) open.Push(room);
            while (open.Count > 0)
            {
                RoomData room = open.Pop();
                if (!found.Add(room)) continue;
                foreach (Side side in new[] { Side.Front, Side.Right, Side.Back, Side.Left })
                {
                    RoomData next = Neighbour(room, side);
                    if (next != null && next.kind == RoomKind.Added && next != without) open.Push(next);
                }
            }
            return found;
        }

        /// <summary>Makes both sides of every wall agree, after rooms have moved or gone.</summary>
        void MatchWalls()
        {
            foreach (RoomData room in rooms)
            {
                if (room.kind != RoomKind.Added) continue;
                foreach (Side side in new[] { Side.Front, Side.Right, Side.Back, Side.Left })
                {
                    RoomData next = Neighbour(room, side);
                    WallKind kind = room.walls[(int)side];
                    if (next != null && next.kind == RoomKind.Added && kind != next.walls[(int)Opposite(side)]) kind = WallKind.Door;
                    if (System.Array.IndexOf(WallOptions(room, side), kind) < 0)
                        kind = next != null ? WallKind.Door : side == Side.Left || side == Side.Right ? WallKind.Window : WallKind.Wall;
                    SetWall(room, side, kind);
                }
            }
        }

        // ---------------------------------------------------------------- Saving

        public string ToJson() => JsonUtility.ToJson(this);

        /// <summary>Reads a saved plan and repairs what does not add up. Null if it is not a plan at all.</summary>
        public static ShipPlan FromJson(string json, ShipKit kit)
        {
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

            // One of each original room, and at most one added room in a place.
            var original = new HashSet<RoomKind>();
            var places = new HashSet<(int, int)>();
            plan.rooms.RemoveAll(room => room == null ||
                (room.kind == RoomKind.Added
                    ? Mathf.Abs(room.column) > MaxColumn || room.row < 0 || room.row >= MaxRows || !places.Add((room.column, room.row))
                    : !original.Add(room.kind)));
            if (original.Count < 4) return null;

            int rows = 0;
            while (plan.At(0, rows) != null) rows++;
            plan.rooms.RemoveAll(room => room.kind == RoomKind.Added && room.row >= rows);
            HashSet<RoomData> connected = plan.Reachable(null);
            plan.rooms.RemoveAll(room => room.kind == RoomKind.Added && !connected.Contains(room));

            plan.nextId = 0;
            foreach (RoomData room in plan.rooms)
            {
                room.id = plan.nextId++;
                if (room.walls == null || room.walls.Length != 4) room.walls = new WallKind[4];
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
    }
}

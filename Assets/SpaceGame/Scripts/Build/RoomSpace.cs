using System;
using System.Collections.Generic;
using UnityEngine;

namespace SpaceGame
{
    /// <summary>What the player looks at in an empty room. The first four are the same as <see cref="Side"/>.</summary>
    public enum Surface { FrontWall, RightWall, BackWall, LeftWall, Floor, Ceiling }

    /// <summary>
    /// Works out where furniture fits in a room. All in the room's own coordinates and without the physics engine,
    /// so it can also be used for rooms that have not been built yet.
    /// </summary>
    public sealed class RoomSpace
    {
        const float Tolerance = 0.012f;

        enum BlockKind
        {
            Solid,
            /// <summary>A way through that has to stay free.</summary>
            Passage,
            /// <summary>Nothing can hang here, but things can stand in front of it.</summary>
            WallItemsOnly
        }

        /// <summary>A box that can be turned around its vertical axis.</summary>
        readonly struct Block
        {
            public readonly Vector3 center, half;
            public readonly float turn;
            public readonly BlockKind kind;

            public Block(Vector3 center, Vector3 half, float turn = 0f, BlockKind kind = BlockKind.Solid)
            {
                this.center = center;
                this.half = half;
                this.turn = turn;
                this.kind = kind;
            }

            /// <summary>Half the size of the straight box around this one.</summary>
            public Vector3 Reach
            {
                get
                {
                    float cos = Mathf.Abs(Mathf.Cos(turn * Mathf.Deg2Rad)), sin = Mathf.Abs(Mathf.Sin(turn * Mathf.Deg2Rad));
                    return new Vector3(half.x * cos + half.z * sin, half.y, half.x * sin + half.z * cos);
                }
            }
        }

        readonly RoomData room;
        readonly ShipKit kit;
        readonly List<Block> blocks = new List<Block>();
        Vector3 min, max;
        /// <summary>Where the player comes in, in the order of <see cref="Side"/>. Empty for a closed wall.</summary>
        readonly Bounds[] entrances = new Bounds[4];

        public RoomSpace(ShipPlan plan, RoomData room, ShipKit kit)
        {
            this.room = room;
            this.kit = kit;
            switch (room.kind)
            {
                case RoomKind.Cockpit:
                    min = new Vector3(-1.7f, 0f, 2.12f);
                    max = new Vector3(1.7f, 2.3f, 5f);
                    break;
                case RoomKind.FrontCabin:
                    min = new Vector3(-1.4f, 0f, ShipPlan.SplitZ);
                    max = new Vector3(2f, 2.3f, 1.88f);
                    Keep(-1.4f, -0.6f, 0f, 2.3f, 0.2f, 1.6f, BlockKind.Passage); // airlock
                    Keep(-0.62f, 0.62f, 0f, 2.1f, 1.1f, 1.88f, BlockKind.Passage);
                    LengthwiseWall(plan, Side.Back);
                    Enter(Side.Left, -1.4f, -0.5f, 0.6f, 1.2f);
                    Enter(Side.Front, -0.3f, 0.3f, 1.3f, 1.88f);
                    break;
                case RoomKind.RearCabin:
                    min = new Vector3(-2f, 0f, -4.88f);
                    max = new Vector3(2f, 2.3f, ShipPlan.SplitZ);
                    Keep(-0.62f, 0.62f, 0f, 2.1f, -4.88f, -4.1f, BlockKind.Passage);
                    Keep(0.65f, 1f, 1.05f, 1.45f, -4.88f, -4.7f, BlockKind.WallItemsOnly); // light switch
                    foreach (float x in new[] { -2f, 2f }) Keep(x - 0.1f, x + 0.1f, 0.9f, 1.85f, -2.3f, -0.4f, BlockKind.WallItemsOnly);
                    LengthwiseWall(plan, Side.Front);
                    Enter(Side.Back, -0.3f, 0.3f, -4.88f, -4.3f);
                    break;
                case RoomKind.EngineRoom:
                    min = new Vector3(-2f, 0f, -8.6f);
                    max = new Vector3(2f, 2.3f, -5.12f);
                    Keep(-0.62f, 0.62f, 0f, 2.1f, -5.9f, -5.12f, BlockKind.Passage);
                    Keep(-0.66f, 0.66f, 0f, 2.3f, -8.01f, -6.69f); // reactor
                    Keep(-2f, -1.25f, 0f, 2.3f, -7.55f, -5.4f);    // tanks
                    Keep(0.75f, 2f, 0f, 2f, -6.7f, -5.5f);         // repair console
                    break;
                default:
                    min = new Vector3(-2f, 0f, 0f);
                    max = new Vector3(2f, 2.3f, 0f);
                    SideWall(plan, Side.Left);
                    SideWall(plan, Side.Right);
                    LengthwiseWall(plan, Side.Front);
                    LengthwiseWall(plan, Side.Back);
                    break;
            }
        }

        void Keep(float x0, float x1, float y0, float y1, float z0, float z1, BlockKind kind = BlockKind.Solid) =>
            blocks.Add(new Block(new Vector3(x0 + x1, y0 + y1, z0 + z1) * 0.5f, new Vector3(x1 - x0, y1 - y0, z1 - z0) * 0.5f, 0f, kind));

        void Enter(Side side, float x0, float x1, float z0, float z1) =>
            entrances[(int)side] = new Bounds(new Vector3(x0 + x1, 0f, z0 + z1) * 0.5f, new Vector3(x1 - x0, 1f, z1 - z0));

        void SideWall(ShipPlan plan, Side side)
        {
            float sign = side == Side.Left ? -1f : 1f, x = sign * 2f;
            switch (plan.Wall(room, side))
            {
                case WallKind.Window: Keep(x - 0.1f, x + 0.1f, 0.9f, 1.85f, -1.35f, 1.35f, BlockKind.WallItemsOnly); break;
                case WallKind.Door: KeepBeside(0.8f, 0.72f); break;
                case WallKind.Open: KeepBeside(0.45f, 1.46f); break;
            }

            void KeepBeside(float depth, float halfWidth)
            {
                Keep(Mathf.Min(x, x - sign * depth), Mathf.Max(x, x - sign * depth), 0f, 2.3f, -halfWidth, halfWidth, BlockKind.Passage);
                Enter(side, Mathf.Min(x, x - sign * 0.8f), Mathf.Max(x, x - sign * 0.8f), -halfWidth + 0.4f, halfWidth - 0.4f);
            }
        }

        /// <summary>A wall across the ship. Its thickness depends on what it is.</summary>
        void LengthwiseWall(ShipPlan plan, Side side)
        {
            bool front = side == Side.Front;
            WallKind kind = plan.Wall(room, side);
            RoomData next = plan.Neighbour(room, side);
            float edge = room.kind == RoomKind.Added ? (front ? 1f : -1f) * ShipPlan.RoomLength * 0.5f : ShipPlan.SplitZ;
            float thickness = next == null ? 0.25f : kind == WallKind.Open ? 0f : 0.12f;
            float z = edge - (front ? thickness : -thickness);
            if (front) max.z = z;
            else min.z = z;
            // The airlock sticks out a little behind the front cabin.
            if (front && kind == WallKind.Open && next.kind == RoomKind.FrontCabin) Keep(-2f, -1.4f, 0f, 2.3f, z - 0.12f, z);

            float wayIn = kind == WallKind.Door ? 0.3f : 2f;
            if (next != null) Enter(side, -wayIn, wayIn, front ? z - 0.6f : z, front ? z : z + 0.6f);

            if (kind == WallKind.Door)
                Keep(-0.62f, 0.62f, 0f, 2.1f, front ? z - 0.8f : z, front ? z : z + 0.8f, BlockKind.Passage);
            else if (kind == WallKind.Window)
                Keep(-1.3f, 1.3f, 0.7f, 2f, z - 0.1f, z + 0.1f, BlockKind.WallItemsOnly);
            else if (kind == WallKind.Open)
                Keep(min.x, max.x, 0f, 2.3f, z - 0.05f, z + 0.05f, BlockKind.WallItemsOnly);
        }

        // ---------------------------------------------------------------- Looking around

        /// <summary>Where a line of sight ends if there is no furniture in the way.</summary>
        public Surface Look(Vector3 from, Vector3 direction, out Vector3 point)
        {
            var whole = new Block((min + max) * 0.5f, (max - min) * 0.5f);
            if (!Crosses(whole, from, direction, out _, out float distance, out int axis))
            {
                from = Vector3.Max(min, Vector3.Min(max, from));
                Crosses(whole, from, direction, out _, out distance, out axis);
            }
            point = from + direction * distance;
            bool positive = direction[axis] > 0f;
            if (axis == 1) return positive ? Surface.Ceiling : Surface.Floor;
            if (axis == 0) return positive ? Surface.RightWall : Surface.LeftWall;
            return positive ? Surface.FrontWall : Surface.BackWall;
        }

        /// <summary>True if a line of sight that starts outside the room gets into it.</summary>
        public bool CanSee(Vector3 from, Vector3 direction) =>
            Crosses(new Block((min + max) * 0.5f, (max - min) * 0.5f), from, direction, out _, out _, out _);

        /// <summary>
        /// True if a point on a wall with <see cref="WallKind.Open"/> is in the opening. The edge still counts as the
        /// wall, so that it can be closed again.
        /// </summary>
        public static bool ThroughOpening(Side side, Vector3 point) =>
            Mathf.Abs(side == Side.Front || side == Side.Back ? point.x : point.z) < 1.4f && point.y < 2.05f;

        public Side NearestWall(Vector3 point, out float distance)
        {
            float[] distances = { max.z - point.z, max.x - point.x, point.z - min.z, point.x - min.x };
            int nearest = 0;
            for (int i = 1; i < 4; i++)
                if (distances[i] < distances[nearest]) nearest = i;
            distance = distances[nearest];
            return (Side)nearest;
        }

        /// <summary>The first piece of furniture in a line of sight, or null.</summary>
        public FittingData Find(Vector3 from, Vector3 direction, Predicate<FittingData> counts, out float distance, out float top)
        {
            FittingData found = null;
            distance = float.MaxValue;
            top = 0f;
            foreach (FittingData fitting in room.fittings)
            {
                if (!counts(fitting)) continue;
                foreach (Bounds box in kit.Find(fitting.item).boxes)
                {
                    Block block = Place(box, fitting.position, fitting.turn);
                    if (!Crosses(block, from, direction, out float near, out _, out _) || near >= distance) continue;
                    found = fitting;
                    distance = near;
                    top = block.center.y + block.half.y;
                }
            }
            return found;
        }

        static bool Crosses(Block block, Vector3 from, Vector3 direction, out float near, out float far, out int exitAxis)
        {
            Quaternion back = Quaternion.Euler(0f, -block.turn, 0f);
            from = back * (from - block.center);
            direction = back * direction;
            near = 0f;
            far = float.MaxValue;
            exitAxis = 0;
            for (int i = 0; i < 3; i++)
            {
                if (Mathf.Abs(direction[i]) < 0.00001f)
                {
                    if (Mathf.Abs(from[i]) > block.half[i]) return false;
                    continue;
                }
                float a = (-block.half[i] - from[i]) / direction[i], b = (block.half[i] - from[i]) / direction[i];
                near = Mathf.Max(near, Mathf.Min(a, b));
                if (Mathf.Max(a, b) >= far) continue;
                far = Mathf.Max(a, b);
                exitAxis = i;
            }
            return near <= far;
        }

        // ---------------------------------------------------------------- Placing

        /// <summary>The turn at which something has its back to a wall.</summary>
        public static float TurnFrom(Side wall) => wall == Side.Front ? 180f : wall == Side.Right ? -90f : wall == Side.Back ? 0f : 90f;

        /// <summary>The nearest place inside the walls. Wall items are put against <paramref name="wall"/>.</summary>
        public Vector3 Clamp(Fitting type, Vector3 position, float turn, Side wall = Side.Back)
        {
            Vector3 low = min, high = max;
            if (type.mount == Mount.Wall)
            {
                bool lengthwise = wall == Side.Front || wall == Side.Back;
                low.y = lengthwise ? 0.25f : 0.42f; // the side walls slope at the top and the bottom
                high.y = lengthwise ? 2.2f : 1.83f;
                if (lengthwise) position.z = wall == Side.Front ? max.z : min.z;
                else position.x = wall == Side.Right ? max.x : min.x;
            }
            Block extent = Place(type.Extent, Vector3.zero, turn);
            Vector3 reach = extent.Reach;
            for (int i = 0; i < 3; i++)
            {
                if (i == 1 && type.mount != Mount.Wall) continue; // stands on something
                float from = low[i] - extent.center[i] + reach[i], to = high[i] - extent.center[i] - reach[i];
                position[i] = from <= to ? Mathf.Clamp(position[i], from, to) : (from + to) * 0.5f;
            }
            return position;
        }

        /// <param name="counts">Which of the furniture already there is taken into account.</param>
        public bool Fits(Fitting type, Vector3 position, float turn, Predicate<FittingData> counts)
        {
            if (room.kind == RoomKind.Cockpit) return false;
            foreach (Bounds box in type.boxes)
            {
                Block mine = Place(box, position, turn);
                Vector3 reach = mine.Reach;
                for (int i = 0; i < 3; i++)
                    if (mine.center[i] - reach[i] < min[i] - Tolerance || mine.center[i] + reach[i] > max[i] + Tolerance) return false;
                if (type.mount == Mount.Rug)
                {
                    // Can lie under anything except another rug
                    foreach (FittingData other in room.fittings)
                        if (counts(other) && kit.Find(other.item).mount == Mount.Rug && OverlapsAny(mine, other)) return false;
                    continue;
                }

                foreach (Block block in blocks)
                    if ((block.kind != BlockKind.WallItemsOnly || type.mount == Mount.Wall) && Overlap(mine, block)) return false;
                foreach (FittingData other in room.fittings)
                    if (counts(other) && Overlaps(mine, other)) return false;
            }
            return true;
        }

        /// <summary>The same for something that is being moved together with what stands on it. Both can be null.</summary>
        public bool Fits(Fitting type, Vector3 position, float turn, FittingData source, List<FittingData> load)
        {
            bool Counts(FittingData other) => other != source && (load == null || !load.Contains(other));
            if (!Fits(type, position, turn, Counts)) return false;
            if (load == null) return true;
            foreach (FittingData item in load)
            {
                FittingData moved = item.Copy();
                Carry(moved, source, position, turn);
                if (!Fits(kit.Find(item.item), moved.position, moved.turn, Counts)) return false;
            }
            return true;
        }

        /// <summary>True if a person can stand here.</summary>
        public bool CanStand(Vector3 feet)
        {
            if (feet.x < min.x + 0.45f || feet.x > max.x - 0.45f || feet.z < min.z + 0.28f || feet.z > max.z - 0.28f) return false;
            Block person = Person(feet);
            foreach (Block block in blocks)
                if (block.kind == BlockKind.Solid && Overlap(person, block)) return false;
            foreach (FittingData other in room.fittings)
                if (Overlaps(person, other)) return false;
            return true;
        }

        public static bool IsInTheWay(Fitting type, Vector3 position, float turn, Vector3 feet)
        {
            if (type.mount != Mount.Floor) return false;
            foreach (Bounds box in type.boxes)
                if (Overlap(Place(box, position, turn), Person(feet))) return true;
            return false;
        }

        static Block Person(Vector3 feet) => new Block(feet + Vector3.up * 0.88f, new Vector3(0.3f, 0.85f, 0.3f));

        /// <summary>The free place closest to <paramref name="feet"/>.</summary>
        public Vector3 FindStandingRoom(Vector3 feet)
        {
            Vector3 best = feet;
            float bestDistance = float.MaxValue;
            for (float x = min.x + 0.5f; x <= max.x - 0.5f; x += 0.1f)
                for (float z = min.z + 0.3f; z <= max.z - 0.3f; z += 0.1f)
                {
                    var place = new Vector3(x, feet.y, z);
                    float distance = (place - feet).sqrMagnitude;
                    if (distance >= bestDistance || !CanStand(place)) continue;
                    best = place;
                    bestDistance = distance;
                }
            return best;
        }

        bool Overlaps(Block mine, FittingData other) => kit.Find(other.item).mount != Mount.Rug && OverlapsAny(mine, other);

        bool OverlapsAny(Block mine, FittingData other)
        {
            foreach (Bounds box in kit.Find(other.item).boxes)
                if (Overlap(mine, Place(box, other.position, other.turn))) return true;
            return false;
        }

        static Block Place(Bounds box, Vector3 position, float turn) =>
            new Block(position + Quaternion.Euler(0f, turn, 0f) * box.center, box.extents, turn);

        static bool Overlap(Block a, Block b)
        {
            Vector3 between = b.center - a.center;
            if (Mathf.Abs(between.y) >= a.half.y + b.half.y - Tolerance) return false;
            float reach = a.half.x + a.half.z + b.half.x + b.half.z;
            if (Mathf.Abs(between.x) > reach || Mathf.Abs(between.z) > reach) return false; // far apart, however they are turned
            // They are apart if there is a gap along one of the sides of either box.
            return !Gap(a.turn) && !Gap(a.turn + 90f) && !Gap(b.turn) && !Gap(b.turn + 90f);

            bool Gap(float turn)
            {
                Vector3 along = Quaternion.Euler(0f, turn, 0f) * Vector3.right;
                return Mathf.Abs(Vector3.Dot(between, along)) >= Width(a, along) + Width(b, along) - Tolerance;
            }
        }

        static float Width(Block block, Vector3 along)
        {
            along = Quaternion.Euler(0f, -block.turn, 0f) * along;
            return Mathf.Abs(along.x) * block.half.x + Mathf.Abs(along.z) * block.half.z;
        }

        // ---------------------------------------------------------------- Things on top of things

        /// <summary>The small items that stand on a piece of furniture.</summary>
        public List<FittingData> OnTopOf(FittingData support) => room.fittings.FindAll(item =>
            item != support && item.position.y > 0.02f && kit.Find(item.item).small &&
            Mathf.Abs(HeightUnder(item, support) - item.position.y) < 0.03f);

        /// <summary>The top of <paramref name="support"/> under an item, or 0 if it is not above it.</summary>
        float HeightUnder(FittingData item, FittingData support)
        {
            float height = 0f;
            foreach (Bounds box in kit.Find(support.item).boxes)
            {
                Block block = Place(box, support.position, support.turn);
                Vector3 offset = Quaternion.Euler(0f, -block.turn, 0f) * (item.position - block.center);
                float top = block.center.y + block.half.y;
                if (Mathf.Abs(offset.x) <= block.half.x && Mathf.Abs(offset.z) <= block.half.z && top <= item.position.y + 0.03f)
                    height = Mathf.Max(height, top);
            }
            return height;
        }

        /// <summary>Lets small items down onto whatever is under them now.</summary>
        public void Settle()
        {
            var items = room.fittings.FindAll(item => item.position.y > 0.02f && kit.Find(item.item).small);
            items.Sort((a, b) => a.position.y.CompareTo(b.position.y));
            foreach (FittingData item in items)
            {
                float height = 0f;
                foreach (FittingData support in room.fittings)
                    if (support != item && kit.Find(support.item).mount == Mount.Floor) height = Mathf.Max(height, HeightUnder(item, support));
                item.position.y = height;
            }
        }

        /// <summary>Moves a piece of furniture together with what stands on it.</summary>
        public void Move(FittingData fitting, Vector3 position, float turn)
        {
            foreach (FittingData item in OnTopOf(fitting)) Carry(item, fitting, position, turn);
            fitting.position = position;
            fitting.turn = turn;
        }

        public static void Carry(FittingData item, FittingData support, Vector3 position, float turn)
        {
            Quaternion change = Quaternion.Euler(0f, turn - support.turn, 0f);
            item.position = position + change * (item.position - support.position);
            item.turn += turn - support.turn;
        }

        // ---------------------------------------------------------------- Making it fit again

        /// <summary>
        /// After the walls have changed, moves furniture that is now in the way to the nearest free place.
        /// What does not fit anywhere is removed, and its name added to <paramref name="removed"/>.
        /// </summary>
        public void Tidy(List<string> removed)
        {
            var settled = new HashSet<FittingData>();
            var inTheWay = new List<FittingData>();
            foreach (FittingData fitting in room.fittings)
            {
                Fitting type = kit.Find(fitting.item);
                if (type.mount == Mount.Wall) fitting.position = Clamp(type, fitting.position, fitting.turn, WallBehind(fitting));
                if (Fits(type, fitting.position, fitting.turn, settled.Contains)) settled.Add(fitting);
                else inTheWay.Add(fitting);
            }
            foreach (FittingData fitting in inTheWay)
            {
                if (!room.fittings.Contains(fitting)) continue;
                if (PutSomewhere(fitting, settled.Contains, false)) settled.Add(fitting);
                else Discard(fitting, removed);
            }
            Settle();
        }

        /// <summary>Moves furniture until the player can walk between all the doors.</summary>
        public void ClearTheWay(List<string> removed)
        {
            var taken = new List<FittingData>();
            bool Stays(FittingData item) => !taken.Contains(item);
            while (!IsWalkable(Stays))
            {
                // Best is the one piece that opens the way, otherwise start with what is closest to the middle.
                FittingData next = null;
                float lowest = float.MaxValue;
                foreach (FittingData item in room.fittings)
                {
                    if (taken.Contains(item) || !IsObstacle(item)) continue;
                    taken.Add(item);
                    bool enough = IsWalkable(Stays);
                    taken.Remove(item);
                    float score = new Vector2(item.position.x, item.position.z - (min.z + max.z) * 0.5f).magnitude - (enough ? 100f : 0f);
                    if (score >= lowest) continue;
                    lowest = score;
                    next = item;
                }
                if (next == null) return;
                taken.Add(next);
            }
            while (taken.Count > 0)
            {
                FittingData item = taken[0];
                if (!PutSomewhere(item, Stays, true)) Discard(item, removed);
                taken.Remove(item);
            }
            Settle();
        }

        /// <summary>Removes a piece of furniture and what stands on it.</summary>
        void Discard(FittingData fitting, List<string> removed)
        {
            List<FittingData> gone = OnTopOf(fitting);
            gone.Insert(0, fitting);
            foreach (FittingData item in gone)
            {
                room.fittings.Remove(item);
                removed.Add(kit.Find(item.item).label);
            }
        }

        bool IsObstacle(FittingData item) => kit.Find(item.item).mount == Mount.Floor && item.position.y < 0.02f;

        /// <summary>True if a person can walk from every door to every other one.</summary>
        bool IsWalkable(Predicate<FittingData> counts)
        {
            const float step = 0.1f;
            var obstacles = new List<Block>();
            foreach (Block block in blocks)
                if (block.kind == BlockKind.Solid) obstacles.Add(block);
            foreach (FittingData item in room.fittings)
                if (IsObstacle(item) && counts(item))
                    foreach (Bounds box in kit.Find(item.item).boxes) obstacles.Add(Place(box, item.position, item.turn));

            int width = Mathf.FloorToInt((max.x - min.x - 0.9f) / step) + 1, length = Mathf.FloorToInt((max.z - min.z - 0.56f) / step) + 1;
            Vector3 PlaceOf(int cell) => new Vector3(min.x + 0.45f + cell % width * step, 0f, min.z + 0.28f + cell / width * step);
            var free = new bool[width * length];
            for (int i = 0; i < free.Length; i++)
            {
                Block person = Person(PlaceOf(i));
                free[i] = !obstacles.Exists(block => Overlap(person, block));
            }

            // Which doors can be reached from each other?
            int all = 0;
            for (int i = 0; i < 4; i++)
                if (entrances[i].size.sqrMagnitude > 0f) all |= 1 << i;
            var open = new Stack<int>();
            for (int start = 0; start < free.Length; start++)
            {
                if (!free[start]) continue;
                int reached = 0;
                free[start] = false;
                open.Push(start);
                while (open.Count > 0)
                {
                    int cell = open.Pop();
                    Vector3 place = PlaceOf(cell);
                    for (int i = 0; i < 4; i++)
                        if (entrances[i].Contains(place)) reached |= 1 << i;
                    if (cell % width > 0) Visit(cell - 1);
                    if (cell % width < width - 1) Visit(cell + 1);
                    if (cell >= width) Visit(cell - width);
                    if (cell < free.Length - width) Visit(cell + width);
                }
                if (reached == all) return true;
            }
            return all == 0;

            void Visit(int cell)
            {
                if (!free[cell]) return;
                free[cell] = false;
                open.Push(cell);
            }
        }

        static Side WallBehind(FittingData fitting)
        {
            Vector3 behind = Quaternion.Euler(0f, fitting.turn, 0f) * Vector3.back;
            if (Mathf.Abs(behind.x) > Mathf.Abs(behind.z)) return behind.x > 0f ? Side.Right : Side.Left;
            return behind.z > 0f ? Side.Front : Side.Back;
        }

        /// <summary>Moves a piece of furniture to the nearest free place. False if there is none.</summary>
        /// <param name="counts">What is already where it should be.</param>
        /// <param name="keepWalkable">Only where it does not block the way.</param>
        bool PutSomewhere(FittingData fitting, Predicate<FittingData> counts, bool keepWalkable)
        {
            const float step = 0.2f;
            const int mostTries = 60; // checking the way takes a while
            Fitting type = kit.Find(fitting.item);
            var places = new List<(float score, Vector3 position, float turn)>();

            // What stands on it moves along, so it is not in the way.
            List<FittingData> load = OnTopOf(fitting);
            bool Counts(FittingData other) => other != fitting && counts(other) && !load.Contains(other);

            void Try(Vector3 place, float facing, float penalty)
            {
                if (Fits(type, place, facing, Counts)) places.Add(((place - fitting.position).magnitude + penalty, place, facing));
            }

            for (int i = 0; i < 4; i++)
            {
                // Straight against a wall, or as it was
                var wall = (Side)i;
                float facing = TurnFrom(wall);
                bool same = Mathf.Abs(Mathf.DeltaAngle(facing, fitting.turn)) < 1f;
                Vector3 start = fitting.position;
                if (type.mount != Mount.Wall && !type.small) start.y = 0f;
                if (same) Try(Clamp(type, start, facing, wall), facing, 0f);
                for (float x = min.x; x <= max.x; x += step)
                    for (float z = min.z; z <= max.z; z += step)
                        Try(Clamp(type, new Vector3(x, type.mount == Mount.Wall ? start.y : 0f, z), facing, wall), facing, same ? 0f : 0.7f);
            }
            places.Sort((a, b) => a.score.CompareTo(b.score));

            Vector3 position = fitting.position;
            float turn = fitting.turn;
            for (int i = 0; i < places.Count && (!keepWalkable || i < mostTries); i++)
            {
                Move(fitting, places[i].position, places[i].turn);
                if (!keepWalkable || IsWalkable(other => other == fitting || Counts(other))) return true;
                Move(fitting, position, turn);
            }
            return false;
        }
    }
}

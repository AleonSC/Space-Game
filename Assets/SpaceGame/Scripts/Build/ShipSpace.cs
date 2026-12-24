using System;
using System.Collections.Generic;
using UnityEngine;

namespace SpaceGame
{
    /// <summary>
    /// Works out where furniture fits in the ship, and what a line of sight hits. All in ship space and without the
    /// physics engine, so it can be used right after a change.
    /// </summary>
    public sealed class ShipSpace
    {
        const float Tolerance = 0.012f, Cell = BlockGrid.Cell;

        /// <summary>A box that can be turned around its vertical axis.</summary>
        readonly struct Box
        {
            public readonly Vector3 center, half;
            public readonly float turn;

            public Box(Vector3 center, Vector3 half, float turn = 0f)
            {
                this.center = center;
                this.half = half;
                this.turn = turn;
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

        /// <summary>The seat and the consoles in the cockpit.</summary>
        static readonly Box[] CockpitItems =
        {
            new Box(new Vector3(0f, 0.7f, 3.675f), new Vector3(0.4f, 0.7f, 0.425f)),
            new Box(new Vector3(0f, 0.5f, 4.8f), new Vector3(1.3f, 0.5f, 0.2f)),
            new Box(new Vector3(-1.325f, 0.35f, 3.95f), new Vector3(0.375f, 0.35f, 0.85f)),
            new Box(new Vector3(1.325f, 0.35f, 3.95f), new Vector3(0.375f, 0.35f, 0.85f))
        };
        /// <summary>Where the player can go in the cockpit.</summary>
        static readonly Bounds CockpitFloor = new Bounds(new Vector3(0f, 1f, 3.3f), new Vector3(2.6f, 2.4f, 2.6f));

        readonly ShipPlan plan;
        readonly ShipKit kit;

        public ShipSpace(ShipPlan plan, ShipKit kit)
        {
            this.plan = plan;
            this.kit = kit;
        }

        // ---------------------------------------------------------------- Looking

        /// <summary>What a line of sight ends at.</summary>
        public struct Hit
        {
            /// <summary>What was hit: a block, a part or the cockpit. The side is the one that faces the viewer.</summary>
            public Vector3Int cell;
            public int side;
            public Vector3 point;
            public float distance;
            /// <summary>The cell in front of it.</summary>
            public Vector3Int before;
        }

        /// <summary>Looks for blocks, parts and the cockpit. The parts of the cockpit are only in the way from outside.</summary>
        public bool Look(Vector3 from, Vector3 direction, float reach, out Hit hit)
        {
            hit = default;
            Vector3Int cell = BlockGrid.CellAt(from), before = cell;
            bool inside = plan.UseOf(cell) == CellUse.Cockpit;
            int side = Side.Opposite(Side.Towards(direction));
            float distance = 0f;
            while (distance <= reach)
            {
                Vector3 point = from + direction * distance;
                float leaves = Leaves(cell, from, direction, out int exit);
                bool cockpit = plan.UseOf(cell) == CellUse.Cockpit;
                if (inside && !cockpit)
                {
                    // Only the back of the cockpit can be built on from inside. The door is open if there is a floor behind it.
                    if (side != Side.Front) return false;
                    bool throughDoor = plan.CockpitDoor && Mathf.Abs(point.x) < 0.55f && point.y > 0f && point.y < 2.05f;
                    if (!throughDoor)
                    {
                        hit = new Hit { cell = before, side = Side.Back, before = cell, point = point, distance = distance };
                        return true;
                    }
                    inside = false;
                }
                if (!inside)
                {
                    Block block = plan.grid[cell];
                    bool whole = cockpit || block.IsCube || plan.UseOf(cell) == CellUse.Part && plan.PartAt(cell).Type != ShipPart.Tether;
                    if (whole && distance > 0f)
                    {
                        hit = new Hit { cell = cell, side = side, before = before, point = point, distance = distance };
                        return true;
                    }
                    if (block.kind == BlockKind.Slope && LookAtSlope(cell, block, from, direction, distance, leaves, side, before, out hit)) return true;
                    if (block.kind == BlockKind.Ladder || plan.UseOf(cell) == CellUse.Part && plan.PartAt(cell).Type == ShipPart.Tether)
                    {
                        // Thin, so it has to be looked at more or less in the middle
                        int back = block.kind == BlockKind.Ladder ? block.turn : Side.Opposite(plan.PartAt(cell).turn);
                        var box = new Box(BlockGrid.Middle(cell) + (Vector3)Side.Out[back] * (Cell * 0.3f), Vector3.one * (Cell * 0.5f) - Vector3.Scale(Abs(Side.Out[back]), Vector3.one) * (Cell * 0.3f));
                        if (Crosses(box, from, direction, out float near) && near > 0f)
                        {
                            hit = new Hit { cell = cell, side = Side.Opposite(back), before = before, point = from + direction * near, distance = near };
                            return true;
                        }
                    }
                }
                before = cell;
                cell += Side.Out[exit];
                side = Side.Opposite(exit);
                distance = leaves;
                if (!BlockGrid.Limits.Contains(cell) && !Towards(cell, exit)) return false;
            }
            return false;
        }

        static Vector3 Abs(Vector3 value) => new Vector3(Mathf.Abs(value.x), Mathf.Abs(value.y), Mathf.Abs(value.z));

        /// <summary>From outside the limits it can still get into them.</summary>
        static bool Towards(Vector3Int cell, int side)
        {
            int axis = Side.Axis(side);
            return side % 2 == 0 ? cell[axis] <= BlockGrid.Limits.Max[axis] : cell[axis] >= BlockGrid.Limits.min[axis];
        }

        static float Leaves(Vector3Int cell, Vector3 from, Vector3 direction, out int exit)
        {
            float distance = float.MaxValue;
            exit = 0;
            for (int axis = 0; axis < 3; axis++)
            {
                if (Mathf.Abs(direction[axis]) < 0.00001f) continue;
                bool positive = direction[axis] > 0f;
                float at = ((cell[axis] + (positive ? 1 : 0)) * Cell - from[axis]) / direction[axis];
                if (at >= distance) continue;
                distance = at;
                exit = Side.Of(axis, positive);
            }
            return distance;
        }

        static bool LookAtSlope(Vector3Int cell, Block block, Vector3 from, Vector3 direction, float enters, float leaves, int side, Vector3Int before, out Hit hit)
        {
            Slope slope = Slope.All[block.turn];
            Vector3 middle = BlockGrid.Middle(cell), inward = slope.Inward;
            float start = Vector3.Dot(from + direction * enters - middle, inward), end = Vector3.Dot(from + direction * leaves - middle, inward);
            hit = new Hit { cell = cell, side = side, before = before, distance = enters, point = from + direction * enters };
            if (start > 0f) return enters > 0f;
            if (end <= 0f) return false;
            // Crosses the cut on the way. What is built there goes to the open side that is looked at the most.
            hit.distance = Mathf.Lerp(enters, leaves, -start / (end - start));
            hit.point = from + direction * hit.distance;
            int a = Side.Opposite(slope.a), b = Side.Opposite(slope.b);
            hit.side = Vector3.Dot(direction, Side.Out[a]) < Vector3.Dot(direction, Side.Out[b]) ? a : b;
            hit.before = cell + Side.Out[hit.side];
            return true;
        }

        /// <summary>The first piece of furniture in a line of sight, or null.</summary>
        /// <param name="top">The height of what was hit.</param>
        public FittingData Find(Vector3 from, Vector3 direction, Predicate<FittingData> counts, out float distance, out float top)
        {
            FittingData found = null;
            distance = float.MaxValue;
            top = 0f;
            foreach (FittingData fitting in plan.fittings)
            {
                if (!counts(fitting)) continue;
                foreach (Bounds bounds in kit.Find(fitting.item).boxes)
                {
                    Box box = Place(bounds, fitting.position, fitting.turn);
                    if (!Crosses(box, from, direction, out float near) || near >= distance) continue;
                    found = fitting;
                    distance = near;
                    top = box.center.y + box.half.y;
                }
            }
            return found;
        }

        static bool Crosses(Box box, Vector3 from, Vector3 direction, out float near)
        {
            Quaternion back = Quaternion.Euler(0f, -box.turn, 0f);
            return Crosses(box.half, back * (from - box.center), back * direction, out near);
        }

        /// <summary>A box around the origin.</summary>
        /// <param name="half">Half its size.</param>
        public static bool Crosses(Vector3 half, Vector3 from, Vector3 direction, out float near)
        {
            near = 0f;
            float far = float.MaxValue;
            for (int i = 0; i < 3; i++)
            {
                if (Mathf.Abs(direction[i]) < 0.00001f)
                {
                    if (Mathf.Abs(from[i]) > half[i]) return false;
                    continue;
                }
                float a = (-half[i] - from[i]) / direction[i], b = (half[i] - from[i]) / direction[i];
                near = Mathf.Max(near, Mathf.Min(a, b));
                far = Mathf.Min(far, Mathf.Max(a, b));
            }
            return near <= far;
        }

        // ---------------------------------------------------------------- Furniture

        /// <summary>The turn at which something has its back to a side.</summary>
        public static float TurnFrom(int side) => side == Side.Front ? 180f : side == Side.Right ? -90f : side == Side.Back ? 0f : 90f;

        static readonly int[] LevelSides = { Side.Front, Side.Right, Side.Back, Side.Left };

        /// <summary>The side on which there is a wall or something else solid within reach, or -1.</summary>
        public int NearestWall(Vector3 point, float reach)
        {
            int nearest = -1;
            foreach (int side in LevelSides)
            {
                float distance = DistanceToWall(point, side, reach);
                if (distance >= reach) continue;
                reach = distance;
                nearest = side;
            }
            return nearest;
        }

        /// <summary>From a point on the floor.</summary>
        float DistanceToWall(Vector3 point, int side, float reach)
        {
            int axis = Side.Axis(side);
            for (Vector3Int cell = BlockGrid.CellAt(point + Vector3.up * 0.1f) + Side.Out[side]; ; cell += Side.Out[side])
            {
                float distance = side % 2 == 0 ? cell[axis] * Cell - point[axis] : point[axis] - (cell[axis] + 1) * Cell;
                if (distance >= reach || plan.IsSolid(cell)) return Mathf.Min(distance, reach);
            }
        }

        /// <summary>Moves furniture that stands on the floor out of the walls around it, and right up to a wall close behind it.</summary>
        public Vector3 PushOut(Fitting type, Vector3 position, float turn)
        {
            const float close = 0.35f;
            Box box = Place(type.Extent, Vector3.zero, turn);
            Vector3 reach = box.Reach;
            int behind = Side.LevelTowards(Quaternion.Euler(0f, turn, 0f) * Vector3.back);
            bool straight = Mathf.Abs(Mathf.DeltaAngle(turn, TurnFrom(behind))) < 1f;
            foreach (int side in LevelSides)
            {
                int axis = Side.Axis(side);
                float sign = side % 2 == 0 ? 1f : -1f, needed = reach[axis] + box.center[axis] * sign;
                float missing = needed - DistanceToWall(position, side, needed + close);
                if (missing > 0f || missing > -close && side == behind && straight && type.mount == Mount.Floor && !type.small) position[axis] -= sign * missing;
            }
            return position;
        }

        /// <summary>Where something goes that touches a surface, at a point that is looked at.</summary>
        /// <param name="side">The side of the surface.</param>
        public static Vector3 Against(Fitting type, Vector3 point, int side, float turn)
        {
            if (side == Side.Up && type.mount != Mount.Wall) return point;
            Box box = Place(type.Extent, Vector3.zero, turn);
            int axis = Side.Axis(side);
            point[axis] += (side % 2 == 0 ? box.Reach[axis] : -box.Reach[axis]) - box.center[axis];
            return point;
        }

        /// <summary>There is something against it, or in the same place.</summary>
        bool Touches(Fitting type, Vector3 position, float turn, Predicate<FittingData> counts)
        {
            foreach (Bounds bounds in type.boxes)
            {
                Box mine = Place(bounds, position, turn);
                mine = new Box(mine.center, mine.half + Vector3.one * 0.03f, turn);
                if (OverlapsShip(mine) || plan.fittings.Exists(other => counts(other) && OverlapsAny(mine, other))) return true;
            }
            return false;
        }

        /// <param name="counts">Which of the furniture already there is taken into account.</param>
        public bool Fits(Fitting type, Vector3 position, float turn, Predicate<FittingData> counts)
        {
            foreach (Bounds bounds in type.boxes)
            {
                Box mine = Place(bounds, position, turn);
                if (type.mount == Mount.Rug)
                {
                    // Can lie under anything except another rug
                    foreach (FittingData other in plan.fittings)
                        if (counts(other) && kit.Find(other.item).mount == Mount.Rug && OverlapsAny(mine, other)) return false;
                }
                else
                {
                    foreach (FittingData other in plan.fittings)
                        if (counts(other) && kit.Find(other.item).mount != Mount.Rug && OverlapsAny(mine, other)) return false;
                }
                if (OverlapsShip(mine)) return false;
            }
            return true;
        }

        /// <summary>The same, and there is a floor or a wall that it can be on.</summary>
        public bool Holds(Fitting type, Vector3 position, float turn, Predicate<FittingData> counts) =>
            Fits(type, position, turn, counts) && IsSupported(type, position, turn, counts);

        /// <summary>The same for something that is being moved together with what stands on it. Both can be null.</summary>
        public bool Holds(Fitting type, Vector3 position, float turn, FittingData source, List<FittingData> load)
        {
            bool Counts(FittingData other) => other != source && (load == null || !load.Contains(other));
            if (!Holds(type, position, turn, Counts)) return false;
            if (load == null) return true;
            foreach (FittingData item in load)
            {
                FittingData moved = item.Copy();
                Carry(moved, source, position, turn);
                if (!Fits(kit.Find(item.item), moved.position, moved.turn, Counts)) return false;
            }
            return true;
        }

        bool IsSupported(Fitting type, Vector3 position, float turn, Predicate<FittingData> counts)
        {
            Quaternion rotation = Quaternion.Euler(0f, turn, 0f);
            Bounds extent = type.Extent;
            if (type.mount == Mount.Wall)
            {
                // The middle and the corners have to be against something
                int behind = Side.LevelTowards(rotation * Vector3.back);
                foreach (float x in new[] { extent.min.x + 0.03f, extent.center.x, extent.max.x - 0.03f })
                    foreach (float y in new[] { extent.min.y + 0.03f, extent.center.y, extent.max.y - 0.03f })
                    {
                        Vector3 point = position + rotation * new Vector3(x, y, -0.05f);
                        if (behind == Side.Front && plan.IsCockpitBack(point)) continue;
                        Block block = plan.grid[BlockGrid.CellAt(point)];
                        if (block.kind == BlockKind.Glass || !block.Closes(Side.Opposite(behind))) return false;
                    }
                return true;
            }

            if (type.small && position.y > 0.02f)
                foreach (FittingData other in plan.fittings)
                    if (counts(other) && kit.Find(other.item).mount == Mount.Floor && Mathf.Abs(HeightUnder(position, other) - position.y) < 0.03f) return true;
            int held = 0;
            Vector3 middle = extent.center, half = extent.extents * 0.85f;
            for (int i = 0; i < 5; i++)
            {
                Vector3 offset = i == 4 ? Vector3.zero : new Vector3(i % 2 == 0 ? half.x : -half.x, 0f, i / 2 == 0 ? half.z : -half.z);
                Vector3 point = position + rotation * new Vector3(middle.x + offset.x, -0.05f, middle.z + offset.z);
                bool floor = Mathf.Abs(position.y / Cell - Mathf.Round(position.y / Cell)) < 0.02f && plan.grid[BlockGrid.CellAt(point)].Closes(Side.Up);
                if (floor) held++;
                else if (i == 4) return false;
            }
            return held >= 4;
        }

        bool OverlapsShip(Box mine)
        {
            Vector3 reach = mine.Reach - Vector3.one * Tolerance;
            CellBox cells = CellBox.Between(BlockGrid.CellAt(mine.center - reach), BlockGrid.CellAt(mine.center + reach));
            foreach (Vector3Int cell in cells.Cells)
            {
                CellUse use = plan.UseOf(cell);
                if (use != CellUse.Cockpit && !plan.grid[cell].Solid && (use != CellUse.Part || plan.PartAt(cell).Type == ShipPart.Tether) && plan.grid[cell].kind != BlockKind.Ladder) continue;
                if (Overlap(mine, new Box(BlockGrid.Middle(cell), Vector3.one * (Cell * 0.5f)))) return true;
            }
            return false;
        }

        bool OverlapsAny(Box mine, FittingData other)
        {
            foreach (Bounds box in kit.Find(other.item).boxes)
                if (Overlap(mine, Place(box, other.position, other.turn))) return true;
            return false;
        }

        /// <summary>Furniture is in this cell.</summary>
        public bool IsFurnished(Vector3Int cell)
        {
            var box = new Box(BlockGrid.Middle(cell), Vector3.one * (Cell * 0.5f));
            return plan.fittings.Exists(item => OverlapsAny(box, item));
        }

        // ---------------------------------------------------------------- The player

        static Box Person(Vector3 feet) => new Box(feet + Vector3.up * 0.88f, new Vector3(0.29f, 0.85f, 0.29f));

        /// <summary>True if there is space for a person.</summary>
        public bool CanStand(Vector3 feet)
        {
            Box person = Person(feet);
            foreach (FittingData other in plan.fittings)
                if (kit.Find(other.item).mount != Mount.Rug && OverlapsAny(person, other)) return false;
            if (feet.z > ShipPlan.CockpitRear + 0.35f)
                return CockpitFloor.Contains(feet) && !Array.Exists(CockpitItems, item => Overlap(person, item));
            Vector3 reach = person.half - Vector3.one * 0.05f;
            CellBox cells = CellBox.Between(BlockGrid.CellAt(person.center - reach), BlockGrid.CellAt(person.center + reach));
            foreach (Vector3Int cell in cells.Cells)
            {
                CellUse use = plan.UseOf(cell);
                bool passage = use == CellUse.Cockpit && plan.CockpitDoor || use == CellUse.Part && plan.PartAt(cell).Type.cuts;
                if (plan.grid[cell].Solid || (use == CellUse.Cockpit || use == CellUse.Part) && !passage) return false;
            }
            return true;
        }

        public static bool IsOn(Vector3Int cell, Vector3 feet) => Overlap(new Box(BlockGrid.Middle(cell), Vector3.one * (Cell * 0.5f)), Person(feet));

        public static bool IsOn(Fitting type, Vector3 position, float turn, Vector3 feet)
        {
            if (type.mount != Mount.Floor) return false;
            foreach (Bounds box in type.boxes)
                if (Overlap(Place(box, position, turn), Person(feet))) return true;
            return false;
        }

        static Box Place(Bounds box, Vector3 position, float turn) =>
            new Box(position + Quaternion.Euler(0f, turn, 0f) * box.center, box.extents, turn);

        static bool Overlap(Box a, Box b)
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

        static float Width(Box box, Vector3 along)
        {
            along = Quaternion.Euler(0f, -box.turn, 0f) * along;
            return Mathf.Abs(along.x) * box.half.x + Mathf.Abs(along.z) * box.half.z;
        }

        // ---------------------------------------------------------------- Things on top of things

        /// <summary>The small items that stand on a piece of furniture.</summary>
        public List<FittingData> OnTopOf(FittingData support) => plan.fittings.FindAll(item =>
            item != support && kit.Find(item.item).small && kit.Find(support.item).mount == Mount.Floor &&
            item.position.y > support.position.y + 0.02f && Mathf.Abs(HeightUnder(item.position, support) - item.position.y) < 0.03f);

        /// <summary>The top of <paramref name="support"/> under a place, or below everything if it is not above it.</summary>
        float HeightUnder(Vector3 position, FittingData support)
        {
            float height = float.MinValue;
            foreach (Bounds bounds in kit.Find(support.item).boxes)
            {
                Box box = Place(bounds, support.position, support.turn);
                Vector3 offset = Quaternion.Euler(0f, -box.turn, 0f) * (position - box.center);
                float top = box.center.y + box.half.y;
                if (Mathf.Abs(offset.x) <= box.half.x && Mathf.Abs(offset.z) <= box.half.z && top <= position.y + 0.03f)
                    height = Mathf.Max(height, top);
            }
            return height;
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

        /// <summary>
        /// Lets small items down onto the floor if what they stood on is gone, and removes furniture that has nothing to
        /// stand on or hang from any more. The names of what was removed are added to <paramref name="removed"/>.
        /// </summary>
        /// <param name="clipping">Leaves furniture where it is, as long as it touches something.</param>
        public void Tidy(bool clipping, List<string> removed)
        {
            var settled = new HashSet<FittingData>();
            var left = new List<FittingData>(plan.fittings);
            left.Sort((a, b) => a.free != b.free ? a.free.CompareTo(b.free) : a.position.y.CompareTo(b.position.y));
            // Free ones can be held by something above them, so until nothing more has a hold
            for (int before = -1; before != left.Count;)
            {
                before = left.Count;
                left.RemoveAll(item =>
                {
                    if (!Settles(item)) return false;
                    settled.Add(item);
                    return true;
                });
            }

            foreach (FittingData item in left)
            {
                Fitting type = kit.Find(item.item);
                Vector3 lower = item.position;
                int height = Mathf.FloorToInt(lower.y / Cell + 0.01f);
                for (int down = 0; down < 4 && type.small && !settled.Contains(item); down++)
                {
                    lower.y = (height - down) * Cell;
                    if (!Stands(type, lower, item.turn)) continue;
                    item.position = lower;
                    settled.Add(item);
                }
                if (settled.Contains(item)) continue;
                plan.fittings.Remove(item);
                removed.Add(type.label);
            }
            // Some may have a place of their own again
            foreach (FittingData item in plan.fittings)
                if (item.free && Holds(kit.Find(item.item), item.position, item.turn, other => other != item)) item.free = false;

            bool Settles(FittingData item)
            {
                Fitting type = kit.Find(item.item);
                if (!item.free && Stands(type, item.position, item.turn)) return true;
                if (!item.free && !clipping || !Touches(type, item.position, item.turn, settled.Contains)) return false;
                item.free = true;
                return true;
            }

            // What is free is not in the way of the others
            bool Stands(Fitting type, Vector3 position, float turn) =>
                Fits(type, position, turn, other => settled.Contains(other) && !other.free) && IsSupported(type, position, turn, settled.Contains);
        }
    }
}

using System.Collections.Generic;
using UnityEngine;

namespace SpaceGame
{
    /// <summary>Works out where neon strips can be, and which one the player looks at. All in ship space.</summary>
    public sealed class StripSpace
    {
        const float Cell = BlockGrid.Cell, Step = 0.125f, Shortest = 0.05f;
        /// <summary>A line that is this close to straight becomes straight, compared with its length.</summary>
        const float Straight = 0.2f;

        readonly ShipPlan plan;

        public StripSpace(ShipPlan plan) => this.plan = plan;

        // ---------------------------------------------------------------- Drawing

        /// <summary>
        /// The closest place where a strip can begin. These are on a grid, but not quite at the edges of a block, so that
        /// strips lie in the corners of a room and not in the wall next to it.
        /// </summary>
        public static Vector3 Snap(Vector3 point, int side)
        {
            for (int i = 0; i < 3; i++)
            {
                float edge = Mathf.Floor(point[i] / Cell) * Cell;
                point[i] = i == Side.Axis(side) ? Mathf.Round(point[i] / Cell) * Cell
                    : edge + Mathf.Clamp(Mathf.Round((point[i] - edge) / Step) * Step, StripData.HalfWidth, Cell - StripData.HalfWidth);
            }
            return point;
        }

        /// <summary>Where a line ends that is drawn from one place towards another.</summary>
        public static Vector3 End(Vector3 start, Vector3 towards, int side)
        {
            Vector3 end = Snap(towards, side);
            int axis = Side.Axis(side), one = (axis + 1) % 3, two = (axis + 2) % 3;
            end[axis] = start[axis];
            float a = Mathf.Abs(end[one] - start[one]), b = Mathf.Abs(end[two] - start[two]);
            if (a < b * Straight) end[one] = start[one];
            else if (b < a * Straight) end[two] = start[two];
            return end;
        }

        /// <summary>Adds strips. They take the place of others along the same line.</summary>
        public void Add(IEnumerable<StripData> strips)
        {
            foreach (StripData strip in strips)
            {
                for (int i = plan.strips.Count - 1; i >= 0; i--)
                {
                    List<StripData> rest = Without(plan.strips[i], strip);
                    if (rest == null) continue;
                    plan.strips.RemoveAt(i);
                    plan.strips.AddRange(rest);
                }
                plan.strips.Add(strip);
            }
        }

        /// <summary>What is left of a strip when another one is built over it. Null if that is not on the same line.</summary>
        static List<StripData> Without(StripData old, StripData strip)
        {
            float length = strip.Length;
            Vector3 way = (strip.to - strip.from) / length;
            float a = Vector3.Dot(old.from - strip.from, way), b = Vector3.Dot(old.to - strip.from, way);
            if (old.side != strip.side || (strip.from + way * a - old.from).magnitude > 0.01f || (strip.from + way * b - old.to).magnitude > 0.01f) return null;
            float low = Mathf.Min(a, b), high = Mathf.Max(a, b);
            if (high < 0.001f || low > length - 0.001f) return null; // only touches it
            const float gap = StripData.HalfWidth * 2f;
            var rest = new List<StripData>();
            if (low < -gap - Shortest) rest.Add(old.Between(strip.from + way * low, strip.from - way * gap));
            if (high > length + gap + Shortest) rest.Add(old.Between(strip.to + way * gap, strip.from + way * high));
            return rest;
        }

        // ---------------------------------------------------------------- Holding on

        /// <summary>The pieces of a strip that lie on the surface of a block and that nothing is built over.</summary>
        public List<StripData> Cut(StripData strip)
        {
            Vector3 way = strip.to - strip.from;
            float length = way.magnitude;
            var pieces = new List<StripData>();
            // It can only change where the strip goes from one cell to the next, and at the door of the cockpit
            var places = new List<float> { 0f, 1f };
            for (int i = 0; i < 3; i++)
            {
                if (i == Side.Axis(strip.side) || Mathf.Abs(way[i]) < 0.001f) continue;
                float low = Mathf.Min(strip.from[i], strip.to[i]), high = Mathf.Max(strip.from[i], strip.to[i]);
                for (int edge = Mathf.CeilToInt(low / Cell); edge * Cell < high; edge++) places.Add((edge * Cell - strip.from[i]) / way[i]);
                if (strip.side != Side.Back) continue;
                foreach (float edge in i == 0 ? new[] { -ShipPlan.CockpitDoorWidth, ShipPlan.CockpitDoorWidth } : new[] { ShipPlan.CockpitDoorHeight })
                    if (edge > low && edge < high) places.Add((edge - strip.from[i]) / way[i]);
            }
            places.Sort();
            for (int i = places.Count - 2; i > 0; i--)
                if ((places[i + 1] - places[i]) * length < 0.001f || places[i] * length < 0.001f) places.RemoveAt(i);

            float start = -1f;
            for (int i = 1; i < places.Count; i++)
            {
                bool held = IsHeld(strip.from + way * ((places[i - 1] + places[i]) * 0.5f), strip.side), last = i == places.Count - 1;
                if (held && start < 0f) start = places[i - 1];
                if (start < 0f || held && !last) continue;
                // Its ends stick out a little
                float end = held ? places[i] : places[i - 1], margin = StripData.HalfWidth / length;
                if (start > 0f) start += margin;
                if (end < 1f) end -= margin;
                if ((end - start) * length >= Shortest) pieces.Add(strip.Between(strip.from + way * start, strip.from + way * end));
                start = -1f;
            }
            return pieces;
        }

        /// <summary>Whether that is the whole strip, and not cut.</summary>
        public static bool IsWhole(StripData strip, List<StripData> pieces) => pieces.Count == 1 && pieces[0].Length > strip.Length - 0.001f;

        bool IsHeld(Vector3 point, int side)
        {
            Vector3 outward = (Vector3)Side.Out[side] * 0.1f;
            Vector3Int front = BlockGrid.CellAt(point + outward);
            if (!plan.grid[BlockGrid.CellAt(point - outward)].Closes(side) && !(side == Side.Back && plan.IsCockpitBack(point - outward))) return false;
            CellUse use = plan.UseOf(front);
            return !plan.grid[front].Closes(Side.Opposite(side)) && use != CellUse.Cockpit && (use != CellUse.Part || plan.PartAt(front).Type == ShipPart.Tether);
        }

        /// <summary>Some of it is on or in something solid.</summary>
        public bool Touches(StripData strip)
        {
            Vector3 outward = (Vector3)Side.Out[strip.side] * 0.1f;
            int steps = Mathf.CeilToInt(strip.Length / 0.1f);
            for (int i = 0; i <= steps; i++)
            {
                Vector3 point = Vector3.Lerp(strip.from, strip.to, (float)i / steps);
                if (plan.IsSolid(BlockGrid.CellAt(point - outward)) || plan.IsSolid(BlockGrid.CellAt(point + outward))) return true;
            }
            return false;
        }

        /// <summary>Takes away what has nothing to hold on to any more, or something in front of it.</summary>
        /// <param name="clipping">Leaves them as long as they touch something.</param>
        public void Tidy(bool clipping, List<string> removed)
        {
            var kept = new List<StripData>();
            bool gone = false;
            foreach (StripData strip in plan.strips)
            {
                List<StripData> pieces = Cut(strip);
                bool whole = IsWhole(strip, pieces);
                strip.free = !whole && (strip.free || clipping) && Touches(strip);
                if (whole || strip.free) kept.Add(strip);
                else kept.AddRange(pieces);
                gone |= !strip.free && pieces.Count == 0;
            }
            plan.strips.Clear();
            plan.strips.AddRange(kept);
            if (gone) removed.Add("Neon");
        }

        // ---------------------------------------------------------------- Looking

        /// <summary>The first strip in a line of sight, or null.</summary>
        public StripData Find(Vector3 from, Vector3 direction, out float distance)
        {
            StripData found = null;
            distance = float.MaxValue;
            foreach (StripData strip in plan.strips)
            {
                // A little larger than it is, to be easier to look at
                Quaternion back = Quaternion.Inverse(Quaternion.LookRotation(strip.to - strip.from, Side.Out[strip.side]));
                var half = new Vector3(StripData.HalfWidth + 0.025f, 0.03f, strip.Length * 0.5f + StripData.HalfWidth);
                if (!ShipSpace.Crosses(half, back * (from - (strip.from + strip.to) * 0.5f), back * direction, out float near) || near >= distance) continue;
                found = strip;
                distance = near;
            }
            return found;
        }

        /// <summary>This strip and all of the same colour that it is joined to, also around corners.</summary>
        public List<StripData> Joined(StripData strip)
        {
            var joined = new List<StripData> { strip };
            for (int i = 0; i < joined.Count; i++)
                foreach (StripData other in plan.strips)
                    if (other.color == strip.color && !joined.Contains(other) && Meet(joined[i], other)) joined.Add(other);
            return joined;
        }

        static bool Meet(StripData a, StripData b) => IsAt(a.from, b) || IsAt(a.to, b) || IsAt(b.from, a) || IsAt(b.to, a);

        static bool IsAt(Vector3 point, StripData strip)
        {
            Vector3 way = strip.to - strip.from;
            float along = Mathf.Clamp01(Vector3.Dot(point - strip.from, way) / way.sqrMagnitude);
            return (strip.from + way * along - point).magnitude < 0.06f;
        }
    }
}

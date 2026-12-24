using System.Collections.Generic;
using UnityEngine;

namespace SpaceGame
{
    /// <summary>
    /// The floor that can be reached on foot from the cockpit, on the same deck, and the way over it. All in ship space.
    /// Worked out from the plan, so it has to be made again after a change.
    /// </summary>
    public sealed class ShipWalk
    {
        /// <summary>Behind the pilot's seat.</summary>
        static readonly Vector3Int Start = new Vector3Int(0, 0, 5);
        static readonly int[] Ways = { Side.Right, Side.Left, Side.Front, Side.Back };

        readonly ShipPlan plan;
        readonly ShipSpace space;
        readonly HashSet<Vector3Int> cells = new HashSet<Vector3Int> { Start };
        readonly List<Vector3> spots = new List<Vector3>();

        /// <summary>Good places to stand, out of the way of the doors. There is always at least one.</summary>
        public IReadOnlyList<Vector3> Spots => spots;

        public ShipWalk(ShipPlan plan, ShipSpace space)
        {
            this.plan = plan;
            this.space = space;
            var next = new Queue<Vector3Int>();
            next.Enqueue(Start);
            while (next.Count > 0)
            {
                Vector3Int cell = next.Dequeue();
                foreach (int way in Ways)
                {
                    Vector3Int beyond = cell + Side.Out[way];
                    if (!cells.Contains(beyond) && CanWalk(beyond) && cells.Add(beyond)) next.Enqueue(beyond);
                }
            }
            foreach (Vector3Int cell in cells)
                if (!IsAtDoor(cell)) spots.Add(Floor(cell));
            if (spots.Count == 0) spots.Add(Floor(Start));
        }

        static Vector3 Floor(Vector3Int cell) => BlockGrid.Middle(cell) + Vector3.down * (BlockGrid.Cell * 0.5f);

        static Vector3Int CellOf(Vector3 feet) => BlockGrid.CellAt(feet + Vector3.up * 0.1f);

        bool CanWalk(Vector3Int cell)
        {
            CellUse use = plan.UseOf(cell);
            if (use == CellUse.Part && plan.PartAt(cell).Type != ShipPart.Door || !plan.grid[cell].Empty) return false;
            if (IsCockpitDoorway(cell) && (cell.x < -1 || cell.x > 0)) return false; // the wall beside the door
            bool floor = use == CellUse.Cockpit || plan.grid[cell + Vector3Int.down].Closes(Side.Up);
            return floor && space.CanStand(Floor(cell));
        }

        /// <summary>In line with the wall at the back of the cockpit.</summary>
        bool IsCockpitDoorway(Vector3Int cell) => cell.z == ShipPlan.Cockpit[0].min.z && plan.UseOf(cell) == CellUse.Cockpit;

        bool IsDoorway(Vector3Int cell) => IsCockpitDoorway(cell) || plan.UseOf(cell) == CellUse.Part;

        bool IsAtDoor(Vector3Int cell)
        {
            if (IsDoorway(cell)) return true;
            foreach (int way in Ways)
            {
                Vector3Int next = cell + Side.Out[way];
                // The airlock counts too, although the way doesn't go in there
                if (IsDoorway(next) && (cells.Contains(next) || plan.UseOf(next) == CellUse.Part)) return true;
            }
            return false;
        }

        public bool CanReach(Vector3 feet) => cells.Contains(CellOf(feet)) && space.CanStand(feet);

        /// <summary>The nearest good place to stand.</summary>
        /// <param name="avoid">Somebody else is here.</param>
        public Vector3 Nearest(Vector3 feet, Vector3 avoid)
        {
            Vector3 nearest = spots[0];
            float least = float.MaxValue;
            foreach (Vector3 spot in spots)
            {
                float distance = (spot - feet).sqrMagnitude + ((spot - avoid).sqrMagnitude < 0.8f ? 1000f : 0f);
                if (distance >= least) continue;
                least = distance;
                nearest = spot;
            }
            return nearest;
        }

        /// <summary>The corners of the way to a place, which is the last one. Empty if there is no way.</summary>
        public List<Vector3> Path(Vector3 from, Vector3 to)
        {
            var route = new List<Vector3>();
            Vector3Int start = CellOf(from), end = CellOf(to);
            if (!cells.Contains(start) || !cells.Contains(end)) return route;

            // Searches from the end, so that every cell knows the next one
            var towards = new Dictionary<Vector3Int, Vector3Int> { [end] = end };
            var next = new Queue<Vector3Int>();
            next.Enqueue(end);
            while (next.Count > 0 && !towards.ContainsKey(start))
            {
                Vector3Int cell = next.Dequeue();
                foreach (int way in Ways)
                {
                    Vector3Int beyond = cell + Side.Out[way];
                    if (cells.Contains(beyond) && towards.TryAdd(beyond, cell)) next.Enqueue(beyond);
                }
            }
            if (!towards.ContainsKey(start)) return route;

            var points = new List<(Vector3 place, bool keep)>();
            for (Vector3Int cell = start; cell != end;)
            {
                if (!IsDoorway(cell))
                {
                    if (cell != start) points.Add((Floor(cell), false));
                    cell = towards[cell];
                    continue;
                }
                // Straight through the middle of a door
                Vector3Int beyond = cell;
                while (IsDoorway(beyond) && beyond != end) beyond = towards[beyond];
                Vector3 middle = DoorMiddle(cell, out Vector3 along);
                along *= Mathf.Sign(Vector3.Dot(along, beyond - cell)) * BlockGrid.Cell;
                if (cell != start && space.CanStand(middle - along)) points.Add((middle - along, true));
                points.Add((middle, true));
                if (space.CanStand(middle + along)) points.Add((middle + along, true));
                cell = beyond;
            }
            points.Add((to, true));

            // Cuts the corners where there is space
            Vector3 at = from;
            for (int i = 0; i < points.Count; i++)
            {
                int furthest = i;
                for (int j = i; !points[j].keep;)
                    if (IsClear(at, points[++j].place)) furthest = j;
                i = furthest;
                at = points[i].place;
                route.Add(at);
            }
            return route;
        }

        Vector3 DoorMiddle(Vector3Int cell, out Vector3 along)
        {
            along = Vector3.forward;
            if (IsCockpitDoorway(cell)) return new Vector3(0f, 0f, ShipPlan.CockpitRear + 0.06f);
            PartData door = plan.PartAt(cell);
            if (door.turn % 2 == 1) along = Vector3.right;
            Vector3 middle = door.Box.Middle;
            middle.y = cell.y * BlockGrid.Cell;
            return middle;
        }

        bool IsClear(Vector3 from, Vector3 to)
        {
            int steps = Mathf.CeilToInt((to - from).magnitude / 0.2f);
            for (int i = 1; i < steps; i++)
            {
                Vector3 place = Vector3.Lerp(from, to, (float)i / steps);
                if (IsDoorway(CellOf(place)) || !CanReach(place)) return false;
            }
            return true;
        }
    }
}

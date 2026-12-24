using System.Collections.Generic;
using UnityEngine;

namespace SpaceGame
{
    /// <summary>
    /// Finds out which parts of the ship keep their air. Space gets into every cell it can reach from outside. Whole
    /// blocks and the whole sides of slopes stop it. Doors and the airlock do too, so a hole empties only one room.
    /// </summary>
    public sealed class ShipAir
    {
        const byte Closed = 63, NoEntry = 64;
        /// <summary>With the ship in this many directions, a place counts as in it.</summary>
        const int Inside = 5;

        /// <summary>The ship and one more cell around it.</summary>
        readonly CellBox limits;
        /// <summary>To the next cell on each side.</summary>
        readonly int[] steps;
        /// <summary>For each cell which sides are closed (a bit for each), and if nothing can be in it at all.</summary>
        readonly byte[] walls;
        /// <summary>Space is in it.</summary>
        readonly bool[] open;

        public ShipAir(ShipPlan plan)
        {
            CellBox ship = plan.grid.Extent();
            Vector3Int min = ship.min, max = ship.Max;
            foreach (CellBox box in plan.Sealed)
            {
                min = Vector3Int.Min(min, box.min);
                max = Vector3Int.Max(max, box.Max);
            }
            limits = CellBox.Between(min - Vector3Int.one, max + Vector3Int.one);
            Vector3Int size = limits.size;
            steps = new[] { 1, -1, size.x, -size.x, size.x * size.y, -size.x * size.y };
            walls = new byte[size.x * size.y * size.z];
            open = new bool[walls.Length];
            foreach (var (cell, block) in plan.grid.All)
            {
                int index = Index(cell);
                if (block.IsCube) walls[index] = Closed | NoEntry;
                else if (block.kind == BlockKind.Slope) walls[index] = (byte)(1 << Slope.All[block.turn].a | 1 << Slope.All[block.turn].b);
            }
            foreach (CellBox box in plan.Sealed)
                foreach (Vector3Int cell in box.Cells) walls[Index(cell)] = Closed | NoEntry;

            // The outermost cells are empty and next to each other
            var next = new Stack<int>();
            Enter(0, next);
            while (next.Count > 0)
            {
                int cell = next.Pop();
                for (int side = 0; side < 6; side++)
                    if (CanPass(cell, side)) Enter(cell + steps[side], next);
            }
        }

        void Enter(int cell, Stack<int> next)
        {
            if (open[cell] || (walls[cell] & NoEntry) != 0) return;
            open[cell] = true;
            next.Push(cell);
        }

        bool CanPass(int cell, int side) =>
            (walls[cell] >> side & 1) == 0 && !IsEdge(cell, side) && (walls[cell + steps[side]] >> Side.Opposite(side) & 1) == 0;

        int Index(Vector3Int cell)
        {
            Vector3Int offset = cell - limits.min;
            return offset.x + limits.size.x * (offset.y + limits.size.y * offset.z);
        }

        Vector3Int CellOf(int index)
        {
            int layer = index / limits.size.x;
            return limits.min + new Vector3Int(index % limits.size.x, layer % limits.size.y, layer / limits.size.y);
        }

        /// <summary>There are no more cells on this side.</summary>
        bool IsEdge(int index, int side)
        {
            int axis = Side.Axis(side), layer = index / limits.size.x;
            int at = axis == 0 ? index % limits.size.x : axis == 1 ? layer % limits.size.y : layer / limits.size.y;
            return at == (side % 2 == 0 ? limits.size[axis] - 1 : 0);
        }

        /// <summary>There is nothing but space in this cell.</summary>
        public bool IsOpen(Vector3Int cell) => !limits.Contains(cell) || open[Index(cell)];

        /// <param name="place">In ship space.</param>
        public bool CanBreathe(Vector3 place) => !IsOpen(BlockGrid.CellAt(place));

        /// <summary>
        /// Where the air gets out of the room around a place. Follows the shortest way out to the last cell that still
        /// has the ship around it. False if there is air, or no room.
        /// </summary>
        public bool FindLeak(Vector3 place, out Vector3 hole)
        {
            hole = default;
            Vector3Int start = BlockGrid.CellAt(place);
            if (!limits.Contains(start) || !IsOpen(start) || Around(start) < Inside) return false;

            var from = new Dictionary<int, int> { [Index(start)] = -1 };
            var next = new Queue<int>();
            next.Enqueue(Index(start));
            while (next.Count > 0)
            {
                int cell = next.Dequeue();
                if (Around(CellOf(cell)) <= 3)
                {
                    // Out. Back to where the ship begins.
                    while (Around(CellOf(cell)) < Inside) cell = from[cell];
                    hole = BlockGrid.Middle(CellOf(cell));
                    return true;
                }
                for (int side = 0; side < 6; side++)
                {
                    if (!CanPass(cell, side)) continue;
                    int beyond = cell + steps[side];
                    if (from.ContainsKey(beyond) || (walls[beyond] & NoEntry) != 0) continue;
                    from[beyond] = cell;
                    next.Enqueue(beyond);
                }
            }
            return false;
        }

        /// <summary>In how many of the six directions there is a part of the ship.</summary>
        int Around(Vector3Int cell)
        {
            int count = 0;
            foreach (Vector3Int side in Side.Out)
                for (Vector3Int at = cell + side; limits.Contains(at); at += side)
                {
                    if (walls[Index(at)] == 0) continue;
                    count++;
                    break;
                }
            return count;
        }
    }
}

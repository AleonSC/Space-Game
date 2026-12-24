using System.Collections.Generic;
using UnityEngine;

namespace SpaceGame
{
    /// <summary>The rough shape of the ship, for flying: a few boxes in ship space.</summary>
    public sealed class HullShape
    {
        public readonly List<Bounds> boxes = new List<Bounds>();
        /// <summary>The corners that touch the ground first, however the ship is turned.</summary>
        public readonly List<Vector3> corners = new List<Vector3>();
        /// <summary>Around everything, but without the landing legs.</summary>
        public readonly Bounds whole;

        public HullShape(ShipPlan plan)
        {
            // What is in each cube of 2 m
            var cubes = new Dictionary<Vector3Int, Bounds>();
            void Fill(CellBox box)
            {
                foreach (Vector3Int cell in box.Cells)
                {
                    var cube = new Vector3Int(cell.x >> 2, cell.y >> 2, cell.z >> 2);
                    var bounds = new Bounds(BlockGrid.Middle(cell), Vector3.one * BlockGrid.Cell);
                    if (cubes.TryGetValue(cube, out Bounds there)) bounds.Encapsulate(there);
                    cubes[cube] = bounds;
                }
            }
            foreach (CellBox box in ShipPlan.Cockpit) Fill(box);
            foreach (PartData part in plan.parts)
                if (part.Type != ShipPart.Leg && part.Type != ShipPart.Tether) Fill(part.Box);
            foreach (var (cell, block) in plan.grid.All)
                if (block.Solid) Fill(new CellBox(cell, Vector3Int.one));

            whole = new Bounds(BlockGrid.Middle(ShipPlan.Cockpit[0].min), Vector3.zero);
            foreach (Bounds cube in cubes.Values) whole.Encapsulate(cube);

            // Merge cubes next to each other
            var left = new List<Vector3Int>(cubes.Keys);
            left.Sort((a, b) => a.z != b.z ? a.z - b.z : a.y != b.y ? a.y - b.y : a.x - b.x);
            foreach (Vector3Int start in left)
            {
                if (!cubes.ContainsKey(start)) continue;
                var box = new CellBox(start, Vector3Int.one);
                foreach (int axis in new[] { 2, 0, 1 })
                    while (true)
                    {
                        CellBox layer = box;
                        layer.min[axis] += box.size[axis];
                        layer.size[axis] = 1;
                        bool all = true;
                        foreach (Vector3Int cube in layer.Cells) all &= cubes.ContainsKey(cube);
                        if (!all) break;
                        box.size[axis]++;
                    }
                Bounds merged = cubes[start];
                foreach (Vector3Int cube in box.Cells)
                {
                    merged.Encapsulate(cubes[cube]);
                    cubes.Remove(cube);
                }
                boxes.Add(merged);
            }
            FindCorners();
        }

        void FindCorners()
        {
            for (int x = -1; x <= 1; x++)
                for (int y = -1; y <= 1; y++)
                    for (int z = -1; z <= 1; z++)
                    {
                        // The furthest corner in this direction
                        var direction = new Vector3(x + 0.01f, y + 0.02f, z + 0.03f);
                        float furthest = float.MinValue;
                        Vector3 corner = default;
                        foreach (Bounds box in boxes)
                        {
                            Vector3 half = box.extents;
                            Vector3 candidate = box.center + new Vector3(direction.x > 0f ? half.x : -half.x, direction.y > 0f ? half.y : -half.y, direction.z > 0f ? half.z : -half.z);
                            float distance = Vector3.Dot(candidate, direction);
                            if (distance <= furthest) continue;
                            furthest = distance;
                            corner = candidate;
                        }
                        if (!corners.Contains(corner)) corners.Add(corner);
                    }
        }
    }
}

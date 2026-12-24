using System.Collections.Generic;
using UnityEngine;

namespace SpaceGame
{
    /// <summary>
    /// The blocks of the ship as the player sees them and bumps into them. They are split into large cubes, so that a
    /// change only has to rebuild what is close to it.
    /// </summary>
    public class BlockView : MonoBehaviour
    {
        /// <summary>In cells.</summary>
        const int ChunkSize = 16;
        const int MostLights = 48;
        const float LightSpacing = 1.6f, LampDistance = 0.9f;
        static readonly int EmissionColor = Shader.PropertyToID("_EmissionColor");

        public ShipKit kit;
        [Tooltip("Copied for every lamp.")]
        public Light lamp;

        readonly Dictionary<Vector3Int, GameObject> chunks = new Dictionary<Vector3Int, GameObject>();
        readonly Dictionary<int, Material> lampMaterials = new Dictionary<int, Material>();
        readonly Dictionary<(int turn, int length), Mesh> slopeShapes = new Dictionary<(int, int), Mesh>();
        readonly List<Light> lamps = new List<Light>();
        ShipPlan plan;
        float level = 1f;

        /// <summary>Shows a whole ship, instead of what there was.</summary>
        public void Show(ShipPlan plan)
        {
            this.plan = plan;
            chunks.Clear();
            for (int i = transform.childCount - 1; i >= 0; i--) Discard(transform.GetChild(i).gameObject);
            var needed = new HashSet<Vector3Int>();
            foreach (var (cell, _) in plan.grid.All) needed.Add(ChunkOf(cell));
            foreach (Vector3Int chunk in needed) Build(chunk);
        }

        /// <summary>Shows changes in some cells.</summary>
        public void Refresh(IEnumerable<Vector3Int> cells)
        {
            var needed = new HashSet<Vector3Int>();
            foreach (Vector3Int cell in cells)
            {
                needed.Add(ChunkOf(cell));
                foreach (Vector3Int side in Side.Out) needed.Add(ChunkOf(cell + side)); // may show a side that was hidden
            }
            foreach (Vector3Int chunk in needed) Build(chunk);
        }

        static Vector3Int ChunkOf(Vector3Int cell) => new Vector3Int(cell.x >> 4, cell.y >> 4, cell.z >> 4);

        void Build(Vector3Int chunk)
        {
            if (chunks.TryGetValue(chunk, out GameObject old)) Discard(old);
            chunks.Remove(chunk);

            var box = new CellBox(chunk * ChunkSize, Vector3Int.one * ChunkSize);
            var mesh = new BlockMesh(LookOf);
            foreach (Vector3Int cell in box.Cells) mesh.Add(cell, plan.grid[cell], at => plan.grid[at]);
            if (mesh.Empty) return;

            var view = new GameObject("Blocks", typeof(MeshFilter), typeof(MeshRenderer));
            view.transform.SetParent(transform, false);
            view.GetComponent<MeshFilter>().sharedMesh = mesh.ToMesh("Blocks");
            view.GetComponent<MeshRenderer>().sharedMaterials = mesh.Materials;
            chunks[chunk] = view;
            AddCollision(view, box);
        }

        /// <summary>The mesh of a chunk is only used there, so it goes too.</summary>
        static void Discard(GameObject chunk)
        {
            chunk.transform.SetParent(null); // Destroy only happens at the end of the frame
            chunk.SetActive(false);
            if (chunk.TryGetComponent(out MeshFilter filter)) Remove(filter.sharedMesh);
            Remove(chunk);
        }

        static void Remove(Object thing)
        {
            if (Application.isPlaying) Destroy(thing);
            else DestroyImmediate(thing);
        }

        Material LookOf(Block block, int side) => block.kind switch
        {
            BlockKind.Glass => kit.glass,
            BlockKind.Light => LampMaterial(block.Color(Side.Down)),
            BlockKind.Floor when side == Side.Up => kit.floor[block.Color(side)],
            _ => kit.hull[block.Color(side)]
        };

        // ---------------------------------------------------------------- Collision

        void AddCollision(GameObject view, CellBox chunk)
        {
            var done = new HashSet<Vector3Int>();
            foreach (Vector3Int cell in chunk.Cells)
            {
                Block block = plan.grid[cell];
                if (done.Contains(cell) || !block.Solid) continue;
                if (block.kind == BlockKind.Slope) AddSlope(view, chunk, cell, block.turn, done);
                else AddBox(view, chunk, cell, done);
            }
        }

        /// <summary>As few boxes as possible: grows one in every direction while there are blocks.</summary>
        void AddBox(GameObject view, CellBox chunk, Vector3Int cell, HashSet<Vector3Int> done)
        {
            var box = new CellBox(cell, Vector3Int.one);
            foreach (int axis in new[] { 0, 2, 1 })
                while (true)
                {
                    CellBox layer = box;
                    layer.min[axis] += box.size[axis];
                    layer.size[axis] = 1;
                    if (!IsFree(layer)) break;
                    box.size[axis]++;
                }
            foreach (Vector3Int part in box.Cells) done.Add(part);
            var collider = view.AddComponent<BoxCollider>();
            collider.center = box.Middle;
            collider.size = (Vector3)box.size * BlockGrid.Cell;

            bool IsFree(CellBox layer)
            {
                foreach (Vector3Int part in layer.Cells)
                    if (!chunk.Contains(part) || !plan.grid[part].IsCube || done.Contains(part)) return false;
                return true;
            }
        }

        void AddSlope(GameObject view, CellBox chunk, Vector3Int cell, int turn, HashSet<Vector3Int> done)
        {
            Vector3Int along = Vector3Int.zero;
            along[Slope.All[turn].Axis] = 1;
            int length = 0;
            for (Vector3Int part = cell; chunk.Contains(part) && plan.grid[part].kind == BlockKind.Slope && plan.grid[part].turn == turn; part += along)
            {
                done.Add(part);
                length++;
            }
            var piece = new GameObject("Slope", typeof(MeshCollider));
            piece.transform.SetParent(view.transform, false);
            piece.transform.localPosition = BlockGrid.Middle(cell);
            var collider = piece.GetComponent<MeshCollider>();
            collider.convex = true;
            collider.sharedMesh = SlopeShape(turn, length);
        }

        /// <summary>Around the middle of the first cell.</summary>
        Mesh SlopeShape(int turn, int length)
        {
            if (slopeShapes.TryGetValue((turn, length), out Mesh shape) && shape != null) return shape;
            Slope slope = Slope.All[turn];
            Vector3 along = Vector3.zero;
            along[slope.Axis] = 1f;
            const float half = BlockGrid.Cell * 0.5f;
            Vector3 a = (Vector3)Side.Out[slope.a] * half, b = (Vector3)Side.Out[slope.b] * half;
            Vector3 start = along * -half, end = along * (length * BlockGrid.Cell - half);
            Vector3[] outline = { a + b, a - b, b - a };
            var vertices = new List<Vector3>();
            foreach (Vector3 corner in outline) vertices.Add(corner + start);
            foreach (Vector3 corner in outline) vertices.Add(corner + end);
            int[] triangles = { 0, 1, 2, 3, 5, 4, 0, 3, 4, 0, 4, 1, 1, 4, 5, 1, 5, 2, 2, 5, 3, 2, 3, 0 };
            if (Vector3.Dot(Vector3.Cross(outline[1] - outline[0], outline[2] - outline[0]), along) > 0f)
                System.Array.Reverse(triangles);
            shape = new Mesh { name = "Slope" };
            shape.SetVertices(vertices);
            shape.SetTriangles(triangles, 0);
            shape.RecalculateBounds();
            slopeShapes[(turn, length)] = shape;
            return shape;
        }

        // ---------------------------------------------------------------- Light

        /// <summary>Puts one lamp where several light blocks are together.</summary>
        /// <param name="air">To light the inside of the ship from blocks in its walls.</param>
        public void PlaceLamps(ShipAir air, Transform parent)
        {
            var spots = new List<(Vector3 place, int color)>();
            foreach (var (cell, block) in plan.grid.All)
            {
                if (block.kind != BlockKind.Light) continue;
                // In front of the sides that can be seen. Between two rooms, one in each.
                var free = new List<int>();
                for (int side = 0; side < 6; side++)
                    if (!plan.IsSolid(cell + Side.Out[side])) free.Add(side);
                if (free.Exists(side => !air.IsOpen(cell + Side.Out[side]))) free.RemoveAll(side => air.IsOpen(cell + Side.Out[side]));
                Vector3 towards = Vector3.zero;
                foreach (int side in free) towards += Side.Out[side];
                if (towards != Vector3.zero) Add(towards.normalized);
                else foreach (int side in free) Add(Side.Out[side]);

                void Add(Vector3 direction) => spots.Add((BlockGrid.Middle(cell) + direction * LampDistance, block.Color(Side.Down)));
            }

            foreach (Light old in lamps)
                if (old != null) Discard(old.gameObject);
            lamps.Clear();
            while (spots.Count > 0 && lamps.Count < MostLights)
            {
                var (first, color) = spots[0];
                List<(Vector3 place, int color)> group = spots.FindAll(spot => spot.color == color && (spot.place - first).sqrMagnitude < LightSpacing * LightSpacing);
                spots.RemoveAll(group.Contains);
                Vector3 middle = Vector3.zero;
                foreach (var (place, _) in group) middle += place / group.Count;
                Light light = Instantiate(lamp, parent);
                light.gameObject.SetActive(true);
                light.transform.localPosition = middle;
                light.color = kit.lightColors[color];
                lamps.Add(light);
            }
            SetLevel(level);
        }

        Material LampMaterial(int color)
        {
            if (lampMaterials.TryGetValue(color, out Material material) && material != null) return material;
            material = new Material(kit.light) { name = "Light " + (BlockColor)color };
            lampMaterials[color] = material;
            Tint(material, color);
            return material;
        }

        void Tint(Material material, int color) => material.SetColor(EmissionColor, kit.lightColors[color].linear * (kit.lightGlow * level));

        /// <param name="level">0 to 1, from the light switch.</param>
        public void SetLevel(float level)
        {
            this.level = level;
            foreach (Light light in lamps) light.intensity = lamp.intensity * level;
            foreach (KeyValuePair<int, Material> pair in lampMaterials)
                if (pair.Value != null) Tint(pair.Value, pair.Key);
        }
    }
}

using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace SpaceGame
{
    /// <summary>
    /// Turns blocks into a mesh. Sides that are hidden behind another block are left out.
    /// Texture coordinates are in metres, so that a pattern continues from one block to the next.
    /// </summary>
    public sealed class BlockMesh
    {
        const float Cell = BlockGrid.Cell;

        readonly Func<Block, int, Material> look;
        readonly List<Vector3> vertices = new List<Vector3>();
        readonly List<Vector3> normals = new List<Vector3>();
        readonly List<Vector4> tangents = new List<Vector4>();
        readonly List<Vector2> uvs = new List<Vector2>();
        readonly List<Material> materials = new List<Material>();
        readonly List<List<int>> triangles = new List<List<int>>();

        /// <param name="look">The material for a side of a block.</param>
        public BlockMesh(Func<Block, int, Material> look) => this.look = look;

        public Material[] Materials => materials.ToArray();
        public bool Empty => vertices.Count == 0;

        /// <param name="around">What is in a cell, to find out which sides are visible.</param>
        public void Add(Vector3Int cell, Block block, Func<Vector3Int, Block> around)
        {
            if (block.Empty) return;
            if (block.kind == BlockKind.Ladder)
            {
                AddLadder(cell, block);
                return;
            }
            bool slope = block.kind == BlockKind.Slope;
            for (int side = 0; side < 6; side++)
            {
                if (slope && side == Side.Opposite(Slope.All[block.turn].a) || slope && side == Side.Opposite(Slope.All[block.turn].b)) continue;
                Block next = around(cell + Side.Out[side]);
                if (next.Closes(Side.Opposite(side)) && (next.kind != BlockKind.Glass || block.kind == BlockKind.Glass)) continue;
                if (block.Closes(side)) AddFace(cell, side, look(block, side));
                else if (next.kind != BlockKind.Slope || next.turn != block.turn) AddEnd(cell, Slope.All[block.turn], side, look(block, side));
            }
            if (slope) AddCut(cell, Slope.All[block.turn], look(block, Slope.All[block.turn].Painted));
        }

        void AddFace(Vector3Int cell, int side, Material material)
        {
            int axis = Side.Axis(side);
            Vector3 across = axis == 0 ? Vector3.forward : Vector3.right, up = axis == 1 ? Vector3.forward : Vector3.up;
            Vector3 corner = BlockGrid.Corner(cell);
            if (side % 2 == 0) corner[axis] += Cell;
            AddShape(material, Side.Out[side], across, up, corner, corner + across * Cell, corner + (across + up) * Cell, corner + up * Cell);
        }

        /// <summary>The triangle at the end of a slope.</summary>
        void AddEnd(Vector3Int cell, Slope slope, int side, Material material)
        {
            int axis = Side.Axis(side);
            Vector3 across = axis == 0 ? Vector3.forward : Vector3.right, up = axis == 1 ? Vector3.forward : Vector3.up;
            Vector3 middle = BlockGrid.Middle(cell) + (Vector3)Side.Out[side] * (Cell * 0.5f);
            Vector3 a = (Vector3)Side.Out[slope.a] * (Cell * 0.5f), b = (Vector3)Side.Out[slope.b] * (Cell * 0.5f);
            AddShape(material, Side.Out[side], across, up, middle + a + b, middle + a - b, middle + b - a);
        }

        void AddCut(Vector3Int cell, Slope slope, Material material)
        {
            Vector3 along = Vector3.zero;
            along[slope.Axis] = 1f;
            Vector3 middle = BlockGrid.Middle(cell), half = along * (Cell * 0.5f);
            Vector3 a = (Vector3)Side.Out[slope.a] * (Cell * 0.5f), b = (Vector3)Side.Out[slope.b] * (Cell * 0.5f);
            Vector3 normal = -slope.Inward.normalized, down = (a - b).normalized;
            // Upright on walls, and one block of the pattern per block, although the cut is longer.
            Vector3 up = slope.Axis == 1 ? along : down.y > 0f ? down : -down;
            Vector3 across = slope.Axis == 1 ? down : along;
            int first = vertices.Count;
            AddShape(material, normal, across, up, middle + a - b - half, middle + a - b + half, middle + b - a + half, middle + b - a - half);
            Vector3 shrunk = slope.Axis == 1 ? across : up;
            for (int i = first; i < vertices.Count; i++)
            {
                float onCut = Vector3.Dot(vertices[i] - middle, shrunk) > 0f ? Cell : 0f, onAxis = vertices[i][slope.Axis];
                uvs[i] = slope.Axis == 1 ? new Vector2(onCut, onAxis) : new Vector2(onAxis, onCut);
            }
        }

        void AddLadder(Vector3Int cell, Block block)
        {
            Vector3 wall = Side.Out[block.turn], across = Vector3.Cross(Vector3.up, wall);
            Vector3 middle = BlockGrid.Middle(cell) + wall * (Cell * 0.5f - 0.08f);
            Material material = look(block, 0);
            foreach (float side in new[] { -0.2f, 0.2f }) AddBox(material, middle + across * side, across * 0.02f + Vector3.up * (Cell * 0.5f) + wall * 0.03f);
            foreach (float height in new[] { -0.125f, 0.125f }) AddBox(material, middle + Vector3.up * height, across * 0.2f + Vector3.up * 0.015f + wall * 0.015f);
        }

        void AddBox(Material material, Vector3 middle, Vector3 half)
        {
            for (int side = 0; side < 6; side++)
            {
                int axis = Side.Axis(side);
                Vector3 across = axis == 0 ? Vector3.forward : Vector3.right, up = axis == 1 ? Vector3.forward : Vector3.up;
                Vector3 face = middle + Vector3.Scale(Side.Out[side], Abs(half)), u = Vector3.Scale(across, Abs(half)), v = Vector3.Scale(up, Abs(half));
                AddShape(material, Side.Out[side], across, up, face - u - v, face + u - v, face + u + v, face - u + v);
            }
        }

        /// <summary>A flat bar along a strip, without the side that is against the block.</summary>
        public void AddStrip(Material material, StripData strip, float halfWidth, float thickness)
        {
            Vector3 outward = Side.Out[strip.side], along = (strip.to - strip.from).normalized, across = Vector3.Cross(outward, along);
            Vector3 middle = (strip.from + strip.to) * 0.5f, length = along * (strip.Length * 0.5f + halfWidth), width = across * halfWidth, height = outward * thickness;
            AddShape(material, outward, along, across, middle + height - length - width, middle + height + length - width, middle + height + length + width, middle + height - length + width);
            foreach (float way in new[] { -1f, 1f })
            {
                Vector3 end = middle + length * way, edge = middle + width * way;
                AddShape(material, along * way, across, outward, end - width, end + width, end + width + height, end - width + height);
                AddShape(material, across * way, along, outward, edge - length, edge + length, edge + length + height, edge - length + height);
            }
        }

        static Vector3 Abs(Vector3 value) => new Vector3(Mathf.Abs(value.x), Mathf.Abs(value.y), Mathf.Abs(value.z));

        /// <summary>A triangle or a quad, with its corners in either order.</summary>
        void AddShape(Material material, Vector3 normal, Vector3 across, Vector3 up, params Vector3[] corners)
        {
            int index = materials.IndexOf(material);
            if (index < 0)
            {
                index = materials.Count;
                materials.Add(material);
                triangles.Add(new List<int>());
            }
            int first = vertices.Count;
            float handed = Vector3.Dot(Vector3.Cross(normal, across), up) > 0f ? 1f : -1f;
            foreach (Vector3 corner in corners)
            {
                vertices.Add(corner);
                normals.Add(normal);
                tangents.Add(new Vector4(across.x, across.y, across.z, handed));
                uvs.Add(new Vector2(Vector3.Dot(corner, across), Vector3.Dot(corner, up)));
            }
            bool turned = Vector3.Dot(Vector3.Cross(corners[1] - corners[0], corners[2] - corners[0]), normal) < 0f;
            for (int i = 2; i < corners.Length; i++)
            {
                triangles[index].Add(first);
                triangles[index].Add(first + (turned ? i : i - 1));
                triangles[index].Add(first + (turned ? i - 1 : i));
            }
        }

        public Mesh ToMesh(string name)
        {
            var mesh = new Mesh { name = name };
            if (vertices.Count > 65535) mesh.indexFormat = IndexFormat.UInt32;
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetTangents(tangents);
            mesh.SetUVs(0, uvs);
            mesh.subMeshCount = triangles.Count;
            for (int i = 0; i < triangles.Count; i++) mesh.SetTriangles(triangles[i], i);
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace SpaceGame.EditorTools
{
    /// <summary>
    /// Collects flat-shaded shapes into one mesh with a submesh per material.
    /// UVs are planar-mapped in metres, so textures line up across neighbouring pieces.
    /// </summary>
    public sealed class MeshBuilder
    {
        sealed class Part
        {
            public readonly List<Vector3> vertices = new List<Vector3>();
            public readonly List<Vector3> normals = new List<Vector3>();
            public readonly List<Vector2> uvs = new List<Vector2>();
            public readonly List<int> triangles = new List<int>();
        }

        readonly List<Material> materials = new List<Material>();
        readonly List<Part> parts = new List<Part>();

        /// <summary>Applied to everything added while it is set.</summary>
        public Matrix4x4 Transform = Matrix4x4.identity;

        public Material[] Materials => materials.ToArray();

        /// <summary>A flat convex polygon. Winding does not matter: it is flipped to face <paramref name="facing"/>.</summary>
        public void Polygon(Material material, IReadOnlyList<Vector3> points, Vector3 facing)
        {
            Part part = PartFor(material);
            var world = new Vector3[points.Count];
            for (int i = 0; i < world.Length; i++) world[i] = Transform.MultiplyPoint3x4(points[i]);
            facing = Transform.MultiplyVector(facing);

            // Newell's method: also gives a sensible average for slightly bent quads.
            Vector3 normal = Vector3.zero;
            for (int i = 0; i < world.Length; i++) normal += Vector3.Cross(world[i], world[(i + 1) % world.Length]);
            normal = normal.normalized;
            if (Vector3.Dot(normal, facing) < 0f)
            {
                System.Array.Reverse(world);
                normal = -normal;
            }

            int start = part.vertices.Count;
            foreach (Vector3 point in world)
            {
                part.vertices.Add(point);
                part.normals.Add(normal);
                part.uvs.Add(PlanarUv(point, normal));
            }
            for (int i = 2; i < world.Length; i++)
            {
                part.triangles.Add(start);
                part.triangles.Add(start + i - 1);
                part.triangles.Add(start + i);
            }
        }

        public void Quad(Material material, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 facing) =>
            Polygon(material, new[] { a, b, c, d }, facing);

        /// <summary>A box with chamfered edges, which catch the light better than razor-sharp ones.</summary>
        public void Box(Material material, Vector3 center, Vector3 size, float bevel = 0.012f) =>
            Box(material, center, size, Quaternion.identity, bevel);

        public void Box(Material material, Vector3 center, Vector3 size, Quaternion rotation, float bevel = 0.012f)
        {
            Matrix4x4 saved = Transform;
            Transform = saved * Matrix4x4.TRS(center, rotation, Vector3.one);

            Vector3 half = size * 0.5f;
            bevel = Mathf.Min(bevel, Mathf.Min(half.x, Mathf.Min(half.y, half.z)) * 0.9f);

            // The corner (signs) as seen on the face perpendicular to the given axis.
            Vector3 Corner(int axis, Vector3 signs)
            {
                Vector3 p = Vector3.zero;
                for (int i = 0; i < 3; i++) p[i] = signs[i] * (i == axis ? half[i] : half[i] - bevel);
                return p;
            }

            for (int axis = 0; axis < 3; axis++)
            {
                int u = (axis + 1) % 3, v = (axis + 2) % 3;
                for (int side = -1; side <= 1; side += 2)
                {
                    // Face
                    var points = new Vector3[4];
                    for (int i = 0; i < 4; i++)
                    {
                        Vector3 signs = Vector3.zero;
                        signs[axis] = side;
                        signs[u] = i == 0 || i == 3 ? -1f : 1f;
                        signs[v] = i < 2 ? -1f : 1f;
                        points[i] = Corner(axis, signs);
                    }
                    Vector3 facing = Vector3.zero;
                    facing[axis] = side;
                    Polygon(material, points, facing);

                    if (bevel <= 0f) continue;

                    // Edges running along v, between this face and the u faces
                    for (int other = -1; other <= 1; other += 2)
                    {
                        Vector3 low = Vector3.zero;
                        low[axis] = side;
                        low[u] = other;
                        low[v] = -1f;
                        Vector3 high = low;
                        high[v] = 1f;
                        Vector3 outward = Vector3.zero;
                        outward[axis] = side;
                        outward[u] = other;
                        Quad(material, Corner(axis, low), Corner(axis, high), Corner(u, high), Corner(u, low), outward);
                    }
                }
            }

            if (bevel > 0f)
                for (int i = 0; i < 8; i++)
                {
                    var signs = new Vector3((i & 1) == 0 ? -1f : 1f, (i & 2) == 0 ? -1f : 1f, (i & 4) == 0 ? -1f : 1f);
                    Polygon(material, new[] { Corner(0, signs), Corner(1, signs), Corner(2, signs) }, signs);
                }

            Transform = saved;
        }

        /// <summary>Extrudes a convex polygon by <paramref name="depth"/> on both sides combined.</summary>
        public void Extrude(Material material, IReadOnlyList<Vector3> points, Vector3 depth)
        {
            if (points.Count < 3) return;
            Vector3 half = depth * 0.5f, middle = Vector3.zero;
            var front = new Vector3[points.Count];
            var back = new Vector3[points.Count];
            for (int i = 0; i < points.Count; i++)
            {
                front[i] = points[i] + half;
                back[i] = points[i] - half;
                middle += points[i] / points.Count;
            }
            Polygon(material, front, depth);
            Polygon(material, back, -depth);
            for (int i = 0; i < points.Count; i++)
            {
                int next = (i + 1) % points.Count;
                Vector3 outward = Vector3.Cross(points[next] - points[i], depth);
                if (Vector3.Dot(outward, (points[i] + points[next]) * 0.5f - middle) < 0f) outward = -outward;
                Quad(material, front[i], front[next], back[next], back[i], outward);
            }
        }

        /// <summary>A smooth-sided tube or cone between two points.</summary>
        public void Cylinder(Material material, Vector3 from, Vector3 to, float fromRadius, float toRadius, int sides = 16, bool caps = true)
        {
            Part part = PartFor(material);
            Vector3 axis = to - from;
            Quaternion frame = Quaternion.LookRotation(axis, Mathf.Abs(axis.normalized.y) > 0.9f ? Vector3.forward : Vector3.up);
            float slope = (fromRadius - toRadius) / axis.magnitude;

            int start = part.vertices.Count;
            for (int i = 0; i <= sides; i++)
            {
                float angle = i * Mathf.PI * 2f / sides;
                Vector3 radial = frame * new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f);
                Vector3 normal = Transform.MultiplyVector((radial + axis.normalized * slope).normalized).normalized;
                float u = angle * Mathf.Max(fromRadius, toRadius);
                AddVertex(part, Transform.MultiplyPoint3x4(from + radial * fromRadius), normal, new Vector2(u, 0f));
                AddVertex(part, Transform.MultiplyPoint3x4(to + radial * toRadius), normal, new Vector2(u, axis.magnitude));
            }
            for (int i = 0; i < sides; i++)
            {
                int a = start + i * 2;
                AddFacing(part, a, a + 1, a + 3);
                AddFacing(part, a, a + 3, a + 2);
            }

            if (!caps) return;
            if (fromRadius > 0f) Disc(material, from, -axis, fromRadius, sides);
            if (toRadius > 0f) Disc(material, to, axis, toRadius, sides);
        }

        public void Disc(Material material, Vector3 center, Vector3 facing, float radius, int sides = 16)
        {
            Quaternion frame = Quaternion.LookRotation(facing, Mathf.Abs(facing.normalized.y) > 0.9f ? Vector3.forward : Vector3.up);
            var points = new Vector3[sides];
            for (int i = 0; i < sides; i++)
            {
                float angle = i * Mathf.PI * 2f / sides;
                points[i] = center + frame * new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f) * radius;
            }
            Polygon(material, points, facing);
        }

        public void Torus(Material material, Vector3 center, Vector3 axis, float radius, float tube, int segments = 48, int sides = 12)
        {
            Part part = PartFor(material);
            Quaternion frame = Quaternion.LookRotation(axis, Mathf.Abs(axis.normalized.y) > 0.9f ? Vector3.forward : Vector3.up);
            int start = part.vertices.Count;
            for (int i = 0; i <= segments; i++)
            {
                float around = i * Mathf.PI * 2f / segments;
                Vector3 radial = frame * new Vector3(Mathf.Cos(around), Mathf.Sin(around), 0f);
                for (int j = 0; j <= sides; j++)
                {
                    float angle = j * Mathf.PI * 2f / sides;
                    Vector3 normal = radial * Mathf.Cos(angle) + axis.normalized * Mathf.Sin(angle);
                    AddVertex(part, Transform.MultiplyPoint3x4(center + radial * radius + normal * tube),
                        Transform.MultiplyVector(normal).normalized, new Vector2(around * radius, angle * tube));
                }
            }
            for (int i = 0; i < segments; i++)
                for (int j = 0; j < sides; j++)
                {
                    int a = start + i * (sides + 1) + j, b = a + sides + 1;
                    AddFacing(part, a, a + 1, b + 1);
                    AddFacing(part, a, b + 1, b);
                }
        }

        /// <summary>
        /// Turns an outline (x = distance from the vertical axis, y = height), given from bottom to top, into a smooth
        /// round shape. Use separate calls where there should be a sharp edge.
        /// </summary>
        public void Revolve(Material material, IReadOnlyList<Vector2> outline, int sides = 64)
        {
            Part part = PartFor(material);
            int start = part.vertices.Count, count = outline.Count;
            for (int i = 0; i <= sides; i++)
            {
                float around = i * Mathf.PI * 2f / sides;
                var radial = new Vector3(Mathf.Cos(around), 0f, Mathf.Sin(around));
                for (int j = 0; j < count; j++)
                {
                    Vector2 along = outline[Mathf.Min(j + 1, count - 1)] - outline[Mathf.Max(j - 1, 0)];
                    Vector3 normal = radial * along.y - Vector3.up * along.x;
                    AddVertex(part, Transform.MultiplyPoint3x4(radial * outline[j].x + Vector3.up * outline[j].y),
                        Transform.MultiplyVector(normal).normalized, new Vector2(around * outline[j].x, outline[j].y));
                }
            }
            for (int i = 0; i < sides; i++)
                for (int j = 0; j < count - 1; j++)
                {
                    int a = start + i * count + j, b = a + count;
                    AddFacing(part, a, a + 1, b + 1);
                    AddFacing(part, a, b + 1, b);
                }
        }

        /// <summary>A model from a file.</summary>
        /// <param name="find">Gives the material to use for the name of one in the file.</param>
        public void Model(GameObject model, System.Func<string, Material> find)
        {
            foreach (MeshFilter filter in model.GetComponentsInChildren<MeshFilter>())
            {
                Mesh mesh = filter.sharedMesh;
                Material[] named = filter.GetComponent<MeshRenderer>().sharedMaterials;
                Matrix4x4 place = Transform * filter.transform.localToWorldMatrix, turn = place.inverse.transpose;
                Vector3[] vertices = mesh.vertices, normals = mesh.normals;
                Vector2[] uvs = mesh.uv;
                for (int i = 0; i < mesh.subMeshCount; i++)
                {
                    Part part = PartFor(find(named[i].name));
                    var added = new Dictionary<int, int>();
                    foreach (int vertex in mesh.GetTriangles(i))
                    {
                        if (!added.TryGetValue(vertex, out int index))
                        {
                            index = part.vertices.Count;
                            added.Add(vertex, index);
                            AddVertex(part, place.MultiplyPoint3x4(vertices[vertex]), turn.MultiplyVector(normals[vertex]).normalized, uvs[vertex]);
                        }
                        part.triangles.Add(index);
                    }
                }
            }
        }

        /// <summary>The space that everything together takes up.</summary>
        public Bounds Extent()
        {
            var all = new Bounds(parts[0].vertices[0], Vector3.zero);
            foreach (Part part in parts)
                foreach (Vector3 vertex in part.vertices) all.Encapsulate(vertex);
            return all;
        }

        public Mesh ToMesh(string name)
        {
            var mesh = new Mesh { name = name };
            var vertices = new List<Vector3>();
            var normals = new List<Vector3>();
            var uvs = new List<Vector2>();
            foreach (Part part in parts)
            {
                vertices.AddRange(part.vertices);
                normals.AddRange(part.normals);
                uvs.AddRange(part.uvs);
            }
            if (vertices.Count > 65535) mesh.indexFormat = IndexFormat.UInt32;
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uvs);
            mesh.subMeshCount = parts.Count;
            int offset = 0;
            for (int i = 0; i < parts.Count; i++)
            {
                mesh.SetTriangles(parts[i].triangles, i, true, offset);
                offset += parts[i].vertices.Count;
            }
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            return mesh;
        }

        Part PartFor(Material material)
        {
            int index = materials.IndexOf(material);
            if (index < 0)
            {
                index = materials.Count;
                materials.Add(material);
                parts.Add(new Part());
            }
            return parts[index];
        }

        static void AddVertex(Part part, Vector3 position, Vector3 normal, Vector2 uv)
        {
            part.vertices.Add(position);
            part.normals.Add(normal);
            part.uvs.Add(uv);
        }

        /// <summary>Adds a triangle wound so it is visible from the side its normals point to.</summary>
        static void AddFacing(Part part, int a, int b, int c)
        {
            Vector3 face = Vector3.Cross(part.vertices[b] - part.vertices[a], part.vertices[c] - part.vertices[a]);
            bool flip = Vector3.Dot(face, part.normals[a] + part.normals[b] + part.normals[c]) < 0f;
            part.triangles.Add(a);
            part.triangles.Add(flip ? c : b);
            part.triangles.Add(flip ? b : c);
        }

        static Vector2 PlanarUv(Vector3 point, Vector3 normal)
        {
            float x = Mathf.Abs(normal.x), y = Mathf.Abs(normal.y), z = Mathf.Abs(normal.z);
            if (y >= x && y >= z) return new Vector2(point.x, point.z);
            return x >= z ? new Vector2(point.z, point.y) : new Vector2(point.x, point.y);
        }
    }
}

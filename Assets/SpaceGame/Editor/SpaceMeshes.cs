using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace SpaceGame.EditorTools
{
    /// <summary>Unit-sized meshes for things out in space.</summary>
    public static class SpaceMeshes
    {
        /// <summary>Radius 1, with map-style UVs (equirectangular).</summary>
        public static Mesh Sphere(string name, int columns, int rows)
        {
            var vertices = new List<Vector3>();
            var uvs = new List<Vector2>();
            var triangles = new List<int>();
            for (int y = 0; y <= rows; y++)
                for (int x = 0; x <= columns; x++)
                {
                    float longitude = x * Mathf.PI * 2f / columns, latitude = y * Mathf.PI / rows;
                    vertices.Add(new Vector3(
                        Mathf.Cos(longitude) * Mathf.Sin(latitude),
                        -Mathf.Cos(latitude),
                        Mathf.Sin(longitude) * Mathf.Sin(latitude)));
                    uvs.Add(new Vector2(1f - (float)x / columns, (float)y / rows));
                }

            for (int y = 0; y < rows; y++)
                for (int x = 0; x < columns; x++)
                {
                    int a = y * (columns + 1) + x, b = a + columns + 1;
                    AddOutward(vertices, triangles, a, b, b + 1);
                    AddOutward(vertices, triangles, a, b + 1, a + 1);
                }
            return Finish(name, vertices, vertices, uvs, triangles);
        }

        /// <summary>A lumpy rock with radius of about 1.</summary>
        public static Mesh Asteroid(string name, int seed)
        {
            const int columns = 36, rows = 24;
            var random = new System.Random(seed);
            var offset = new Vector3((float)random.NextDouble(), (float)random.NextDouble(), (float)random.NextDouble()) * 100f;
            var stretch = new Vector3(Range(random, 0.75f, 1.1f), Range(random, 0.65f, 1f), Range(random, 0.8f, 1.2f));

            var craters = new List<Vector4>();
            for (int i = 0; i < 7; i++)
            {
                Vector3 direction = RandomDirection(random);
                craters.Add(new Vector4(direction.x, direction.y, direction.z, Range(random, 0.18f, 0.5f)));
            }

            Mesh sphere = Sphere(name, columns, rows);
            Vector3[] vertices = sphere.vertices;
            for (int i = 0; i < vertices.Length; i++)
            {
                Vector3 direction = vertices[i].normalized;
                float height = 1f + (Fractal(direction * 1.6f + offset) - 0.5f) * 0.75f;
                foreach (Vector4 crater in craters)
                {
                    float distance = Vector3.Distance(direction, crater) / crater.w;
                    if (distance < 1f) height -= (1f - distance * distance) * crater.w * 0.35f;
                }
                vertices[i] = Vector3.Scale(direction * height, stretch);
            }

            // Average normals from the faces, merging the duplicated seam column and the poles.
            var normals = new Vector3[vertices.Length];
            int[] triangles = sphere.triangles;
            for (int i = 0; i < triangles.Length; i += 3)
            {
                Vector3 face = Vector3.Cross(
                    vertices[triangles[i + 1]] - vertices[triangles[i]],
                    vertices[triangles[i + 2]] - vertices[triangles[i]]);
                for (int j = 0; j < 3; j++) normals[triangles[i + j]] += face;
            }
            const int stride = columns + 1;
            for (int y = 0; y <= rows; y++)
            {
                Vector3 seam = normals[y * stride] + normals[y * stride + columns];
                normals[y * stride] = normals[y * stride + columns] = seam;
            }
            foreach (int row in new[] { 0, rows })
            {
                Vector3 pole = Vector3.zero;
                for (int x = 0; x <= columns; x++) pole += normals[row * stride + x];
                for (int x = 0; x <= columns; x++) normals[row * stride + x] = pole;
            }
            for (int i = 0; i < normals.Length; i++) normals[i] = normals[i].normalized;

            Vector2[] uvs = sphere.uv;
            for (int i = 0; i < uvs.Length; i++) uvs[i] = Vector2.Scale(uvs[i], new Vector2(56f, 28f)); // cancels the rock tiling

            sphere.vertices = vertices;
            sphere.normals = normals;
            sphere.uv = uvs;
            sphere.RecalculateTangents();
            sphere.RecalculateBounds();
            return sphere;
        }

        /// <summary>A flat ring around Y with outer radius 1. U runs from the inner to the outer edge.</summary>
        public static Mesh Ring(string name, float innerRadius, int segments = 160)
        {
            var vertices = new List<Vector3>();
            var normals = new List<Vector3>();
            var uvs = new List<Vector2>();
            var triangles = new List<int>();
            for (int i = 0; i <= segments; i++)
            {
                float angle = i * Mathf.PI * 2f / segments;
                var direction = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                vertices.Add(direction * innerRadius);
                vertices.Add(direction);
                uvs.Add(new Vector2(0f, 0.5f));
                uvs.Add(new Vector2(1f, 0.5f));
                normals.Add(Vector3.up);
                normals.Add(Vector3.up);
                if (i == segments) break;
                int a = i * 2;
                triangles.AddRange(new[] { a, a + 2, a + 3, a, a + 3, a + 1 });
            }
            return Finish(name, vertices, normals, uvs, triangles);
        }

        public static float Range(System.Random random, float min, float max) => min + (float)random.NextDouble() * (max - min);

        public static Vector3 RandomDirection(System.Random random)
        {
            while (true)
            {
                var point = new Vector3(Range(random, -1f, 1f), Range(random, -1f, 1f), Range(random, -1f, 1f));
                if (point.sqrMagnitude > 0.01f && point.sqrMagnitude <= 1f) return point.normalized;
            }
        }

        static Mesh Finish(string name, List<Vector3> vertices, List<Vector3> normals, List<Vector2> uvs, List<int> triangles)
        {
            var mesh = new Mesh { name = name };
            if (vertices.Count > 65535) mesh.indexFormat = IndexFormat.UInt32;
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            return mesh;
        }

        static void AddOutward(List<Vector3> vertices, List<int> triangles, int a, int b, int c)
        {
            Vector3 face = Vector3.Cross(vertices[b] - vertices[a], vertices[c] - vertices[a]);
            if (face.sqrMagnitude < 1e-12f) return; // collapsed at a pole
            bool flip = Vector3.Dot(face, vertices[a] + vertices[b] + vertices[c]) < 0f;
            triangles.Add(a);
            triangles.Add(flip ? c : b);
            triangles.Add(flip ? b : c);
        }

        static float Fractal(Vector3 p) => ValueNoise(p) * 0.55f + ValueNoise(p * 2.1f) * 0.28f + ValueNoise(p * 4.3f) * 0.17f;

        static float ValueNoise(Vector3 p)
        {
            int x = Mathf.FloorToInt(p.x), y = Mathf.FloorToInt(p.y), z = Mathf.FloorToInt(p.z);
            float fx = Smooth(p.x - x), fy = Smooth(p.y - y), fz = Smooth(p.z - z);
            float Edge(int dy, int dz) => Mathf.Lerp(Hash(x, y + dy, z + dz), Hash(x + 1, y + dy, z + dz), fx);
            return Mathf.Lerp(Mathf.Lerp(Edge(0, 0), Edge(1, 0), fy), Mathf.Lerp(Edge(0, 1), Edge(1, 1), fy), fz);
        }

        static float Smooth(float t) => t * t * (3f - 2f * t);

        static float Hash(int x, int y, int z)
        {
            unchecked
            {
                uint h = (uint)(x * 374761393 + y * 668265263 + z * 1274126177);
                h = (h ^ (h >> 13)) * 1274126177u;
                return ((h ^ (h >> 16)) & 0xffff) / 65535f;
            }
        }
    }
}

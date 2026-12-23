using System;
using UnityEngine;

namespace SpaceGame
{
    /// <summary>
    /// A square piece of a planet's surface. The planet is a cube blown up into a ball: 6 patches cover all of it,
    /// and each patch can be replaced by 4 finer ones. Can be built on any thread.
    /// </summary>
    public sealed class GroundPatch
    {
        /// <summary>Squares along each side.</summary>
        public const int Cells = 32;
        const int Row = Cells + 1;
        const double TextureRepeat = 64.0;

        static readonly Vector3d[] Forward = { new Vector3d(1, 0, 0), new Vector3d(-1, 0, 0), new Vector3d(0, 1, 0), new Vector3d(0, -1, 0), new Vector3d(0, 0, 1), new Vector3d(0, 0, -1) };
        static readonly Vector3d[] Right = { new Vector3d(0, 1, 0), new Vector3d(0, 1, 0), new Vector3d(0, 0, 1), new Vector3d(0, 0, 1), new Vector3d(1, 0, 0), new Vector3d(1, 0, 0) };

        public Vector3[] vertices, normals;
        public Color[] colors;
        /// <summary>Where the ground's texture goes, in metres, and how much the patch's own colours count compared to the map.</summary>
        public Vector4[] detail;

        /// <summary>The same for every patch.</summary>
        public static readonly int[] Triangles = MakeTriangles();

        /// <summary>From the centre of the planet, length 1. u and v run from -1 to 1 across a side of the cube.</summary>
        public static Vector3d Direction(int side, double u, double v)
        {
            Vector3d forward = Forward[side], right = Right[side];
            // The tangent makes all squares about the same size
            return (forward + right * Math.Tan(u * Math.PI / 4.0) + Vector3d.Cross(forward, right) * Math.Tan(v * Math.PI / 4.0)).normalized;
        }

        public static GroundPatch Build(PlanetShape shape, int side, int level, int column, int row, Vector3d center)
        {
            const int wide = Row + 2; // one extra on each side, for the slope at the edge
            double step = 2.0 / (Cells * (double)(1 << level));
            double spacing = shape.radius * step * Math.PI / 4.0;
            var points = new Vector3d[wide * wide];
            var ups = new Vector3d[wide * wide];
            var heights = new float[wide * wide];
            for (int j = 0; j < wide; j++)
                for (int i = 0; i < wide; i++)
                {
                    double u = -1.0 + ((double)column * Cells + i - 1) * step, v = -1.0 + ((double)row * Cells + j - 1) * step;
                    int k = j * wide + i;
                    ups[k] = Direction(side, u, v);
                    heights[k] = shape.Height(ups[k], spacing);
                    float surface = shape.HasSea ? Math.Max(0f, heights[k]) : heights[k];
                    points[k] = ups[k] * (shape.radius + surface) - center;
                }

            int count = Row * Row + Row * 4;
            var patch = new GroundPatch
            {
                vertices = new Vector3[count], normals = new Vector3[count], colors = new Color[count], detail = new Vector4[count]
            };
            var corner = new Vector3d(Wrap(center.x), Wrap(center.y), Wrap(center.z));
            float own = 1f - Noise.Step(120f, 350f, (float)spacing);
            for (int j = 0; j < Row; j++)
                for (int i = 0; i < Row; i++)
                {
                    int k = (j + 1) * wide + i + 1, n = j * Row + i;
                    Vector3d normal = Vector3d.Cross(points[k + 1] - points[k - 1], points[k + wide] - points[k - wide]).normalized;
                    float steepness = 1f - (float)Vector3d.Dot(normal, ups[k]);
                    float rise = 0.5f * Math.Max(Math.Abs(heights[k + 1] - heights[k - 1]), Math.Abs(heights[k + wide] - heights[k - wide]));
                    patch.vertices[n] = (Vector3)points[k];
                    patch.normals[n] = (Vector3)normal;
                    patch.colors[n] = shape.Paint(ups[k], heights[k], steepness, spacing, rise);
                    var place = (Vector3)(corner + points[k]);
                    patch.detail[n] = new Vector4(place.x, place.y, place.z, own);
                }

            // A skirt along the edge hides the gaps to coarser neighbours
            var down = (Vector3)(ups[wide * wide / 2] * -(spacing * 3.0));
            for (int edge = 0; edge < 4; edge++)
                for (int i = 0; i < Row; i++)
                {
                    int from = EdgeVertex(edge, i), to = Row * Row + edge * Row + i;
                    patch.vertices[to] = patch.vertices[from] + down;
                    patch.normals[to] = patch.normals[from];
                    patch.colors[to] = patch.colors[from];
                    patch.detail[to] = patch.detail[from];
                }
            return patch;
        }

        /// <summary>How far the drawn ground is from the centre of the planet, exactly.</summary>
        public static double SurfaceAt(PlanetShape shape, Vector3d direction, int finestLevel, out float height)
        {
            int side = 0;
            double x = Math.Abs(direction.x), y = Math.Abs(direction.y), z = Math.Abs(direction.z);
            if (x >= y && x >= z) side = direction.x > 0 ? 0 : 1;
            else if (y >= z) side = direction.y > 0 ? 2 : 3;
            else side = direction.z > 0 ? 4 : 5;

            Vector3d forward = Forward[side], right = Right[side];
            double ahead = Vector3d.Dot(direction, forward);
            double cells = Cells * (double)(1 << finestLevel), step = 2.0 / cells, spacing = shape.radius * step * Math.PI / 4.0;
            double gridX = (Math.Atan(Vector3d.Dot(direction, right) / ahead) * 4.0 / Math.PI + 1.0) / step;
            double gridY = (Math.Atan(Vector3d.Dot(direction, Vector3d.Cross(forward, right)) / ahead) * 4.0 / Math.PI + 1.0) / step;
            double i = Math.Min(cells - 1.0, Math.Floor(gridX)), j = Math.Min(cells - 1.0, Math.Floor(gridY));
            double partX = gridX - i, partY = gridY - j;

            // The same triangles as in the mesh
            bool lower = partX >= partY;
            Vector3d a = Corner(i, j, out float heightA), b = Corner(i + 1.0, j + 1.0, out float heightB);
            Vector3d c = lower ? Corner(i + 1.0, j, out float heightC) : Corner(i, j + 1.0, out heightC);
            float along = (float)(lower ? partY : partX), across = (float)Math.Abs(partX - partY);
            height = heightA * (1f - along - across) + heightB * along + heightC * across;
            Vector3d normal = Vector3d.Cross(b - a, c - a);
            return Vector3d.Dot(a, normal) / Vector3d.Dot(direction, normal);

            Vector3d Corner(double column, double row, out float h)
            {
                Vector3d up = Direction(side, -1.0 + column * step, -1.0 + row * step);
                h = shape.Height(up, spacing);
                return up * (shape.radius + (shape.HasSea ? Math.Max(0f, h) : h));
            }
        }

        static double Wrap(double metres) => metres - Math.Floor(metres / TextureRepeat) * TextureRepeat;

        static int EdgeVertex(int edge, int i) =>
            edge == 0 ? i : edge == 1 ? i * Row + Cells : edge == 2 ? Cells * Row + Cells - i : (Cells - i) * Row;

        static int[] MakeTriangles()
        {
            var triangles = new int[Cells * Cells * 6 + Cells * 4 * 6];
            int n = 0;
            for (int j = 0; j < Cells; j++)
                for (int i = 0; i < Cells; i++)
                {
                    int a = j * Row + i;
                    Add(a, a + 1, a + Row + 1);
                    Add(a, a + Row + 1, a + Row);
                }
            for (int edge = 0; edge < 4; edge++)
                for (int i = 0; i < Cells; i++)
                {
                    int a = EdgeVertex(edge, i), b = EdgeVertex(edge, i + 1), c = Row * Row + edge * Row + i;
                    Add(b, a, c);
                    Add(b, c, c + 1);
                }
            return triangles;

            void Add(int a, int b, int c)
            {
                triangles[n++] = a;
                triangles[n++] = b;
                triangles[n++] = c;
            }
        }
    }
}

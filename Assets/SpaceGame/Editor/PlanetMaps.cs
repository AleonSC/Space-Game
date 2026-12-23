using System;
using System.IO;
using System.Threading.Tasks;
using UnityEditor;
using UnityEngine;

namespace SpaceGame.EditorTools
{
    /// <summary>
    /// Draws the maps of the planets, for looking at them from far away. Use "Space Game > Redraw Planet Maps" after
    /// changing <see cref="PlanetShape"/> or a planet's size, kind or seed.
    /// </summary>
    public static class PlanetMaps
    {
        const int Width = 2048, Height = 1024;

        [MenuItem("Space Game/Redraw Planet Maps")]
        public static void Draw()
        {
            foreach (Planet planet in UnityEngine.Object.FindObjectsByType<Planet>(FindObjectsInactive.Include))
            {
                Draw(planet.Shape, out Color32[] colors, out Color32[] slopes);
                Save(planet.name, colors);
                Save(planet.name + "_Normal", slopes);
            }
            AssetDatabase.Refresh();
        }

        static void Save(string name, Color32[] pixels)
        {
            var texture = new Texture2D(Width, Height, TextureFormat.RGBA32, false);
            texture.SetPixels32(pixels);
            File.WriteAllBytes($"{AssetLibrary.Root}/Textures/{name}.png", texture.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(texture);
        }

        /// <param name="colors">Alpha is 1 on land and 0 on water.</param>
        /// <param name="slopes">A normal map. Red is east, green is north.</param>
        public static void Draw(PlanetShape shape, out Color32[] colors, out Color32[] slopes)
        {
            var map = new Color32[Width * Height];
            var normals = new Color32[Width * Height];
            double spacing = shape.radius * Math.PI / Height;
            Parallel.For(0, Height, y =>
            {
                for (int x = 0; x < Width; x++)
                {
                    // The same as in Planet.shader
                    double longitude = (1.0 - (x + 0.5) / Width) * Math.PI * 2.0, latitude = (y + 0.5) / Height * Math.PI;
                    var up = new Vector3d(Math.Cos(longitude) * Math.Sin(latitude), -Math.Cos(latitude), Math.Sin(longitude) * Math.Sin(latitude));
                    Vector3d east = Vector3d.Cross(new Vector3d(0, 1, 0), up).normalized, north = Vector3d.Cross(up, east);
                    float height = shape.Height(up, spacing);
                    float slopeX = (Surface(up, east) - Surface(up, east * -1.0)) / (float)spacing;
                    float slopeY = (Surface(up, north) - Surface(up, north * -1.0)) / (float)spacing;
                    float length = Mathf.Sqrt(slopeX * slopeX + slopeY * slopeY + 1f);

                    Color color = shape.Paint(up, height, 1f - 1f / length, spacing);
                    map[y * Width + x] = new Color32(Byte(Mathf.Pow(color.r, 1f / 2.2f)), Byte(Mathf.Pow(color.g, 1f / 2.2f)), Byte(Mathf.Pow(color.b, 1f / 2.2f)), Byte(color.a));
                    normals[y * Width + x] = new Color32(Byte(0.5f - slopeX / length * 0.5f), Byte(0.5f - slopeY / length * 0.5f), Byte(0.5f + 0.5f / length), 255);
                }
            });
            colors = map;
            slopes = normals;

            float Surface(Vector3d up, Vector3d aside)
            {
                float height = shape.Height((up + aside * (Math.PI / Height * 0.5)).normalized, spacing);
                return shape.HasSea ? Mathf.Max(0f, height) : height;
            }
        }

        static byte Byte(float value) => (byte)Mathf.RoundToInt(Mathf.Clamp01(value) * 255f);
    }
}

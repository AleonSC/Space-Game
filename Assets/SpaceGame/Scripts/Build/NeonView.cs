using System.Collections.Generic;
using UnityEngine;

namespace SpaceGame
{
    /// <summary>The neon strips of the ship and the light they give. The light switch does not dim them.</summary>
    public class NeonView : MonoBehaviour
    {
        const int MostLights = 40;
        const float LightEvery = 1.25f, LightSpacing = 0.7f;
        /// <summary>From the strip, and from walls next to it. Closer, there would be a bright dot on them.</summary>
        const float LightDistance = 0.45f;
        static readonly int EmissionColor = Shader.PropertyToID("_EmissionColor");

        [Tooltip("Copied for every colour.")]
        public Material material;
        public float glow = 2.6f;
        [Tooltip("Copied for every light.")]
        public Light lamp;

        readonly Dictionary<int, Material> materials = new Dictionary<int, Material>();

        public Material MaterialFor(int color)
        {
            if (materials.TryGetValue(color, out Material tinted) && tinted != null) return tinted;
            tinted = new Material(material) { name = "Neon " + color.ToString("X6") };
            tinted.SetColor(EmissionColor, NeonColor.ToColor(color).linear * glow);
            materials[color] = tinted;
            return tinted;
        }

        /// <summary>Shows all strips, instead of those there were.</summary>
        public void Show(ShipPlan plan)
        {
            for (int i = transform.childCount - 1; i >= 0; i--) Discard(transform.GetChild(i).gameObject);
            if (plan.strips.Count == 0) return;

            var view = new GameObject("Strips", typeof(MeshFilter), typeof(MeshRenderer));
            view.transform.SetParent(transform, false);
            var mesh = new BlockMesh(null);
            for (int i = 0; i < plan.strips.Count; i++)
                mesh.AddStrip(MaterialFor(plan.strips[i].color), plan.strips[i], StripData.HalfWidth, StripData.Thickness + i % 5 * 0.0006f); // no flicker where they cross
            view.GetComponent<MeshFilter>().sharedMesh = mesh.ToMesh("Neon");
            var renderer = view.GetComponent<MeshRenderer>();
            renderer.sharedMaterials = mesh.Materials;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            PlaceLights(plan);
        }

        void PlaceLights(ShipPlan plan)
        {
            var spots = new List<(Vector3 place, int color, float length)>();
            foreach (StripData strip in plan.strips)
            {
                int count = Mathf.Max(1, Mathf.RoundToInt(strip.Length / LightEvery));
                for (int i = 0; i < count; i++)
                {
                    Vector3 place = Vector3.Lerp(strip.from, strip.to, (i + 0.5f) / count) + (Vector3)Side.Out[strip.side] * LightDistance;
                    place = AwayFromWalls(plan, place, Side.Axis(strip.side));
                    if (!plan.IsSolid(BlockGrid.CellAt(place))) spots.Add((place, strip.color, strip.Length / count));
                }
            }

            // One light for several strips of the same colour close together. With a lot of neon, for more of them.
            List<(Vector3 place, int color, float length)> lights;
            float spacing = LightSpacing;
            do
            {
                lights = Merge(spots, spacing);
                spacing *= 1.5f;
            }
            while (lights.Count > MostLights && spacing < 100f);

            for (int i = 0; i < Mathf.Min(lights.Count, MostLights); i++)
            {
                Light light = Instantiate(lamp, transform);
                light.gameObject.SetActive(true);
                light.transform.localPosition = lights[i].place;
                light.color = NeonColor.ToColor(lights[i].color);
                light.intensity = lamp.intensity * Mathf.Clamp(lights[i].length / LightEvery, 0.2f, 2f);
            }
        }

        static Vector3 AwayFromWalls(ShipPlan plan, Vector3 place, int axis)
        {
            Vector3Int cell = BlockGrid.CellAt(place);
            for (int side = 0; side < 6; side++)
            {
                if (Side.Axis(side) == axis || !plan.IsSolid(cell + Side.Out[side]) || plan.IsSolid(cell + Side.Out[Side.Opposite(side)])) continue;
                int across = Side.Axis(side);
                bool positive = side % 2 == 0;
                float wall = (cell[across] + (positive ? 1 : 0)) * BlockGrid.Cell;
                place[across] = positive ? Mathf.Min(place[across], wall - LightDistance) : Mathf.Max(place[across], wall + LightDistance);
            }
            return place;
        }

        static List<(Vector3 place, int color, float length)> Merge(List<(Vector3 place, int color, float length)> spots, float spacing)
        {
            var left = new List<(Vector3 place, int color, float length)>(spots);
            var merged = new List<(Vector3 place, int color, float length)>();
            while (left.Count > 0)
            {
                var (first, color, _) = left[0];
                Vector3 middle = Vector3.zero;
                float length = 0f;
                left.RemoveAll(spot =>
                {
                    if (spot.color != color || (spot.place - first).sqrMagnitude >= spacing * spacing) return false;
                    middle += spot.place * spot.length;
                    length += spot.length;
                    return true;
                });
                merged.Add((middle / length, color, length));
            }
            return merged;
        }

        static void Discard(GameObject thing)
        {
            thing.transform.SetParent(null); // Destroy only happens at the end of the frame
            thing.SetActive(false);
            if (thing.TryGetComponent(out MeshFilter filter)) Remove(filter.sharedMesh);
            Remove(thing);
        }

        static void Remove(Object thing)
        {
            if (Application.isPlaying) Destroy(thing);
            else DestroyImmediate(thing);
        }
    }
}

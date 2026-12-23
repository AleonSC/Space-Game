using System;
using UnityEngine;

namespace SpaceGame
{
    public enum PlanetKind { Ocean, Craters, Desert }

    /// <summary>
    /// The shape and the colours of a planet. The map you see from space, the ground, and what the ship and the
    /// player stand on all come from here, so they always fit together.
    /// Plain maths without Unity calls, so it can run on any thread.
    /// </summary>
    public sealed class PlanetShape
    {
        public readonly PlanetKind kind;
        /// <summary>Metres from the centre to height 0.</summary>
        public readonly double radius;
        readonly int seed;

        public PlanetShape(PlanetKind kind, double radius, int seed)
        {
            this.kind = kind;
            this.radius = radius;
            this.seed = seed;
        }

        public bool HasSea => kind == PlanetKind.Ocean;

        /// <summary>Metres above the sea, or above the average ground. Below 0 there is sea, if the planet has one.</summary>
        /// <param name="direction">From the centre, length 1.</param>
        /// <param name="finest">Leaves out details that are too small for a grid with this spacing (m).</param>
        public float Height(Vector3d direction, double finest)
        {
            switch (kind)
            {
                case PlanetKind.Ocean: return Ocean(direction, finest);
                case PlanetKind.Craters: return Cratered(direction, finest);
                default: return Desert(direction, finest);
            }
        }

        // ---------------------------------------------------------------- Shapes

        float Land(Vector3d direction, double finest)
        {
            Vector3d wide = direction * 2.1;
            var bend = new Vector3d(Noise.At(wide, seed + 50), Noise.At(wide, seed + 51), Noise.At(wide, seed + 52));
            return Noise.Layers(direction + bend * 0.1, 0.75, 7, 0.52f, seed, finest / radius) + 0.05f;
        }

        float Ocean(Vector3d direction, double finest)
        {
            Vector3d p = direction * radius;
            float land = Land(direction, finest);
            float inland = Noise.Step(0.02f, 0.38f, land), dry = Noise.Step(0f, 0.05f, land);
            float height = land < 0f ? land * 2600f : land * 240f + inland * inland * 520f;
            if (dry <= 0f) return height;

            float mountains = Noise.Step(0.05f, 0.4f, Noise.Layers(direction, 0.45, 3, 0.5f, seed + 10, finest / radius)) * inland;
            if (mountains > 0f) height += mountains * Noise.Ridges(p, 11000.0, 7, seed + 20, finest) * 2500f;

            // Between plains and hills
            float rolling = 0.12f + 0.88f * Noise.Step(-0.1f, 0.45f, Noise.At(p / 6500.0, seed + 30));
            height += dry * rolling * 48f * Noise.Layers(p, 1300.0, 5, 0.42f, seed + 40, finest);
            return height + dry * Bumps(p, 0.7f, finest);
        }

        float Cratered(Vector3d direction, double finest)
        {
            Vector3d p = direction * radius;
            float height = Noise.Layers(direction, 0.9, 5, 0.5f, seed, finest / radius) * 800f;
            double size = 13000.0;
            for (int i = 0; i < 6; i++)
            {
                float shown = Noise.Shown(size * 0.5, finest);
                if (shown <= 0f) break;
                height += Noise.Craters(p, size, seed + 60 + i) * shown;
                size *= 0.36;
            }
            return height + 5f * Noise.Layers(p, 420.0, 3, 0.42f, seed + 40, finest) + Bumps(p, 0.5f, finest);
        }

        float Desert(Vector3d direction, double finest)
        {
            Vector3d p = direction * radius;
            float height = Noise.Layers(direction, 0.8, 5, 0.5f, seed, finest / radius) * 1300f;

            // Flat-topped mountains, in steps
            float mesa = Noise.Layers(p, 15000.0, 6, 0.48f, seed + 10, finest);
            height += Noise.Step(0.18f, 0.25f, mesa) * 420f + Noise.Step(0.4f, 0.46f, mesa) * 380f;

            // Dunes in rows across the wind, with flat ground in between
            float dunes = Noise.Step(0f, 0.4f, Noise.At(p / 5200.0, seed + 20)) * (1f - Noise.Step(0.1f, 0.2f, mesa)) * Noise.Shown(260.0, finest);
            if (dunes > 0f)
            {
                double sway = Noise.At(p / 900.0, seed + 21) * 260.0;
                float row = 1f - Math.Abs(Noise.At((p.x + sway) / 300.0, (p.y + p.x * 0.3) / 900.0, (p.z + sway) / 420.0, seed + 22));
                height += dunes * row * row * 17f;
            }
            return height + 7f * Noise.Layers(p, 1100.0, 4, 0.4f, seed + 40, finest) + Bumps(p, 0.35f, finest);
        }

        /// <summary>What you feel underfoot.</summary>
        float Bumps(Vector3d p, float height, double finest) =>
            height * (Noise.Layers(p, 65.0, 3, 0.45f, seed + 80, finest) + 0.16f * Noise.Layers(p, 9.0, 2, 0.5f, seed + 84, finest));

        // ---------------------------------------------------------------- Colours

        /// <param name="steepness">0 is flat, 1 is a vertical wall.</param>
        /// <param name="rise">How much the height changes from one painted point to the next. Makes smooth coastlines.</param>
        /// <returns>In linear colour space. Alpha is 1 on land and 0 on water.</returns>
        public Color Paint(Vector3d direction, float height, float steepness, double finest, float rise = 0f)
        {
            Vector3d p = direction * radius;
            float patches = Noise.Layers(p, 700.0, 4, 0.55f, seed + 90, finest) * 0.5f + Noise.Layers(p, 28.0, 2, 0.6f, seed + 95, finest) * 0.35f;
            switch (kind)
            {
                case PlanetKind.Ocean: return OceanColor(direction, p, height, steepness, patches, finest, rise);
                case PlanetKind.Craters: return CraterColor(direction, p, height, steepness, patches, finest);
                default: return DesertColor(direction, steepness, patches, finest);
            }
        }

        static readonly Color Deep = new Color(0.02f, 0.10f, 0.27f), Shallow = new Color(0.08f, 0.42f, 0.48f);
        static readonly Color Sand = new Color(0.78f, 0.69f, 0.49f), Dry = new Color(0.62f, 0.53f, 0.31f);
        static readonly Color Grass = new Color(0.30f, 0.43f, 0.17f), Forest = new Color(0.14f, 0.27f, 0.11f);
        static readonly Color Stone = new Color(0.41f, 0.38f, 0.35f), Snow = new Color(0.92f, 0.94f, 0.97f);

        Color OceanColor(Vector3d direction, Vector3d p, float height, float steepness, float patches, double finest, float rise)
        {
            float pole = (float)Math.Abs(direction.y);
            float cold = pole + 0.13f * Noise.Layers(direction, 0.3, 4, 0.5f, seed + 71, finest / radius);
            float ice = Noise.Step(0.925f, 0.94f, cold);
            float land = Math.Max(0f, Math.Min(1f, 0.5f + height / Math.Max(rise, 1e-4f)));
            Color sea = Linear(Mix(Mix(Shallow, Deep, 1f - (float)Math.Exp(Math.Min(0f, height) / 90f)), Snow, ice));
            sea.a = ice;
            if (land <= 0f) return sea;

            height = Math.Max(0f, height);
            float wet = Noise.Layers(direction, 0.5, 5, 0.5f, seed + 70, finest / radius) + (pole - 0.35f) * 0.5f;
            Color ground = Mix(Dry, Grass, Noise.Step(-0.22f, 0.06f, wet + patches * 0.25f));
            ground = Mix(ground, Forest, Noise.Step(0.1f, 0.3f, wet + patches * 0.45f) * (1f - Noise.Step(500f, 900f, height)));
            ground = Mix(Sand, ground, Noise.Step(6f, 24f, height + patches * 14f));
            ground = Mix(ground, Stone, Math.Max(Noise.Step(0.10f, 0.24f, steepness), Noise.Step(700f, 1300f, height + patches * 300f) * 0.8f));
            float snow = Math.Max(ice, Noise.Step(1700f, 2000f, height + patches * 300f + pole * 1000f) * (1f - Noise.Step(0.25f, 0.45f, steepness)));
            Color result = Mix(sea, Linear(Shade(Mix(ground, Snow, snow), 1f + patches * 0.3f)), land);
            result.a = sea.a + (1f - sea.a) * land;
            return result;
        }

        Color CraterColor(Vector3d direction, Vector3d p, float height, float steepness, float patches, double finest)
        {
            float dark = Noise.Step(-0.05f, 0.3f, Noise.Layers(direction, 0.8, 5, 0.5f, seed + 70, finest / radius) - height / 3000f);
            Color ground = Mix(new Color(0.63f, 0.59f, 0.55f), new Color(0.30f, 0.28f, 0.28f), dark);
            ground = Mix(ground, new Color(0.60f, 0.42f, 0.30f), 0.35f * Noise.Step(0.1f, 0.5f, Noise.Layers(direction, 0.4, 4, 0.5f, seed + 72, finest / radius)));
            // Loose dust slides off steep walls, and what is below is brighter
            ground = Mix(ground, new Color(0.74f, 0.71f, 0.68f), 0.6f * Noise.Step(0.05f, 0.2f, steepness));
            return Linear(Shade(ground, 1f + patches * 0.22f));
        }

        static readonly Color Rust = new Color(0.52f, 0.28f, 0.16f), Tan = new Color(0.78f, 0.57f, 0.37f), Cream = new Color(0.93f, 0.83f, 0.65f);

        Color DesertColor(Vector3d direction, float steepness, float patches, double finest)
        {
            // Winds have sorted the sand into bands around the planet
            double swirl = 0.09 * Noise.Layers(new Vector3d(direction.x, direction.y * 2.0, direction.z), 0.42, 7, 0.62f, seed + 70, finest / radius);
            double latitude = direction.y + swirl;
            float band = 0.5f + 0.75f * Noise.At(3.3, latitude * 7.0, 1.7, seed + 71) + 0.45f * Noise.At(8.1, latitude * 19.0, 4.2, seed + 72) +
                         0.2f * Noise.At(2.4, latitude * 47.0, 6.6, seed + 73);
            Color ground = band < 0.5f ? Mix(Rust, Tan, Noise.Step(0f, 0.5f, band)) : Mix(Tan, Cream, Noise.Step(0.5f, 1f, band));

            // Dark dust gathers here and there
            float dust = Noise.Layers(direction, 0.35, 7, 0.6f, seed + 75, finest / radius);
            ground = Mix(ground, new Color(0.40f, 0.23f, 0.15f), 0.55f * Noise.Step(0.12f, 0.42f, dust));

            // The great red plain
            double dx = Math.Atan2(direction.z, direction.x) - 2.2, dy = (direction.y + 0.3) * 2.4;
            float plain = (float)Math.Sqrt(dx * dx + dy * dy) / 0.28f + 0.2f * (float)(swirl / 0.09);
            ground = Mix(ground, Cream, Noise.Step(1.35f, 1.1f, plain) * 0.7f);
            ground = Mix(ground, new Color(0.62f, 0.20f, 0.11f), Noise.Step(1.05f, 0.85f, plain));

            ground = Mix(ground, new Color(0.46f, 0.25f, 0.15f), Noise.Step(0.14f, 0.3f, steepness) * 0.8f);
            return Linear(Shade(ground, 1f + patches * 0.2f));
        }

        static Color Mix(Color a, Color b, float t) => new Color(a.r + (b.r - a.r) * t, a.g + (b.g - a.g) * t, a.b + (b.b - a.b) * t);
        static Color Shade(Color color, float k) => new Color(color.r * k, color.g * k, color.b * k);
        static Color Linear(Color c) => new Color(Linear(c.r), Linear(c.g), Linear(c.b));
        static float Linear(float x) => (float)Math.Pow(Math.Max(0f, x), 2.2);
    }
}

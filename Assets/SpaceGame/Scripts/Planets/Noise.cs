using System;

namespace SpaceGame
{
    /// <summary>Smooth random patterns. Plain maths without Unity calls, so it can run on any thread.</summary>
    public static class Noise
    {
        /// <summary>Random hills and valleys of about size 1, from -1 to 1.</summary>
        public static float At(double x, double y, double z, int seed)
        {
            double floorX = Math.Floor(x), floorY = Math.Floor(y), floorZ = Math.Floor(z);
            int ix = (int)floorX, iy = (int)floorY, iz = (int)floorZ;
            float fx = (float)(x - floorX), fy = (float)(y - floorY), fz = (float)(z - floorZ);
            float u = Fade(fx), v = Fade(fy), w = Fade(fz);

            float a = Mix(Corner(ix, iy, iz, seed, fx, fy, fz), Corner(ix + 1, iy, iz, seed, fx - 1f, fy, fz), u);
            float b = Mix(Corner(ix, iy + 1, iz, seed, fx, fy - 1f, fz), Corner(ix + 1, iy + 1, iz, seed, fx - 1f, fy - 1f, fz), u);
            float c = Mix(Corner(ix, iy, iz + 1, seed, fx, fy, fz - 1f), Corner(ix + 1, iy, iz + 1, seed, fx - 1f, fy, fz - 1f), u);
            float d = Mix(Corner(ix, iy + 1, iz + 1, seed, fx, fy - 1f, fz - 1f), Corner(ix + 1, iy + 1, iz + 1, seed, fx - 1f, fy - 1f, fz - 1f), u);
            return Mix(Mix(a, b, v), Mix(c, d, v), w);
        }

        public static float At(Vector3d p, int seed) => At(p.x, p.y, p.z, seed);

        /// <summary>Patterns on top of each other, each about half the size of the one before.</summary>
        /// <param name="gain">How strong each one is compared to the one before.</param>
        /// <param name="finest">Leaves out what is too small to show on a grid with this spacing.</param>
        public static float Layers(Vector3d p, double size, int layers, float gain, int seed, double finest)
        {
            float sum = 0f, weight = 1f;
            for (int i = 0; i < layers; i++)
            {
                float shown = Shown(size, finest);
                if (shown <= 0f) break;
                sum += At(p.x / size + i * 7.3, p.y / size + i * 3.1, p.z / size - i * 5.7, seed + i) * (weight * shown);
                weight *= gain;
                size *= 0.47;
            }
            return sum;
        }

        /// <summary>Sharp mountain ridges, from 0 to about 1.</summary>
        public static float Ridges(Vector3d p, double size, int layers, int seed, double finest)
        {
            float sum = 0f, weight = 0.55f, before = 1f;
            for (int i = 0; i < layers; i++)
            {
                float shown = Shown(size, finest);
                if (shown <= 0f) break;
                float ridge = 1f - Math.Abs(At(p.x / size + i * 4.7, p.y / size - i * 6.1, p.z / size + i * 2.9, seed + i));
                ridge *= ridge;
                sum += ridge * before * weight * shown;
                before = ridge; // valleys stay smooth
                weight *= 0.48f;
                size *= 0.46;
            }
            return sum;
        }

        /// <summary>Round holes with a raised rim, in metres. About one of this size per area of size x size.</summary>
        public static float Craters(Vector3d p, double size, int seed)
        {
            int cx = (int)Math.Floor(p.x / size), cy = (int)Math.Floor(p.y / size), cz = (int)Math.Floor(p.z / size);
            double height = 0.0;
            for (int x = cx - 1; x <= cx + 1; x++)
                for (int y = cy - 1; y <= cy + 1; y++)
                    for (int z = cz - 1; z <= cz + 1; z++)
                    {
                        uint random = Hash(x, y, z, seed);
                        if ((random & 3) == 0) continue;
                        double dx = p.x - (x + 0.2 + 0.6 * Part(random, 2)) * size;
                        double dy = p.y - (y + 0.2 + 0.6 * Part(random, 9)) * size;
                        double dz = p.z - (z + 0.2 + 0.6 * Part(random, 16)) * size;
                        double radius = (0.12 + 0.28 * Part(random, 23)) * size;
                        double d = Math.Sqrt(dx * dx + dy * dy + dz * dz) / radius;
                        if (d >= 1.7) continue;
                        double bowl = d < 1.0 ? (d * d - 1.0) * 0.2 : 0.0;
                        double rim = Math.Exp(-(d - 1.0) * (d - 1.0) * 22.0) * 0.055;
                        height += (bowl + rim) * radius * Math.Min(1.0, (1.7 - d) * 3.0);
                    }
            return (float)height;
        }

        /// <summary>0 for what is too small to show on a grid with this spacing, 1 for what is big enough.</summary>
        public static float Shown(double size, double finest) => Clamp01((float)(size / finest * 0.5 - 1.0));

        public static float Clamp01(float x) => x < 0f ? 0f : x > 1f ? 1f : x;
        public static float Mix(float a, float b, float t) => a + (b - a) * t;

        /// <summary>From 0 at a to 1 at b, with a soft start and end.</summary>
        public static float Step(float a, float b, float x)
        {
            float t = Clamp01((x - a) / (b - a));
            return t * t * (3f - 2f * t);
        }

        static float Fade(float t) => t * t * t * (t * (t * 6f - 15f) + 10f);

        static double Part(uint random, int shift) => ((random >> shift) & 127) / 127.0;

        static uint Hash(int x, int y, int z, int seed)
        {
            unchecked
            {
                uint h = (uint)x * 0x8DA6B343u ^ (uint)y * 0xD8163841u ^ (uint)z * 0xCB1AB31Fu ^ (uint)seed * 0x9E3779B1u;
                h = (h ^ (h >> 15)) * 0x2C1B3C6Du;
                h = (h ^ (h >> 12)) * 0x297A2D39u;
                return h ^ (h >> 15);
            }
        }

        static float Corner(int ix, int iy, int iz, int seed, float x, float y, float z)
        {
            uint h = Hash(ix, iy, iz, seed) & 15;
            float u = h < 8 ? x : y;
            float v = h < 4 ? y : h == 12 || h == 14 ? x : z;
            return ((h & 1) == 0 ? u : -u) + ((h & 2) == 0 ? v : -v);
        }
    }
}

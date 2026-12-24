using System;
using UnityEngine;

namespace SpaceGame
{
    /// <summary>A neon strip: a straight line on the surface of the blocks.</summary>
    [Serializable]
    public sealed class StripData
    {
        /// <summary>Metres. A strip sticks out by half its width at both ends, so that corners are closed.</summary>
        public const float HalfWidth = 0.02f, Thickness = 0.016f;

        [Tooltip("In ship space, on the surface.")]
        public Vector3 from, to;
        [Tooltip("The side of the blocks that it is on.")]
        public int side;
        [Tooltip("Red, green and blue, 8 bits each.")]
        public int color;
        [Tooltip("Built with clipping on, where there is not a surface all along.")]
        public bool free;

        public float Length => (to - from).magnitude;

        /// <summary>The same strip with other ends.</summary>
        public StripData Between(Vector3 from, Vector3 to)
        {
            var copy = (StripData)MemberwiseClone();
            copy.from = from;
            copy.to = to;
            return copy;
        }
    }

    /// <summary>The colours of neon: a few with a name, and any other that the player mixes.</summary>
    public static class NeonColor
    {
        const float HueStep = 1f / 36f;

        public static readonly (string name, int color)[] All =
        {
            ("White", 0xEAF4FF), ("Warm white", 0xFFB870), ("Red", 0xFF1008), ("Orange", 0xFF5500), ("Yellow", 0xFFC400), ("Lime", 0x90FF00), ("Green", 0x00FF38),
            ("Mint", 0x00FFA0), ("Cyan", 0x00DCFF), ("Blue", 0x0848FF), ("Violet", 0x7018FF), ("Magenta", 0xF000FF), ("Pink", 0xFF2C80)
        };

        public static string Name(int color)
        {
            int index = Array.FindIndex(All, entry => entry.color == color);
            return index < 0 ? "own colour" : All[index].name.ToLower();
        }

        /// <summary>The one with a name that comes after this one.</summary>
        public static int Next(int color) => All[(Array.FindIndex(All, entry => entry.color == color) + 1) % All.Length].color;

        /// <summary>Goes around the rainbow. White becomes a colour first.</summary>
        public static int Turn(int color, int steps)
        {
            Color.RGBToHSV(ToColor(color), out float hue, out float saturation, out float value);
            if (saturation < 0.1f) saturation = 1f;
            Color turned = Color.HSVToRGB(Mathf.Repeat(hue + steps * HueStep, 1f), saturation, value);
            return Mathf.RoundToInt(turned.r * 255f) << 16 | Mathf.RoundToInt(turned.g * 255f) << 8 | Mathf.RoundToInt(turned.b * 255f);
        }

        public static Color ToColor(int color) => new Color((color >> 16 & 255) / 255f, (color >> 8 & 255) / 255f, (color & 255) / 255f);
    }
}

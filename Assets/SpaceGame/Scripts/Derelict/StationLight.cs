using UnityEngine;

namespace SpaceGame
{
    /// <summary>A lamp in a <see cref="Derelict"/>: dark until the power is back. Some never get well again.</summary>
    public class StationLight : MonoBehaviour
    {
        static readonly int EmissionColor = Shader.PropertyToID("_EmissionColor");
        const float StartSeconds = 0.9f;

        public Light lamp;
        public Renderer strip;
        [ColorUsage(false, true)] public Color glow = new Color(1.5f, 1.7f, 1.9f);
        [Tooltip("Keeps flickering.")]
        public bool faulty;

        MaterialPropertyBlock block;
        float brightness = -1f;
        float seed;
        float fullIntensity;
        bool on;

        /// <param name="seconds">Since this lamp got power. Less than 0 is before that.</param>
        public void Show(float seconds)
        {
            if (block == null)
            {
                block = new MaterialPropertyBlock();
                fullIntensity = lamp.intensity;
                seed = transform.position.x * 3.7f + transform.position.z * 1.3f;
            }
            on = seconds > 0f;
            // Like an old fluorescent tube: a few flashes before it stays on
            bool flash = seconds < StartSeconds && Mathf.PerlinNoise(seconds * 14f, seed) < 0.55f;
            Set(!on || flash ? 0f : 1f);
        }

        void Update()
        {
            if (on && faulty) Set(Mathf.PerlinNoise(Time.time * 6f, seed) > 0.42f ? 1f : 0.12f);
        }

        void Set(float level)
        {
            if (brightness == level) return;
            brightness = level;
            lamp.enabled = level > 0f;
            lamp.intensity = fullIntensity * level;
            block.SetColor(EmissionColor, glow * level);
            strip.SetPropertyBlock(block);
        }
    }
}

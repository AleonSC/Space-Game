using UnityEngine;

namespace SpaceGame
{
    /// <summary>Toggles the ship's interior lighting between full and dim.</summary>
    public class LightSwitch : Interactable
    {
        static readonly int EmissionColor = Shader.PropertyToID("_EmissionColor");

        public Light[] lights;
        public Renderer strips;
        public AudioSource sound;
        [Range(0f, 1f)] public float dimLevel = 0.12f;

        float[] fullIntensity;
        Color fullEmission;
        MaterialPropertyBlock block;
        bool dimmed;

        public override string Prompt => dimmed ? "Lights up" : "Dim the lights";

        void Awake()
        {
            block = new MaterialPropertyBlock();
            fullEmission = strips.sharedMaterial.GetColor(EmissionColor);
            fullIntensity = new float[lights.Length];
            for (int i = 0; i < lights.Length; i++) fullIntensity[i] = lights[i].intensity;
        }

        public override void Interact(PlayerController player)
        {
            dimmed = !dimmed;
            float level = dimmed ? dimLevel : 1f;
            for (int i = 0; i < lights.Length; i++) lights[i].intensity = fullIntensity[i] * level;
            block.SetColor(EmissionColor, fullEmission * level);
            strips.SetPropertyBlock(block);
            if (sound != null) sound.Play();
        }
    }
}

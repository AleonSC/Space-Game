using UnityEngine;

namespace SpaceGame
{
    /// <summary>Toggles the ship's interior lighting between full and dim.</summary>
    public class LightSwitch : Interactable
    {
        public ShipStructure structure;
        public AudioSource sound;
        [Range(0f, 1f)] public float dimLevel = 0.12f;

        bool Dimmed => structure.LightLevel < 1f;

        public override string Prompt => Dimmed ? "Lights up" : "Dim the lights";

        public override void Interact(PlayerController player)
        {
            structure.SetLightLevel(Dimmed ? 1f : dimLevel);
            if (sound != null) sound.Play();
        }
    }
}

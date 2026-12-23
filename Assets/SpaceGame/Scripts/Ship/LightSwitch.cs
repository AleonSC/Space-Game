using UnityEngine;

namespace SpaceGame
{
    /// <summary>Toggles the ship's interior lighting between full and dim.</summary>
    public class LightSwitch : Interactable
    {
        public ShipStructure structure;
        public AudioSource sound;
        [Range(0f, 1f)] public float dimLevel = 0.12f;

        bool dimmed;

        public override string Prompt => dimmed ? "Lights up" : "Dim the lights";

        public override void Interact(PlayerController player)
        {
            dimmed = !dimmed;
            structure.SetLightLevel(dimmed ? dimLevel : 1f);
            if (sound != null) sound.Play();
        }
    }
}

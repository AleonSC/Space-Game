using UnityEngine;

namespace SpaceGame
{
    /// <summary>A console that restores the hull. The player puts it in a room.</summary>
    public class RepairStation : Interactable
    {
        public ShipHull hull;
        public float repairPerSecond = 20f;
        public AudioSource sound;

        bool repairing;

        public override string Prompt =>
            repairing ? $"Repairing... {hull.Integrity:0}%" :
            hull.Integrity >= 100f ? "Hull at 100%" :
            $"Repair hull ({hull.Integrity:0}%)";

        public override void Interact(PlayerController player)
        {
            if (repairing || hull.Integrity >= 100f) return;
            repairing = true;
            if (sound != null) sound.Play();
        }

        void Update()
        {
            if (!repairing) return;
            hull.Repair(repairPerSecond * Time.deltaTime);
            if (hull.Integrity >= 100f) repairing = false;
        }
    }
}

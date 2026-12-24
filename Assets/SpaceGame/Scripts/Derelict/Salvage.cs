using UnityEngine;

namespace SpaceGame
{
    public enum Upgrade { OxygenTank, LongTether, DroneBattery }

    /// <summary>The one thing in a <see cref="Derelict"/> that is worth the trip. It makes the player's equipment better.</summary>
    public class Salvage : Interactable
    {
        public Derelict station;
        public Upgrade upgrade;
        [Tooltip("How much better. 2 is twice as good.")]
        public float factor = 2f;
        public Spacewalk spacewalk;
        public Drone drone;
        public Hud hud;
        public AudioSource sound;
        [Tooltip("What disappears when it is taken.")]
        public GameObject model;

        public override string Prompt =>
            upgrade == Upgrade.OxygenTank ? "Take the large oxygen tank" :
            upgrade == Upgrade.LongTether ? "Take the long tether" : "Take the drone battery";
        public override bool Available => !station.Salvaged;

        public override void Interact(PlayerController player)
        {
            station.TakeSalvage();
            model.SetActive(false);
            sound.Play();
            hud.ShowMessage(Apply(), 8f);
        }

        /// <summary>It was taken in an earlier session.</summary>
        public void Restore()
        {
            model.SetActive(false);
            Apply();
        }

        /// <returns>What the player has gained.</returns>
        string Apply()
        {
            switch (upgrade)
            {
                case Upgrade.OxygenTank:
                    spacewalk.oxygenSeconds *= factor;
                    return $"Large oxygen tank: {spacewalk.oxygenSeconds / 60f:0} minutes outside from now on.";
                case Upgrade.LongTether:
                    spacewalk.tether.length *= factor;
                    return $"Long tether: {spacewalk.tether.length:0} m from now on.";
                default:
                    drone.batterySeconds *= factor;
                    drone.range *= factor;
                    return $"Drone battery: {drone.batterySeconds / 60f:0} minutes and {drone.range / 1000f:0} km from now on.";
            }
        }
    }
}

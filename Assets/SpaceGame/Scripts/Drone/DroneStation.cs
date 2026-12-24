using UnityEngine;
using UnityEngine.UI;

namespace SpaceGame
{
    /// <summary>
    /// The console to fly the <see cref="Drone"/> from, with its launch tube. The player puts it in the ship.
    /// </summary>
    public class DroneStation : Interactable
    {
        public Drone drone;
        [Tooltip("The drone on its pad.")]
        public Transform docked;
        [Tooltip("Right in front of the screen.")]
        public Transform view;
        public Text status;
        [Tooltip("How far it is lifted until it is out of sight (m).")]
        public float tube = 1.4f;
        [Tooltip("Just above the ship over this station (m). Set by the ship.")]
        public float roof = 3.4f;

        Vector3 pad;

        /// <summary>Where the drone leaves the ship. The ship always stands level at the world origin.</summary>
        public Vector3 Hatch => new Vector3(docked.position.x, roof, docked.position.z);

        public override string Prompt =>
            drone.CanTakeOver ? $"Take control of the drone, {Hud.FormatDistance(drone.Distance)} away" :
            drone.Out ? $"Drone flying back, {Hud.FormatDistance(drone.Distance)} away" :
            drone.Problem ?? "Launch the drone";

        public override bool Available => drone.Docked || drone.Out;

        void Awake() => pad = docked.localPosition;

        public override void Interact(PlayerController player)
        {
            if (drone.CanTakeOver) drone.TakeOver(player);
            else drone.Launch(this, player);
        }

        void Update()
        {
            float lift = drone.Station == this ? drone.Lift : 0f;
            docked.localPosition = pad + Vector3.up * (tube * Mathf.SmoothStep(0f, 1f, lift));
            if (docked.gameObject.activeSelf != lift < 1f) docked.gameObject.SetActive(lift < 1f);
            status.text = $"<size=46>DRONE</size>\n{Status()}\n<size=46>battery {drone.Battery * 100f:0}%</size>";
        }

        string Status() =>
            drone.Out ? "FLYING BACK" : !drone.Docked ? "HATCH OPEN" :
            drone.Problem == null ? "READY" : drone.ship.AtRest ? "CHARGING" : "SHIP MOVING";
    }
}

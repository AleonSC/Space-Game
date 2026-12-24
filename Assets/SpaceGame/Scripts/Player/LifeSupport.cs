using UnityEngine;

namespace SpaceGame
{
    /// <summary>
    /// Looks after the player in the ship. Where the hull has a hole there is no air, so the suit has to do. Without
    /// oxygen left, or after falling out, the player gets back to the cockpit.
    /// </summary>
    public class LifeSupport : MonoBehaviour
    {
        public PlayerController player;
        public Spacewalk spacewalk;
        public ShipStructure structure;
        public BuildMode building;
        public Airlock airlock;
        public ShipFlight ship;
        public Hud hud;

        bool explained;

        void Update()
        {
            if (GameSession.Paused || Time.deltaTime <= 0f) return;
            bool inShip = player.ControlEnabled && !player.Outside && !ship.docking.Aboard && airlock.Idle;
            // On a planet it is as safe as outside. While building, there is no hurry.
            bool noAir = inShip && !building.Active && !ship.gear.Landed && !structure.Air.CanBreathe(structure.transform.InverseTransformPoint(player.head.position));
            if (noAir && !spacewalk.NoAir && !explained)
            {
                explained = true;
                hud.ShowMessage($"There is no air here: the hull has a hole. Press {Control.Build.Key()} to find it.", 6f);
            }
            if (!noAir) explained = false;
            spacewalk.NoAir = noAir;

            if (noAir && spacewalk.Blackout >= 1f)
            {
                structure.BringPlayerBack();
                spacewalk.Refill();
                hud.ShowMessage("You ran out of oxygen. You only just made it to the cockpit.", 6f);
            }
            else if (inShip && structure.PlayerFeet.y < ship.Shape.whole.min.y - 1.5f)
            {
                structure.BringPlayerBack();
                hud.ShowMessage("You fell out of the ship. The suit brought you back.", 5f);
            }
        }
    }
}

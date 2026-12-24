using UnityEngine;
using UnityEngine.UI;

namespace SpaceGame
{
    /// <summary>
    /// The control panel in the airlock. Seals one door, changes the pressure, then opens the other.
    /// In space a spacewalk begins. On a planet a ramp leads down to the ground. Docked, a tube leads to the station.
    /// </summary>
    public class Airlock : Interactable
    {
        enum State { Pressurised, Venting, Vacuum, Filling }

        const float NeedsLanding = 20000f; // too close to a planet to float outside (m)

        public ShipFlight ship;
        public Spacewalk spacewalk;
        public Ramp ramp;
        public Hud hud;
        public SlidingDoor innerDoor, outerDoor;
        public TetherSpot tetherSpot;
        public Light lamp;
        public Text status;
        public AudioSource hiss;
        public float cycleSeconds = 3f;

        [Header("Chamber")]
        [Tooltip("The whole module, which moves with the layout of the ship. The rest is relative to it.")]
        public Transform module;
        public Vector3 chamberCenter;
        public Vector3 chamberSize;

        [Header("Collision")]
        [Tooltip("Simple boxes for walking around inside.")]
        public GameObject[] insideCollision;
        [Tooltip("The detailed hull, used in vacuum and by the drone.")]
        public GameObject[] outsideCollision;

        static readonly Color Safe = new Color(0.88f, 0.95f, 1f);
        static readonly Color Working = new Color(1f, 0.6f, 0.2f);
        static readonly Color Danger = new Color(1f, 0.25f, 0.15f);

        State state;
        float cycleTime;

        /// <summary>Not in the middle of something, and the hatch is closed.</summary>
        public bool Idle => state == State.Pressurised;

        /// <summary>The player is far enough inside for both doors to close.</summary>
        public bool PlayerInChamber
        {
            get
            {
                Vector3 offset = module.InverseTransformPoint(spacewalk.player.head.position) - chamberCenter;
                return Mathf.Abs(offset.x) < chamberSize.x * 0.5f && Mathf.Abs(offset.y) < chamberSize.y * 0.5f &&
                       Mathf.Abs(offset.z) < chamberSize.z * 0.5f;
            }
        }

        public override string Prompt =>
            state == State.Vacuum ? "Close the hatch" :
            CanOpen ? ship.docking.Docked ? $"Board {ship.docking.Station.label}" : "Go outside" :
            ship.OnAutopilot ? "Wait until the ship has stopped" :
            OverPlanet ? "Land the ship to go outside" :
            ship.Pull > 0f ? "Get away from the black hole to use the airlock" : "Stop the ship to use the airlock";

        public override bool Available => PlayerInChamber && (state == State.Pressurised || state == State.Vacuum);

        bool OverPlanet => !ship.tesseract.Inside && !ship.gear.Landed && !ship.docking.Docked && ship.space.Altitude(ship.Position) < NeedsLanding;
        bool CanOpen => ship.docking.Active ? ship.docking.Ready : ship.AtRest && !OverPlanet;
        /// <summary>There is air on both sides of the hatch.</summary>
        bool AirOutside => ship.docking.Docked && ship.docking.Station.Powered;
        PlayerController Player => spacewalk.player;

        void OnEnable() => spacewalk.NeedsRescue += Rescue;
        void OnDisable() => spacewalk.NeedsRescue -= Rescue;

        public override void Interact(PlayerController player)
        {
            if (state == State.Vacuum)
            {
                if (spacewalk.Tethered) spacewalk.ClipTo(tetherSpot); // so the line does not run through the closing hatch
                ramp.Retract();
                outerDoor.mode = DoorMode.Closed;
                StartCycle(State.Filling);
            }
            else if (CanOpen)
            {
                innerDoor.mode = DoorMode.Closed;
                StartCycle(State.Venting);
            }
        }

        void StartCycle(State next)
        {
            state = next;
            cycleTime = 0f;
        }

        void Update()
        {
            if (state == State.Venting || state == State.Filling) Cycle();
            if (!spacewalk.Active) spacewalk.helmetLamp.enabled = Player.Outside && ship.space.sunLight.intensity < 0.4f;
            ShowStatus();
        }

        void Cycle()
        {
            bool leaving = state == State.Venting;
            SlidingDoor closing = leaving ? innerDoor : outerDoor;
            if (!closing.IsClosed)
            {
                // Slipped out while the door was closing: open it again.
                if (PlayerInChamber) return;
                SetState(leaving ? State.Pressurised : State.Vacuum);
                if (ship.gear.Landed && !leaving) ramp.Extend();
                return;
            }

            if (cycleTime <= 0f) hiss.Play();
            cycleTime += Time.deltaTime;
            if (cycleTime < (AirOutside ? 1f : cycleSeconds)) return;

            if (leaving)
            {
                SetState(State.Vacuum);
                if (ship.docking.Docked)
                {
                    if (!AirOutside) spacewalk.Begin(null);
                    ship.docking.Station.Board(hud);
                    return;
                }
                if (ship.gear.Landed)
                {
                    ramp.Extend();
                    Player.SetOutside(true);
                    return;
                }
                spacewalk.Begin(tetherSpot);
                hud.ShowMessage("Clip on to another tether spot to go further.", 7f);
            }
            else
            {
                StepInside(module.InverseTransformPoint(Player.transform.position));
            }
        }

        void Rescue()
        {
            string cause = spacewalk.Oxygen > 0f ? "" : "You ran out of oxygen. ";
            StepInside(chamberCenter);
            hud.ShowMessage(cause + (ship.docking.Docked ? "You only just made it back." : "The ship reeled you back in."), 7f);
        }

        /// <param name="feet">Relative to the module.</param>
        void StepInside(Vector3 feet)
        {
            // Clear of the walls, for a body wider than the suit was
            Vector3 reach = chamberSize * 0.5f;
            feet.x = Mathf.Clamp(feet.x, chamberCenter.x - reach.x, chamberCenter.x + reach.x);
            feet.y = 0.02f;
            feet.z = Mathf.Clamp(feet.z, chamberCenter.z - reach.z, chamberCenter.z + reach.z);
            feet = module.TransformPoint(feet);
            SetState(State.Pressurised);
            if (spacewalk.Active)
            {
                spacewalk.End(feet);
                return;
            }
            Player.SetOutside(false);
            Player.Teleport(feet);
        }

        void SetState(State next)
        {
            state = next;
            bool vacuum = next == State.Vacuum;
            innerDoor.mode = vacuum ? DoorMode.Closed : DoorMode.Automatic;
            outerDoor.mode = vacuum ? DoorMode.Open : DoorMode.Closed;
            UseHullCollision(vacuum);
        }

        /// <summary>For something that floats around the ship. While it is on, nobody can walk in the cockpit or the airlock.</summary>
        public void UseHullCollision(bool on)
        {
            foreach (GameObject part in insideCollision) part.SetActive(!on);
            foreach (GameObject part in outsideCollision) part.SetActive(on);
        }

        void ShowStatus()
        {
            string text;
            switch (state)
            {
                case State.Venting:
                    text = "DEPRESSURISING";
                    lamp.color = Working;
                    break;
                case State.Filling:
                    text = "PRESSURISING";
                    lamp.color = Working;
                    break;
                case State.Vacuum:
                    text = Player.Outside || AirOutside ? "HATCH OPEN" : "VACUUM";
                    lamp.color = AirOutside ? Safe : Danger;
                    break;
                default:
                    text = CanOpen ? ship.docking.Docked ? "DOCKED" : "READY" : OverPlanet && ship.AtRest ? "NOT LANDED" : "SHIP MOVING";
                    lamp.color = Safe;
                    break;
            }
            status.text = $"<size=30>AIRLOCK</size>\n{text}";
        }
    }
}

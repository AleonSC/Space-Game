using UnityEngine;
using UnityEngine.UI;

namespace SpaceGame
{
    /// <summary>The control panel in the airlock. Seals one door, changes the pressure, then opens the other.</summary>
    public class Airlock : Interactable
    {
        enum State { Pressurised, Venting, Vacuum, Filling }

        public ShipFlight ship;
        public Spacewalk spacewalk;
        public Hud hud;
        public SlidingDoor innerDoor, outerDoor;
        public TetherSpot tetherSpot;
        public Light lamp;
        public Text status;
        public AudioSource hiss;
        public float cycleSeconds = 3f;

        [Header("Chamber, in ship space")]
        public Vector3 chamberCenter;
        public Vector3 chamberSize;

        [Header("Collision")]
        [Tooltip("Simple boxes for walking around inside.")]
        public GameObject[] insideCollision;
        [Tooltip("The detailed hull, used in vacuum.")]
        public GameObject[] outsideCollision;

        static readonly Color Safe = new Color(0.88f, 0.95f, 1f);
        static readonly Color Working = new Color(1f, 0.6f, 0.2f);
        static readonly Color Danger = new Color(1f, 0.25f, 0.15f);

        State state;
        float cycleTime;

        /// <summary>The player is far enough inside for both doors to close.</summary>
        public bool PlayerInChamber
        {
            get
            {
                Vector3 offset = ship.transform.InverseTransformPoint(spacewalk.player.head.position) - chamberCenter;
                return Mathf.Abs(offset.x) < chamberSize.x * 0.5f && Mathf.Abs(offset.y) < chamberSize.y * 0.5f &&
                       Mathf.Abs(offset.z) < chamberSize.z * 0.5f;
            }
        }

        public override string Prompt =>
            state == State.Vacuum ? "Close the hatch" :
            ship.AtRest ? "Go outside" :
            ship.Pull > 0f ? "Get away from the black hole to use the airlock" : "Stop the ship to use the airlock";

        public override bool Available => PlayerInChamber && (state == State.Pressurised || state == State.Vacuum);

        void OnEnable() => spacewalk.NeedsRescue += Rescue;
        void OnDisable() => spacewalk.NeedsRescue -= Rescue;

        public override void Interact(PlayerController player)
        {
            if (state == State.Vacuum)
            {
                spacewalk.ClipTo(tetherSpot); // so the line does not run through the closing hatch
                outerDoor.mode = DoorMode.Closed;
                StartCycle(State.Filling);
            }
            else if (ship.AtRest)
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
            ShowStatus();
        }

        void Cycle()
        {
            bool leaving = state == State.Venting;
            SlidingDoor closing = leaving ? innerDoor : outerDoor;
            if (!closing.IsClosed)
            {
                // Slipped out while the door was closing: open it again.
                if (!PlayerInChamber) SetState(leaving ? State.Pressurised : State.Vacuum);
                return;
            }

            if (cycleTime <= 0f) hiss.Play();
            cycleTime += Time.deltaTime;
            if (cycleTime < cycleSeconds) return;

            if (leaving)
            {
                SetState(State.Vacuum);
                spacewalk.Begin(tetherSpot);
                hud.ShowMessage("Clip on to another tether spot to go further.", 7f);
            }
            else
            {
                Vector3 position = spacewalk.transform.position;
                StepInside(new Vector3(position.x, 0f, position.z));
            }
        }

        void Rescue()
        {
            string cause = spacewalk.Oxygen > 0f ? "" : "You ran out of oxygen. ";
            StepInside(chamberCenter);
            hud.ShowMessage(cause + "The ship reeled you back in.", 7f);
        }

        void StepInside(Vector3 feet)
        {
            // Clear of the walls, for a body wider than the suit was
            Vector3 reach = chamberSize * 0.5f;
            feet.x = Mathf.Clamp(feet.x, chamberCenter.x - reach.x, chamberCenter.x + reach.x);
            feet.y = 0.02f;
            feet.z = Mathf.Clamp(feet.z, chamberCenter.z - reach.z, chamberCenter.z + reach.z);
            SetState(State.Pressurised);
            spacewalk.End(feet);
        }

        void SetState(State next)
        {
            state = next;
            bool vacuum = next == State.Vacuum;
            innerDoor.mode = vacuum ? DoorMode.Closed : DoorMode.Automatic;
            outerDoor.mode = vacuum ? DoorMode.Open : DoorMode.Closed;
            foreach (GameObject part in insideCollision) part.SetActive(!vacuum);
            foreach (GameObject part in outsideCollision) part.SetActive(vacuum);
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
                    text = "VACUUM";
                    lamp.color = Danger;
                    break;
                default:
                    text = ship.AtRest ? "READY" : "SHIP MOVING";
                    lamp.color = Safe;
                    break;
            }
            status.text = $"<size=30>AIRLOCK</size>\n{text}";
        }
    }
}

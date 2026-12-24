using UnityEngine;

namespace SpaceGame
{
    /// <summary>Sit down to fly, stand up to walk around. The ship keeps its throttle setting when you leave, or stays in warp.</summary>
    public class PilotSeat : Interactable
    {
        public ShipFlight ship;
        public CameraRig cameraRig;
        public Transform pilotHead;
        public Transform standPoint;
        public ChaseView chaseView;

        [Header("Mouse steering")]
        public float mousePixelsToFullDeflection = 320f;
        public float selfCentering = 0.35f;
        public float throttleRate = 0.6f;

        PlayerController pilot;
        Vector2 stick;
        Vector2 lookAngles;

        public bool Occupied => pilot != null;
        public bool ChaseViewActive { get; private set; }
        /// <summary>Virtual joystick position, -1..1 on each axis.</summary>
        public Vector2 Stick => stick;

        public override string Prompt => "Take the helm";
        public override bool Available => !Occupied;

        public override void Interact(PlayerController player)
        {
            pilot = player;
            pilot.ReleaseControl();
            stick = lookAngles = Vector2.zero;
            pilotHead.localRotation = Quaternion.identity;
            cameraRig.Follow(pilotHead, 0.9f);
        }

        void Leave()
        {
            ship.controls = default;
            SetChaseView(false, 0f);
            pilot.TakeControl(standPoint);
            cameraRig.Follow(pilot.head, 0.7f);
            pilot = null;
        }

        void Update()
        {
            if (!Occupied || GameSession.Paused) return;
            if (GameInput.ConsumeInteract())
            {
                Leave();
                return;
            }

            if (GameInput.ViewPressed) SetChaseView(!ChaseViewActive, 0.6f);
            if (GameInput.AllStopPressed) ship.AllStop();
            if (GameInput.WarpPressed) ship.warp.Toggle();
            if (GameInput.LandPressed)
            {
                if (ship.docking.Possible) ship.docking.Toggle();
                else ship.gear.Toggle();
            }
            ship.ChangeThrottle(GameInput.ThrottleChange * throttleRate * Time.deltaTime);

            if (GameInput.FreeLook) LookAround();
            else Steer();

            Vector2 steer = Vector2.ClampMagnitude(stick + GameInput.SteerStick, 1f);
            ship.controls = new ShipControls
            {
                pitch = steer.y,
                yaw = steer.x,
                roll = GameInput.Roll,
                strafe = Vector2.ClampMagnitude(GameInput.Strafe, 1f),
                boost = GameInput.Boost
            };
        }

        void Steer()
        {
            stick += GameInput.MouseDelta / mousePixelsToFullDeflection;
            stick = Vector2.ClampMagnitude(stick, 1f);
            stick = Vector2.MoveTowards(stick, Vector2.zero, selfCentering * Time.deltaTime);

            lookAngles = Vector2.Lerp(lookAngles, Vector2.zero, 1f - Mathf.Exp(-8f * Time.deltaTime));
            ApplyLook();
        }

        void LookAround()
        {
            stick = Vector2.zero;
            Vector2 look = GameInput.Look;
            float yawLimit = ChaseViewActive ? 180f : 130f;
            lookAngles.x = Mathf.Clamp(lookAngles.x + look.x, -yawLimit, yawLimit);
            lookAngles.y = Mathf.Clamp(lookAngles.y - look.y, -75f, 75f);
            ApplyLook();
        }

        void ApplyLook()
        {
            chaseView.lookAngles = lookAngles;
            pilotHead.localRotation = Quaternion.Euler(lookAngles.y, lookAngles.x, 0f);
        }

        void SetChaseView(bool active, float blendSeconds)
        {
            if (ChaseViewActive == active) return;
            ChaseViewActive = active;
            lookAngles = Vector2.zero;
            ApplyLook();
            cameraRig.Follow(active ? chaseView.viewPoint : pilotHead, blendSeconds);
        }
    }
}

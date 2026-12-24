using UnityEngine;

namespace SpaceGame
{
    /// <summary>
    /// A small remote-controlled craft for looking around outside. The player flies it through its camera, from a
    /// <see cref="DroneStation"/>. The ship has to stand still meanwhile, so everything here is in world space.
    /// Without the player it flies home by itself.
    /// </summary>
    [DefaultExecutionOrder(-40)] // after the ship has moved the universe
    [RequireComponent(typeof(CharacterController))]
    public class Drone : MonoBehaviour
    {
        enum State { Docked, Launching, Flying, Returning, Docking }

        const float LiftSeconds = 1.3f;
        const float LongestReturn = 60f;    // seconds. After that it is just put back.
        const float NearGround = 8000f;     // metres. Below this, up is away from the planet.
        const float EnoughToLaunch = 0.25f; // of the battery

        public ShipFlight ship;
        public Airlock airlock;
        public CameraRig cameraRig;
        public Hud hud;
        [Tooltip("Everything that can be seen of it.")]
        public GameObject body;
        [Tooltip("Leans into the movement.")]
        public Transform model;
        [Tooltip("Its camera, and the view from behind it.")]
        public Transform eye, chaseView;
        public AudioSource motor, impactSound;

        [Header("Flight (m/s, m/s²)")]
        public float cruiseSpeed = 30f;
        public float boostSpeed = 120f;
        public float returnSpeed = 200f;
        public float acceleration = 40f;
        public float boostAcceleration = 90f;
        public float radius = 0.35f;
        public float bounce = 0.25f;

        [Header("Limits")]
        [Tooltip("Metres")]
        public float range = 3000f;
        public float batterySeconds = 300f;
        [Tooltip("How much faster the battery drains at full speed.")]
        public float boostDrain = 3f;
        public float chargeSeconds = 25f;

        State state;
        CharacterController hull;
        PlayerController pilot;
        Vector3 velocity;
        Quaternion level = Quaternion.identity; // upright, and the way it looked at the start
        float yaw, pitch;
        float glitch, returning;
        bool warnedSignal, warnedBattery, explained;

        /// <summary>Where it was launched from. Null after the station has been removed.</summary>
        public DroneStation Station { get; private set; }
        /// <summary>From the pad (0) up through the tube to the hatch in the roof (1).</summary>
        public float Lift { get; private set; }
        /// <summary>0 to 1. At 0 there is just enough left to fly home.</summary>
        public float Battery { get; private set; } = 1f;
        /// <summary>The player sees through its camera.</summary>
        public bool Controlled => state == State.Flying;
        /// <summary>The player is at the controls, or about to be.</summary>
        public bool InUse => pilot != null;
        /// <summary>Outside the ship, with or without the player.</summary>
        public bool Out => state == State.Flying || state == State.Returning;
        public bool Docked => state == State.Docked;
        public bool OutsideView { get; private set; }
        public float Speed => velocity.magnitude;
        public Vector3 Velocity => velocity;
        public float Altitude => ship.space.Altitude(ship.space.ToUniverse(transform.position));
        /// <summary>Metres from the ship.</summary>
        public float Distance => Station != null ? (transform.position - Station.Hatch).magnitude : 0f;
        /// <summary>1 at the ship, 0 where the connection breaks.</summary>
        public float Signal => Mathf.Clamp01(1f - Distance / range);
        /// <summary>How much of the picture is lost in noise, 0 to 1.</summary>
        public float Interference
        {
            get
            {
                float weak = Controlled ? Mathf.InverseLerp(0.25f, 0f, Signal) : 0f;
                return Mathf.Max(glitch, weak * weak * 0.7f);
            }
        }

        /// <summary>Why it can't be launched now, or null.</summary>
        public string Problem =>
            ship.tesseract.Inside ? "No signal in here" :
            ship.Pull > 0f ? "Get away from the black hole to launch the drone" :
            ship.OnAutopilot && !ship.AtRest ? "Wait until the ship has stopped" :
            !ship.AtRest ? "Stop the ship to launch the drone" :
            Battery < EnoughToLaunch ? $"Drone charging, {Battery * 100f:0}%" : null;

        /// <summary>On its way home, and close enough to take over again.</summary>
        public bool CanTakeOver => state == State.Returning && ship.AtRest && Signal > 0.1f && Battery > 0.05f;

        Vector3 Up => Altitude < NearGround ? ToWorld(ship.space.Up(ship.space.ToUniverse(transform.position))) : Vector3.up;

        void Awake()
        {
            hull = GetComponent<CharacterController>();
            hull.enabled = false;
            body.SetActive(false);
        }

        Vector3 ToWorld(Vector3 universeDirection) => Quaternion.Inverse(ship.Rotation) * universeDirection;

        // ---------------------------------------------------------------- Control

        public void Launch(DroneStation station, PlayerController player)
        {
            if (!Docked || Problem != null) return;
            Station = station;
            pilot = player;
            pilot.ReleaseControl();
            cameraRig.Follow(station.view, LiftSeconds * 0.8f);
            state = State.Launching;
        }

        /// <summary>Back in control of a drone that was flying home.</summary>
        public void TakeOver(PlayerController player)
        {
            if (!CanTakeOver) return;
            pilot = player;
            pilot.ReleaseControl();
            Face(transform.forward, 0f);
            Connect();
        }

        void TakeOff()
        {
            transform.position = Station.Hatch;
            Face(Vector3.forward, 12f);
            velocity = Up * 5f;
            body.SetActive(true);
            Connect();
            if (explained) return;
            explained = true;
            hud.ShowMessage($"Beacons can be recovered with the drone too. {Control.Use.Key()} brings it back.", 7f);
        }

        void Connect()
        {
            state = State.Flying;
            hull.enabled = true;
            airlock.UseHullCollision(true);
            OutsideView = warnedSignal = warnedBattery = false;
            cameraRig.Follow(eye, 0f);
            glitch = 1f;
            motor.Play();
        }

        /// <summary>The player is back at the station, and the drone comes home by itself.</summary>
        void Disconnect(string message)
        {
            state = State.Returning;
            returning = 0f;
            hull.enabled = false;
            airlock.UseHullCollision(false);
            pilot.TakeControl(pilot.transform.position, pilot.transform.eulerAngles.y);
            cameraRig.Follow(pilot.head, 0f);
            pilot = null;
            glitch = 1f;
            motor.Stop();
            hud.ShowMessage(message, 4f);
        }

        void Dock()
        {
            body.SetActive(false);
            velocity = Vector3.zero;
            state = Station != null ? State.Docking : State.Docked;
            Lift = Station != null ? 1f : 0f;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (GameSession.Paused || dt <= 0f) return;
            glitch = Mathf.MoveTowards(glitch, 0f, dt / 0.7f);

            switch (state)
            {
                case State.Docked:
                    Battery = Mathf.Min(1f, Battery + dt / chargeSeconds);
                    break;

                case State.Launching:
                    Lift = Mathf.Min(1f, Lift + dt / LiftSeconds);
                    glitch = Mathf.Max(glitch, Mathf.InverseLerp(0.75f, 1f, Lift));
                    if (Lift >= 1f) TakeOff();
                    break;

                case State.Flying:
                    Fly(dt);
                    break;

                case State.Returning:
                    Return(dt);
                    break;

                case State.Docking:
                    Lift = Station != null ? Mathf.Max(0f, Lift - dt / LiftSeconds) : 0f;
                    if (Lift <= 0f) state = State.Docked;
                    break;
            }
        }

        // ---------------------------------------------------------------- Flying

        void Fly(float dt)
        {
            if (GameInput.ConsumeInteract())
            {
                Disconnect("The drone is flying back.");
                return;
            }
            if (GameInput.ViewPressed)
            {
                OutsideView = !OutsideView;
                cameraRig.Follow(OutsideView ? chaseView : eye, 0.4f);
            }

            Look(dt);
            Vector3 input = Vector3.ClampMagnitude(GameInput.Thrust, 1f);
            bool boost = GameInput.Boost && input.sqrMagnitude > 0.01f;
            Vector3 wanted = transform.rotation * new Vector3(input.x, 0f, input.z) + level * Vector3.up * input.y;
            wanted = Vector3.ClampMagnitude(wanted, 1f) * (boost ? boostSpeed : cruiseSpeed);
            bool fast = boost || Speed > cruiseSpeed * 1.05f;
            velocity = Vector3.MoveTowards(velocity, wanted, (fast ? boostAcceleration : acceleration) * dt);

            Vector3 before = transform.position;
            if (hull.Move(velocity * dt) != CollisionFlags.None)
            {
                // Keep only the speed that was left after sliding along the hull of the ship.
                Vector3 left = Vector3.ClampMagnitude((transform.position - before) / dt, velocity.magnitude);
                Hit((velocity - left).magnitude);
                velocity = left;
            }
            StayClear(radius);
            Lean(dt);

            motor.volume = 0.1f + 0.22f * Mathf.Clamp01(Speed / boostSpeed);
            motor.pitch = 0.85f + 0.75f * Mathf.Clamp01(Speed / boostSpeed);
            Battery = Mathf.Max(0f, Battery - dt / batterySeconds * (boost ? boostDrain : 1f));
            CheckLimits();
        }

        void Look(float dt)
        {
            // Turns upright slowly, along with the ground of a small planet
            Vector3 up = level * Vector3.up;
            level = Quaternion.FromToRotation(up, Vector3.RotateTowards(up, Up, 0.7f * dt, 0f)) * level;
            level = level.normalized;

            Vector2 look = GameInput.Look;
            yaw = Mathf.Repeat(yaw + look.x, 360f);
            pitch = Mathf.Clamp(pitch - look.y, -88f, 88f);
            transform.rotation = (level * Quaternion.Euler(pitch, yaw, 0f)).normalized;
        }

        /// <summary>Upright, looking along a direction.</summary>
        void Face(Vector3 forward, float down)
        {
            Vector3 up = Up;
            forward -= up * Vector3.Dot(forward, up);
            if (forward.sqrMagnitude < 0.01f) forward = Vector3.Cross(Vector3.right, up);
            level = Quaternion.LookRotation(forward, up);
            yaw = 0f;
            pitch = down;
            transform.rotation = level * Quaternion.Euler(pitch, 0f, 0f);
        }

        void Lean(float dt)
        {
            Vector3 local = Quaternion.Inverse(transform.rotation) * velocity / cruiseSpeed;
            Quaternion lean = Quaternion.Euler(Mathf.Clamp(local.z, -1f, 1f) * 16f, 0f, Mathf.Clamp(local.x, -1f, 1f) * -20f);
            model.localRotation = Quaternion.Slerp(model.localRotation, lean, 1f - Mathf.Exp(-6f * dt));
        }

        void CheckLimits()
        {
            if (Signal <= 0f) Disconnect("Signal lost. The drone is flying back.");
            else if (Battery <= 0f) Disconnect("Battery low. The drone is flying back.");
            else if (!ship.AtRest) Disconnect("The ship is moving. The drone is flying back.");
            else if (Signal < 0.2f && !warnedSignal)
            {
                warnedSignal = true;
                hud.ShowMessage("Weak signal. Turn back.", 4f);
            }
            else if (Battery < 0.2f && !warnedBattery)
            {
                warnedBattery = true;
                hud.ShowMessage("The drone's battery is running low.", 4f);
            }
            if (Signal > 0.3f) warnedSignal = false;
        }

        // ---------------------------------------------------------------- Obstacles

        /// <summary>Out of asteroids, stations and the ground. Only the ship has colliders, and a derelict close to it.</summary>
        void StayClear(float room)
        {
            for (int i = 0; i < SpaceObstacle.All.Count; i++)
            {
                SpaceObstacle obstacle = SpaceObstacle.All[i];
                if (!obstacle.IsSolid) continue;
                Vector3 away = transform.position - obstacle.transform.position;
                float gap = away.magnitude - obstacle.radius - room;
                if (gap < 0f) Push(away.normalized, -gap, away.normalized);
            }

            float height = Altitude - room;
            if (height >= 0f) return;
            Vector3 place = ship.space.ToUniverse(transform.position);
            Push(ToWorld(ship.space.Up(place)), -height, ToWorld(ship.space.GroundNormal(place)));
        }

        void Push(Vector3 direction, float distance, Vector3 normal)
        {
            if (hull.enabled) hull.Move(direction * distance);
            else transform.position += direction * distance;

            float closing = -Vector3.Dot(velocity, normal);
            if (closing <= 0f) return;
            velocity += normal * (closing * (1f + bounce));
            Hit(closing);
        }

        void Hit(float speed)
        {
            if (speed < 6f || !Controlled) return;
            float strength = Mathf.Clamp01(speed / 60f);
            glitch = Mathf.Max(glitch, 0.3f + 0.6f * strength);
            cameraRig.Shake(0.25f + 0.5f * strength);
            impactSound.PlayOneShot(impactSound.clip, 0.2f + 0.5f * strength);
        }

        // ---------------------------------------------------------------- Flying home

        void Return(float dt)
        {
            returning += dt;
            bool leftBehind = ship.warp.Fast || ship.Caught || ship.tesseract.Inside;
            if (Station == null || leftBehind || returning > LongestReturn)
            {
                Dock();
                return;
            }

            Vector3 hatch = Station.Hatch, path = WayBack(transform.position, hatch) - transform.position;
            if ((hatch - transform.position).magnitude < 0.4f)
            {
                Dock();
                return;
            }
            // The fastest it can go and still stop in time
            float speed = Mathf.Min(returnSpeed, Mathf.Sqrt(boostAcceleration * path.magnitude) + 0.8f);
            velocity = Vector3.MoveTowards(velocity, path.normalized * speed, boostAcceleration * 2f * dt);
            transform.position += Vector3.ClampMagnitude(velocity * dt, path.magnitude);
            if (Distance > 30f) StayClear(4f);

            Vector3 ahead = velocity - Vector3.up * velocity.y;
            if (ahead.magnitude > 1f)
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(ahead), 1f - Mathf.Exp(-5f * dt));
            Lean(dt);
        }

        /// <summary>The hatch is in the roof, so it has to come from above and around the ship.</summary>
        Vector3 WayBack(Vector3 place, Vector3 hatch)
        {
            const float clearance = 2.5f;
            Rect outline = ship.Outline;
            float left = place.x - outline.xMin + clearance, right = outline.xMax + clearance - place.x;
            float behind = place.z - outline.yMin + clearance, ahead = outline.yMax + clearance - place.z;
            float inside = Mathf.Min(Mathf.Min(left, right), Mathf.Min(behind, ahead)); // how far it is over or under the ship
            float across = new Vector2(hatch.x - place.x, hatch.z - place.z).magnitude;
            if (across < 0.6f && place.y > hatch.y - 0.3f) return hatch;

            float top = Mathf.Max(hatch.y, ship.Shape.whole.max.y + 1.5f);
            if (place.y < top - 0.3f && inside > -12f)
            {
                // Out from below it, then straight up
                if (inside <= 0f || place.y > hatch.y - 0.3f) return new Vector3(place.x, top + 3f, place.z);
                Vector3 aside = inside == left ? Vector3.left : inside == right ? Vector3.right : inside == behind ? Vector3.back : Vector3.forward;
                return place + aside * (inside + 1f);
            }
            return new Vector3(hatch.x, top + Mathf.Min(across * 0.4f, 60f), hatch.z);
        }

        void LateUpdate()
        {
            if (!Controlled) return;
            Vector3 from = transform.position;
            Vector3 offset = transform.rotation * new Vector3(0f, 0.5f, -1.9f - 0.8f * Mathf.Clamp01(Speed / boostSpeed));
            float room = offset.magnitude;
            if (Physics.Linecast(from, from + offset, out RaycastHit wall, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                room = Mathf.Max(0.5f, wall.distance - 0.2f);
            chaseView.SetPositionAndRotation(from + offset.normalized * room, transform.rotation);
            ship.KeepAboveGround(chaseView, 0.4f);
        }
    }
}

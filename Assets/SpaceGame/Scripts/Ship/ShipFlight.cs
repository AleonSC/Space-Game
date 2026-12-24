using System;
using UnityEngine;

namespace SpaceGame
{
    /// <summary>What the pilot is asking for. All axes are -1..1.</summary>
    public struct ShipControls
    {
        public float pitch, yaw, roll;
        public Vector2 strafe;
        public bool boost;
    }

    /// <summary>
    /// Flight model. The ship object itself stays at the world origin and the universe moves around it.
    /// That keeps walking around inside simple (gravity is always -Y) and avoids floating-point jitter,
    /// however far or fast you fly. Positions are in universe space, see <see cref="SolarSystem"/>.
    /// </summary>
    [DefaultExecutionOrder(-50)]
    public class ShipFlight : MonoBehaviour
    {
        static readonly int SkyRotation = Shader.PropertyToID("_SkyRotation");

        /// <summary>Universe space gets a new origin when the ship is this far from the old one (m).</summary>
        const float StaysWithin = 1000f;
        const float SavesEvery = 30f; // seconds, in case the game does not get to end properly

        public Transform universe;
        public SolarSystem space;
        public ShipHull hull;
        public WarpDrive warp;
        public LandingGear gear;
        public Docking docking;
        public BlackHole blackHole;
        public Tesseract tesseract;

        [Header("Speed (m/s)")]
        public float cruiseSpeed = 120f;
        public float boostSpeed = 500f;
        public float strafeSpeed = 40f;
        public float acceleration = 45f;
        public float boostAcceleration = 180f;

        [Header("Turning (degrees/s)")]
        public float pitchRate = 55f;
        public float yawRate = 45f;
        public float rollRate = 80f;
        public float turnResponse = 6f;

        [Header("Collision")]
        [Tooltip("Stays this far away from things (m).")]
        public float margin = 0.3f;
        public float bounce = 0.35f;

        [NonSerialized] public ShipControls controls;

        /// <summary>Raised on collision with the impact speed in m/s.</summary>
        public event Action<float> Impact;

        /// <summary>Position in universe space.</summary>
        public Vector3 Position { get; private set; }
        /// <summary>Orientation in universe space.</summary>
        public Quaternion Rotation { get; private set; } = Quaternion.identity;
        /// <summary>Velocity in universe space.</summary>
        public Vector3 Velocity { get; private set; }
        /// <summary>Turn rate around the ship's own axes, degrees/s.</summary>
        public Vector3 AngularVelocity { get; private set; }
        /// <summary>-0.25 (reverse) to 1. Holds its setting when the pilot leaves the seat.</summary>
        public float Throttle { get; private set; }
        public bool Boosting { get; private set; }

        public float Speed => Velocity.magnitude;
        /// <summary>Not moving, or just drifting along inside the tesseract.</summary>
        public bool AtRest => gear.Landed || docking.Docked || !OnAutopilot && (Velocity - drift).magnitude < 0.5f && Mathf.Abs(Throttle) < 0.01f;
        /// <summary>Landing, docking, or held by the ground or a station.</summary>
        public bool OnAutopilot => gear.Active || docking.Active;
        /// <summary>How fast the black hole draws the ship in, in m/s.</summary>
        public float Pull { get; private set; }
        /// <summary>In orbit around the black hole, for good.</summary>
        public bool Caught => blackHole.Caught;
        public bool EnginesOnline => EngineProblem == null;
        /// <summary>Why the ship can't move by itself, or null.</summary>
        public string EngineProblem =>
            Engines == 0 ? $"The ship has no engine. Press {Control.Use.Key()} to stand up, then {Control.Build.Key()} to build one." :
            hull.Disabled ? "The engines are offline. Repair them at a repair console." : null;
        public int Engines { get; private set; }
        /// <summary>0 to 1. Less than 1 if there are too few engines for all the blocks.</summary>
        public float Power { get; private set; } = 1f;
        /// <summary>The ship from above, in ship space: X to the right and Y to the front.</summary>
        public Rect Outline { get; private set; }
        /// <summary>From the origin to the furthest corner of the ship.</summary>
        public float Reach { get; private set; }
        public HullShape Shape { get; private set; }

        Vector3 flow;  // how fast space itself moves here
        Vector3 drift; // the same, but only inside the tesseract
        float sinceSaved;

        void Awake()
        {
            ApplyPose();
        }

        // Everything has woken up by now, and nothing has moved yet
        void Start() => FlightSave.Restore(this);

        void OnApplicationQuit() => FlightSave.Write(this);

        /// <summary>Called when the ship has another shape, and before it starts.</summary>
        public void Fit(HullShape shape, int engines, float power)
        {
            Shape = shape;
            Vector3 low = shape.whole.min, high = shape.whole.max;
            Outline = Rect.MinMaxRect(low.x, low.z, high.x, high.z);
            Reach = new Vector3(Mathf.Max(-low.x, high.x), Mathf.Max(-low.y, high.y), Mathf.Max(-low.z, high.z)).magnitude;
            Engines = engines;
            Power = power;
        }

        void Update()
        {
            Step(Time.deltaTime);
            ApplyPose();
            sinceSaved += Time.deltaTime;
            if (sinceSaved < SavesEvery) return;
            sinceSaved = 0f;
            FlightSave.Write(this);
        }

        public void ChangeThrottle(float delta)
        {
            if (EnginesOnline && !OnAutopilot) Throttle = Mathf.Clamp(Throttle + delta, -0.25f, 1f);
        }

        public void AllStop() => Throttle = 0f;

        /// <summary>Puts the ship in another place, drifting along with the engines idle.</summary>
        public void Restart(Vector3 position, Quaternion rotation, Vector3 velocity)
        {
            Position = position;
            Velocity = velocity;
            flow = drift = velocity;
            AngularVelocity = Vector3.zero;
            Rotation = rotation;
            Throttle = Pull = 0f;
            warp.Stop();
            if (!tesseract.Inside) space.Place(Position);
            ApplyPose();
        }

        /// <summary>Advances the simulation. Separate from Update so it can be tested on its own.</summary>
        public void Step(float dt)
        {
            if (dt <= 0f) return;
            bool inside = tesseract.Inside; // out there, nothing moves
            if (!inside)
            {
                space.Advance(dt, Position);
                TurnAlong();
            }
            if (!EnginesOnline)
            {
                controls = default;
                Throttle = 0f;
            }

            Boosting = controls.boost && EnginesOnline && !OnAutopilot;
            if (OnAutopilot)
            {
                FlyByItself(dt);
            }
            else
            {
                Turn(dt);
                if (Caught) Orbit(dt);
                else Fly(dt, inside);
                Collide();
                if (!inside) HitGround();
            }

            if (inside) return;
            if (Position.sqrMagnitude > StaysWithin * StaysWithin)
            {
                space.Shift(Position);
                Position = Vector3.zero;
            }
            space.Place(Position);
        }

        /// <summary>Close to a planet, the ship goes around with it.</summary>
        void TurnAlong()
        {
            Vector3 position = Position;
            Quaternion turn = space.Carry(ref position);
            Position = position;
            Velocity = turn * Velocity;
            Rotation = (turn * Rotation).normalized;
        }

        void FlyByItself(float dt)
        {
            Vector3 position = Position, velocity = Velocity;
            Quaternion rotation = Rotation;
            if (docking.Active) docking.Fly(ref position, ref velocity, ref rotation, dt);
            else gear.Fly(ref position, ref velocity, ref rotation, dt);
            Position = position;
            Velocity = velocity;
            Rotation = rotation;
            AngularVelocity = Vector3.zero;
            Throttle = 0f;
        }

        void Turn(float dt)
        {
            var wanted = new Vector3(-controls.pitch * pitchRate, controls.yaw * yawRate, -controls.roll * rollRate);
            AngularVelocity = Vector3.Lerp(AngularVelocity, wanted, 1f - Mathf.Exp(-turnResponse * dt));
            Rotation = (Rotation * Quaternion.Euler(AngularVelocity * dt)).normalized;
            if (warp.Engaged) Rotation = warp.Aim(Rotation, dt);
        }

        void Orbit(float dt)
        {
            Vector3 position = Position, velocity = Velocity;
            Quaternion rotation = Rotation;
            blackHole.Orbit(ref position, ref velocity, ref rotation, dt);
            Position = position;
            Velocity = velocity;
            Rotation = rotation;
        }

        void Fly(float dt, bool inside)
        {
            Vector3 own = Velocity - flow; // the speed the engines have given the ship
            flow = inside ? tesseract.Flow(Position) : blackHole.Flow(Position);
            float power = inside ? tesseract.enginePower : 1f;
            drift = inside ? flow : Vector3.zero;
            Pull = inside ? 0f : flow.magnitude;

            if (!warp.Fly(ref own, dt))
            {
                // Flight assist: thrusters steer the velocity towards where the ship points.
                float forward = (Boosting ? boostSpeed : Throttle * cruiseSpeed) * Power;
                var wanted = new Vector3(controls.strafe.x * strafeSpeed, controls.strafe.y * strafeSpeed, forward);
                bool fast = Boosting || own.magnitude > cruiseSpeed * 1.05f;
                own = Vector3.MoveTowards(own, Rotation * wanted * power, (fast ? boostAcceleration : acceleration) * dt);
            }
            Velocity = flow + own;
            Position += Velocity * dt;
            if (inside) return;
            blackHole.Catch(Position, Velocity);
            if (Caught) warp.Stop();
        }

        void Collide()
        {
            // The hull is treated as boxes, obstacles as spheres.
            for (int i = 0; i < SpaceObstacle.All.Count; i++)
            {
                SpaceObstacle obstacle = SpaceObstacle.All[i];
                float gap = GapTo(obstacle, out Vector3 away);
                if (gap >= 0f) continue;

                Vector3 normal = away.sqrMagnitude > 0.0001f ? away.normalized : -(Rotation * Vector3.forward);
                Position -= normal * gap;

                Bounce(normal);
            }
        }

        void HitGround()
        {
            if (space.Altitude(Position) > 50f + Reach) return;
            foreach (Vector3 corner in Shape.corners)
            {
                Vector3 point = Position + Rotation * corner;
                float gap = space.Altitude(point) - margin;
                if (gap >= 0f) continue;
                Position -= space.Up(point) * gap;
                Bounce(space.GroundNormal(point));
            }
        }

        void Bounce(Vector3 normal)
        {
            float closing = -Vector3.Dot(Velocity, normal);
            if (closing <= 0f) return;
            Velocity += normal * (closing * (1f + bounce));

            if (closing < 4f) return; // a gentle nudge
            Throttle = 0f;
            hull.TakeImpact(closing);
            Impact?.Invoke(closing);
        }

        /// <summary>The distance between the hull and an obstacle. <paramref name="away"/> points from it to the closest part of the hull.</summary>
        float GapTo(SpaceObstacle obstacle, out Vector3 away)
        {
            Vector3 center = Quaternion.Inverse(Rotation) * (obstacle.UniversePosition - Position); // in ship space
            away = Vector3.zero;
            float farAway = center.magnitude - Reach - obstacle.radius - margin;
            if (farAway > 0f) return farAway;
            float closest = float.MaxValue;
            foreach (Bounds box in Shape.boxes)
            {
                Vector3 offset = box.ClosestPoint(center) - center;
                if (offset.magnitude >= closest) continue;
                closest = offset.magnitude;
                away = Rotation * offset;
            }
            return closest - obstacle.radius - margin;
        }

        /// <summary>Moves a camera around the ship up if it would be in the ground of a planet.</summary>
        public void KeepAboveGround(Transform view, float height)
        {
            if (tesseract.Inside) return;
            Vector3 place = space.ToUniverse(view.position);
            float room = space.Altitude(place) - height;
            if (room < 0f) view.position += Quaternion.Inverse(Rotation) * space.Up(place) * -room;
        }

        void ApplyPose()
        {
            Quaternion inverse = Quaternion.Inverse(Rotation);
            universe.SetPositionAndRotation(inverse * -Position, inverse);
            Shader.SetGlobalMatrix(SkyRotation, Matrix4x4.Rotate(Rotation));
        }
    }
}

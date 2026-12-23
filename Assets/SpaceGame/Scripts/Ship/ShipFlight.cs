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

    /// <summary>Part of the hull for collisions: a thick line along the ship.</summary>
    [Serializable]
    public struct HullSpan
    {
        public float x, tail, nose;
    }

    /// <summary>
    /// Flight model. The ship object itself stays at the world origin and the universe moves around it.
    /// That keeps walking around inside simple (gravity is always -Y) and avoids floating-point jitter,
    /// however far or fast you fly.
    /// </summary>
    [DefaultExecutionOrder(-50)]
    public class ShipFlight : MonoBehaviour
    {
        static readonly int SkyRotation = Shader.PropertyToID("_SkyRotation");

        public Transform universe;
        public ShipHull hull;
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
        public float hullRadius = 3f;
        [Tooltip("The two ends of the ship without added rooms.")]
        public float tail = -7f, nose = 4.5f;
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
        public bool AtRest => (Velocity - drift).magnitude < 0.5f && Mathf.Abs(Throttle) < 0.01f;
        /// <summary>How fast the black hole draws the ship in, in m/s.</summary>
        public float Pull { get; private set; }
        /// <summary>In orbit around the black hole, for good.</summary>
        public bool Caught => blackHole != null && blackHole.Caught;
        public bool EnginesOnline => hull == null || !hull.Disabled;
        /// <summary>How much longer, and wider to each side, the ship is because of added rooms.</summary>
        public float AddedLength { get; private set; }
        public float AddedWidth { get; private set; }

        HullSpan[] spans;
        Vector3 drift;

        void Awake()
        {
            spans ??= new[] { new HullSpan { tail = tail, nose = nose } };
            ApplyPose();
        }

        /// <summary>Called when rooms are added or removed.</summary>
        public void Fit(HullSpan[] spans, float addedWidth, float addedLength)
        {
            this.spans = spans;
            AddedWidth = addedWidth;
            AddedLength = addedLength;
        }

        void Update()
        {
            Step(Time.deltaTime);
            ApplyPose();
        }

        public void ChangeThrottle(float delta)
        {
            if (EnginesOnline) Throttle = Mathf.Clamp(Throttle + delta, -0.25f, 1f);
        }

        public void AllStop() => Throttle = 0f;

        /// <summary>Puts the ship in another place, the right way up and with the engines idle.</summary>
        public void Restart(Vector3 position, Vector3 velocity)
        {
            Position = position;
            Velocity = velocity;
            AngularVelocity = drift = Vector3.zero;
            Rotation = Quaternion.identity;
            Throttle = Pull = 0f;
            ApplyPose();
        }

        /// <summary>Advances the simulation. Separate from Update so it can be tested on its own.</summary>
        public void Step(float dt)
        {
            if (dt <= 0f) return;
            if (!EnginesOnline)
            {
                controls = default;
                Throttle = 0f;
            }

            Boosting = controls.boost && EnginesOnline;
            Turn(dt);
            if (Caught) Orbit(dt);
            else Fly(dt);
            Collide();
        }

        void Turn(float dt)
        {
            var wanted = new Vector3(-controls.pitch * pitchRate, controls.yaw * yawRate, -controls.roll * rollRate);
            AngularVelocity = Vector3.Lerp(AngularVelocity, wanted, 1f - Mathf.Exp(-turnResponse * dt));
            Rotation = (Rotation * Quaternion.Euler(AngularVelocity * dt)).normalized;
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

        void Fly(float dt)
        {
            bool inside = tesseract != null && tesseract.Inside;
            Vector3 flow = inside ? tesseract.Flow(Position) : blackHole != null ? blackHole.Flow(Position) : Vector3.zero;
            float power = inside ? tesseract.enginePower : 1f;
            drift = inside ? flow : Vector3.zero;
            Pull = inside ? 0f : flow.magnitude;

            // Flight assist: thrusters steer the velocity towards where the ship points.
            float forward = Boosting ? boostSpeed : Throttle * cruiseSpeed;
            var wanted = new Vector3(controls.strafe.x * strafeSpeed, controls.strafe.y * strafeSpeed, forward);
            bool fast = Boosting || Speed > cruiseSpeed * 1.05f;
            float thrust = fast ? boostAcceleration : acceleration;
            Velocity = Vector3.MoveTowards(Velocity, flow + Rotation * wanted * power, thrust * dt);
            Position += Velocity * dt;
            if (blackHole != null && !inside) blackHole.Catch(Position, Velocity);
        }

        void Collide()
        {
            // The hull is treated as capsules, obstacles as spheres.
            for (int i = 0; i < SpaceObstacle.All.Count; i++)
            {
                SpaceObstacle obstacle = SpaceObstacle.All[i];
                float gap = GapTo(obstacle, out Vector3 away);
                if (gap >= 0f) continue;

                Vector3 normal = away.sqrMagnitude > 0.0001f ? away.normalized : -(Rotation * Vector3.forward);
                Position -= normal * gap;

                float closing = -Vector3.Dot(Velocity, normal);
                if (closing <= 0f) continue;
                Velocity += normal * (closing * (1f + bounce));

                if (closing < 4f) continue; // a gentle nudge
                Throttle = 0f;
                if (hull != null) hull.TakeImpact(closing);
                Impact?.Invoke(closing);
            }
        }

        /// <summary>The distance between the hull and an obstacle. <paramref name="away"/> points from it to the closest part of the hull.</summary>
        float GapTo(SpaceObstacle obstacle, out Vector3 away)
        {
            Vector3 center = Quaternion.Inverse(Rotation) * (obstacle.UniversePosition - Position); // in ship space
            float closest = float.MaxValue;
            away = Vector3.zero;
            foreach (HullSpan span in spans)
            {
                Vector3 offset = new Vector3(span.x, 1f, Mathf.Clamp(center.z, span.tail, span.nose)) - center;
                if (offset.magnitude >= closest) continue;
                closest = offset.magnitude;
                away = Rotation * offset;
            }
            return closest - obstacle.radius - hullRadius;
        }

        void ApplyPose()
        {
            Quaternion inverse = Quaternion.Inverse(Rotation);
            universe.SetPositionAndRotation(inverse * -Position, inverse);
            Shader.SetGlobalMatrix(SkyRotation, Matrix4x4.Rotate(Rotation));
        }
    }
}

using System;
using UnityEngine;

namespace SpaceGame
{
    /// <summary>
    /// Zero-gravity movement in a suit. Takes over from <see cref="PlayerController"/> while the player is in vacuum.
    /// Oxygen limits the time outside, RCS fuel limits how much you can thrust, the tether limits how far you can go.
    /// In a <see cref="Derelict"/> without power there is no tether.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class Spacewalk : MonoBehaviour
    {
        public PlayerController player;
        public Tether tether;
        public Light helmetLamp;
        public AudioSource thrusterSound;
        public AudioSource breathingSound;

        [Header("Suit")]
        public float oxygenSeconds = 180f;
        [Tooltip("Seconds of full thrust in a full tank.")]
        public float fuelSeconds = 40f;

        [Header("Movement")]
        public float acceleration = 2.5f;
        public float topSpeed = 4f;
        public float rollRate = 70f;
        public float reelSpeed = 1.8f;
        public float bodyRadius = 0.35f;
        [Tooltip("How much of the fuel is needed without a tether, where there are walls to push off from.")]
        public float indoorFuel = 0.4f;
        [Tooltip("How much brighter the lamp is where there is no other light.")]
        public float indoorLamp = 8f;

        /// <summary>Raised when the screen is fully black: out of oxygen, or out of fuel and reeling in.</summary>
        public event Action NeedsRescue;

        public bool Active { get; private set; }
        /// <summary>Seconds left.</summary>
        public float Oxygen { get; private set; }
        /// <summary>0 to 1.</summary>
        public float Fuel { get; private set; }
        public Vector3 Velocity => velocity;
        public bool Tethered => tether.Spot != null;
        /// <summary>0 is a clear view, 1 is a black screen.</summary>
        public float Blackout { get; private set; }
        /// <summary>The player is walking around where there is no air. Set by <see cref="LifeSupport"/>.</summary>
        public bool NoAir { get; set; }

        CharacterController body;
        Vector3 velocity;
        float walkHeight, walkRadius, walkStep, walkSlope;
        Vector3 walkCenter;
        float lampIntensity;

        void Awake()
        {
            body = GetComponent<CharacterController>();
            walkHeight = body.height;
            walkRadius = body.radius;
            walkStep = body.stepOffset;
            walkSlope = body.slopeLimit;
            walkCenter = body.center;
            lampIntensity = helmetLamp.intensity;
            helmetLamp.enabled = false;
            Refill();
        }

        /// <param name="spot">Null to float around freely.</param>
        public void Begin(TetherSpot spot)
        {
            Vector3 eyes = player.head.position;
            Quaternion view = player.head.rotation;
            player.ReleaseControl();

            // Without a "down", the body is a ball around the head that can turn any way.
            body.enabled = false;
            body.stepOffset = 0f;
            body.slopeLimit = 90f;
            body.radius = bodyRadius;
            body.height = bodyRadius * 2f;
            body.center = Vector3.zero;
            transform.SetPositionAndRotation(eyes, view);
            player.head.localPosition = Vector3.zero;
            player.head.localRotation = Quaternion.identity;
            body.enabled = true;

            Refill();
            velocity = Vector3.zero;
            Active = true;
            helmetLamp.enabled = true;
            helmetLamp.intensity = spot != null ? lampIntensity : lampIntensity * indoorLamp;
            thrusterSound.volume = 0f;
            thrusterSound.Play();
            breathingSound.Play();
            if (spot != null) ClipTo(spot);
        }

        public void Refill()
        {
            Oxygen = oxygenSeconds;
            Fuel = 1f;
        }

        /// <summary>Back to walking, standing at <paramref name="feet"/>.</summary>
        public void End(Vector3 feet) => End(feet, transform.eulerAngles.y);

        public void End(Vector3 feet, float facing)
        {
            Active = false;
            helmetLamp.enabled = false;
            helmetLamp.intensity = lampIntensity;
            thrusterSound.Stop();
            breathingSound.Stop();
            tether.Release();

            body.enabled = false;
            body.height = walkHeight;
            body.radius = walkRadius;
            body.center = walkCenter;
            body.slopeLimit = walkSlope;
            body.stepOffset = walkStep;
            player.TakeControl(feet, facing);
        }

        public void ClipTo(TetherSpot spot) => tether.ClipTo(spot, transform.position);

        void Update()
        {
            float dt = Time.deltaTime;
            if (GameSession.Paused || dt <= 0f) return;
            if (!Active)
            {
                BreatheInShip(dt);
                return;
            }

            Oxygen = Mathf.Max(0f, Oxygen - dt);
            bool awake = Oxygen > 0f;
            if (awake)
            {
                Look(dt);
                Thrust(dt);
            }
            else
            {
                thrusterSound.volume = 0f;
            }
            Drift(dt);

            // With no fuel, holding R ends with being back in the ship, so you are never stuck.
            bool stranded = Fuel <= 0f && GameInput.Reel && velocity.magnitude < 0.15f;
            Blackout = Mathf.MoveTowards(Blackout, !awake || stranded ? 1f : 0f, dt / 3f);
            if (Blackout >= 1f) NeedsRescue?.Invoke();
        }

        void BreatheInShip(float dt)
        {
            const float refillSeconds = 4f;
            Oxygen = NoAir ? Mathf.Max(0f, Oxygen - dt) : Mathf.Min(oxygenSeconds, Oxygen + oxygenSeconds / refillSeconds * dt);
            bool fainting = NoAir && Oxygen <= 0f;
            Blackout = Mathf.MoveTowards(Blackout, fainting ? 1f : 0f, dt / (fainting ? 3f : 1.5f));
            if (breathingSound.isPlaying == NoAir) return;
            if (NoAir) breathingSound.Play();
            else breathingSound.Stop();
        }

        void Look(float dt)
        {
            Vector2 look = GameInput.Look;
            Quaternion turn = Quaternion.Euler(-look.y, look.x, -GameInput.Roll * rollRate * dt);
            transform.rotation = (transform.rotation * turn).normalized;
        }

        void Thrust(float dt)
        {
            if (GameInput.Reel)
            {
                // The winch pulls along the line and needs no fuel.
                Vector3 pull = Tethered && tether.PaidOut > 0.8f ? (tether.LastCorner - transform.position).normalized * reelSpeed : Vector3.zero;
                velocity = Vector3.MoveTowards(velocity, pull, acceleration * 2f * dt);
            }

            float step = acceleration * dt;
            Vector3 change = GameInput.Brake
                ? Vector3.ClampMagnitude(-velocity, step)
                : transform.rotation * Vector3.ClampMagnitude(GameInput.Thrust, 1f) * step;
            if (Fuel <= 0f) change = Vector3.zero;

            // Thrust can always slow you down, but not push you past the top speed.
            Vector3 next = Vector3.ClampMagnitude(velocity + change, Mathf.Max(topSpeed, velocity.magnitude));
            float used = (next - velocity).magnitude / step;
            velocity = next;

            Fuel = Mathf.Max(0f, Fuel - used * dt / fuelSeconds * (Tethered ? 1f : indoorFuel));
            thrusterSound.volume = Mathf.MoveTowards(thrusterSound.volume, used > 0.01f ? 0.35f : 0f, 4f * dt);
        }

        void Drift(float dt)
        {
            Vector3 before = transform.position;
            if (body.Move(velocity * dt) != CollisionFlags.None)
            {
                // Keep only the speed that was left after sliding along the hull.
                velocity = Vector3.ClampMagnitude((transform.position - before) / dt, velocity.magnitude);
            }
            KeepOutOfAsteroids();
            if (!Tethered) return;

            tether.Follow(transform.position);
            float excess = tether.PaidOut - tether.length;
            if (excess <= 0f) return;

            Vector3 inward = (tether.LastCorner - transform.position).normalized;
            body.Move(inward * excess);
            velocity -= inward * Mathf.Min(0f, Vector3.Dot(velocity, inward));
            tether.Follow(transform.position);
        }

        void KeepOutOfAsteroids()
        {
            for (int i = 0; i < SpaceObstacle.All.Count; i++)
            {
                SpaceObstacle obstacle = SpaceObstacle.All[i];
                if (!obstacle.IsSolid) continue;
                Vector3 away = transform.position - obstacle.transform.position;
                float gap = away.magnitude - obstacle.radius - bodyRadius;
                if (gap >= 0f) continue;
                Vector3 normal = away.normalized;
                body.Move(normal * -gap);
                velocity -= normal * Mathf.Min(0f, Vector3.Dot(velocity, normal));
            }
        }
    }
}

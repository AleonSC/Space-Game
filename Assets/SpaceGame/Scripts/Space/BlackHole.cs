using UnityEngine;

namespace SpaceGame
{
    /// <summary>
    /// Pulls the ship in. Space flows into the hole like a river, faster and faster. Far out the ship can outrun
    /// the flow. From the point of no return not even boost can: the ship is caught in an orbit that slowly
    /// shrinks, until it falls in and the game puts it back where it started.
    /// Lives directly under the Universe object.
    /// </summary>
    public class BlackHole : MonoBehaviour
    {
        enum Danger { None, Near, Pulled, Caught }

        public ShipFlight ship;
        public CameraRig cameraRig;
        public Hud hud;
        public AudioSource rumble;

        [Header("Distance from the centre (m)")]
        [Tooltip("Nothing is felt further out than this.")]
        public float reach = 18000f;
        [Tooltip("Closer than this, the ship can't get away any more.")]
        public float noReturn = 5000f;
        [Tooltip("The size of the black hole itself. The shadow you see is 2.6 times as big.")]
        public float horizon = 500f;

        [Header("Orbit")]
        [Tooltip("Roughly how long the ship circles before it falls in.")]
        public float orbitSeconds = 90f;
        [Tooltip("Speed at the point of no return, in m/s. Faster further in.")]
        public float orbitSpeed = 950f;
        [Tooltip("Degrees per second. Keeps the last few turns from becoming a blur.")]
        public float fastestTurn = 80f;
        [Tooltip("How quickly the ship is swept from its own course into the orbit.")]
        public float sweepSeconds = 1.2f;
        [Tooltip("How long the screen stays black after falling in.")]
        public float darkSeconds = 3.5f;

        /// <summary>The ship is in orbit and the engines can't change its course.</summary>
        public bool Caught { get; private set; }
        /// <summary>0 is a clear view, 1 is a black screen.</summary>
        public float Blackout { get; private set; }

        Vector3 Center => transform.localPosition;

        Vector3 axis;         // the ship orbits around this
        float inwards, along; // the ship's speed towards the hole and along the orbit, m/s
        Danger warned;
        float darkTime;

        /// <summary>How fast space flows towards the hole at a place in universe space, in m/s.</summary>
        public Vector3 Flow(Vector3 position)
        {
            Vector3 toCenter = Center - position;
            float distance = Mathf.Max(toCenter.magnitude, noReturn);
            if (distance >= reach) return Vector3.zero;
            // Exactly boost speed at the point of no return, nothing at the edge
            float edge = Square(noReturn / reach);
            float strength = (Square(noReturn / distance) - edge) / (1f - edge);
            return toCenter.normalized * (ship.boostSpeed * strength);
        }

        /// <summary>Catches the ship if it is too close.</summary>
        public void Catch(Vector3 position, Vector3 velocity)
        {
            Vector3 outward = position - Center;
            if (Caught || outward.magnitude > noReturn) return;
            Caught = true;
            darkTime = 0f;

            // Keep going the way the ship already goes. When it falls straight in, go around with the disc.
            outward.Normalize();
            inwards = -Vector3.Dot(velocity, outward);
            Vector3 sideways = velocity + outward * inwards;
            along = sideways.magnitude;
            if (along < 1f) sideways = Vector3.Cross(outward, transform.localRotation * Vector3.up);
            if (sideways.sqrMagnitude < 0.0001f) sideways = Vector3.Cross(outward, transform.localRotation * Vector3.right);
            axis = Vector3.Cross(outward, sideways).normalized;
        }

        /// <summary>
        /// Moves a caught ship along its orbit. The ship turns with it, so the hole stays in the same window
        /// unless the pilot steers.
        /// </summary>
        public void Orbit(ref Vector3 position, ref Vector3 velocity, ref Quaternion rotation, float dt)
        {
            Vector3 outward = position - Center;
            float distance = Mathf.Max(outward.magnitude, horizon * 0.5f);
            outward.Normalize();

            float sweep = 1f - Mathf.Exp(-dt / sweepSeconds);
            inwards = Mathf.Lerp(inwards, noReturn * noReturn / (2f * orbitSeconds * distance), sweep);
            along = Mathf.Lerp(along, Mathf.Min(orbitSpeed * Mathf.Sqrt(noReturn / distance), fastestTurn * Mathf.Deg2Rad * distance), sweep);

            distance = Mathf.Max(distance - inwards * dt, horizon * 0.5f);
            Quaternion turn = Quaternion.AngleAxis(along / distance * dt * Mathf.Rad2Deg, axis);
            outward = turn * outward;
            position = Center + outward * distance;
            velocity = Vector3.Cross(axis, outward) * along - outward * inwards;
            rotation = (turn * rotation).normalized;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            float distance = (ship.Position - Center).magnitude;
            float strength = Caught ? 1f : ship.Pull / ship.boostSpeed;
            if (Caught)
            {
                Blackout = Mathf.InverseLerp(horizon * 2.4f, horizon, distance);
                if (distance <= horizon) darkTime += dt;
                if (darkTime >= darkSeconds) PutBack();
            }
            else
            {
                Blackout = Mathf.MoveTowards(Blackout, 0f, dt / 2f);
            }

            Warn(Caught ? Danger.Caught : ship.Pull > ship.cruiseSpeed ? Danger.Pulled : ship.Pull > 0f ? Danger.Near : Danger.None);

            rumble.volume = Mathf.MoveTowards(rumble.volume, 0.7f * Mathf.Sqrt(strength) * (1f - Blackout), dt);
            rumble.pitch = 0.8f + 0.4f * strength;
            if (rumble.volume > 0f && !rumble.isPlaying) rumble.Play();
            else if (rumble.volume <= 0f && rumble.isPlaying) rumble.Stop();
            cameraRig.Tremble(0.35f * strength * (1f - Blackout));
        }

        void Warn(Danger danger)
        {
            if (danger == Danger.None) warned = Danger.None;
            if (danger <= warned) return;
            warned = danger;
            hud.ShowMessage(
                danger == Danger.Near ? "The black hole is pulling at the ship. Keep your distance." :
                danger == Danger.Pulled ? "The pull is stronger than the engines. Turn around and boost!" :
                "Too close. Nothing can break out of this orbit.", 7f);
        }

        void PutBack()
        {
            Caught = false;
            warned = Danger.None;
            ship.Restart();
            hud.ShowMessage("You fell into the black hole. The ship is back where it started.", 8f);
        }

        static float Square(float x) => x * x;

        void OnDrawGizmosSelected()
        {
            Gizmos.DrawWireSphere(transform.position, horizon);
            Gizmos.DrawWireSphere(transform.position, noReturn);
            Gizmos.DrawWireSphere(transform.position, reach);
        }
    }
}

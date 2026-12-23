using UnityEngine;

namespace SpaceGame
{
    /// <summary>
    /// Pulls the ship in. Space flows into the hole like a river, faster and faster. Far out the ship can outrun
    /// the flow. From the point of no return not even boost can: the ship is caught in an orbit that slowly
    /// shrinks. As it falls in, the sky closes to a point behind it. After that comes the tesseract.
    /// Sits next to its <see cref="CelestialBody"/>, in the middle of everything.
    /// </summary>
    [RequireComponent(typeof(CelestialBody))]
    public class BlackHole : MonoBehaviour
    {
        enum Danger { None, Near, Pulled, Caught, Inside }

        static readonly int HoleDepth = Shader.PropertyToID("_HoleDepth");

        public ShipFlight ship;
        public CameraRig cameraRig;
        public Hud hud;
        public Tesseract tesseract;
        public AudioSource rumble;

        [Header("Distance from the centre (m)")]
        [Tooltip("Nothing is felt further out than this.")]
        public float reach = 200000000f;
        [Tooltip("Closer than this, the ship can't get away any more.")]
        public float noReturn = 70000000f;
        [Tooltip("The size of the black hole itself. The shadow you see is 2.6 times as big.")]
        public float horizon = 10000000f;
        [Tooltip("How fast the ship is drawn in at the point of no return, in m/s.")]
        public float pullSpeed = 2500000f;

        [Header("Orbit")]
        [Tooltip("Roughly how long the ship circles before it falls in.")]
        public float orbitSeconds = 65f;
        [Tooltip("Speed at the point of no return, in m/s. Faster further in.")]
        public float orbitSpeed = 11000000f;
        [Tooltip("Degrees per second. Keeps the last few turns from becoming a blur.")]
        public float fastestTurn = 45f;
        [Tooltip("How quickly the ship is swept from its own course into the orbit.")]
        public float sweepSeconds = 2f;

        [Header("Falling in")]
        [Tooltip("How long it takes the sky to close.")]
        public float closingSeconds = 15f;
        [Tooltip("How long there is nothing to see at all.")]
        public float darkSeconds = 4f;
        [Tooltip("Degrees per second. The ship tips over to face the last of the sky.")]
        public float tipSpeed = 20f;

        /// <summary>The ship is in orbit and the engines can't change its course.</summary>
        public bool Caught { get; private set; }
        /// <summary>How much of the sky can still be seen. 1 is all of it, 0 is nothing.</summary>
        public float Opening { get; private set; } = 1f;

        /// <summary>How much sunlight still gets to the ship, from 0 to 1.</summary>
        public float Daylight { get; private set; } = 1f;

        public CelestialBody Body => body;

        CelestialBody body;
        Vector3 axis;         // the ship orbits around this
        float inwards, along; // the ship's speed towards the hole and along the orbit, m/s
        Danger warned;
        float darkTime;

        void Awake() => body = GetComponent<CelestialBody>();

        /// <summary>From the centre of the hole to a place in universe space.</summary>
        public Vector3d From(Vector3 position) => (Vector3d)position - body.Center;

        /// <summary>How fast space flows towards the hole at a place in universe space, in m/s.</summary>
        public Vector3 Flow(Vector3 position)
        {
            Vector3d outward = From(position);
            float distance = Mathf.Max((float)outward.magnitude, noReturn);
            if (distance >= reach) return Vector3.zero;
            // Strongest at the point of no return, nothing at the edge
            float edge = Square(noReturn / reach);
            float strength = (Square(noReturn / distance) - edge) / (1f - edge);
            return (Vector3)outward.normalized * (-pullSpeed * strength);
        }

        /// <summary>Catches the ship if it is too close.</summary>
        public void Catch(Vector3 position, Vector3 velocity)
        {
            Vector3d away = From(position);
            if (Caught || away.magnitude > noReturn) return;
            Caught = true;
            darkTime = 0f;

            // Keep going the way the ship already goes. When it falls straight in, go around with the disc.
            var outward = (Vector3)away.normalized;
            inwards = -Vector3.Dot(velocity, outward);
            Vector3 sideways = velocity + outward * inwards;
            along = sideways.magnitude;
            if (along < 1f) sideways = Vector3.Cross(outward, transform.localRotation * Vector3.up);
            if (sideways.sqrMagnitude < 0.0001f) sideways = Vector3.Cross(outward, transform.localRotation * Vector3.right);
            axis = Vector3.Cross(outward, sideways).normalized;
        }

        /// <summary>
        /// Moves a caught ship along its orbit. The ship turns with it, so the hole stays in the same window
        /// unless the pilot steers. At the end the ship tips over, so the pilot sees the sky close.
        /// </summary>
        public void Orbit(ref Vector3 position, ref Vector3 velocity, ref Quaternion rotation, float dt)
        {
            Vector3d away = From(position);
            float distance = Mathf.Max((float)away.magnitude, horizon);
            var outward = (Vector3)away.normalized;
            float sky = SkyLeft(distance);

            float sweep = 1f - Mathf.Exp(-dt / sweepSeconds);
            inwards = Mathf.Lerp(inwards, noReturn * noReturn / (2f * orbitSeconds * distance), sweep);
            // Close to the hole time slows down: the last turns take longer again
            float fastest = Mathf.Lerp(4f, fastestTurn, sky / ClosingFrom) * Mathf.Deg2Rad * distance;
            along = Mathf.Lerp(along, Mathf.Min(orbitSpeed * Mathf.Sqrt(noReturn / distance), fastest), sweep);
            if (sky < ClosingFrom)
            {
                // Just as fast as closes the sky at a steady pace
                float size = distance / horizon;
                inwards = Mathf.Min(inwards, horizon * 2f * sky * size * size * ClosingFrom / closingSeconds);
            }

            distance = Mathf.Max(distance - inwards * dt, horizon);
            Quaternion turn = Quaternion.AngleAxis(along / distance * dt * Mathf.Rad2Deg, axis);
            outward = turn * outward;
            position = (Vector3)(body.Center + (Vector3d)outward * distance);
            velocity = Vector3.Cross(axis, outward) * along - outward * inwards;
            rotation = turn * rotation;

            Vector3 nose = rotation * Vector3.forward;
            float off = Vector3.Angle(nose, outward);
            Vector3 hinge = Vector3.Cross(nose, outward);
            if (hinge.magnitude < 0.01f) hinge = rotation * Vector3.right;
            float tip = Mathf.Min(off * 0.7f, tipSpeed) * Mathf.InverseLerp(ClosingFrom, ClosingFrom * 0.7f, sky);
            rotation = (Quaternion.AngleAxis(tip * dt, hinge.normalized) * rotation).normalized;
        }

        const float ClosingFrom = 0.7f;

        /// <summary>How far the sky has closed for someone at this distance: 1 is far away, 0 is at the horizon.</summary>
        float SkyLeft(float distance) => Mathf.Sqrt(Mathf.Max(0f, 1f - horizon / distance));

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            var distance = (float)From(ship.Position).magnitude;
            float strength = Caught ? 1f : ship.Pull / pullSpeed;
            bool dark = Caught && distance < horizon * 1.0002f;

            // Only close by, so that the view fits in with what is around the hole
            Opening = dark ? 0f : Mathf.Lerp(SkyLeft(distance), 1f, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(horizon * 3f, horizon * 8f, distance)));
            Shader.SetGlobalFloat(HoleDepth, 1f - Opening);
            Daylight = Mathf.SmoothStep(0f, 1f, Opening / ClosingFrom);

            Warn(dark ? Danger.Inside : Caught ? Danger.Caught : strength > 0.3f ? Danger.Pulled : ship.Pull > 0f ? Danger.Near : Danger.None);

            rumble.volume = Mathf.MoveTowards(rumble.volume, 0.7f * Mathf.Sqrt(strength) * Daylight, dt);
            rumble.pitch = 0.8f + 0.4f * strength;
            if (rumble.volume > 0f && !rumble.isPlaying) rumble.Play();
            else if (rumble.volume <= 0f && rumble.isPlaying) rumble.Stop();
            cameraRig.Tremble(0.35f * strength * Daylight);

            if (dark)
            {
                darkTime += dt;
                tesseract.LoseSignal();
            }
            if (darkTime >= darkSeconds) GoInside();
        }

        void Warn(Danger danger)
        {
            if (danger == Danger.None) warned = Danger.None;
            if (danger <= warned) return;
            warned = danger;
            hud.ShowMessage(
                danger == Danger.Near ? "The black hole is pulling at the ship. Only the warp drive is fast enough to get away." :
                danger == Danger.Pulled ? "The pull is getting too strong. Turn around and warp!" :
                danger == Danger.Caught ? "Too close. Nothing can break out of this orbit." :
                "No stars. No signal. Nothing.", danger == Danger.Inside ? darkSeconds : 7f);
        }

        void GoInside()
        {
            Caught = false;
            darkTime = 0f;
            warned = Danger.None;
            tesseract.Enter();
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

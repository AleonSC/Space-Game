using UnityEngine;

namespace SpaceGame
{
    /// <summary>
    /// Pulls the ship in. Space flows into the hole like a river, faster and faster. Far out the ship can outrun
    /// the flow. From the point of no return not even boost can: the ship is caught in an orbit that slowly
    /// shrinks. The gas of the glowing disc drags the ship along until it goes around with it: first just above
    /// the disc, then right through the gas, until it drops out at the disc's inner edge.
    /// As it falls in, the sky closes to a point behind it, and the tesseract takes shape around that.
    /// Sits next to its <see cref="CelestialBody"/>, in the middle of everything.
    /// </summary>
    [RequireComponent(typeof(CelestialBody))]
    public class BlackHole : MonoBehaviour
    {
        enum Danger { None, Near, Pulled, Caught, Disc }

        static readonly int HoleDepth = Shader.PropertyToID("_HoleDepth");
        static readonly int DiscGas = Shader.PropertyToID("_DiscGas");
        static readonly int DiscWind = Shader.PropertyToID("_DiscWind");

        public ShipFlight ship;
        public CameraRig cameraRig;
        public Hud hud;
        public Tesseract tesseract;
        public AudioSource rumble;
        [Tooltip("The gas of the disc rushing past the hull.")]
        public AudioSource roar;
        [Tooltip("The size and thickness of the disc are set here.")]
        public Material look;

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

        [Header("Glowing disc")]
        [Tooltip("The ship sinks into the gas between these two distances, in radii of the black hole.")]
        public Vector2 sinksIn = new Vector2(4.8f, 3.9f);
        [Tooltip("Before that it flies this far above the middle of the disc. 1 is the thickness of the gas.")]
        public float skimHeight = 2.4f;
        [Tooltip("Degrees per second. The ship rolls until the disc is below it.")]
        public float levelSpeed = 10f;
        [Tooltip("How brightly the disc lights the ship. The sun is 2.")]
        public float discLight = 5f;
        public Color discColor = new Color(1f, 0.56f, 0.24f);
        [Tooltip("How fast wisps of gas stream past the ship, in m/s.")]
        public float windSpeed = 450f;

        [Header("Falling in")]
        [Tooltip("How long it takes the sky to close.")]
        public float closingSeconds = 15f;
        [Tooltip("Degrees per second. The ship tips over to face the last of the sky.")]
        public float tipSpeed = 20f;

        /// <summary>The ship is in orbit and the engines can't change its course.</summary>
        public bool Caught { get; private set; }
        /// <summary>So close that the pull is strong, or caught already.</summary>
        public bool Pulling { get; private set; }
        /// <summary>How much of the sky can still be seen. 1 is all of it, 0 is nothing.</summary>
        public float Opening { get; private set; } = 1f;

        /// <summary>How much sunlight still gets to the ship, from 0 to 1.</summary>
        public float Daylight { get; private set; } = 1f;

        /// <summary>How much of the disc's gas there is around the ship, from 0 to 1.</summary>
        public float Gas { get; private set; }
        /// <summary>How bright the light of the disc is here.</summary>
        public float Glow { get; private set; }
        /// <summary>Where that light comes from, in universe space.</summary>
        public Vector3 GlowDirection { get; private set; } = Vector3.up;

        public CelestialBody Body => body;

        CelestialBody body;
        Vector3 axis;         // the ship orbits around this
        float inwards, along; // the ship's speed towards the hole and along the orbit, m/s
        float side;           // of the disc: 1 is above, -1 is below
        Danger warned;
        float discInner, discOuter, discThickness; // in radii of the hole. The thickness is for each radius.
        Vector3 wind = Vector3.forward;
        float blown;
        float glowAngle; // of the disc's light, up from straight away from the hole

        /// <summary>The axis of the disc, in universe space.</summary>
        Vector3 DiscUp => transform.localRotation * Vector3.up;

        void Awake()
        {
            body = GetComponent<CelestialBody>();
            discInner = look.GetFloat("_DiscInner");
            discOuter = look.GetFloat("_DiscOuter");
            discThickness = look.GetFloat("_DiscThickness");
        }

        void OnDisable()
        {
            Gas = Glow = 0f;
            Shader.SetGlobalFloat(DiscGas, 0f);
        }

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

            // Keep going the way the ship already goes. When it falls straight in, go around with the disc.
            var outward = (Vector3)away.normalized;
            inwards = -Vector3.Dot(velocity, outward);
            Vector3 sideways = velocity + outward * inwards;
            along = sideways.magnitude;
            if (along < 1f) sideways = Vector3.Cross(outward, transform.localRotation * Vector3.up);
            if (sideways.sqrMagnitude < 0.0001f) sideways = Vector3.Cross(outward, transform.localRotation * Vector3.right);
            axis = Vector3.Cross(outward, sideways).normalized;
            // Everything here goes around the same way as the disc
            if (Vector3.Dot(axis, DiscUp) > 0f)
            {
                axis = -axis;
                along = -along;
            }
            side = Vector3.Dot(outward, DiscUp) < 0f ? -1f : 1f;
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

            Drag(outward, distance, dt);
            distance = Mathf.Max(distance - inwards * dt, horizon);
            float turning = Mathf.InverseLerp(discInner, discInner * 0.85f, distance / horizon);
            Quaternion turn = Quaternion.AngleAxis(along / distance * dt * Mathf.Rad2Deg, axis);
            outward = turn * outward;
            position = (Vector3)(body.Center + (Vector3d)outward * distance);
            velocity = Vector3.Cross(axis, outward) * along - outward * inwards;
            rotation = turn * rotation;
            rotation = Level(rotation, outward, (1f - turning) * dt) * rotation;

            // Out of the disc, there is only black ahead. The nose turns to what is left of the sky.
            Vector3 nose = rotation * Vector3.forward;
            float off = Vector3.Angle(nose, outward);
            Vector3 hinge = Vector3.Cross(nose, outward);
            if (hinge.magnitude < 0.01f) hinge = rotation * Vector3.right;
            float tip = Mathf.Min(off * 0.7f, tipSpeed) * turning;
            rotation = (Quaternion.AngleAxis(tip * dt, hinge.normalized) * rotation).normalized;
        }

        /// <summary>Tilts the orbit towards the plane of the disc, like a spring that comes to rest.</summary>
        void Drag(Vector3 outward, float distance, float dt)
        {
            const float stiffness = 0.1f;
            Vector3 up = DiscUp, heading = Vector3.Cross(axis, outward);
            float height = Vector3.Dot(outward, up), rate = Mathf.Max(along / distance, 0.06f);
            float sink = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(sinksIn.y, sinksIn.x, distance / horizon));
            float wanted = side * skimHeight * discThickness * sink;
            float climb = Vector3.Dot(heading, up) * rate;
            float push = rate * rate * wanted + stiffness * (wanted - height) - 2f * Mathf.Sqrt(rate * rate + stiffness) * climb;
            axis = Vector3.Cross(outward, heading * rate + (up - outward * height) * (push * dt)).normalized;
        }

        /// <summary>
        /// A slow roll that brings the disc below the ship. It turns around the line to the hole, so the hole stays
        /// where it is in the window.
        /// </summary>
        Quaternion Level(Quaternion rotation, Vector3 outward, float dt)
        {
            Vector3 now = Vector3.ProjectOnPlane(rotation * Vector3.up, outward);
            Vector3 wanted = Vector3.ProjectOnPlane(DiscUp * side, outward);
            float off = Vector3.SignedAngle(now, wanted, outward);
            // When the hole is right below or above there is nothing to level
            float speed = Mathf.Clamp(off * 0.4f, -levelSpeed, levelSpeed) * Mathf.InverseLerp(0.2f, 0.6f, now.magnitude);
            return Quaternion.AngleAxis(speed * dt, outward);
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
            Pulling = strength > 0.3f;
            bool dark = Caught && distance < horizon * 1.0002f;

            // Only close by, so that the view fits in with what is around the hole
            Opening = dark ? 0f : Mathf.Lerp(SkyLeft(distance), 1f, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(horizon * 3f, horizon * 8f, distance)));
            Shader.SetGlobalFloat(HoleDepth, 1f - Opening);
            Daylight = Mathf.SmoothStep(0f, 1f, Opening / ClosingFrom);

            FeelDisc(dark ? 0f : Daylight, dt);

            Warn(Caught ? Gas > 0.35f ? Danger.Disc : Danger.Caught : Pulling ? Danger.Pulled : ship.Pull > 0f ? Danger.Near : Danger.None);

            rumble.volume = Mathf.MoveTowards(rumble.volume, 0.7f * Mathf.Sqrt(strength) * Daylight, dt);
            rumble.pitch = 0.8f + 0.4f * strength;
            if (rumble.volume > 0f && !rumble.isPlaying) rumble.Play();
            else if (rumble.volume <= 0f && rumble.isPlaying) rumble.Stop();
            roar.volume = Mathf.MoveTowards(roar.volume, 0.8f * Gas, dt);
            roar.pitch = 0.85f + 0.3f * Gas;
            if (roar.volume > 0f && !roar.isPlaying) roar.Play();
            else if (roar.volume <= 0f && roar.isPlaying) roar.Stop();
            cameraRig.Tremble(0.35f * strength * Daylight + 0.35f * Gas);

            // The tesseract takes shape before the sky is gone, so one flows into the other
            if (dark) GoInside();
            else if (Caught) tesseract.Approach(Opening, (Vector3)From(ship.Position).normalized);
        }

        /// <summary>The gas around the ship, and the light of the disc. Has to match the disc in the shader.</summary>
        void FeelDisc(float opening, float dt)
        {
            Vector3 place = Quaternion.Inverse(transform.localRotation) * (Vector3)(From(ship.Position) * (1.0 / horizon));
            bool wasDark = Glow <= 0f;
            Gas = Glow = 0f;
            float radius = new Vector2(place.x, place.z).magnitude;
            if (opening > 0f && place.magnitude < discOuter * 3f)
            {
                float across = Mathf.InverseLerp(discInner, discOuter, radius), thickness = discThickness * Mathf.Max(radius, 1f);
                float edge = Mathf.SmoothStep(0f, 1f, across / 0.05f) * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(1f, 0.45f, across));
                float level = (float)System.Math.Tanh(place.y / thickness);
                Gas = edge * (1f - level * level) * opening;

                // Most of the light comes from what is closest, and the gas is brighter closer to the hole
                Vector3 outward = radius > 0.001f ? new Vector3(place.x, 0f, place.z) / radius : Vector3.zero;
                float closest = Mathf.Clamp(radius, discInner * 1.15f, discOuter * 0.8f);
                Vector3 toDisc = outward * closest - place;
                float away = toDisc.magnitude;
                float turbulence = 1f + Gas * 0.7f * (Mathf.PerlinNoise(Time.time * 7f, 3.7f) - 0.5f);
                Glow = discLight * Mathf.Pow(discInner / closest, 1.8f) / (1f + Square(away / (closest * 0.6f))) * turbulence * opening;
                Vector3 from = toDisc / (away + thickness) - outward * (0.5f / (1f + away));
                // It swings around quickly at the inner edge, where the disc is on the other side all of a sudden
                float angle = Mathf.Atan2(from.y, Vector3.Dot(from, outward)) * Mathf.Rad2Deg;
                glowAngle = wasDark ? angle : Mathf.MoveTowardsAngle(glowAngle, angle, 100f * dt);
                GlowDirection = transform.localRotation * (Quaternion.AngleAxis(glowAngle, Vector3.Cross(outward, Vector3.up)) * outward);
            }

            Shader.SetGlobalFloat(DiscGas, Gas);
            if (Gas <= 0f) return;
            // The gas goes around with the disc, and the ship falls through it
            Vector3 gas = Vector3.Cross(-DiscUp, (Vector3)From(ship.Position).normalized) * (orbitSpeed * Mathf.Sqrt(noReturn / horizon / radius));
            Vector3 blowing = (gas - ship.Velocity).normalized;
            wind = Vector3.Slerp(wind, blowing, 1f - Mathf.Exp(-2f * dt)).normalized;
            blown = Mathf.Repeat(blown + windSpeed * (0.4f + 0.6f * Gas) * dt, 1000000f);
            Shader.SetGlobalVector(DiscWind, new Vector4(wind.x, wind.y, wind.z, blown));
        }

        /// <summary>The direction and speed of the gas around the ship, in universe space.</summary>
        public Vector3 Wind => wind * windSpeed;

        void Warn(Danger danger)
        {
            if (danger == Danger.None) warned = Danger.None;
            if (danger <= warned) return;
            warned = danger;
            hud.ShowMessage(
                danger == Danger.Near ? "The black hole is pulling at the ship. Only the warp drive is fast enough to get away." :
                danger == Danger.Pulled ? "The pull is getting too strong. Turn around and warp!" :
                danger == Danger.Caught ? "Too close. Nothing can break out of this orbit." :
                "Inside the accretion disc. Hold on!", 7f);
        }

        void GoInside()
        {
            Caught = false;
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

using System;
using UnityEngine;

namespace SpaceGame
{
    /// <summary>
    /// Moves the planets around the sun and turns them, and moves the sun around the black hole. The ship flies in
    /// "universe space": the space around the ship, which moves along with the closest planet. So a ship that stands
    /// still next to a planet stays next to it, although both race around the sun.
    /// Lives on the Universe object.
    /// </summary>
    [DefaultExecutionOrder(-60)] // wakes up before the ship
    public class SolarSystem : MonoBehaviour
    {
        /// <summary>Things further away than this are drawn closer and smaller, to fit into the camera's range.</summary>
        const double DrawnAsIs = 150000.0;

        /// <summary>Planets fill the view with bright ground and clouds. Less light keeps them from being just white.</summary>
        const float PlanetExposure = 0.62f;

        static readonly int SunDisc = Shader.PropertyToID("_SunDisc");
        static readonly int SunLight = Shader.PropertyToID("_SunLight");
        static readonly int ToSun = Shader.PropertyToID("_ToSun");

        public ShipFlight ship;
        public Tesseract tesseract;
        public BlackHole blackHole;
        public Light sunLight;
        public Transform view;
        [Tooltip("In this order: whatever others orbit comes first.")]
        public CelestialBody[] bodies;
        public CelestialBody sun;
        public Planet[] planets;

        [Header("Start")]
        public CelestialBody home;
        [Tooltip("Where the ship starts, relative to home.")]
        public Vector3 start;

        /// <summary>Universe space got a new origin. Everything in it has to move by minus this much.</summary>
        public event Action<Vector3> Shifted;

        /// <summary>Seconds since the start.</summary>
        public double Time { get; private set; }
        /// <summary>The closest planet.</summary>
        public Planet Nearest { get; private set; }

        CelestialBody anchor; // universe space moves along with it
        Vector3d offset;      // the origin of universe space, from the anchor
        double carried;       // how far everything around the ship turned with the nearest planet in this frame (radians)
        Color sunColor, spaceAmbient;
        float sunIntensity;

        Vector3d Origin => anchor.Position + offset;

        void Awake()
        {
            sunColor = sunLight.color;
            sunIntensity = sunLight.intensity;
            spaceAmbient = RenderSettings.ambientLight;
            Prepare();
        }

        /// <summary>Puts everything where it is when the game starts.</summary>
        public void Prepare()
        {
            Time = 0.0;
            foreach (CelestialBody body in bodies) body.MoveTo(0.0);
            GoToStart();
            Place(Vector3.zero);
        }

        /// <summary>Universe space starts where the ship starts.</summary>
        public void GoToStart()
        {
            anchor = home;
            offset = start;
            Reanchor(Vector3.zero);
        }

        /// <summary>
        /// Where a place in universe space is from something close to it, and turning along with that.
        /// Goes with <see cref="Restore"/>.
        /// </summary>
        public Vector3d Locate(Vector3 position, out CelestialBody from)
        {
            from = anchor;
            return anchor.ToGround(offset + position);
        }

        /// <summary>Goes to another moment, and starts universe space at a place close to a body.</summary>
        public void Restore(double time, CelestialBody from, Vector3d place)
        {
            Time = time;
            foreach (CelestialBody body in bodies) body.MoveTo(Time);
            anchor = from;
            offset = from.ToSpace(place);
            Reanchor(Vector3.zero);
            Place(Vector3.zero);
        }

        /// <summary>Lets time pass. Universe space goes along with what is close to the ship.</summary>
        public void Advance(float dt, Vector3 position)
        {
            Time += dt;
            foreach (CelestialBody body in bodies) body.MoveTo(Time);

            Vector3d moved = default;
            foreach (CelestialBody body in bodies)
            {
                double hold = body.Hold(body.FromShip.magnitude);
                if (hold > 0.0) moved = hold >= 1.0 ? body.Moved : moved + (body.Moved - moved) * hold;
            }
            offset += moved - anchor.Moved;
            carried = Nearest.Body.Turned * Nearest.Body.TurnHold(Nearest.Body.FromShip.magnitude);
            Reanchor(position);
        }

        /// <summary>
        /// Universe space does not turn. So once in every frame, the ship and what flies around it have to be taken
        /// along with the ground of the planet below.
        /// </summary>
        /// <returns>How it turned. Directions have to turn as well.</returns>
        public Quaternion Carry(ref Vector3 position)
        {
            if (carried == 0.0) return Quaternion.identity;
            CelestialBody body = Nearest.Body;
            position = (Vector3)(body.Center + Vector3d.Turn(position - body.Center, ((Vector3d)body.pole).normalized, carried));
            return Quaternion.AngleAxis((float)(carried * 180.0 / Math.PI), body.pole);
        }

        /// <summary>Measures from the closest body, because small numbers are exact.</summary>
        void Reanchor(Vector3 position)
        {
            Vector3d origin = Origin;
            CelestialBody best = bodies[0];
            foreach (CelestialBody body in bodies)
                if (body.Hold((body.Position - origin - position).magnitude) > 0.0) best = body;
            if (best == anchor) return;
            anchor = best;
            offset = origin - best.Position;
        }

        /// <summary>Moves the origin of universe space, to keep it close to the ship.</summary>
        public void Shift(Vector3 by)
        {
            offset += by;
            Shifted?.Invoke(by);
        }

        public void Place(Vector3 position)
        {
            Vector3d origin = Origin;
            foreach (CelestialBody body in bodies) body.Place(origin, position);

            Nearest = planets[0];
            foreach (Planet planet in planets)
                if (planet.Body.FromShip.magnitude - planet.Body.radius < Nearest.Body.FromShip.magnitude - Nearest.Body.radius) Nearest = planet;

            // The direction in universe space, and how big the sun looks
            Vector4 disc = (Vector3)sun.FromShip.normalized;
            disc.w = Mathf.Asin(Mathf.Min(0.95f, (float)(sun.radius / sun.FromShip.magnitude)));
            Shader.SetGlobalVector(SunDisc, disc);
        }

        /// <summary>How much smaller something has to be to look the same at the distance where it is drawn.</summary>
        public static double Shrink(double distance, double radius)
        {
            // To the edge of the sphere, which is the furthest part you can see
            double edge = Math.Sqrt(Math.Max(0.0, distance * distance - radius * radius));
            if (edge <= DrawnAsIs) return 1.0;
            // What is further away is still drawn further away, just not by as much
            return DrawnAsIs * (1.0 + 0.1 * Math.Log(edge / DrawnAsIs)) / edge;
        }

        /// <summary>Where a place in universe space is on the nearest planet: from its centre, and turning along with it.</summary>
        public Vector3d FromPlanet(Vector3 position) => Nearest.Body.ToGround(position - Nearest.Body.Center);

        /// <summary>Metres above the ground, or the sea, of the nearest planet.</summary>
        public float Altitude(Vector3 position) => (float)Nearest.Altitude(FromPlanet(position));

        /// <summary>Away from the nearest planet, in universe space.</summary>
        public Vector3 Up(Vector3 position) => (Vector3)(position - Nearest.Body.Center).normalized;

        /// <summary>Straight away from the ground of the nearest planet, in universe space.</summary>
        public Vector3 GroundNormal(Vector3 position)
        {
            const float step = 4f;
            Vector3 up = Up(position), side = Vector3.Cross(up, Mathf.Abs(up.y) < 0.9f ? Vector3.up : Vector3.right).normalized;
            Vector3 ahead = Vector3.Cross(side, up);
            // Where the ground rises there is less room above it
            float slopeSide = Altitude(position + side * step) - Altitude(position - side * step);
            float slopeAhead = Altitude(position + ahead * step) - Altitude(position - ahead * step);
            return (up + (side * slopeSide + ahead * slopeAhead) / (step * 2f)).normalized;
        }

        /// <summary>From world space, where the ship stands still, to universe space.</summary>
        public Vector3 ToUniverse(Vector3 world) => ship.Position + ship.Rotation * world;

        /// <summary>No planet between two places in universe space, with some room to spare.</summary>
        public bool IsClear(Vector3 from, Vector3 to, float room)
        {
            Vector3d center = Nearest.Body.Center, path = (Vector3d)to - from;
            double along = Vector3d.Dot(center - from, path) / path.sqrMagnitude;
            Vector3d closest = from + path * Math.Min(1.0, Math.Max(0.0, along)) - center;
            if (closest.magnitude > Nearest.Body.radius + Planet.HighestGround + room) return true;

            for (int i = 0; i <= 12; i++)
                if (Altitude(Vector3.Lerp(from, to, i / 12f)) < room) return false;
            return true;
        }

        void LateUpdate()
        {
            if (tesseract.Inside) return; // has its own light
            Shine();
            foreach (Planet planet in planets) planet.Refresh(planet == Nearest, view.position, ship);
        }

        void Shine()
        {
            Vector3 toSun = (Vector3)sun.FromShip.normalized;
            sunLight.transform.localRotation = Quaternion.LookRotation(-toSun);

            float daylight = blackHole.Daylight;
            Shader.SetGlobalVector(SunLight, Linear(sunColor) * (sunIntensity * PlanetExposure * daylight));
            Shader.SetGlobalVector(ToSun, Quaternion.Inverse(ship.Rotation) * toSun);

            // On the night side the planet is in the way. Low in the sky, the air turns the light red.
            float visible = 1f;
            foreach (Planet planet in planets) visible *= planet.SunVisible(-planet.Body.FromShip, toSun, sun.FromShip.magnitude, sun.radius);
            Color through = Nearest.SunThroughAir(-Nearest.Body.FromShip, toSun);
            sunLight.color = new Color(sunColor.r * through.r, sunColor.g * through.g, sunColor.b * through.b);
            sunLight.intensity = sunIntensity * daylight * visible;
            RenderSettings.ambientLight = (spaceAmbient + Nearest.SkyLight(-Nearest.Body.FromShip, toSun)) * ship.docking.Gloom;
            if (blackHole.Glow > 0f) ShineFromDisc(toSun);
        }

        /// <summary>Close to the black hole, its glowing disc takes over from the sun.</summary>
        void ShineFromDisc(Vector3 toSun)
        {
            float glow = blackHole.Glow, share = glow / (glow + sunLight.intensity);
            Vector3 from = Vector3.Slerp(toSun, blackHole.GlowDirection, Mathf.SmoothStep(0f, 1f, share));
            sunLight.transform.localRotation = Quaternion.LookRotation(-from);
            sunLight.color = Color.Lerp(sunLight.color, blackHole.discColor, share);
            sunLight.intensity = Mathf.Lerp(sunLight.intensity, glow, share);
            RenderSettings.ambientLight += blackHole.discColor * (0.05f * glow + 0.35f * blackHole.Gas);
        }

        static Vector4 Linear(Color color) =>
            new Vector4(Mathf.Pow(color.r, 2.2f), Mathf.Pow(color.g, 2.2f), Mathf.Pow(color.b, 2.2f), 1f);
    }
}

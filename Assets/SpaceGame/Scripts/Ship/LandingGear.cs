using System;
using System.Collections.Generic;
using UnityEngine;

namespace SpaceGame
{
    /// <summary>
    /// Lands the ship by itself: finds a flat, dry place, levels the ship, flies there and comes down softly.
    /// Then the legs stand on the ground, each as long as it has to be.
    /// </summary>
    public class LandingGear : MonoBehaviour
    {
        enum State { Flying, Searching, Descending, Landed, TakingOff }

        const float GridStep = 3.5f;       // metres between the places that are checked under the ship
        const int PlacesPerFrame = 8, MostPlaces = 1500;
        const float FlatEnough = 2f, StillFlat = 4.2f; // metres between the highest and the lowest place

        public ShipFlight ship;
        public SolarSystem space;
        public Mission mission;
        public Hud hud;
        public CameraRig cameraRig;
        public Light[] lamps;
        [Tooltip("Stays under the ship, at the last legs.")]
        public Transform bellyLamp;
        public AudioSource servo, touchdown;

        [Tooltip("Can start to land from this high above the ground (m).")]
        public float highest = 5000f;
        [Tooltip("The bottom of the ship ends up this far above the highest ground under it (m).")]
        public float clearance = 0.65f;
        [Tooltip("m/s²")]
        public float thrust = 45f;
        public float fastest = 220f;
        [Tooltip("Degrees per second.")]
        public float levelSpeed = 40f;

        [Tooltip("The width of the place for the ramp (m).")]
        public float rampWidth = 2.6f;
        [Tooltip("How far the ramp goes down for each metre (m).")]
        public float rampSlope = 0.53f;

        /// <summary>There are none without landing gear.</summary>
        [NonSerialized] public LandingLeg[] legs = new LandingLeg[0];
        readonly List<Rect> footprint = new List<Rect>(); // what has to fit on the ground, in ship space

        State state;
        Planet planet;
        // From the centre of the planet, and turning along with its ground
        Vector3d around, spot, best;
        Vector3 heading;
        int tried;
        float bestSpread;
        float floorHeight; // of the ship's origin above the highest ground under it
        string problem;    // why it can't stand on its legs
        float extended;

        /// <summary>The ship is landing, landed or taking off, and flies by itself.</summary>
        public bool Active => state != State.Flying;
        public bool Landed => state == State.Landed;
        /// <summary>Landed, or has only just begun to take off.</summary>
        public bool OnGround => state == State.Landed || state == State.TakingOff;
        public bool Installed => legs.Length > 0;
        /// <summary>The planet the ship stands on.</summary>
        public Planet Planet => planet;

        void Awake() => ShowLamps(false);

        /// <summary>Called when the ship has another shape.</summary>
        /// <param name="whole">Around the ship without its legs.</param>
        /// <param name="airlock">Its hatch is on its left. Null if there is none.</param>
        /// <param name="problem">Why the ship can't stand on its legs, or null.</param>
        public void Fit(Bounds whole, Transform airlock, string problem)
        {
            this.problem = problem;
            floorHeight = clearance - whole.min.y;
            bellyLamp.localPosition = new Vector3(0f, whole.min.y - 0.3f, legs.Length > 0 ? legs[legs.Length - 1].transform.localPosition.z : 0f);
            footprint.Clear();
            footprint.Add(Rect.MinMaxRect(whole.min.x, whole.min.z, whole.max.x, whole.max.z));
            if (airlock != null)
            {
                // Long enough for the ramp to get down to the lowest ground that it lands on
                Vector3 outward = airlock.localRotation * Vector3.left, hatch = airlock.localPosition + outward * 2.35f;
                float length = (hatch.y + floorHeight + StillFlat) / rampSlope;
                Vector3 end = hatch + outward * length, half = airlock.localRotation * Vector3.forward * (rampWidth * 0.5f);
                Vector3 low = Vector3.Min(Vector3.Min(hatch - half, hatch + half), Vector3.Min(end - half, end + half));
                Vector3 high = Vector3.Max(Vector3.Max(hatch - half, hatch + half), Vector3.Max(end - half, end + half));
                footprint.Add(Rect.MinMaxRect(low.x, low.z, high.x, high.z));
            }
            if (Landed) Settle();
        }

        /// <summary>Where the ship stands, from the centre of the planet and turning along with it.</summary>
        public Vector3d Stand(out CelestialBody body)
        {
            body = planet.Body;
            return spot;
        }

        /// <summary>Stands on the ground, as in an earlier session.</summary>
        /// <param name="rotation">Of the ship, on the turning ground.</param>
        public void Restore(CelestialBody body, Vector3d place, Quaternion rotation)
        {
            planet = Array.Find(space.planets, other => other.Body == body);
            if (planet == null || !Installed) return;
            spot = place;
            heading = rotation * Vector3.forward;
            state = State.Landed;
            extended = 1f;
            ShowLamps(true);
            Settle();
        }

        /// <summary>Lands, stops landing, or takes off.</summary>
        public void Toggle()
        {
            switch (state)
            {
                case State.Landed:
                    TakeOff();
                    break;
                case State.Searching:
                case State.Descending:
                    hud.ShowMessage("Landing cancelled.", 3f);
                    Leave();
                    break;
                case State.Flying:
                    Begin();
                    break;
            }
        }

        void Begin()
        {
            string problem =
                ship.tesseract.Inside || ship.Caught ? "There is no ground here." :
                !Installed ? $"The ship has no landing legs. Press {Control.Use.Key()} to stand up, then {Control.Build.Key()} to build some." :
                this.problem != null ? this.problem + "." :
                !ship.EnginesOnline ? ship.EngineProblem :
                space.Altitude(ship.Position) > highest ? $"Too high to land. Get closer than {Hud.FormatDistance(highest)} to a planet." : null;
            if (problem != null)
            {
                hud.ShowMessage(problem, 4f);
                return;
            }

            ship.warp.Stop();
            planet = space.Nearest;
            Quaternion rotation = Quaternion.Inverse(planet.Body.Attitude) * ship.Rotation; // on the ground
            heading = rotation * Vector3.forward;
            Vector3d here = space.FromPlanet(ship.Position);
            Vector3 up = (Vector3)here.normalized;
            // Nose down there is no heading, but the top of the ship points somewhere
            if (Vector3.Cross(heading, up).magnitude < 0.3f) heading = rotation * Vector3.up * -Mathf.Sign(Vector3.Dot(heading, up));

            around = here;
            NavPoint target = mission.Target;
            if (target != null && target.Body == planet.Body && target.CenterDistance < highest * 1.5f && !target.GetComponent<Planet>())
                around = here + planet.Body.ToGround(target.FromShip);
            tried = 0;
            bestSpread = float.MaxValue;
            state = State.Searching;
            ShowLamps(true);
            hud.ShowMessage("Looking for a place to land...", 30f);
        }

        void TakeOff()
        {
            if (!ship.EnginesOnline)
            {
                hud.ShowMessage(ship.EngineProblem, 4f);
                return;
            }
            state = State.TakingOff;
            servo.Play();
        }

        void Leave()
        {
            state = State.Flying;
            ShowLamps(false);
        }

        void ShowLamps(bool on)
        {
            foreach (Light lamp in lamps) lamp.enabled = on;
        }

        // ---------------------------------------------------------------- Looking for a place

        /// <summary>Checks a few places at a time, further and further out.</summary>
        void Search()
        {
            for (int i = 0; i < PlacesPerFrame; i++)
            {
                if (tried >= MostPlaces || bestSpread <= FlatEnough || bestSpread <= StillFlat && tried > 300)
                {
                    if (bestSpread > StillFlat)
                    {
                        hud.ShowMessage("There is no flat, dry ground around here.", 5f);
                        Leave();
                        return;
                    }
                    spot = best;
                    state = State.Descending;
                    servo.Play();
                    hud.ShowMessage($"Landing on {planet.Label}.", 4f);
                    return;
                }

                float angle = tried * 2.39996f, distance = 30f * Mathf.Pow(tried, 0.62f);
                tried++;
                Vector3 up = (Vector3)around.normalized;
                Quaternion level = Quaternion.LookRotation(Flat(heading, up), up);
                Vector3d place = around + level * new Vector3(Mathf.Cos(angle) * distance, 0f, Mathf.Sin(angle) * distance);
                float spread = Spread(place.normalized, Mathf.Min(bestSpread, StillFlat), out float highestGround);
                if (spread >= bestSpread) continue;
                bestSpread = spread;
                best = place.normalized * (planet.Body.radius + highestGround + floorHeight);
            }
        }

        /// <summary>The difference between the highest and the lowest ground under the ship, or the largest number if it can't land.</summary>
        float Spread(Vector3d direction, float limit, out float highestGround)
        {
            float lowest = float.MaxValue;
            highestGround = float.MinValue;
            PlanetShape shape = planet.Shape;
            foreach (Vector3d place in Footprint(direction))
            {
                float height = shape.Height(place.normalized, GridStep * 0.4f);
                lowest = Mathf.Min(lowest, height);
                highestGround = Mathf.Max(highestGround, height);
                if (highestGround - lowest > limit || shape.HasSea && lowest < 1.5f) return float.MaxValue;
            }

            // Not on top of a beacon
            foreach (Beacon beacon in mission.beacons)
            {
                var nav = beacon.GetComponent<NavPoint>();
                if (!beacon.isActiveAndEnabled || nav.Body != planet.Body) continue;
                Vector3d gap = nav.FromBody - direction * (planet.Body.radius + highestGround);
                if (gap.magnitude < 12f + ship.Reach) return float.MaxValue;
            }
            return highestGround - lowest;
        }

        /// <summary>Places on the ground, from the centre of the planet, if the ship stands there.</summary>
        IEnumerable<Vector3d> Footprint(Vector3d direction)
        {
            Quaternion level = Level((Vector3)direction);
            foreach (Rect area in footprint)
            {
                int columns = Mathf.CeilToInt(area.width / GridStep), rows = Mathf.CeilToInt(area.height / GridStep);
                for (int i = 0; i <= columns; i++)
                    for (int j = 0; j <= rows; j++)
                    {
                        Vector2 place = Rect.NormalizedToPoint(area, new Vector2((float)i / columns, (float)j / rows));
                        yield return direction * planet.Body.radius + level * new Vector3(place.x, 0f, place.y);
                    }
            }
        }

        /// <summary>Upright, with the same heading.</summary>
        Quaternion Level(Vector3 up) => Quaternion.LookRotation(Flat(heading, up), up);

        static Vector3 Flat(Vector3 direction, Vector3 up) => (direction - up * Vector3.Dot(direction, up)).normalized;

        // ---------------------------------------------------------------- Flying there

        /// <summary>Moves the ship. Called instead of the normal flight model while <see cref="Active"/>.</summary>
        public void Fly(ref Vector3 position, ref Vector3 velocity, ref Quaternion rotation, float dt)
        {
            // Seen from the ground, which turns
            CelestialBody body = planet.Body;
            Quaternion toGround = Quaternion.Inverse(body.Attitude);
            Vector3d here = body.ToGround(position - body.Center);
            velocity = toGround * velocity;
            rotation = toGround * rotation;
            FlyOverGround(ref here, ref velocity, ref rotation, dt);
            position = (Vector3)(body.Center + body.ToSpace(here));
            velocity = body.Attitude * velocity;
            rotation = (body.Attitude * rotation).normalized;
        }

        /// <param name="here">From the centre of the planet.</param>
        void FlyOverGround(ref Vector3d here, ref Vector3 velocity, ref Quaternion rotation, float dt)
        {
            if (state == State.Landed)
            {
                velocity = Vector3.zero;
                here = spot;
                rotation = Level((Vector3)spot.normalized);
                if (ship.controls.strafe.y > 0.5f) TakeOff();
                return;
            }

            Vector3 up = (Vector3)here.normalized, wanted = Vector3.zero;
            if (state == State.Searching) Search();
            if (state == State.Flying) return;

            Quaternion level = Level(up);
            float tilt = Quaternion.Angle(rotation, level);
            rotation = Quaternion.RotateTowards(rotation, level, Mathf.Min(levelSpeed, tilt * 1.5f + 1f) * dt);

            if (state == State.TakingOff)
            {
                var risen = (float)(here.magnitude - spot.magnitude);
                wanted = up * Mathf.Lerp(3f, 25f, risen / 25f);
                if (risen > 35f) Leave();
            }
            else if (state == State.Descending)
            {
                wanted = Approach(here, up, tilt, out float above, out float aside);
                velocity = Vector3.MoveTowards(velocity, wanted, Braking(here, up, velocity) * dt);
                if (aside < 0.05f && above + Vector3.Dot(velocity, up) * dt <= 0.02f && tilt < 0.5f)
                {
                    TouchDown(ref here, ref velocity, ref rotation);
                    return;
                }
                here += velocity * dt;
                if (aside > 3f) StayAbove(ref here, ref velocity, up, tilt);
                return;
            }
            velocity = Vector3.MoveTowards(velocity, wanted, Braking(here, up, velocity) * dt);
            here += velocity * dt;
            if (state == State.Searching) StayAbove(ref here, ref velocity, up, tilt);
        }

        /// <summary>As hard as it takes. The pilot may come in much too fast.</summary>
        float Braking(Vector3d here, Vector3 up, Vector3 velocity)
        {
            float falling = Mathf.Max(0f, -Vector3.Dot(velocity, up));
            return Mathf.Max(thrust, velocity.magnitude, falling * falling / Mathf.Max(1f, Room(here) - 5f));
        }

        void StayAbove(ref Vector3d here, ref Vector3 velocity, Vector3 up, float tilt)
        {
            float needed = Mathf.Lerp(floorHeight + 2.5f, ship.Reach + 1f, tilt / 45f);
            float missing = needed - Room(here);
            if (missing <= 0f) return;
            here += up * missing;
            velocity -= up * Mathf.Min(0f, Vector3.Dot(velocity, up));
        }

        Vector3 Approach(Vector3d here, Vector3 up, float tilt, out float above, out float aside)
        {
            var path = (Vector3)(spot - here);
            var spotUp = (Vector3)spot.normalized;
            above = -Vector3.Dot(path, spotUp);
            Vector3 across = path + spotUp * above;
            aside = across.magnitude;

            // Come down along a slope, the last metres straight, and only when upright
            float height = Mathf.Max(0f, aside - 1f) * 0.6f + (tilt > 1f ? 15f : 0f);
            float down = above - height;
            float speed = Mathf.Sign(down) * -Speed(Mathf.Abs(down));
            if (height <= 0.7f) speed = Mathf.Min(speed, -0.5f);
            // Over the hills on the way there
            if (aside > 60f)
            {
                float room = Mathf.Min(Room(here), Room(here + across.normalized * Mathf.Min(aside - 40f, 250f)));
                if (room < 70f) speed = Mathf.Max(speed, (70f - room) * 0.8f);
            }
            return across.normalized * Mathf.Min(Speed(aside), aside * 2f) + up * speed;
        }

        float Room(Vector3d place) => (float)planet.Altitude(place);

        /// <summary>The fastest it can go and still stop in time.</summary>
        float Speed(float distance) => Mathf.Min(distance * 0.9f, 0.6f * Mathf.Sqrt(2f * thrust * distance), fastest);

        void TouchDown(ref Vector3d here, ref Vector3 velocity, ref Quaternion rotation)
        {
            state = State.Landed;
            velocity = Vector3.zero;
            rotation = Level((Vector3)spot.normalized);
            here = spot;
            cameraRig.Shake(0.45f);
            touchdown.Play();
            hud.ShowMessage(hud.airlock.isActiveAndEnabled
                ? $"Landed on {planet.Label}. You can go outside through the airlock."
                : $"Landed on {planet.Label}. Build an airlock to go outside.", 7f);
        }

        /// <summary>Stands up straight again after the ship has changed its size.</summary>
        void Settle()
        {
            Vector3d direction = spot.normalized;
            float highestGround = float.MinValue;
            foreach (Vector3d place in Footprint(direction))
                highestGround = Mathf.Max(highestGround, planet.Shape.Height(place.normalized, GridStep * 0.4f));
            spot = direction * (planet.Body.radius + highestGround + floorHeight);
        }

        void LateUpdate()
        {
            bool down = state == State.Landed || state == State.Descending;
            extended = Mathf.MoveTowards(extended, down ? 1f : 0f, Time.deltaTime / 2.5f);
            foreach (LandingLeg leg in legs)
            {
                float length = leg.longest * 0.4f;
                if (down)
                {
                    // Exactly to the ground below it, once the ship stands
                    Quaternion level = Level((Vector3)spot.normalized);
                    Vector3d hip = spot + level * ship.transform.InverseTransformPoint(leg.transform.position);
                    length = (float)planet.Altitude(hip);
                }
                leg.Show(Mathf.SmoothStep(0f, 1f, extended), length);
            }
        }
    }
}

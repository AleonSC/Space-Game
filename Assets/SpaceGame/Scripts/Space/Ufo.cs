using UnityEngine;

namespace SpaceGame
{
    /// <summary>A window of the ship, in ship space.</summary>
    public struct ShipWindow
    {
        public Vector3 place, outward;
    }

    /// <summary>
    /// Visits every so often: streaks past, hovers at a distance where the player can see it, then leaves.
    /// It keeps pace with the ship and bolts when charged at. Lives directly under the Universe object.
    /// </summary>
    public class Ufo : MonoBehaviour
    {
        enum State { Away, Arriving, Watching, Leaving }

        const float MaxWindowAngle = 28f;

        public ShipFlight ship;
        public SolarSystem space;
        public PlayerController player;
        public PilotSeat seat;
        public Spacewalk spacewalk;
        public Drone drone;
        public Camera view;
        public Hud hud;
        [Tooltip("Hidden between visits.")]
        public GameObject body;
        [System.NonSerialized] public ShipWindow[] windows = new ShipWindow[0];

        [Header("Visits (seconds, shortest to longest)")]
        public float firstVisit = 60f;
        public Vector2 timeBetweenVisits = new Vector2(120f, 240f);
        public Vector2 visitLength = new Vector2(25f, 40f);
        public Vector2 timeBetweenHops = new Vector2(6f, 10f);

        [Header("Flight (m, m/s, m/s²)")]
        public Vector2 watchDistance = new Vector2(260f, 400f);
        public float passDistance = 140f;
        public float passSpeed = 600f;
        public float acceleration = 500f;
        public float leaveAcceleration = 2000f;
        public float sightRange = 14000f;
        [Tooltip("Flees when the ship comes at it faster than this.")]
        public float scareSpeed = 200f;
        public float radius = 20f;
        [Tooltip("Flees when the drone gets closer than this.")]
        public float shyOfDrone = 60f;

        State state;
        float timer, hopTimer;
        bool announced;
        Vector3 position, velocity; // in universe space
        Vector3 spot;               // where it hovers, relative to the ship but not turning with it, only with the planet
        Vector3 heading;

        public bool Visiting => state != State.Away;
        public bool Watching => state == State.Watching;

        void Awake()
        {
            timer = firstVisit;
            body.SetActive(false);
        }

        void OnEnable() => space.Shifted += OnShifted;
        void OnDisable() => space.Shifted -= OnShifted;
        void OnShifted(Vector3 by) => position -= by;

        /// <summary>It knows better than to go near a black hole, and can't keep up with the warp drive.</summary>
        bool CanFollow => ship.Pull <= 0f && !ship.warp.Fast;

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            timer -= dt;
            TurnAlong();

            switch (state)
            {
                case State.Away:
                    if (timer <= 0f && CanFollow) Arrive();
                    return;

                case State.Arriving:
                    Vector3 pass = spot.normalized * passDistance;
                    Steer(pass, passSpeed, dt);
                    if (Vector3.Dot(ship.Position + pass - position, heading) > 0f) break;
                    state = State.Watching;
                    timer = Pick(visitLength);
                    hopTimer = Pick(timeBetweenHops);
                    break;

                case State.Watching:
                    hopTimer -= dt;
                    if (hopTimer <= 0f)
                    {
                        hopTimer = Pick(timeBetweenHops);
                        if (TryFindSpot(out Vector3 next)) spot = next;
                    }
                    var drift = new Vector3(Mathf.Sin(Time.time * 0.7f), Mathf.Sin(Time.time * 1.1f), Mathf.Sin(Time.time * 0.5f));
                    Steer(spot + drift * 5f, 0f, dt);
                    if (timer <= 0f || Threatened) Leave();
                    break;

                case State.Leaving:
                    velocity += heading * (leaveAcceleration * dt);
                    if ((position - ship.Position).magnitude < sightRange) break;
                    state = State.Away;
                    timer = Pick(timeBetweenVisits);
                    body.SetActive(false);
                    return;
            }

            position += velocity * dt;
            StayOutOfObstacles();
            ApplyPose(dt);
            Announce();
        }

        /// <summary>Close to a planet, it goes around with it, like the ship.</summary>
        void TurnAlong()
        {
            Quaternion turn = space.Carry(ref position);
            velocity = turn * velocity;
            spot = turn * spot;
            heading = turn * heading;
        }

        /// <summary>Which way is up for it: away from the ground, or like the axis of the planets.</summary>
        Vector3 Up => space.Altitude(position) < 100000f ? space.Up(position) : Vector3.up;

        /// <summary>Starts a visit right away. Also in the component's menu in the inspector, for testing.</summary>
        [ContextMenu("Visit Now")]
        public void Arrive()
        {
            if (!Application.isPlaying || Visiting) return;
            timer = 5f; // before trying again, if there is no room here
            if (!TryFindSpot(out spot)) return;

            // Come in from the side, so it crosses the player's view.
            float side = Random.value < 0.5f ? -1f : 1f;
            Quaternion turn = Quaternion.AngleAxis(side * Random.Range(60f, 85f), ship.Rotation * Vector3.up);
            Vector3 pass = spot.normalized * passDistance;
            Vector3 start = turn * spot.normalized * sightRange;
            if (!IsClear(ship.Position + start, ship.Position + pass)) return;

            state = State.Arriving;
            announced = false;
            heading = (pass - start).normalized;
            position = ship.Position + start;
            velocity = ship.Velocity + heading * ApproachSpeed(sightRange);
            transform.localRotation = Quaternion.identity;
            ApplyPose(0f);
            body.SetActive(true);
        }

        void Leave()
        {
            state = State.Leaving;
            Vector3 away = (position - ship.Position).normalized;
            for (int i = 0; i < 12; i++)
            {
                heading = (away + Random.onUnitSphere * 0.8f).normalized;
                if (IsClear(position, position + heading * sightRange)) return;
            }
        }

        bool Threatened
        {
            get
            {
                if (!CanFollow || drone.Out && (drone.transform.position - transform.position).magnitude < shyOfDrone) return true;
                Vector3 toUfo = position - ship.Position;
                return toUfo.magnitude < passDistance * 0.6f || Vector3.Dot(ship.Velocity, toUfo.normalized) > scareSpeed;
            }
        }

        /// <summary>Flies to a point relative to the ship, matching the ship's own speed.</summary>
        void Steer(Vector3 offset, float minSpeed, float dt)
        {
            Vector3 path = ship.Position + offset - position;
            float speed = Mathf.Max(minSpeed, ApproachSpeed(path.magnitude));
            velocity = Vector3.MoveTowards(velocity, ship.Velocity + path.normalized * speed, acceleration * dt);
        }

        /// <summary>The fastest it can go and still stop in time.</summary>
        float ApproachSpeed(float distance) =>
            Mathf.Min(distance * 2f, 0.7f * Mathf.Sqrt(2f * acceleration * distance));

        /// <summary>Finds a place to hover that the player can see from where they are.</summary>
        bool TryFindSpot(out Vector3 found)
        {
            Transform eye = view.transform;
            bool outside = spacewalk.Active || player.Outside || drone.Controlled;
            bool walking = !outside && !seat.Occupied;
            Quaternion look = walking ? Quaternion.LookRotation(ViewThroughWindow(eye)) : eye.rotation;

            for (int i = 0; i < 30; i++)
            {
                // Search wider with every try
                Vector2 angles = Random.insideUnitCircle * (walking ? 3f + i * 0.5f : 12f + i * 5f);
                Vector3 direction = look * Quaternion.Euler(angles.y, angles.x, 0f) * Vector3.forward;
                found = ship.Rotation * (eye.position + direction * Pick(watchDistance));
                if (!(outside && IsBehindShip(eye, direction)) && IsClear(ship.Position, ship.Position + found)) return true;
            }
            found = default;
            return false;
        }

        /// <summary>With some room around it, because it never hovers quite still.</summary>
        static bool IsBehindShip(Transform eye, Vector3 direction)
        {
            const float margin = 0.06f;
            foreach (Vector3 aside in new[] { Vector3.zero, eye.up, -eye.up, eye.right, -eye.right })
                if (Physics.Raycast(new Ray(eye.position, direction + aside * margin), out _, 30f,
                        Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) return true;
            return false;
        }

        /// <summary>
        /// The view out of the window closest to where the player is looking, preferring those not behind a wall or door.
        /// Never far off straight out, because the engines and the airlock block the view to the sides.
        /// </summary>
        Vector3 ViewThroughWindow(Transform eye)
        {
            Vector3 best = Vector3.forward;
            float bestScore = float.MinValue;
            foreach (ShipWindow window in windows)
            {
                Vector3 outward = window.outward;
                Vector3 toWindow = window.place - eye.position;
                float score = Vector3.Dot(eye.forward, toWindow.normalized);
                // The walls the player collides with have no window openings, so stop just short of them.
                if (Physics.Linecast(eye.position, window.place - outward * 0.45f, out _,
                        Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) score -= 10f;
                if (score <= bestScore) continue;
                bestScore = score;
                best = Vector3.RotateTowards(outward, toWindow.normalized, MaxWindowAngle * Mathf.Deg2Rad, 0f);
            }
            return best;
        }

        /// <summary>No hill, station or asteroid between two points in universe space.</summary>
        bool IsClear(Vector3 from, Vector3 to)
        {
            Vector3 path = to - from;
            foreach (SpaceObstacle obstacle in SpaceObstacle.All)
            {
                float along = Mathf.Clamp01(Vector3.Dot(obstacle.UniversePosition - from, path) / path.sqrMagnitude);
                float reach = obstacle.radius + radius;
                if ((from + path * along - obstacle.UniversePosition).sqrMagnitude < reach * reach) return false;
            }
            // Starts at the ship, which can be on the ground
            return space.IsClear(from + path * 0.1f, to, radius);
        }

        void StayOutOfObstacles()
        {
            foreach (SpaceObstacle obstacle in SpaceObstacle.All)
            {
                Vector3 away = position - obstacle.UniversePosition;
                float reach = obstacle.radius + radius;
                if (away.sqrMagnitude < reach * reach) position = obstacle.UniversePosition + away.normalized * reach;
            }
            float room = space.Altitude(position) - radius;
            if (room < 0f) position -= space.Up(position) * room;
        }

        void ApplyPose(float dt)
        {
            transform.localPosition = position;
            // Lean into the movement, and towards the ship while watching it
            Vector3 lean = Up + (ship.Position - position).normalized * 0.4f +
                           Vector3.ClampMagnitude((velocity - ship.Velocity) / 600f, 0.7f);
            transform.localRotation = Quaternion.Slerp(transform.localRotation,
                Quaternion.FromToRotation(Vector3.up, lean), 1f - Mathf.Exp(-4f * dt));
        }

        void Announce()
        {
            if (announced || state == State.Leaving || hud.ShowingMessage) return;
            announced = true;
            hud.ShowMessage($"Unknown contact {Bearing(Quaternion.Inverse(ship.Rotation) * spot)}", 5f);
        }

        static string Bearing(Vector3 direction)
        {
            float x = Mathf.Abs(direction.x), y = Mathf.Abs(direction.y), z = Mathf.Abs(direction.z);
            if (y > x && y > z) return direction.y > 0f ? "above" : "below";
            if (x > z) return direction.x > 0f ? "to starboard" : "to port";
            return direction.z > 0f ? "ahead" : "behind";
        }

        static float Pick(Vector2 range) => Random.Range(range.x, range.y);
    }
}

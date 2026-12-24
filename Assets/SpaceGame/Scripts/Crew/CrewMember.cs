using System.Collections.Generic;
using UnityEngine;

namespace SpaceGame
{
    /// <summary>
    /// The android that lives on the ship. It walks from one thing to the next, looks at the player when they are near, and
    /// can say how the ship is doing. A child of the ship, standing on its origin.
    /// </summary>
    public class CrewMember : Interactable
    {
        const float Near = 3f, TalkSeconds = 5f, Forgets = 20f;
        const float MaxYaw = 75f, MaxPitch = 30f;

        public string label = "Iris";
        public ShipStructure structure;
        public ShipFlight ship;
        public PlayerController player;
        public Mission mission;
        public Hud hud;
        public Ufo ufo;

        [Header("Body")]
        [Tooltip("With the clips Idle, Walk and Talk.")]
        public Animation body;
        public Transform neck, head;
        public Collider shape;
        public AudioSource footsteps;

        [Header("Movement")]
        public float speed = 0.95f;
        public float turnSpeed = 170f;
        [Tooltip("The speed at which the feet don't slide in the Walk clip: WALK_SPEED in Models/android.py.")]
        public float stride = 0.85f;
        [Tooltip("How long it stays in one place (seconds, shortest to longest).")]
        public Vector2 stay = new Vector2(6f, 20f);

        readonly List<Vector3> route = new List<Vector3>();
        Collider playerBody;
        ShipWalk walk;
        int seen = -1;
        float pace, timer, waiting, touching;
        bool turning, passing;
        Vector3 facing, arrival; // directions in ship space: now, and at the end of the route
        string shown;
        int steps;
        float talking, lastTalk = float.MinValue, lookYaw, lookPitch;
        int said;

        public override string Prompt => $"Talk to {label}";

        void Awake()
        {
            foreach (AnimationState state in body) state.wrapMode = WrapMode.Loop;
            body.cullingType = AnimationCullingType.AlwaysAnimate; // the head is turned after every frame of it
            playerBody = player.GetComponent<Collider>();
            facing = transform.localRotation * Vector3.forward;
            timer = Random.Range(stay.x, stay.y);
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            if (seen != structure.Changes) Adapt();
            MakeWay(dt);

            float wanted = 0f;
            talking = player.ControlEnabled && ToPlayer.magnitude < Near + 1f ? talking - dt : 0f;
            if (talking > 0f)
            {
                facing = ToPlayer;
            }
            else if (route.Count > 0)
            {
                Vector3 way = route[0] - transform.localPosition;
                if (way.magnitude > 0.05f) facing = way;
                if (IsInTheWay(way))
                {
                    // Waits a moment, and then goes somewhere else
                    waiting += dt;
                    if (waiting > 2f) Stop(1f);
                }
                else
                {
                    waiting = 0f;
                    wanted = route.Count > 1 ? speed : Mathf.Min(speed, 0.15f + way.magnitude * 1.6f);
                    wanted *= Mathf.Clamp01(1.2f - Vector3.Angle(transform.localRotation * Vector3.forward, facing) / 60f);
                }
            }
            else if ((timer -= dt) <= 0f)
            {
                Leave();
            }

            Turn(dt);
            pace = Mathf.MoveTowards(pace, wanted, (wanted > pace ? 1.5f : 4f) * dt);
            if (route.Count > 0 && talking <= 0f)
            {
                transform.localPosition = Vector3.MoveTowards(transform.localPosition, route[0], pace * dt);
                if ((route[0] - transform.localPosition).sqrMagnitude < 0.0001f) route.RemoveAt(0);
                if (route.Count == 0) facing = arrival;
            }
            Animate();
        }

        /// <summary>Level and in ship space.</summary>
        Vector3 ToPlayer
        {
            get
            {
                Vector3 offset = structure.PlayerFeet - transform.localPosition;
                if (Mathf.Abs(offset.y) > 1.5f) return Vector3.one * 1000f; // on another deck
                offset.y = 0f;
                return offset;
            }
        }

        bool IsInTheWay(Vector3 way) => player.ControlEnabled && ToPlayer.magnitude < 0.95f && Vector3.Dot(ToPlayer.normalized, way.normalized) > 0.3f;

        // ---------------------------------------------------------------- Walking around

        /// <summary>The ship has another shape.</summary>
        void Adapt()
        {
            seen = structure.Changes;
            walk = new ShipWalk(structure.Plan, structure.Space);
            Stop(Random.Range(1f, 4f));
            if (!walk.CanReach(transform.localPosition)) transform.localPosition = walk.Nearest(transform.localPosition, structure.PlayerFeet);
        }

        void Stop(float seconds)
        {
            route.Clear();
            waiting = 0f;
            timer = seconds;
        }

        /// <summary>Goes to look at a piece of furniture, or just somewhere else.</summary>
        void Leave()
        {
            timer = Random.Range(stay.x, stay.y);
            List<FittingData> furniture = structure.Plan.fittings;
            for (int i = 0; i < 8; i++)
            {
                Vector3 place = walk.Spots[Random.Range(0, walk.Spots.Count)], direction = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f) * Vector3.forward;
                if (furniture.Count > 0 && Random.value < 0.7f)
                {
                    FittingData thing = furniture[Random.Range(0, furniture.Count)];
                    Fitting type = structure.kit.Find(thing.item);
                    if (type.mount == Mount.Rug || thing.position.y < -0.1f || thing.position.y > 2.2f) continue;
                    Quaternion turn = Quaternion.Euler(0f, thing.turn, 0f);
                    Vector3 before = thing.position + turn * Vector3.forward * (type.Extent.max.z + 0.4f);
                    before.y = 0f;
                    place = walk.Nearest(before, structure.PlayerFeet);
                    if ((place - before).magnitude > 0.6f) continue;
                    direction = thing.position - place;
                    direction.y = 0f;
                }
                if ((place - transform.localPosition).magnitude < 1f || (place - structure.PlayerFeet).magnitude < 1f) continue;
                route.AddRange(walk.Path(transform.localPosition, place));
                if (route.Count == 0) continue;
                arrival = direction;
                return;
            }
        }

        void Turn(float dt)
        {
            if (facing.sqrMagnitude < 0.0001f) return;
            Quaternion wanted = Quaternion.LookRotation(new Vector3(facing.x, 0f, facing.z));
            float angle = Quaternion.Angle(transform.localRotation, wanted);
            // For small angles, turning the head is enough
            turning = angle > (turning ? 3f : 25f);
            if (turning || pace > 0.05f) transform.localRotation = Quaternion.RotateTowards(transform.localRotation, wanted, turnSpeed * dt);
        }

        /// <summary>Lets the player through if they keep pushing against it, so that it never locks them in.</summary>
        void MakeWay(float dt)
        {
            float distance = ToPlayer.magnitude;
            touching = distance < 0.58f ? touching + dt : 0f;
            bool pass = passing ? distance < 0.8f : touching > 0.6f;
            if (pass == passing) return;
            passing = pass;
            Physics.IgnoreCollision(shape, playerBody, pass);
        }

        void Animate()
        {
            bool walking = pace > 0.05f || turning;
            string clip = walking ? "Walk" : talking > 0f ? "Talk" : "Idle";
            if (clip != shown) body.CrossFade(shown = clip, 0.3f);
            AnimationState state = body["Walk"];
            state.speed = Mathf.Max(pace, turning ? 0.45f : 0.2f) / stride;
            int step = Mathf.FloorToInt(state.normalizedTime * 2f); // a foot comes down at the start and halfway
            if (walking && step != steps)
            {
                footsteps.pitch = Random.Range(0.75f, 0.85f);
                footsteps.Play();
            }
            steps = step;
        }

        /// <summary>Looks at the player. After the animation, which has already posed the head.</summary>
        void LateUpdate()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            float yaw = 0f, pitch = 0f;
            Vector3 eyes = player.head.position;
            if (player.ControlEnabled && ToPlayer.magnitude < Near && !Physics.Linecast(head.position, eyes, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                Vector3 angles = Quaternion.LookRotation(transform.InverseTransformDirection(eyes - head.position - transform.up * 0.1f)).eulerAngles;
                float side = Mathf.DeltaAngle(0f, angles.y);
                if (Mathf.Abs(side) < 110f)
                {
                    yaw = Mathf.Clamp(side, -MaxYaw, MaxYaw);
                    pitch = Mathf.Clamp(Mathf.DeltaAngle(0f, angles.x), -MaxPitch, MaxPitch);
                }
            }
            float follow = 1f - Mathf.Exp(-6f * dt);
            lookYaw = Mathf.Lerp(lookYaw, yaw, follow);
            lookPitch = Mathf.Lerp(lookPitch, pitch, follow);
            Bend(neck, 0.4f);
            Bend(head, 0.6f);
        }

        void Bend(Transform bone, float share)
        {
            Quaternion body = transform.rotation;
            bone.rotation = body * Quaternion.Euler(lookPitch * share, lookYaw * share, 0f) * Quaternion.Inverse(body) * bone.rotation;
        }

        // ---------------------------------------------------------------- Talking

        public override void Interact(PlayerController player)
        {
            if (Time.time - lastTalk > Forgets) said = 0;
            lastTalk = Time.time;
            talking = TalkSeconds;
            List<string> lines = Lines();
            hud.ShowMessage($"{label}:  {lines[said++ % lines.Count]}", TalkSeconds);
        }

        /// <summary>What there is to say, the most important first.</summary>
        List<string> Lines()
        {
            var lines = new List<string>();
            float hull = ship.hull.Integrity;
            if (ship.tesseract.Inside) lines.Add("None of my maps show this place. There is a light ahead.");
            else if (ship.Caught) lines.Add("The black hole has us. Hold on to something.");
            if (!structure.Air.CanBreathe(transform.localPosition + Vector3.up)) lines.Add("There is no air in here. I don't need it, but you do.");
            if (ship.hull.Disabled) lines.Add("The engines are offline. Use a repair console.");
            else if (ship.Engines == 0) lines.Add("We have no engine. I would like to have one.");
            else if (hull < 60f) lines.Add($"The hull is at {hull:0}%. It should be repaired.");
            if (ufo.Visiting) lines.Add("Something is out there, and it is watching us.");
            if (ship.docking.Docked) lines.Add($"We are docked at {ship.docking.Station.label}. Nobody answers my calls.");
            if (ship.gear.Landed) lines.Add($"We are standing on {ship.gear.Planet.Label}. Mind the ramp.");

            int beacons = mission.Total - mission.Recovered, derelicts = Derelict.All.Count - Derelict.CountSalvaged();
            if (beacons > 0) lines.Add(beacons == 1 ? "One beacon is still out there." : $"{beacons} beacons are still out there.");
            if (derelicts > 0) lines.Add(derelicts == 1 ? "There is one abandoned station left to search." : $"There are {derelicts} abandoned stations left to search.");
            if (hull >= 60f && !ship.hull.Disabled) lines.Add("The ship is in good shape. So am I.");
            lines.Add("I walk around at night too. I hope that doesn't bother you.");
            return lines;
        }
    }
}

using UnityEngine;

namespace SpaceGame
{
    /// <summary>
    /// Docks the ship to a <see cref="Derelict"/> by itself: flies around the station to its port, turns the airlock
    /// towards it, comes in slowly and puts out the boarding tube. The other way round when it leaves.
    /// </summary>
    public class Docking : MonoBehaviour
    {
        enum State { Free, Approaching, ComingIn, Docked, Leaving }

        const float GateDistance = 45f; // from the docked position. From there it goes straight in.
        const float Clearance = 3.5f;   // between the ship and the station

        public ShipFlight ship;
        public Airlock airlock;
        public BoardingTube tube;
        public Transform player;
        public CameraRig cameraRig;
        public Hud hud;
        public AudioSource clamp;

        [Tooltip("Metres from the port.")]
        public float range = 1000f;
        public float fastest = 90f;
        [Tooltip("m/s²")]
        public float thrust = 30f;
        [Tooltip("Over the last metres (m/s).")]
        public float dockingSpeed = 9f;
        [Tooltip("Degrees per second.")]
        public float turnSpeed = 35f;

        State state;
        float away;      // from the docked position, on the way in and out
        float outSpeed;

        /// <summary>The ship flies by itself, or is held by the station.</summary>
        public bool Active => state != State.Free;
        public bool Docked => state == State.Docked;
        /// <summary>Docked, or right in front of the port.</summary>
        public bool OnRails => state == State.ComingIn || state == State.Docked || state == State.Leaving;
        /// <summary>The tube is out, so the player can go aboard.</summary>
        public bool Ready => Docked && tube.IsOut;
        /// <summary>The hatch to the station is open.</summary>
        public bool Open => Docked && !airlock.Idle;
        /// <summary>What the ship is docked to, or about to be. Null otherwise.</summary>
        public Derelict Station { get; private set; }
        /// <summary>There is something to dock to here, or to leave.</summary>
        public bool Possible => Active || !ship.gear.Active && InReach != null;
        /// <summary>How much light there is around the player that comes from no lamp. It is dark in a station without power.</summary>
        public float Gloom { get; private set; } = 1f;

        /// <summary>The player has left the ship through the tube.</summary>
        public bool Aboard => Open && tube.transform.InverseTransformPoint(player.position).z > 0.5f;

        /// <summary>The closest station that the ship can dock to from here, or null.</summary>
        public Derelict InReach
        {
            get
            {
                if (ship.tesseract.Inside || ship.Caught || ship.warp.Fast) return null;
                Derelict best = null;
                float closest = range;
                foreach (Derelict station in Derelict.All)
                {
                    float distance = (station.PortPosition - ship.Position).magnitude;
                    if (distance >= closest) continue;
                    closest = distance;
                    best = station;
                }
                return best;
            }
        }

        void Update()
        {
            float wanted = !Aboard ? 1f : Station.Powered ? 0.8f : 0.12f;
            Gloom = Mathf.MoveTowards(Gloom, wanted, 0.6f * Time.deltaTime);
        }

        /// <summary>Docks, stops docking, or leaves.</summary>
        public void Toggle()
        {
            switch (state)
            {
                case State.Free:
                    Begin();
                    break;
                case State.Approaching:
                    hud.ShowMessage("Docking cancelled.", 3f);
                    Leave();
                    break;
                case State.ComingIn:
                    BackOff();
                    break;
                case State.Docked:
                    if (!airlock.Idle) hud.ShowMessage("Close the airlock first.", 4f);
                    else if (!ship.EnginesOnline) hud.ShowMessage(ship.EngineProblem, 4f);
                    else BackOff();
                    break;
            }
        }

        void Begin()
        {
            Derelict station = InReach;
            string problem =
                !airlock.isActiveAndEnabled ? $"The ship has no airlock. Press {Control.Use.Key()} to stand up, then {Control.Build.Key()} to build it." :
                !ship.EnginesOnline ? ship.EngineProblem :
                TubeLength > tube.Longest ? "The boarding tube is too short. Move the airlock further out." : null;
            if (problem != null)
            {
                hud.ShowMessage(problem, 5f);
                return;
            }
            ship.warp.Stop();
            Station = station;
            state = State.Approaching;
            hud.ShowMessage($"Docking at {station.label}...", 5f);
        }

        /// <summary>Is docked, as in an earlier session.</summary>
        public void Restore(string label)
        {
            foreach (Derelict station in Derelict.All)
                if (station.label == label) Station = station;
            if (Station == null) return;
            if (airlock.isActiveAndEnabled && TubeLength <= tube.Longest)
            {
                state = State.Docked;
                away = 0f;
                tube.Restore(TubeLength);
                return;
            }
            // It is another ship by now, which does not fit
            ship.Restart(Station.PortPosition - Inward * (GateDistance + ship.Reach), ship.Rotation, Vector3.zero);
            Station = null;
        }

        void BackOff()
        {
            tube.Retract();
            clamp.Play();
            outSpeed = 0f;
            state = State.Leaving;
        }

        void Leave()
        {
            state = State.Free;
            Station = null;
        }

        // ---------------------------------------------------------------- Where the ship has to be

        // The ship object never moves, so world space is ship space.
        Vector3 Hatch => tube.transform.position;
        Vector3 HatchOutward => tube.transform.forward;

        /// <summary>Long enough for the ship's widest part not to touch the station.</summary>
        float TubeLength
        {
            get
            {
                Bounds whole = ship.Shape.whole;
                Vector3 outward = HatchOutward, hatch = Hatch - whole.center;
                float beyond = Mathf.Abs(outward.x) * whole.extents.x + Mathf.Abs(outward.z) * whole.extents.z - Vector3.Dot(hatch, outward);
                return Mathf.Max(0f, beyond) + Clearance;
            }
        }

        Vector3 Inward => Station.PortRotation * Vector3.forward;

        /// <summary>Upright, with the hatch facing the port.</summary>
        Quaternion DockedRotation => (Station.PortRotation * Quaternion.Inverse(Quaternion.LookRotation(HatchOutward, Vector3.up))).normalized;

        /// <param name="distance">Before the docked position.</param>
        Vector3 Place(float distance) => Station.PortPosition - Inward * (TubeLength + distance) - DockedRotation * Hatch;

        // ---------------------------------------------------------------- Flying there

        /// <summary>Moves the ship. Called instead of the normal flight model while <see cref="Active"/>.</summary>
        public void Fly(ref Vector3 position, ref Vector3 velocity, ref Quaternion rotation, float dt)
        {
            if (state == State.Approaching)
            {
                Approach(ref position, ref velocity, ref rotation, dt);
                return;
            }

            float before = away;
            if (state == State.ComingIn)
            {
                float speed = Mathf.Clamp(0.5f * Mathf.Sqrt(2f * 2.5f * away), 0.35f, dockingSpeed);
                outSpeed = Mathf.MoveTowards(outSpeed, -speed, 4f * dt);
                away = Mathf.Max(0f, away + Mathf.Max(outSpeed, -speed) * dt);
            }
            else if (state == State.Leaving && tube.IsIn)
            {
                outSpeed = Mathf.Min(outSpeed + 5f * dt, 14f);
                away += outSpeed * dt;
            }

            position = Place(away);
            rotation = DockedRotation;
            velocity = Inward * ((before - away) / dt);
            if (state == State.ComingIn && away <= 0f) Arrive(ref velocity);
            if (state == State.Leaving && away >= GateDistance) Leave();
        }

        void Arrive(ref Vector3 velocity)
        {
            state = State.Docked;
            velocity = Vector3.zero;
            tube.Extend(TubeLength);
            clamp.Play();
            cameraRig.Shake(0.5f);
            hud.ShowMessage($"Docked at {Station.label}. Go aboard through the airlock.", 7f);
        }

        void Approach(ref Vector3 position, ref Vector3 velocity, ref Quaternion rotation, float dt)
        {
            Vector3 gate = Place(GateDistance), path = gate - position;
            Vector3 way = Around(position, gate) - position;
            float speed = Mathf.Min(path.magnitude * 1.2f, 0.7f * Mathf.Sqrt(2f * thrust * path.magnitude), fastest);
            Vector3 wanted = way.normalized * speed;
            velocity = Vector3.MoveTowards(velocity, wanted, Mathf.Max(thrust, velocity.magnitude) * 1.5f * dt);
            position += velocity * dt;
            KeepAway(ref position, ref velocity, dt);

            float off = Quaternion.Angle(rotation, DockedRotation);
            rotation = Quaternion.RotateTowards(rotation, DockedRotation, Mathf.Min(turnSpeed, off * 1.5f + 1f) * dt).normalized;
            if (path.magnitude > 0.6f || off > 0.3f) return;
            // The rest of the way is on rails
            position = gate;
            away = GateDistance;
            outSpeed = 0f;
            state = State.ComingIn;
        }

        /// <summary>The next place to fly to, so that the station is never in the way.</summary>
        Vector3 Around(Vector3 from, Vector3 goal)
        {
            Vector3 middle = Station.Middle, along = (goal - from).normalized;
            float room = Mathf.Min(Station.size + ship.Reach + 8f, (goal - middle).magnitude * 0.96f);
            float closest = Vector3.Dot(middle - from, along);
            if (closest <= 0f || closest >= (goal - from).magnitude) return goal;
            Vector3 aside = from + along * closest - middle;
            if (aside.magnitude >= room) return goal;

            Vector3 outward = aside.magnitude > 0.5f ? aside.normalized : Station.PortRotation * Vector3.up;
            Vector3 fromMiddle = from - middle;
            if (fromMiddle.magnitude < room * 1.02f) return from + (outward * 0.8f + fromMiddle.normalized * 0.6f) * 30f; // first get some distance
            return middle + outward * (room * 1.15f);
        }

        /// <summary>Slides around asteroids and whatever else is on the way.</summary>
        void KeepAway(ref Vector3 position, ref Vector3 velocity, float dt)
        {
            for (int i = 0; i < SpaceObstacle.All.Count; i++)
            {
                SpaceObstacle obstacle = SpaceObstacle.All[i];
                if (obstacle.station == Station) continue; // that is what the way around it is for
                Vector3 offset = position - obstacle.UniversePosition;
                float missing = obstacle.radius + ship.Reach + 4f - offset.magnitude;
                if (missing <= 0f) continue;
                Vector3 normal = offset.normalized;
                position += normal * Mathf.Min(missing, 60f * dt);
                velocity -= normal * Mathf.Min(0f, Vector3.Dot(velocity, normal));
            }
        }
    }
}

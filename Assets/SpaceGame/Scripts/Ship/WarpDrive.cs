using System;
using UnityEngine;

namespace SpaceGame
{
    /// <summary>
    /// Crosses the space between the planets in seconds. The more room there is around the ship, the faster it goes,
    /// so it gets away from a planet slowly, races through the emptiness, and slows down again in time.
    /// </summary>
    public class WarpDrive : MonoBehaviour
    {
        public ShipFlight ship;
        public SolarSystem space;
        public BlackHole blackHole;
        public Mission mission;
        public Hud hud;

        [Header("Speed")]
        [Tooltip("m/s")]
        public float topSpeed = 20000000f;
        [Tooltip("The ship is never closer than this many seconds to anything. Less is faster.")]
        public float secondsAway = 1.5f;
        [Tooltip("How quickly it picks up and loses speed.")]
        public float response = 3f;

        [Header("Stops")]
        [Tooltip("Above the ground of a planet (m).")]
        public float stopAltitude = 3000f;
        [Tooltip("From the centre of the sun, in sun radii.")]
        public float sunDistance = 2f;

        [Header("Steering")]
        [Tooltip("Turns the ship to the target if it is this close to straight ahead (degrees).")]
        public float aimAngle = 25f;
        [Tooltip("Degrees per second.")]
        public float aimSpeed = 35f;

        public bool Engaged { get; private set; }
        /// <summary>Faster than the normal engines can go.</summary>
        public bool Fast { get; private set; }
        /// <summary>How fast it goes, for effects: 0 is as fast as the normal engines, 1 is top speed.</summary>
        public float Strength { get; private set; }

        float offCourse; // degrees left to turn, if the drive is steering

        public void Toggle()
        {
            if (Engaged)
            {
                Engaged = false;
                return;
            }
            string problem = Problem();
            if (problem != null)
            {
                hud.ShowMessage(problem, 4f);
                return;
            }
            Engaged = true;
        }

        public void Stop()
        {
            Engaged = Fast = false;
            Strength = offCourse = 0f;
        }

        /// <returns>Why the warp drive can't be used now, or null.</returns>
        string Problem()
        {
            if (ship.tesseract.Inside) return "The warp drive does nothing in here.";
            if (ship.Caught) return "Not even the warp drive can break out of this orbit.";
            if (!ship.EnginesOnline) return ship.EngineProblem;
            if (ship.gear.Active) return "Take off first. The warp drive needs room.";
            if (ship.docking.Active) return "Undock first. The warp drive needs room.";
            if (Room(Vector3.zero) > 500f || !HeadsIn) return null;
            return space.Altitude(ship.Position) < stopAltitude + 1000f
                ? $"Too close to {space.Nearest.Label}. Point the ship at the sky."
                : "Too close for the warp drive.";
        }

        /// <summary>Metres until the ship has to be at normal speed again, from a place next to the ship.</summary>
        float Room(Vector3 offset)
        {
            double room = space.Altitude(ship.Position + offset) - stopAltitude;
            foreach (Planet planet in space.planets)
                if (planet != space.Nearest) room = Math.Min(room, (planet.Body.FromShip - offset).magnitude - planet.Body.radius - stopAltitude);
            room = Math.Min(room, (space.sun.FromShip - offset).magnitude - space.sun.radius * sunDistance);
            NavPoint target = mission.Target;
            if (target != null && target.warpStop > 0f) room = Math.Min(room, (target.FromShip - offset).magnitude - target.warpStop);
            return (float)room;
        }

        /// <summary>There is less room ahead than here.</summary>
        bool HeadsIn => Room(ship.Rotation * Vector3.forward * 100f) < Room(Vector3.zero);

        /// <summary>The fastest it can go here (m/s).</summary>
        float Limit(float room)
        {
            foreach (SpaceObstacle obstacle in SpaceObstacle.All)
                room = Mathf.Min(room, (obstacle.UniversePosition - ship.Position).magnitude - obstacle.radius - 200f);
            // First turn, then race off
            float limit = ship.boostSpeed + Mathf.Max(0f, room) / secondsAway * Mathf.InverseLerp(60f, 15f, offCourse);
            // Fast enough to get away from the black hole, as long as the ship is not caught
            float fromHole = (float)blackHole.From(ship.Position).magnitude - blackHole.noReturn;
            return Mathf.Min(limit, blackHole.pullSpeed * 2f + Mathf.Max(0f, fromHole) / 6f, topSpeed);
        }

        /// <summary>Changes the ship's own speed.</summary>
        /// <returns>False when the normal engines are fast enough.</returns>
        public bool Fly(ref Vector3 velocity, float dt)
        {
            if (Engaged && !ship.EnginesOnline) Engaged = false;
            Fast = Engaged || velocity.magnitude > ship.boostSpeed * 1.05f;
            Strength = 0f;
            if (!Fast) return false;

            float room = Room(Vector3.zero);
            if (!HeadsIn) room = Mathf.Max(room, space.Altitude(ship.Position)); // no need to stop anywhere
            else if (Engaged && room <= 0f) Arrive();

            float limit = Limit(room);
            Vector3 wanted = ship.Rotation * Vector3.forward * (Engaged ? limit : ship.boostSpeed);
            velocity = Vector3.ClampMagnitude(Vector3.Lerp(velocity, wanted, 1f - Mathf.Exp(-response * dt)), limit);
            Strength = Mathf.Clamp01(Mathf.Log(velocity.magnitude / ship.boostSpeed) / Mathf.Log(topSpeed / ship.boostSpeed));
            return true;
        }

        void Arrive()
        {
            Engaged = false;
            ship.AllStop();
            bool atPlanet = space.Altitude(ship.Position) < stopAltitude + 5000f;
            NavPoint target = mission.Target;
            if (atPlanet) hud.ShowMessage($"{space.Nearest.Label}. Press {Control.Land.Key()} to land.", 6f);
            else if (target != null && target.CenterDistance < target.warpStop + 1000f) hud.ShowMessage(target.label, 4f);
        }

        // ---------------------------------------------------------------- Steering

        /// <summary>Turns the ship towards the target, if that is about where the pilot is heading already.</summary>
        public Quaternion Aim(Quaternion rotation, float dt)
        {
            offCourse = 0f;
            NavPoint target = mission.Target;
            if (target == null || target.Body == null) return rotation;
            Vector3 nose = rotation * Vector3.forward, wanted = Course(target);
            float off = Vector3.Angle(nose, wanted);
            // To another place on this planet there is only one way: up, and around
            bool samePlanet = target.Body == space.Nearest.Body && space.Altitude(ship.Position) < target.Body.radius;
            if (off > aimAngle && !samePlanet || off < 0.001f) return rotation;

            // The pilot can still steer away
            float steering = Mathf.Clamp01(Mathf.Abs(ship.controls.pitch) + Mathf.Abs(ship.controls.yaw));
            if (steering < 0.1f) offCourse = off;
            float turn = Mathf.Min(off * (1f - Mathf.Exp(-4f * dt)), aimSpeed * dt) * (1f - steering);
            Vector3 axis = Vector3.Cross(nose, wanted);
            return axis.sqrMagnitude < 1e-12f ? rotation : (Quaternion.AngleAxis(turn, axis.normalized) * rotation).normalized;
        }

        /// <summary>The way to the target, around the planets and the sun.</summary>
        Vector3 Course(NavPoint target)
        {
            Vector3d goal = target.WarpGoal;
            foreach (Planet planet in space.planets) goal = Around(planet.Body, planet.Body.radius * 1.5, goal);
            goal = Around(space.sun, space.sun.radius * (sunDistance + 0.5), goal);
            if (target.Body != blackHole.Body) goal = Around(blackHole.Body, blackHole.reach, goal);
            return (Vector3)goal.normalized;
        }

        /// <param name="room">How far to stay away from the centre of the body on the way round.</param>
        static Vector3d Around(CelestialBody body, double room, Vector3d goal)
        {
            Vector3d center = body.FromShip, along = goal.normalized;
            double closest = Vector3d.Dot(center, along);
            if (closest <= 0.0 || closest >= goal.magnitude) return goal; // behind the ship, or behind the goal
            Vector3d aside = along * closest - center;
            double miss = aside.magnitude;
            if (miss >= Math.Min(room, (center - goal).magnitude - 1.0)) return goal; // nothing in the way

            Vector3d outward = miss > 1.0 ? aside / miss : Vector3d.Cross(along, new Vector3d(0.3, 0.9, 0.2)).normalized;
            // Already this close: first go up
            double distance = center.magnitude;
            return distance < room * 1.02 ? outward * 0.8 - center / distance * 0.6 : center + outward * (room * 1.05);
        }
    }
}

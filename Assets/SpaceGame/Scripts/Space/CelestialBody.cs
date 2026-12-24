using System;
using UnityEngine;

namespace SpaceGame
{
    /// <summary>
    /// Something on its way through space: the black hole, the sun, a planet, or a group of things that stays
    /// close to a planet. Everything that belongs to it is a child of this object.
    /// Lives directly under the Universe object, moved by <see cref="SolarSystem"/>.
    /// </summary>
    public class CelestialBody : MonoBehaviour
    {
        [Tooltip("What it orbits. Empty for the black hole in the middle.")]
        public CelestialBody parent;

        [Header("Orbit")]
        [Tooltip("Direction from the parent when the game starts.")]
        public Vector3 direction = Vector3.forward;
        [Tooltip("Metres from the parent.")]
        public float distance;
        public Vector3 axis = Vector3.up;
        [Tooltip("Minutes for one turn. 0 stays in the same place relative to the parent.")]
        public float orbitMinutes;
        [Tooltip("Stands on the ground of the parent, and goes around with it.")]
        public bool onGround;

        [Header("Turning")]
        [Tooltip("Minutes to turn around itself once. 0 stands still.")]
        public float turnMinutes;
        [Tooltip("Where its north pole points.")]
        public Vector3 pole = Vector3.up;

        [Header("Size (m)")]
        public float radius;
        [Tooltip("Closer than this, the ship moves along with it.")]
        public float holdsFrom;
        [Tooltip("Further away than this, it has no hold on the ship.")]
        public float holdsUntil;
        [Tooltip("Only there while the ship is close.")]
        public GameObject[] details = new GameObject[0];
        public float detailDistance = 60000f;

        /// <summary>From the middle of everything, in metres.</summary>
        public Vector3d Position { get; private set; }
        /// <summary>How far it moved in this frame.</summary>
        public Vector3d Moved { get; private set; }
        /// <summary>Position in universe space, the space the ship flies in.</summary>
        public Vector3d Center { get; private set; }
        /// <summary>From the ship, in universe space.</summary>
        public Vector3d FromShip { get; private set; }
        /// <summary>How much smaller and closer it is drawn than it is.</summary>
        public float Scale { get; private set; } = 1f;
        /// <summary>How far it turned around its pole in this frame (radians).</summary>
        public double Turned { get; private set; }
        /// <summary>From its ground to universe space. <see cref="ToSpace"/> is more exact.</summary>
        public Quaternion Attitude { get; private set; } = Quaternion.identity;

        double angle; // around the pole, since the start
        // The directions of the ground's own axes, in universe space
        Vector3d right = new Vector3d(1, 0, 0), up = new Vector3d(0, 1, 0), forward = new Vector3d(0, 0, 1);

        /// <summary>From its ground, which turns, to directions in universe space.</summary>
        public Vector3d ToSpace(Vector3d place) => right * place.x + up * place.y + forward * place.z;

        /// <summary>From directions in universe space to its ground, which turns.</summary>
        public Vector3d ToGround(Vector3d place) => new Vector3d(Vector3d.Dot(place, right), Vector3d.Dot(place, up), Vector3d.Dot(place, forward));

        public void MoveTo(double seconds)
        {
            Turn(seconds);
            Vector3d offset = ((Vector3d)direction).normalized;
            if (orbitMinutes > 0f) offset = Vector3d.Turn(offset, ((Vector3d)axis).normalized, seconds / (orbitMinutes * 60.0) * 2.0 * Math.PI);
            if (onGround) offset = parent.ToSpace(offset);
            Vector3d position = offset * distance;
            if (parent != null) position += parent.Position;
            Moved = position - Position;
            Position = position;
        }

        void Turn(double seconds)
        {
            if (onGround)
            {
                right = parent.right;
                up = parent.up;
                forward = parent.forward;
                Attitude = parent.Attitude;
                return;
            }
            double before = angle;
            angle = turnMinutes > 0f ? seconds / (turnMinutes * 60.0) * 2.0 * Math.PI : 0.0;
            Turned = angle - before;
            up = ((Vector3d)pole).normalized;
            right = Vector3d.Turn(Vector3d.Cross(up, new Vector3d(0, 0, 1)).normalized, up, angle);
            forward = Vector3d.Cross(right, up);
            Attitude = Quaternion.LookRotation((Vector3)forward, (Vector3)up);
        }

        /// <summary>0 is no hold on the ship at this distance, 1 takes it along completely.</summary>
        public double Hold(double distance) => Fade(distance, holdsFrom, holdsUntil);

        /// <summary>The same for turning. Low above the ground the ship goes around with it, and further out it watches it turn.</summary>
        public double TurnHold(double distance) => Fade(distance, radius * 1.2, radius * 1.6);

        static double Fade(double distance, double from, double until)
        {
            if (distance >= until) return 0.0;
            if (distance <= from) return 1.0;
            double t = (until - distance) / (until - from);
            return t * t * (3.0 - 2.0 * t);
        }

        /// <param name="origin">Where universe space starts, from the middle of everything.</param>
        public void Place(Vector3d origin, Vector3 ship)
        {
            Center = Position - origin;
            FromShip = Center - ship;
            double away = FromShip.magnitude;
            double scale = onGround ? parent.Scale : radius > 0f ? SolarSystem.Shrink(away, radius) : 1.0;
            Scale = (float)scale;
            transform.localPosition = (Vector3)(ship + FromShip * scale);
            transform.localScale = Vector3.one * Scale;
            if (onGround || turnMinutes > 0f) transform.localRotation = Attitude;

            bool close = away < detailDistance;
            foreach (GameObject detail in details)
                if (detail.activeSelf != close) detail.SetActive(close);
        }

        /// <summary>Where one of its children is, relative to its centre and in real size. Turns along with it.</summary>
        public Vector3 OffsetOf(Transform child)
        {
            Vector3 offset = Vector3.zero;
            for (Transform t = child; t != transform; t = t.parent)
                offset = t.localPosition + t.localRotation * Vector3.Scale(t.localScale, offset);
            return offset;
        }
    }
}

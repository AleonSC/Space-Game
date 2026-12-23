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

        public void MoveTo(double seconds)
        {
            Vector3d offset = ((Vector3d)direction).normalized;
            if (orbitMinutes > 0f) offset = Vector3d.Turn(offset, ((Vector3d)axis).normalized, seconds / (orbitMinutes * 60.0) * 2.0 * Math.PI);
            Vector3d position = offset * distance;
            if (parent != null) position += parent.Position;
            Moved = position - Position;
            Position = position;
        }

        /// <summary>0 is no hold on the ship at this distance, 1 takes it along completely.</summary>
        public double Hold(double distance)
        {
            if (distance >= holdsUntil) return 0.0;
            if (distance <= holdsFrom) return 1.0;
            double t = (holdsUntil - distance) / (holdsUntil - holdsFrom);
            return t * t * (3.0 - 2.0 * t);
        }

        /// <param name="origin">Where universe space starts, from the middle of everything.</param>
        public void Place(Vector3d origin, Vector3 ship)
        {
            Center = Position - origin;
            FromShip = Center - ship;
            double away = FromShip.magnitude;
            double scale = radius > 0f ? SolarSystem.Shrink(away, radius) : 1.0;
            Scale = (float)scale;
            transform.localPosition = (Vector3)(ship + FromShip * scale);
            transform.localScale = Vector3.one * Scale;

            bool close = away < detailDistance;
            foreach (GameObject detail in details)
                if (detail.activeSelf != close) detail.SetActive(close);
        }

        /// <summary>Where one of its children is, relative to its centre and in real size.</summary>
        public Vector3 OffsetOf(Transform child)
        {
            Vector3 offset = Vector3.zero;
            for (Transform t = child; t != transform; t = t.parent)
                offset = t.localPosition + t.localRotation * Vector3.Scale(t.localScale, offset);
            return offset;
        }
    }
}

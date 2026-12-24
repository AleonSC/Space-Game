using System.Collections.Generic;
using UnityEngine;

namespace SpaceGame
{
    /// <summary>A place the ship's navigation can lock on to.</summary>
    public class NavPoint : MonoBehaviour
    {
        static readonly List<NavPoint> all = new List<NavPoint>();
        public static IReadOnlyList<NavPoint> All => all;

        public string label = "Unknown";
        [Tooltip("Distance is measured to the surface.")]
        public float surfaceRadius;
        [Tooltip("When this is the target, the warp drive stops this far from the centre. 0 leaves it to the planet it is on.")]
        public float warpStop;
        [Tooltip("The warp drive heads for a place this far above it, so that no hills are in the way.")]
        public float warpHeight;

        CelestialBody body;
        Vector3d offset; // turns along with the body

        /// <summary>From the ship, in universe space.</summary>
        public Vector3d FromShip => body.FromShip + body.ToSpace(offset);
        /// <summary>Metres from the ship to the centre.</summary>
        public float CenterDistance => body != null
            ? (float)FromShip.magnitude
            : transform.position.magnitude; // the ship always sits at the world origin

        /// <summary>Where the warp drive heads for, from the ship in universe space.</summary>
        public Vector3d WarpGoal => body != null ? FromShip + body.ToSpace(offset).normalized * warpHeight : default;
        public CelestialBody Body => body;
        /// <summary>From the centre of the body it belongs to. Turns along with it.</summary>
        public Vector3d FromBody => offset;

        /// <summary>Metres from the ship to the surface.</summary>
        public float Distance => Mathf.Max(0f, CenterDistance - surfaceRadius);

        void OnEnable()
        {
            body = GetComponentInParent<CelestialBody>();
            if (body != null)
            {
                offset = body.OffsetOf(transform);
                if (body.onGround)
                {
                    // It belongs to the planet it stands on
                    offset += ((Vector3d)body.direction).normalized * body.distance;
                    body = body.parent;
                }
            }
            all.Add(this);
        }

        void OnDisable() => all.Remove(this);
    }
}

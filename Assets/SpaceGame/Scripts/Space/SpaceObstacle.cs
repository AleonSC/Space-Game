using System.Collections.Generic;
using UnityEngine;

namespace SpaceGame
{
    /// <summary>
    /// A sphere the ship can hit. Belongs to a <see cref="CelestialBody"/> and must not move within it.
    /// Checked by ShipFlight directly, so no physics colliders have to be dragged around each frame.
    /// </summary>
    public class SpaceObstacle : MonoBehaviour
    {
        static readonly List<SpaceObstacle> all = new List<SpaceObstacle>();
        public static IReadOnlyList<SpaceObstacle> All => all;

        [Tooltip("Metres, in real size (ignores this object's scale).")]
        public float radius = 10f;

        [Tooltip("Up close its detailed collision takes over. Empty for everything else.")]
        public Derelict station;

        CelestialBody body;
        Vector3 offset;

        public Vector3 UniversePosition => (Vector3)body.Center + offset;

        /// <summary>For someone in a suit, and the drone.</summary>
        public bool IsSolid => station == null || !station.inside.activeSelf;

        void OnEnable()
        {
            body = GetComponentInParent<CelestialBody>();
            offset = body.OffsetOf(transform);
            all.Add(this);
        }

        void OnDisable() => all.Remove(this);

        void OnDrawGizmosSelected() => Gizmos.DrawWireSphere(transform.position, radius);
    }
}

using System.Collections.Generic;
using UnityEngine;

namespace SpaceGame
{
    /// <summary>
    /// A sphere the ship can hit. Lives under the Universe object and must not move within it.
    /// Checked by ShipFlight directly, so no physics colliders have to be dragged around each frame.
    /// </summary>
    public class SpaceObstacle : MonoBehaviour
    {
        static readonly List<SpaceObstacle> all = new List<SpaceObstacle>();
        public static IReadOnlyList<SpaceObstacle> All => all;

        [Tooltip("Metres, in universe space (ignores this object's scale).")]
        public float radius = 10f;

        public Vector3 UniversePosition { get; private set; }

        void OnEnable()
        {
            Transform universe = GetComponentInParent<Universe>().transform;
            UniversePosition = universe.InverseTransformPoint(transform.position);
            all.Add(this);
        }

        void OnDisable() => all.Remove(this);

        void OnDrawGizmosSelected() => Gizmos.DrawWireSphere(transform.position, radius);
    }
}

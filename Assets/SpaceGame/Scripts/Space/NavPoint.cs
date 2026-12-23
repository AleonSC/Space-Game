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

        /// <summary>Metres from the ship, which always sits at the world origin.</summary>
        public float Distance => Mathf.Max(0f, transform.position.magnitude - surfaceRadius);

        void OnEnable() => all.Add(this);
        void OnDisable() => all.Remove(this);
    }
}

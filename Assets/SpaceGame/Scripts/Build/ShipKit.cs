using System;
using System.Collections.Generic;
using UnityEngine;

namespace SpaceGame
{
    [Serializable]
    public struct ItemColor
    {
        public string name;
        public Material fabric, accent;
    }

    /// <summary>
    /// What the ship is built from. The parts and the furniture are hidden children of this object, copied when needed.
    /// </summary>
    public class ShipKit : MonoBehaviour
    {
        [Header("Blocks, in the order of BlockColor")]
        public Material[] hull;
        public Material[] floor;
        [Tooltip("Of the light from light blocks.")]
        public Color[] lightColors;
        [Tooltip("For all light blocks. Copied and tinted.")]
        public Material light;
        public float lightGlow = 2.2f;
        public Material glass;

        [Header("Parts")]
        [Tooltip("In the order of ShipPart.All. Empty for the airlock, because there is only one.")]
        public GameObject[] parts;
        public LandingLeg leg;
        [Tooltip("Where the leg under the cockpit comes out.")]
        public GameObject noseHousing;

        [Header("Furniture")]
        public Fitting[] fittings;
        [Tooltip("The first is what they are made with.")]
        public ItemColor[] itemColors;

        [Header("While building")]
        public Material ghostMaterial;
        public Material blockedMaterial;

        Dictionary<string, Fitting> byId;

        public Fitting Find(string id)
        {
            if (byId == null)
            {
                byId = new Dictionary<string, Fitting>();
                foreach (Fitting fitting in fittings) byId.Add(fitting.id, fitting);
            }
            return id != null && byId.TryGetValue(id, out Fitting found) ? found : null;
        }
    }
}

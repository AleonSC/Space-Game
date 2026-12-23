using System;
using System.Collections.Generic;
using UnityEngine;

namespace SpaceGame
{
    [Serializable]
    public struct WallStyle
    {
        public string name;
        public Material wall, dark, accent;
    }

    [Serializable]
    public struct FloorStyle
    {
        public string name;
        public Material floor;
    }

    [Serializable]
    public struct LightStyle
    {
        public string name;
        public Color light;
        [ColorUsage(false, true)] public Color strip;
    }

    [Serializable]
    public struct ItemColor
    {
        public string name;
        public Material fabric, accent;
    }

    /// <summary>
    /// The parts that rooms are put together from. The parts are hidden children of this object, copied when needed.
    /// </summary>
    public class ShipKit : MonoBehaviour
    {
        [Header("Rooms")]
        [Tooltip("Floor, ceiling, light and the tether spot on the roof.")]
        public GameObject shell;
        [Tooltip("The right side of a room, in the order of WallKind.")]
        public GameObject[] sides;
        [Tooltip("The front of a room with space behind it: closed, and with a window.")]
        public GameObject[] ends;
        [Tooltip("The front of a room with another room behind it, in the order of WallKind. There is no window.")]
        public GameObject[] partitions;
        public GameObject door;

        [Header("Furniture")]
        public Fitting[] fittings;

        [Header("Colours. The first of each is what the parts are made with.")]
        public WallStyle[] wallStyles;
        public FloorStyle[] floorStyles;
        public LightStyle[] lightStyles;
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

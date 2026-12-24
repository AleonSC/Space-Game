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
        [Tooltip("Closed, and with a window.")]
        public GameObject[] floors;
        [Tooltip("Closed, and with a window. With the light, and a tether spot on the roof.")]
        public GameObject[] ceilings;
        [Tooltip("The right side of a room, in the order of WallKind.")]
        public GameObject[] sides;
        [Tooltip("The front of a room with space behind it, in the order of WallKind. No doors.")]
        public GameObject[] ends;
        [Tooltip("The front of a room with another room behind it, in the order of WallKind. No windows.")]
        public GameObject[] partitions;
        public GameObject door;

        [Header("Attached to rooms")]
        public ShipEngine engine;
        [Tooltip("What an engine is attached with to a room in front of it, and to one on its right.")]
        public GameObject engineMountFront, engineMountSide;
        [Tooltip("To the left and to the right of a room.")]
        public GameObject leftWing, rightWing;
        [Tooltip("Where a leg comes out of the hull.")]
        public GameObject gearHousing;
        public LandingLeg leg;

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
        [Tooltip("The edges of a box of 1 m, to show a place on the ship.")]
        public Renderer marker;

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

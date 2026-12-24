using System.Collections.Generic;
using UnityEngine;

namespace SpaceGame
{
    /// <summary>
    /// What a new room starts with. Everything can be changed afterwards.
    /// The way in is on the left, or at the front and back, so those places are kept free.
    /// </summary>
    public sealed class RoomPreset
    {
        const float Left = 90f, Right = -90f, Front = 180f, Back = 0f; // the wall something has its back to

        public readonly string name;
        /// <summary>The walls on the left and the right where there is no other room.</summary>
        public readonly WallKind outside;
        public readonly int wallStyle, floorStyle, lightStyle;
        public readonly List<FittingData> fittings = new List<FittingData>();

        RoomPreset(string name, WallKind outside, int wall, int floor, int light,
            params (string item, float x, float y, float z, float turn, int color)[] items)
        {
            this.name = name;
            this.outside = outside;
            wallStyle = wall;
            floorStyle = floor;
            lightStyle = light;
            foreach (var (item, x, y, z, turn, color) in items)
                fittings.Add(new FittingData { item = item, position = new Vector3(x, y, z), turn = turn, color = color });
        }

        public static RoomPreset Find(string name) => System.Array.Find(All, preset => preset.name == name);

        public static readonly RoomPreset[] All =
        {
            new RoomPreset("Empty room", WallKind.Window, 0, 0, 0),
            new RoomPreset("Quarters", WallKind.Window, 2, 3, 1,
                ("rug", 0f, 0f, 0f, Left, 4), ("bed", 1.5f, 0f, -0.5f, Left, 0), ("locker", 1.75f, 0f, 1.05f, Right, 0),
                ("desk", -1.34f, 0f, -1.2f, Back, 0), ("desklamp", -1.75f, 0.76f, -1.3f, Back, 0),
                ("tallplant", -1.68f, 0f, 1.24f, Front, 0), ("picture", -1.3f, 1.5f, -1.55f, Back, 0)),
            new RoomPreset("Lounge", WallKind.Window, 6, 4, 1,
                ("rug", 0.4f, 0f, 0f, Left, 4), ("sofa", 1.57f, 0f, -0.1f, Right, 2), ("table", 0.5f, 0f, 0f, Left, 0),
                ("tallplant", 1.7f, 0f, 1.25f, Right, 0), ("lamp", 1.78f, 0f, -1.3f, Right, 0),
                ("aquarium", -1.32f, 0f, -1.32f, Back, 0), ("armchair", -1.5f, 0f, 1.14f, Front, 2)),
            new RoomPreset("Kitchen", WallKind.Window, 4, 5, 0,
                ("counter", 1.62f, 0f, 0f, Right, 0), ("plant", 1.7f, 0.92f, 1.2f, Right, 0), ("fridge", -1.55f, 0f, -1.19f, Back, 0),
                ("shelves", -1.36f, 0f, 1.34f, Front, 0), ("table", 0f, 0f, 0f, Back, 0),
                ("stool", 0f, 0f, -0.6f, Back, 3), ("stool", 0f, 0f, 0.6f, Back, 3)),
            new RoomPreset("Garden", WallKind.Window, 3, 2, 3,
                ("growrack", 1.75f, 0f, -0.77f, Right, 0), ("growrack", 1.75f, 0f, 0.77f, Right, 0),
                ("planter", -1.45f, 0f, -1.33f, Back, 0), ("tallplant", -1.68f, 0f, 1.24f, Front, 0),
                ("tallplant", -1f, 0f, 1.24f, Front, 0)),
            new RoomPreset("Workshop", WallKind.Wall, 1, 1, 0,
                ("workstation", 1.6f, 0f, -0.65f, Right, 0), ("servers", 1.62f, 0f, 0.6f, Right, 0), ("crate", 1.65f, 0f, 1.24f, Right, 0),
                ("crate", 1.65f, 0.6f, 1.24f, Right, 1), ("locker", -1.5f, 0f, -1.3f, Back, 0),
                ("barrel", -1.7f, 0f, 1.25f, Front, 0), ("barrel", -1.1f, 0f, 1.25f, Front, 0)),
            new RoomPreset("Med bay", WallKind.Window, 0, 5, 0,
                ("medbed", 1.57f, 0f, -0.5f, Left, 1), ("locker", 1.75f, 0f, 1.05f, Right, 1),
                ("desk", -1.34f, 0f, -1.2f, Back, 1), ("monitor", -1.34f, 0.76f, -1.35f, Back, 0),
                ("tallplant", -1.68f, 0f, 1.24f, Front, 0)),
            new RoomPreset("Storage", WallKind.Wall, 1, 0, 0,
                ("shelves", 1.8f, 0f, -0.93f, Right, 0), ("shelves", 1.8f, 0f, 0.29f, Right, 0), ("crate", 1.65f, 0f, 1.23f, Right, 0),
                ("crate", 1.65f, 0.6f, 1.23f, Right, 0), ("locker", -1.5f, 0f, -1.3f, Back, 0), ("barrel", -1.7f, 0f, 1.25f, Front, 0),
                ("crate", -1.05f, 0f, 1.24f, Front, 1)),
            new RoomPreset("Observatory", WallKind.Panorama, 2, 1, 2,
                ("holotable", 0f, 0f, 0f, Back, 0), ("armchair", 1.58f, 0f, -0.75f, Right, 0), ("armchair", 1.58f, 0f, 0.75f, Right, 0),
                ("servers", -1.6f, 0f, -1.17f, Back, 0), ("globe", -1.65f, 0f, 1.2f, Front, 0)),
            new RoomPreset("Drone bay", WallKind.Window, 1, 1, 0,
                ("drone", 1.36f, 0f, -0.35f, Right, 0), ("servers", 1.62f, 0f, 1.04f, Right, 0), ("locker", -1.5f, 0f, -1.3f, Back, 0),
                ("crate", -1.65f, 0f, 1.24f, Front, 0), ("crate", -1.65f, 0.6f, 1.24f, Front, 1), ("barrel", -1.05f, 0f, 1.25f, Front, 0)),
            new RoomPreset("Engine room", WallKind.Window, 1, 0, 0,
                ("repair", 1.68f, 0f, 0.85f, Right, 0), ("reactor", 1.32f, 0f, -0.75f, Right, 0), ("tanks", -1.32f, 0f, -1.22f, Back, 0),
                ("barrel", -1.7f, 0f, 1.25f, Front, 0), ("barrel", -1.1f, 0f, 1.25f, Front, 1),
                ("lightswitch", 0.82f, 1.25f, 1.68f, Front, 0))
        };
    }
}

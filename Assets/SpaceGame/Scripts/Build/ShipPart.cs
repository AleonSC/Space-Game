using System;
using UnityEngine;

namespace SpaceGame
{
    /// <summary>A ready-made part of the ship that takes up a box of cells.</summary>
    [Serializable]
    public sealed class PartData
    {
        public string part;
        [Tooltip("The lowest one on every axis.")]
        public Vector3Int cell;
        [Tooltip("Quarter turns to the right. For a tether spot the side it points to.")]
        public int turn;

        public ShipPart Type => ShipPart.Find(part);
        public CellBox Box => new CellBox(cell, Type.Size(turn));
    }

    /// <summary>The kinds of ready-made parts. How they look is in the <see cref="ShipKit"/>.</summary>
    public sealed class ShipPart
    {
        /// <summary>The side the hatch is on, for each turn.</summary>
        static readonly int[] HatchSides = { Side.Left, Side.Front, Side.Right, Side.Back };

        public readonly string id, name, use;
        /// <summary>Goes into a wall, so it takes the place of blocks.</summary>
        public readonly bool cuts;
        /// <summary>Compared with a normal engine.</summary>
        public readonly float thrust;
        /// <summary>In blocks.</summary>
        public readonly int weight;
        readonly Vector3Int size;

        ShipPart(string id, string name, Vector3Int size, int weight, string use, bool cuts = false, float thrust = 0f)
        {
            this.id = id;
            this.name = name;
            this.size = size;
            this.weight = weight;
            this.use = use;
            this.cuts = cuts;
            this.thrust = thrust;
        }

        public static readonly ShipPart
            Door = new ShipPart("door", "Door", new Vector3Int(2, 4, 1), 4, "in a wall", true),
            Airlock = new ShipPart("airlock", "Airlock", new Vector3Int(5, 7, 5), 90, "in an outer wall. There is only one", true),
            Engine = new ShipPart("engine", "Engine", new Vector3Int(4, 4, 6), 50, "on the hull, with free space behind it", false, 1f),
            SmallEngine = new ShipPart("thruster", "Small engine", new Vector3Int(2, 2, 3), 8, "on the hull, with free space behind it", false, 0.25f),
            Leg = new ShipPart("leg", "Landing leg", new Vector3Int(2, 1, 2), 8, "under the ship"),
            Tether = new ShipPart("tether", "Tether spot", Vector3Int.one, 0, "on the outside, for spacewalks");

        /// <summary>In the order they are in the kit.</summary>
        public static readonly ShipPart[] All = { Door, Airlock, Engine, SmallEngine, Leg, Tether };

        public static ShipPart Find(string id) => Array.Find(All, part => part.id == id);

        public Vector3Int Size(int turn) => cuts && turn % 2 == 1 ? new Vector3Int(size.z, size.y, size.x) : size;

        public int Turns => this == Tether ? 6 : this == Airlock ? 4 : this == Door ? 2 : 1;

        /// <summary>The side of the ship that the hatch of an airlock is on.</summary>
        public static int HatchSide(int turn) => HatchSides[turn];

        public static int TurnForHatch(int side) => Array.IndexOf(HatchSides, side);

        /// <summary>Where the origin of the model goes, and which way it is turned.</summary>
        public void Place(PartData data, out Vector3 position, out Quaternion rotation)
        {
            CellBox box = data.Box;
            position = box.Middle;
            rotation = Quaternion.identity;
            if (this == Tether)
            {
                // On the block behind it
                Vector3 outward = Side.Out[data.turn];
                position -= outward * (BlockGrid.Cell * 0.5f);
                rotation = Quaternion.LookRotation(Side.Axis(data.turn) == 2 ? Vector3.up : Vector3.forward, outward);
                return;
            }
            rotation = Quaternion.Euler(0f, data.turn * 90f, 0f);
            if (this == Door)
            {
                position.y = box.min.y * BlockGrid.Cell; // on the floor
            }
            else if (this == Airlock)
            {
                // On its floor, in the doorway to the ship
                position -= (Vector3)Side.Out[HatchSide(data.turn)] * (size.x * BlockGrid.Cell * 0.5f);
                position.y = (box.min.y + 1) * BlockGrid.Cell;
            }
        }

        /// <summary>The cells that nothing can be built in while the part is there. Can be empty.</summary>
        public CellBox KeepFree(PartData data)
        {
            CellBox box = data.Box, limits = BlockGrid.Limits;
            int bottom = limits.min.y;
            if (this == Leg) return new CellBox(box.min.x, bottom, box.min.z, box.size.x, box.min.y - bottom, box.size.z);
            if (thrust > 0f)
            {
                int length = box.size.z;
                return new CellBox(box.min.x, box.min.y, box.min.z - length, box.size.x, box.size.y, length);
            }
            if (this != Airlock) return default;

            // From the hatch outwards for the way to a station, and down for the ramp
            int side = HatchSide(data.turn), axis = Side.Axis(side);
            var free = new CellBox(box.min.x, bottom, box.min.z, box.size.x, box.min.y + box.size.y - bottom, box.size.z);
            Vector3Int low = free.min, high = free.min + free.size;
            if (side % 2 == 0)
            {
                low[axis] = high[axis];
                high[axis] = limits.min[axis] + limits.size[axis];
            }
            else
            {
                high[axis] = low[axis];
                low[axis] = limits.min[axis];
            }
            return new CellBox(low, high - low);
        }
    }
}

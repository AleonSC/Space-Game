using UnityEngine;

namespace SpaceGame
{
    /// <summary>What a block of the ship is. The numbers are saved.</summary>
    public enum BlockKind : byte { None = 0, Hull = 1, Floor = 2, Glass = 3, Light = 4, Slope = 5, Ladder = 6 }

    /// <summary>What is in one cell of the ship.</summary>
    public struct Block
    {
        public const int Colors = 16;

        public BlockKind kind;
        /// <summary>For a slope which one of <see cref="Slope.All"/>, for a ladder the side of the cell it hangs on.</summary>
        public byte turn;
        /// <summary>The colour of each side: 4 bits each, in the order of <see cref="Side"/>.</summary>
        public uint paint;

        public Block(BlockKind kind, int color, int turn = 0)
        {
            this.kind = kind;
            this.turn = (byte)turn;
            paint = (uint)color * 0x111111u;
        }

        public bool Empty => kind == BlockKind.None;
        public bool IsCube => kind >= BlockKind.Hull && kind <= BlockKind.Light;
        /// <summary>The player can't walk through it.</summary>
        public bool Solid => IsCube || kind == BlockKind.Slope;

        /// <summary>A whole side is there, so neither air nor light goes past it.</summary>
        public bool Closes(int side) => IsCube || kind == BlockKind.Slope && (Slope.All[turn].a == side || Slope.All[turn].b == side);

        public int Color(int side) => (int)(paint >> (side * 4)) & 15;

        public Block Painted(int side, int color)
        {
            Block copy = this;
            copy.paint = paint & ~(15u << (side * 4)) | (uint)color << (side * 4);
            return copy;
        }

        public bool Same(Block other) => kind == other.kind && turn == other.turn && paint == other.paint;
    }

    /// <summary>The six sides of a cell. A side and the one across from it only differ in the last bit.</summary>
    public static class Side
    {
        public const int Right = 0, Left = 1, Up = 2, Down = 3, Front = 4, Back = 5;

        public static readonly Vector3Int[] Out =
        {
            new Vector3Int(1, 0, 0), new Vector3Int(-1, 0, 0), new Vector3Int(0, 1, 0),
            new Vector3Int(0, -1, 0), new Vector3Int(0, 0, 1), new Vector3Int(0, 0, -1)
        };

        public static int Opposite(int side) => side ^ 1;
        /// <summary>0, 1 or 2 for X, Y or Z.</summary>
        public static int Axis(int side) => side >> 1;
        public static int Of(int axis, bool positive) => axis * 2 + (positive ? 0 : 1);

        /// <summary>The side that a direction points to the most.</summary>
        public static int Towards(Vector3 direction)
        {
            int axis = 0;
            for (int i = 1; i < 3; i++)
                if (Mathf.Abs(direction[i]) > Mathf.Abs(direction[axis])) axis = i;
            return Of(axis, direction[axis] > 0f);
        }

        /// <summary>The same, but level.</summary>
        public static int LevelTowards(Vector3 direction) => Towards(new Vector3(direction.x, 0f, direction.z));
    }

    /// <summary>
    /// Half a cube, cut from edge to edge. Its shape is given by the two sides that are left whole.
    /// The cut runs along the axis that neither of them faces.
    /// </summary>
    public readonly struct Slope
    {
        public readonly int a, b;

        Slope(int a, int b)
        {
            this.a = a;
            this.b = b;
        }

        /// <summary>The first four stand on the floor, the next four hang from the ceiling, the last four are upright. The order is saved.</summary>
        public static readonly Slope[] All =
        {
            new Slope(Side.Down, Side.Front), new Slope(Side.Down, Side.Right), new Slope(Side.Down, Side.Back), new Slope(Side.Down, Side.Left),
            new Slope(Side.Up, Side.Front), new Slope(Side.Up, Side.Right), new Slope(Side.Up, Side.Back), new Slope(Side.Up, Side.Left),
            new Slope(Side.Front, Side.Right), new Slope(Side.Right, Side.Back), new Slope(Side.Back, Side.Left), new Slope(Side.Left, Side.Front)
        };

        /// <summary>The one with these two whole sides, or -1.</summary>
        public static int Find(int a, int b)
        {
            for (int i = 0; i < All.Length; i++)
                if (All[i].a == a && All[i].b == b || All[i].a == b && All[i].b == a) return i;
            return -1;
        }

        public int Axis => 3 - Side.Axis(a) - Side.Axis(b);
        /// <summary>From the middle of the cell into the block. Not normalized.</summary>
        public Vector3 Inward => (Vector3)Side.Out[a] + Side.Out[b];
        /// <summary>The slanted side has the colour of this one.</summary>
        public int Painted => Side.Opposite(a);
    }
}

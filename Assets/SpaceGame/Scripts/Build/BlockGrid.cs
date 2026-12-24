using System;
using System.Collections.Generic;
using UnityEngine;

namespace SpaceGame
{
    /// <summary>A box of cells.</summary>
    public struct CellBox
    {
        public Vector3Int min, size;

        public CellBox(Vector3Int min, Vector3Int size)
        {
            this.min = min;
            this.size = size;
        }

        public CellBox(int x, int y, int z, int width, int height, int length) : this(new Vector3Int(x, y, z), new Vector3Int(width, height, length)) { }

        /// <summary>From one corner to the other, whichever is lower.</summary>
        public static CellBox Between(Vector3Int a, Vector3Int b)
        {
            Vector3Int low = Vector3Int.Min(a, b);
            return new CellBox(low, Vector3Int.Max(a, b) - low + Vector3Int.one);
        }

        public Vector3Int Max => min + size - Vector3Int.one;
        public Vector3 Middle => ((Vector3)min + (Vector3)size * 0.5f) * BlockGrid.Cell;
        public Bounds Bounds => new Bounds(Middle, (Vector3)size * BlockGrid.Cell);

        public bool Contains(Vector3Int cell) =>
            cell.x >= min.x && cell.y >= min.y && cell.z >= min.z &&
            cell.x < min.x + size.x && cell.y < min.y + size.y && cell.z < min.z + size.z;

        public IEnumerable<Vector3Int> Cells
        {
            get
            {
                for (int z = 0; z < size.z; z++)
                    for (int y = 0; y < size.y; y++)
                        for (int x = 0; x < size.x; x++) yield return min + new Vector3Int(x, y, z);
            }
        }
    }

    /// <summary>
    /// All blocks of the ship. Cells are half a metre. Cell (0, 0, 0) starts at the origin of the ship, which is on the
    /// floor of the cockpit.
    /// </summary>
    public sealed class BlockGrid
    {
        /// <summary>Metres.</summary>
        public const float Cell = 0.5f;
        /// <summary>The ship can't get larger than this.</summary>
        public static readonly CellBox Limits = new CellBox(-24, -18, -60, 48, 38, 76);

        readonly Block[] blocks = new Block[Limits.size.x * Limits.size.y * Limits.size.z];
        List<(Vector3Int cell, Block before)> changes;

        /// <summary>How many solid blocks there are.</summary>
        public int Count { get; private set; }

        public Block this[Vector3Int cell]
        {
            get => Limits.Contains(cell) ? blocks[Index(cell)] : default;
            set
            {
                if (!Limits.Contains(cell)) return;
                int index = Index(cell);
                Block before = blocks[index];
                if (before.Same(value)) return;
                changes?.Add((cell, before));
                if (before.Solid) Count--;
                if (value.Solid) Count++;
                blocks[index] = value;
            }
        }

        static int Index(Vector3Int cell)
        {
            Vector3Int offset = cell - Limits.min;
            return offset.x + Limits.size.x * (offset.y + Limits.size.y * offset.z);
        }

        public static Vector3Int CellAt(Vector3 place) =>
            new Vector3Int(Mathf.FloorToInt(place.x / Cell), Mathf.FloorToInt(place.y / Cell), Mathf.FloorToInt(place.z / Cell));

        public static Vector3 Middle(Vector3Int cell) => ((Vector3)cell + Vector3.one * 0.5f) * Cell;

        public static Vector3 Corner(Vector3Int cell) => (Vector3)cell * Cell;

        // ---------------------------------------------------------------- Undo

        /// <summary>From now on, remembers what was there before a change.</summary>
        public void Record() => changes = new List<(Vector3Int, Block)>();

        public List<(Vector3Int cell, Block before)> StopRecording()
        {
            List<(Vector3Int, Block)> result = changes;
            changes = null;
            return result;
        }

        /// <summary>Puts back what was there, the last change first.</summary>
        public void Revert(List<(Vector3Int cell, Block before)> steps)
        {
            for (int i = steps.Count - 1; i >= 0; i--) this[steps[i].cell] = steps[i].before;
        }

        /// <summary>The box around everything that is there. Empty if there is nothing.</summary>
        public CellBox Extent()
        {
            Vector3Int low = Limits.Max, high = Limits.min;
            foreach (var (cell, _) in All)
            {
                low = Vector3Int.Min(low, cell);
                high = Vector3Int.Max(high, cell);
            }
            return low.x > high.x ? default : CellBox.Between(low, high);
        }

        public IEnumerable<(Vector3Int cell, Block block)> All
        {
            get
            {
                for (int i = 0; i < blocks.Length; i++)
                {
                    if (blocks[i].Empty) continue;
                    int layer = i / Limits.size.x;
                    yield return (Limits.min + new Vector3Int(i % Limits.size.x, layer % Limits.size.y, layer / Limits.size.y), blocks[i]);
                }
            }
        }

        // ---------------------------------------------------------------- Saving

        /// <summary>
        /// The limits, then runs of the same block: how many (7 bits per byte), what it is, and its colours.
        /// </summary>
        public string Pack()
        {
            var bytes = new List<byte>();
            foreach (Vector3Int part in new[] { Limits.min, Limits.size })
                for (int i = 0; i < 3; i++) bytes.Add((byte)(sbyte)part[i]);
            for (int i = 0; i < blocks.Length;)
            {
                Block block = blocks[i];
                int count = 1;
                while (i + count < blocks.Length && blocks[i + count].Same(block)) count++;
                i += count;
                for (; count > 127; count >>= 7) bytes.Add((byte)(count & 127 | 128));
                bytes.Add((byte)count);
                bytes.Add((byte)((int)block.kind | block.turn << 3));
                if (block.Empty) continue;
                for (int shift = 0; shift < 24; shift += 8) bytes.Add((byte)(block.paint >> shift));
            }
            return Convert.ToBase64String(bytes.ToArray());
        }

        /// <summary>Returns null if the text is damaged.</summary>
        public static BlockGrid Unpack(string text)
        {
            try
            {
                byte[] bytes = Convert.FromBase64String(text);
                int next = 0;
                var box = new CellBox((sbyte)bytes[0], (sbyte)bytes[1], (sbyte)bytes[2], bytes[3], bytes[4], bytes[5]);
                next = 6;
                var grid = new BlockGrid();
                int total = box.size.x * box.size.y * box.size.z;
                for (int i = 0; i < total;)
                {
                    int count = 0;
                    for (int shift = 0; ; shift += 7)
                    {
                        byte part = bytes[next++];
                        count |= (part & 127) << shift;
                        if (part < 128) break;
                    }
                    if (count <= 0 || i + count > total) return null;
                    var block = new Block { kind = (BlockKind)(bytes[next] & 7), turn = (byte)(bytes[next] >> 3) };
                    next++;
                    if (block.Empty)
                    {
                        i += count;
                        continue;
                    }
                    if (block.kind > BlockKind.Ladder || block.kind == BlockKind.Slope && block.turn >= Slope.All.Length ||
                        block.kind == BlockKind.Ladder && block.turn >= 6) return null;
                    for (int shift = 0; shift < 24; shift += 8) block.paint |= (uint)bytes[next++] << shift;
                    for (; count > 0; count--, i++)
                    {
                        int layer = i / box.size.x;
                        grid[box.min + new Vector3Int(i % box.size.x, layer % box.size.y, layer / box.size.y)] = block;
                    }
                }
                return grid;
            }
            catch (Exception error) when (error is FormatException || error is IndexOutOfRangeException || error is ArgumentNullException)
            {
                return null;
            }
        }
    }
}

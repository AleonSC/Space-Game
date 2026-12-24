using System;
using System.Collections.Generic;
using UnityEngine;

namespace SpaceGame
{
    /// <summary>A piece of furniture.</summary>
    [Serializable]
    public sealed class FittingData
    {
        public string item;
        [Tooltip("In ship space.")]
        public Vector3 position;
        [Tooltip("Degrees. At 0 its back is to the rear of the ship.")]
        public float turn;
        public int color;
        [Tooltip("Placed with clipping on, where it would not fit or have nothing to stand on. It stays where it is.")]
        public bool free;

        public FittingData Copy() => (FittingData)MemberwiseClone();
    }

    /// <summary>What a cell without a block is used for.</summary>
    public enum CellUse : byte { Free, Cockpit, Part, KeepFree }

    /// <summary>The colours of blocks by number, as in the kit.</summary>
    public enum BlockColor { White, Silver, Grey, Graphite, Black, Red, Orange, Yellow, Sand, Brown, Green, Moss, Teal, Blue, Midnight, Purple }

    /// <summary>
    /// What the ship is built of: blocks, ready-made parts, furniture and neon strips. This is what gets saved.
    /// The cockpit is always there, and everything else is built around it.
    /// </summary>
    public sealed class ShipPlan
    {
        /// <summary>The back wall of the cockpit (m).</summary>
        public const float CockpitRear = 2f;
        /// <summary>Of the frame around the door in that wall (m), from its middle and from the floor.</summary>
        public const float CockpitDoorWidth = 0.7f, CockpitDoorHeight = 2.35f;
        /// <summary>From one deck to the next, in cells. The ceiling of a deck is the floor of the next one.</summary>
        public const int DeckHeight = 6;
        /// <summary>One engine moves this many blocks at full speed.</summary>
        public const int BlocksPerEngine = 700;
        const int CurrentVersion = 3, CockpitWeight = 250;

        /// <summary>The cells of the cockpit, which gets smaller towards the front.</summary>
        public static readonly CellBox[] Cockpit = { new CellBox(-5, -1, 4, 10, 7, 5), new CellBox(-4, -1, 9, 8, 6, 4), new CellBox(-2, -1, 13, 4, 3, 2) };
        /// <summary>For the leg under the nose.</summary>
        static readonly CellBox NoseLeg = new CellBox(-1, BlockGrid.Limits.min.y, 8, 2, -1 - BlockGrid.Limits.min.y, 3);
        public static readonly Vector3 NoseHip = new Vector3(0f, -0.5f, 4.7f);

        public readonly BlockGrid grid;
        public readonly List<PartData> parts = new List<PartData>();
        public readonly List<FittingData> fittings = new List<FittingData>();
        public readonly List<StripData> strips = new List<StripData>();
        readonly Dictionary<Vector3Int, CellUse> uses = new Dictionary<Vector3Int, CellUse>();

        ShipPlan(BlockGrid grid)
        {
            this.grid = grid;
            PartsChanged();
        }

        // ---------------------------------------------------------------- Cells

        public CellUse UseOf(Vector3Int cell) => uses.TryGetValue(cell, out CellUse use) ? use : CellUse.Free;

        /// <summary>Call it after changing the list of parts.</summary>
        public void PartsChanged()
        {
            uses.Clear();
            Mark(NoseLeg, CellUse.KeepFree);
            foreach (PartData part in parts) Mark(part.Type.KeepFree(part), CellUse.KeepFree);
            foreach (PartData part in parts) Mark(part.Box, CellUse.Part);
            foreach (CellBox box in Cockpit) Mark(box, CellUse.Cockpit);

            void Mark(CellBox box, CellUse use)
            {
                foreach (Vector3Int cell in box.Cells) uses[cell] = use;
            }
        }

        /// <summary>Where no air gets through, besides the blocks.</summary>
        public IEnumerable<CellBox> Sealed
        {
            get
            {
                foreach (CellBox box in Cockpit) yield return box;
                foreach (PartData part in parts)
                    if (part.Type.cuts) yield return part.Box;
            }
        }

        public PartData PartAt(Vector3Int cell) => parts.Find(part => part.Box.Contains(cell));

        public PartData Airlock => parts.Find(part => part.Type == ShipPart.Airlock);

        /// <summary>The way out of the airlock, which has to stay free at all times.</summary>
        public bool IsHatchWay(Vector3Int cell) => Airlock is PartData airlock && airlock.Type.KeepFree(airlock).Contains(cell);

        /// <summary>Nobody can walk through it. The passage of a door does not count.</summary>
        public bool IsSolid(Vector3Int cell)
        {
            if (grid[cell].Solid) return true;
            CellUse use = UseOf(cell);
            return use == CellUse.Cockpit || use == CellUse.Part && PartAt(cell).Type is ShipPart type && type != ShipPart.Door && type != ShipPart.Tether;
        }

        /// <summary>The door at the back of the cockpit works: there is a floor behind it and nothing in the way.</summary>
        public bool CockpitDoor
        {
            get
            {
                for (int x = -1; x <= 0; x++)
                {
                    if (!grid[new Vector3Int(x, -1, 3)].Closes(Side.Up)) return false;
                    for (int y = 0; y < 4; y++)
                        if (IsSolid(new Vector3Int(x, y, 3))) return false;
                }
                return true;
            }
        }

        /// <summary>In the wall at the back of the cockpit, beside or over the door.</summary>
        public bool IsCockpitBack(Vector3 point)
        {
            Vector3Int cell = BlockGrid.CellAt(point);
            return cell.z == Cockpit[0].min.z && UseOf(cell) == CellUse.Cockpit && (Mathf.Abs(point.x) > CockpitDoorWidth || point.y > CockpitDoorHeight);
        }

        /// <summary>The way out of the cockpit. The back wall of the cockpit is there already.</summary>
        public static bool IsInFrontOfCockpit(Vector3Int cell) => cell.z == 3 && cell.x >= -4 && cell.x <= 3 && cell.y >= 0 && cell.y <= 4;

        // ---------------------------------------------------------------- Parts

        /// <summary>Why a part can't go here, or null.</summary>
        /// <param name="clipping">It can go through blocks and other parts, and into the space that they need. Not through doors, or in front of the hatch.</param>
        public string Problem(PartData data, bool clipping = false)
        {
            ShipPart type = data.Type;
            CellBox box = data.Box, free = type.KeepFree(data);
            foreach (Vector3Int cell in box.Cells)
            {
                if (!BlockGrid.Limits.Contains(cell)) return "The ship can't get any larger here";
                PartData there = PartAt(cell);
                // Building an airlock moves the one that is there.
                bool through = clipping && !type.cuts && (there == null || !there.Type.cuts);
                if (there != null && !through && !(type == ShipPart.Airlock && there.Type == type)) return $"There is already {Article(there.Type.name)} here";
                CellUse use = UseOf(cell);
                if (use == CellUse.Cockpit) return "The cockpit is in the way";
                if (use == CellUse.KeepFree && there == null && !IsOwnSpace(cell, type) && (!clipping || type != ShipPart.Airlock && IsHatchWay(cell))) return "This space has to stay free";
                if (!type.cuts && !through && !grid[cell].Empty) return "There is no space here";
            }
            if (!IsAttached(data)) return type == ShipPart.Leg ? "Goes under the ship" : type.cuts ? "Goes into a wall" : "Goes onto the hull";
            if (clipping && type != ShipPart.Airlock) return null;

            foreach (Vector3Int cell in free.Cells)
                if (!grid[cell].Empty || UseOf(cell) == CellUse.Cockpit || UseOf(cell) == CellUse.Part && !(type == ShipPart.Airlock && PartAt(cell).Type == type))
                    return type == ShipPart.Airlock ? "The hatch needs free space in front of it and below" :
                        type == ShipPart.Leg ? "There has to be nothing below a leg" : "There has to be nothing behind an engine";
            return null;
        }

        /// <summary>There is something of the ship that holds it.</summary>
        bool IsAttached(PartData data)
        {
            CellBox box = data.Box;
            foreach (Vector3Int cell in box.Cells)
            {
                if (!data.Type.cuts && grid[cell].Solid) return true; // goes through it
                for (int side = 0; side < 6; side++)
                {
                    if (data.Type == ShipPart.Leg && side != Side.Up || data.Type == ShipPart.Tether && side != Side.Opposite(data.turn)) continue;
                    Vector3Int next = cell + Side.Out[side];
                    if (!box.Contains(next) && (grid[next].Closes(Side.Opposite(side)) || UseOf(next) == CellUse.Cockpit)) return true;
                }
            }
            return false;
        }

        /// <summary>Removes parts and ladders that nothing holds any more. The names of the parts are added to <paramref name="removed"/>.</summary>
        public void Tidy(List<string> removed)
        {
            for (int i = parts.Count - 1; i >= 0; i--)
            {
                if (IsAttached(parts[i])) continue;
                removed.Add(parts[i].Type.name);
                parts.RemoveAt(i);
                PartsChanged();
            }
            var loose = new List<Vector3Int>();
            foreach (var (cell, block) in grid.All)
                if (block.kind == BlockKind.Ladder && !grid[cell + Side.Out[block.turn]].Closes(Side.Opposite(block.turn))) loose.Add(cell);
            foreach (Vector3Int cell in loose) grid[cell] = default;
        }

        bool IsOwnSpace(Vector3Int cell, ShipPart type)
        {
            if (type != ShipPart.Airlock || NoseLeg.Contains(cell)) return false;
            return !parts.Exists(part => part.Type != type && part.Type.KeepFree(part).Contains(cell));
        }

        static string Article(string name) => ("aeiou".IndexOf(char.ToLower(name[0])) >= 0 ? "an " : "a ") + name.ToLower();

        /// <summary>Check with <see cref="Problem"/> first.</summary>
        public void Add(PartData data)
        {
            if (data.Type == ShipPart.Airlock && Airlock != null)
            {
                Remove(Airlock);
                // The wall that this closed can be in front of the new hatch
                foreach (Vector3Int cell in data.Type.KeepFree(data).Cells) grid[cell] = default;
            }
            if (data.Type.cuts)
                foreach (Vector3Int cell in data.Box.Cells) grid[cell] = default;
            parts.Add(data);
            PartsChanged();
        }

        /// <summary>Closes the wall again if there was a door or an airlock in it.</summary>
        public void Remove(PartData data)
        {
            parts.Remove(data);
            PartsChanged();
            if (!data.Type.cuts) return;

            CellBox wall = data.Box;
            int axis = data.turn % 2 == 0 ? 2 : 0; // across a door
            if (data.Type == ShipPart.Airlock)
            {
                // Only the wall it was in, not the way out
                int side = ShipPart.HatchSide(data.turn);
                axis = Side.Axis(side);
                if (side % 2 == 1) wall.min[axis] += wall.size[axis] - 1;
                wall.size[axis] = 1;
            }
            Block like = Beside(wall, axis);
            foreach (Vector3Int cell in wall.Cells)
                if (grid[cell].Empty && UseOf(cell) == CellUse.Free) grid[cell] = like;
        }

        /// <summary>A block in the wall around an opening, to close it with more of the same.</summary>
        Block Beside(CellBox opening, int across)
        {
            foreach (Vector3Int cell in opening.Cells)
                for (int side = 0; side < 6; side++)
                {
                    if (Side.Axis(side) == across || side == Side.Down) continue;
                    Block next = grid[cell + Side.Out[side]];
                    if (next.kind == BlockKind.Hull) return next;
                }
            return new Block(BlockKind.Hull, (int)BlockColor.White);
        }

        // ---------------------------------------------------------------- What the ship can do

        public float Thrust
        {
            get
            {
                float thrust = 0f;
                foreach (PartData part in parts) thrust += part.Type.thrust;
                return thrust;
            }
        }

        /// <summary>0 to 1. Less than 1 if there are too few engines for all the blocks.</summary>
        public float Power => Mathf.Clamp01(Thrust * BlocksPerEngine / Mathf.Max(1f, grid.Count));

        /// <summary>Where the legs come out of the hull. There is one under the nose as soon as there are others.</summary>
        public List<Vector3> Hips()
        {
            var hips = new List<Vector3>();
            foreach (PartData part in parts)
                if (part.Type == ShipPart.Leg) hips.Add(part.Box.Middle + Vector3.down * (BlockGrid.Cell * 0.5f));
            if (hips.Count > 0) hips.Insert(0, NoseHip);
            return hips;
        }

        /// <summary>Why the ship can't stand on its legs, or null.</summary>
        public string LandingProblem
        {
            get
            {
                List<Vector3> feet = Hips();
                if (feet.Count == 0) return "The ship has no landing legs";
                Vector3 middle = CenterOfMass();
                // Balanced if there is no direction in which all feet are on the other side
                for (int i = 0; i < 72; i++)
                {
                    Vector3 direction = Quaternion.Euler(0f, i * 5f, 0f) * Vector3.forward;
                    if (!feet.TrueForAll(foot => Vector3.Dot(foot - middle, direction) < 0.1f)) continue;
                    return $"The ship would tip over {Towards(direction)}. Add a landing leg there";
                }
                return null;
            }
        }

        static string Towards(Vector3 direction)
        {
            string lengthwise = direction.z > 0.38f ? "to the front" : direction.z < -0.38f ? "to the back" : "";
            string across = direction.x > 0.38f ? "to the right" : direction.x < -0.38f ? "to the left" : "";
            return lengthwise == "" ? across : lengthwise;
        }

        Vector3 CenterOfMass()
        {
            Vector3 sum = new Vector3(0f, 1f, 4.5f) * CockpitWeight;
            float weight = CockpitWeight;
            foreach (var (cell, block) in grid.All)
            {
                if (!block.Solid) continue;
                sum += BlockGrid.Middle(cell);
                weight++;
            }
            foreach (PartData part in parts)
            {
                sum += part.Box.Middle * part.Type.weight;
                weight += part.Type.weight;
            }
            return sum / weight;
        }

        // ---------------------------------------------------------------- Ships to start with

        /// <summary>Just the cockpit.</summary>
        public static ShipPlan Bare() => new ShipPlan(new BlockGrid());

        /// <summary>The blocks of an empty room: floor, walls and a ceiling with lights.</summary>
        public static IEnumerable<(Vector3Int cell, Block block)> Room(CellBox box, int color)
        {
            Vector3Int last = box.size - Vector3Int.one;
            foreach (Vector3Int cell in box.Cells)
            {
                Vector3Int at = cell - box.min;
                bool wall = at.x == 0 || at.z == 0 || at.x == last.x || at.z == last.z;
                if (at.y == 0 && !wall) yield return (cell, new Block(BlockKind.Floor, (int)BlockColor.Grey).Painted(Side.Down, color));
                else if (at.y == last.y && !wall && IsLamp(at.x, box.size.x) && IsLamp(at.z, box.size.z)) yield return (cell, new Block(BlockKind.Light, 0));
                else if (wall || at.y == 0 || at.y == last.y) yield return (cell, new Block(BlockKind.Hull, color));
            }

            // Every 2 m, starting from the middle
            static bool IsLamp(int place, int size) => Mathf.Repeat(place - (size - 1) / 2 + 1, 4) < 1f || size <= 4 && place == 1;
        }

        /// <summary>A simple ship with everything it needs.</summary>
        public static ShipPlan Standard()
        {
            const int white = (int)BlockColor.White, dark = (int)BlockColor.Graphite, orange = (int)BlockColor.Orange;
            ShipPlan plan = Bare();
            BlockGrid grid = plan.grid;
            var body = new CellBox(-5, -1, -14, 10, 7, 18);
            foreach (Vector3Int cell in body.Cells)
            {
                Vector3Int at = cell - body.min;
                bool side = at.x == 0 || at.x == 9, end = at.z == 0 || at.z == 9, top = at.y == 6, bottom = at.y == 0;
                if (!side && !end && !top && !bottom) continue;
                Block block = bottom && !side && !end ? new Block(BlockKind.Floor, (int)BlockColor.Grey) : new Block(BlockKind.Hull, white);
                // The long edges are cut off
                if (side && (top || bottom)) block = new Block(BlockKind.Slope, top ? white : dark, Slope.Find(top ? Side.Down : Side.Up, at.x == 0 ? Side.Right : Side.Left));
                if (side && at.y == 1) block = block.Painted(at.x == 0 ? Side.Left : Side.Right, orange);
                if (at.z == 9 && !side && !top && !bottom) block = new Block(BlockKind.Hull, (int)BlockColor.Silver);
                grid[cell] = block.Painted(Side.Down, bottom ? dark : block.Color(Side.Down));
            }
            Fill(new CellBox(4, 2, -3, 1, 2, 6), new Block(BlockKind.Glass, 0));
            foreach (int x in new[] { -5, 4 }) Fill(new CellBox(x, 2, -11, 1, 2, 4), new Block(BlockKind.Glass, 0));
            Fill(new CellBox(-2, 5, -10, 4, 1, 2), new Block(BlockKind.Glass, 0));
            foreach (int z in new[] { -12, -7, -3, 1 }) Fill(new CellBox(-1, 5, z, 2, 1, 1), new Block(BlockKind.Light, 0));

            // Fins, sloping at the front
            foreach (int side in new[] { -1, 1 })
                for (int i = 0; i < 4; i++)
                {
                    int x = side < 0 ? -6 - i : 5 + i;
                    int color = i == 3 ? orange : dark;
                    Fill(new CellBox(x, 1, -14, 1, 1, 5 - i), new Block(BlockKind.Hull, color));
                    grid[new Vector3Int(x, 1, -9 - i)] = new Block(BlockKind.Slope, color, Slope.Find(Side.Down, Side.Back));
                }

            Part(ShipPart.Airlock, -9, -1, -2, 0);
            Part(ShipPart.Door, -1, 0, -5, 0);
            Part(ShipPart.Engine, -5, 0, -20, 0);
            Part(ShipPart.Engine, 1, 0, -20, 0);
            Part(ShipPart.Leg, -4, -2, -13, 0);
            Part(ShipPart.Leg, 2, -2, -13, 0);
            Part(ShipPart.Tether, -1, 6, 1, Side.Up);
            Part(ShipPart.Tether, -1, 6, -7, Side.Up);
            Part(ShipPart.Tether, 0, -2, -4, Side.Down);
            Part(ShipPart.Tether, 5, 4, -5, Side.Right);
            Part(ShipPart.Tether, -6, 4, -6, Side.Left);

            const float left = 90f, right = -90f, front = 180f, back = 0f; // the wall it has its back to
            Item("rug", 0.4f, 0f, 0f, left, 4);
            Item("sofa", 1.57f, 0f, -0.2f, right, 2);
            Item("tallplant", 1.7f, 0f, 1.65f, right, 0);
            Item("lamp", 1.78f, 0f, -1.75f, right, 0);
            Item("galley", -1.3f, 0f, -1.64f, back, 0);
            Item("locker", -1.5f, 0f, 1.75f, front, 0);
            Item("bunks", -1.5f, 0f, -3.65f, left, 0);
            Item("repair", 1.68f, 0f, -3.9f, right, 0);
            Item("reactor", -1.45f, 0f, -5.95f, back, 0);
            Item("drone", 0.75f, 0f, -6.02f, back, 0);
            Item("lightswitch", 0.9f, 1.25f, -2.5f, front, 0);
            return plan;

            void Fill(CellBox box, Block block)
            {
                foreach (Vector3Int cell in box.Cells) grid[cell] = block;
            }

            void Part(ShipPart type, int x, int y, int z, int turn) => plan.Add(new PartData { part = type.id, cell = new Vector3Int(x, y, z), turn = turn });

            void Item(string id, float x, float y, float z, float turn, int color) =>
                plan.fittings.Add(new FittingData { item = id, position = new Vector3(x, y, z), turn = turn, color = color });
        }

        // ---------------------------------------------------------------- Saving

        [Serializable]
        sealed class Record
        {
            public int version;
            public string blocks;
            public List<PartData> parts;
            public List<FittingData> fittings;
            public List<StripData> strips;
        }

        public string ToJson() => JsonUtility.ToJson(new Record { version = CurrentVersion, blocks = grid.Pack(), parts = parts, fittings = fittings, strips = strips });

        /// <summary>Everything except the blocks, for undo.</summary>
        public string ListsToJson() => JsonUtility.ToJson(new Record { parts = parts, fittings = fittings, strips = strips });

        public void ListsFromJson(string json) => Take(JsonUtility.FromJson<Record>(json));

        void Take(Record record)
        {
            parts.Clear();
            parts.AddRange(record.parts);
            fittings.Clear();
            fittings.AddRange(record.fittings);
            strips.Clear();
            strips.AddRange(record.strips);
            PartsChanged();
        }

        /// <summary>Returns null if the text is damaged, or if it is a ship from before they were built of blocks.</summary>
        public static ShipPlan FromJson(string json, ShipKit kit, out bool old)
        {
            old = false;
            Record record;
            try
            {
                record = JsonUtility.FromJson<Record>(json);
            }
            catch (ArgumentException)
            {
                return null;
            }
            if (record == null) return null;
            old = record.version < CurrentVersion;
            BlockGrid grid = old ? null : BlockGrid.Unpack(record.blocks);
            if (grid == null) return null;

            record.parts ??= new List<PartData>();
            record.fittings ??= new List<FittingData>();
            record.strips ??= new List<StripData>(); // from before there was neon
            record.parts.RemoveAll(part => part.Type == null || part.turn < 0 || part.turn >= part.Type.Turns);
            record.fittings.RemoveAll(item => kit.Find(item.item) == null);
            foreach (FittingData item in record.fittings) item.color = Mathf.Clamp(item.color, 0, kit.itemColors.Length - 1);
            var plan = new ShipPlan(grid);
            plan.fittings.AddRange(record.fittings);
            Bounds limits = BlockGrid.Limits.Bounds;
            plan.strips.AddRange(record.strips.FindAll(strip => strip.side >= 0 && strip.side < 6 && strip.Length > 0.01f && limits.Contains(strip.from) && limits.Contains(strip.to)));
            foreach (PartData part in record.parts)
                if (plan.Problem(part, true) == null) plan.Add(part);
            return plan;
        }
    }
}

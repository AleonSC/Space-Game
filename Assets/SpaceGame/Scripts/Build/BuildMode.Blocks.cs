using System.Collections.Generic;
using UnityEngine;

namespace SpaceGame
{
    /// <summary>Blocks, whole rooms of them, and paint. A click is for one block, holding and dragging is for an area.</summary>
    public partial class BuildMode
    {
        enum Drag { None, Build, Remove, Paint, Room, Neon }

        const float ClickSeconds = 0.16f;  // a drag takes longer
        const int LongestDrag = 40;        // cells
        const int RoomWidth = 10, RoomLength = 10, LowestRoom = 5, HighestRoom = 25;

        /// <summary>The colour each kind of block was last built with.</summary>
        readonly int[] colors = { 0, (int)BlockColor.White, (int)BlockColor.Grey, 0, (int)BlockColor.White, (int)BlockColor.White, (int)BlockColor.Silver };
        /// <summary>Changes blocks that are already there, instead of adding some.</summary>
        bool swap;
        /// <summary>Chosen by hand, or -1.</summary>
        int slopeTurn = -1;

        Drag drag;
        Vector3Int dragStart, dragEnd;
        int dragSide, dragAxis;
        float dragTime;
        Block dragBlock;
        int roomHeight = 7;
        readonly List<(Vector3Int cell, Block block)> area = new List<(Vector3Int, Block)>();

        // ---------------------------------------------------------------- One block

        void WorkOnBlock(Target target)
        {
            if (!target.any)
            {
                Prompt = "";
                preview.Hide();
                return;
            }
            Vector3Int cell = target.hit.cell;
            Block block = Plan.grid[cell];
            if (block.Empty)
            {
                Prompt = outside.Active ? "#The cockpit\nBuild onto its back" : "#Cockpit wall\nBuild here to make the ship larger";
                preview.Hide();
                return;
            }
            Select(cell, block);
            Prompt = $"#{Name(block)}\n{Control.Remove.Key()} remove{(block.kind == BlockKind.Glass ? "" : ColourKey)}    {Control.Pick.Key()} take the same";
            if (GameInput.PickPressed) Pick(block);
            else if (GameInput.PaintPressed && block.kind != BlockKind.Glass) Paint(cell, block);
            else TryRemove(target);
        }

        void Select(Vector3Int cell, Block block)
        {
            area.Clear();
            area.Add((cell, block));
            preview.ShowBlocks(area, false);
        }

        static string Name(Block block)
        {
            string kind = block.kind == BlockKind.Glass || block.kind == BlockKind.Ladder ? block.kind.ToString() : $"{block.kind} block";
            return block.kind == BlockKind.Glass ? kind : $"{kind}: {((BlockColor)block.Color(Side.Up)).ToString().ToLower()}";
        }

        void Paint(Vector3Int cell, Block block)
        {
            int next = (block.Color(Side.Up) + 1) % Block.Colors;
            Change(plan => plan.grid[cell] = new Block(block.kind, next, block.turn));
        }

        void Pick(Block block)
        {
            EmptyHand();
            TakeInHand(tools.Find(tool => tool.block == block.kind));
            colors[(int)block.kind] = block.Color(Side.Up);
            swap = false;
            if (block.kind == BlockKind.Slope) slopeTurn = block.turn;
            sound.Play();
        }

        void TryRemove(Target target)
        {
            if (GameInput.RemovePressed && target.any && !Plan.grid[target.hit.cell].Empty) StartDrag(Drag.Remove, target.hit.cell, target.hit.side, Side.Axis(target.hit.side));
        }

        void WorkWithBlock(Target target)
        {
            BlockKind kind = held.block;
            if (kind != BlockKind.Ladder && GameInput.SwapPressed) swap = !swap;
            if (GameInput.PaintPressed && kind != BlockKind.Glass) colors[(int)kind] = (colors[(int)kind] + 1) % Block.Colors;
            if (GameInput.PickPressed && target.any && !Plan.grid[target.hit.cell].Empty)
            {
                Pick(Plan.grid[target.hit.cell]);
                return;
            }
            if (kind == BlockKind.Slope && GameInput.TurnPressed && target.any) slopeTurn = (TurnFor(target) + 1) % Slope.All.Length;

            string name = Name(MakeBlock(target));
            string keys = (kind == BlockKind.Slope ? TurnKey : "") + (kind == BlockKind.Glass ? "" : ColourKey) +
                          (kind == BlockKind.Ladder ? "" : $"    {Control.Swap.Key()} {(swap ? "add" : "swap")} instead") + RemoveKey;
            if (!target.any)
            {
                Prompt = $"#{name}\nLook at the ship{keys}";
                preview.Hide();
                return;
            }

            Block block = MakeBlock(target);
            Vector3Int cell = swap || Clipping && Plan.grid[target.hit.cell].Empty && Plan.PartAt(target.hit.cell) != null ? target.hit.cell : target.hit.before;
            string problem = Problem(cell, block);
            bool clips = problem != null && !Clipping && Clips(cell, block);
            area.Clear();
            area.Add((cell, block));
            preview.ShowBlocks(area, problem != null);
            Prompt = $"#{name}\n{problem ?? $"{Control.Place.Key()} {(swap ? "swap" : "build")}, hold for an area"}{(clips ? ClipKey : "")}{keys}";
            if (GameInput.PlacePressed && problem == null)
            {
                // Along floors and roofs, and along a surface that is changed. From the end of a wall straight on.
                bool along = swap || Side.Axis(target.hit.side) == 1;
                StartDrag(Drag.Build, cell, target.hit.side, along ? Side.Axis(target.hit.side) : Side.Axis(Side.Towards(target.direction)));
                dragBlock = block;
            }
            else
            {
                TryRemove(target);
            }
        }

        Block MakeBlock(Target target)
        {
            int turn = held.block == BlockKind.Slope ? TurnFor(target) : 0;
            if (held.block == BlockKind.Ladder)
                turn = target.any && Side.Axis(target.hit.side) != 1 ? Side.Opposite(target.hit.side) : Side.LevelTowards(target.direction);
            return new Block(held.block, colors[(int)held.block], turn);
        }

        /// <summary>Slopes go up away from the player, and fill the corner they are built in.</summary>
        int TurnFor(Target target)
        {
            if (slopeTurn >= 0) return slopeTurn;
            int away = Side.LevelTowards(target.direction);
            if (!target.any) return Slope.Find(Side.Down, away);
            int side = target.hit.side;
            if (side == Side.Up) return Slope.Find(Side.Down, away);
            if (side == Side.Down) return Slope.Find(Side.Up, away);
            bool upper = Mathf.Repeat(target.hit.point.y / BlockGrid.Cell, 1f) > 0.5f;
            return Slope.Find(upper ? Side.Up : Side.Down, Side.Opposite(side));
        }

        /// <summary>Why a block can't be here, or null.</summary>
        string Problem(Vector3Int cell, Block block)
        {
            Block there = Plan.grid[cell];
            if (swap)
            {
                if (there.Empty) return Plan.PartAt(cell) != null ? "Remove the part first" : "The cockpit stays as it is";
                return there.Same(block) ? "It is like this already" : null;
            }
            if (!BlockGrid.Limits.Contains(cell)) return "The ship can't get any larger here";
            switch (Plan.UseOf(cell))
            {
                case CellUse.Cockpit: return "There is no space here";
                case CellUse.Part when !Clipping || Plan.PartAt(cell).Type.cuts: return "There is no space here";
                case CellUse.KeepFree when !Clipping || Plan.IsHatchWay(cell): return "This space has to stay free";
            }
            if (!there.Empty) return "There is a block here already";
            if (block.kind == BlockKind.Ladder) return Plan.grid[cell + Side.Out[block.turn]].Closes(Side.Opposite(block.turn)) ? null : "Goes on a wall";
            if (!Clipping && Space.IsFurnished(cell)) return "There is furniture in the way";
            return ShipSpace.IsOn(cell, structure.PlayerFeet) ? "You are standing here" : null;
        }

        /// <summary>It would be possible with clipping on.</summary>
        bool Clips(Vector3Int cell, Block block)
        {
            Clipping = true;
            bool possible = Problem(cell, block) == null;
            Clipping = false;
            return possible;
        }

        // ---------------------------------------------------------------- Paint

        void WorkWithPaint(Target target)
        {
            Vector3Int cell = target.hit.cell;
            Block block = target.any ? Plan.grid[cell] : default;
            string keys = $"{Control.Colour.Key()} next colour{CancelKey}";
            if (GameInput.PaintPressed) TakeInHand(tools[(chosen - held.paint) + (held.paint + 1) % Block.Colors]);
            if (block.Empty || block.kind == BlockKind.Glass)
            {
                Prompt = $"#Paint: {held.label.ToLower()}\n{(block.kind == BlockKind.Glass ? "Glass has no colour" : "Look at a block")}    {keys}";
                preview.Hide();
                return;
            }
            Select(cell, block);
            Prompt = $"#Paint: {held.label.ToLower()}\n{Control.Place.Key()} paint this side, hold for an area    {keys}";
            if (GameInput.PlacePressed) StartDrag(Drag.Paint, cell, target.hit.side, Side.Axis(target.hit.side));
            else TryRemove(target);
        }

        static Block Painted(Block block, int side, int color)
        {
            if (block.kind == BlockKind.Light || block.kind == BlockKind.Ladder) return new Block(block.kind, color, block.turn);
            if (block.kind == BlockKind.Slope && !block.Closes(side) && Side.Axis(side) != Slope.All[block.turn].Axis) side = Slope.All[block.turn].Painted;
            return block.Painted(side, color);
        }

        // ---------------------------------------------------------------- Dragging

        void StartDrag(Drag kind, Vector3Int cell, int side, int axis)
        {
            drag = kind;
            dragStart = dragEnd = cell;
            dragSide = side;
            dragAxis = axis;
            dragTime = 0f;
        }

        void StopDragging()
        {
            drag = Drag.None;
            area.Clear();
        }

        void KeepDragging(Target target)
        {
            if (GameInput.CancelPressed)
            {
                StopDragging();
                preview.Hide();
                return;
            }
            dragTime += Time.deltaTime;
            if (drag == Drag.Room)
            {
                DragRoom(target);
                return;
            }
            if (drag == Drag.Neon)
            {
                DrawNeon(target);
                return;
            }
            if (GameInput.TurnPressed) dragAxis = (dragAxis + 1) % 3;
            if (dragTime > ClickSeconds) dragEnd = PointOnPlane(target, dragEnd);
            CollectArea();
            preview.ShowBlocks(area, drag == Drag.Remove);
            Vector3Int size = CellBox.Between(dragStart, dragEnd).size;
            int width = dragAxis == 0 ? size.z : size.x, height = dragAxis == 1 ? size.z : size.y;
            string what = drag == Drag.Build ? swap ? "Swap" : "Build" : drag.ToString();
            Prompt = $"#{what}: {width} x {height}\nRelease {(drag == Drag.Remove ? Control.Remove : Control.Place).Key()} when done    {Control.Turn.Key()} {(dragAxis == 1 ? "upright" : "flat or across")}{CancelKey}";

            if (drag == Drag.Remove ? GameInput.RemoveHeld : GameInput.PlaceHeld) return;
            var changes = new List<(Vector3Int cell, Block block)>(area);
            bool remove = drag == Drag.Remove, paint = drag == Drag.Paint;
            int side = dragSide, color = held != null ? held.paint : 0;
            StopDragging();
            preview.Hide();
            Change(plan =>
            {
                foreach (var (cell, block) in changes)
                    plan.grid[cell] = remove ? default : paint ? Painted(block, side, color) : block;
            });
        }

        /// <summary>The cell the player points at, in the same layer as where the drag began.</summary>
        Vector3Int PointOnPlane(Target target, Vector3Int otherwise)
        {
            float along = target.direction[dragAxis];
            if (Mathf.Abs(along) < 0.02f) return otherwise;
            float distance = (BlockGrid.Middle(dragStart)[dragAxis] - target.eye[dragAxis]) / along;
            if (distance <= 0f || distance > OutsideReach * 1.5f) return otherwise;
            Vector3Int cell = BlockGrid.CellAt(target.eye + target.direction * distance);
            for (int i = 0; i < 3; i++) cell[i] = i == dragAxis ? dragStart[i] : Mathf.Clamp(cell[i], dragStart[i] - LongestDrag, dragStart[i] + LongestDrag);
            return Vector3Int.Max(BlockGrid.Limits.min, Vector3Int.Min(BlockGrid.Limits.Max, cell));
        }

        void CollectArea()
        {
            area.Clear();
            foreach (Vector3Int cell in CellBox.Between(dragStart, dragEnd).Cells)
            {
                Block there = Plan.grid[cell];
                if (drag != Drag.Build)
                {
                    if (!there.Empty && (drag == Drag.Remove || there.kind != BlockKind.Glass)) area.Add((cell, there));
                }
                else if (Problem(cell, dragBlock) == null)
                {
                    area.Add((cell, dragBlock));
                }
            }
        }

        // ---------------------------------------------------------------- Rooms

        void WorkWithRoom(Target target)
        {
            if (GameInput.PaintPressed) colors[(int)BlockKind.Hull] = (colors[(int)BlockKind.Hull] + 1) % Block.Colors;
            CellBox box = StandardRoom(target, out Vector3Int start, out int side);
            CollectRoom(box);
            preview.ShowBlocks(area, area.Count == 0);
            Prompt = $"#Room: {((BlockColor)colors[(int)BlockKind.Hull]).ToString().ToLower()}, {Describe(box)}\n{Control.Place.Key()} build, hold to draw the floor plan{ColourKey}{CancelKey}";
            if (GameInput.PlacePressed)
            {
                StartDrag(Drag.Room, start, side, 1);
                area.Clear();
            }
            else
            {
                TryRemove(target);
            }
        }

        static string Describe(CellBox box) => $"{box.size.x * BlockGrid.Cell:0.#} x {box.size.z * BlockGrid.Cell:0.#} m, {box.size.y * BlockGrid.Cell:0.#} m high";

        /// <summary>
        /// The room for a single click: away from the wall that the player looks at, which the rooms share.
        /// Its floor is at the height of one of the decks, or on the block below.
        /// </summary>
        CellBox StandardRoom(Target target, out Vector3Int start, out int side)
        {
            Vector3Int deck(Vector3Int cell) => new Vector3Int(cell.x, Mathf.FloorToInt((cell.y + 1f) / ShipPlan.DeckHeight) * ShipPlan.DeckHeight - 1, cell.z);
            side = Side.LevelTowards(target.direction);
            if (!target.any)
            {
                // In free space, at the height of the cockpit
                float fall = (0f - target.eye.y) / target.direction.y;
                float distance = fall > 0f && fall < OutsideReach ? fall : 12f;
                start = deck(BlockGrid.CellAt(target.eye + target.direction * distance));
                start.y = -1;
            }
            else if (Side.Axis(target.hit.side) == 1)
            {
                start = target.hit.cell;
                if (target.hit.side == Side.Down) start.y -= roomHeight - 1;
            }
            else
            {
                bool wall = Plan.grid[target.hit.cell].Solid;
                start = deck(wall ? target.hit.cell : target.hit.before);
                // From inside it goes to the other side of the wall
                side = outside.Active || !wall ? target.hit.side : Side.Opposite(target.hit.side);
                if (Plan.UseOf(target.hit.cell) == CellUse.Cockpit)
                {
                    start = new Vector3Int(0, -1, 3);
                    side = Side.Back;
                }
            }

            Vector3Int size = Side.Axis(side) == 0 ? new Vector3Int(RoomLength, roomHeight, RoomWidth) : new Vector3Int(RoomWidth, roomHeight, RoomLength);
            Vector3Int min = start - new Vector3Int(size.x / 2, 0, size.z / 2);
            int axis = Side.Axis(side);
            min[axis] = side % 2 == 0 ? start[axis] : start[axis] - size[axis] + 1;
            return new CellBox(min, size);
        }

        void DragRoom(Target target)
        {
            int wheel = GameInput.NextItem;
            if (wheel != 0) roomHeight = Mathf.Clamp(roomHeight - wheel, LowestRoom, HighestRoom);
            bool clicked = dragTime <= ClickSeconds;
            CellBox box = clicked ? StandardRoom(target, out _, out _) : DrawnRoom(target);
            bool large = box.size.x >= 3 && box.size.z >= 3;
            CollectRoom(box);
            preview.ShowBlocks(area, !large);
            Prompt = $"#Room: {Describe(box)}\n{(large ? $"Release {Control.Place.Key()} to build" : "Drag to make it larger")}    [Wheel] height{CancelKey}";
            if (GameInput.PlaceHeld) return;

            var changes = new List<(Vector3Int cell, Block block)>(area);
            StopDragging();
            preview.Hide();
            if (!large) return;
            Change(plan =>
            {
                foreach (var (cell, block) in changes) plan.grid[cell] = block;
            });
        }

        CellBox DrawnRoom(Target target)
        {
            // Where the player points at on its floor. Looking up, as far away as it can be.
            float fall = ((dragStart.y + 1) * BlockGrid.Cell - target.eye.y) / target.direction.y;
            var level = new Vector3(target.direction.x, 0f, target.direction.z);
            float farthest = LongestDrag * BlockGrid.Cell;
            Vector3 point = fall > 0f && fall * level.magnitude < farthest ? target.eye + target.direction * fall : target.eye + level.normalized * farthest;
            Vector3Int end = BlockGrid.CellAt(point);
            end.x = Mathf.Clamp(end.x, dragStart.x - LongestDrag, dragStart.x + LongestDrag);
            end.z = Mathf.Clamp(end.z, dragStart.z - LongestDrag, dragStart.z + LongestDrag);
            end.y = dragStart.y + roomHeight - 1;
            dragEnd = end;
            return CellBox.Between(dragStart, end);
        }

        /// <summary>The blocks that are not there yet.</summary>
        void CollectRoom(CellBox box)
        {
            area.Clear();
            bool swapping = swap;
            swap = false;
            foreach (var (cell, block) in ShipPlan.Room(box, colors[(int)BlockKind.Hull]))
                if (!ShipPlan.IsInFrontOfCockpit(cell) && Problem(cell, block) == null) area.Add((cell, block));
            swap = swapping;
        }
    }
}

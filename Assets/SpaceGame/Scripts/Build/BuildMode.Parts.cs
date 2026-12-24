using System;
using System.Collections.Generic;
using UnityEngine;

namespace SpaceGame
{
    /// <summary>Doors, engines and other ready-made parts.</summary>
    public partial class BuildMode
    {
        /// <summary>The part that is being moved, or null.</summary>
        PartData movedPart;

        void WorkOnPart(PartData part)
        {
            ShowPart(part, null);
            Prompt = $"#{part.Type.name}\n{Control.Place.Key()} move{RemoveKey}";
            if (GameInput.PlacePressed)
            {
                movedPart = part;
                TakeInHand(tools.Find(tool => tool.part == part.Type));
                sound.Play();
            }
            else if (GameInput.RemovePressed)
            {
                preview.Hide();
                Change(plan => plan.Remove(part));
            }
        }

        void WorkWithPart(Target target)
        {
            ShipPart type = held.part;
            string keys = movedPart != null ? RemoveKey + PutBackKey : CancelKey;
            if (movedPart != null && GameInput.RemovePressed)
            {
                PartData gone = movedPart;
                EmptyHand();
                Change(plan => plan.Remove(gone));
                return;
            }
            if (!target.any)
            {
                Prompt = $"#{type.name}\nGoes {type.use}{keys}";
                preview.Hide();
                return;
            }

            PartData place = FindPlace(type, target.hit, out string problem);
            ShowPart(place, problem);
            bool clips = problem != null && !Clipping && Plan.Problem(place, true) == null;
            Prompt = $"#{type.name}\n{problem ?? $"{Control.Place.Key()} place"}{(clips ? ClipKey : "")}{keys}";
            if (!GameInput.PlacePressed || problem != null) return;
            PartData old = movedPart;
            bool keep = old == null && type != ShipPart.Airlock;
            if (!keep) EmptyHand();
            Change(plan =>
            {
                if (old != null) plan.Remove(old);
                plan.Add(place);
            });
        }

        /// <summary>The best place for a part near what the player looks at. If there is none, says why.</summary>
        PartData FindPlace(ShipPart type, ShipSpace.Hit hit, out string problem)
        {
            if (movedPart != null)
            {
                // It is not in its own way
                Plan.parts.Remove(movedPart);
                Plan.PartsChanged();
            }
            PartData first = null;
            problem = null;
            foreach (PartData place in Places(type, hit))
            {
                string wrong = Plan.Problem(place, Clipping) ?? (IsOnPlayer(place) ? "You are standing here" : null);
                if (first == null)
                {
                    first = place;
                    problem = wrong;
                }
                if (wrong != null) continue;
                first = place;
                problem = null;
                break;
            }
            if (movedPart != null)
            {
                Plan.parts.Add(movedPart);
                Plan.PartsChanged();
            }
            return first;
        }

        bool IsOnPlayer(PartData part)
        {
            if (part.Type == ShipPart.Door || part.Type == ShipPart.Tether) return false;
            foreach (Vector3Int cell in part.Box.Cells)
                if (ShipSpace.IsOn(cell, structure.PlayerFeet)) return true;
            return false;
        }

        /// <summary>Exactly where the player looks first, then a little to the sides.</summary>
        IEnumerable<PartData> Places(ShipPart type, ShipSpace.Hit hit)
        {
            if (type.cuts)
            {
                int side = Side.Axis(hit.side) == 1 ? Side.Back : hit.side, across = Side.Axis(side) == 0 ? 2 : 0;
                int[] turns = type == ShipPart.Door ? new[] { Side.Axis(side) == 0 ? 1 : 0 }
                    : new[] { ShipPart.TurnForHatch(Side.Opposite(side)), ShipPart.TurnForHatch(side) };
                int floor = FloorBelow(hit.before);
                foreach (int aside in new[] { 0, 1, -1, 2, -2 })
                    foreach (int turn in turns)
                    {
                        Vector3Int size = type.Size(turn), cell = hit.cell;
                        cell[across] = Mathf.RoundToInt(hit.point[across] / BlockGrid.Cell - size[across] * 0.5f) + aside;
                        cell.y = type == ShipPart.Door ? floor : floor - 1;
                        // An airlock starts in the wall and goes out from there
                        if (type == ShipPart.Airlock && ShipPart.HatchSide(turn) % 2 == 1) cell[Side.Axis(side)] -= size[Side.Axis(side)] - 1;
                        yield return new PartData { part = type.id, cell = cell, turn = turn };
                    }
                yield break;
            }

            // Onto the surface. From inside the ship, on the other side of it.
            Vector3Int before = hit.before;
            int facing = hit.side;
            bool through = type == ShipPart.Leg ? facing != Side.Down : type == ShipPart.Tether ? !structure.Air.IsOpen(before) : facing == Side.Front;
            if (type == ShipPart.Leg && facing != Side.Up) through = false;
            if (through)
            {
                facing = Side.Opposite(facing);
                for (before = hit.cell; Plan.IsSolid(before) && BlockGrid.Limits.Contains(before);) before += Side.Out[facing];
            }
            int axis = Side.Axis(facing), one = (axis + 1) % 3, two = (axis + 2) % 3;
            Vector3Int measure = type.Size(0), start = before;
            if (facing % 2 == 1) start[axis] -= measure[axis] - 1;
            foreach (int other in new[] { one, two }) start[other] = Mathf.RoundToInt(hit.point[other] / BlockGrid.Cell - measure[other] * 0.5f);
            if (type == ShipPart.Tether) start = before;
            int turned = type == ShipPart.Tether ? facing : 0;
            int most = type == ShipPart.Tether ? 0 : 2;
            for (int reach = 0; reach <= most; reach++)
                for (int i = -reach; i <= reach; i++)
                    for (int j = -reach; j <= reach; j++)
                    {
                        if (Mathf.Max(Mathf.Abs(i), Mathf.Abs(j)) != reach) continue;
                        Vector3Int cell = start;
                        cell[one] += i;
                        cell[two] += j;
                        yield return new PartData { part = type.id, cell = cell, turn = turned };
                    }
        }

        /// <summary>The first cell above the floor under a cell.</summary>
        int FloorBelow(Vector3Int cell)
        {
            for (int down = 1; down <= 8; down++)
                if (Plan.grid[cell + Vector3Int.down * down].Closes(Side.Up)) return cell.y - down + 1;
            return Mathf.FloorToInt((float)cell.y / ShipPlan.DeckHeight) * ShipPlan.DeckHeight;
        }

        void ShowPart(PartData part, string problem)
        {
            GameObject original = Kit.parts[Array.IndexOf(ShipPart.All, part.Type)];
            if (original == null)
            {
                // The airlock: just its size, open where the hatch is
                area.Clear();
                CellBox box = part.Box;
                int hatch = ShipPart.HatchSide(part.turn), axis = Side.Axis(hatch), across = axis == 0 ? 2 : 0;
                foreach (Vector3Int cell in box.Cells)
                {
                    Vector3Int at = cell - box.min;
                    bool opening = at[across] >= 1 && at[across] <= 3 && at.y >= 1 && at.y <= 4;
                    if (!opening) area.Add((cell, new Block(BlockKind.Hull, 0)));
                }
                preview.ShowBlocks(area, problem != null);
                return;
            }
            part.Type.Place(part, out Vector3 position, out Quaternion rotation);
            preview.ShowModel(part.Type, position, rotation, problem != null, parent => Instantiate(original, parent).SetActive(true));
        }
    }
}

using System;
using System.Collections.Generic;
using UnityEngine;

namespace SpaceGame
{
    /// <summary>Furniture. It stands anywhere on the floor, or hangs on a wall.</summary>
    public partial class BuildMode
    {
        const float Grid = 0.1f, WallReach = 0.9f;
        /// <summary>With clipping on, everything can be placed more freely.</summary>
        const float ClipGrid = 0.05f;
        static readonly List<Vector2> Nudges = MakeNudges();

        /// <summary>The furniture that is being moved with what stands on it, or null.</summary>
        FittingData movedItem;
        List<FittingData> load;
        float turn;
        bool turnedByHand;
        int itemColor;

        float TurnStep => Clipping ? 15f : 45f;

        /// <summary>What is being moved is not in its own way.</summary>
        bool IsCounted(FittingData item) => item != movedItem && (load == null || !load.Contains(item));

        // ---------------------------------------------------------------- With empty hands

        void WorkOnFurniture(Target target)
        {
            FittingData item = target.item;
            Fitting type = Kit.Find(item.item);
            ShowItem(type, item.position, item.turn, false, item);
            Prompt = $"#{type.label}\n{Control.Place.Key()} move{KeysFor(type)}{RemoveKey}";

            if (GameInput.PlacePressed)
            {
                preview.Hide(); // it now has to show what stands on it too
                TakeInHand(tools.Find(tool => tool.fitting == type));
                movedItem = item;
                load = Space.OnTopOf(item);
                turn = item.turn;
                turnedByHand = true;
                itemColor = item.color;
                ShowOriginals(false);
                sound.Play();
            }
            else if (GameInput.TurnPressed && type.mount != Mount.Wall)
            {
                Turn(item, type);
            }
            else if (GameInput.PaintPressed && type.colored)
            {
                Change(plan => item.color = (item.color + 1) % Kit.itemColors.Length);
            }
            else if (GameInput.RemovePressed)
            {
                Remove(item);
            }
        }

        /// <summary>The keys that do something with this furniture.</summary>
        static string KeysFor(Fitting type) => (type.mount == Mount.Wall ? "" : TurnKey) + (type.colored ? ColourKey : "");

        void Turn(FittingData item, Fitting type)
        {
            List<FittingData> onTop = Space.OnTopOf(item);
            for (float step = TurnStep; step < 360f; step += TurnStep)
            {
                float next = Mathf.Repeat(item.turn + step, 360f);
                Vector3 position = Clipping ? item.position : Space.PushOut(type, item.position, next);
                if (!Clipping && !Space.Holds(type, position, next, item, onTop) || ShipSpace.IsOn(type, position, next, structure.PlayerFeet)) continue;
                Change(plan => Space.Move(item, position, next));
                return;
            }
            hud.ShowMessage("There is no room to turn it", 2f);
        }

        void Remove(FittingData item)
        {
            preview.Hide();
            Change(plan => plan.fittings.Remove(item));
        }

        // ---------------------------------------------------------------- With furniture in hand

        void WorkWithFurniture(Target target)
        {
            Fitting type = held.fitting;
            if (GameInput.TurnPressed && type.mount != Mount.Wall)
            {
                turn = Mathf.Repeat(Mathf.Round(turn / TurnStep + 1f) * TurnStep, 360f);
                turnedByHand = true;
            }
            if (GameInput.PaintPressed && type.colored) itemColor = (itemColor + 1) % Kit.itemColors.Length;

            string name = type.colored ? $"{type.label}: {Kit.itemColors[itemColor].name}" : type.label;
            string keys = KeysFor(type) + (movedItem == null ? CancelKey : RemoveKey + PutBackKey);
            if (movedItem != null && GameInput.RemovePressed)
            {
                FittingData item = movedItem;
                EmptyHand();
                Remove(item);
                return;
            }
            if (!target.any && target.item == null)
            {
                Prompt = $"#{name}\nGoes {(type.mount == Mount.Wall ? "on a wall" : "on the floor")}{keys}";
                preview.Hide();
                return;
            }

            bool fits = FindPlace(type, target, out Vector3 position);
            ShowItem(type, position, turn, !fits, movedItem);
            Prompt = $"#{name}\n{(fits ? $"{Control.Place.Key()} place" : Clipping ? "You are standing here" : (type.mount == Mount.Wall && Side.Axis(target.hit.side) == 1 ? "Goes on a wall" : "Does not fit here") + ClipKey)}{keys}";
            if (GameInput.PlacePressed && fits) Place(type, position);
        }

        /// <summary>Where the item in hand goes. Looks around a little if it does not fit exactly there.</summary>
        bool FindPlace(Fitting type, Target target, out Vector3 position)
        {
            if (Clipping)
            {
                position = ExactPlace(type, target);
                return !ShipSpace.IsOn(type, position, turn, structure.PlayerFeet);
            }
            bool onWall = type.mount == Mount.Wall;
            int side = target.hit.side, axis = Side.Axis(side);
            Vector3 point = target.any ? target.hit.point : target.itemPoint;
            bool onTop = false;
            if (onWall)
            {
                if (axis == 1) side = Side.Opposite(Side.LevelTowards(target.direction));
                axis = Side.Axis(side);
                turn = ShipSpace.TurnFrom(Side.Opposite(side));
                for (int i = 0; i < 3; i++)
                    if (i != axis) point[i] = Snap(point[i], Grid);
            }
            else
            {
                if (target.item != null)
                {
                    point = target.itemPoint + new Vector3(target.direction.x, 0f, target.direction.z) * 0.1f;
                    onTop = type.small && Kit.Find(target.item.item).mount == Mount.Floor;
                }
                else if (axis != 1)
                {
                    point += (Vector3)Side.Out[side] * 0.05f;
                }
                if (!onTop) point.y = FloorBelow(BlockGrid.CellAt(point + Vector3.up * (target.item == null && side == Side.Up ? 0.1f : -0.1f))) * BlockGrid.Cell;
                if (!turnedByHand)
                {
                    int wall = Space.NearestWall(point, WallReach);
                    if (wall >= 0) turn = ShipSpace.TurnFrom(wall);
                }
                point.x = Snap(point.x, Grid);
                point.z = Snap(point.z, Grid);
            }

            foreach (Vector2 nudge in Nudges)
            {
                Vector3 offset = !onWall ? new Vector3(nudge.x, 0f, nudge.y) : axis == 2 ? new Vector3(nudge.x, nudge.y, 0f) : new Vector3(0f, nudge.y, nudge.x);
                position = onWall || onTop ? point + offset : Space.PushOut(type, point + offset, turn);
                if (Space.Holds(type, position, turn, movedItem, load) && !ShipSpace.IsOn(type, position, turn, structure.PlayerFeet)) return true;
                if (onTop) break; // exactly there or not at all
            }
            position = onWall || onTop ? point : Space.PushOut(type, point, turn);
            return false;
        }

        /// <summary>
        /// Exactly where the player looks: on floors and on top of other furniture, against walls and ceilings at any
        /// height. Looking at the side of furniture, it goes through that.
        /// </summary>
        Vector3 ExactPlace(Fitting type, Target target)
        {
            bool onWall = type.mount == Mount.Wall;
            int side = target.hit.side;
            Vector3 point = target.hit.point;
            if (target.item != null && (!onWall || !target.any))
            {
                side = Side.Up;
                point = target.itemPoint;
                if (!target.onItem) point.y = target.item.position.y;
            }
            bool level = Side.Axis(side) != 1;
            if (onWall || level && !turnedByHand)
            {
                turn = ShipSpace.TurnFrom(level ? Side.Opposite(side) : Side.LevelTowards(target.direction));
            }
            else if (!turnedByHand)
            {
                int wall = Space.NearestWall(point, WallReach);
                if (wall >= 0) turn = ShipSpace.TurnFrom(wall);
            }
            for (int i = 0; i < 3; i++)
                if (i != Side.Axis(side)) point[i] = Snap(point[i], ClipGrid);
            return ShipSpace.Against(type, point, side, turn);
        }

        static List<Vector2> MakeNudges()
        {
            var nudges = new List<Vector2>();
            for (int x = -3; x <= 3; x++)
                for (int y = -3; y <= 3; y++)
                    if (x * x + y * y <= 9) nudges.Add(new Vector2(x, y) * Grid);
            nudges.Sort((a, b) => a.sqrMagnitude.CompareTo(b.sqrMagnitude));
            return nudges;
        }

        void Place(Fitting type, Vector3 position)
        {
            float facing = turn;
            int color = itemColor;
            if (movedItem == null)
            {
                // Keeps another one in hand
                Change(plan => plan.fittings.Add(new FittingData { item = type.id, position = position, turn = facing, color = color }));
                return;
            }
            FittingData moved = movedItem;
            EmptyHand();
            Change(plan =>
            {
                Space.Move(moved, position, facing);
                moved.color = color;
            });
        }

        void PutBack()
        {
            if (movedItem != null) ShowOriginals(true);
            movedItem = null;
            load = null;
        }

        void ShowOriginals(bool visible)
        {
            structure.Find(movedItem)?.gameObject.SetActive(visible);
            foreach (FittingData item in load) structure.Find(item)?.gameObject.SetActive(visible);
        }

        /// <param name="original">The furniture this is a preview of, to show what stands on it too. Null for something new.</param>
        void ShowItem(Fitting type, Vector3 position, float turn, bool blocked, FittingData original)
        {
            object what = original != null ? (original, load != null) : type;
            preview.ShowModel(what, position, Quaternion.Euler(0f, turn, 0f), blocked, parent =>
            {
                Add(type, Vector3.zero, 0f);
                if (original == null || load == null) return;
                foreach (FittingData item in load)
                {
                    FittingData copy = item.Copy();
                    ShipSpace.Carry(copy, original, Vector3.zero, 0f);
                    Add(Kit.Find(item.item), copy.position, copy.turn);
                }

                void Add(Fitting kind, Vector3 place, float angle)
                {
                    Fitting copy = Instantiate(kind, parent);
                    copy.transform.localPosition = place;
                    copy.transform.localRotation = Quaternion.Euler(0f, angle, 0f);
                }
            });
        }
    }
}

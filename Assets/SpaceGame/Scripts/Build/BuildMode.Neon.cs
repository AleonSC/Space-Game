using System.Collections.Generic;
using UnityEngine;

namespace SpaceGame
{
    /// <summary>Neon strips: lines drawn on walls, floors and ceilings, inside and outside.</summary>
    public partial class BuildMode
    {
        /// <summary>A shorter line is a click (m).</summary>
        const float ShortestLine = 0.1f;

        Vector3 lineStart, lineEnd;
        int lineSide;
        /// <summary>The strip that the line was started on, or null.</summary>
        StripData lineOn;
        /// <summary>A click makes a strip that goes up a wall, or across the floor.</summary>
        bool upright;
        /// <summary>The colour key is down. If the wheel was turned in that time, it mixed a colour.</summary>
        bool mixing, mixed;

        /// <summary>The wheel does not choose something else now.</summary>
        bool MixingColor => mixing && held != null && held.neon >= 0;

        void WorkOnStrip(StripData strip)
        {
            preview.ShowStrips(new List<StripData> { strip }, Kit.ghostMaterial, true);
            Prompt = $"#Neon: {NeonColor.Name(strip.color)}\n{Control.Remove.Key()} remove{ColourKey} of all that is joined    {Control.Pick.Key()} take the same";
            if (GameInput.PickPressed) PickNeon(strip);
            else if (GameInput.PaintPressed) Recolour(strip, NeonColor.Next(strip.color));
            else if (GameInput.RemovePressed) RemoveStrip(strip);
        }

        void RemoveStrip(StripData strip)
        {
            preview.Hide();
            Change(plan => plan.strips.Remove(strip));
        }

        void Recolour(StripData strip, int color)
        {
            List<StripData> joined = structure.Strips.Joined(strip);
            Change(plan =>
            {
                foreach (StripData one in joined) one.color = color;
            });
        }

        void PickNeon(StripData strip)
        {
            EmptyHand();
            BuildTool tool = tools.Find(one => one.neon == strip.color);
            if (tool == null)
            {
                tool = tools.Find(one => one.mixed);
                tool.neon = strip.color;
            }
            TakeInHand(tool);
            sound.Play();
        }

        // ---------------------------------------------------------------- With neon in hand

        void WorkWithNeon(Target target)
        {
            ChooseColor();
            if (GameInput.TurnPressed) upright = !upright;
            StripData there = target.strip;
            if (there != null && GameInput.PickPressed)
            {
                PickNeon(there);
                return;
            }
            if (there != null && GameInput.RemovePressed)
            {
                RemoveStrip(there);
                return;
            }

            string name = $"#Neon: {held.label.ToLower()}";
            string keys = $"{TurnKey}{ColourKey}, hold and [Wheel] for any{(there != null ? RemoveKey : "")}{CancelKey}";
            if (!target.any)
            {
                Prompt = $"{name}\nLook at a wall, a floor or a ceiling{keys}";
                preview.Hide();
                return;
            }
            int side = target.hit.side;
            Vector3 point = StripSpace.Snap(target.hit.point, side);
            bool recolours = there != null && there.color != held.neon;
            List<StripData> strips = recolours ? new List<StripData> { there } : Fitted(OneBlock(point, side, target.direction));
            preview.ShowStrips(strips, structure.neon.MaterialFor(held.neon), recolours);
            Prompt = $"{name}\n{(strips.Count == 0 ? "Goes on the flat side of a block" : $"{Control.Place.Key()} {(recolours ? "recolour all that is joined" : "build")}, hold for a line")}{keys}";
            if (!GameInput.PlacePressed || strips.Count == 0) return;
            drag = Drag.Neon;
            dragTime = 0f;
            lineStart = lineEnd = point;
            lineSide = side;
            lineOn = recolours ? there : null;
        }

        /// <summary>A press takes the next colour. While the key is down, the wheel goes through all there are.</summary>
        void ChooseColor()
        {
            if (GameInput.PaintPressed)
            {
                mixing = true;
                mixed = false;
            }
            if (!mixing) return;
            if (GameInput.PaintHeld)
            {
                int steps = GameInput.NextItem;
                if (steps == 0) return;
                BuildTool own = tools.Find(tool => tool.mixed);
                own.neon = NeonColor.Turn(held.neon, steps);
                TakeInHand(own);
                mixed = true;
                return;
            }
            mixing = false;
            if (!mixed) TakeInHand(tools.Find(tool => tool.neon == NeonColor.Next(held.neon)));
        }

        /// <summary>The strip for a single click, from one end of a block to the other.</summary>
        StripData OneBlock(Vector3 point, int side, Vector3 direction)
        {
            int axis = Side.Axis(side), ahead = Side.Axis(Side.LevelTowards(direction));
            int along = axis == 1 ? upright ? 2 - ahead : ahead : upright ? 1 : 2 - axis;
            float edge = Mathf.Floor(point[along] / BlockGrid.Cell) * BlockGrid.Cell;
            Vector3 from = point, to = point;
            from[along] = edge + StripData.HalfWidth;
            to[along] = edge + BlockGrid.Cell - StripData.HalfWidth;
            return new StripData { from = from, to = to, side = side, color = held.neon };
        }

        /// <summary>The pieces of a strip that can be built. With clipping on, the whole strip if it touches anything.</summary>
        List<StripData> Fitted(StripData strip)
        {
            List<StripData> pieces = structure.Strips.Cut(strip);
            if (!Clipping || StripSpace.IsWhole(strip, pieces) || !structure.Strips.Touches(strip)) return pieces;
            strip.free = true;
            return new List<StripData> { strip };
        }

        void DrawNeon(Target target)
        {
            if (dragTime > ClickSeconds) lineEnd = PointOnLine(target);
            bool click = (lineEnd - lineStart).magnitude < ShortestLine;
            List<StripData> strips = !click ? Fitted(new StripData { from = lineStart, to = lineEnd, side = lineSide, color = held.neon })
                : lineOn != null ? new List<StripData> { lineOn } : Fitted(OneBlock(lineStart, lineSide, target.direction));
            preview.ShowStrips(strips, structure.neon.MaterialFor(held.neon), click && lineOn != null);
            Prompt = $"#Neon: {(click ? "" : $"{(lineEnd - lineStart).magnitude:0.0} m, ")}{held.label.ToLower()}\nRelease {Control.Place.Key()} when done{CancelKey}";
            if (GameInput.PlaceHeld) return;

            StripData on = lineOn;
            int color = held.neon;
            StopDragging();
            preview.Hide();
            if (click && on != null) Recolour(on, color);
            else if (strips.Count > 0) Change(plan => structure.Strips.Add(strips));
        }

        /// <summary>Where the player points, on the same surface as where the line began. The foot of a wall if one is in the way.</summary>
        Vector3 PointOnLine(Target target)
        {
            int axis = Side.Axis(lineSide);
            float distance = (lineStart[axis] - target.eye[axis]) / target.direction[axis];
            Vector3 point = target.eye + target.direction * distance;
            if (target.any && !(distance > 0f && distance < target.hit.distance + 0.01f)) point = target.hit.point + (Vector3)Side.Out[target.hit.side] * 0.01f;
            else if (!(distance > 0f && distance < OutsideReach * 1.5f)) return lineEnd;
            point[axis] = lineStart[axis];
            return StripSpace.End(lineStart, lineStart + Vector3.ClampMagnitude(point - lineStart, LongestDrag * BlockGrid.Cell), lineSide);
        }
    }
}

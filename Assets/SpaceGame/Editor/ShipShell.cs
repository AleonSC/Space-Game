using System.Collections.Generic;
using UnityEngine;

namespace SpaceGame.EditorTools
{
    /// <summary>
    /// The ship's double-walled body. Two octagonal tubes, inner and outer, run through a series of
    /// cross-sections along Z. Any panel between two sections can hold a window.
    /// Rooms that the player adds are made of the same panels.
    /// </summary>
    public sealed class ShipShell
    {
        /// <summary>One octagonal cross-section, given by its widths and heights.</summary>
        public readonly struct Section
        {
            public float Z => z;

            readonly float z, floorHalf, wallHalf, ceilingHalf, floorY, lowY, highY, ceilingY;

            public Section(float z, float floorHalf, float wallHalf, float ceilingHalf, float floorY, float lowY, float highY, float ceilingY)
            {
                this.z = z;
                this.floorHalf = floorHalf;
                this.wallHalf = wallHalf;
                this.ceilingHalf = ceilingHalf;
                this.floorY = floorY;
                this.lowY = lowY;
                this.highY = highY;
                this.ceilingY = ceilingY;
            }

            /// <summary>Corners in order: floor left, floor right, then up the right side and down the left.</summary>
            public Vector3[] Points => new[]
            {
                new Vector3(-floorHalf, floorY, z), new Vector3(floorHalf, floorY, z),
                new Vector3(wallHalf, lowY, z), new Vector3(wallHalf, highY, z),
                new Vector3(ceilingHalf, ceilingY, z), new Vector3(-ceilingHalf, ceilingY, z),
                new Vector3(-wallHalf, highY, z), new Vector3(-wallHalf, lowY, z)
            };
        }

        public enum Side { Floor, LowRight, Right, HighRight, Ceiling, HighLeft, Left, LowLeft }

        /// <summary>The cabin has the same shape all along, and so do added rooms.</summary>
        public static Section InnerCabin(float z) => new Section(z, 1.6f, 2.0f, 1.4f, 0f, 0.4f, 1.85f, 2.4f);
        public static Section OuterCabin(float z) => new Section(z, 1.85f, 2.35f, 1.6f, -0.35f, 0.2f, 2.0f, 2.75f);

        // Rear wall, engine room / cabin bulkhead, cabin x3, cockpit bulkhead, cockpit, nose
        static readonly Section[] Inner =
        {
            InnerCabin(-8.6f), InnerCabin(-5.0f), InnerCabin(-2.4f), InnerCabin(ShipPlan.SplitZ), InnerCabin(2.0f),
            new Section(4.4f, 1.25f, 1.6f, 0.95f, 0f, 0.4f, 1.75f, 2.25f),
            new Section(6.2f, 0.5f, 0.7f, 0.4f, 0.15f, 0.3f, 0.6f, 0.72f)
        };

        static readonly Section[] Outer =
        {
            new Section(-9.0f, 1.75f, 2.2f, 1.5f, -0.3f, 0.2f, 1.95f, 2.65f),
            OuterCabin(-5.0f), OuterCabin(-2.4f), OuterCabin(ShipPlan.SplitZ),
            new Section(2.0f, 1.8f, 2.3f, 1.55f, -0.35f, 0.2f, 2.0f, 2.7f),
            new Section(4.5f, 1.4f, 1.8f, 1.05f, -0.3f, 0.2f, 1.88f, 2.42f),
            new Section(6.4f, 0.6f, 0.82f, 0.46f, 0.0f, 0.2f, 0.68f, 0.82f)
        };

        /// <summary>The airlock replaces the left side of this section.</summary>
        const int AirlockSection = 3;

        static readonly Section NoseTip = new Section(7.5f, 0.3f, 0.42f, 0.24f, 0.18f, 0.26f, 0.46f, 0.54f);

        readonly AssetLibrary assets;
        readonly MeshBuilder[] walls;
        readonly MeshBuilder[] hull;
        readonly MeshBuilder[] glass;

        /// <summary>The meshes to add to, one for each piece between two sections: the inside, the outside and the windows.</summary>
        public ShipShell(AssetLibrary assets, MeshBuilder[] walls, MeshBuilder[] hull, MeshBuilder[] glass)
        {
            this.assets = assets;
            this.walls = walls;
            this.hull = hull;
            this.glass = glass;
        }

        public void Build()
        {
            for (int i = 0; i < Inner.Length - 1; i++)
                for (int side = 0; side < 8; side++)
                    if (i != AirlockSection || side < (int)Side.HighLeft)
                        Panel(i, (Side)side);

            int last = walls.Length - 1;
            walls[0].Polygon(assets.wallDark, Inner[0].Points, Vector3.forward);
            walls[last].Polygon(assets.wallDark, Inner[Inner.Length - 1].Points, Vector3.back);
            hull[0].Polygon(assets.hullDark, Outer[0].Points, Vector3.back);

            // Nose cone
            Vector3[] from = Outer[Outer.Length - 1].Points, to = NoseTip.Points;
            for (int side = 0; side < 8; side++)
            {
                int next = (side + 1) % 8;
                hull[last].Quad(assets.hullDark, from[side], from[next], to[next], to[side], Outward((Side)side));
            }
            hull[last].Polygon(assets.hullDark, to, Vector3.forward);

            foreach (int section in new[] { 1, 4 }) // engine room and cockpit
            {
                float z = Inner[section].Z;
                Bulkhead(walls[section - 1], assets, z, -1f, true);
                Bulkhead(walls[section], assets, z, 1f, true);
            }
        }

        void Panel(int section, Side side)
        {
            int from = (int)side, to = (from + 1) % 8;
            // Measure from the lower edge up, so windows sit the same way on both sides of the ship.
            if (side == Side.HighLeft || side == Side.Left || side == Side.LowLeft) (from, to) = (to, from);

            Vector3[] innerRear = Inner[section].Points, innerFront = Inner[section + 1].Points;
            Vector3[] outerRear = Outer[section].Points, outerFront = Outer[section + 1].Points;
            var inner = new Patch(innerRear[from], innerRear[to], innerFront[from], innerFront[to]);
            var outer = new Patch(outerRear[from], outerRear[to], outerFront[from], outerFront[to]);
            Vector3 outward = Outward(side);

            Material inside = InsideMaterial(section, side), outside = OutsideMaterial(section, side);
            if (!TryGetWindow(section, side, out Rect hole))
            {
                walls[section].Quad(inside, inner.At(0, 0), inner.At(1, 0), inner.At(1, 1), inner.At(0, 1), -outward);
                hull[section].Quad(outside, outer.At(0, 0), outer.At(1, 0), outer.At(1, 1), outer.At(0, 1), outward);
                return;
            }

            Frame(walls[section], assets.wallDark, inner, hole, -outward);
            Frame(hull[section], section >= 4 ? assets.hullDark : outside, outer, hole, outward);
            Window(hull[section], glass[section], assets, inner, outer, hole, outward);
        }

        /// <summary>The pane, and the sides of the opening through the thickness of the hull.</summary>
        public static void Window(MeshBuilder solid, MeshBuilder glass, AssetLibrary assets, Patch inner, Patch outer, Rect hole, Vector3 outward)
        {
            Vector3[] innerHole = inner.Corners(hole), outerHole = outer.Corners(hole);
            Vector3 middle = (innerHole[0] + innerHole[2]) * 0.5f;
            for (int i = 0; i < 4; i++)
            {
                int next = (i + 1) % 4;
                Vector3 edge = (innerHole[i] + innerHole[next]) * 0.5f;
                solid.Quad(assets.trim, innerHole[i], innerHole[next], outerHole[next], outerHole[i], middle - edge);
            }

            var pane = new Vector3[4];
            for (int i = 0; i < 4; i++) pane[i] = Vector3.Lerp(innerHole[i], outerHole[i], 0.5f);
            glass.Quad(assets.glass, pane[0], pane[1], pane[2], pane[3], outward);
        }

        /// <summary>Window opening as fractions of the panel: x along the ship, y up the wall.</summary>
        static bool TryGetWindow(int section, Side side, out Rect hole)
        {
            hole = default;
            bool wall = side == Side.Left || side == Side.Right;
            bool shoulder = side == Side.HighLeft || side == Side.HighRight;
            switch (section)
            {
                case 2 when wall: // cabin
                    hole = Rect.MinMaxRect(0.14f, 0.40f, 0.86f, 0.92f);
                    return true;
                case 4 when wall: // cockpit sides
                    hole = Rect.MinMaxRect(0.30f, 0.38f, 0.96f, 0.95f);
                    return true;
                case 4 when shoulder:
                    hole = Rect.MinMaxRect(0.42f, 0.10f, 0.96f, 0.90f);
                    return true;
                case 5 when wall: // windshield
                    hole = Rect.MinMaxRect(0.04f, 0.38f, 0.80f, 0.94f);
                    return true;
                case 5 when shoulder:
                    hole = Rect.MinMaxRect(0.04f, 0.06f, 0.94f, 0.94f);
                    return true;
                case 5 when side == Side.Ceiling:
                    hole = Rect.MinMaxRect(0.04f, 0.04f, 0.95f, 0.96f);
                    return true;
                default:
                    return false;
            }
        }

        Material InsideMaterial(int section, Side side)
        {
            if (side == Side.Floor) return assets.floor;
            if (section == 0 || section >= 4) return assets.wallDark;
            return side == Side.LowLeft || side == Side.LowRight ? assets.wallDark : assets.wall;
        }

        Material OutsideMaterial(int section, Side side)
        {
            if (side == Side.Floor || side == Side.LowLeft || side == Side.LowRight) return assets.hullDark;
            if (section == 3 && side != Side.Ceiling) return assets.hullAccent;
            return assets.hull;
        }

        public static Vector3 Outward(Side side)
        {
            switch (side)
            {
                case Side.Floor: return Vector3.down;
                case Side.LowRight: return new Vector3(1f, -1f, 0f);
                case Side.Right: return Vector3.right;
                case Side.HighRight: return new Vector3(1f, 1f, 0f);
                case Side.Ceiling: return Vector3.up;
                case Side.HighLeft: return new Vector3(-1f, 1f, 0f);
                case Side.Left: return Vector3.left;
                default: return new Vector3(-1f, -1f, 0f);
            }
        }

        /// <summary>A panel with a hole in it.</summary>
        public static void Frame(MeshBuilder solid, Material material, Patch patch, Rect hole, Vector3 facing)
        {
            float[] u = { 0f, hole.xMin, hole.xMax, 1f }, v = { 0f, hole.yMin, hole.yMax, 1f };
            for (int i = 0; i < 3; i++)
                for (int j = 0; j < 3; j++)
                {
                    if (i == 1 && j == 1) continue;
                    solid.Quad(material, patch.At(u[i], v[j]), patch.At(u[i + 1], v[j]),
                        patch.At(u[i + 1], v[j + 1]), patch.At(u[i], v[j + 1]), facing);
                }
        }

        /// <summary>
        /// Half of a wall across the ship, as seen from one of the two rooms it separates.
        /// <paramref name="side"/> is the direction of that room along Z.
        /// </summary>
        public static void Bulkhead(MeshBuilder solid, AssetLibrary assets, float z, float side, bool doorway)
        {
            const float thickness = 0.12f;
            var outline = new List<Vector3>(new Section(z + side * thickness * 0.5f, 1.62f, 2.02f, 1.42f, -0.02f, 0.4f, 1.86f, 2.42f).Points);
            Vector3 depth = Vector3.forward * thickness;
            if (!doorway)
            {
                solid.Extrude(assets.wallDark, outline, depth);
                return;
            }
            float half = ShipBuilder.DoorWidth * 0.5f, top = ShipBuilder.DoorHeight;
            solid.Extrude(assets.wallDark, Clip(outline, Vector3.right, -half), depth);
            solid.Extrude(assets.wallDark, Clip(outline, Vector3.left, -half), depth);
            solid.Extrude(assets.wallDark, Clip(Clip(Clip(outline, Vector3.right, half), Vector3.left, half), Vector3.down, -top), depth);
            DoorTrim(solid, assets.accent, z + side * (thickness + 0.02f), half);
        }

        /// <summary>Trim round a doorway in a wall, centred on X.</summary>
        public static void DoorTrim(MeshBuilder mesh, Material material, float z, float half)
        {
            float top = ShipBuilder.DoorHeight;
            mesh.Box(material, new Vector3(-half - 0.05f, top * 0.5f, z), new Vector3(0.1f, top, 0.06f));
            mesh.Box(material, new Vector3(half + 0.05f, top * 0.5f, z), new Vector3(0.1f, top, 0.06f));
            mesh.Box(material, new Vector3(0f, top + 0.05f, z), new Vector3(half * 2f + 0.2f, 0.1f, 0.06f));
        }

        /// <summary>Keeps the part of a convex polygon where dot(point, direction) &lt;= limit.</summary>
        public static List<Vector3> Clip(List<Vector3> polygon, Vector3 direction, float limit)
        {
            var result = new List<Vector3>();
            for (int i = 0; i < polygon.Count; i++)
            {
                Vector3 a = polygon[i], b = polygon[(i + 1) % polygon.Count];
                float da = Vector3.Dot(a, direction) - limit, db = Vector3.Dot(b, direction) - limit;
                if (da <= 0f) result.Add(a);
                if (da * db < 0f) result.Add(Vector3.Lerp(a, b, da / (da - db)));
            }
            return result;
        }

        /// <summary>A four-cornered surface addressed by u (along the ship) and v (across the panel).</summary>
        public readonly struct Patch
        {
            readonly Vector3 rearLow, rearHigh, frontLow, frontHigh;

            public Patch(Vector3 rearLow, Vector3 rearHigh, Vector3 frontLow, Vector3 frontHigh)
            {
                this.rearLow = rearLow;
                this.rearHigh = rearHigh;
                this.frontLow = frontLow;
                this.frontHigh = frontHigh;
            }

            public Vector3 At(float u, float v) =>
                Vector3.Lerp(Vector3.Lerp(rearLow, rearHigh, v), Vector3.Lerp(frontLow, frontHigh, v), u);

            public Vector3[] Corners(Rect r) => new[]
            {
                At(r.xMin, r.yMin), At(r.xMax, r.yMin), At(r.xMax, r.yMax), At(r.xMin, r.yMax)
            };
        }
    }
}

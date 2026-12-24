using System.Collections.Generic;
using UnityEngine;

namespace SpaceGame.EditorTools
{
    /// <summary>
    /// The parts of rooms and what closes the ship where they connect. A room's origin is in the middle of its
    /// floor. Parts are modelled for the right side and for the front; turned halfway round they fit the other sides.
    /// </summary>
    public sealed partial class ShipBuilder
    {
        const float HalfLength = ShipPlan.RoomLength * 0.5f, HalfWidth = ShipPlan.RoomWidth * 0.5f;
        /// <summary>The outside of the wall at the front of a room.</summary>
        const float EndFace = HalfLength - 0.05f;
        const float PortalFace = 1.6f, PortalFrame = 0.15f, OpenHalfWidth = 1.4f;
        /// <summary>Where the sloping wall above a passage meets its flat front.</summary>
        const float PortalTop = 1.85f + 0.55f * (2f - PortalFace) / 0.6f;

        /// <summary>One part: its own object with separate meshes for the inside, the outside, windows and lights.</summary>
        sealed class Part
        {
            public readonly Transform root;
            public readonly MeshBuilder walls = new MeshBuilder(), hull = new MeshBuilder(), glass = new MeshBuilder(), strips = new MeshBuilder();

            public Part(Transform parent, string name) => root = Child(parent, name);
        }

        ShipKit BuildKit()
        {
            Transform root = Child(ship, "Kit");
            var kit = root.gameObject.AddComponent<ShipKit>();
            kit.floors = new[] { Floor(root, false), Floor(root, true) };
            kit.ceilings = new[] { Ceiling(root, false), Ceiling(root, true) };
            kit.sides = new[]
            {
                ClosedSide(root, WallKind.Wall), ClosedSide(root, WallKind.Window), PassageSide(root, WallKind.Door), PassageSide(root, WallKind.Open),
                ClosedSide(root, WallKind.Panorama)
            };
            kit.ends = new[] { End(root, WallKind.Wall), End(root, WallKind.Window), null, null, End(root, WallKind.Panorama) };
            kit.partitions = new[] { Partition(root, WallKind.Wall), null, Partition(root, WallKind.Door), Partition(root, WallKind.Open) };
            kit.door = Door(root, "Door", Vector3.zero, Quaternion.identity).gameObject;
            kit.engine = Engine(root);
            kit.engineMountFront = EngineMountFront(root);
            kit.engineMountSide = EngineMountSide(root);
            kit.leftWing = Wing(root, -1f);
            kit.rightWing = Wing(root, 1f);
            kit.gearHousing = GearHousing(root);
            leg.transform.SetParent(root, false);
            kit.leg = leg;
            kit.fittings = BuildFurniture(root);
            kit.wallStyles = assets.wallStyles;
            kit.floorStyles = assets.floorStyles;
            kit.lightStyles = assets.lightStyles;
            kit.itemColors = assets.itemColors;
            kit.ghostMaterial = assets.ghost;
            kit.blockedMaterial = assets.blockedGhost;
            var frame = new MeshBuilder();
            foreach (float a in new[] { -0.5f, 0.5f })
                foreach (float b in new[] { -0.5f, 0.5f })
                {
                    frame.Box(assets.ghost, new Vector3(0f, a, b), new Vector3(1f, 0.025f, 0.02f), 0f);
                    frame.Box(assets.ghost, new Vector3(a, 0f, b), new Vector3(0.017f, 1f, 0.02f), 0f);
                    frame.Box(assets.ghost, new Vector3(a, b, 0f), new Vector3(0.017f, 0.025f, 1f), 0f);
                }
            kit.marker = MeshObject(root, "Marker", frame);
            kit.marker.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            root.gameObject.SetActive(false);
            return kit;
        }

        GameObject Finish(Part part)
        {
            if (part.walls.Materials.Length > 0) MeshObject(part.root, "Walls", part.walls);
            if (part.hull.Materials.Length > 0) MeshSolid(part.root, MeshObject(part.root, "Hull", part.hull));
            if (part.strips.Materials.Length > 0) LightStrips(part.root, part.strips);
            if (part.glass.Materials.Length > 0) MeshSolid(part.root, Pane(part.root, part.glass));
            return part.root.gameObject;
        }

        static void Block(Part part, float x0, float x1, float y0, float y1, float z0, float z1) =>
            Solid(part.root, "Collision", new Vector3(x0 + x1, y0 + y1, z0 + z1) * 0.5f, new Vector3(x1 - x0, y1 - y0, z1 - z0));

        // ---------------------------------------------------------------- Floor and ceiling

        GameObject Floor(Transform parent, bool window)
        {
            var part = new Part(parent, window ? "Glass Floor" : "Floor");
            if (window)
            {
                CabinPatches(ShipShell.Side.Floor, -HalfLength, HalfLength, out ShipShell.Patch inner, out ShipShell.Patch outer);
                var hole = Rect.MinMaxRect(0.1f, 0.1f, 0.9f, 0.9f);
                WindowPanel(part, assets.floor, assets.hullDark, inner, outer, hole, Vector3.down, 0.02f);
                // Beams under the glass
                float reach = HalfLength * 0.8f;
                foreach (float x in new[] { -0.43f, 0.43f })
                    part.hull.Box(assets.trim, new Vector3(x, -0.15f, 0f), new Vector3(0.05f, 0.2f, reach * 2f), 0.01f);
                foreach (float z in new[] { -0.48f, 0.48f })
                    part.hull.Box(assets.trim, new Vector3(0f, -0.15f, z), new Vector3(2.65f, 0.14f, 0.05f), 0.01f);
            }
            else
            {
                CabinPanel(part, ShipShell.Side.Floor, assets.floor, assets.hullDark, -HalfLength, HalfLength);
                part.hull.Box(assets.hullDark, new Vector3(0f, -0.4f, 0f), new Vector3(2.2f, 0.16f, 3f), 0.05f);
            }
            Block(part, -1.85f, 1.85f, -0.3f, 0f, -HalfLength, HalfLength);
            return Finish(part);
        }

        GameObject Ceiling(Transform parent, bool window)
        {
            var part = new Part(parent, window ? "Skylight" : "Ceiling");
            if (window)
            {
                CabinPatches(ShipShell.Side.Ceiling, -HalfLength, HalfLength, out ShipShell.Patch inner, out ShipShell.Patch outer);
                WindowPanel(part, assets.wallDark, assets.hull, inner, outer, Rect.MinMaxRect(0.13f, 0.1f, 0.87f, 0.9f), Vector3.up, 0.5f);
                Tether(part.root, "Roof", new Vector3(0f, 2.73f, 1.56f), Vector3.up);
            }
            else
            {
                CabinPanel(part, ShipShell.Side.Ceiling, assets.wall, assets.hull, -HalfLength, HalfLength);
                Pipes(part.walls);
                part.hull.Box(assets.hullDark, new Vector3(0f, 2.8f, 0f), new Vector3(1.1f, 0.2f, 3f), 0.06f);
                part.hull.Box(assets.hullAccent, new Vector3(0f, 2.9f, 1.05f), new Vector3(0.7f, 0.05f, 0.5f), 0.02f);
                Tether(part.root, "Roof", new Vector3(0f, 2.88f, 0f), Vector3.up);
            }
            Block(part, -1.6f, 1.6f, 2.4f, 2.7f, -HalfLength, HalfLength);
            PointLight(part.root, "Light", new Vector3(0f, 1.75f, 0f), Color.white, 2.5f, 5.5f);
            return Finish(part);
        }

        /// <summary>Pipes and cable trays along the ceiling.</summary>
        void Pipes(MeshBuilder mesh)
        {
            foreach (float side in new[] { -1f, 1f })
            {
                mesh.Cylinder(assets.trim, new Vector3(side * 0.62f, 2.34f, -HalfLength), new Vector3(side * 0.62f, 2.34f, HalfLength), 0.035f, 0.035f, 10);
                mesh.Cylinder(assets.accent, new Vector3(side * 0.72f, 2.35f, -HalfLength), new Vector3(side * 0.72f, 2.35f, HalfLength), 0.02f, 0.02f, 8);
            }
            foreach (float z in new[] { -1.2f, 0f, 1.2f })
                mesh.Box(assets.wallDark, new Vector3(0f, 2.36f, z), new Vector3(1.7f, 0.1f, 0.08f));
        }

        /// <summary>A panel with a window in it.</summary>
        /// <param name="depth">Where the glass is, from the inside (0) to the outside (1).</param>
        void WindowPanel(Part part, Material inside, Material outside, ShipShell.Patch inner, ShipShell.Patch outer, Rect hole, Vector3 outward, float depth = 0.5f)
        {
            ShipShell.Frame(part.walls, inside, inner, hole, -outward);
            ShipShell.Frame(part.hull, outside, outer, hole, outward);
            ShipShell.Window(part.hull, part.glass, assets, inner, outer, hole, outward, depth);
        }

        /// <summary>The inside and the outside of one of the eight sides of the cabin, between two places along Z.</summary>
        void CabinPanel(Part part, ShipShell.Side side, Material inside, Material outside, float rear, float front)
        {
            CabinPatches(side, rear, front, out ShipShell.Patch inner, out ShipShell.Patch outer);
            Vector3 outward = ShipShell.Outward(side);
            if (inside != null) part.walls.Quad(inside, inner.At(0, 0), inner.At(1, 0), inner.At(1, 1), inner.At(0, 1), -outward);
            if (outside != null) part.hull.Quad(outside, outer.At(0, 0), outer.At(1, 0), outer.At(1, 1), outer.At(0, 1), outward);
        }

        static void CabinPatches(ShipShell.Side side, float rear, float front, out ShipShell.Patch inner, out ShipShell.Patch outer)
        {
            int from = (int)side, to = (from + 1) % 8;
            Vector3[] a = ShipShell.InnerCabin(rear).Points, b = ShipShell.InnerCabin(front).Points;
            inner = new ShipShell.Patch(a[from], a[to], b[from], b[to]);
            a = ShipShell.OuterCabin(rear).Points;
            b = ShipShell.OuterCabin(front).Points;
            outer = new ShipShell.Patch(a[from], a[to], b[from], b[to]);
        }

        // ---------------------------------------------------------------- Right side

        /// <summary>A wall or a window. The big one goes on in the sloping wall above it, where the light strip would be.</summary>
        GameObject ClosedSide(Transform parent, WallKind kind)
        {
            bool big = kind == WallKind.Panorama;
            var part = new Part(parent, "Side " + kind);
            CabinPanel(part, ShipShell.Side.LowRight, assets.wallDark, assets.hullDark, -HalfLength, HalfLength);
            Panel(ShipShell.Side.Right, kind != WallKind.Wall, big ? Rect.MinMaxRect(0.06f, 0.06f, 0.94f, 0.95f) : Rect.MinMaxRect(0.18f, 0.40f, 0.82f, 0.92f));
            Panel(ShipShell.Side.HighRight, big, Rect.MinMaxRect(0.06f, 0.08f, 0.94f, 0.92f));
            if (!big) Strip(part.strips, 1f, -1.6f, 1.6f);
            Block(part, 1.8f, 2.3f, 0.2f, 1.95f, -HalfLength, HalfLength);
            return Finish(part);

            void Panel(ShipShell.Side side, bool window, Rect hole)
            {
                if (!window)
                {
                    CabinPanel(part, side, assets.wall, assets.hull, -HalfLength, HalfLength);
                    return;
                }
                CabinPatches(side, -HalfLength, HalfLength, out ShipShell.Patch inner, out ShipShell.Patch outer);
                WindowPanel(part, assets.wallDark, assets.hull, inner, outer, hole, ShipShell.Outward(side));
            }
        }

        /// <summary>Half of a short passage to the room beside this one, with a door or wide open.</summary>
        GameObject PassageSide(Transform parent, WallKind kind)
        {
            bool open = kind == WallKind.Open;
            var part = new Part(parent, open ? "Side Passage" : "Side Doorway");
            float half = open ? OpenHalfWidth : DoorWidth * 0.5f, frame = half + PortalFrame, top = DoorHeight;

            foreach (float end in new[] { -1f, 1f })
            {
                // The normal wall beside it
                float rear = end < 0f ? -HalfLength : frame, front = end < 0f ? -frame : HalfLength;
                CabinPanel(part, ShipShell.Side.LowRight, assets.wallDark, null, rear, front);
                CabinPanel(part, ShipShell.Side.Right, assets.wall, null, rear, front);
                CabinPanel(part, ShipShell.Side.HighRight, assets.wall, null, rear, front);
                if (!open) Strip(part.strips, 1f, rear + (end < 0f ? 0.2f : 0.1f), front - (end < 0f ? 0.1f : 0.2f));
                Block(part, 1.8f, HalfWidth, 0f, 1.95f, rear, front);

                // The front of the passage, its side, and the wall inside it
                float edge = end * frame, opening = end * half;
                part.walls.Polygon(assets.wall, new[]
                {
                    new Vector3(PortalFace, 0f, edge), new Vector3(2f, 0.4f, edge), new Vector3(2f, 1.85f, edge), new Vector3(PortalFace, PortalTop, edge)
                }, Vector3.forward * end);
                PortalQuad(edge, opening, 0f, PortalTop);
                part.walls.Quad(assets.wall, new Vector3(PortalFace, 0f, opening), new Vector3(HalfWidth, 0f, opening),
                    new Vector3(HalfWidth, top, opening), new Vector3(PortalFace, top, opening), Vector3.back * end);
                Block(part, PortalFace, HalfWidth, 0f, 2.3f, Mathf.Min(edge, opening), Mathf.Max(edge, opening));

                // If the next room ends in an outer wall, which is a little further in, this edge is outside.
                float edgeRear = end < 0f ? -HalfLength : EndFace, edgeFront = end < 0f ? -EndFace : HalfLength;
                CabinPanel(part, ShipShell.Side.LowRight, null, assets.hullDark, edgeRear, edgeFront);
                CabinPanel(part, ShipShell.Side.Right, null, assets.hull, edgeRear, edgeFront);
                CabinPanel(part, ShipShell.Side.HighRight, null, assets.hull, edgeRear, edgeFront);

                // Outside, the gap between the two roofs and the two floors is closed
                foreach (float z in new[] { end * HalfLength, end * EndFace })
                {
                    part.hull.Polygon(assets.hull, new[] { new Vector3(1.6f, 2.75f, z), new Vector3(HalfWidth, 2.75f, z), new Vector3(HalfWidth, 2f, z) }, Vector3.forward * end);
                    part.hull.Polygon(assets.hullDark, new[] { new Vector3(1.85f, -0.35f, z), new Vector3(HalfWidth, -0.35f, z), new Vector3(HalfWidth, 0.2f, z) }, Vector3.forward * end);
                }
            }
            PortalQuad(-half, half, top, PortalTop);
            // What is left of the sloping wall above it
            part.walls.Quad(assets.wall, new Vector3(PortalFace, PortalTop, -frame), new Vector3(PortalFace, PortalTop, frame),
                new Vector3(1.4f, 2.4f, frame), new Vector3(1.4f, 2.4f, -frame), new Vector3(-0.55f, -0.6f, 0f));
            Flat(part.walls, assets.floor, PortalFace, 0f, half, Vector3.up);
            Flat(part.walls, assets.wallDark, PortalFace, top, half, Vector3.down);
            Flat(part.hull, assets.hull, 1.6f, 2.75f, HalfLength, Vector3.up);
            Flat(part.hull, assets.hullDark, 1.85f, -0.35f, HalfLength, Vector3.down);
            Block(part, PortalFace, HalfWidth, -0.3f, 0f, -frame, frame);
            Block(part, PortalFace, HalfWidth, top, 2.65f, -frame, frame);

            part.walls.Transform = Matrix4x4.TRS(Vector3.zero, Quaternion.Euler(0f, 90f, 0f), Vector3.one);
            ShipShell.DoorTrim(part.walls, assets.accent, PortalFace - 0.02f, half);
            part.walls.Transform = Matrix4x4.identity;
            if (open) part.strips.Box(assets.lightStrip, new Vector3(1.95f, top - 0.01f, 0f), new Vector3(0.09f, 0.03f, 2.4f), 0.01f);
            return Finish(part);

            void PortalQuad(float z0, float z1, float y0, float y1) => part.walls.Quad(assets.wallDark,
                new Vector3(PortalFace, y0, z0), new Vector3(PortalFace, y0, z1), new Vector3(PortalFace, y1, z1), new Vector3(PortalFace, y1, z0), Vector3.left);

            // From x to where the next room begins
            void Flat(MeshBuilder mesh, Material material, float x, float y, float halfDepth, Vector3 facing) => mesh.Quad(material,
                new Vector3(x, y, -halfDepth), new Vector3(HalfWidth, y, -halfDepth), new Vector3(HalfWidth, y, halfDepth), new Vector3(x, y, halfDepth), facing);
        }

        // ---------------------------------------------------------------- Front

        /// <summary>The outer wall at the front of a room.</summary>
        GameObject End(Transform parent, WallKind kind)
        {
            const float inside = HalfLength - 0.25f, outside = EndFace;
            var part = new Part(parent, "End " + kind);
            var inner = new List<Vector3>(ShipShell.InnerCabin(inside).Points);
            var outer = new List<Vector3>(ShipShell.OuterCabin(outside).Points);
            if (kind != WallKind.Wall)
            {
                Rect hole = kind == WallKind.Panorama ? Rect.MinMaxRect(-1.6f, 0.4f, 1.6f, 2.1f) : Rect.MinMaxRect(-1.2f, 0.8f, 1.2f, 1.9f);
                WithHole(part.walls, assets.wallDark, inner, hole, Vector3.back);
                WithHole(part.hull, assets.hull, outer, hole, Vector3.forward);
                // The opening is a panel on its side: "up the wall" runs towards +X.
                var full = Rect.MinMaxRect(0f, 0f, 1f, 1f);
                ShipShell.Window(part.hull, part.glass, assets, Opening(inside), Opening(outside), full, Vector3.forward);

                ShipShell.Patch Opening(float z) => new ShipShell.Patch(new Vector3(hole.xMin, hole.yMin, z), new Vector3(hole.xMax, hole.yMin, z),
                    new Vector3(hole.xMin, hole.yMax, z), new Vector3(hole.xMax, hole.yMax, z));
            }
            else
            {
                part.walls.Polygon(assets.wallDark, inner, Vector3.back);
                part.hull.Polygon(assets.hull, outer, Vector3.forward);
                part.hull.Box(assets.hullDark, new Vector3(0f, 1.2f, outside), new Vector3(2.2f, 0.9f, 0.08f), 0.03f);
                part.hull.Box(assets.hullAccent, new Vector3(0f, 1.95f, outside), new Vector3(2.2f, 0.08f, 0.05f), 0.02f);
            }
            Block(part, -1.85f, 1.85f, 0f, 2.4f, inside + 0.01f, outside - 0.01f);
            return Finish(part);
        }

        static void WithHole(MeshBuilder mesh, Material material, List<Vector3> outline, Rect hole, Vector3 facing)
        {
            List<Vector3> middle = ShipShell.Clip(ShipShell.Clip(outline, Vector3.right, hole.xMax), Vector3.left, -hole.xMin);
            mesh.Polygon(material, ShipShell.Clip(outline, Vector3.right, hole.xMin), facing);
            mesh.Polygon(material, ShipShell.Clip(outline, Vector3.left, -hole.xMax), facing);
            mesh.Polygon(material, ShipShell.Clip(middle, Vector3.up, hole.yMin), facing);
            mesh.Polygon(material, ShipShell.Clip(middle, Vector3.down, -hole.yMax), facing);
        }

        /// <summary>This room's half of the wall between it and the room ahead.</summary>
        GameObject Partition(Transform parent, WallKind kind)
        {
            const float thickness = 0.12f, face = HalfLength - thickness;
            var part = new Part(parent, kind == WallKind.Wall ? "Partition" : kind == WallKind.Door ? "Partition Doorway" : "Arch");
            if (kind == WallKind.Open)
            {
                // Ribs along the walls and the ceiling
                Vector3[] points = ShipShell.InnerCabin(HalfLength - 0.05f).Points;
                var middle = new Vector3(0f, 1.2f, HalfLength - 0.05f);
                for (int i = 1; i < 8; i++)
                {
                    Vector3 a = points[i], b = points[(i + 1) % 8];
                    part.walls.Extrude(assets.trim, new[] { a, b, Vector3.Lerp(b, middle, 0.05f), Vector3.Lerp(a, middle, 0.05f) }, Vector3.forward * 0.1f);
                }
                return Finish(part);
            }

            bool door = kind == WallKind.Door;
            ShipShell.Bulkhead(part.walls, assets, HalfLength, -1f, door);
            float half = DoorWidth * 0.5f;
            if (door)
            {
                Block(part, -1.85f, -half, 0f, 2.4f, face, HalfLength);
                Block(part, half, 1.85f, 0f, 2.4f, face, HalfLength);
                Block(part, -half, half, DoorHeight, 2.4f, face, HalfLength);
            }
            else
            {
                Block(part, -1.85f, 1.85f, 0f, 2.4f, face, HalfLength);
            }
            return Finish(part);
        }
    }
}

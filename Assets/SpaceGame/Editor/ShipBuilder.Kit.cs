using UnityEngine;

namespace SpaceGame.EditorTools
{
    /// <summary>
    /// The ready-made parts that go between the blocks. Each fits exactly into the cells it takes up. The origin is in the
    /// middle of them, except for a door, which has it on the floor.
    /// </summary>
    public sealed partial class ShipBuilder
    {
        /// <summary>One part: its own object with separate meshes for the inside and the outside.</summary>
        sealed class Part
        {
            public readonly Transform root;
            public readonly MeshBuilder walls = new MeshBuilder(), hull = new MeshBuilder();

            public Part(Transform parent, string name) => root = Child(parent, name);
        }

        ShipKit BuildKit()
        {
            Transform root = Child(ship, "Kit");
            var kit = root.gameObject.AddComponent<ShipKit>();
            kit.hull = assets.hullBlocks;
            kit.floor = assets.floorBlocks;
            kit.lightColors = assets.blockLight;
            kit.light = assets.lightBlock;
            kit.glass = assets.glass;
            // In the order of ShipPart.All
            kit.parts = new[] { BlockDoor(root), null, Engine(root, "Engine", 1f), Engine(root, "Small Engine", 0.5f), LegHousing(root), Tether(root, "Ship", Vector3.zero, Vector3.up).gameObject };
            kit.noseHousing = NoseHousing(root);
            leg.transform.SetParent(root, false);
            kit.leg = leg;
            kit.fittings = BuildFurniture(root);
            kit.itemColors = assets.itemColors;
            kit.ghostMaterial = assets.ghost;
            kit.blockedMaterial = assets.blockedGhost;
            root.gameObject.SetActive(false);
            return kit;
        }

        GameObject Finish(Part part)
        {
            if (part.walls.Materials.Length > 0) MeshObject(part.root, "Walls", part.walls);
            if (part.hull.Materials.Length > 0) MeshSolid(part.root, MeshObject(part.root, "Hull", part.hull));
            return part.root.gameObject;
        }

        /// <summary>One metre wide and two high, in a wall of one block. Its leaves slide into the blocks beside it.</summary>
        GameObject BlockDoor(Transform parent)
        {
            const float width = 1f, height = 2f, depth = 0.5f, frame = 0.05f;
            GameObject door = Door(parent, "Door", Vector3.zero, Quaternion.identity, width - frame * 2f, height - frame).gameObject;
            var mesh = new MeshBuilder();
            foreach (float side in new[] { -1f, 1f })
            {
                var middle = new Vector3(side * (width - frame) * 0.5f, height * 0.5f, 0f);
                mesh.Box(assets.trim, middle, new Vector3(frame, height, depth), 0f);
                Solid(door.transform, "Frame", middle, new Vector3(frame, height, depth));
                foreach (float face in new[] { -1f, 1f })
                    mesh.Box(assets.accent, new Vector3(middle.x, middle.y, face * depth * 0.5f), new Vector3(frame + 0.03f, height, 0.03f), 0.005f);
            }
            var top = new Vector3(0f, height - frame * 0.5f, 0f);
            mesh.Box(assets.trim, top, new Vector3(width, frame, depth), 0f);
            Solid(door.transform, "Frame", top, new Vector3(width, frame, depth));
            foreach (float face in new[] { -1f, 1f })
                mesh.Box(assets.accent, new Vector3(0f, top.y, face * depth * 0.5f), new Vector3(width + 0.03f, frame + 0.03f, 0.03f), 0.005f);
            MeshObject(door.transform, "Frame Model", mesh);
            return door;
        }

        /// <summary>Three metres long and two wide. The frames around it reach the hull on any side.</summary>
        GameObject Engine(Transform parent, string name, float scale)
        {
            const float radius = 0.86f;
            var part = new Part(parent, name);
            MeshBuilder hull = part.hull;
            hull.Box(assets.hullDark, Axis(1.43f), new Vector3(1.7f, 1.7f, 0.14f), 0.04f);
            hull.Cylinder(assets.trim, Axis(1.38f), Axis(1.16f), 0.66f, 0.66f, 32, false);
            hull.Cylinder(assets.hullDark, Axis(1.18f), Axis(0.92f), 0.6f, radius, 32);
            hull.Cylinder(assets.hull, Axis(0.92f), Axis(-0.75f), radius, radius + 0.02f, 32, false);
            hull.Cylinder(assets.hullDark, Axis(-0.75f), Axis(-1.4f), radius + 0.02f, 0.7f, 32, false);
            hull.Torus(assets.hullAccent, Axis(0.78f), Vector3.forward, radius + 0.005f, 0.035f, 40, 8);
            hull.Torus(assets.trim, Axis(-0.75f), Vector3.forward, radius + 0.02f, 0.025f, 40, 8);
            hull.Torus(assets.trim, Axis(-1.4f), Vector3.forward, 0.68f, 0.045f, 40, 8);
            hull.Cylinder(assets.trim, Axis(-1.4f), Axis(-1.15f), 0.66f, 0.45f, 32, false);
            foreach (float z in new[] { 0.5f, -0.45f })
                for (int i = 0; i < 4; i++)
                {
                    Quaternion around = Quaternion.Euler(0f, 0f, i * 90f), corner = Quaternion.Euler(0f, 0f, 45f + i * 90f);
                    hull.Box(assets.hullDark, Axis(z) + around * Vector3.up * 0.93f, new Vector3(1.3f, 0.14f, 0.24f), around, 0.02f);
                    hull.Box(assets.hullDark, Axis(z) + corner * Vector3.up * 0.98f, new Vector3(0.52f, 0.14f, 0.24f), corner, 0.02f);
                }
            for (int i = 0; i < 4; i++)
                for (int j = -1; j <= 1; j++)
                {
                    // Cooling ribs between the frames
                    Quaternion rib = Quaternion.Euler(0f, 0f, 45f + i * 90f + j * 12f);
                    hull.Box(assets.hullDark, Axis(0.02f) + rib * Vector3.up * (radius + 0.02f), new Vector3(0.07f, 0.09f, 0.62f), rib, 0.015f);
                }
            var engine = Finish(part).AddComponent<ShipEngine>();

            var nozzle = new MeshBuilder();
            nozzle.Disc(assets.engineGlow, Axis(-1.27f), Vector3.back, 0.67f, 32);
            engine.nozzle = MeshObject(part.root, "Nozzle", nozzle);
            engine.exhaust = Exhaust(part.root, Axis(-1.33f), 0.62f, 5.6f);
            part.root.localScale = Vector3.one * scale;
            return part.root.gameObject;

            static Vector3 Axis(float z) => new Vector3(0f, 0f, z);
        }

        /// <summary>One metre wide and half a metre high. The leg comes out at the bottom.</summary>
        GameObject LegHousing(Transform parent)
        {
            var part = new Part(parent, "Leg Housing");
            part.hull.Box(assets.hullDark, new Vector3(0f, 0.05f, 0f), new Vector3(0.94f, 0.4f, 0.94f), 0.05f);
            part.hull.Box(assets.hullAccent, new Vector3(0f, -0.06f, 0f), new Vector3(0.98f, 0.07f, 0.98f), 0.02f);
            part.hull.Cylinder(assets.trim, new Vector3(0f, -0.14f, 0f), new Vector3(0f, -0.25f, 0f), 0.32f, 0.26f, 20);
            return Finish(part);
        }

        /// <summary>For the leg under the nose, which is not on a block. The leg comes out at the origin.</summary>
        GameObject NoseHousing(Transform parent)
        {
            var part = new Part(parent, "Nose Housing");
            part.hull.Box(assets.hullDark, new Vector3(0f, 0.22f, 0f), new Vector3(0.75f, 0.3f, 1.2f), 0.06f);
            part.hull.Box(assets.hullAccent, new Vector3(0f, 0.14f, 0f), new Vector3(0.79f, 0.06f, 0.9f), 0.02f);
            part.hull.Cylinder(assets.trim, new Vector3(0f, 0.08f, 0f), Vector3.zero, 0.3f, 0.26f, 20);
            return Finish(part);
        }
    }
}

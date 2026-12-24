using UnityEngine;

namespace SpaceGame.EditorTools
{
    /// <summary>
    /// What is attached to the outside of rooms: engines, wings and landing gear. Engines and wings take a place of their
    /// own, with their origin where the middle of a room's floor would be.
    /// </summary>
    public sealed partial class ShipBuilder
    {
        const float EngineHeight = 1.2f, EngineRadius = 1.15f;

        ShipEngine Engine(Transform parent)
        {
            var part = new Part(parent, "Engine");
            MeshBuilder hull = part.hull;
            hull.Cylinder(assets.hullDark, Axis(1.45f), Axis(0.95f), 0.6f, EngineRadius, 32);
            hull.Cylinder(assets.hull, Axis(0.95f), Axis(-0.95f), EngineRadius, EngineRadius + 0.04f, 32, false);
            hull.Cylinder(assets.hullDark, Axis(-0.95f), Axis(-1.7f), EngineRadius + 0.04f, 0.88f, 32, false);
            hull.Torus(assets.hullAccent, Axis(0.62f), Vector3.forward, EngineRadius + 0.01f, 0.05f, 40, 8);
            hull.Torus(assets.trim, Axis(-0.95f), Vector3.forward, EngineRadius + 0.04f, 0.03f, 40, 8);
            hull.Torus(assets.trim, Axis(-1.7f), Vector3.forward, 0.86f, 0.06f, 40, 8);
            hull.Cylinder(assets.trim, Axis(-1.7f), Axis(-1.4f), 0.83f, 0.55f, 32, false);
            for (int i = 0; i < 4; i++)
            {
                // Cooling ribs between the mounts
                Quaternion around = Quaternion.Euler(0f, 0f, 45f + i * 90f);
                for (int j = -1; j <= 1; j++)
                {
                    Quaternion rib = around * Quaternion.Euler(0f, 0f, j * 11f);
                    hull.Box(assets.hullDark, Axis(-0.2f) + rib * Vector3.up * (EngineRadius + 0.03f), new Vector3(0.09f, 0.1f, 1.1f), rib, 0.02f);
                }
            }
            var engine = Finish(part).AddComponent<ShipEngine>();
            Tether(part.root, "Engine", Axis(0.2f) + Vector3.up * (EngineRadius + 0.02f), Vector3.up);

            var nozzle = new MeshBuilder();
            nozzle.Disc(assets.engineGlow, Axis(-1.55f), Vector3.back, 0.84f, 32);
            engine.nozzle = MeshObject(part.root, "Nozzle", nozzle);
            engine.exhaust = Exhaust(part.root, Axis(-1.62f), 0.78f, 7f);
            return engine;

            Vector3 Axis(float z) => new Vector3(0f, EngineHeight, z);
        }

        /// <summary>Reaches the back wall of the room in front.</summary>
        GameObject EngineMountFront(Transform parent)
        {
            const float wall = ShipPlan.RoomLength - EndFace;
            var part = new Part(parent, "Engine Mount (Front)");
            Vector3 from = new Vector3(0f, EngineHeight, wall + 0.02f), to = new Vector3(0f, EngineHeight, 1f);
            part.hull.Cylinder(assets.hullDark, from, to, 0.95f, 0.8f, 32, false);
            part.hull.Torus(assets.trim, from, Vector3.forward, 0.95f, 0.05f, 40, 8);
            return Finish(part);
        }

        /// <summary>Reaches the outer wall of a room on the right.</summary>
        GameObject EngineMountSide(Transform parent)
        {
            var part = new Part(parent, "Engine Mount (Side)");
            const float inner = 0.95f, wall = HalfWidth + 0.02f;
            foreach (var (material, y, height, narrower) in new[] { (assets.hull, 0.95f, 0.5f, 0f), (assets.hullDark, 0.85f, 0.7f, 0.18f) })
                part.hull.Extrude(material, new[]
                {
                    new Vector3(inner, y, 0.45f - narrower), new Vector3(wall, y, 0.95f - narrower),
                    new Vector3(wall, y, -0.75f + narrower), new Vector3(inner, y, -0.55f + narrower)
                }, Vector3.up * height);
            foreach (float z in new[] { -0.2f, 0.25f })
                part.hull.Cylinder(assets.trim, new Vector3(inner - 0.1f, 1.62f, z), new Vector3(wall, 1.72f, z), 0.05f, 0.05f, 10);
            return Finish(part);
        }

        /// <param name="side">1 for the right of the ship, -1 for the left.</param>
        GameObject Wing(Transform parent, float side)
        {
            var part = new Part(parent, side > 0f ? "Right Wing" : "Left Wing");
            const float root = -HalfWidth - 0.02f, tip = 2.1f;
            part.hull.Extrude(assets.hull, new[] { At(root, 0.7f, 1.6f), At(tip, 0.5f, -0.45f), At(tip, 0.5f, -1.65f), At(root, 0.7f, -1.7f) }, Vector3.up * 0.2f);
            // Thicker where it is attached
            part.hull.Extrude(assets.hullDark, new[] { At(root, 0.6f, 1.68f), At(-1.35f, 0.56f, 1.05f), At(-1.35f, 0.56f, -1.72f), At(root, 0.6f, -1.75f) }, Vector3.up * 0.38f);
            part.hull.Extrude(assets.hullAccent, new[] { At(1.1f, 0.535f, 0.03f), At(1.6f, 0.51f, -0.22f), At(1.6f, 0.51f, -1.68f), At(1.1f, 0.535f, -1.69f) }, Vector3.up * 0.225f);
            // Winglet
            part.hull.Extrude(assets.hullDark, new[] { At(tip, 0.25f, -0.4f), At(tip + 0.12f, 1.5f, -1.05f), At(tip + 0.12f, 1.5f, -1.75f), At(tip, 0.25f, -1.72f) }, Vector3.right * 0.1f);
            Tether(part.root, "Wing", At(0.3f, 0.78f, -0.9f), Vector3.up);
            return Finish(part);

            Vector3 At(float x, float y, float z) => new Vector3(x * side, y, z);
        }

        /// <summary>Around the top of a leg.</summary>
        GameObject GearHousing(Transform parent)
        {
            var part = new Part(parent, "Gear Housing");
            part.hull.Box(assets.hullDark, new Vector3(0f, 0.12f, 0f), new Vector3(0.75f, 0.5f, 1.7f), 0.1f);
            part.hull.Box(assets.hullAccent, new Vector3(0f, -0.02f, 0f), new Vector3(0.8f, 0.07f, 1.1f), 0.02f);
            part.hull.Cylinder(assets.trim, new Vector3(0f, -0.1f, 0f), new Vector3(0f, -0.2f, 0f), 0.27f, 0.24f, 20);
            return Finish(part);
        }
    }
}

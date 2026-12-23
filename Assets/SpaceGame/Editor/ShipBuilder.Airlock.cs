using UnityEngine;
using UnityEngine.UI;

namespace SpaceGame.EditorTools
{
    /// <summary>The airlock module on the left of the cabin, and the tether spots around the hull.</summary>
    public sealed partial class ShipBuilder
    {
        // Walls of the module along X, from the cabin outwards
        const float CabinFace = -1.40f, ChamberInner = -1.56f, ChamberOuter = -3.40f, HatchFace = -3.64f;
        const float ChamberRear = 0f, ChamberFront = 1.8f, ChamberHeight = 2.2f;
        const float ModuleRear = -0.3f, ModuleFront = 2.1f;
        const float DoorCenter = 0.9f;

        public Airlock Airlock { get; private set; }

        void BuildAirlock()
        {
            AirlockWalls();
            AirlockOutside();
            AirlockCollision();

            var spacewalk = player.GetComponent<Spacewalk>();
            Quaternion sideways = Quaternion.Euler(0f, 90f, 0f);
            SlidingDoor inner = Door("Airlock Inner Door", new Vector3((CabinFace + ChamberInner) * 0.5f, 0f, DoorCenter), sideways);
            inner.openDistance = 1.15f; // stays shut when you walk past to the cockpit
            SlidingDoor outer = Door("Airlock Hatch", new Vector3((ChamberOuter + HatchFace) * 0.5f, 0f, DoorCenter), sideways);
            outer.mode = DoorMode.Closed;

            Text sign = ScreenText(ship, "Airlock Sign", new Vector3(CabinFace + 0.01f, 2.275f, DoorCenter), Quaternion.Euler(0f, -90f, 0f), new Vector2(0.9f, 0.16f));
            sign.text = "<size=110>AIRLOCK</size>";
            sign.alignment = TextAnchor.MiddleCenter;

            // Control panel on the front wall
            Transform panel = Child(ship, "Airlock Panel");
            panel.localPosition = new Vector3(-2.45f, 1.35f, ChamberFront);
            var mesh = new MeshBuilder();
            mesh.Box(assets.console, new Vector3(0f, 0f, -0.03f), new Vector3(0.62f, 0.4f, 0.06f), 0.015f);
            mesh.Box(assets.screen, new Vector3(0f, 0.04f, -0.062f), new Vector3(0.54f, 0.24f, 0.006f), 0f);
            mesh.Box(assets.accent, new Vector3(0f, -0.14f, -0.07f), new Vector3(0.2f, 0.06f, 0.03f), 0.01f);
            MeshObject(panel, "Panel", mesh);
            var box = panel.gameObject.AddComponent<BoxCollider>();
            box.center = new Vector3(0f, 0f, -0.05f);
            box.size = new Vector3(0.7f, 0.5f, 0.14f);

            Airlock = panel.gameObject.AddComponent<Airlock>();
            Airlock.ship = Flight;
            Airlock.spacewalk = spacewalk;
            Airlock.innerDoor = inner;
            Airlock.outerDoor = outer;
            Airlock.status = ScreenText(panel, "Status", new Vector3(0f, 0.04f, -0.07f), Quaternion.identity, new Vector2(0.52f, 0.22f));
            Airlock.status.alignment = TextAnchor.MiddleCenter;
            Airlock.status.fontSize = 52;
            Airlock.hiss = Sound(panel, "Audio/airlock.wav", 0.6f, 0f);
            Airlock.lamp = PointLight("Airlock Lamp", new Vector3(-2.5f, 1.95f, DoorCenter), Color.white, 0.8f, 3.4f);
            Airlock.chamberCenter = new Vector3((ChamberInner + ChamberOuter) * 0.5f, 1.2f, DoorCenter);
            // Smaller than the room by the player's radius, and a little more at the doors
            Airlock.chamberSize = new Vector3(ChamberInner - ChamberOuter - 0.7f, 3f, ChamberFront - ChamberRear - 0.5f);
            Airlock.insideCollision = collision.gameObject;
            Airlock.tetherSpot = Tether("Airlock", new Vector3(-2.95f, 1.5f, ChamberRear), Vector3.forward);
        }

        void AirlockWalls()
        {
            // Chamber
            var low = new Vector3(ChamberOuter, 0f, ChamberRear);
            var high = new Vector3(ChamberInner, ChamberHeight, ChamberFront);
            exterior.Quad(assets.floor, low, new Vector3(high.x, 0f, low.z), new Vector3(high.x, 0f, high.z), new Vector3(low.x, 0f, high.z), Vector3.up);
            exterior.Quad(assets.wallDark, new Vector3(low.x, high.y, low.z), new Vector3(high.x, high.y, low.z), high, new Vector3(low.x, high.y, high.z), Vector3.down);
            exterior.Quad(assets.wall, low, new Vector3(high.x, 0f, low.z), new Vector3(high.x, high.y, low.z), new Vector3(low.x, high.y, low.z), Vector3.forward);
            exterior.Quad(assets.wall, new Vector3(low.x, 0f, high.z), new Vector3(high.x, 0f, high.z), high, new Vector3(low.x, high.y, high.z), Vector3.back);
            WallWithDoor(assets.wallDark, ChamberInner, Vector3.left, ChamberRear, ChamberFront, 0f, ChamberHeight);
            WallWithDoor(assets.wallDark, ChamberOuter, Vector3.right, ChamberRear, ChamberFront, 0f, ChamberHeight);

            // Cabin side, and the step where the hull widens again behind it
            WallWithDoor(assets.wall, CabinFace, Vector3.right, ModuleRear, 1.9f, 0f, 2.4f);
            float step = ModuleRear - 0.01f;
            exterior.Polygon(assets.wall, new[]
            {
                new Vector3(CabinFace, 0f, step), new Vector3(-1.6f, 0f, step), new Vector3(-2f, 0.4f, step),
                new Vector3(-2f, 1.85f, step), new Vector3(CabinFace, 2.4f, step)
            }, Vector3.back);

            foreach (Vector2 wall in new[] { new Vector2(ChamberInner, CabinFace), new Vector2(HatchFace, ChamberOuter) })
            {
                DoorLining(wall.x, wall.y);
                exterior.Transform = Matrix4x4.TRS(new Vector3(0f, 0f, DoorCenter), Quaternion.Euler(0f, 90f, 0f), Vector3.one);
                ShipShell.DoorSurround(exterior, assets.accent, wall.x, wall.y);
                exterior.Transform = Matrix4x4.identity;
            }

            // Oxygen bottles and ceiling lights
            for (int i = 0; i < 3; i++)
            {
                float x = -1.86f - i * 0.25f;
                interior.Cylinder(i == 1 ? assets.accent : assets.trim, new Vector3(x, 0.35f, 0.13f), new Vector3(x, 1.2f, 0.13f), 0.1f, 0.1f);
                interior.Cylinder(assets.wallDark, new Vector3(x, 1.2f, 0.13f), new Vector3(x, 1.32f, 0.13f), 0.035f, 0.035f, 8);
            }
            interior.Box(assets.wallDark, new Vector3(-2.11f, 0.8f, 0.13f), new Vector3(0.78f, 0.06f, 0.24f));
            foreach (float z in new[] { 0.25f, 1.55f })
                strips.Box(assets.lightStrip, new Vector3(-2.48f, ChamberHeight - 0.02f, z), new Vector3(1.5f, 0.03f, 0.07f), 0.01f);
        }

        void AirlockOutside()
        {
            // The casing grows out of the hull and tapers towards the hatch. Each entry: x, bottom, top.
            var profile = new[] { new Vector3(-1.5f, -0.36f, 2.76f), new Vector3(-2.7f, -0.36f, 2.76f), new Vector3(HatchFace, -0.15f, 2.5f) };
            for (int i = 0; i < 2; i++)
            {
                Vector3 a = profile[i], b = profile[i + 1];
                Material skin = i == 0 ? assets.hullAccent : assets.hull;
                exterior.Quad(skin, new Vector3(a.x, a.z, ModuleRear), new Vector3(b.x, b.z, ModuleRear),
                    new Vector3(b.x, b.z, ModuleFront), new Vector3(a.x, a.z, ModuleFront), Vector3.up);
                exterior.Quad(assets.hullDark, new Vector3(a.x, a.y, ModuleRear), new Vector3(b.x, b.y, ModuleRear),
                    new Vector3(b.x, b.y, ModuleFront), new Vector3(a.x, a.y, ModuleFront), Vector3.down);
                foreach (float z in new[] { ModuleRear, ModuleFront })
                    exterior.Quad(skin, new Vector3(a.x, a.y, z), new Vector3(b.x, b.y, z), new Vector3(b.x, b.z, z), new Vector3(a.x, a.z, z),
                        z < 0f ? Vector3.back : Vector3.forward);
            }
            WallWithDoor(assets.hull, HatchFace, Vector3.left, ModuleRear, ModuleFront, -0.15f, 2.5f);

            // Handrails and a light over the hatch
            foreach (float z in new[] { 0.17f, 1.63f })
            {
                float x = HatchFace - 0.1f;
                exterior.Cylinder(assets.accent, new Vector3(x, 0.5f, z), new Vector3(x, 1.7f, z), 0.025f, 0.025f, 10);
                foreach (float y in new[] { 0.55f, 1.65f })
                    exterior.Cylinder(assets.trim, new Vector3(HatchFace, y, z), new Vector3(x, y, z), 0.02f, 0.02f, 8);
            }
            strips.Box(assets.lightStrip, new Vector3(HatchFace - 0.03f, 2.3f, DoorCenter), new Vector3(0.05f, 0.07f, 0.9f), 0.01f);
        }

        /// <summary>A flat wall across X with the doorway left open.</summary>
        void WallWithDoor(Material material, float x, Vector3 facing, float rear, float front, float bottom, float top)
        {
            float doorRear = DoorCenter - DoorWidth * 0.5f, doorFront = DoorCenter + DoorWidth * 0.5f;
            WallPart(rear, doorRear, bottom, top);
            WallPart(doorFront, front, bottom, top);
            WallPart(doorRear, doorFront, DoorHeight, top);
            if (bottom < 0f) WallPart(doorRear, doorFront, bottom, 0f);

            void WallPart(float z0, float z1, float y0, float y1) =>
                exterior.Quad(material, new Vector3(x, y0, z0), new Vector3(x, y0, z1), new Vector3(x, y1, z1), new Vector3(x, y1, z0), facing);
        }

        /// <summary>The inside faces of a doorway, through the thickness of the wall.</summary>
        void DoorLining(float x0, float x1)
        {
            float rear = DoorCenter - DoorWidth * 0.5f, front = DoorCenter + DoorWidth * 0.5f;
            foreach (float z in new[] { rear, front })
                exterior.Quad(assets.trim, new Vector3(x0, 0f, z), new Vector3(x1, 0f, z), new Vector3(x1, DoorHeight, z), new Vector3(x0, DoorHeight, z),
                    z < DoorCenter ? Vector3.forward : Vector3.back);
            foreach (float y in new[] { 0f, DoorHeight })
                exterior.Quad(assets.trim, new Vector3(x0, y, rear), new Vector3(x1, y, rear), new Vector3(x1, y, front), new Vector3(x0, y, front),
                    y > 0f ? Vector3.down : Vector3.up);
        }

        /// <summary>Boxes for walking in the chamber. In vacuum the detailed hull takes over.</summary>
        void AirlockCollision()
        {
            float doorRear = DoorCenter - DoorWidth * 0.5f, doorFront = DoorCenter + DoorWidth * 0.5f;
            Block("Airlock Floor", new Vector3(-3.9f, -0.5f, -0.6f), new Vector3(-2.4f, 0f, 2.4f));
            Block("Airlock Ceiling", new Vector3(-3.9f, ChamberHeight, -0.6f), new Vector3(ChamberInner, 2.9f, 2.4f));
            Block("Airlock Rear Wall", new Vector3(-3.9f, 0f, -0.6f), new Vector3(CabinFace, 2.9f, ChamberRear));
            Block("Airlock Front Wall", new Vector3(-3.9f, 0f, ChamberFront), new Vector3(CabinFace, 2.9f, 2.4f));
            Block("Airlock Outer Wall", new Vector3(-3.9f, 0f, -0.6f), new Vector3(ChamberOuter, 2.9f, 2.4f));
            Block("Airlock Inner Wall", new Vector3(ChamberInner, 0f, ChamberRear), new Vector3(CabinFace, 2.9f, doorRear));
            Block("Airlock Inner Wall", new Vector3(ChamberInner, 0f, doorFront), new Vector3(CabinFace, 2.9f, ChamberFront));

            void Block(string name, Vector3 min, Vector3 max) => Solid(name, (min + max) * 0.5f, max - min);
        }

        void OutsideCollision(params Renderer[] surfaces)
        {
            Transform outside = Child(ship, "Outside Collision");
            foreach (Renderer surface in surfaces)
                Child(outside, surface.name).gameObject.AddComponent<MeshCollider>().sharedMesh =
                    surface.GetComponent<MeshFilter>().sharedMesh;
            outside.gameObject.SetActive(false);
            Airlock.outsideCollision = outside.gameObject;
        }

        // ---------------------------------------------------------------- Tether spots

        Mesh tetherBase, tetherRing;
        Material[] tetherBaseMaterials;

        void BuildTetherSpots()
        {
            Tether("Hatch", new Vector3(HatchFace, 1.3f, -0.1f), Vector3.left);
            Tether("Roof", new Vector3(0f, 2.73f, 0.6f), Vector3.up);
            Tether("Nose", new Vector3(0f, 0.69f, 6.9f), new Vector3(0f, 1.1f, 0.28f));
            Tether("Starboard", new Vector3(2.325f, 1.1f, 0.9f), Vector3.right);
            Tether("Belly", new Vector3(0f, -0.625f, -3f), Vector3.down);
            Tether("Spine", new Vector3(0f, 3.15f, -5.6f), Vector3.up);
            Tether("Stern", new Vector3(0f, 2.38f, -9f), Vector3.back);
            foreach (float side in new[] { -1f, 1f })
            {
                string which = side < 0f ? "Port" : "Starboard";
                Tether(which + " Engine", new Vector3(side * 3.9f, 1.81f, -5.5f), Vector3.up);
                Tether(which + " Wing", new Vector3(side * 6.95f, 0.675f, -8f), Vector3.up);
            }
        }

        TetherSpot Tether(string label, Vector3 position, Vector3 outward)
        {
            if (tetherBase == null) TetherMeshes();

            Transform holder = Child(ship, $"Tether Spot ({label})");
            holder.localPosition = position;
            holder.localRotation = Quaternion.LookRotation(Mathf.Abs(outward.normalized.z) > 0.9f ? Vector3.up : Vector3.forward, outward);
            holder.gameObject.layer = SpaceGame.Tether.IgnoredLayer;
            Draw(holder, "Base", tetherBase, tetherBaseMaterials);
            var box = holder.gameObject.AddComponent<BoxCollider>();
            box.center = new Vector3(0f, 0.15f, 0f);
            box.size = new Vector3(0.46f, 0.32f, 0.46f);

            var spot = holder.gameObject.AddComponent<TetherSpot>();
            spot.label = label;
            spot.spacewalk = player.GetComponent<Spacewalk>();
            spot.ring = Draw(holder, "Ring", tetherRing, assets.tetherGlow);
            spot.clip = Child(holder, "Clip");
            spot.clip.localPosition = new Vector3(0f, 0.3f, 0f);
            spot.sound = Sound(holder, "Audio/click.wav", 0.8f, 0f);
            return spot;
        }

        void TetherMeshes()
        {
            var plate = new MeshBuilder();
            plate.Box(assets.hullAccent, new Vector3(0f, 0.02f, 0f), new Vector3(0.36f, 0.06f, 0.36f), 0.015f);
            plate.Box(assets.trim, new Vector3(0f, 0.08f, 0f), new Vector3(0.14f, 0.08f, 0.1f), 0.01f);
            tetherBase = assets.Store(plate.ToMesh("Tether Base"));
            tetherBaseMaterials = plate.Materials;
            var ring = new MeshBuilder();
            ring.Torus(assets.tetherGlow, new Vector3(0f, 0.2f, 0f), Vector3.forward, 0.1f, 0.022f, 24, 8);
            tetherRing = assets.Store(ring.ToMesh("Tether Ring"));
        }

        static Renderer Draw(Transform parent, string name, Mesh mesh, params Material[] materials)
        {
            Transform holder = Child(parent, name);
            holder.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = holder.gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterials = materials;
            return renderer;
        }
    }
}

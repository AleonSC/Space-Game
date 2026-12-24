using UnityEngine;
using UnityEngine.UI;

namespace SpaceGame.EditorTools
{
    /// <summary>
    /// The airlock. It is made as if it was on the left of a room: its origin is on the floor, in the doorway to that room.
    /// </summary>
    public sealed partial class ShipBuilder
    {
        // Walls of the module along X, from the doorway outwards
        const float ChamberInner = -0.08f, ChamberOuter = -1.92f, HatchFace = -2.16f;
        const float ChamberHalf = 0.9f, ChamberHeight = 2.2f, ModuleHalf = 1.2f;

        public Airlock Airlock { get; private set; }

        void BuildAirlock()
        {
            var module = new Module(ship, "Airlock");
            Transform root = module.root;
            AirlockWalls(module);
            AirlockOutside(module);
            AirlockCollision(module.collision);

            Quaternion sideways = Quaternion.Euler(0f, 90f, 0f);
            SlidingDoor inner = Door(root, "Inner Door", Vector3.zero, sideways);
            SlidingDoor outer = Door(root, "Hatch", new Vector3((ChamberOuter + HatchFace) * 0.5f, 0f, 0f), sideways);
            outer.mode = DoorMode.Closed;

            // On the sloping wall over the doorway in the room
            Quaternion slope = Quaternion.LookRotation(new Vector3(-0.55f, 0.6f, 0f), Vector3.up);
            var middle = new Vector3(HalfWidth - (PortalFace + 1.4f) * 0.5f, (PortalTop + 2.4f) * 0.5f, 0f);
            module.fixtures.Box(assets.console, middle, new Vector3(0.95f, 0.2f, 0.05f), slope, 0.01f);
            Text sign = ScreenText(root, "Sign", middle + slope * Vector3.back * 0.03f, slope, new Vector2(0.9f, 0.16f));
            sign.text = "<size=120>AIRLOCK</size>";
            sign.alignment = TextAnchor.MiddleCenter;

            // Control panel on the front wall
            Transform panel = Child(root, "Panel");
            panel.localPosition = new Vector3(-0.97f, 1.35f, ChamberHalf);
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
            Airlock.spacewalk = player.GetComponent<Spacewalk>();
            Airlock.module = root;
            Airlock.ramp = BuildRamp(root);
            Docking.airlock = Airlock;
            Docking.tube = BuildBoardingTube(root);
            Docking.clamp = Sound(ship, "Audio/clamp.wav", 0.7f, 0f);
            Airlock.innerDoor = inner;
            Airlock.outerDoor = outer;
            Airlock.status = ScreenText(panel, "Status", new Vector3(0f, 0.04f, -0.07f), Quaternion.identity, new Vector2(0.52f, 0.22f));
            Airlock.status.alignment = TextAnchor.MiddleCenter;
            Airlock.status.fontSize = 52;
            Airlock.hiss = Sound(panel, "Audio/airlock.wav", 0.6f, 0f);
            Airlock.lamp = PointLight(root, "Lamp", new Vector3(-1.02f, 1.95f, 0f), Color.white, 0.8f, 3.4f);
            Airlock.chamberCenter = new Vector3((ChamberInner + ChamberOuter) * 0.5f, 1.2f, 0f);
            // Smaller than the room by the player's radius, and a little more at the doors
            Airlock.chamberSize = new Vector3(ChamberInner - ChamberOuter - 0.7f, 3f, ChamberHalf * 2f - 0.5f);
            Airlock.tetherSpot = Tether(root, "Airlock", new Vector3(-1.47f, 1.5f, -ChamberHalf), Vector3.forward);
            Tether(root, "Hatch", new Vector3(HatchFace, 1.3f, 1.03f), Vector3.left);

            Finish(module);
            Airlock.insideCollision = new[] { cockpit.collision.gameObject, module.collision.gameObject };
            Airlock.outsideCollision = new[] { cockpit.outside.gameObject, module.outside.gameObject };
        }

        void AirlockWalls(Module module)
        {
            MeshBuilder walls = module.walls;
            var low = new Vector3(ChamberOuter, 0f, -ChamberHalf);
            var high = new Vector3(ChamberInner, ChamberHeight, ChamberHalf);
            walls.Quad(assets.floor, low, new Vector3(high.x, 0f, low.z), new Vector3(high.x, 0f, high.z), new Vector3(low.x, 0f, high.z), Vector3.up);
            walls.Quad(assets.wallDark, new Vector3(low.x, high.y, low.z), new Vector3(high.x, high.y, low.z), high, new Vector3(low.x, high.y, high.z), Vector3.down);
            walls.Quad(assets.wall, low, new Vector3(high.x, 0f, low.z), new Vector3(high.x, high.y, low.z), new Vector3(low.x, high.y, low.z), Vector3.forward);
            walls.Quad(assets.wall, new Vector3(low.x, 0f, high.z), new Vector3(high.x, 0f, high.z), high, new Vector3(low.x, high.y, high.z), Vector3.back);
            WallWithDoor(walls, assets.wallDark, ChamberInner, Vector3.left, ChamberHalf, 0f, ChamberHeight);
            WallWithDoor(walls, assets.wallDark, ChamberOuter, Vector3.right, ChamberHalf, 0f, ChamberHeight);
            DoorLining(walls, ChamberInner, 0f);
            DoorLining(walls, HatchFace, ChamberOuter);
            foreach (float x in new[] { ChamberInner - 0.02f, ChamberOuter + 0.02f }) AirlockTrim(walls, x);

            // Oxygen bottles and ceiling lights
            float rear = -ChamberHalf + 0.13f;
            for (int i = 0; i < 3; i++)
            {
                float x = -0.38f - i * 0.25f;
                module.fixtures.Cylinder(i == 1 ? assets.accent : assets.trim, new Vector3(x, 0.35f, rear), new Vector3(x, 1.2f, rear), 0.1f, 0.1f);
                module.fixtures.Cylinder(assets.wallDark, new Vector3(x, 1.2f, rear), new Vector3(x, 1.32f, rear), 0.035f, 0.035f, 8);
            }
            module.fixtures.Box(assets.wallDark, new Vector3(-0.63f, 0.8f, rear), new Vector3(0.78f, 0.06f, 0.24f));
            var strips = new MeshBuilder();
            foreach (float z in new[] { -0.65f, 0.65f })
                strips.Box(assets.lightStrip, new Vector3(-1f, ChamberHeight - 0.02f, z), new Vector3(1.5f, 0.03f, 0.07f), 0.01f);
            strips.Box(assets.lightStrip, new Vector3(HatchFace - 0.03f, 2.3f, 0f), new Vector3(0.05f, 0.07f, 0.9f), 0.01f); // over the hatch
            LightStrips(module.root, strips);
        }

        void AirlockOutside(Module module)
        {
            MeshBuilder exterior = module.hull;
            // The casing grows out of the room and tapers towards the hatch. Each entry: x, bottom, top.
            var profile = new[] { new Vector3(0f, -0.36f, 2.76f), new Vector3(-1.2f, -0.36f, 2.76f), new Vector3(HatchFace, -0.15f, 2.5f) };
            for (int i = 0; i < 2; i++)
            {
                Vector3 a = profile[i], b = profile[i + 1];
                Material skin = i == 0 ? assets.hullAccent : assets.hull;
                exterior.Quad(skin, new Vector3(a.x, a.z, -ModuleHalf), new Vector3(b.x, b.z, -ModuleHalf),
                    new Vector3(b.x, b.z, ModuleHalf), new Vector3(a.x, a.z, ModuleHalf), Vector3.up);
                exterior.Quad(assets.hullDark, new Vector3(a.x, a.y, -ModuleHalf), new Vector3(b.x, b.y, -ModuleHalf),
                    new Vector3(b.x, b.y, ModuleHalf), new Vector3(a.x, a.y, ModuleHalf), Vector3.down);
                foreach (float z in new[] { -ModuleHalf, ModuleHalf })
                    exterior.Quad(skin, new Vector3(a.x, a.y, z), new Vector3(b.x, b.y, z), new Vector3(b.x, b.z, z), new Vector3(a.x, a.z, z),
                        z < 0f ? Vector3.back : Vector3.forward);
            }
            WallWithDoor(exterior, assets.hull, HatchFace, Vector3.left, ModuleHalf, -0.15f, 2.5f);
            AirlockTrim(exterior, HatchFace - 0.02f);
            // The room is wider than the module: this closes what would be the way to a room beside it.
            foreach (float side in new[] { -1f, 1f })
                exterior.Quad(assets.hull, new Vector3(0f, -0.35f, side * ModuleHalf), new Vector3(0f, -0.35f, side * HalfLength),
                    new Vector3(0f, 2.75f, side * HalfLength), new Vector3(0f, 2.75f, side * ModuleHalf), Vector3.left);

            // Handrails
            foreach (float z in new[] { -0.73f, 0.73f })
            {
                float x = HatchFace - 0.1f;
                exterior.Cylinder(assets.accent, new Vector3(x, 0.5f, z), new Vector3(x, 1.7f, z), 0.025f, 0.025f, 10);
                foreach (float y in new[] { 0.55f, 1.65f })
                    exterior.Cylinder(assets.trim, new Vector3(HatchFace, y, z), new Vector3(x, y, z), 0.02f, 0.02f, 8);
            }
        }

        void AirlockTrim(MeshBuilder mesh, float x)
        {
            mesh.Transform = Matrix4x4.TRS(Vector3.zero, Quaternion.Euler(0f, 90f, 0f), Vector3.one);
            ShipShell.DoorTrim(mesh, assets.accent, x, DoorWidth * 0.5f);
            mesh.Transform = Matrix4x4.identity;
        }

        /// <summary>A flat wall across X with the doorway left open.</summary>
        static void WallWithDoor(MeshBuilder mesh, Material material, float x, Vector3 facing, float halfWidth, float bottom, float top)
        {
            const float door = DoorWidth * 0.5f;
            WallPart(-halfWidth, -door, bottom, top);
            WallPart(door, halfWidth, bottom, top);
            WallPart(-door, door, DoorHeight, top);
            if (bottom < 0f) WallPart(-door, door, bottom, 0f);

            void WallPart(float z0, float z1, float y0, float y1) =>
                mesh.Quad(material, new Vector3(x, y0, z0), new Vector3(x, y0, z1), new Vector3(x, y1, z1), new Vector3(x, y1, z0), facing);
        }

        /// <summary>The inside faces of a doorway, through the thickness of the wall.</summary>
        void DoorLining(MeshBuilder mesh, float x0, float x1)
        {
            const float door = DoorWidth * 0.5f;
            foreach (float z in new[] { -door, door })
                mesh.Quad(assets.trim, new Vector3(x0, 0f, z), new Vector3(x1, 0f, z), new Vector3(x1, DoorHeight, z), new Vector3(x0, DoorHeight, z),
                    z < 0f ? Vector3.forward : Vector3.back);
            foreach (float y in new[] { 0f, DoorHeight })
                mesh.Quad(assets.trim, new Vector3(x0, y, -door), new Vector3(x1, y, -door), new Vector3(x1, y, door), new Vector3(x0, y, door),
                    y > 0f ? Vector3.down : Vector3.up);
        }

        /// <summary>Boxes for walking in the chamber. In vacuum the detailed hull takes over.</summary>
        static void AirlockCollision(Transform collision)
        {
            const float door = DoorWidth * 0.5f, end = HatchFace - 0.26f, side = ModuleHalf;
            Block("Floor", new Vector3(end, -0.5f, -side), new Vector3(0f, 0f, side));
            Block("Ceiling", new Vector3(end, ChamberHeight, -side), new Vector3(0f, 2.9f, side));
            Block("Rear Wall", new Vector3(end, 0f, -side), new Vector3(0f, 2.9f, -ChamberHalf));
            Block("Front Wall", new Vector3(end, 0f, ChamberHalf), new Vector3(0f, 2.9f, side));
            Block("Outer Wall", new Vector3(end, 0f, -side), new Vector3(ChamberOuter, 2.9f, side));
            Block("Inner Wall", new Vector3(ChamberInner, 0f, -ChamberHalf), new Vector3(0f, 2.9f, -door));
            Block("Inner Wall", new Vector3(ChamberInner, 0f, door), new Vector3(0f, 2.9f, ChamberHalf));

            void Block(string name, Vector3 min, Vector3 max) => Solid(collision, name, (min + max) * 0.5f, max - min);
        }

        public static void MeshSolid(Transform parent, Renderer surface) =>
            Child(parent, surface.name + " Collision").gameObject.AddComponent<MeshCollider>().sharedMesh =
                surface.GetComponent<MeshFilter>().sharedMesh;

        // ---------------------------------------------------------------- Boarding tube

        /// <summary>Slides out of the hatch, to the docking port of a station.</summary>
        BoardingTube BuildBoardingTube(Transform module)
        {
            const int count = 32;
            const float width = 1.6f, top = 2.13f;
            Transform holder = Child(module, "Boarding Tube");
            holder.localPosition = new Vector3(HatchFace, 0f, 0f);
            holder.localRotation = Quaternion.LookRotation(Vector3.left);

            var mesh = new MeshBuilder();
            Vector2[] inner = Outline(0f), outer = Outline(0.05f), rib = Outline(0.11f), lip = Outline(-0.03f);
            Ring(assets.fabric, assets.hullDark, inner, outer, 0f, 1f);
            foreach (float z in new[] { 0f, 0.5f }) Ring(assets.trim, assets.hullAccent, lip, rib, z, z + 0.07f);
            mesh.Box(assets.floor, new Vector3(0f, 0.005f, 0.5f), new Vector3(1f, 0.02f, 1f), 0f);
            foreach (float x in new[] { -0.53f, 0.53f }) mesh.Box(assets.lightStrip, new Vector3(x, 0.012f, 0.53f), new Vector3(0.025f, 0.012f, 0.86f), 0f);

            var tube = holder.gameObject.AddComponent<BoardingTube>();
            tube.sections = new Transform[count];
            Mesh shared = assets.Store(mesh.ToMesh("Boarding Tube"));
            for (int i = 0; i < count; i++)
            {
                tube.sections[i] = Child(holder, "Section");
                // Each a little smaller than the one before, so that they fit into each other
                float size = 1f - i * 0.0015f;
                Draw(tube.sections[i], "Model", shared, mesh.Materials).transform.localScale = new Vector3(size, 1f, 1f);
                tube.sections[i].gameObject.SetActive(false);
            }
            tube.walls = new[]
            {
                Side(new Vector3(0f, -0.1f, 0f), new Vector3(width + 0.4f, 0.2f, 1f)), Side(new Vector3(0f, top + 0.1f, 0f), new Vector3(width + 0.4f, 0.2f, 1f)),
                Side(new Vector3(-width * 0.5f - 0.1f, top * 0.5f, 0f), new Vector3(0.2f, top, 1f)), Side(new Vector3(width * 0.5f + 0.1f, top * 0.5f, 0f), new Vector3(0.2f, top, 1f))
            };
            tube.lamp = PointLight(holder, "Lamp", new Vector3(0f, 1.9f, 1f), new Color(0.88f, 0.95f, 1f), 0.8f, 5f);
            tube.servo = Sound(holder, "Audio/door.wav", 0.6f, 0f);
            tube.servo.pitch = 0.4f;
            return tube;

            BoxCollider Side(Vector3 center, Vector3 size)
            {
                var box = holder.gameObject.AddComponent<BoxCollider>();
                box.center = center;
                box.size = size;
                return box;
            }

            // Straight up from the floor, with sloping corners at the top
            Vector2[] Outline(float larger)
            {
                float half = width * 0.5f + larger, high = top + larger;
                const float corner = 0.35f;
                return new[] { new Vector2(-half, -larger), new Vector2(half, -larger), new Vector2(half, high - corner), new Vector2(half - corner, high), new Vector2(corner - half, high), new Vector2(-half, high - corner) };
            }

            void Ring(Material within, Material without, Vector2[] small, Vector2[] large, float from, float to)
            {
                var middle = new Vector2(0f, top * 0.5f);
                for (int i = 0; i < small.Length; i++)
                {
                    int next = (i + 1) % small.Length;
                    Vector2 a = small[i], b = small[next], c = large[i], d = large[next], outward = (a + b) * 0.5f - middle;
                    mesh.Quad(within, At(a, from), At(b, from), At(b, to), At(a, to), -outward);
                    mesh.Quad(without, At(c, from), At(d, from), At(d, to), At(c, to), outward);
                    mesh.Quad(without, At(a, from), At(b, from), At(d, from), At(c, from), Vector3.back);
                    mesh.Quad(without, At(a, to), At(b, to), At(d, to), At(c, to), Vector3.forward);
                }
            }

            static Vector3 At(Vector2 point, float z) => new Vector3(point.x, point.y, z);
        }

        // ---------------------------------------------------------------- Tether spots

        Mesh tetherBase, tetherRing;
        Material[] tetherBaseMaterials;

        TetherSpot Tether(Transform parent, string label, Vector3 position, Vector3 outward)
        {
            if (tetherBase == null) TetherMeshes();

            Transform holder = Child(parent, $"Tether Spot ({label})");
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

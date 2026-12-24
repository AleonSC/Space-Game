using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace SpaceGame.EditorTools
{
    /// <summary>
    /// Builds the cockpit with the helm, and the kit with the parts and the furniture.
    /// The game makes the rest of the ship out of blocks and that kit.
    /// </summary>
    public sealed partial class ShipBuilder
    {
        public const float DoorWidth = 1.1f;
        public const float DoorHeight = 2.05f;

        readonly AssetLibrary assets;
        readonly Transform ship;
        readonly Transform player;
        readonly CameraRig cameraRig;
        readonly Module cockpit;

        /// <summary>
        /// Something the player can be in, that is made once. It has boxes to walk around in, and in vacuum
        /// the detailed meshes to float around.
        /// </summary>
        sealed class Module
        {
            public readonly Transform root, collision, outside;
            public readonly MeshBuilder walls = new MeshBuilder(), fixtures = new MeshBuilder(), hull = new MeshBuilder(), glass = new MeshBuilder();

            public Module(Transform ship, string name)
            {
                root = Child(ship, name);
                collision = Child(root, "Collision");
                outside = Child(root, "Outside Collision");
                outside.gameObject.SetActive(false);
            }
        }

        public ShipFlight Flight { get; }
        public ShipHull Hull { get; }
        public PilotSeat Seat { get; private set; }
        public CockpitDisplay Display { get; private set; }
        public ShipStructure Structure { get; }
        public ChaseView Chase { get; private set; }
        public BuildCamera Outside { get; private set; }
        public WarpDrive Warp { get; }
        public LandingGear Gear { get; }
        public Docking Docking { get; }
        public CrewMember Crew { get; private set; }

        public ShipBuilder(AssetLibrary assets, Transform player, CameraRig cameraRig)
        {
            this.assets = assets;
            this.player = player;
            this.cameraRig = cameraRig;
            ship = new GameObject("Ship").transform;
            cockpit = new Module(ship, "Cockpit");
            Hull = ship.gameObject.AddComponent<ShipHull>();
            Flight = ship.gameObject.AddComponent<ShipFlight>();
            Flight.hull = Hull;
            Warp = Flight.warp = ship.gameObject.AddComponent<WarpDrive>();
            Warp.ship = Flight;
            Gear = Flight.gear = ship.gameObject.AddComponent<LandingGear>();
            Gear.ship = Flight;
            Gear.cameraRig = cameraRig;
            Docking = Flight.docking = ship.gameObject.AddComponent<Docking>();
            Docking.ship = Flight;
            Docking.player = player;
            Docking.cameraRig = cameraRig;
            Structure = ship.gameObject.AddComponent<ShipStructure>();
        }

        public void Build()
        {
            new ShipShell(assets, cockpit.walls, cockpit.hull, cockpit.glass).Build();
            CockpitBack();
            Walls();
            BuildCockpit();
            CockpitLights();
            Finish(cockpit);
            BuildAirlock();
            BuildLandingGear();
            BuildDrone();
            Effects();
            Views();
            Tether(cockpit.root, "Nose", new Vector3(0f, 0.69f, 6.9f), new Vector3(0f, 1.1f, 0.28f));
            Tether(cockpit.root, "Cockpit", new Vector3(0f, 2.68f, 2.6f), Vector3.up);
            Tether(cockpit.root, "Belly", new Vector3(0f, -0.33f, 3f), Vector3.down);

            Structure.kit = BuildKit();
            Structure.blocks = BuildBlocks();
            Structure.neon = BuildNeon();
            Structure.parts = Child(ship, "Parts");
            Structure.lamps = Child(ship, "Lamps");
            Structure.furniture = Child(ship, "Furniture");
            Structure.airlock = Airlock.module;
            Structure.player = player.GetComponent<PlayerController>();
            Structure.flight = Flight;
            Structure.chaseView = Chase;
            BuildCrew();
            Structure.windows = new[] { new Vector3(-1.87f, 1.33f, 3.54f), new Vector3(1.87f, 1.33f, 3.54f), new Vector3(0f, 1.6f, 5.2f) };
        }

        /// <summary>
        /// The back wall of the cockpit, which the rest of the ship is built onto. It fills whole blocks, with a door in the middle.
        /// </summary>
        void CockpitBack()
        {
            const float rear = ShipPlan.CockpitRear, front = rear + 0.12f, half = DoorWidth * 0.5f;
            Rect plate = Rect.MinMaxRect(-2.5f, -0.5f, 2.5f, 3f), door = Rect.MinMaxRect(-half, 0f, half, DoorHeight);
            MeshBuilder hull = cockpit.hull;
            var outline = new List<Vector3>();
            foreach (Vector2 corner in new[] { plate.min, new Vector2(plate.xMax, plate.yMin), plate.max, new Vector2(plate.xMin, plate.yMax) })
                outline.Add(new Vector3(corner.x, corner.y, front));
            WithHole(hull, assets.hull, outline, door, Vector3.forward);
            WithHole(cockpit.walls, assets.wall, outline.ConvertAll(point => new Vector3(point.x, point.y, rear)), door, Vector3.back);
            for (int i = 0; i < 4; i++)
            {
                Vector3 a = outline[i], b = outline[(i + 1) % 4], depth = Vector3.back * (front - rear);
                hull.Quad(assets.hullDark, a, b, b + depth, a + depth, (a + b) * 0.5f - new Vector3(0f, 1.25f, front));
            }

            // What can be seen of it from the pilot's seat
            WithHole(cockpit.walls, assets.wallDark, new List<Vector3>(ShipShell.InnerCabin(front + 0.01f).Points), door, Vector3.forward);
            foreach (float x in new[] { -half, half })
                cockpit.walls.Quad(assets.trim, new Vector3(x, 0f, rear), new Vector3(x, 0f, front), new Vector3(x, DoorHeight, front), new Vector3(x, DoorHeight, rear), Vector3.left * x);
            cockpit.walls.Quad(assets.trim, new Vector3(-half, DoorHeight, rear), new Vector3(half, DoorHeight, rear), new Vector3(half, DoorHeight, front), new Vector3(-half, DoorHeight, front), Vector3.down);
            foreach (float z in new[] { rear - 0.02f, front + 0.03f }) ShipShell.DoorTrim(cockpit.walls, assets.accent, z, half);

            // A seam where the body of the cockpit comes out of it
            Vector3[] body = ShipShell.OuterCabin(front).Points;
            var middle = new Vector3(0f, 1.2f, front);
            for (int i = 0; i < body.Length; i++)
            {
                Vector3 a = body[i], b = body[(i + 1) % body.Length];
                hull.Extrude(assets.trim, new[] { Vector3.LerpUnclamped(middle, a, 0.97f), Vector3.LerpUnclamped(middle, b, 0.97f), Vector3.LerpUnclamped(middle, b, 1.035f), Vector3.LerpUnclamped(middle, a, 1.035f) }, Vector3.forward * 0.07f);
            }

            Block("Back Wall", plate.xMin, -half, plate.yMin, plate.yMax);
            Block("Back Wall", half, plate.xMax, plate.yMin, plate.yMax);
            Block("Over The Door", -half, half, DoorHeight, plate.yMax);
            Structure.cockpitDoor = Door(cockpit.root, "Door", new Vector3(0f, 0f, (rear + front) * 0.5f), Quaternion.identity);

            void Block(string name, float x0, float x1, float y0, float y1) =>
                Solid(cockpit.collision, name, new Vector3(x0 + x1, y0 + y1, rear + front) * 0.5f, new Vector3(x1 - x0, y1 - y0, front - rear));
        }

        static void WithHole(MeshBuilder mesh, Material material, List<Vector3> outline, Rect hole, Vector3 facing)
        {
            List<Vector3> middle = ShipShell.Clip(ShipShell.Clip(outline, Vector3.right, hole.xMax), Vector3.left, -hole.xMin);
            Part(ShipShell.Clip(outline, Vector3.right, hole.xMin));
            Part(ShipShell.Clip(outline, Vector3.left, -hole.xMax));
            Part(ShipShell.Clip(middle, Vector3.up, hole.yMin));
            Part(ShipShell.Clip(middle, Vector3.down, -hole.yMax));

            void Part(List<Vector3> points)
            {
                if (points.Count >= 3) mesh.Polygon(material, points, facing);
            }
        }

        void CockpitLights()
        {
            var strips = new MeshBuilder();
            strips.Box(assets.lightStrip, new Vector3(0f, 2.33f, 2.18f), new Vector3(1.3f, 0.03f, 0.08f), 0.01f);
            Structure.cockpitStrips = new[] { LightStrips(cockpit.root, strips) };
            Structure.cockpitLights = new[] { PointLight(cockpit.root, "Light", new Vector3(0f, 1.8f, 2.9f), new Color(0.88f, 0.95f, 1f), 1.2f, 4.5f) };
        }

        BlockView BuildBlocks()
        {
            var view = Child(ship, "Blocks").gameObject.AddComponent<BlockView>();
            view.kit = Structure.kit;
            view.lamp = PointLight(Structure.kit.transform, "Lamp", Vector3.zero, Color.white, 1.3f, 7f);
            return view;
        }

        NeonView BuildNeon()
        {
            var view = Child(ship, "Neon").gameObject.AddComponent<NeonView>();
            view.material = assets.neon;
            view.lamp = PointLight(Structure.kit.transform, "Neon Light", Vector3.zero, Color.white, 0.55f, 3.5f);
            return view;
        }

        void Finish(Module module)
        {
            Renderer hull = MeshObject(module.root, "Hull", module.hull), walls = MeshObject(module.root, "Walls", module.walls);
            MeshObject(module.root, "Fixtures", module.fixtures);
            MeshSolid(module.outside, hull);
            MeshSolid(module.outside, walls); // also the chamber of the airlock
            if (module.glass.Materials.Length > 0) MeshSolid(module.outside, Pane(module.root, module.glass));
        }

        public Renderer Pane(Transform parent, MeshBuilder glass)
        {
            Renderer pane = MeshObject(parent, "Windows", glass);
            pane.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return pane;
        }

        Renderer LightStrips(Transform parent, MeshBuilder strips)
        {
            Renderer strip = MeshObject(parent, "Light Strips", strips);
            strip.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return strip;
        }

        // ---------------------------------------------------------------- Cockpit

        /// <summary>Plain boxes keep the player in. Simpler and sturdier than colliding with the detailed mesh.</summary>
        void Walls()
        {
            Solid(cockpit.collision, "Floor", new Vector3(0f, -0.25f, 4.5f), new Vector3(5f, 0.5f, 5f));
            Solid(cockpit.collision, "Ceiling", new Vector3(0f, 2.65f, 4.5f), new Vector3(5f, 0.5f, 5f));
            foreach (float side in new[] { -1f, 1f })
                Solid(cockpit.collision, "Side Wall", new Vector3(side * 1.78f, 1.2f, 3.6f), new Vector3(0.5f, 3f, 3.3f), Quaternion.Euler(0f, side * -9f, 0f));
        }

        void BuildCockpit()
        {
            MeshBuilder fixtures = cockpit.fixtures;
            // Dashboard, wrapping round the pilot
            var tilt = Quaternion.Euler(-28f, 0f, 0f);
            fixtures.Box(assets.wallDark, new Vector3(0f, 0.36f, 5.05f), new Vector3(2.1f, 0.72f, 0.6f), 0.02f);
            fixtures.Box(assets.console, new Vector3(0f, 0.74f, 4.95f), new Vector3(2.3f, 0.07f, 0.75f), 0.02f);
            foreach (int i in new[] { -1, 0, 1 })
            {
                var position = new Vector3(i * 0.62f, 0.90f, 5.02f - Mathf.Abs(i) * 0.06f);
                Quaternion turn = Quaternion.Euler(0f, i * 18f, 0f) * Quaternion.Euler(28f, 0f, 0f);
                fixtures.Box(assets.console, position, new Vector3(0.6f, 0.34f, 0.05f), turn, 0.015f);
                fixtures.Box(assets.screen, position + turn * new Vector3(0f, 0f, -0.028f), new Vector3(0.55f, 0.29f, 0.006f), turn, 0f);
            }
            Solid(cockpit.collision, "Dashboard", new Vector3(0f, 0.5f, 5.3f), new Vector3(2.6f, 1f, 1.1f));

            // Side consoles
            foreach (float side in new[] { -1f, 1f })
            {
                Quaternion toe = Quaternion.Euler(0f, side * -9f, 0f);
                fixtures.Box(assets.wallDark, new Vector3(side * 1.22f, 0.32f, 3.95f), new Vector3(0.45f, 0.64f, 1.5f), toe, 0.02f);
                fixtures.Box(assets.console, new Vector3(side * 1.2f, 0.67f, 3.95f), new Vector3(0.5f, 0.06f, 1.55f), toe, 0.02f);
                for (int i = 0; i < 6; i++)
                    fixtures.Box(i % 3 == 0 ? assets.accent : assets.trim,
                        new Vector3(side * (1.24f - i * 0.02f), 0.715f, 3.45f + i * 0.2f), new Vector3(0.22f, 0.03f, 0.07f), toe, 0.008f);
                Solid(cockpit.collision, "Side Console", new Vector3(side * 1.25f, 0.35f, 3.95f), new Vector3(0.5f, 0.7f, 1.6f), toe);
            }

            // Overhead panel
            fixtures.Box(assets.console, new Vector3(0f, 2.2f, 3.3f), new Vector3(0.9f, 0.08f, 1.1f), 0.02f);
            for (int i = 0; i < 10; i++)
                fixtures.Box(i % 4 == 1 ? assets.accent : assets.trim,
                    new Vector3(-0.3f + i % 5 * 0.15f, 2.15f, 3.1f + i / 5 * 0.3f), new Vector3(0.05f, 0.03f, 0.1f), 0.008f);

            // Seat
            Transform seat = Child(cockpit.root, "Pilot Seat");
            seat.localPosition = new Vector3(0f, 0f, 3.75f);
            var chair = new MeshBuilder();
            var recline = Quaternion.Euler(-10f, 0f, 0f);
            chair.Cylinder(assets.trim, Vector3.zero, new Vector3(0f, 0.3f, 0f), 0.2f, 0.1f);
            chair.Box(assets.wallDark, new Vector3(0f, 0.34f, 0f), new Vector3(0.56f, 0.1f, 0.56f), 0.03f);
            chair.Box(assets.fabric, new Vector3(0f, 0.43f, 0.02f), new Vector3(0.5f, 0.12f, 0.54f), 0.05f);
            chair.Box(assets.wallDark, new Vector3(0f, 0.78f, -0.33f), new Vector3(0.56f, 0.8f, 0.08f), recline, 0.03f);
            chair.Box(assets.fabric, new Vector3(0f, 0.76f, -0.26f), new Vector3(0.46f, 0.66f, 0.1f), recline, 0.045f);
            chair.Box(assets.fabric, new Vector3(0f, 1.2f, -0.37f), new Vector3(0.3f, 0.2f, 0.12f), recline, 0.05f);
            foreach (float side in new[] { -1f, 1f })
            {
                chair.Box(assets.console, new Vector3(side * 0.33f, 0.62f, 0f), new Vector3(0.09f, 0.06f, 0.44f), 0.02f);
                chair.Cylinder(side > 0f ? assets.accent : assets.trim,
                    new Vector3(side * 0.33f, 0.64f, 0.18f), new Vector3(side * 0.33f, 0.78f, 0.2f), 0.022f, 0.028f, 10);
            }
            MeshObject(seat, "Chair", chair);
            var box = seat.gameObject.AddComponent<BoxCollider>();
            box.center = new Vector3(0f, 0.65f, -0.08f);
            box.size = new Vector3(0.66f, 1.3f, 0.7f);

            Seat = seat.gameObject.AddComponent<PilotSeat>();
            Seat.ship = Flight;
            Seat.cameraRig = cameraRig;
            Seat.pilotHead = Child(seat, "Pilot Head");
            Seat.pilotHead.localPosition = new Vector3(0f, 1.24f, 0.05f);
            Seat.standPoint = Child(seat, "Stand Point");
            Seat.standPoint.localPosition = new Vector3(0f, 0.02f, -0.95f);

            Transform displays = Child(cockpit.root, "Dashboard Displays");
            Display = displays.gameObject.AddComponent<CockpitDisplay>();
            Display.ship = Flight;
            Display.hull = Hull;
            var texts = new Text[3];
            for (int i = 0; i < 3; i++)
            {
                int column = i - 1;
                var position = new Vector3(column * 0.62f, 0.90f, 5.02f - Mathf.Abs(column) * 0.06f);
                Quaternion turn = Quaternion.Euler(0f, column * 18f, 0f) * Quaternion.Euler(28f, 0f, 0f);
                texts[i] = ScreenText(displays, "Screen Text", position + turn * new Vector3(0f, 0f, -0.034f), turn, new Vector2(0.51f, 0.26f));
                texts[i].lineSpacing = 0.92f;
                texts[i].rectTransform.offsetMin = new Vector2(26f, 14f);
                texts[i].rectTransform.offsetMax = new Vector2(-20f, -14f);
                Image frame = HudBuilder.Sliced(texts[i].transform.parent, "Frame", "button", HudBuilder.Center, Vector2.zero, Vector2.zero, new Color(0.45f, 0.9f, 1f, 0.5f));
                HudBuilder.Stretch(frame.rectTransform);
                frame.transform.SetAsFirstSibling();
            }
            Display.throttle = HudBuilder.Bar(texts[1].transform.parent, "THROTTLE", new Vector2(0f, 26f), 450f);
            Display.integrity = HudBuilder.Bar(texts[2].transform.parent, "HULL", new Vector2(0f, 26f), 450f);
            Display.navigation = texts[0];
            Display.flight = texts[1];
            Display.systems = texts[2];
        }

        // ---------------------------------------------------------------- Lights, effects and views

        public static Light PointLight(Transform parent, string name, Vector3 position, Color color, float intensity, float range)
        {
            Transform holder = Child(parent, name);
            holder.localPosition = position;
            var light = holder.gameObject.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = color;
            light.intensity = intensity;
            light.range = range;
            light.shadows = LightShadows.None;
            return light;
        }

        void Effects()
        {
            var effects = Structure.effects = ship.gameObject.AddComponent<ShipEffects>();
            effects.ship = Flight;
            effects.cameraRig = cameraRig;
            effects.spacewalk = player.GetComponent<Spacewalk>();
            effects.player = player.GetComponent<PlayerController>();
            effects.drone = Drone;
            effects.nozzleMaterial = assets.engineGlow;
            effects.engineLoop = Sound(ship, "Audio/engine_loop.wav", 0.1f, 0f);
            effects.engineLoop.loop = true;
            effects.engineLoop.playOnAwake = true;
            effects.impactSound = Sound(ship, "Audio/impact.wav", 1f, 0f);

            var tube = new MeshBuilder();
            tube.Cylinder(assets.warp, Vector3.back * 300f, Vector3.forward * 300f, 26f, 26f, 64, false);
            effects.streaks = MeshObject(ship, "Warp Streaks", tube);
            effects.streaks.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            effects.streaks.gameObject.SetActive(false);
        }

        /// <summary>The two cameras outside: behind the ship in flight, and around it while building.</summary>
        void Views()
        {
            Transform pivot = Child(ship, "Chase View");
            Chase = pivot.gameObject.AddComponent<ChaseView>();
            Chase.ship = Flight;
            Chase.viewPoint = Child(pivot, "View Point");
            Chase.viewPoint.localRotation = Quaternion.Euler(5f, 0f, 0f);
            Seat.chaseView = Chase;

            Transform camera = Child(ship, "Build Camera");
            Outside = camera.gameObject.AddComponent<BuildCamera>();
            Outside.ship = Flight;
            Outside.cameraRig = cameraRig;
            Outside.head = player.GetComponent<PlayerController>().head;
            Outside.lamp = PointLight(camera, "Lamp", new Vector3(0f, 0.6f, 0f), new Color(0.95f, 0.97f, 1f), 1.6f, 45f);
        }

        // ---------------------------------------------------------------- Landing

        LandingLeg leg;

        void BuildLandingGear()
        {
            var sleeve = new MeshBuilder();
            sleeve.Cylinder(assets.hullDark, Vector3.zero, Vector3.down, 0.17f, 0.15f, 16);
            var strut = new MeshBuilder();
            strut.Cylinder(assets.trim, Vector3.zero, Vector3.down, 0.09f, 0.09f, 16);
            var foot = new MeshBuilder();
            foot.Cylinder(assets.hullDark, new Vector3(0f, 0.16f, 0f), new Vector3(0f, 0.02f, 0f), 0.22f, 0.5f, 20);
            foot.Cylinder(assets.hullDark, new Vector3(0f, 0.02f, 0f), new Vector3(0f, -0.2f, 0f), 0.5f, 0.5f, 20);
            foot.Torus(assets.hullAccent, new Vector3(0f, 0.02f, 0f), Vector3.up, 0.5f, 0.03f, 24, 6);
            Mesh sleeveMesh = assets.Store(sleeve.ToMesh("Leg Sleeve")), strutMesh = assets.Store(strut.ToMesh("Leg Strut")), footMesh = assets.Store(foot.ToMesh("Foot"));

            Transform holder = Child(ship, "Leg");
            leg = holder.gameObject.AddComponent<LandingLeg>();
            leg.sleeve = Draw(holder, "Sleeve", sleeveMesh, sleeve.Materials).transform;
            leg.strut = Draw(holder, "Strut", strutMesh, strut.Materials).transform;
            leg.foot = Draw(holder, "Foot", footMesh, foot.Materials).transform;
            leg.Show(0f, 0f);

            Light belly = Lamp(ship, new Vector3(0f, -0.8f, 2f), new Vector3(0f, -1f, -0.3f), 130f);
            Gear.bellyLamp = belly.transform;
            Gear.lamps = new[]
            {
                belly,
                Lamp(cockpit.root, new Vector3(0f, -0.55f, 5.7f), new Vector3(0f, -0.7f, 1f), 100f),
                Lamp(Airlock.module, new Vector3(HatchFace - 0.11f, 2.35f, 0f), new Vector3(-0.8f, -1f, 0f), 110f) // over the hatch
            };
            Gear.servo = Sound(ship, "Audio/door.wav", 0.5f, 0f);
            Gear.servo.pitch = 0.45f;
            Gear.touchdown = Sound(ship, "Audio/impact.wav", 0.35f, 0f);
            Gear.touchdown.pitch = 0.7f;
        }

        static Light Lamp(Transform parent, Vector3 position, Vector3 direction, float angle)
        {
            Light lamp = PointLight(parent, "Landing Lamp", position, new Color(1f, 0.96f, 0.88f), 9f, 45f);
            lamp.type = LightType.Spot;
            lamp.spotAngle = angle;
            lamp.innerSpotAngle = angle * 0.5f;
            lamp.transform.localRotation = Quaternion.LookRotation(direction);
            return lamp;
        }

        /// <summary>From the hatch down to the ground.</summary>
        Ramp BuildRamp(Transform module)
        {
            const float width = 1.25f, slope = 28f;
            const int count = 30; // enough for the longest legs
            Transform holder = Child(module, "Ramp");
            holder.localPosition = new Vector3(HatchFace + 0.03f, -0.01f, 0f);
            holder.localRotation = Quaternion.LookRotation(Quaternion.Euler(0f, 0f, slope) * Vector3.left);

            var ramp = holder.gameObject.AddComponent<Ramp>();
            ramp.sections = new Transform[count];
            var mesh = new MeshBuilder();
            mesh.Box(assets.trim, new Vector3(0f, -0.04f, 0.5f), new Vector3(width, 0.07f, 1f), 0.01f);
            for (int i = 0; i < 3; i++)
                mesh.Box(assets.hullDark, new Vector3(0f, -0.002f, 0.18f + i * 0.33f), new Vector3(width * 0.9f, 0.012f, 0.05f), 0.004f);
            foreach (float side in new[] { -0.5f, 0.5f })
                mesh.Box(assets.hullAccent, new Vector3(side * width, 0f, 0.5f), new Vector3(0.05f, 0.1f, 1f), 0.01f);
            Mesh shared = assets.Store(mesh.ToMesh("Ramp Section"));
            for (int i = 0; i < count; i++)
            {
                // Each a little smaller than the one before, so that they fit into each other
                ramp.sections[i] = Child(holder, "Section");
                Transform model = Draw(ramp.sections[i], "Model", shared, mesh.Materials).transform;
                model.localPosition = Vector3.down * (i * 0.004f);
                model.localScale = new Vector3(1f - i * 0.008f, 1f, 1f);
                ramp.sections[i].gameObject.SetActive(false);
            }
            ramp.walkway = Child(holder, "Walkway").gameObject.AddComponent<BoxCollider>();
            ramp.walkway.center = new Vector3(0f, -0.05f, 0f);
            ramp.walkway.size = new Vector3(width, 0.1f, 0f);
            ramp.walkway.enabled = false;
            ramp.servo = Sound(holder, "Audio/door.wav", 0.6f, 1f);
            ramp.servo.pitch = 0.6f;
            return ramp;
        }

        Renderer Exhaust(Transform parent, Vector3 position, float radius, float length)
        {
            Transform holder = Child(parent, "Exhaust");
            holder.localPosition = position;
            var mesh = new MeshBuilder();
            mesh.Cylinder(assets.exhaust, Vector3.zero, Vector3.back * length, radius, 0.05f, 24, false);
            mesh.Cylinder(assets.exhaust, Vector3.zero, Vector3.back * (length * 0.55f), radius * 0.55f, 0.02f, 24, false);
            Renderer renderer = MeshObject(holder, null, mesh);
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return renderer;
        }

        // ---------------------------------------------------------------- Helpers

        public SlidingDoor Door(Transform parent, string name, Vector3 position, Quaternion rotation, float width = DoorWidth, float height = DoorHeight)
        {
            Transform frame = Child(parent, name);
            frame.localPosition = position;
            frame.localRotation = rotation;
            var door = frame.gameObject.AddComponent<SlidingDoor>();
            door.player = player;
            door.leftLeaf = DoorLeaf(frame, -1f, width, height);
            door.rightLeaf = DoorLeaf(frame, 1f, width, height);
            door.sound = Sound(frame, "Audio/door.wav", 0.5f, 1f);
            door.travel = width * 0.5f + 0.01f;
            return door;
        }

        Transform DoorLeaf(Transform frame, float side, float width, float height)
        {
            Transform leaf = Child(frame, side < 0f ? "Left Leaf" : "Right Leaf");
            leaf.localPosition = new Vector3(side * width * 0.25f, height * 0.5f, 0f);
            var mesh = new MeshBuilder();
            var size = new Vector3(width * 0.5f, height, 0.08f);
            mesh.Box(assets.wall, Vector3.zero, size, 0.015f);
            foreach (float face in new[] { -1f, 1f })
            {
                mesh.Box(assets.wallDark, new Vector3(0f, -0.45f, face * 0.042f), new Vector3(size.x - 0.12f, 0.7f, 0.02f), 0.008f);
                mesh.Box(assets.accent, new Vector3(-side * (size.x * 0.5f - 0.03f), 0.05f, face * 0.042f), new Vector3(0.04f, 0.34f, 0.02f), 0.008f);
                mesh.Box(assets.console, new Vector3(0f, 0.55f, face * 0.042f), new Vector3(size.x - 0.2f, 0.42f, 0.02f), 0.008f);
            }
            MeshObject(leaf, "Panel", mesh);
            leaf.gameObject.AddComponent<BoxCollider>().size = size;
            return leaf;
        }

        public static void Solid(Transform parent, string name, Vector3 center, Vector3 size) => Solid(parent, name, center, size, Quaternion.identity);

        public static void Solid(Transform parent, string name, Vector3 center, Vector3 size, Quaternion rotation)
        {
            Transform holder = Child(parent, name);
            holder.localPosition = center;
            holder.localRotation = rotation;
            holder.gameObject.AddComponent<BoxCollider>().size = size;
        }

        /// <summary>Adds a mesh as a child, or on the parent itself when <paramref name="name"/> is null.</summary>
        public Renderer MeshObject(Transform parent, string name, MeshBuilder builder)
        {
            GameObject target = name == null ? parent.gameObject : Child(parent, name).gameObject;
            target.AddComponent<MeshFilter>().sharedMesh = assets.Store(builder.ToMesh(name ?? parent.name));
            var renderer = target.AddComponent<MeshRenderer>();
            renderer.sharedMaterials = builder.Materials;
            return renderer;
        }

        /// <summary>Text on a surface in the ship. The size is in metres.</summary>
        public static Text ScreenText(Transform parent, string name, Vector3 position, Quaternion rotation, Vector2 size)
        {
            const float pixelsPerMetre = 1000f;
            var holder = new GameObject(name, typeof(RectTransform), typeof(Canvas));
            var rect = (RectTransform)holder.transform;
            rect.SetParent(parent, false);
            holder.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;
            rect.sizeDelta = size * pixelsPerMetre;
            rect.localScale = Vector3.one / pixelsPerMetre;
            rect.localPosition = position;
            rect.localRotation = rotation;

            Text text = HudBuilder.Label(rect, "Text", 36, TextAnchor.UpperLeft);
            HudBuilder.Stretch(text.rectTransform);
            text.color = new Color(0.45f, 0.9f, 1f);
            return text;
        }

        public static AudioSource Sound(Transform parent, string clip, float volume, float spatialBlend)
        {
            Transform holder = Child(parent, System.IO.Path.GetFileNameWithoutExtension(clip) + " sound");
            var source = holder.gameObject.AddComponent<AudioSource>();
            source.clip = AssetLibrary.Load<AudioClip>(clip);
            source.volume = volume;
            source.spatialBlend = spatialBlend;
            source.playOnAwake = false;
            source.minDistance = 1.5f;
            source.maxDistance = 15f;
            return source;
        }

        public static Transform Child(Transform parent, string name)
        {
            var child = new GameObject(name).transform;
            child.SetParent(parent, false);
            return child;
        }
    }
}

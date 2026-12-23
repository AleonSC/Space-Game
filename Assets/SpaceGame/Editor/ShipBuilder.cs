using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace SpaceGame.EditorTools
{
    /// <summary>
    /// Builds the ship: hull, rooms, lights, doors and the helm. The front and the rear are separate objects,
    /// because the rear moves back when the player adds rooms.
    /// </summary>
    public sealed partial class ShipBuilder
    {
        public const float DoorWidth = 1.1f;
        public const float DoorHeight = 2.05f;

        readonly AssetLibrary assets;
        readonly Transform ship;
        readonly Transform player;
        readonly CameraRig cameraRig;
        readonly Half front, rear;
        /// <summary>In the order of <see cref="RoomKind"/>.</summary>
        readonly RoomParts[] rooms;
        RoomParts Cockpit => rooms[(int)RoomKind.Cockpit];
        RoomParts FrontCabin => rooms[(int)RoomKind.FrontCabin];
        RoomParts RearCabin => rooms[(int)RoomKind.RearCabin];
        RoomParts EngineRoom => rooms[(int)RoomKind.EngineRoom];

        /// <summary>The front or the rear of the ship.</summary>
        sealed class Half
        {
            public readonly Transform root, collision;
            public readonly MeshBuilder fixtures = new MeshBuilder(), hull = new MeshBuilder(), glass = new MeshBuilder();

            public Half(Transform ship, string name)
            {
                root = Child(ship, name);
                collision = Child(root, "Collision");
            }
        }

        /// <summary>What the player can paint and furnish in one of the original rooms.</summary>
        sealed class RoomParts
        {
            public readonly Transform root;
            public readonly MeshBuilder walls = new MeshBuilder(), strips = new MeshBuilder();
            public readonly List<Light> lights = new List<Light>();
            public GameObject[] seam = new GameObject[0];

            public RoomParts(Half half, string name) => root = Child(half.root, name);
        }

        public ShipFlight Flight { get; }
        public ShipHull Hull { get; }
        public PilotSeat Seat { get; private set; }
        public CockpitDisplay Display { get; private set; }
        public ShipStructure Structure { get; }
        public ChaseView Chase { get; private set; }
        public WarpDrive Warp { get; }
        public LandingGear Gear { get; }

        public ShipBuilder(AssetLibrary assets, Transform player, CameraRig cameraRig)
        {
            this.assets = assets;
            this.player = player;
            this.cameraRig = cameraRig;
            ship = new GameObject("Ship").transform;
            front = new Half(ship, "Front");
            rear = new Half(ship, "Rear");
            rooms = new[]
            {
                new RoomParts(front, "Cockpit"), new RoomParts(front, "Front Cabin"),
                new RoomParts(rear, "Rear Cabin"), new RoomParts(rear, "Engine Room")
            };
            Hull = ship.gameObject.AddComponent<ShipHull>();
            Flight = ship.gameObject.AddComponent<ShipFlight>();
            Flight.hull = Hull;
            Warp = Flight.warp = ship.gameObject.AddComponent<WarpDrive>();
            Warp.ship = Flight;
            Gear = Flight.gear = ship.gameObject.AddComponent<LandingGear>();
            Gear.ship = Flight;
            Gear.cameraRig = cameraRig;
            Structure = ship.gameObject.AddComponent<ShipStructure>();
        }

        public void Build()
        {
            new ShipShell(assets,
                new[] { EngineRoom.walls, RearCabin.walls, RearCabin.walls, FrontCabin.walls, Cockpit.walls, Cockpit.walls },
                new[] { rear.hull, rear.hull, rear.hull, front.hull, front.hull, front.hull },
                new[] { rear.glass, rear.glass, rear.glass, front.glass, front.glass, front.glass }).Build();
            Walls();
            Pipes();
            BuildEngineRoom();
            BuildCockpit();
            Lighting();
            Exterior();
            BuildLandingGear();
            Door(front.root, "Cockpit Door", new Vector3(0f, 0f, 2.0f), Quaternion.identity);
            Door(rear.root, "Engine Room Door", new Vector3(0f, 0f, -5.0f), Quaternion.identity);
            CabinLightSwitch();
            BuildAirlock();
            BuildTetherSpots();
            BuildSeams();
            Finish(front);
            Finish(rear);

            Structure.kit = BuildKit();
            Structure.stripMaterial = assets.lightStrip;
            Structure.rear = rear.root;
            Structure.addedRooms = Child(ship, "Added Rooms");
            Structure.originalRooms = System.Array.ConvertAll(rooms, Finish);
            Structure.player = player.GetComponent<PlayerController>();
            Structure.flight = Flight;
            Structure.chaseView = Chase;
            Structure.windows = new[]
            {
                new Vector3(-1.87f, 1.33f, 3.54f), new Vector3(1.87f, 1.33f, 3.54f), new Vector3(0f, 1.6f, 5.2f),
                new Vector3(-2.17f, 1.36f, -1.3f), new Vector3(2.17f, 1.36f, -1.3f)
            };
        }

        void Finish(Half half)
        {
            Renderer hull = MeshObject(half.root, "Hull", half.hull), panes = MeshObject(half.root, "Windows", half.glass);
            panes.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            MeshObject(half.root, "Fixtures", half.fixtures);
            OutsideCollision(half, hull, panes);
        }

        RoomView Finish(RoomParts room)
        {
            var view = room.root.gameObject.AddComponent<RoomView>();
            var surfaces = new List<Renderer> { MeshObject(room.root, "Walls", room.walls) };
            foreach (GameObject part in room.seam)
                if (part != null) surfaces.AddRange(part.GetComponentsInChildren<Renderer>(true));
            view.surfaces = surfaces.ToArray();
            view.strips = room.strips.Materials.Length > 0 ? new[] { LightStrips(room.root, room.strips) } : new Renderer[0];
            view.lights = room.lights.ToArray();
            view.fittings = Child(room.root, "Furniture");
            view.seam = room.seam;
            return view;
        }

        Renderer LightStrips(Transform parent, MeshBuilder strips)
        {
            Renderer strip = MeshObject(parent, "Light Strips", strips);
            strip.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return strip;
        }

        // ---------------------------------------------------------------- Rooms

        /// <summary>Plain boxes keep the player in. Simpler and sturdier than colliding with the detailed mesh.</summary>
        void Walls()
        {
            foreach (Half half in new[] { front, rear })
            {
                float middle = half == front ? 3.4f : -4.6f, length = half == front ? 7.2f : 8.8f;
                Solid(half.collision, "Floor", new Vector3(0f, -0.25f, middle), new Vector3(5f, 0.5f, length));
                Solid(half.collision, "Ceiling", new Vector3(0f, 2.65f, middle), new Vector3(5f, 0.5f, length));
            }
            Solid(rear.collision, "Rear Wall", new Vector3(0f, 1.2f, -8.85f), new Vector3(5f, 3f, 0.5f));
            Solid(front.collision, "Right Wall", new Vector3(2.05f, 1.2f, 0.95f), new Vector3(0.5f, 3f, 2.3f)); // left is the airlock
            foreach (float side in new[] { -1f, 1f })
            {
                Solid(rear.collision, "Side Wall", new Vector3(side * 2.05f, 1.2f, -4.45f), new Vector3(0.5f, 3f, 8.5f));
                Solid(front.collision, "Cockpit Wall", new Vector3(side * 1.78f, 1.2f, 3.6f), new Vector3(0.5f, 3f, 3.6f), Quaternion.Euler(0f, side * -9f, 0f));
                foreach (Half half in new[] { front, rear })
                    Solid(half.collision, "Bulkhead", new Vector3(side * (DoorWidth * 0.5f + 0.8f), 1.2f, half == front ? 2f : -5f), new Vector3(1.6f, 3f, 0.28f));
            }
        }

        void Pipes()
        {
            Pipes(EngineRoom.walls, -8.5f, -5f, -8f, -6.7f, -5.4f);
            Pipes(RearCabin.walls, -5f, ShipPlan.SplitZ, -4.1f, -2.8f, -1.5f);
            Pipes(FrontCabin.walls, ShipPlan.SplitZ, 1.88f, 1.1f);
        }

        /// <summary>Pipes and cable trays along the ceiling, with brackets at the given places.</summary>
        void Pipes(MeshBuilder mesh, float from, float to, params float[] brackets)
        {
            foreach (float side in new[] { -1f, 1f })
            {
                mesh.Cylinder(assets.trim, new Vector3(side * 0.62f, 2.34f, from), new Vector3(side * 0.62f, 2.34f, to), 0.035f, 0.035f, 10);
                mesh.Cylinder(assets.accent, new Vector3(side * 0.72f, 2.35f, from), new Vector3(side * 0.72f, 2.35f, to), 0.02f, 0.02f, 8);
            }
            foreach (float z in brackets)
                mesh.Box(assets.wallDark, new Vector3(0f, 2.36f, z), new Vector3(1.7f, 0.1f, 0.08f));
        }

        void BuildEngineRoom()
        {
            MeshBuilder fixtures = rear.fixtures;
            var core = new Vector3(0f, 0f, -7.35f);
            fixtures.Cylinder(assets.wallDark, core, core + Vector3.up * 0.45f, 0.62f, 0.5f, 24);
            fixtures.Cylinder(assets.wallDark, core + Vector3.up * 1.95f, core + Vector3.up * 2.4f, 0.5f, 0.62f, 24);
            fixtures.Cylinder(assets.reactor, core + Vector3.up * 0.45f, core + Vector3.up * 1.95f, 0.27f, 0.27f, 24, false);
            for (int i = 0; i < 4; i++)
                fixtures.Torus(assets.trim, core + Vector3.up * (0.62f + i * 0.39f), Vector3.up, 0.38f, 0.045f, 32, 8);
            for (int i = 0; i < 4; i++)
            {
                float angle = (i * 90f + 45f) * Mathf.Deg2Rad;
                Vector3 offset = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * 0.47f;
                fixtures.Cylinder(assets.accent, core + offset + Vector3.up * 0.4f, core + offset + Vector3.up * 2f, 0.03f, 0.03f, 8);
            }
            var coreCollider = Child(rear.collision, "Reactor").gameObject.AddComponent<CapsuleCollider>();
            coreCollider.center = core + Vector3.up * 1.2f;
            coreCollider.radius = 0.62f;
            coreCollider.height = 3.6f;

            // Coolant tanks, left
            for (int i = 0; i < 3; i++)
            {
                float z = -5.75f - i * 0.72f;
                fixtures.Cylinder(assets.wall, new Vector3(-1.6f, 0.15f, z), new Vector3(-1.6f, 1.8f, z), 0.29f, 0.29f, 20);
                foreach (float y in new[] { 0.5f, 1.45f })
                    fixtures.Torus(assets.accent, new Vector3(-1.6f, y, z), Vector3.up, 0.29f, 0.02f, 24, 6);
                fixtures.Cylinder(assets.trim, new Vector3(-1.6f, 1.8f, z), new Vector3(-1.6f, 2.2f, z), 0.05f, 0.05f, 8);
            }
            Solid(rear.collision, "Tanks", new Vector3(-1.6f, 1f, -6.47f), new Vector3(0.62f, 2f, 2.1f));

            // Repair console, right
            var station = Child(rear.root, "Repair Station");
            station.localPosition = new Vector3(1.58f, 0f, -6.1f);
            fixtures.Box(assets.wallDark, new Vector3(1.62f, 0.5f, -6.1f), new Vector3(0.6f, 1f, 1.1f), 0.02f);
            fixtures.Box(assets.console, new Vector3(1.62f, 1.03f, -6.1f), new Vector3(0.7f, 0.07f, 1.16f), 0.02f);
            fixtures.Box(assets.console, new Vector3(1.82f, 1.42f, -6.1f), new Vector3(0.06f, 0.6f, 0.95f), 0.015f);
            fixtures.Box(assets.screen, new Vector3(1.785f, 1.42f, -6.1f), new Vector3(0.01f, 0.52f, 0.86f), 0f);
            fixtures.Box(assets.accent, new Vector3(1.4f, 1.09f, -6.1f), new Vector3(0.12f, 0.05f, 0.5f), 0.015f);
            Text label = ScreenText(rear.root, "Repair Label", new Vector3(1.775f, 1.42f, -6.1f), Quaternion.Euler(0f, 90f, 0f), new Vector2(0.82f, 0.48f));
            label.text = "<size=52>DAMAGE CONTROL</size>\nhull repair";
            label.alignment = TextAnchor.MiddleCenter;
            var box = station.gameObject.AddComponent<BoxCollider>();
            box.center = new Vector3(0.05f, 0.9f, 0f);
            box.size = new Vector3(0.72f, 1.8f, 1.2f);
            var repair = station.gameObject.AddComponent<RepairStation>();
            repair.hull = Hull;
            repair.sound = Sound(station, "Audio/repair.wav", 0.6f, 1f);

            PointLight(rear.root, "Reactor Light", core + new Vector3(0f, 1.2f, 0.9f), new Color(0.3f, 0.85f, 1f), 1.4f, 5f);
        }

        void BuildCockpit()
        {
            MeshBuilder fixtures = front.fixtures;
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
            Solid(front.collision, "Dashboard", new Vector3(0f, 0.5f, 5.3f), new Vector3(2.6f, 1f, 1.1f));

            // Side consoles
            foreach (float side in new[] { -1f, 1f })
            {
                Quaternion toe = Quaternion.Euler(0f, side * -9f, 0f);
                fixtures.Box(assets.wallDark, new Vector3(side * 1.22f, 0.32f, 3.95f), new Vector3(0.45f, 0.64f, 1.5f), toe, 0.02f);
                fixtures.Box(assets.console, new Vector3(side * 1.2f, 0.67f, 3.95f), new Vector3(0.5f, 0.06f, 1.55f), toe, 0.02f);
                for (int i = 0; i < 6; i++)
                    fixtures.Box(i % 3 == 0 ? assets.accent : assets.trim,
                        new Vector3(side * (1.24f - i * 0.02f), 0.715f, 3.45f + i * 0.2f), new Vector3(0.22f, 0.03f, 0.07f), toe, 0.008f);
                Solid(front.collision, "Side Console", new Vector3(side * 1.25f, 0.35f, 3.95f), new Vector3(0.5f, 0.7f, 1.6f), toe);
            }

            // Overhead panel
            fixtures.Box(assets.console, new Vector3(0f, 2.2f, 3.3f), new Vector3(0.9f, 0.08f, 1.1f), 0.02f);
            for (int i = 0; i < 10; i++)
                fixtures.Box(i % 4 == 1 ? assets.accent : assets.trim,
                    new Vector3(-0.3f + i % 5 * 0.15f, 2.15f, 3.1f + i / 5 * 0.3f), new Vector3(0.05f, 0.03f, 0.1f), 0.008f);

            // Seat
            Transform seat = Child(front.root, "Pilot Seat");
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

            Transform chasePivot = Child(ship, "Chase View");
            chasePivot.localPosition = new Vector3(0f, 1.2f, -1.5f);
            Chase = chasePivot.gameObject.AddComponent<ChaseView>();
            Chase.ship = Flight;
            Chase.viewPoint = Child(chasePivot, "View Point");
            Chase.viewPoint.localPosition = new Vector3(0f, 3.2f, -Chase.distance);
            Chase.viewPoint.localRotation = Quaternion.Euler(5f, 0f, 0f);

            Seat = seat.gameObject.AddComponent<PilotSeat>();
            Seat.ship = Flight;
            Seat.cameraRig = cameraRig;
            Seat.chaseView = Chase;
            Seat.pilotHead = Child(seat, "Pilot Head");
            Seat.pilotHead.localPosition = new Vector3(0f, 1.24f, 0.05f);
            Seat.standPoint = Child(seat, "Stand Point");
            Seat.standPoint.localPosition = new Vector3(0f, 0.02f, -0.95f);

            Transform displays = Child(front.root, "Dashboard Displays");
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
            }
            Display.navigation = texts[0];
            Display.flight = texts[1];
            Display.systems = texts[2];
        }

        // ---------------------------------------------------------------- Lighting

        void Lighting()
        {
            // Strips where the walls meet the ceiling
            foreach (float side in new[] { -1f, 1f })
            {
                Strip(EngineRoom.strips, side, -8.3f, -5.3f);
                Strip(RearCabin.strips, side, -4.7f, -2.6f);
                Strip(RearCabin.strips, side, -2.2f, -0.4f);
            }
            Strip(FrontCabin.strips, 1f, 0f, 1.7f); // the airlock is on the left

            var white = new Color(0.88f, 0.95f, 1f);
            RoomLight(RearCabin, new Vector3(0f, 1.75f, -3.7f), white, 1.1f, 5.5f);
            RoomLight(RearCabin, new Vector3(0f, 1.75f, -1.3f), white, 1.1f, 5.5f);
            RoomLight(FrontCabin, new Vector3(0f, 1.75f, 0.8f), white, 0.9f, 5f);
            RoomLight(EngineRoom, new Vector3(0f, 1.75f, -6.0f), white, 0.7f, 5f);
            RoomLight(Cockpit, new Vector3(0f, 1.8f, 2.9f), white, 0.4f, 3.6f);
        }

        void Strip(MeshBuilder strips, float side, float from, float to) =>
            strips.Box(assets.lightStrip, new Vector3(side * 1.68f, 2.1f, (from + to) * 0.5f), new Vector3(0.09f, 0.03f, to - from),
                Quaternion.Euler(0f, 0f, side * 42f), 0.01f);

        static void RoomLight(RoomParts room, Vector3 position, Color color, float intensity, float range) =>
            room.lights.Add(PointLight(room.root, "Light", position, color, intensity, range));

        static Light PointLight(Transform parent, string name, Vector3 position, Color color, float intensity, float range)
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

        void CabinLightSwitch()
        {
            Transform panel = Child(rear.root, "Light Switch");
            panel.localPosition = new Vector3(0.82f, 1.25f, -4.86f);
            var mesh = new MeshBuilder();
            mesh.Box(assets.console, Vector3.zero, new Vector3(0.14f, 0.2f, 0.03f));
            mesh.Box(assets.lightStrip, new Vector3(0f, 0.03f, 0.018f), new Vector3(0.06f, 0.07f, 0.01f), 0f);
            MeshObject(panel, "Panel", mesh);
            var box = panel.gameObject.AddComponent<BoxCollider>();
            box.size = new Vector3(0.2f, 0.28f, 0.1f);

            var control = panel.gameObject.AddComponent<LightSwitch>();
            control.structure = Structure;
            control.sound = Sound(panel, "Audio/click.wav", 0.5f, 1f);
        }

        // ---------------------------------------------------------------- Exterior

        void Exterior()
        {
            MeshBuilder hull = rear.hull;
            var exhausts = new List<Renderer>();
            var nozzles = new MeshBuilder();
            foreach (float side in new[] { -1f, 1f })
            {
                // Swept wing
                var wing = new List<Vector3>
                {
                    new Vector3(side * 2.1f, 0.85f, -1.6f), new Vector3(side * 7.4f, 0.55f, -7.4f),
                    new Vector3(side * 7.4f, 0.55f, -9.1f), new Vector3(side * 2.1f, 0.85f, -8.3f)
                };
                hull.Extrude(assets.hull, wing, Vector3.up * 0.2f);
                var stripe = new List<Vector3>
                {
                    new Vector3(side * 5.9f, 0.635f, -5.72f), new Vector3(side * 6.5f, 0.601f, -6.38f),
                    new Vector3(side * 6.5f, 0.601f, -8.93f), new Vector3(side * 5.9f, 0.635f, -8.84f)
                };
                hull.Extrude(assets.hullAccent, stripe, Vector3.up * 0.225f);

                // Winglet
                var fin = new List<Vector3>
                {
                    new Vector3(side * 7.35f, 0.3f, -7.2f), new Vector3(side * 7.75f, 1.9f, -8.7f),
                    new Vector3(side * 7.75f, 1.9f, -9.6f), new Vector3(side * 7.35f, 0.3f, -9.3f)
                };
                hull.Extrude(assets.hullDark, fin, Vector3.right * 0.12f);

                // Engine nacelle
                var axis = new Vector3(side * 3.9f, 0.85f, 0f);
                hull.Cylinder(assets.hullDark, axis + Vector3.forward * -3.0f, axis + Vector3.forward * -3.9f, 0.62f, 0.95f, 24);
                hull.Cylinder(assets.hull, axis + Vector3.forward * -3.9f, axis + Vector3.forward * -8.3f, 0.95f, 0.98f, 24, false);
                hull.Cylinder(assets.hullDark, axis + Vector3.forward * -8.3f, axis + Vector3.forward * -9.7f, 0.98f, 0.72f, 24, false);
                hull.Torus(assets.hullAccent, axis + Vector3.forward * -4.6f, Vector3.forward, 0.95f, 0.05f, 32, 8);
                hull.Torus(assets.trim, axis + Vector3.forward * -9.7f, Vector3.forward, 0.70f, 0.06f, 32, 8);
                nozzles.Disc(assets.engineGlow, axis + Vector3.forward * -9.6f, Vector3.back, 0.68f, 24);
                exhausts.Add(Exhaust(axis + Vector3.forward * -9.65f, 0.62f, 7f));
            }

            // Centre engine
            hull.Cylinder(assets.hullDark, new Vector3(0f, 1.15f, -8.9f), new Vector3(0f, 1.15f, -9.8f), 0.95f, 0.7f, 24, false);
            hull.Torus(assets.trim, new Vector3(0f, 1.15f, -9.8f), Vector3.forward, 0.68f, 0.06f, 32, 8);
            nozzles.Disc(assets.engineGlow, new Vector3(0f, 1.15f, -9.7f), Vector3.back, 0.66f, 24);
            exhausts.Add(Exhaust(new Vector3(0f, 1.15f, -9.75f), 0.6f, 6f));

            // Dorsal spine, sensor mast and belly tank
            hull.Box(assets.hullDark, new Vector3(0f, 2.82f, -4.6f), new Vector3(1.0f, 0.3f, 6.4f), 0.08f);
            hull.Box(assets.hull, new Vector3(0f, 3.0f, -6.2f), new Vector3(0.7f, 0.3f, 2.6f), 0.08f);
            hull.Box(assets.hullAccent, new Vector3(0f, 2.99f, -2.6f), new Vector3(0.5f, 0.06f, 1.2f), 0.02f);
            hull.Cylinder(assets.trim, new Vector3(0.3f, 2.9f, -7.0f), new Vector3(0.3f, 4.1f, -7.4f), 0.04f, 0.015f, 8);
            hull.Cylinder(assets.trim, new Vector3(-0.25f, 2.9f, -6.6f), new Vector3(-0.25f, 3.7f, -6.8f), 0.03f, 0.015f, 8);
            hull.Box(assets.hullDark, new Vector3(0f, -0.45f, -3.4f), new Vector3(2.4f, 0.35f, 7.5f), 0.12f);

            var effects = ship.gameObject.AddComponent<ShipEffects>();
            effects.ship = Flight;
            effects.cameraRig = cameraRig;
            effects.spacewalk = player.GetComponent<Spacewalk>();
            effects.player = player.GetComponent<PlayerController>();
            effects.exhausts = exhausts.ToArray();
            effects.nozzles = MeshObject(rear.root, "Engine Nozzles", nozzles);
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

        // ---------------------------------------------------------------- Landing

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

            var legs = new List<LandingLeg>();
            foreach (Vector3 place in new[] { new Vector3(0f, -0.2f, 3.1f), new Vector3(-3.9f, -0.05f, -6.6f), new Vector3(3.9f, -0.05f, -6.6f) })
            {
                Transform holder = Child(place.z > 0f ? front.root : rear.root, "Leg");
                holder.localPosition = place;
                var leg = holder.gameObject.AddComponent<LandingLeg>();
                leg.sleeve = Draw(holder, "Sleeve", sleeveMesh, sleeve.Materials).transform;
                leg.strut = Draw(holder, "Strut", strutMesh, strut.Materials).transform;
                leg.foot = Draw(holder, "Foot", footMesh, foot.Materials).transform;
                leg.Show(0f, 0f);
                legs.Add(leg);
            }
            Gear.legs = legs.ToArray();

            Gear.lamps = new[]
            {
                Lamp(front.root, new Vector3(0f, -0.55f, 4.2f), new Vector3(0f, -0.7f, 1f), 100f),
                Lamp(front.root, new Vector3(-3.75f, 2.35f, DoorCenter), new Vector3(-0.8f, -1f, 0f), 110f), // over the hatch
                Lamp(rear.root, new Vector3(0f, -0.8f, -5f), new Vector3(0f, -1f, -0.3f), 130f)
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
        Ramp BuildRamp()
        {
            const float width = 1.25f, slope = 28f;
            const int count = 13;
            Transform holder = Child(front.root, "Ramp");
            holder.localPosition = new Vector3(HatchFace + 0.03f, -0.01f, DoorCenter);
            holder.localRotation = Quaternion.LookRotation(Quaternion.Euler(0f, 0f, slope) * Vector3.left);

            var ramp = holder.gameObject.AddComponent<Ramp>();
            ramp.sections = new Transform[count];
            for (int i = 0; i < count; i++)
            {
                // Each a little smaller than the one before, so that they fit into each other
                float half = width * 0.5f - i * 0.008f, top = -i * 0.006f;
                var mesh = new MeshBuilder();
                mesh.Box(assets.trim, new Vector3(0f, top - 0.04f, 0.5f), new Vector3(half * 2f, 0.07f, 1f), 0.01f);
                for (int j = 0; j < 3; j++)
                    mesh.Box(assets.hullDark, new Vector3(0f, top - 0.002f, 0.18f + j * 0.33f), new Vector3(half * 1.8f, 0.012f, 0.05f), 0.004f);
                foreach (float side in new[] { -1f, 1f })
                    mesh.Box(assets.hullAccent, new Vector3(side * half, top, 0.5f), new Vector3(0.05f, 0.1f, 1f), 0.01f);
                ramp.sections[i] = Child(holder, "Section");
                MeshObject(ramp.sections[i], null, mesh);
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

        Renderer Exhaust(Vector3 position, float radius, float length)
        {
            Transform holder = Child(rear.root, "Exhaust");
            holder.localPosition = position;
            var mesh = new MeshBuilder();
            mesh.Cylinder(assets.exhaust, Vector3.zero, Vector3.back * length, radius, 0.05f, 24, false);
            mesh.Cylinder(assets.exhaust, Vector3.zero, Vector3.back * (length * 0.55f), radius * 0.55f, 0.02f, 24, false);
            Renderer renderer = MeshObject(holder, null, mesh);
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return renderer;
        }

        // ---------------------------------------------------------------- Helpers

        SlidingDoor Door(Transform parent, string name, Vector3 position, Quaternion rotation)
        {
            Transform frame = Child(parent, name);
            frame.localPosition = position;
            frame.localRotation = rotation;
            var door = frame.gameObject.AddComponent<SlidingDoor>();
            door.player = player;
            door.leftLeaf = DoorLeaf(frame, -1f);
            door.rightLeaf = DoorLeaf(frame, 1f);
            door.sound = Sound(frame, "Audio/door.wav", 0.5f, 1f);
            door.travel = DoorWidth * 0.5f + 0.01f;
            return door;
        }

        Transform DoorLeaf(Transform frame, float side)
        {
            Transform leaf = Child(frame, side < 0f ? "Left Leaf" : "Right Leaf");
            leaf.localPosition = new Vector3(side * DoorWidth * 0.25f, DoorHeight * 0.5f, 0f);
            var mesh = new MeshBuilder();
            var size = new Vector3(DoorWidth * 0.5f, DoorHeight, 0.08f);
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

        static void Solid(Transform parent, string name, Vector3 center, Vector3 size) => Solid(parent, name, center, size, Quaternion.identity);

        static void Solid(Transform parent, string name, Vector3 center, Vector3 size, Quaternion rotation)
        {
            Transform holder = Child(parent, name);
            holder.localPosition = center;
            holder.localRotation = rotation;
            holder.gameObject.AddComponent<BoxCollider>().size = size;
        }

        /// <summary>Adds a mesh as a child, or on the parent itself when <paramref name="name"/> is null.</summary>
        Renderer MeshObject(Transform parent, string name, MeshBuilder builder)
        {
            GameObject target = name == null ? parent.gameObject : Child(parent, name).gameObject;
            target.AddComponent<MeshFilter>().sharedMesh = assets.Store(builder.ToMesh(name ?? parent.name));
            var renderer = target.AddComponent<MeshRenderer>();
            renderer.sharedMaterials = builder.Materials;
            return renderer;
        }

        /// <summary>Text on a surface in the ship. The size is in metres.</summary>
        static Text ScreenText(Transform parent, string name, Vector3 position, Quaternion rotation, Vector2 size)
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

        static AudioSource Sound(Transform parent, string clip, float volume, float spatialBlend)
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

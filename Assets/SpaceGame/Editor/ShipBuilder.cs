using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace SpaceGame.EditorTools
{
    /// <summary>Builds the ship: hull, rooms, furniture, lights, doors and the helm.</summary>
    public sealed partial class ShipBuilder
    {
        public const float DoorWidth = 1.1f;
        public const float DoorHeight = 2.05f;

        readonly AssetLibrary assets;
        readonly Transform ship;
        readonly Transform player;
        readonly CameraRig cameraRig;
        readonly MeshBuilder interior = new MeshBuilder();
        readonly MeshBuilder exterior = new MeshBuilder();
        readonly MeshBuilder glass = new MeshBuilder();
        /// <summary>The middle of each window: cabin left and right, cockpit left, right and front.</summary>
        public static readonly Vector3[] Windows =
        {
            new Vector3(-2.17f, 1.36f, -1.3f), new Vector3(2.17f, 1.36f, -1.3f),
            new Vector3(-1.87f, 1.33f, 3.54f), new Vector3(1.87f, 1.33f, 3.54f), new Vector3(0f, 1.6f, 5.2f)
        };

        readonly MeshBuilder strips = new MeshBuilder();
        readonly Transform collision;
        readonly List<Light> cabinLights = new List<Light>();

        public ShipFlight Flight { get; }
        public ShipHull Hull { get; }
        public PilotSeat Seat { get; private set; }
        public CockpitDisplay Display { get; private set; }

        public ShipBuilder(AssetLibrary assets, Transform player, CameraRig cameraRig)
        {
            this.assets = assets;
            this.player = player;
            this.cameraRig = cameraRig;
            ship = new GameObject("Ship").transform;
            collision = Child(ship, "Collision");
            Hull = ship.gameObject.AddComponent<ShipHull>();
            Flight = ship.gameObject.AddComponent<ShipFlight>();
            Flight.hull = Hull;
        }

        public void Build()
        {
            new ShipShell(assets, exterior, glass).Build();
            Walls();
            CabinFurniture();
            EngineRoom();
            Cockpit();
            Lighting();
            Exterior();
            Door("Cockpit Door", new Vector3(0f, 0f, 2.0f), Quaternion.identity);
            Door("Engine Room Door", new Vector3(0f, 0f, -5.0f), Quaternion.identity);
            BuildAirlock();
            BuildTetherSpots();

            Renderer hull = MeshObject(ship, "Hull", exterior);
            MeshObject(ship, "Interior", interior);
            Renderer panes = MeshObject(ship, "Windows", glass);
            panes.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            Renderer strip = MeshObject(ship, "Light Strips", strips);
            strip.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            CabinLightSwitch(strip);
            OutsideCollision(hull, panes);
        }

        // ---------------------------------------------------------------- Rooms

        /// <summary>Plain boxes keep the player in. Simpler and sturdier than colliding with the detailed mesh.</summary>
        void Walls()
        {
            Solid("Floor", new Vector3(0f, -0.25f, -1f), new Vector3(5f, 0.5f, 16f));
            Solid("Ceiling", new Vector3(0f, 2.65f, -1f), new Vector3(5f, 0.5f, 16f));
            Solid("Rear Wall", new Vector3(0f, 1.2f, -8.85f), new Vector3(5f, 3f, 0.5f));
            Solid("Right Wall", new Vector3(2.05f, 1.2f, -3.3f), new Vector3(0.5f, 3f, 10.8f));
            Solid("Left Wall", new Vector3(-2.05f, 1.2f, -4.5f), new Vector3(0.5f, 3f, 8.4f)); // the airlock continues it
            foreach (float side in new[] { -1f, 1f })
            {
                Solid("Cockpit Wall", new Vector3(side * 1.78f, 1.2f, 3.6f), new Vector3(0.5f, 3f, 3.6f), Quaternion.Euler(0f, side * -9f, 0f));
                float inner = DoorWidth * 0.5f;
                foreach (float z in new[] { -5f, 2f })
                    Solid("Bulkhead", new Vector3(side * (inner + 0.8f), 1.2f, z), new Vector3(1.6f, 3f, 0.28f));
            }
        }

        void CabinFurniture()
        {
            // Bunks, rear left
            foreach (float y in new[] { 0.42f, 1.42f })
            {
                interior.Box(assets.trim, new Vector3(-1.5f, y - 0.09f, -3.65f), new Vector3(0.95f, 0.08f, 2.2f));
                interior.Box(assets.fabric, new Vector3(-1.52f, y + 0.03f, -3.65f), new Vector3(0.82f, 0.16f, 2.08f), 0.05f);
                interior.Box(assets.wall, new Vector3(-1.52f, y + 0.15f, -4.42f), new Vector3(0.6f, 0.12f, 0.36f), 0.05f);
                interior.Box(assets.accent, new Vector3(-1.52f, y + 0.12f, -3.05f), new Vector3(0.84f, 0.03f, 0.8f), 0.01f);
            }
            interior.Box(assets.wallDark, new Vector3(-1.5f, 0.17f, -3.65f), new Vector3(0.9f, 0.32f, 2.16f));
            foreach (float z in new[] { -4.72f, -2.58f })
                interior.Box(assets.wallDark, new Vector3(-1.5f, 1.05f, z), new Vector3(0.98f, 2.1f, 0.06f));
            Solid("Bunks", new Vector3(-1.5f, 1.05f, -3.65f), new Vector3(0.98f, 2.1f, 2.2f));

            // Table and benches under the left window
            interior.Box(assets.trim, new Vector3(-1.45f, 0.72f, -1.3f), new Vector3(0.75f, 0.05f, 0.85f), 0.02f);
            interior.Cylinder(assets.wallDark, new Vector3(-1.45f, 0f, -1.3f), new Vector3(-1.45f, 0.7f, -1.3f), 0.06f, 0.06f);
            interior.Cylinder(assets.accent, new Vector3(-1.35f, 0.745f, -1.12f), new Vector3(-1.35f, 0.84f, -1.12f), 0.035f, 0.04f, 12);
            foreach (float z in new[] { -2.12f, -0.48f })
            {
                interior.Box(assets.wallDark, new Vector3(-1.45f, 0.2f, z), new Vector3(0.75f, 0.4f, 0.4f));
                interior.Box(assets.fabric, new Vector3(-1.45f, 0.45f, z), new Vector3(0.75f, 0.1f, 0.42f), 0.04f);
            }
            Solid("Dinette", new Vector3(-1.45f, 0.38f, -1.3f), new Vector3(0.75f, 0.76f, 2.1f));

            // Galley, rear and middle right
            interior.Box(assets.wall, new Vector3(1.6f, 1.02f, -4.15f), new Vector3(0.7f, 2.0f, 1.3f), 0.02f);
            interior.Box(assets.console, new Vector3(1.245f, 1.35f, -4.15f), new Vector3(0.02f, 0.5f, 0.8f));
            interior.Box(assets.wallDark, new Vector3(1.245f, 0.65f, -4.15f), new Vector3(0.02f, 0.6f, 1.1f));
            interior.Box(assets.wallDark, new Vector3(1.6f, 0.43f, -2.0f), new Vector3(0.66f, 0.86f, 2.9f));
            interior.Box(assets.trim, new Vector3(1.57f, 0.89f, -2.0f), new Vector3(0.76f, 0.05f, 2.95f), 0.015f);
            for (int i = 0; i < 4; i++)
                interior.Box(assets.wall, new Vector3(1.262f, 0.45f, -3.06f + i * 0.71f), new Vector3(0.02f, 0.66f, 0.66f), 0.008f);
            interior.Cylinder(assets.trim, new Vector3(1.75f, 0.9f, -1.1f), new Vector3(1.75f, 1.12f, -1.1f), 0.02f, 0.02f, 8);
            interior.Box(assets.console, new Vector3(1.55f, 0.918f, -1.1f), new Vector3(0.36f, 0.01f, 0.5f), 0f);
            Solid("Galley", new Vector3(1.6f, 1.02f, -4.15f), new Vector3(0.72f, 2.04f, 1.32f));
            Solid("Counter", new Vector3(1.6f, 0.46f, -2.0f), new Vector3(0.74f, 0.92f, 2.95f));

            // Workstation, front right
            interior.Box(assets.wallDark, new Vector3(1.62f, 0.4f, 0.85f), new Vector3(0.62f, 0.8f, 1.7f));
            interior.Box(assets.console, new Vector3(1.55f, 0.84f, 0.85f), new Vector3(0.78f, 0.06f, 1.75f), 0.02f);
            foreach (float z in new[] { 0.45f, 1.25f })
            {
                interior.Box(assets.console, new Vector3(1.84f, 1.33f, z), new Vector3(0.06f, 0.52f, 0.74f), 0.015f);
                interior.Box(assets.screen, new Vector3(1.805f, 1.33f, z), new Vector3(0.01f, 0.45f, 0.67f), 0f);
            }
            Solid("Workstation", new Vector3(1.6f, 0.6f, 0.85f), new Vector3(0.78f, 1.2f, 1.75f));

            // Pipes and cable trays along the ceiling
            foreach (float side in new[] { -1f, 1f })
            {
                interior.Cylinder(assets.trim, new Vector3(side * 0.62f, 2.34f, -8.5f), new Vector3(side * 0.62f, 2.34f, 1.88f), 0.035f, 0.035f, 10);
                interior.Cylinder(assets.accent, new Vector3(side * 0.72f, 2.35f, -8.5f), new Vector3(side * 0.72f, 2.35f, 1.88f), 0.02f, 0.02f, 8);
            }
            for (float z = -8f; z < 1.9f; z += 1.3f)
                interior.Box(assets.wallDark, new Vector3(0f, 2.36f, z), new Vector3(1.7f, 0.1f, 0.08f));
        }

        void EngineRoom()
        {
            var core = new Vector3(0f, 0f, -7.35f);
            interior.Cylinder(assets.wallDark, core, core + Vector3.up * 0.45f, 0.62f, 0.5f, 24);
            interior.Cylinder(assets.wallDark, core + Vector3.up * 1.95f, core + Vector3.up * 2.4f, 0.5f, 0.62f, 24);
            interior.Cylinder(assets.reactor, core + Vector3.up * 0.45f, core + Vector3.up * 1.95f, 0.27f, 0.27f, 24, false);
            for (int i = 0; i < 4; i++)
                interior.Torus(assets.trim, core + Vector3.up * (0.62f + i * 0.39f), Vector3.up, 0.38f, 0.045f, 32, 8);
            for (int i = 0; i < 4; i++)
            {
                float angle = (i * 90f + 45f) * Mathf.Deg2Rad;
                Vector3 offset = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * 0.47f;
                interior.Cylinder(assets.accent, core + offset + Vector3.up * 0.4f, core + offset + Vector3.up * 2f, 0.03f, 0.03f, 8);
            }
            var coreCollider = Child(collision, "Reactor").gameObject.AddComponent<CapsuleCollider>();
            coreCollider.center = core + Vector3.up * 1.2f;
            coreCollider.radius = 0.62f;
            coreCollider.height = 3.6f;

            // Coolant tanks, left
            for (int i = 0; i < 3; i++)
            {
                float z = -5.75f - i * 0.72f;
                interior.Cylinder(assets.wall, new Vector3(-1.6f, 0.15f, z), new Vector3(-1.6f, 1.8f, z), 0.29f, 0.29f, 20);
                foreach (float y in new[] { 0.5f, 1.45f })
                    interior.Torus(assets.accent, new Vector3(-1.6f, y, z), Vector3.up, 0.29f, 0.02f, 24, 6);
                interior.Cylinder(assets.trim, new Vector3(-1.6f, 1.8f, z), new Vector3(-1.6f, 2.2f, z), 0.05f, 0.05f, 8);
            }
            Solid("Tanks", new Vector3(-1.6f, 1f, -6.47f), new Vector3(0.62f, 2f, 2.1f));

            // Repair console, right
            var station = Child(ship, "Repair Station");
            station.localPosition = new Vector3(1.58f, 0f, -6.1f);
            interior.Box(assets.wallDark, new Vector3(1.62f, 0.5f, -6.1f), new Vector3(0.6f, 1f, 1.1f), 0.02f);
            interior.Box(assets.console, new Vector3(1.62f, 1.03f, -6.1f), new Vector3(0.7f, 0.07f, 1.16f), 0.02f);
            interior.Box(assets.console, new Vector3(1.82f, 1.42f, -6.1f), new Vector3(0.06f, 0.6f, 0.95f), 0.015f);
            interior.Box(assets.screen, new Vector3(1.785f, 1.42f, -6.1f), new Vector3(0.01f, 0.52f, 0.86f), 0f);
            interior.Box(assets.accent, new Vector3(1.4f, 1.09f, -6.1f), new Vector3(0.12f, 0.05f, 0.5f), 0.015f);
            Text label = ScreenText(ship, "Repair Label", new Vector3(1.775f, 1.42f, -6.1f), Quaternion.Euler(0f, 90f, 0f), new Vector2(0.82f, 0.48f));
            label.text = "<size=52>DAMAGE CONTROL</size>\nhull repair";
            label.alignment = TextAnchor.MiddleCenter;
            var box = station.gameObject.AddComponent<BoxCollider>();
            box.center = new Vector3(0.05f, 0.9f, 0f);
            box.size = new Vector3(0.72f, 1.8f, 1.2f);
            var repair = station.gameObject.AddComponent<RepairStation>();
            repair.hull = Hull;
            repair.sound = Sound(station, "Audio/repair.wav", 0.6f, 1f);

            Light glow = PointLight("Reactor Light", core + new Vector3(0f, 1.2f, 0.9f), new Color(0.3f, 0.85f, 1f), 1.4f, 5f);
            glow.transform.SetParent(ship, false);
        }

        void Cockpit()
        {
            // Dashboard, wrapping round the pilot
            var tilt = Quaternion.Euler(-28f, 0f, 0f);
            interior.Box(assets.wallDark, new Vector3(0f, 0.36f, 5.05f), new Vector3(2.1f, 0.72f, 0.6f), 0.02f);
            interior.Box(assets.console, new Vector3(0f, 0.74f, 4.95f), new Vector3(2.3f, 0.07f, 0.75f), 0.02f);
            foreach (int i in new[] { -1, 0, 1 })
            {
                var position = new Vector3(i * 0.62f, 0.90f, 5.02f - Mathf.Abs(i) * 0.06f);
                Quaternion turn = Quaternion.Euler(0f, i * 18f, 0f) * Quaternion.Euler(28f, 0f, 0f);
                interior.Box(assets.console, position, new Vector3(0.6f, 0.34f, 0.05f), turn, 0.015f);
                interior.Box(assets.screen, position + turn * new Vector3(0f, 0f, -0.028f), new Vector3(0.55f, 0.29f, 0.006f), turn, 0f);
            }
            Solid("Dashboard", new Vector3(0f, 0.5f, 5.3f), new Vector3(2.6f, 1f, 1.1f));

            // Side consoles
            foreach (float side in new[] { -1f, 1f })
            {
                Quaternion toe = Quaternion.Euler(0f, side * -9f, 0f);
                interior.Box(assets.wallDark, new Vector3(side * 1.22f, 0.32f, 3.95f), new Vector3(0.45f, 0.64f, 1.5f), toe, 0.02f);
                interior.Box(assets.console, new Vector3(side * 1.2f, 0.67f, 3.95f), new Vector3(0.5f, 0.06f, 1.55f), toe, 0.02f);
                for (int i = 0; i < 6; i++)
                    interior.Box(i % 3 == 0 ? assets.accent : assets.trim,
                        new Vector3(side * (1.24f - i * 0.02f), 0.715f, 3.45f + i * 0.2f), new Vector3(0.22f, 0.03f, 0.07f), toe, 0.008f);
                Solid("Side Console", new Vector3(side * 1.25f, 0.35f, 3.95f), new Vector3(0.5f, 0.7f, 1.6f), toe);
            }

            // Overhead panel
            interior.Box(assets.console, new Vector3(0f, 2.2f, 3.3f), new Vector3(0.9f, 0.08f, 1.1f), 0.02f);
            for (int i = 0; i < 10; i++)
                interior.Box(i % 4 == 1 ? assets.accent : assets.trim,
                    new Vector3(-0.3f + i % 5 * 0.15f, 2.15f, 3.1f + i / 5 * 0.3f), new Vector3(0.05f, 0.03f, 0.1f), 0.008f);

            // Seat
            Transform seat = Child(ship, "Pilot Seat");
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
            var chase = chasePivot.gameObject.AddComponent<ChaseView>();
            chase.ship = Flight;
            chase.viewPoint = Child(chasePivot, "View Point");
            chase.viewPoint.localPosition = new Vector3(0f, 3.2f, -chase.distance);
            chase.viewPoint.localRotation = Quaternion.Euler(5f, 0f, 0f);

            Seat = seat.gameObject.AddComponent<PilotSeat>();
            Seat.ship = Flight;
            Seat.cameraRig = cameraRig;
            Seat.chaseView = chase;
            Seat.pilotHead = Child(seat, "Pilot Head");
            Seat.pilotHead.localPosition = new Vector3(0f, 1.24f, 0.05f);
            Seat.standPoint = Child(seat, "Stand Point");
            Seat.standPoint.localPosition = new Vector3(0f, 0.02f, -0.95f);

            Transform displays = Child(ship, "Dashboard Displays");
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
                Quaternion lean = Quaternion.Euler(0f, 0f, side * 42f);
                foreach (Vector2 run in new[] { new Vector2(-8.3f, -5.3f), new Vector2(-4.7f, -2.6f), new Vector2(-2.2f, -0.4f), new Vector2(0f, 1.7f) })
                {
                    if (side < 0f && run.x == 0f) continue; // airlock
                    var center = new Vector3(side * 1.68f, 2.1f, (run.x + run.y) * 0.5f);
                    strips.Box(assets.lightStrip, center, new Vector3(0.09f, 0.03f, run.y - run.x), lean, 0.01f);
                }
            }

            var white = new Color(0.88f, 0.95f, 1f);
            CabinLight(new Vector3(0f, 1.75f, -3.7f), white, 1.1f, 5.5f);
            CabinLight(new Vector3(0f, 1.75f, -1.3f), white, 1.1f, 5.5f);
            CabinLight(new Vector3(0f, 1.75f, 0.8f), white, 0.9f, 5f);
            CabinLight(new Vector3(0f, 1.75f, -6.0f), white, 0.7f, 5f);
            CabinLight(new Vector3(0f, 1.8f, 2.9f), new Color(0.7f, 0.82f, 1f), 0.4f, 3.6f);
        }

        void CabinLight(Vector3 position, Color color, float intensity, float range) =>
            cabinLights.Add(PointLight("Cabin Light", position, color, intensity, range));

        Light PointLight(string name, Vector3 position, Color color, float intensity, float range)
        {
            Transform holder = Child(ship, name);
            holder.localPosition = position;
            var light = holder.gameObject.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = color;
            light.intensity = intensity;
            light.range = range;
            light.shadows = LightShadows.None;
            return light;
        }

        void CabinLightSwitch(Renderer strip)
        {
            Transform panel = Child(ship, "Light Switch");
            panel.localPosition = new Vector3(0.82f, 1.25f, -4.86f);
            var mesh = new MeshBuilder();
            mesh.Box(assets.console, Vector3.zero, new Vector3(0.14f, 0.2f, 0.03f));
            mesh.Box(assets.lightStrip, new Vector3(0f, 0.03f, 0.018f), new Vector3(0.06f, 0.07f, 0.01f), 0f);
            MeshObject(panel, "Panel", mesh);
            var box = panel.gameObject.AddComponent<BoxCollider>();
            box.size = new Vector3(0.2f, 0.28f, 0.1f);

            var control = panel.gameObject.AddComponent<LightSwitch>();
            control.lights = cabinLights.ToArray();
            control.strips = strip;
            control.sound = Sound(panel, "Audio/click.wav", 0.5f, 1f);
        }

        // ---------------------------------------------------------------- Exterior

        void Exterior()
        {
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
                exterior.Extrude(assets.hull, wing, Vector3.up * 0.2f);
                var stripe = new List<Vector3>
                {
                    new Vector3(side * 5.9f, 0.635f, -5.72f), new Vector3(side * 6.5f, 0.601f, -6.38f),
                    new Vector3(side * 6.5f, 0.601f, -8.93f), new Vector3(side * 5.9f, 0.635f, -8.84f)
                };
                exterior.Extrude(assets.hullAccent, stripe, Vector3.up * 0.225f);

                // Winglet
                var fin = new List<Vector3>
                {
                    new Vector3(side * 7.35f, 0.3f, -7.2f), new Vector3(side * 7.75f, 1.9f, -8.7f),
                    new Vector3(side * 7.75f, 1.9f, -9.6f), new Vector3(side * 7.35f, 0.3f, -9.3f)
                };
                exterior.Extrude(assets.hullDark, fin, Vector3.right * 0.12f);

                // Engine nacelle
                var axis = new Vector3(side * 3.9f, 0.85f, 0f);
                exterior.Cylinder(assets.hullDark, axis + Vector3.forward * -3.0f, axis + Vector3.forward * -3.9f, 0.62f, 0.95f, 24);
                exterior.Cylinder(assets.hull, axis + Vector3.forward * -3.9f, axis + Vector3.forward * -8.3f, 0.95f, 0.98f, 24, false);
                exterior.Cylinder(assets.hullDark, axis + Vector3.forward * -8.3f, axis + Vector3.forward * -9.7f, 0.98f, 0.72f, 24, false);
                exterior.Torus(assets.hullAccent, axis + Vector3.forward * -4.6f, Vector3.forward, 0.95f, 0.05f, 32, 8);
                exterior.Torus(assets.trim, axis + Vector3.forward * -9.7f, Vector3.forward, 0.70f, 0.06f, 32, 8);
                nozzles.Disc(assets.engineGlow, axis + Vector3.forward * -9.6f, Vector3.back, 0.68f, 24);
                exhausts.Add(Exhaust(axis + Vector3.forward * -9.65f, 0.62f, 7f));
            }

            // Centre engine
            exterior.Cylinder(assets.hullDark, new Vector3(0f, 1.15f, -8.9f), new Vector3(0f, 1.15f, -9.8f), 0.95f, 0.7f, 24, false);
            exterior.Torus(assets.trim, new Vector3(0f, 1.15f, -9.8f), Vector3.forward, 0.68f, 0.06f, 32, 8);
            nozzles.Disc(assets.engineGlow, new Vector3(0f, 1.15f, -9.7f), Vector3.back, 0.66f, 24);
            exhausts.Add(Exhaust(new Vector3(0f, 1.15f, -9.75f), 0.6f, 6f));

            // Dorsal spine, sensor mast and belly tank
            exterior.Box(assets.hullDark, new Vector3(0f, 2.82f, -4.6f), new Vector3(1.0f, 0.3f, 6.4f), 0.08f);
            exterior.Box(assets.hull, new Vector3(0f, 3.0f, -6.2f), new Vector3(0.7f, 0.3f, 2.6f), 0.08f);
            exterior.Box(assets.hullAccent, new Vector3(0f, 2.99f, -2.6f), new Vector3(0.5f, 0.06f, 1.2f), 0.02f);
            exterior.Cylinder(assets.trim, new Vector3(0.3f, 2.9f, -7.0f), new Vector3(0.3f, 4.1f, -7.4f), 0.04f, 0.015f, 8);
            exterior.Cylinder(assets.trim, new Vector3(-0.25f, 2.9f, -6.6f), new Vector3(-0.25f, 3.7f, -6.8f), 0.03f, 0.015f, 8);
            exterior.Box(assets.hullDark, new Vector3(0f, -0.45f, -3.4f), new Vector3(2.4f, 0.35f, 7.5f), 0.12f);

            var effects = ship.gameObject.AddComponent<ShipEffects>();
            effects.ship = Flight;
            effects.cameraRig = cameraRig;
            effects.spacewalk = player.GetComponent<Spacewalk>();
            effects.exhausts = exhausts.ToArray();
            effects.nozzles = MeshObject(ship, "Engine Nozzles", nozzles);
            effects.engineLoop = Sound(ship, "Audio/engine_loop.wav", 0.1f, 0f);
            effects.engineLoop.loop = true;
            effects.engineLoop.playOnAwake = true;
            effects.impactSound = Sound(ship, "Audio/impact.wav", 1f, 0f);
        }

        Renderer Exhaust(Vector3 position, float radius, float length)
        {
            Transform holder = Child(ship, "Exhaust");
            holder.localPosition = position;
            var mesh = new MeshBuilder();
            mesh.Cylinder(assets.exhaust, Vector3.zero, Vector3.back * length, radius, 0.05f, 24, false);
            mesh.Cylinder(assets.exhaust, Vector3.zero, Vector3.back * (length * 0.55f), radius * 0.55f, 0.02f, 24, false);
            Renderer renderer = MeshObject(holder, null, mesh);
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return renderer;
        }

        // ---------------------------------------------------------------- Helpers

        SlidingDoor Door(string name, Vector3 position, Quaternion rotation)
        {
            Transform frame = Child(ship, name);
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

        void Solid(string name, Vector3 center, Vector3 size) => Solid(name, center, size, Quaternion.identity);

        void Solid(string name, Vector3 center, Vector3 size, Quaternion rotation)
        {
            Transform holder = Child(collision, name);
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

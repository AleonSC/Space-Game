using UnityEngine;
using UnityEngine.UI;

namespace SpaceGame.EditorTools
{
    /// <summary>The drone, and the station it is launched from.</summary>
    public sealed partial class ShipBuilder
    {
        public Drone Drone { get; private set; }

        MeshBuilder droneParts;
        Mesh droneMesh;

        void BuildDrone()
        {
            droneParts = DroneModel();
            droneMesh = assets.Store(droneParts.ToMesh("Drone"));

            var root = new GameObject("Drone") { layer = SpaceGame.Tether.IgnoredLayer };
            var hull = root.AddComponent<CharacterController>();
            Drone = root.AddComponent<Drone>();
            hull.radius = Drone.radius;
            hull.height = Drone.radius * 2f;
            hull.center = Vector3.zero;
            hull.stepOffset = 0f;
            hull.slopeLimit = 90f;
            hull.skinWidth = 0.03f;
            hull.minMoveDistance = 0f;
            hull.enabled = false;

            Drone.ship = Flight;
            Drone.airlock = Airlock;
            Drone.cameraRig = cameraRig;
            Drone.body = Child(root.transform, "Body").gameObject;
            Drone.model = Child(Drone.body.transform, "Lean");
            Draw(Drone.model, "Model", droneMesh, droneParts.Materials);
            Light lamp = Lamp(Drone.body.transform, new Vector3(0f, 0.02f, 0.3f), Vector3.forward, 80f);
            lamp.name = "Lamp";
            lamp.intensity = 7f;
            lamp.range = 70f;
            Drone.body.SetActive(false);
            Drone.eye = Child(root.transform, "Eye");
            Drone.eye.localPosition = new Vector3(0f, 0.02f, 0.28f);
            Drone.chaseView = Child(root.transform, "View From Behind");
            Drone.motor = Sound(root.transform, "Audio/drone_loop.wav", 0.1f, 0f);
            Drone.motor.loop = true;
            Drone.impactSound = Sound(root.transform, "Audio/impact.wav", 1f, 0f);
            Drone.impactSound.pitch = 1.5f;
        }

        /// <summary>A round body with the camera at the front, and a thruster on each of its four arms.</summary>
        MeshBuilder DroneModel()
        {
            var mesh = new MeshBuilder();
            mesh.Revolve(assets.hull, new[]
            {
                new Vector2(0f, -0.09f), new Vector2(0.09f, -0.085f), new Vector2(0.15f, -0.045f), new Vector2(0.17f, 0f),
                new Vector2(0.15f, 0.05f), new Vector2(0.09f, 0.09f), new Vector2(0f, 0.1f)
            }, 32);
            mesh.Torus(assets.accent, Vector3.zero, Vector3.up, 0.168f, 0.012f, 40, 8);

            // Camera
            mesh.Cylinder(assets.console, new Vector3(0f, 0.01f, 0.1f), new Vector3(0f, 0.01f, 0.215f), 0.075f, 0.065f, 24);
            mesh.Torus(assets.trim, new Vector3(0f, 0.01f, 0.215f), Vector3.forward, 0.058f, 0.01f, 28, 6);
            mesh.Disc(assets.reactor, new Vector3(0f, 0.01f, 0.218f), Vector3.forward, 0.03f, 20);

            foreach (float x in new[] { -1f, 1f })
                foreach (float z in new[] { -1f, 1f })
                {
                    var pod = new Vector3(x * 0.2f, 0.01f, z * 0.2f);
                    mesh.Box(assets.trim, pod * 0.72f, new Vector3(0.03f, 0.022f, 0.16f), Quaternion.Euler(0f, x * z * 45f, 0f), 0.006f);
                    mesh.Cylinder(assets.hullDark, pod + Vector3.down * 0.05f, pod + Vector3.up * 0.045f, 0.045f, 0.052f, 20);
                    mesh.Torus(assets.accent, pod + Vector3.up * 0.045f, Vector3.up, 0.05f, 0.007f, 24, 6);
                    mesh.Disc(assets.engineGlow, pod + Vector3.down * 0.051f, Vector3.down, 0.034f, 16);
                    // Position lights: green on the right, orange on the left
                    mesh.Box(x > 0f ? assets.tetherGlow : assets.beaconGlow, pod + new Vector3(x * 0.052f, 0f, 0f), new Vector3(0.012f, 0.02f, 0.03f), 0f);
                }

            // Skids and antenna
            foreach (float x in new[] { -0.09f, 0.09f })
            {
                mesh.Box(assets.trim, new Vector3(x, -0.17f, 0f), new Vector3(0.018f, 0.014f, 0.24f), 0.004f);
                foreach (float z in new[] { -0.06f, 0.06f })
                    mesh.Cylinder(assets.trim, new Vector3(x, -0.17f, z), new Vector3(x * 0.8f, -0.06f, z), 0.008f, 0.008f, 8);
            }
            mesh.Cylinder(assets.trim, new Vector3(0f, 0.08f, -0.07f), new Vector3(0f, 0.21f, -0.1f), 0.006f, 0.004f, 8);
            mesh.Box(assets.reactor, new Vector3(0f, 0.215f, -0.101f), Vector3.one * 0.016f, 0.004f);
            return mesh;
        }

        /// <summary>On the left the launch tube, on the right the controls.</summary>
        void DroneConsole()
        {
            const float tubeX = -0.46f, deskX = 0.49f, padTop = 0.47f, housing = 1.88f;
            var pad = new Vector3(tubeX, 0f, 0f);
            Vector3 At(float y) => pad + Vector3.up * y;

            var mesh = new MeshBuilder();
            mesh.Cylinder(assets.wallDark, At(0f), At(0.4f), 0.46f, 0.42f, 32);
            mesh.Cylinder(assets.console, At(0.4f), At(padTop), 0.42f, 0.4f, 32);
            mesh.Torus(assets.reactor, At(padTop), Vector3.up, 0.32f, 0.01f, 40, 6);
            mesh.Torus(assets.accent, At(0.4f), Vector3.up, 0.425f, 0.016f, 40, 6);
            // The drone goes up into this, and out through the roof
            mesh.Cylinder(assets.wallDark, At(housing), At(2.24f), 0.42f, 0.46f, 32);
            mesh.Cylinder(assets.trim, At(2.24f), At(2.39f), 0.3f, 0.3f, 24);
            mesh.Torus(assets.accent, At(housing), Vector3.up, 0.42f, 0.02f, 40, 6);
            mesh.Torus(assets.reactor, At(housing - 0.003f), Vector3.up, 0.3f, 0.01f, 40, 6);
            for (int i = 0; i < 3; i++)
            {
                Vector3 offset = Quaternion.Euler(0f, 90f + i * 90f, 0f) * Vector3.forward * 0.425f;
                mesh.Cylinder(assets.trim, At(0.38f) + offset, At(housing + 0.02f) + offset, 0.02f, 0.02f, 8);
            }

            // Desk with two sticks, and the screen behind it
            mesh.Box(assets.wallDark, new Vector3(deskX, 0.42f, -0.06f), new Vector3(0.84f, 0.84f, 0.62f), 0.02f);
            mesh.Box(assets.console, new Vector3(deskX, 0.87f, 0f), new Vector3(0.92f, 0.07f, 0.8f), 0.02f);
            mesh.Box(assets.accent, new Vector3(deskX, 0.76f, 0.26f), new Vector3(0.7f, 0.03f, 0.02f), 0.008f);
            mesh.Box(assets.console, new Vector3(deskX, 1.36f, -0.24f), new Vector3(0.88f, 0.6f, 0.06f), 0.015f);
            mesh.Box(assets.screen, new Vector3(deskX, 1.36f, -0.205f), new Vector3(0.8f, 0.52f, 0.01f), 0f);
            mesh.Box(assets.console, new Vector3(deskX, 0.98f, -0.26f), new Vector3(0.14f, 0.24f, 0.05f), 0.01f);
            foreach (float side in new[] { -1f, 1f })
            {
                var stick = new Vector3(deskX + side * 0.24f, 0.905f, 0.16f);
                mesh.Cylinder(assets.wallDark, stick, stick + Vector3.up * 0.025f, 0.07f, 0.055f, 20);
                mesh.Cylinder(assets.trim, stick + Vector3.up * 0.02f, stick + new Vector3(0f, 0.11f, 0.012f), 0.011f, 0.011f, 10);
                mesh.Cylinder(assets.accent, stick + new Vector3(0f, 0.1f, 0.011f), stick + new Vector3(0f, 0.14f, 0.016f), 0.026f, 0.02f, 14);
            }
            for (int i = 0; i < 4; i++)
                mesh.Box(i == 0 ? assets.tetherGlow : assets.trim, new Vector3(deskX - 0.09f + i * 0.06f, 0.912f, 0.2f), new Vector3(0.035f, 0.016f, 0.035f), 0.005f);

            Fitting fitting = Add("drone", "Drone station", mesh, Space(-0.92f, 0f, 0f, 2.28f, -0.46f, 0.46f),
                Space(0.03f, 0.95f, 0f, 0.92f, -0.4f, 0.4f), Space(0.05f, 0.93f, 0.92f, 1.66f, -0.29f, -0.18f));

            var glass = new MeshBuilder();
            glass.Cylinder(assets.glass, At(padTop), At(housing), 0.4f, 0.4f, 32, false);
            Pane(fitting.transform, glass);
            PointLight(fitting.transform, "Light", new Vector3(tubeX, 1.5f, 0.3f), new Color(0.3f, 0.85f, 1f), 0.6f, 2.4f);

            var station = fitting.gameObject.AddComponent<DroneStation>();
            station.drone = Drone;
            station.docked = Child(fitting.transform, "Docked Drone");
            station.docked.localPosition = At(padTop + 0.18f);
            Draw(station.docked, "Model", droneMesh, droneParts.Materials);
            station.view = Child(fitting.transform, "View");
            station.view.localPosition = new Vector3(deskX, 1.36f, 0.16f);
            station.view.localRotation = Quaternion.Euler(0f, 180f, 0f);
            Text label = ScreenText(fitting.transform, "Status", new Vector3(deskX, 1.36f, -0.195f), Quaternion.Euler(0f, 180f, 0f), new Vector2(0.76f, 0.48f));
            label.alignment = TextAnchor.MiddleCenter;
            label.fontSize = 88;
            station.status = label;
        }
    }
}

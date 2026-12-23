using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace SpaceGame.EditorTools
{
    /// <summary>Builds everything outside the ship. Distances are in metres from the starting point.</summary>
    public sealed class SpaceBuilder
    {
        const float AirThickness = 1.06f;
        const float RingInnerRadius = 0.55f;

        static readonly Vector3 SunDirection = new Vector3(-0.8f, 0.42f, -0.32f).normalized;
        static readonly Vector3 PlanetPosition = new Vector3(3600f, -900f, 7600f);
        static readonly Vector3 MoonPosition = new Vector3(-3300f, 700f, 5200f);
        static readonly Vector3 GiantPosition = new Vector3(-19000f, 5200f, 26000f);
        static readonly Vector3 HolePosition = new Vector3(14900f, 18200f, 71200f);
        static readonly Vector3 StationPosition = new Vector3(420f, 30f, 1100f);
        static readonly Vector3 FieldPosition = new Vector3(-700f, 60f, 2600f);

        readonly AssetLibrary assets;
        readonly System.Random random = new System.Random(7);
        readonly List<Beacon> beacons = new List<Beacon>();
        readonly Mesh sphere;

        public Transform Root { get; }
        public Light Sun { get; private set; }
        public Ufo Ufo { get; private set; }
        public BlackHole Hole { get; private set; }
        public Tesseract Tesseract { get; private set; }
        public Beacon[] Beacons => beacons.ToArray();

        public SpaceBuilder(AssetLibrary assets)
        {
            this.assets = assets;
            Root = new GameObject("Universe", typeof(Universe)).transform;
            sphere = assets.Store(SpaceMeshes.Sphere("Planet Sphere", 128, 64));
        }

        public void Build()
        {
            BuildSun();
            Transform thalassa = BuildPlanet("Thalassa", PlanetPosition, 1800f, assets.planet, assets.planetAir, 0.12f);
            Transform cinder = BuildPlanet("Cinder", MoonPosition, 380f, assets.moon, null, 0.2f);
            Transform goliath = BuildPlanet("Goliath", GiantPosition, 6500f, assets.gasGiant, assets.giantAir, 0.15f);
            Transform rings = BuildRings();
            BuildBlackHole(new[] { thalassa, cinder, goliath }, rings);
            BuildTesseract();
            BuildStation();
            BuildAsteroids();
            BuildUfo();

            Beacon("Beacon Alpha", StationPosition + new Vector3(-150f, 40f, -60f));
            Beacon("Beacon Bravo", FieldPosition + new Vector3(180f, 20f, -120f));
            Beacon("Beacon Charlie", FieldPosition + new Vector3(-420f, 130f, 380f));
            Beacon("Beacon Delta", MoonPosition + new Vector3(330f, 160f, -400f));
            Beacon("Beacon Echo", PlanetPosition + new Vector3(-1300f, 900f, -1700f));
        }

        void BuildSun()
        {
            Transform holder = ShipBuilder.Child(Root, "Sun");
            holder.localRotation = Quaternion.LookRotation(-SunDirection);
            Sun = holder.gameObject.AddComponent<Light>();
            Sun.type = LightType.Directional;
            Sun.color = new Color(1f, 0.95f, 0.87f);
            Sun.intensity = 2f;
            Sun.shadows = LightShadows.Soft;
            assets.sky.SetVector("_SunDirection", SunDirection);
        }

        /// <returns>The solid part.</returns>
        Transform BuildPlanet(string name, Vector3 position, float radius, Material surface, Material air, float spin)
        {
            Transform planet = ShipBuilder.Child(Root, name);
            planet.localPosition = position;

            Transform ground = Ball(planet, "Surface", radius, surface);
            ground.localRotation = Quaternion.Euler(12f, 40f, 18f);
            ground.gameObject.AddComponent<Spin>().degreesPerSecond = new Vector3(0f, spin, 0f);

            float edge = radius;
            if (air != null)
            {
                edge = radius * AirThickness;
                Transform shell = Ball(planet, "Atmosphere", edge, air);
                shell.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
                air.SetFloat("_ShellScale", AirThickness);
            }

            Obstacle(planet, edge);
            Nav(planet, name, edge);
            return ground;
        }

        Transform Ball(Transform parent, string name, float radius, Material material)
        {
            Transform ball = ShipBuilder.Child(parent, name);
            ball.localScale = Vector3.one * radius;
            Render(ball, sphere, material);
            return ball;
        }

        Transform BuildRings()
        {
            Transform rings = ShipBuilder.Child(Root, "Goliath Rings");
            rings.localPosition = GiantPosition;
            rings.localRotation = Quaternion.Euler(17f, 0f, -21f);
            rings.localScale = Vector3.one * 15500f;
            Render(rings, assets.Store(SpaceMeshes.Ring("Rings", RingInnerRadius)), assets.rings).shadowCastingMode = ShadowCastingMode.Off;
            return rings;
        }

        /// <param name="planets">In the order of the maps in the black hole's material.</param>
        void BuildBlackHole(Transform[] planets, Transform rings)
        {
            const float lensRadius = 15f; // in horizon radii
            Transform holder = ShipBuilder.Child(Root, "Black Hole");
            holder.localPosition = HolePosition;
            holder.localRotation = Quaternion.Euler(-24f, 12f, 17f);
            Hole = holder.gameObject.AddComponent<BlackHole>();
            Nav(holder, "Black Hole", Hole.noReturn);

            Transform lens = Ball(holder, "Lens", Hole.horizon * lensRadius, assets.blackHole);
            lens.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            assets.blackHole.SetFloat("_LensRadius", lensRadius);
            assets.blackHole.SetFloat("_ShellScale", AirThickness);
            assets.blackHole.SetFloat("_RingInner", RingInnerRadius);
            assets.blackHole.SetVector("_SunDirection", SunDirection);
            var view = lens.gameObject.AddComponent<BlackHoleLens>();
            view.planets = planets;
            view.rings = rings;
        }

        void BuildTesseract()
        {
            Transform holder = ShipBuilder.Child(Root, "Tesseract");
            Tesseract = holder.gameObject.AddComponent<Tesseract>();
            Transform light = ShipBuilder.Child(holder, "Way Out");
            light.localPosition = Tesseract.arrival + new Vector3(0f, 0f, 1500f);
            Nav(light, "The light", 0f);
            light.gameObject.SetActive(false);
            Tesseract.wayOut = light.GetComponent<NavPoint>();

            // Not under the universe, because it stays around the ship
            Transform view = Ball(null, "Tesseract View", 1000f, assets.tesseract);
            view.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            view.gameObject.SetActive(false);
            Tesseract.view = view.gameObject;
        }

        void BuildAsteroids()
        {
            var meshes = new Mesh[6];
            for (int i = 0; i < meshes.Length; i++) meshes[i] = assets.Store(SpaceMeshes.Asteroid($"Asteroid {i + 1}", i + 1));

            Transform field = ShipBuilder.Child(Root, "Asteroid Field");
            field.localPosition = FieldPosition;
            Nav(field, "Asteroid Field", 0f);

            for (int i = 0; i < 240; i++)
            {
                Vector3 position = Vector3.Scale(SpaceMeshes.RandomDirection(random), new Vector3(950f, 260f, 950f)) *
                                   Mathf.Pow((float)random.NextDouble(), 0.45f);
                // Mostly small rocks with a few giants
                float radius = Mathf.Lerp(4f, 62f, Mathf.Pow((float)random.NextDouble(), 4f));

                Transform rock = ShipBuilder.Child(field, "Asteroid");
                rock.localPosition = position;
                rock.localRotation = Quaternion.LookRotation(SpaceMeshes.RandomDirection(random));
                rock.localScale = Vector3.one * radius;
                Render(rock, meshes[random.Next(meshes.Length)], assets.rock);
                Obstacle(rock, radius * 0.9f);
                rock.gameObject.AddComponent<Spin>().degreesPerSecond =
                    SpaceMeshes.RandomDirection(random) * SpaceMeshes.Range(random, 0.5f, 6f);
            }
        }

        void BuildStation()
        {
            const float ringRadius = 70f, tube = 7f;
            Transform station = ShipBuilder.Child(Root, "Halcyon Station");
            station.localPosition = StationPosition;
            station.localRotation = Quaternion.Euler(22f, 35f, 0f);
            Nav(station, "Halcyon Station", 20f);

            var mesh = new MeshBuilder();
            mesh.Torus(assets.hull, Vector3.zero, Vector3.up, ringRadius, tube, 72, 16);
            mesh.Torus(assets.beaconGlow, Vector3.zero, Vector3.up, ringRadius + tube - 0.1f, 0.5f, 72, 8);
            mesh.Torus(assets.lightStrip, Vector3.up * 5.4f, Vector3.up, ringRadius - 4.4f, 0.35f, 72, 8);
            mesh.Cylinder(assets.hull, Vector3.up * -22f, Vector3.up * 22f, 11f, 11f, 32);
            mesh.Cylinder(assets.hullDark, Vector3.up * 22f, Vector3.up * 34f, 11f, 5f, 32);
            mesh.Cylinder(assets.hullDark, Vector3.up * -22f, Vector3.up * -40f, 11f, 3f, 32);
            mesh.Cylinder(assets.trim, Vector3.up * 34f, Vector3.up * 78f, 0.8f, 0.2f, 10);
            foreach (float y in new[] { -14f, 0f, 14f }) mesh.Torus(assets.lightStrip, Vector3.up * y, Vector3.up, 11f, 0.3f, 48, 8);
            for (int i = 0; i < 4; i++)
            {
                Quaternion turn = Quaternion.Euler(0f, i * 90f, 0f);
                mesh.Cylinder(assets.hullDark, turn * new Vector3(10f, 0f, 0f), turn * new Vector3(ringRadius, 0f, 0f), 2.4f, 2.4f, 16, false);
            }
            Transform body = ShipBuilder.Child(station, "Body");
            Render(body, assets.Store(mesh.ToMesh("Station")), mesh.Materials);
            body.gameObject.AddComponent<Spin>().degreesPerSecond = new Vector3(0f, 1.5f, 0f);

            // Obstacles stay still; the ring looks the same from every angle as it turns.
            Transform obstacles = ShipBuilder.Child(station, "Obstacles");
            for (int i = 0; i < 36; i++)
            {
                Transform point = ShipBuilder.Child(obstacles, "Ring");
                point.localPosition = Quaternion.Euler(0f, i * 10f, 0f) * new Vector3(ringRadius, 0f, 0f);
                Obstacle(point, tube + 1f);
            }
            for (int i = -3; i <= 3; i++)
            {
                Transform point = ShipBuilder.Child(obstacles, "Hub");
                point.localPosition = new Vector3(0f, i * 10f, 0f);
                Obstacle(point, 11f);
            }
        }

        void BuildUfo()
        {
            var mesh = new MeshBuilder();
            mesh.Revolve(assets.ufoGlow, new[] { new Vector2(0f, -4f), new Vector2(2f, -3.9f), new Vector2(3.6f, -3.5f) });
            mesh.Revolve(assets.ufoHull, new[]
                { new Vector2(3.6f, -3.5f), new Vector2(8f, -3.1f), new Vector2(13f, -2.1f), new Vector2(17.3f, -0.9f) });
            mesh.Revolve(assets.ufoRim, new[]
                { new Vector2(17.3f, -0.9f), new Vector2(17.9f, -0.4f), new Vector2(17.9f, 0.4f), new Vector2(17.3f, 0.9f) });
            mesh.Revolve(assets.ufoHull, new[]
                { new Vector2(17.3f, 0.9f), new Vector2(13f, 1.8f), new Vector2(9.5f, 2.9f), new Vector2(7f, 4.3f) });

            var dome = new Vector2[9];
            for (int i = 0; i < dome.Length; i++)
            {
                float angle = i * Mathf.PI * 0.5f / (dome.Length - 1);
                dome[i] = new Vector2(Mathf.Cos(angle) * 6.8f, 4.1f + Mathf.Sin(angle) * 4.4f);
            }
            mesh.Revolve(assets.ufoDome, dome);
            mesh.Torus(assets.ufoRim, Vector3.up * 4.2f, Vector3.up, 6.9f, 0.35f, 64, 8);

            // Rim lights in groups, so you can see it turning
            for (int i = 0; i < 24; i++)
            {
                if (i % 4 == 3) continue;
                Vector3 outward = Quaternion.Euler(0f, i * 15f, 0f) * Vector3.right;
                mesh.Cylinder(assets.ufoGlow, outward * 17.4f, outward * 18.3f, 0.7f, 0.5f, 12);
            }

            Transform holder = ShipBuilder.Child(Root, "UFO");
            Transform body = ShipBuilder.Child(holder, "Body");
            Render(body, assets.Store(mesh.ToMesh("UFO")), mesh.Materials);
            body.gameObject.AddComponent<Spin>().degreesPerSecond = new Vector3(0f, 50f, 0f);
            Ufo = holder.gameObject.AddComponent<Ufo>();
            Ufo.body = body.gameObject;
        }

        void Beacon(string label, Vector3 position)
        {
            Transform holder = ShipBuilder.Child(Root, label);
            holder.localPosition = position;
            var mesh = new MeshBuilder();
            mesh.Cylinder(assets.hullDark, Vector3.up * -3f, Vector3.up * 3f, 0.5f, 0.5f, 12);
            mesh.Cylinder(assets.beaconGlow, Vector3.up * -0.8f, Vector3.up * 0.8f, 1.1f, 1.1f, 16);
            mesh.Torus(assets.hullAccent, Vector3.zero, Vector3.up, 2.6f, 0.18f, 32, 8);
            for (int i = 0; i < 3; i++)
                mesh.Cylinder(assets.trim, Vector3.zero, Quaternion.Euler(0f, i * 120f, 0f) * new Vector3(2.6f, 0f, 0f), 0.1f, 0.1f, 8, false);
            Render(holder, assets.Store(mesh.ToMesh(label)), mesh.Materials);
            holder.gameObject.AddComponent<Spin>().degreesPerSecond = new Vector3(0f, 40f, 0f);
            Nav(holder, label, 0f);
            beacons.Add(holder.gameObject.AddComponent<Beacon>());
        }

        static Renderer Render(Transform target, Mesh mesh, params Material[] materials)
        {
            target.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = target.gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterials = materials;
            return renderer;
        }

        static void Obstacle(Transform target, float radius) =>
            target.gameObject.AddComponent<SpaceObstacle>().radius = radius;

        static void Nav(Transform target, string label, float surfaceRadius)
        {
            var nav = target.gameObject.AddComponent<NavPoint>();
            nav.label = label;
            nav.surfaceRadius = surfaceRadius;
        }
    }
}

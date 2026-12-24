using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace SpaceGame.EditorTools
{
    /// <summary>
    /// Builds everything outside the ship: the black hole, the sun that orbits it, the planets that orbit the sun,
    /// and the station and the asteroids next to one of them. All lengths are in metres.
    /// </summary>
    public sealed class SpaceBuilder
    {
        const float LensRadius = 15f; // in radii of the black hole
        const float AirTop = 8f;      // in air heights, the same as in Air.hlsl

        // Directions from the place where the ship starts
        static readonly Vector3 ToSun = new Vector3(-0.8f, 0.42f, -0.32f).normalized;
        static readonly Vector3 ToHole = new Vector3(14900f, 18200f, 71200f).normalized;
        static readonly Vector3 ToThalassa = new Vector3(3600f, -900f, 7600f).normalized;

        static readonly Vector3 StationPosition = new Vector3(420f, 30f, 1100f);
        static readonly Vector3 FieldPosition = new Vector3(-700f, 60f, 2600f);
        static readonly Vector3 RelayPosition = new Vector3(-520f, -50f, 1150f);
        static readonly Quaternion RingTilt = Quaternion.Euler(17f, 0f, -21f);

        readonly AssetLibrary assets;
        readonly System.Random random = new System.Random(7);
        readonly List<CelestialBody> bodies = new List<CelestialBody>();
        readonly List<Planet> planets = new List<Planet>();
        readonly List<Beacon> beacons = new List<Beacon>();
        readonly Mesh sphere;

        public Transform Root { get; }
        public SolarSystem Space { get; }
        public Light Sun { get; private set; }
        public Ufo Ufo { get; private set; }
        public BlackHole Hole { get; private set; }
        public Tesseract Tesseract { get; private set; }
        public Beacon[] Beacons => beacons.ToArray();
        // For the abandoned stations
        public (CelestialBody site, Vector3 position, Quaternion rotation) Relay { get; private set; }
        public (CelestialBody site, Vector3 position, Quaternion rotation) Refinery { get; private set; }
        public (CelestialBody site, Vector3 position, Quaternion rotation) Observatory { get; private set; }

        public SpaceBuilder(AssetLibrary assets)
        {
            this.assets = assets;
            Root = new GameObject("Universe").transform;
            Space = Root.gameObject.AddComponent<SolarSystem>();
            sphere = assets.Store(SpaceMeshes.Sphere("Planet Sphere", 256, 128));
        }

        public void Build()
        {
            BuildSunlight();
            CelestialBody hole = BuildBlackHole();
            CelestialBody sun = BuildSun(hole);

            Planet cinder = BuildPlanet("Cinder", sun, 30000f, 8000000f, 40f, new Vector3(-0.35f, 0.1f, 0.94f), PlanetKind.Craters, 11);
            cinder.gravity = 2.4f;
            cinder.Body.turnMinutes = 20f;

            Planet thalassa = BuildPlanet("Thalassa", sun, 60000f, 16000000f, 60f, -ToSun, PlanetKind.Ocean, 4);
            thalassa.gravity = 9.2f;
            thalassa.Body.turnMinutes = 24f;
            thalassa.clouds = 0.42f;
            thalassa.cloudHeight = 2700f;
            BuildAir(thalassa, 1500f, new Vector3(0.05f, 0.12f, 0.29f), 0.045f);

            Planet goliath = BuildPlanet("Goliath", sun, 110000f, 35000000f, 120f, new Vector3(-0.25f, 0.12f, 0.96f), PlanetKind.Desert, 23);
            goliath.gravity = 12.5f;
            goliath.Body.turnMinutes = 30f;
            goliath.Body.pole = RingTilt * Vector3.up;
            goliath.clouds = 0.22f;
            goliath.cloudHeight = 4800f;
            BuildAir(goliath, 2300f, new Vector3(0.17f, 0.115f, 0.07f), 0.09f);
            BuildRings(goliath);

            CelestialBody site = BuildSite(thalassa);
            PlaceDerelicts(site, sun, goliath, hole);
            BuildTesseract();
            BuildUfo();

            Beacon("Beacon Alpha", site.transform, StationPosition + new Vector3(-150f, 40f, -60f)).warpStop = 950f;
            Beacon("Beacon Bravo", site.transform, FieldPosition + new Vector3(180f, 20f, -120f)).warpStop = 950f;
            // Where the sun is up and still rising. The first one can be seen from the start.
            GroundBeacon("Beacon Charlie", thalassa, -ToThalassa * 0.9f + ToSun);
            GroundBeacon("Beacon Delta", cinder, MorningSide(cinder, 40f));
            GroundBeacon("Beacon Echo", goliath, MorningSide(goliath, 25f));

            Space.bodies = bodies.ToArray();
            Space.planets = planets.ToArray();
            Space.sun = sun;
            Space.sunLight = Sun;
            Space.blackHole = Hole;
            Space.tesseract = Tesseract;
            Space.home = site;
        }

        // ---------------------------------------------------------------- Sun and planets

        void BuildSunlight()
        {
            Transform holder = ShipBuilder.Child(Root, "Sunlight");
            Sun = holder.gameObject.AddComponent<Light>();
            Sun.type = LightType.Directional;
            Sun.color = new Color(1f, 0.95f, 0.87f);
            Sun.intensity = 2f;
            Sun.shadows = LightShadows.Soft;
        }

        CelestialBody Body(string name, CelestialBody parent, float radius, Vector3 direction, float distance, float minutes)
        {
            var body = ShipBuilder.Child(Root, name).gameObject.AddComponent<CelestialBody>();
            body.parent = parent;
            body.radius = radius;
            body.direction = direction.normalized;
            body.distance = distance;
            body.orbitMinutes = minutes;
            // All orbits lie about flat, but go through the place where the body is now
            body.axis = (Vector3.up - body.direction * Vector3.Dot(Vector3.up, body.direction)).normalized;
            bodies.Add(body);
            return body;
        }

        /// <summary>The sun itself is part of the sky.</summary>
        CelestialBody BuildSun(CelestialBody hole)
        {
            CelestialBody sun = Body("Sun", hole, 600000f, -ToHole, 400000000f, 360f);
            sun.holdsFrom = 100000000f;
            sun.holdsUntil = 180000000f;
            Nav(sun.transform, "The sun", sun.radius);
            return sun;
        }

        Planet BuildPlanet(string name, CelestialBody sun, float radius, float distance, float minutes, Vector3 direction, PlanetKind kind, int seed)
        {
            CelestialBody body = Body(name, sun, radius, direction, distance, minutes);
            body.holdsFrom = radius * 8f;
            body.holdsUntil = radius * 40f;
            var planet = body.gameObject.AddComponent<Planet>();
            planet.kind = kind;
            planet.seed = seed;
            planet.ball = Ball(body.transform, "Surface", radius, AssetLibrary.Planet(name, false));
            planet.groundMaterial = AssetLibrary.Planet(name, true);
            Nav(body.transform, name, radius);
            planets.Add(planet);
            return planet;
        }

        void BuildAir(Planet planet, float height, Vector3 depth, float dust)
        {
            planet.airHeight = height;
            planet.airDepth = depth;
            planet.airDust = dust;
            planet.air = Ball(planet.transform, "Air", planet.Body.radius + height * AirTop, AssetLibrary.Air(planet.name));
        }

        Renderer Ball(Transform parent, string name, float radius, Material material)
        {
            Transform ball = ShipBuilder.Child(parent, name);
            ball.localScale = Vector3.one * radius;
            Renderer renderer = Render(ball, sphere, material);
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            return renderer;
        }

        void BuildRings(Planet planet)
        {
            Transform rings = ShipBuilder.Child(planet.transform, "Rings");
            // Around the equator: RingTilt is also the tilt of the planet
            rings.localScale = Vector3.one * (planet.Body.radius * 2.4f);
            Render(rings, assets.Store(SpaceMeshes.Ring("Rings", 0.55f, 256)), assets.rings).shadowCastingMode = ShadowCastingMode.Off;
        }

        CelestialBody BuildBlackHole()
        {
            CelestialBody body = Body("Black Hole", null, 0f, Vector3.forward, 0f, 0f);
            body.transform.localRotation = Quaternion.Euler(-24f, 12f, 17f);
            Hole = body.gameObject.AddComponent<BlackHole>();
            body.radius = Hole.horizon;
            body.holdsFrom = body.holdsUntil = 10000000000f; // everywhere
            Nav(body.transform, "Black Hole", Hole.noReturn);

            Ball(body.transform, "Lens", Hole.horizon * LensRadius, assets.blackHole);
            assets.blackHole.SetFloat("_LensRadius", LensRadius);
            Hole.look = assets.blackHole;
            return body;
        }

        /// <summary>The station and the asteroids, close to where the ship starts.</summary>
        CelestialBody BuildSite(Planet planet)
        {
            CelestialBody site = Site("Halcyon", planet.Body, -ToThalassa, planet.Body.radius * 3.2f, 0f);
            site.detailDistance = 80000f;
            site.details = new[] { BuildStation(site.transform), BuildAsteroids(site.transform) };
            return site;
        }

        /// <summary>Their windows are on the far side from the docking port, or on the right.</summary>
        void PlaceDerelicts(CelestialBody start, CelestialBody sun, Planet goliath, CelestialBody hole)
        {
            // The first can be seen from the start and looks at Thalassa.
            Relay = (start, RelayPosition, Quaternion.LookRotation(ToThalassa) * Quaternion.Euler(0f, 0f, -7f));

            // Just above the rings of Goliath, and in the sun for as long as possible. The planet is on its right.
            Vector3 above = RingTilt * Vector3.up, toSun = -goliath.Body.direction;
            if (Vector3.Dot(above, toSun) < 0f) above = -above;
            Vector3 outward = Quaternion.AngleAxis(50f, RingTilt * Vector3.up) * Vector3.ProjectOnPlane(toSun, above).normalized;
            Vector3 place = outward * (goliath.Body.radius * 1.75f) + above * 5000f;
            Refinery = (Site("Kessler", goliath.Body, place, place.magnitude, 0f), Vector3.zero, Quaternion.LookRotation(Vector3.Cross(-outward, above), above));

            // As close to the black hole as a ship can stay, a little above its disc. It keeps its distance from the sun.
            Vector3 axis = hole.transform.localRotation * Vector3.up;
            Vector3 ahead = Quaternion.AngleAxis(75f, axis) * Vector3.ProjectOnPlane(sun.direction, axis).normalized;
            Vector3 direction = (ahead + axis * 0.32f).normalized;
            Observatory = (Site("Vesper", hole, direction, Hole.reach * 1.15f, sun.orbitMinutes), Vector3.zero, Quaternion.LookRotation(-direction, axis));
        }

        /// <summary>A place in space of its own, so that everything there has small and exact coordinates.</summary>
        CelestialBody Site(string name, CelestialBody parent, Vector3 direction, float distance, float minutes)
        {
            CelestialBody site = Body(name, parent, 0f, direction, distance, minutes);
            site.holdsFrom = 150000f;
            site.holdsUntil = 300000f;
            return site;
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
            Renderer view = Ball(null, "Tesseract View", 1000f, assets.tesseract);
            view.gameObject.SetActive(false);
            Tesseract.view = view.gameObject;
        }

        /// <returns>What can be left out when the ship is far away.</returns>
        GameObject BuildAsteroids(Transform site)
        {
            var meshes = new Mesh[6];
            for (int i = 0; i < meshes.Length; i++) meshes[i] = assets.Store(SpaceMeshes.Asteroid($"Asteroid {i + 1}", i + 1));

            Transform field = ShipBuilder.Child(site, "Asteroid Field"), rocks = ShipBuilder.Child(field, "Asteroids");
            field.localPosition = FieldPosition;
            Nav(field, "Asteroid Field", 0f).warpStop = 2200f;

            for (int i = 0; i < 240; i++)
            {
                Vector3 position = Vector3.Scale(SpaceMeshes.RandomDirection(random), new Vector3(950f, 260f, 950f)) *
                                   Mathf.Pow((float)random.NextDouble(), 0.45f);
                // Mostly small rocks with a few giants
                float radius = Mathf.Lerp(4f, 62f, Mathf.Pow((float)random.NextDouble(), 4f));

                Transform rock = ShipBuilder.Child(rocks, "Asteroid");
                rock.localPosition = position;
                rock.localRotation = Quaternion.LookRotation(SpaceMeshes.RandomDirection(random));
                rock.localScale = Vector3.one * radius;
                Render(rock, meshes[random.Next(meshes.Length)], assets.rock);
                Obstacle(rock, radius * 0.9f);
                rock.gameObject.AddComponent<Spin>().degreesPerSecond =
                    SpaceMeshes.RandomDirection(random) * SpaceMeshes.Range(random, 0.5f, 6f);
            }
            return rocks.gameObject;
        }

        /// <returns>What can be left out when the ship is far away.</returns>
        GameObject BuildStation(Transform site)
        {
            const float ringRadius = 70f, tube = 7f;
            Transform station = ShipBuilder.Child(site, "Halcyon Station"), parts = ShipBuilder.Child(station, "Parts");
            station.localPosition = StationPosition;
            station.localRotation = Quaternion.Euler(22f, 35f, 0f);
            Nav(station, "Halcyon Station", 20f).warpStop = 1600f;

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
            Transform body = ShipBuilder.Child(parts, "Body");
            Render(body, assets.Store(mesh.ToMesh("Station")), mesh.Materials);
            body.gameObject.AddComponent<Spin>().degreesPerSecond = new Vector3(0f, 1.5f, 0f);

            // Obstacles stay still; the ring looks the same from every angle as it turns.
            Transform obstacles = ShipBuilder.Child(parts, "Obstacles");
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
            return parts.gameObject;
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

        // ---------------------------------------------------------------- Beacons

        NavPoint Beacon(string label, Transform parent, Vector3 position)
        {
            Transform holder = ShipBuilder.Child(parent, label);
            holder.localPosition = position;
            var mesh = new MeshBuilder();
            mesh.Cylinder(assets.hullDark, Vector3.up * -3f, Vector3.up * 3f, 0.5f, 0.5f, 12);
            mesh.Cylinder(assets.beaconGlow, Vector3.up * -0.8f, Vector3.up * 0.8f, 1.1f, 1.1f, 16);
            mesh.Torus(assets.hullAccent, Vector3.zero, Vector3.up, 2.6f, 0.18f, 32, 8);
            for (int i = 0; i < 3; i++)
                mesh.Cylinder(assets.trim, Vector3.zero, Quaternion.Euler(0f, i * 120f, 0f) * new Vector3(2.6f, 0f, 0f), 0.1f, 0.1f, 8, false);
            Render(holder, assets.Store(mesh.ToMesh(label)), mesh.Materials);
            holder.gameObject.AddComponent<Spin>().degreesPerSecond = new Vector3(0f, 40f, 0f);
            NavPoint nav = Nav(holder, label, 0f);
            beacons.Add(holder.gameObject.AddComponent<Beacon>());
            return nav;
        }

        /// <summary>A beacon on the closest dry and flat ground, with a beam of light to find it by.</summary>
        /// <param name="direction">From the centre of the planet, when the game starts.</param>
        void GroundBeacon(string label, Planet planet, Vector3 direction)
        {
            planet.Body.MoveTo(0.0);
            Vector3d place = FlatPlace(planet, (Vector3)planet.Body.ToGround(direction.normalized));
            var up = (Vector3)place.normalized;
            // As a child of the planet it would shake while that turns, so far away from its centre
            CelestialBody site = Body(label + " Site", planet.Body, 0f, up, (float)place.magnitude + 2.8f, 0f);
            site.onGround = true;
            NavPoint nav = Beacon(label, site.transform, Vector3.zero);
            nav.transform.localRotation = Quaternion.FromToRotation(Vector3.up, up);
            nav.warpHeight = 3600f;
            nav.warpStop = 3900f;

            var beam = new MeshBuilder();
            beam.Cylinder(assets.beaconBeam, Vector3.up * 3f, Vector3.up * 503f, 0.6f, 0.6f, 16, false);
            Render(ShipBuilder.Child(nav.transform, "Beam"), assets.Store(beam.ToMesh(label + " Beam")), beam.Materials).shadowCastingMode = ShadowCastingMode.Off;
        }

        static Vector3d FlatPlace(Planet planet, Vector3 direction)
        {
            Quaternion level = Quaternion.LookRotation(Vector3.Cross(direction, Vector3.up), direction);
            for (int i = 0; i < 20000; i++)
            {
                float angle = i * 2.39996f, distance = 150f * Mathf.Sqrt(i);
                Vector3 aside = level * new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * distance;
                Vector3d place = ((Vector3d)direction * planet.Body.radius + aside).normalized;
                float lowest = float.MaxValue, highest = float.MinValue;
                for (int j = 0; j < 9; j++)
                {
                    Vector3 near = level * (Quaternion.Euler(0f, j * 45f, 0f) * new Vector3(0f, 0f, j == 8 ? 0f : 30f));
                    float height = planet.Shape.Height((place * planet.Body.radius + near).normalized, 1.0);
                    lowest = Mathf.Min(lowest, height);
                    highest = Mathf.Max(highest, height);
                }
                if (highest - lowest > 3f || planet.Shape.HasSea && lowest < 8f) continue;
                return place * planet.Surface(place, out _);
            }
            throw new System.InvalidOperationException($"No flat ground on {planet.name}");
        }

        /// <summary>Where the sun will be highest after the planet has turned about this far (degrees).</summary>
        static Vector3 MorningSide(Planet planet, float degrees) =>
            Quaternion.AngleAxis(-degrees, planet.Body.pole) * -planet.Body.direction;

        // ---------------------------------------------------------------- Helpers

        static Renderer Render(Transform target, Mesh mesh, params Material[] materials)
        {
            target.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = target.gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterials = materials;
            return renderer;
        }

        static void Obstacle(Transform target, float radius) =>
            target.gameObject.AddComponent<SpaceObstacle>().radius = radius;

        static NavPoint Nav(Transform target, string label, float surfaceRadius)
        {
            var nav = target.gameObject.AddComponent<NavPoint>();
            nav.label = label;
            nav.surfaceRadius = surfaceRadius;
            return nav;
        }
    }
}

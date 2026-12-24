using UnityEngine;
using UnityEngine.Rendering;

namespace SpaceGame.EditorTools
{
    /// <summary>What there is in the rooms of a station.</summary>
    public sealed partial class DerelictBuilder
    {
        // ---------------------------------------------------------------- Light

        /// <summary>On the ceiling. Dark until the power is back. Higher rooms have stronger ones.</summary>
        void Lamp(Room room, float x, float z, bool faulty = false, bool turned = false)
        {
            Transform holder = ShipBuilder.Child(inside, faulty ? "Faulty Lamp" : "Lamp");
            holder.localPosition = new Vector3(x, room.height, z);
            if (turned) holder.localRotation = Quaternion.Euler(0f, 90f, 0f);
            var strip = new MeshBuilder();
            strip.Box(assets.stationLight, new Vector3(0f, -0.075f, 0f), new Vector3(1.1f, 0.03f, 0.14f), 0.008f);
            fixtures.Transform = Matrix4x4.TRS(holder.localPosition, holder.localRotation, Vector3.one);
            fixtures.Box(style.dark, new Vector3(0f, -0.03f, 0f), new Vector3(1.3f, 0.07f, 0.28f), 0.02f);
            fixtures.Transform = Matrix4x4.identity;

            var lamp = holder.gameObject.AddComponent<StationLight>();
            lamp.strip = NoShadow(ship.MeshObject(holder, "Strip", strip));
            float reach = room.height * 1.2f + Mathf.Max(room.Size.x, room.Size.z) * 0.6f, brightness = Mathf.Min(20f, 0.42f * room.height * room.height);
            lamp.lamp = ShipBuilder.PointLight(holder, "Light", new Vector3(0f, -0.5f, 0f), new Color(0.90f, 0.95f, 1f), brightness, reach);
            lamp.faulty = faulty;
            lights.Add(lamp);
        }

        /// <summary>A screen that comes on with the power.</summary>
        void Screen(Vector3 position, Quaternion rotation, Vector2 size, Color color, bool faulty = false)
        {
            Transform holder = ShipBuilder.Child(inside, "Screen");
            holder.localPosition = position;
            holder.localRotation = rotation;
            var mesh = new MeshBuilder();
            mesh.Box(assets.stationLight, new Vector3(0f, 0f, 0.012f), new Vector3(size.x, size.y, 0.008f), 0f);
            fixtures.Transform = Matrix4x4.TRS(position, rotation, Vector3.one);
            fixtures.Box(assets.console, new Vector3(0f, 0f, -0.02f), new Vector3(size.x + 0.08f, size.y + 0.08f, 0.06f), 0.015f);
            for (int i = 0; i < 5; i++)
                fixtures.Box(assets.deadScreen, new Vector3(size.x * (Range(-0.3f, 0.1f) + 0.05f), size.y * (0.36f - i * 0.17f), 0.018f), new Vector3(size.x * Range(0.2f, 0.7f), size.y * 0.05f, 0.004f), 0f);
            fixtures.Transform = Matrix4x4.identity;

            var lamp = holder.gameObject.AddComponent<StationLight>();
            lamp.strip = NoShadow(ship.MeshObject(holder, "Glass", mesh));
            lamp.glow = color * 0.55f;
            lamp.faulty = faulty;
            lamp.lamp = ShipBuilder.PointLight(holder, "Light", new Vector3(0f, 0f, 0.4f), color, 0.35f, 2.6f);
            lights.Add(lamp);
        }

        /// <summary>Runs on its own battery, until the power is back.</summary>
        void EmergencyLamp(Wall wall, float place, float y = 2f)
        {
            Vector3 position = wall.At(wall.U(place), y);
            fixtures.Transform = Matrix4x4.TRS(position, wall.turn, Vector3.one);
            fixtures.Box(style.dark, new Vector3(0f, 0f, 0.03f), new Vector3(0.34f, 0.14f, 0.06f), 0.02f);
            fixtures.Transform = Matrix4x4.identity;
            Transform holder = ShipBuilder.Child(emergency, "Emergency Lamp");
            holder.localPosition = position;
            holder.localRotation = wall.turn;
            var mesh = new MeshBuilder();
            mesh.Box(assets.emergencyGlow, new Vector3(0f, 0f, 0.07f), new Vector3(0.24f, 0.07f, 0.03f), 0.01f);
            NoShadow(ship.MeshObject(holder, "Glow", mesh));
            ShipBuilder.PointLight(holder, "Light", new Vector3(0f, 0f, 0.35f), new Color(1f, 0.16f, 0.09f), 0.55f, 5f);
        }

        static Renderer NoShadow(Renderer renderer)
        {
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            return renderer;
        }

        // ---------------------------------------------------------------- Furniture

        Fitting Find(string id) => System.Array.Find(ship.Structure.kit.fittings, fitting => fitting.id == id);

        /// <summary>The same furniture as in the ship, but old, and bolted to the floor.</summary>
        void Furnish(string id, Vector3 position, float turn)
        {
            Fitting original = Find(id);
            Transform item = Copy(original, inside);
            item.localPosition = position;
            item.localRotation = Quaternion.Euler(0f, turn, 0f);
            foreach (Bounds bounds in original.boxes)
            {
                var box = item.gameObject.AddComponent<BoxCollider>();
                box.center = bounds.center;
                box.size = bounds.size;
            }
        }

        void Furnish(string id, Wall wall, float place) =>
            Furnish(id, wall.At(wall.U(place), 0f, 0.09f - Find(id).Extent.min.z), wall.turn.eulerAngles.y);

        Transform Copy(Fitting original, Transform parent)
        {
            Transform item = ShipBuilder.Child(parent, original.label), model = original.transform.Find("Model");
            item.gameObject.AddComponent<MeshFilter>().sharedMesh = model.GetComponent<MeshFilter>().sharedMesh;
            item.gameObject.AddComponent<MeshRenderer>().sharedMaterials = Worn(model.GetComponent<MeshRenderer>().sharedMaterials);
            return item;
        }

        // ---------------------------------------------------------------- Floating around

        /// <summary>Furniture that has come loose.</summary>
        void LooseFurniture(Room room, string id, Vector3 position)
        {
            Fitting original = Find(id);
            Transform item = Copy(original, inside);
            LooseThing loose = Loose(room, item, position, 0.45f, 0f);
            // Upright enough to land on its feet
            item.localRotation = Quaternion.Euler(Range(-50f, 50f), Range(0f, 360f), Range(-50f, 50f));
            loose.spin = SpaceMeshes.RandomDirection(random) * 1.5f;
            var box = item.gameObject.AddComponent<BoxCollider>();
            box.center = original.Extent.center;
            box.size = original.Extent.size;
            box.enabled = false;
            loose.solid = box;
        }

        LooseThing Loose(Room room, Transform item, Vector3 position, float radius, float lying)
        {
            item.localPosition = position;
            item.localRotation = Quaternion.LookRotation(SpaceMeshes.RandomDirection(random));
            var loose = item.gameObject.AddComponent<LooseThing>();
            loose.station = station;
            loose.player = player;
            loose.room = new Bounds(room.Center, room.Size - new Vector3(0.2f, 0.2f, 0.2f));
            loose.radius = radius;
            loose.lying = lying;
            loose.velocity = SpaceMeshes.RandomDirection(random) * Range(0.01f, 0.05f);
            loose.spin = SpaceMeshes.RandomDirection(random) * Range(3f, 14f);
            return loose;
        }

        Mesh[] litter;
        Material[][] litterMaterials;
        static readonly float[] LitterSize = { 0.06f, 0.13f, 0.06f, 0.14f, 0.15f, 0.24f };
        static readonly float[] LitterLying = { 0.052f, 0.018f, 0.06f, 0.012f, 0.004f, 0.02f };

        /// <summary>Mugs, books, cans, tools, paper and pieces of the walls.</summary>
        void Litter(Room room, int count)
        {
            MakeLitter();
            for (int i = 0; i < count; i++)
            {
                int kind = random.Next(litter.Length);
                Transform item = ShipBuilder.Child(inside, litter[kind].name);
                item.gameObject.AddComponent<MeshFilter>().sharedMesh = litter[kind];
                item.gameObject.AddComponent<MeshRenderer>().sharedMaterials = Worn(litterMaterials[kind]);
                Vector3 reach = room.Size * 0.5f - Vector3.one * 0.5f;
                var place = room.Center + new Vector3(Range(-reach.x, reach.x), Range(-reach.y, reach.y), Range(-reach.z, reach.z));
                Loose(room, item, place, LitterSize[kind], LitterLying[kind]);
            }
        }

        void MakeLitter()
        {
            if (litter != null) return;
            MeshBuilder mug = new MeshBuilder(), book = new MeshBuilder(), can = new MeshBuilder(), wrench = new MeshBuilder(), paper = new MeshBuilder(), panel = new MeshBuilder();
            mug.Cylinder(assets.accent, Vector3.down * 0.05f, Vector3.up * 0.05f, 0.036f, 0.04f, 16, false);
            mug.Cylinder(assets.wall, Vector3.up * 0.05f, Vector3.down * 0.04f, 0.036f, 0.032f, 16, false);
            mug.Disc(assets.accent, Vector3.down * 0.05f, Vector3.down, 0.036f);
            mug.Disc(assets.wallDark, Vector3.down * 0.02f, Vector3.up, 0.034f);
            mug.Torus(assets.accent, new Vector3(0.045f, 0f, 0f), Vector3.forward, 0.024f, 0.006f, 14, 6);
            book.Box(assets.fabric, new Vector3(0f, 0.015f, 0f), new Vector3(0.15f, 0.005f, 0.21f), 0.001f);
            book.Box(assets.fabric, new Vector3(0f, -0.015f, 0f), new Vector3(0.15f, 0.005f, 0.21f), 0.001f);
            book.Box(assets.fabric, new Vector3(-0.074f, 0f, 0f), new Vector3(0.005f, 0.034f, 0.21f), 0.001f);
            book.Box(assets.wall, new Vector3(0.002f, 0f, 0f), new Vector3(0.142f, 0.026f, 0.2f), 0f);
            can.Cylinder(assets.trim, Vector3.down * 0.06f, Vector3.up * 0.06f, 0.033f, 0.033f, 16);
            can.Cylinder(assets.accent, Vector3.down * 0.04f, Vector3.up * 0.04f, 0.0335f, 0.0335f, 16, false);
            wrench.Box(assets.trim, Vector3.zero, new Vector3(0.022f, 0.01f, 0.2f), 0.003f);
            foreach (float x in new[] { -0.018f, 0.018f }) wrench.Box(assets.trim, new Vector3(x, 0f, 0.115f), new Vector3(0.014f, 0.014f, 0.045f), 0.003f);
            wrench.Torus(assets.trim, new Vector3(0f, 0f, -0.115f), Vector3.up, 0.018f, 0.007f, 14, 6);
            paper.Box(assets.wall, Vector3.zero, new Vector3(0.2f, 0.002f, 0.28f), 0f);
            panel.Box(assets.wallDark, Vector3.zero, new Vector3(0.42f, 0.02f, 0.3f), 0.006f);
            panel.Box(assets.trim, new Vector3(0f, -0.014f, 0f), new Vector3(0.36f, 0.012f, 0.04f), 0.002f);

            MeshBuilder[] all = { mug, book, can, wrench, paper, panel };
            string[] names = { "Mug", "Book", "Can", "Wrench", "Paper", "Loose Panel" };
            litter = new Mesh[all.Length];
            litterMaterials = new Material[all.Length][];
            for (int i = 0; i < all.Length; i++)
            {
                litter[i] = assets.Store(all[i].ToMesh(names[i]));
                litterMaterials[i] = all[i].Materials;
            }
        }

        // ---------------------------------------------------------------- Damage

        /// <summary>A panel is missing, and what was behind it hangs out.</summary>
        void OpenPanel(Wall wall, float place, float y, float width, float height)
        {
            fixtures.Transform = wall.Frame * Matrix4x4.Translate(new Vector3(wall.U(place), y, 0f));
            fixtures.Box(assets.deadScreen, Vector3.zero, new Vector3(width, height, 0.012f), 0f);
            foreach (float x in new[] { -0.5f, 0.5f }) fixtures.Box(assets.trim, new Vector3(x * width, 0f, 0.01f), new Vector3(0.03f, height + 0.03f, 0.03f), 0.005f);
            foreach (float v in new[] { -0.5f, 0.5f }) fixtures.Box(assets.trim, new Vector3(0f, v * height, 0.01f), new Vector3(width, 0.03f, 0.03f), 0.005f);
            Material[] colors = { style.accent, assets.console, assets.hullAccent, assets.console, assets.trim };
            int count = 5 + random.Next(3);
            for (int i = 0; i < count; i++)
            {
                Vector3 from = new Vector3(Range(-0.42f, 0.42f) * width, Range(-0.4f, 0.4f) * height, 0f), way = new Vector3(Range(-0.5f, 0.5f), Range(-0.6f, 0.5f), 1f).normalized;
                Vector3 bend = new Vector3(Range(-1f, 1f), Range(-1f, 1f), -0.3f);
                float step = Range(0.05f, 0.09f);
                for (int j = 0; j < 7; j++)
                {
                    Vector3 to = from + way * step;
                    fixtures.Cylinder(colors[i % colors.Length], from, to, 0.012f, 0.012f, 7, j == 6);
                    from = to;
                    way = (way + bend * 0.32f).normalized;
                    if (from.z < 0.03f) break;
                }
            }
            fixtures.Transform = Matrix4x4.identity;
        }

        // ---------------------------------------------------------------- To use

        /// <summary>In the middle of a room, with its controls towards <paramref name="turn"/> + 180 degrees.</summary>
        void PlaceGenerator(Vector3 position, float turn, int cellsNeeded)
        {
            Transform root = ShipBuilder.Child(inside, "Generator");
            root.localPosition = position;
            root.localRotation = Quaternion.Euler(0f, turn, 0f);

            var mesh = new MeshBuilder();
            mesh.Cylinder(style.dark, Vector3.zero, Vector3.up * 0.3f, 1.05f, 0.98f, 12);
            mesh.Cylinder(assets.trim, Vector3.up * 0.3f, Vector3.up * 0.38f, 0.82f, 0.78f, 32);
            mesh.Cylinder(style.dark, Vector3.up * 2.05f, Vector3.up * 2.3f, 0.92f, 0.8f, 12);
            mesh.Cylinder(assets.trim, Vector3.up * 1.97f, Vector3.up * 2.05f, 0.78f, 0.82f, 32);
            mesh.Cylinder(assets.console, Vector3.up * 0.3f, Vector3.up * 2.1f, 0.2f, 0.2f, 20, false);
            for (int i = 0; i < 6; i++)
            {
                Vector3 aside = Quaternion.Euler(0f, 30f + i * 60f, 0f) * Vector3.forward * 0.88f;
                mesh.Box(style.accent, aside + Vector3.up * 1.17f, new Vector3(0.1f, 1.76f, 0.1f), Quaternion.Euler(0f, 30f + i * 60f, 0f), 0.02f);
            }
            foreach (float y in new[] { 0.75f, 1.6f }) mesh.Torus(assets.trim, Vector3.up * y, Vector3.up, 0.88f, 0.025f, 36, 8);

            // The console, with a place for three cells
            mesh.Box(style.dark, new Vector3(0f, 0.5f, -1.12f), new Vector3(1.1f, 1f, 0.42f), 0.03f);
            mesh.Box(assets.console, new Vector3(0f, 1.06f, -1.16f), new Vector3(1.14f, 0.06f, 0.5f), Quaternion.Euler(-14f, 0f, 0f), 0.02f);
            mesh.Box(style.accent, new Vector3(0f, 0.93f, -1.335f), new Vector3(1f, 0.03f, 0.02f), 0.006f);
            for (int i = 0; i < 3; i++) mesh.Box(assets.deadScreen, new Vector3((i - 1) * 0.32f, 0.52f, -1.332f), new Vector3(0.2f, 0.6f, 0.02f), 0f);
            Renderer body = ship.MeshObject(root, "Body", mesh);
            ShipBuilder.MeshSolid(root, body);

            var generator = root.gameObject.AddComponent<Generator>();
            station.generator = generator;
            station.cellsNeeded = cellsNeeded;
            generator.station = station;
            generator.spacewalk = spacewalk;
            generator.cameraRig = cameraRig;
            generator.hud = hud;
            generator.startSound = ShipBuilder.Sound(root, "Audio/power_up.wav", 0.8f, 0f);
            generator.standPoint = ShipBuilder.Child(root, "Stand Point");
            generator.standPoint.localPosition = new Vector3(0f, 0.03f, -2.05f);
            generator.cells = new GameObject[3];
            for (int i = 0; i < 3; i++)
            {
                Transform cell = ShipBuilder.Child(root, "Cell");
                cell.localPosition = new Vector3((i - 1) * 0.32f, 0.52f, -1.34f);
                generator.cells[i] = cell.gameObject;
                DrawCell(cell);
            }

            var core = new MeshBuilder();
            core.Cylinder(assets.reactor, Vector3.up * 0.4f, Vector3.up * 1.95f, 0.24f, 0.24f, 24, false);
            generator.core = NoShadow(ship.MeshObject(root, "Core", core));
            generator.glow = ShipBuilder.PointLight(root, "Glow", new Vector3(0f, 1.2f, -1.7f), new Color(0.3f, 0.85f, 1f), 1.3f, 5f);
            var rotor = new MeshBuilder();
            for (int i = 0; i < 8; i++)
            {
                Quaternion around = Quaternion.Euler(0f, i * 45f, 0f);
                rotor.Box(i % 4 == 0 ? style.accent : assets.trim, around * new Vector3(0f, 1.17f, 0.52f), new Vector3(0.05f, 1.35f, 0.34f), around * Quaternion.Euler(0f, 25f, 0f), 0.01f);
            }
            generator.rotor = ShipBuilder.Child(root, "Rotor");
            ship.MeshObject(generator.rotor, null, rotor);
        }

        Mesh cellMesh;
        Material[] cellMaterials;

        void DrawCell(Transform parent)
        {
            if (cellMesh == null)
            {
                var mesh = new MeshBuilder();
                mesh.Cylinder(assets.console, Vector3.down * 0.24f, Vector3.down * 0.13f, 0.085f, 0.095f, 20);
                mesh.Cylinder(assets.console, Vector3.up * 0.13f, Vector3.up * 0.24f, 0.095f, 0.085f, 20);
                mesh.Cylinder(assets.cellGlow, Vector3.down * 0.13f, Vector3.up * 0.13f, 0.075f, 0.075f, 20, false);
                for (int i = 0; i < 3; i++)
                {
                    Vector3 aside = Quaternion.Euler(0f, i * 120f, 0f) * Vector3.forward * 0.088f;
                    mesh.Cylinder(assets.trim, aside + Vector3.down * 0.15f, aside + Vector3.up * 0.15f, 0.012f, 0.012f, 8, false);
                }
                mesh.Torus(assets.trim, Vector3.up * 0.25f, Vector3.right, 0.045f, 0.01f, 16, 6);
                cellMesh = assets.Store(mesh.ToMesh("Power Cell"));
                cellMaterials = mesh.Materials;
            }
            parent.gameObject.AddComponent<MeshFilter>().sharedMesh = cellMesh;
            parent.gameObject.AddComponent<MeshRenderer>().sharedMaterials = cellMaterials;
        }

        void PlaceCell(Vector3 position)
        {
            Transform cell = ShipBuilder.Child(inside, "Power Cell");
            cell.localPosition = position;
            cell.localRotation = Quaternion.Euler(20f, Range(0f, 360f), 35f);
            DrawCell(cell);
            ShipBuilder.PointLight(cell, "Light", Vector3.zero, new Color(1f, 0.66f, 0.2f), 0.45f, 3.5f);
            var ball = cell.gameObject.AddComponent<SphereCollider>();
            ball.radius = 0.27f; // easy to aim at
            var item = cell.gameObject.AddComponent<PowerCell>();
            item.station = station;
            item.hud = hud;
            item.sound = ShipBuilder.Sound(inside, "Audio/recover.wav", 0.4f, 0f);
        }

        /// <summary>A tablet in a clip on the wall.</summary>
        void Log(Wall wall, float place, string title, string text, float y = 1.5f) =>
            Log(wall.At(wall.U(place), y, 0.06f), wall.turn * Quaternion.Euler(-12f, 0f, 0f), title, text);

        /// <param name="rotation">Z points to the reader.</param>
        void Log(Vector3 position, Quaternion rotation, string title, string text)
        {
            Transform holder = ShipBuilder.Child(inside, "Log");
            holder.localPosition = position;
            holder.localRotation = rotation;
            var mesh = new MeshBuilder();
            mesh.Box(assets.console, Vector3.zero, new Vector3(0.3f, 0.21f, 0.025f), 0.01f);
            mesh.Box(assets.logGlow, new Vector3(0f, 0f, 0.0135f), new Vector3(0.265f, 0.175f, 0.002f), 0f);
            for (int i = 0; i < 6; i++)
                mesh.Box(assets.console, new Vector3((i == 0 ? -0.05f : i == 5 ? -0.03f : 0f) - 0.005f, 0.066f - i * 0.025f, 0.0155f), new Vector3(i == 0 ? 0.14f : i == 5 ? 0.17f : 0.23f, i == 0 ? 0.013f : 0.007f, 0.001f), 0f);
            mesh.Box(assets.trim, new Vector3(0f, -0.105f, -0.02f), new Vector3(0.1f, 0.04f, 0.07f), 0.01f);
            ship.MeshObject(holder, "Tablet", mesh);
            ShipBuilder.PointLight(holder, "Light", new Vector3(0f, 0f, 0.2f), new Color(0.35f, 0.85f, 1f), 0.25f, 1.6f);
            var box = holder.gameObject.AddComponent<BoxCollider>();
            box.size = new Vector3(0.4f, 0.32f, 0.08f);
            var log = holder.gameObject.AddComponent<DataLog>();
            log.hud = hud;
            log.title = title;
            log.text = text;
            log.sound = ShipBuilder.Sound(holder, "Audio/click.wav", 0.5f, 0f);
        }

        void PlaceOxygen(Wall wall, float place)
        {
            Transform holder = ShipBuilder.Child(inside, "Oxygen Bottle");
            holder.localPosition = wall.At(wall.U(place), 1.25f);
            holder.localRotation = wall.turn;
            var mesh = new MeshBuilder();
            mesh.Box(style.dark, new Vector3(0f, 0f, 0.03f), new Vector3(0.5f, 0.95f, 0.06f), 0.02f);
            foreach (float x in new[] { -0.11f, 0.11f })
            {
                mesh.Cylinder(assets.wall, new Vector3(x, -0.36f, 0.16f), new Vector3(x, 0.2f, 0.16f), 0.09f, 0.09f, 20);
                mesh.Cylinder(assets.wall, new Vector3(x, 0.2f, 0.16f), new Vector3(x, 0.28f, 0.16f), 0.09f, 0.035f, 20);
                mesh.Cylinder(assets.trim, new Vector3(x, 0.28f, 0.16f), new Vector3(x, 0.36f, 0.16f), 0.025f, 0.025f, 10);
                mesh.Cylinder(assets.fabric, new Vector3(x, -0.05f, 0.16f), new Vector3(x, 0.05f, 0.16f), 0.092f, 0.092f, 20, false);
            }
            foreach (float y in new[] { -0.25f, 0.12f }) mesh.Box(assets.trim, new Vector3(0f, y, 0.15f), new Vector3(0.44f, 0.03f, 0.2f), 0.01f);
            ship.MeshObject(holder, "Bottles", mesh);
            var box = holder.gameObject.AddComponent<BoxCollider>();
            box.center = new Vector3(0f, 0f, 0.14f);
            box.size = new Vector3(0.55f, 1f, 0.28f);

            var bottle = holder.gameObject.AddComponent<OxygenBottle>();
            bottle.spacewalk = spacewalk;
            bottle.hud = hud;
            bottle.sound = ShipBuilder.Sound(holder, "Audio/airlock.wav", 0.4f, 0f);
            Transform lamp = ShipBuilder.Child(holder, "Lamp");
            var glow = new MeshBuilder();
            glow.Box(assets.tetherGlow, new Vector3(0f, 0.42f, 0.07f), new Vector3(0.2f, 0.035f, 0.03f), 0.008f);
            NoShadow(ship.MeshObject(lamp, "Glow", glow));
            ShipBuilder.PointLight(lamp, "Light", new Vector3(0f, 0.42f, 0.3f), new Color(0.3f, 1f, 0.5f), 0.35f, 2.4f);
            bottle.lamp = lamp.gameObject;
        }

        /// <summary>On a stand of its own, under a light.</summary>
        void PlaceSalvage(Vector3 position, float turn, Upgrade upgrade)
        {
            Transform root = ShipBuilder.Child(inside, "Salvage");
            root.localPosition = position;
            root.localRotation = Quaternion.Euler(0f, turn, 0f);
            var stand = new MeshBuilder();
            stand.Box(style.dark, new Vector3(0f, 0.38f, 0f), new Vector3(0.8f, 0.76f, 0.6f), 0.03f);
            stand.Box(assets.trim, new Vector3(0f, 0.79f, 0f), new Vector3(0.9f, 0.06f, 0.7f), 0.015f);
            stand.Box(style.accent, new Vector3(0f, 0.7f, 0.31f), new Vector3(0.7f, 0.05f, 0.02f), 0.006f);
            ship.MeshObject(root, "Stand", stand);
            ShipBuilder.Solid(root, "Stand Collision", new Vector3(0f, 0.41f, 0f), new Vector3(0.9f, 0.82f, 0.7f));

            var mesh = new MeshBuilder { Transform = Matrix4x4.Translate(new Vector3(0f, 0.82f, 0f)) };
            switch (upgrade)
            {
                case Upgrade.OxygenTank:
                    foreach (float x in new[] { -0.17f, 0.17f })
                    {
                        mesh.Cylinder(assets.wall, new Vector3(x, 0.04f, 0f), new Vector3(x, 0.62f, 0f), 0.15f, 0.15f, 28);
                        mesh.Cylinder(assets.wall, new Vector3(x, 0.62f, 0f), new Vector3(x, 0.74f, 0f), 0.15f, 0.05f, 28);
                        mesh.Cylinder(assets.trim, new Vector3(x, 0.74f, 0f), new Vector3(x, 0.82f, 0f), 0.035f, 0.035f, 12);
                        foreach (float y in new[] { 0.16f, 0.5f }) mesh.Cylinder(assets.tetherGlow, new Vector3(x, y, 0f), new Vector3(x, y + 0.025f, 0f), 0.153f, 0.153f, 28, false);
                    }
                    mesh.Cylinder(assets.trim, new Vector3(-0.17f, 0.8f, 0f), new Vector3(0.17f, 0.8f, 0f), 0.02f, 0.02f, 10);
                    break;
                case Upgrade.LongTether:
                    mesh.Cylinder(assets.tetherLine, new Vector3(-0.2f, 0.3f, 0f), new Vector3(0.2f, 0.3f, 0f), 0.2f, 0.2f, 32, false);
                    for (int i = 0; i < 11; i++) mesh.Torus(assets.tetherLine, new Vector3(-0.18f + i * 0.036f, 0.3f, 0f), Vector3.right, 0.205f, 0.017f, 32, 6);
                    foreach (float x in new[] { -0.24f, 0.24f }) mesh.Cylinder(assets.hullAccent, new Vector3(x - 0.02f, 0.3f, 0f), new Vector3(x + 0.02f, 0.3f, 0f), 0.29f, 0.29f, 32);
                    foreach (float x in new[] { -0.3f, 0.3f }) mesh.Box(assets.trim, new Vector3(x, 0.16f, 0f), new Vector3(0.04f, 0.34f, 0.16f), 0.01f);
                    mesh.Cylinder(assets.trim, new Vector3(-0.36f, 0.3f, 0f), new Vector3(0.36f, 0.3f, 0f), 0.03f, 0.03f, 12);
                    break;
                default:
                    mesh.Box(assets.console, new Vector3(0f, 0.17f, 0f), new Vector3(0.62f, 0.32f, 0.4f), 0.03f);
                    for (int i = 0; i < 5; i++) mesh.Box(assets.tetherGlow, new Vector3(-0.2f + i * 0.1f, 0.17f, 0.202f), new Vector3(0.05f, 0.18f, 0.01f), 0f);
                    mesh.Box(assets.accent, new Vector3(0f, 0.34f, 0f), new Vector3(0.5f, 0.03f, 0.3f), 0.01f);
                    mesh.Torus(assets.trim, new Vector3(0f, 0.36f, 0f), Vector3.forward, 0.12f, 0.015f, 24, 8);
                    break;
            }
            Transform model = ShipBuilder.Child(root, "Model");
            ship.MeshObject(model, null, mesh);
            var box = model.gameObject.AddComponent<BoxCollider>();
            box.center = new Vector3(0f, 1.2f, 0f);
            box.size = new Vector3(0.75f, 0.85f, 0.55f);
            ShipBuilder.PointLight(model, "Light", new Vector3(0f, 1.9f, 0.4f), new Color(0.75f, 1f, 0.8f), 0.7f, 3f);

            var salvage = root.gameObject.AddComponent<Salvage>();
            salvage.station = station;
            salvage.upgrade = upgrade;
            salvage.spacewalk = spacewalk;
            salvage.drone = ship.Drone;
            salvage.hud = hud;
            salvage.sound = ShipBuilder.Sound(root, "Audio/recover.wav", 0.6f, 0f);
            salvage.model = model.gameObject;
        }
    }
}

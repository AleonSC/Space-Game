using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace SpaceGame.EditorTools
{
    /// <summary>
    /// The furniture to choose from in build mode. Items face +Z. "fabric" and "accent" are the materials that change
    /// with the chosen colour, so every item uses at least one of them.
    /// </summary>
    public sealed partial class ShipBuilder
    {
        Transform furnitureRoot;
        List<Fitting> furniture;
        string category;

        Fitting[] BuildFurniture(Transform kit)
        {
            furnitureRoot = Child(kit, "Furniture");
            furniture = new List<Fitting>();
            category = "Beds";
            Bunks();
            Bed();
            MedicalBed();
            Model("sleepingpod", "Sleeping pod", Space(1.14f, 0.69f, 2.2f), Space(-0.55f, 0.55f, 0.69f, 1.34f, -1.1f, -0.14f));
            category = "Seats";
            Sofa();
            Armchair();
            Chair();
            Stool();
            Model("beanbag", "Bean bag");
            Model("officechair", "Office chair");
            Model("barstool", "Bar stool");
            Model("rockingchair", "Rocking chair");
            Model("cornersofa", "Corner sofa", Space(-1.51f, 1.51f, 0f, 0.53f, -0.94f, 0.02f), Space(-1.51f, -0.37f, 0f, 0.53f, 0.02f, 0.94f), Space(-1.51f, 1.51f, 0.53f, 0.92f, -0.94f, -0.46f),
                Space(-1.51f, -1.29f, 0.53f, 0.72f, -0.46f, 0.94f), Space(1.29f, 1.51f, 0.53f, 0.72f, -0.46f, 0.02f));
            Model("dinerbooth", "Diner booth", Space(-1.04f, -0.47f, 0f, 0.47f, -0.6f, 0.6f), Space(-1.04f, -0.88f, 0.47f, 1.22f, -0.6f, 0.6f),
                Space(0.47f, 1.04f, 0f, 0.47f, -0.6f, 0.6f), Space(0.88f, 1.04f, 0.47f, 1.22f, -0.6f, 0.6f), Space(0.72f, 0.77f, 1.14f));
            Model("cinemaseats", "Cinema seats");
            Model("sunlounger", "Sun lounger");
            Model("throne", "Throne");
            Model("operatingchair", "Operating chair");
            category = "Tables";
            Dinette();
            Table();
            Desk();
            HoloTable();
            Model("roundtable", "Round table");
            Model("coffeetable", "Coffee table");
            Nightstand();
            Model("dressingtable", "Dressing table", Space(-0.6f, 0.6f, 0f, 0.77f, -0.53f, -0.03f), Space(-0.37f, 0.37f, 0.77f, 1.64f, -0.5f, -0.45f), Space(-0.21f, 0.21f, 0f, 0.48f, 0.11f, 0.53f));
            Model("receptiondesk", "Reception desk", Space(-1.3f, 1.3f, 0f, 0.76f, -0.42f, 0.23f), Space(-1.35f, 1.35f, 0f, 1.08f, 0.07f, 0.42f), Space(0.25f, 0.85f, 0.76f, 1.29f, 0f, 0.07f),
                Space(-1.3f, -1.2f, 0.76f, 1.04f, -0.42f, 0.07f), Space(1.2f, 1.3f, 0.76f, 1.04f, -0.42f, 0.07f));
            category = "Kitchen";
            Galley();
            Counter();
            Fridge();
            Model("stove", "Stove", Space(0.72f, 0.94f, 0.68f), Space(-0.35f, 0.35f, 0.94f, 1.13f, -0.34f, -0.28f));
            Model("kitchensink", "Kitchen sink", Space(1.8f, 0.92f, 0.66f), Space(0.38f, 0.42f, 0.92f, 1.18f, -0.25f, -0.05f));
            Model("kitchenisland", "Kitchen island");
            HomeBar();
            Model("drinksfridge", "Drinks fridge");
            VendingMachine();
            Model("watercooler", "Water cooler");
            SmallModel("coffeemachine", "Coffee machine");
            category = "Food";
            SmallModel("coffee", "Coffee");
            SmallModel("breakfast", "Breakfast");
            SmallModel("bread", "Bread and cheese");
            SmallModel("fruitbowl", "Fruit bowl");
            SmallModel("noodles", "Noodles");
            SmallModel("pizza", "Pizza");
            SmallModel("burger", "Burger and fries");
            SmallModel("roast", "Roast dinner");
            SmallModel("wine", "Wine");
            SmallModel("beer", "Beer");
            SmallModel("popcorn", "Popcorn");
            SmallModel("doughnuts", "Doughnuts");
            BirthdayCake();
            category = "Bathroom";
            Model("toilet", "Toilet");
            Model("bathroomsink", "Bathroom sink");
            Model("bathtub", "Bathtub");
            HotTub();
            Model("washingmachine", "Washing machine");
            Model("standingmirror", "Mirror");
            category = "Storage";
            Locker();
            Shelves();
            Crate();
            Barrel();
            Model("supplycrate", "Supply crate");
            Model("suitlocker", "Spacesuit locker");
            Model("bookshelf", "Bookshelf");
            Model("wardrobe", "Wardrobe");
            Model("drawers", "Drawers");
            Model("filingcabinet", "Filing cabinet");
            Model("coatrack", "Coat rack");
            Model("safe", "Safe");
            Model("treasurechest", "Treasure chest");
            category = "Work";
            Workstation();
            Monitor();
            Servers();
            Treadmill();
            ControlConsole();
            SmallModel("computer", "Computer");
            SmallModel("laptop", "Laptop");
            SmallModel("telephone", "Telephone");
            Model("whiteboard", "Whiteboard");
            Model("copier", "Copier");
            Model("heartmonitor", "Heart monitor");
            SmallModel("firstaidkit", "First aid kit");
            SmallModel("toolbox", "Toolbox");
            category = "Leisure";
            ArcadeCabinet();
            Model("telescope", "Telescope");
            Model("guitar", "Guitar");
            SmallModel("recordplayer", "Record player");
            SmallModel("chess", "Chess board");
            Model("pooltable", "Pool table", Space(-1.12f, 1.37f, 0f, 0.89f, -0.7f, 0.7f), Space(-1.37f, -1.12f, 0.86f, 1.01f, 0.03f, 0.13f));
            Model("tv", "Television", Space(1.6f, 0.47f, 0.44f), Space(-0.68f, 0.68f, 0.47f, 1.35f, -0.13f, 0.11f));
            Jukebox();
            SmallModel("boombox", "Boombox");
            SmallModel("radio", "Radio");
            Model("grandpiano", "Grand piano");
            Model("drumkit", "Drums");
            Model("microphone", "Microphone");
            Model("easel", "Easel");
            Model("punchingbag", "Punching bag");
            Model("weightbench", "Weight bench");
            category = "Engineering";
            Reactor();
            CoolantTanks();
            RepairConsole();
            DroneConsole();
            Model("moonrover", "Moon rover");
            Model("motorbike", "Motorbike");
            category = "Plants";
            TallPlant();
            PottedPlant();
            SmallModel("bonsai", "Bonsai");
            SmallModel("cactus", "Cactus");
            SmallModel("flowers", "Vase of flowers");
            Planter();
            GrowRack();
            Aquarium();
            category = "Decor";
            Rug();
            FloorLamp();
            DeskLamp();
            LavaLamp();
            CrystalLamp();
            Globe();
            Orrery();
            ChristmasTree();
            Lantern();
            Candles();
            Candelabra();
            HologramKoi();
            GiantCrystals();
            Model("grandfatherclock", "Grandfather clock");
            Model("bigrobot", "Robot");
            Model("spaceflag", "Flag");
            PhoneBooth();
            Model("skeleton", "Skeleton");
            Model("snowman", "Snowman");
            Model("balloons", "Balloons");
            Model("presents", "Presents");
            Model("trafficcone", "Traffic cone");
            category = "Ornaments";
            ModelSaucer();
            SmallModel("rocket", "Model rocket");
            SmallModel("robot", "Toy robot");
            SmallModel("helmet", "Space helmet");
            SmallModel("meteorite", "Meteorite");
            SmallModel("snowglobe", "Snow globe");
            SmallModel("books", "Books");
            SmallModel("teaset", "Tea set");
            SmallModel("teddybear", "Teddy bear");
            SmallModel("openbook", "Open book");
            SmallModel("potions", "Potions");
            SmallModel("goldbars", "Gold bars");
            Pumpkin();
            category = "Walls";
            Picture();
            WallScreen();
            WallLight();
            Switch();
            Clock();
            ToolBoard();
            NeonSign();
            FairyLights();
            WallModel("hangingplant", "Hanging plant");
            WallModel("wreath", "Wreath");
            WallModel("dartboard", "Dartboard");
            foreach (Fitting fitting in furniture)
                foreach (Renderer part in fitting.GetComponentsInChildren<Renderer>(true))
                    if (System.Array.Exists(part.sharedMaterials, material => material == assets.fabric || material == assets.accent)) fitting.colored = true;
            return furniture.ToArray();
        }

        Fitting Add(string id, string label, MeshBuilder mesh, params Bounds[] boxes)
        {
            Transform root = Child(furnitureRoot, label);
            MeshObject(root, "Model", mesh);
            var fitting = root.gameObject.AddComponent<Fitting>();
            fitting.id = id;
            fitting.label = label;
            fitting.category = category;
            fitting.boxes = boxes;
            furniture.Add(fitting);
            foreach (Bounds bounds in boxes)
            {
                var box = root.gameObject.AddComponent<BoxCollider>();
                box.center = bounds.center;
                box.size = bounds.size;
            }
            return fitting;
        }

        Fitting AddSmall(string id, string label, MeshBuilder mesh, Bounds box)
        {
            Fitting fitting = Add(id, label, mesh, box);
            fitting.small = true;
            return fitting;
        }

        Fitting AddToWall(string id, string label, MeshBuilder mesh, Bounds box)
        {
            Fitting fitting = Add(id, label, mesh, box);
            fitting.mount = Mount.Wall;
            return fitting;
        }

        static Bounds Space(float x0, float x1, float y0, float y1, float z0, float z1) =>
            new Bounds(new Vector3(x0 + x1, y0 + y1, z0 + z1) * 0.5f, new Vector3(x1 - x0, y1 - y0, z1 - z0));

        /// <summary>Standing on the floor, with its middle on the origin.</summary>
        static Bounds Space(float width, float height, float depth) => Space(-width * 0.5f, width * 0.5f, 0f, height, -depth * 0.5f, depth * 0.5f);

        // ---------------------------------------------------------------- Beds

        void Bunks()
        {
            var mesh = new MeshBuilder();
            foreach (float y in new[] { 0.42f, 1.42f })
            {
                mesh.Box(assets.trim, new Vector3(0f, y - 0.09f, 0f), new Vector3(2.2f, 0.08f, 0.95f));
                mesh.Box(assets.fabric, new Vector3(0f, y + 0.03f, -0.02f), new Vector3(2.08f, 0.16f, 0.82f), 0.05f);
                mesh.Box(assets.wall, new Vector3(0.77f, y + 0.15f, -0.02f), new Vector3(0.36f, 0.12f, 0.6f), 0.05f);
                mesh.Box(assets.accent, new Vector3(-0.6f, y + 0.12f, -0.02f), new Vector3(0.8f, 0.03f, 0.84f), 0.01f);
            }
            mesh.Box(assets.wallDark, new Vector3(0f, 0.17f, 0f), new Vector3(2.16f, 0.32f, 0.9f));
            foreach (float x in new[] { -1.07f, 1.07f })
                mesh.Box(assets.wallDark, new Vector3(x, 1.05f, 0f), new Vector3(0.06f, 2.1f, 0.98f));
            Add("bunks", "Bunk bed", mesh, Space(2.2f, 2.1f, 0.98f));
        }

        void Bed()
        {
            var mesh = new MeshBuilder();
            mesh.Box(assets.wallDark, new Vector3(0f, 0.16f, 0f), new Vector3(1.96f, 0.3f, 0.9f));
            mesh.Box(assets.fabric, new Vector3(-0.02f, 0.4f, 0f), new Vector3(1.9f, 0.2f, 0.88f), 0.06f);
            mesh.Box(assets.accent, new Vector3(-0.42f, 0.49f, 0f), new Vector3(1.02f, 0.05f, 0.92f), 0.02f);
            mesh.Box(assets.wall, new Vector3(0.7f, 0.54f, 0f), new Vector3(0.36f, 0.12f, 0.62f), 0.05f);
            mesh.Box(assets.trim, new Vector3(0.97f, 0.45f, 0f), new Vector3(0.06f, 0.9f, 0.95f), 0.02f);
            Add("bed", "Bed", mesh, Space(-1f, 0.94f, 0f, 0.52f, -0.475f, 0.475f), Space(0.94f, 1f, 0f, 0.9f, -0.475f, 0.475f));
        }

        void MedicalBed()
        {
            var mesh = new MeshBuilder();
            mesh.Box(assets.wallDark, new Vector3(0f, 0.25f, 0f), new Vector3(1.3f, 0.5f, 0.5f), 0.03f);
            mesh.Box(assets.wall, new Vector3(0f, 0.56f, 0f), new Vector3(2f, 0.12f, 0.8f), 0.04f);
            mesh.Box(assets.fabric, new Vector3(0f, 0.66f, 0f), new Vector3(1.92f, 0.1f, 0.7f), 0.04f);
            mesh.Box(assets.wall, new Vector3(0.75f, 0.74f, 0f), new Vector3(0.34f, 0.08f, 0.5f), 0.03f);
            // Scanner arch
            foreach (float z in new[] { -0.39f, 0.39f })
                mesh.Box(assets.wall, new Vector3(-0.1f, 0.95f, z), new Vector3(0.26f, 0.9f, 0.07f), 0.025f);
            mesh.Box(assets.wall, new Vector3(-0.1f, 1.38f, 0f), new Vector3(0.26f, 0.1f, 0.85f), 0.03f);
            mesh.Box(assets.reactor, new Vector3(-0.1f, 1.325f, 0f), new Vector3(0.06f, 0.02f, 0.66f), 0.005f);
            mesh.Box(assets.accent, new Vector3(0.05f, 1.38f, 0f), new Vector3(0.05f, 0.05f, 0.5f), 0.01f);
            Add("medbed", "Medical bed", mesh, Space(2f, 0.72f, 0.85f), Space(-0.24f, 0.04f, 0.72f, 1.43f, -0.425f, 0.425f));
        }

        // ---------------------------------------------------------------- Seats

        void Sofa()
        {
            var mesh = new MeshBuilder();
            Upholstery(mesh, 2f, 0.85f, 2);
            foreach (float x in new[] { -0.66f, 0.62f })
                mesh.Box(assets.accent, new Vector3(x, 0.62f, -0.1f), new Vector3(0.36f, 0.34f, 0.12f), Quaternion.Euler(-18f, x * 14f, 0f), 0.05f);
            Add("sofa", "Sofa", mesh, SeatSpace(2f, 0.85f));
        }

        void Armchair()
        {
            var mesh = new MeshBuilder();
            Upholstery(mesh, 0.82f, 0.82f, 1);
            mesh.Box(assets.accent, new Vector3(0f, 0.62f, -0.1f), new Vector3(0.36f, 0.3f, 0.1f), Quaternion.Euler(-18f, 0f, 0f), 0.04f);
            Add("armchair", "Armchair", mesh, SeatSpace(0.82f, 0.82f));
        }

        void Upholstery(MeshBuilder mesh, float width, float depth, int seats)
        {
            const float arm = 0.15f;
            float inner = width - arm * 2f, back = -depth * 0.5f;
            mesh.Box(assets.wallDark, new Vector3(0f, 0.15f, 0f), new Vector3(width - 0.08f, 0.2f, depth - 0.08f), 0.03f);
            mesh.Box(assets.fabric, new Vector3(0f, 0.6f, back + 0.11f), new Vector3(width - 0.1f, 0.6f, 0.2f), 0.07f);
            for (int i = 0; i < seats; i++)
            {
                float size = inner / seats, x = (i - (seats - 1) * 0.5f) * size;
                mesh.Box(assets.fabric, new Vector3(x, 0.36f, 0.08f), new Vector3(size - 0.015f, 0.22f, depth - 0.2f), 0.06f);
                mesh.Box(assets.fabric, new Vector3(x, 0.63f, back + 0.23f), new Vector3(size - 0.015f, 0.4f, 0.14f), Quaternion.Euler(-10f, 0f, 0f), 0.06f);
            }
            foreach (float side in new[] { -1f, 1f })
                mesh.Box(assets.fabric, new Vector3(side * (width - arm) * 0.5f, 0.38f, 0.02f), new Vector3(arm, 0.46f, depth - 0.06f), 0.05f);
        }

        static Bounds[] SeatSpace(float width, float depth)
        {
            float half = width * 0.5f, back = -depth * 0.5f;
            return new[]
            {
                Space(width, 0.47f, depth), Space(-half, half, 0.47f, 0.9f, back, back + 0.28f),
                Space(-half, -half + 0.15f, 0.47f, 0.61f, back + 0.28f, -back), Space(half - 0.15f, half, 0.47f, 0.61f, back + 0.28f, -back)
            };
        }

        void Chair()
        {
            var mesh = new MeshBuilder();
            foreach (float x in new[] { -0.19f, 0.19f })
                foreach (float z in new[] { -0.19f, 0.19f })
                    mesh.Cylinder(assets.trim, new Vector3(x, 0f, z), new Vector3(x * 0.9f, 0.43f, z * 0.9f), 0.018f, 0.018f, 8);
            mesh.Box(assets.fabric, new Vector3(0f, 0.45f, 0f), new Vector3(0.44f, 0.07f, 0.44f), 0.03f);
            foreach (float x in new[] { -0.16f, 0.16f })
                mesh.Cylinder(assets.trim, new Vector3(x, 0.44f, -0.19f), new Vector3(x, 0.72f, -0.23f), 0.015f, 0.015f, 8);
            mesh.Box(assets.fabric, new Vector3(0f, 0.75f, -0.225f), new Vector3(0.42f, 0.26f, 0.05f), Quaternion.Euler(-6f, 0f, 0f), 0.02f);
            Add("chair", "Chair", mesh, Space(0.46f, 0.49f, 0.5f), Space(-0.23f, 0.23f, 0.49f, 0.9f, -0.25f, -0.17f));
        }

        void Stool()
        {
            var mesh = new MeshBuilder();
            mesh.Cylinder(assets.wallDark, Vector3.zero, new Vector3(0f, 0.03f, 0f), 0.17f, 0.16f, 20);
            mesh.Cylinder(assets.trim, new Vector3(0f, 0.03f, 0f), new Vector3(0f, 0.42f, 0f), 0.03f, 0.03f, 10);
            mesh.Cylinder(assets.fabric, new Vector3(0f, 0.42f, 0f), new Vector3(0f, 0.49f, 0f), 0.19f, 0.175f, 20);
            Add("stool", "Stool", mesh, Space(0.38f, 0.49f, 0.38f));
        }

        // ---------------------------------------------------------------- Tables

        void Dinette()
        {
            var mesh = new MeshBuilder();
            mesh.Box(assets.trim, new Vector3(0f, 0.72f, 0f), new Vector3(0.85f, 0.05f, 0.75f), 0.02f);
            mesh.Cylinder(assets.wallDark, Vector3.zero, new Vector3(0f, 0.7f, 0f), 0.06f, 0.06f);
            mesh.Cylinder(assets.accent, new Vector3(-0.18f, 0.745f, 0.1f), new Vector3(-0.18f, 0.84f, 0.1f), 0.035f, 0.04f, 12);
            foreach (float x in new[] { -0.82f, 0.82f })
            {
                mesh.Box(assets.wallDark, new Vector3(x, 0.2f, 0f), new Vector3(0.4f, 0.4f, 0.75f));
                mesh.Box(assets.fabric, new Vector3(x, 0.45f, 0f), new Vector3(0.42f, 0.1f, 0.75f), 0.04f);
            }
            Add("dinette", "Table with benches", mesh, Space(0.85f, 0.745f, 0.75f),
                Space(-1.03f, -0.61f, 0f, 0.5f, -0.375f, 0.375f), Space(0.61f, 1.03f, 0f, 0.5f, -0.375f, 0.375f),
                Space(-0.22f, -0.14f, 0.745f, 0.84f, 0.06f, 0.14f)); // the cup
        }

        void Table()
        {
            var mesh = new MeshBuilder();
            mesh.Box(assets.trim, new Vector3(0f, 0.725f, 0f), new Vector3(1.2f, 0.05f, 0.7f), 0.02f);
            mesh.Box(assets.accent, new Vector3(0f, 0.69f, 0f), new Vector3(1.1f, 0.03f, 0.6f), 0.01f);
            mesh.Box(assets.wallDark, new Vector3(0f, 0.35f, 0f), new Vector3(0.3f, 0.68f, 0.16f), 0.03f);
            mesh.Box(assets.wallDark, new Vector3(0f, 0.025f, 0f), new Vector3(0.8f, 0.05f, 0.5f), 0.02f);
            Add("table", "Table", mesh, Space(-0.6f, 0.6f, 0.66f, 0.75f, -0.35f, 0.35f), Space(0.36f, 0.66f, 0.3f));
        }

        void Desk()
        {
            var mesh = new MeshBuilder();
            mesh.Box(assets.trim, new Vector3(0f, 0.735f, 0f), new Vector3(1.2f, 0.05f, 0.7f), 0.02f);
            mesh.Box(assets.wallDark, new Vector3(0.38f, 0.355f, -0.02f), new Vector3(0.4f, 0.71f, 0.62f), 0.015f);
            for (int i = 0; i < 3; i++)
            {
                mesh.Box(assets.wall, new Vector3(0.38f, 0.13f + i * 0.225f, 0.295f), new Vector3(0.36f, 0.2f, 0.02f), 0.008f);
                mesh.Box(assets.accent, new Vector3(0.38f, 0.17f + i * 0.225f, 0.31f), new Vector3(0.14f, 0.02f, 0.02f), 0.006f);
            }
            mesh.Box(assets.wallDark, new Vector3(-0.56f, 0.355f, -0.02f), new Vector3(0.05f, 0.71f, 0.62f), 0.015f);
            mesh.Box(assets.wallDark, new Vector3(-0.1f, 0.5f, -0.3f), new Vector3(0.9f, 0.4f, 0.03f), 0.01f);
            mesh.Box(assets.console, new Vector3(-0.15f, 0.77f, 0.12f), new Vector3(0.42f, 0.02f, 0.16f), 0.008f);
            Add("desk", "Desk", mesh, Space(-0.6f, 0.6f, 0.7f, 0.76f, -0.35f, 0.35f),
                Space(0.18f, 0.58f, 0f, 0.7f, -0.35f, 0.32f), Space(-0.59f, -0.53f, 0f, 0.7f, -0.35f, 0.3f));
        }

        void HoloTable()
        {
            var mesh = new MeshBuilder();
            mesh.Cylinder(assets.wallDark, Vector3.zero, new Vector3(0f, 0.6f, 0f), 0.34f, 0.28f, 24);
            mesh.Cylinder(assets.console, new Vector3(0f, 0.6f, 0f), new Vector3(0f, 0.78f, 0f), 0.32f, 0.54f, 32);
            mesh.Cylinder(assets.console, new Vector3(0f, 0.78f, 0f), new Vector3(0f, 0.84f, 0f), 0.54f, 0.54f, 32);
            mesh.Torus(assets.accent, new Vector3(0f, 0.82f, 0f), Vector3.up, 0.53f, 0.018f, 48, 8);
            mesh.Torus(assets.reactor, new Vector3(0f, 0.845f, 0f), Vector3.up, 0.34f, 0.01f, 48, 6);
            Fitting fitting = Add("holotable", "Star map", mesh, Space(1.1f, 0.85f, 1.1f));

            var image = new MeshBuilder();
            image.Transform = Matrix4x4.TRS(new Vector3(0f, 1.25f, 0f), Quaternion.Euler(12f, 0f, 18f), Vector3.one);
            image.Revolve(assets.hologram, Arc(0.17f), 32);
            image.Torus(assets.hologram, Vector3.zero, Vector3.up, 0.3f, 0.008f, 48, 6);
            image.Torus(assets.hologram, Vector3.zero, new Vector3(0.3f, 1f, 0.2f), 0.42f, 0.005f, 48, 6);
            image.Revolve(assets.hologram, Arc(0.035f, new Vector2(0f, 0f), 0.42f), 32);
            Renderer picture = MeshObject(fitting.transform, "Hologram", image);
            picture.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            PointLight(fitting.transform, "Glow", new Vector3(0f, 1.3f, 0f), new Color(0.4f, 0.85f, 1f), 0.35f, 2.2f);
        }

        /// <summary>Half a circle from bottom to top, to turn into a ball. With an offset it becomes a ring.</summary>
        static Vector2[] Arc(float radius, Vector2 center = default, float offset = 0f)
        {
            var points = new Vector2[13];
            for (int i = 0; i < points.Length; i++)
            {
                float angle = (i / 12f - 0.5f) * Mathf.PI;
                points[i] = center + new Vector2(offset + Mathf.Cos(angle) * radius, Mathf.Sin(angle) * radius);
            }
            return points;
        }

        // ---------------------------------------------------------------- Kitchen

        void Galley()
        {
            var mesh = new MeshBuilder();
            mesh.Box(assets.wall, new Vector3(0f, 1.02f, 0f), new Vector3(1.3f, 2.0f, 0.7f), 0.02f);
            mesh.Box(assets.console, new Vector3(0f, 1.35f, 0.355f), new Vector3(0.8f, 0.5f, 0.02f));
            mesh.Box(assets.wallDark, new Vector3(0f, 0.65f, 0.355f), new Vector3(1.1f, 0.6f, 0.02f));
            mesh.Box(assets.accent, new Vector3(0f, 0.9f, 0.37f), new Vector3(0.5f, 0.03f, 0.02f), 0.008f);
            mesh.Box(assets.reactor, new Vector3(0.3f, 1.53f, 0.367f), new Vector3(0.1f, 0.03f, 0.005f), 0f);
            Add("galley", "Oven", mesh, Space(1.32f, 2.04f, 0.72f));
        }

        void Counter()
        {
            var mesh = new MeshBuilder();
            mesh.Box(assets.wallDark, new Vector3(0f, 0.43f, 0f), new Vector3(2.9f, 0.86f, 0.66f));
            mesh.Box(assets.trim, new Vector3(0f, 0.89f, 0.02f), new Vector3(2.95f, 0.05f, 0.74f), 0.015f);
            for (int i = 0; i < 4; i++)
            {
                mesh.Box(assets.wall, new Vector3(-1.06f + i * 0.71f, 0.45f, 0.338f), new Vector3(0.66f, 0.66f, 0.02f), 0.008f);
                mesh.Box(assets.accent, new Vector3(-1.06f + i * 0.71f, 0.72f, 0.352f), new Vector3(0.2f, 0.025f, 0.02f), 0.008f);
            }
            mesh.Cylinder(assets.trim, new Vector3(0.9f, 0.9f, -0.15f), new Vector3(0.9f, 1.12f, -0.15f), 0.02f, 0.02f, 8);
            mesh.Cylinder(assets.trim, new Vector3(0.9f, 1.11f, -0.15f), new Vector3(0.9f, 1.11f, 0f), 0.015f, 0.015f, 8);
            mesh.Box(assets.console, new Vector3(0.9f, 0.918f, 0.05f), new Vector3(0.5f, 0.01f, 0.36f), 0f);
            Add("counter", "Kitchen counter", mesh, Space(2.95f, 0.92f, 0.74f), Space(0.86f, 0.94f, 0.92f, 1.13f, -0.18f, 0.02f));
        }

        void Fridge()
        {
            var mesh = new MeshBuilder();
            mesh.Box(assets.wall, new Vector3(0f, 0.95f, -0.02f), new Vector3(0.85f, 1.9f, 0.66f), 0.03f);
            mesh.Box(assets.trim, new Vector3(0f, 1.36f, 0.325f), new Vector3(0.8f, 0.96f, 0.04f), 0.015f);
            mesh.Box(assets.trim, new Vector3(0f, 0.46f, 0.325f), new Vector3(0.8f, 0.78f, 0.04f), 0.015f);
            mesh.Box(assets.accent, new Vector3(-0.32f, 1.2f, 0.355f), new Vector3(0.03f, 0.4f, 0.02f), 0.008f);
            mesh.Box(assets.accent, new Vector3(-0.32f, 0.62f, 0.355f), new Vector3(0.03f, 0.3f, 0.02f), 0.008f);
            mesh.Box(assets.screen, new Vector3(0.15f, 1.45f, 0.348f), new Vector3(0.26f, 0.2f, 0.01f), 0f);
            Add("fridge", "Fridge", mesh, Space(0.85f, 1.9f, 0.72f));
        }

        // ---------------------------------------------------------------- Storage

        void Locker()
        {
            var mesh = new MeshBuilder();
            mesh.Box(assets.wallDark, new Vector3(0f, 1f, -0.02f), new Vector3(0.9f, 2f, 0.44f), 0.02f);
            foreach (float side in new[] { -1f, 1f })
            {
                mesh.Box(assets.fabric, new Vector3(side * 0.215f, 1.02f, 0.21f), new Vector3(0.41f, 1.86f, 0.04f), 0.015f);
                mesh.Box(assets.accent, new Vector3(side * 0.05f, 1.05f, 0.24f), new Vector3(0.025f, 0.26f, 0.02f), 0.008f);
                for (int i = 0; i < 4; i++)
                    mesh.Box(assets.console, new Vector3(side * 0.215f, 1.72f + i * 0.045f, 0.231f), new Vector3(0.24f, 0.016f, 0.01f), 0f);
            }
            Add("locker", "Locker", mesh, Space(0.9f, 2f, 0.5f));
        }

        void Shelves()
        {
            var mesh = new MeshBuilder();
            foreach (float x in new[] { -0.585f, 0.585f })
                mesh.Box(assets.trim, new Vector3(x, 0.95f, 0f), new Vector3(0.03f, 1.9f, 0.38f), 0.01f);
            mesh.Box(assets.wallDark, new Vector3(0f, 0.95f, -0.185f), new Vector3(1.16f, 1.88f, 0.02f), 0.005f);
            for (int i = 0; i < 5; i++)
                mesh.Box(assets.trim, new Vector3(0f, 0.08f + i * 0.45f, 0f), new Vector3(1.15f, 0.025f, 0.37f), 0.008f);
            Material[] covers = { assets.fabric, assets.accent, assets.wall, assets.fabric, assets.wallDark, assets.accent, assets.fabric, assets.wall };
            for (int shelf = 0; shelf < 4; shelf++)
            {
                float y = 0.0925f + shelf * 0.45f, x = -0.55f;
                for (int i = 0; x < 0.4f; i++)
                {
                    // Not random, so every rebuild gives the same shelf
                    int pick = (shelf * 5 + i * 3) % 8;
                    bool box = (shelf + i) % 6 == 4;
                    float width = box ? 0.26f : 0.035f + pick % 3 * 0.014f, height = box ? 0.2f : 0.26f + pick % 4 * 0.025f;
                    mesh.Box(box ? assets.trim : covers[pick], new Vector3(x + width * 0.5f, y + height * 0.5f, -0.03f), new Vector3(width - 0.004f, height, box ? 0.26f : 0.2f), 0.006f);
                    x += width + (box ? 0.04f : 0f);
                }
            }
            Add("shelves", "Shelves", mesh, Space(1.2f, 1.9f, 0.4f));
        }

        void Crate()
        {
            var mesh = new MeshBuilder();
            mesh.Box(assets.fabric, new Vector3(0f, 0.3f, 0f), new Vector3(0.54f, 0.54f, 0.54f), 0.02f);
            foreach (float a in new[] { -0.27f, 0.27f })
                foreach (float b in new[] { -0.27f, 0.27f })
                {
                    mesh.Box(assets.trim, new Vector3(a, 0.3f, b), new Vector3(0.06f, 0.6f, 0.06f), 0.012f);
                    mesh.Box(assets.trim, new Vector3(0f, 0.3f + a, b), new Vector3(0.6f, 0.06f, 0.06f), 0.012f);
                    mesh.Box(assets.trim, new Vector3(b, 0.3f + a, 0f), new Vector3(0.06f, 0.06f, 0.6f), 0.012f);
                }
            foreach (float z in new[] { -0.275f, 0.275f })
                mesh.Box(assets.accent, new Vector3(0f, 0.32f, z), new Vector3(0.24f, 0.12f, 0.01f), 0f);
            AddSmall("crate", "Crate", mesh, Space(0.6f, 0.6f, 0.6f));
        }

        void Barrel()
        {
            var mesh = new MeshBuilder();
            mesh.Cylinder(assets.fabric, new Vector3(0f, 0.02f, 0f), new Vector3(0f, 0.83f, 0f), 0.26f, 0.26f, 28);
            foreach (float y in new[] { 0.03f, 0.29f, 0.56f, 0.82f })
                mesh.Torus(assets.trim, new Vector3(0f, y, 0f), Vector3.up, 0.262f, 0.018f, 32, 8);
            mesh.Cylinder(assets.accent, new Vector3(0f, 0.36f, 0f), new Vector3(0f, 0.48f, 0f), 0.263f, 0.263f, 28, false);
            mesh.Cylinder(assets.trim, new Vector3(0.12f, 0.83f, 0f), new Vector3(0.12f, 0.86f, 0f), 0.04f, 0.04f, 12);
            Add("barrel", "Barrel", mesh, Space(0.56f, 0.85f, 0.56f));
        }

        // ---------------------------------------------------------------- Work

        void Workstation()
        {
            var mesh = new MeshBuilder();
            mesh.Box(assets.wallDark, new Vector3(0f, 0.4f, -0.02f), new Vector3(1.7f, 0.8f, 0.62f));
            mesh.Box(assets.console, new Vector3(0f, 0.84f, 0.02f), new Vector3(1.75f, 0.06f, 0.74f), 0.02f);
            mesh.Box(assets.accent, new Vector3(0f, 0.75f, 0.3f), new Vector3(1.6f, 0.03f, 0.02f), 0.008f);
            foreach (float x in new[] { -0.4f, 0.4f })
            {
                mesh.Box(assets.console, new Vector3(x, 1.33f, -0.24f), new Vector3(0.74f, 0.52f, 0.06f), 0.015f);
                mesh.Box(assets.screen, new Vector3(x, 1.33f, -0.205f), new Vector3(0.67f, 0.45f, 0.01f), 0f);
                mesh.Box(assets.console, new Vector3(x, 0.98f, -0.25f), new Vector3(0.1f, 0.24f, 0.04f), 0.01f);
                Chart(mesh, new Vector3(x, 1.33f, -0.198f), 0.55f, 0.32f);
            }
            Add("workstation", "Workstation", mesh, Space(1.75f, 0.87f, 0.78f), Space(-0.8f, 0.8f, 0.87f, 1.6f, -0.39f, -0.17f));
        }

        /// <summary>Bright bars on a dark screen that faces +Z.</summary>
        void Chart(MeshBuilder mesh, Vector3 center, float width, float height)
        {
            for (int i = 0; i < 9; i++)
            {
                float bar = height * (0.25f + 0.65f * Mathf.Abs(Mathf.Sin(i * 1.7f + center.x * 9f)));
                mesh.Box(assets.reactor, center + new Vector3((i - 4f) / 9f * width, (bar - height) * 0.5f, 0f), new Vector3(width / 15f, bar, 0.004f), 0f);
            }
        }

        void Monitor()
        {
            var mesh = new MeshBuilder();
            mesh.Box(assets.accent, new Vector3(0f, 0.01f, 0f), new Vector3(0.24f, 0.02f, 0.18f), 0.008f);
            mesh.Box(assets.console, new Vector3(0f, 0.09f, -0.03f), new Vector3(0.05f, 0.16f, 0.03f), 0.008f);
            mesh.Box(assets.console, new Vector3(0f, 0.28f, 0f), new Vector3(0.54f, 0.32f, 0.03f), 0.01f);
            mesh.Box(assets.screen, new Vector3(0f, 0.28f, 0.017f), new Vector3(0.5f, 0.28f, 0.004f), 0f);
            Chart(mesh, new Vector3(0f, 0.28f, 0.021f), 0.4f, 0.2f);
            AddSmall("monitor", "Monitor", mesh, Space(0.54f, 0.44f, 0.2f));
        }

        void Servers()
        {
            var mesh = new MeshBuilder();
            mesh.Box(assets.console, new Vector3(0f, 0.97f, -0.01f), new Vector3(0.68f, 1.94f, 0.7f), 0.02f);
            for (int i = 0; i < 9; i++)
            {
                float y = 0.2f + i * 0.19f;
                mesh.Box(assets.wallDark, new Vector3(0f, y, 0.345f), new Vector3(0.58f, 0.155f, 0.03f), 0.01f);
                mesh.Box(i % 4 == 1 ? assets.accent : assets.trim, new Vector3(-0.24f, y, 0.362f), new Vector3(0.03f, 0.1f, 0.012f), 0.004f);
                for (int j = 0; j < 5; j++)
                    if ((i * 5 + j * 3) % 7 < 4)
                        mesh.Box((i + j) % 5 == 0 ? assets.lampGlow : (i + j) % 2 == 0 ? assets.tetherGlow : assets.reactor,
                            new Vector3(0.05f + j * 0.045f, y + 0.03f, 0.362f), new Vector3(0.016f, 0.016f, 0.004f), 0f);
            }
            Add("servers", "Computer rack", mesh, Space(0.68f, 1.94f, 0.74f));
        }

        void Treadmill()
        {
            var mesh = new MeshBuilder();
            mesh.Box(assets.console, new Vector3(0f, 0.09f, 0f), new Vector3(0.78f, 0.16f, 1.6f), 0.03f);
            mesh.Box(assets.fabric, new Vector3(0f, 0.175f, 0.06f), new Vector3(0.54f, 0.02f, 1.44f), 0.005f);
            foreach (float side in new[] { -1f, 1f })
            {
                mesh.Cylinder(assets.trim, new Vector3(side * 0.34f, 0.15f, -0.72f), new Vector3(side * 0.34f, 1.15f, -0.62f), 0.028f, 0.028f, 10);
                mesh.Cylinder(assets.accent, new Vector3(side * 0.34f, 1.0f, -0.63f), new Vector3(side * 0.34f, 0.92f, -0.2f), 0.022f, 0.022f, 10);
            }
            mesh.Box(assets.console, new Vector3(0f, 1.2f, -0.62f), new Vector3(0.74f, 0.3f, 0.06f), Quaternion.Euler(-20f, 0f, 0f), 0.02f);
            mesh.Box(assets.screen, new Vector3(0f, 1.21f, -0.585f), new Vector3(0.44f, 0.2f, 0.01f), Quaternion.Euler(-20f, 0f, 0f), 0f);
            Add("treadmill", "Treadmill", mesh, Space(0.78f, 0.18f, 1.6f), Space(-0.39f, 0.39f, 0.18f, 1.36f, -0.8f, -0.52f));
        }

        // ---------------------------------------------------------------- Engineering

        void Reactor()
        {
            var mesh = new MeshBuilder();
            mesh.Cylinder(assets.wallDark, Vector3.zero, new Vector3(0f, 0.4f, 0f), 0.5f, 0.42f, 28);
            mesh.Cylinder(assets.wallDark, new Vector3(0f, 1.8f, 0f), new Vector3(0f, 2.25f, 0f), 0.42f, 0.5f, 28);
            mesh.Cylinder(assets.trim, new Vector3(0f, 2.25f, 0f), new Vector3(0f, 2.39f, 0f), 0.16f, 0.16f, 16);
            mesh.Cylinder(assets.reactor, new Vector3(0f, 0.4f, 0f), new Vector3(0f, 1.8f, 0f), 0.24f, 0.24f, 24, false);
            for (int i = 0; i < 4; i++)
            {
                mesh.Torus(assets.trim, new Vector3(0f, 0.56f + i * 0.36f, 0f), Vector3.up, 0.33f, 0.04f, 32, 8);
                Vector3 offset = Quaternion.Euler(0f, 45f + i * 90f, 0f) * Vector3.forward * 0.41f;
                mesh.Cylinder(assets.accent, offset + Vector3.up * 0.35f, offset + Vector3.up * 1.85f, 0.028f, 0.028f, 8);
            }
            Fitting fitting = Add("reactor", "Reactor", mesh, Space(1f, 2.25f, 1f));
            PointLight(fitting.transform, "Light", new Vector3(0f, 1.1f, 0.75f), new Color(0.3f, 0.85f, 1f), 1.2f, 4.5f);
        }

        void CoolantTanks()
        {
            var mesh = new MeshBuilder();
            mesh.Box(assets.wallDark, new Vector3(0f, 0.06f, 0f), new Vector3(1.3f, 0.12f, 0.6f), 0.02f);
            foreach (float x in new[] { -0.32f, 0.32f })
            {
                mesh.Cylinder(assets.fabric, new Vector3(x, 0.12f, 0f), new Vector3(x, 1.75f, 0f), 0.28f, 0.28f, 24);
                mesh.Cylinder(assets.wall, new Vector3(x, 1.75f, 0f), new Vector3(x, 1.86f, 0f), 0.28f, 0.17f, 24);
                foreach (float y in new[] { 0.5f, 1.4f })
                    mesh.Torus(assets.accent, new Vector3(x, y, 0f), Vector3.up, 0.283f, 0.018f, 28, 6);
                mesh.Cylinder(assets.trim, new Vector3(x, 1.86f, 0f), new Vector3(x, 2.05f, 0f), 0.04f, 0.04f, 10);
            }
            mesh.Cylinder(assets.trim, new Vector3(-0.36f, 2.05f, 0f), new Vector3(0.36f, 2.05f, 0f), 0.045f, 0.045f, 10);
            Add("tanks", "Coolant tanks", mesh, Space(1.3f, 2.1f, 0.6f));
        }

        void RepairConsole()
        {
            var mesh = new MeshBuilder();
            mesh.Box(assets.wallDark, new Vector3(0f, 0.5f, 0f), new Vector3(1.04f, 1f, 0.56f), 0.02f);
            mesh.Box(assets.console, new Vector3(0f, 1.03f, 0f), new Vector3(1.1f, 0.07f, 0.64f), 0.02f);
            mesh.Box(assets.console, new Vector3(0f, 1.42f, -0.22f), new Vector3(0.95f, 0.6f, 0.06f), 0.015f);
            mesh.Box(assets.screen, new Vector3(0f, 1.42f, -0.185f), new Vector3(0.86f, 0.52f, 0.01f), 0f);
            mesh.Box(assets.accent, new Vector3(0f, 1.09f, 0.2f), new Vector3(0.5f, 0.05f, 0.12f), 0.015f);
            Fitting fitting = Add("repair", "Repair console", mesh, Space(1.1f, 1.72f, 0.64f));
            Text label = ScreenText(fitting.transform, "Label", new Vector3(0f, 1.42f, -0.175f), Quaternion.Euler(0f, 180f, 0f), new Vector2(0.82f, 0.48f));
            label.text = "<size=52>DAMAGE CONTROL</size>\nhull repair";
            label.alignment = TextAnchor.MiddleCenter;
            var repair = fitting.gameObject.AddComponent<RepairStation>();
            repair.hull = Hull;
            repair.sound = Sound(fitting.transform, "Audio/repair.wav", 0.6f, 1f);
        }

        // ---------------------------------------------------------------- Plants

        /// <summary>A bunch of leaves that arch outwards from one point.</summary>
        void Leaves(MeshBuilder mesh, Vector3 root, int count, float length, float width, float lean, float turn = 0f)
        {
            for (int i = 0; i < count; i++)
            {
                float around = turn + i * 137.5f, tilt = lean * (0.6f + 0.4f * ((i * 7) % 5) / 4f), size = length * (0.8f + 0.2f * ((i * 3) % 4) / 3f);
                Quaternion heading = Quaternion.Euler(0f, around, 0f);
                Vector3 previous = root, side = heading * Vector3.right * (width * 0.5f);
                Vector3 previousSide = side * 0.3f;
                for (int part = 1; part <= 3; part++)
                {
                    // Bends further with every piece
                    Vector3 direction = heading * Quaternion.Euler(tilt * (0.55f + part * 0.32f), 0f, 0f) * Vector3.up;
                    Vector3 next = previous + direction * (size / 3f), nextSide = side * (part == 1 ? 1f : part == 2 ? 0.8f : 0.05f);
                    Vector3 facing = Vector3.Cross(direction, side);
                    mesh.Quad(assets.leaf, previous - previousSide, previous + previousSide, next + nextSide, next - nextSide, facing);
                    mesh.Quad(assets.leaf, previous - previousSide, previous + previousSide, next + nextSide, next - nextSide, -facing);
                    previous = next;
                    previousSide = nextSide;
                }
            }
        }

        void Pot(MeshBuilder mesh, float radius, float height)
        {
            mesh.Cylinder(assets.accent, Vector3.zero, new Vector3(0f, height, 0f), radius * 0.78f, radius, 24);
            mesh.Torus(assets.accent, new Vector3(0f, height, 0f), Vector3.up, radius * 0.97f, radius * 0.08f, 24, 8);
            mesh.Disc(assets.soil, new Vector3(0f, height + 0.003f, 0f), Vector3.up, radius * 0.92f, 24);
        }

        void TallPlant()
        {
            var mesh = new MeshBuilder();
            Pot(mesh, 0.2f, 0.36f);
            mesh.Cylinder(assets.soil, new Vector3(0f, 0.36f, 0f), new Vector3(0.03f, 0.85f, 0.01f), 0.022f, 0.014f, 8);
            Leaves(mesh, new Vector3(0f, 0.38f, 0f), 7, 0.5f, 0.1f, 32f);
            Leaves(mesh, new Vector3(0.015f, 0.66f, 0f), 7, 0.46f, 0.1f, 36f, 50f);
            Leaves(mesh, new Vector3(0.03f, 0.85f, 0.01f), 8, 0.5f, 0.1f, 26f, 20f);
            Add("tallplant", "Tall plant", mesh, Space(0.6f, 1.4f, 0.6f));
        }

        void PottedPlant()
        {
            var mesh = new MeshBuilder();
            Pot(mesh, 0.09f, 0.14f);
            Leaves(mesh, new Vector3(0f, 0.14f, 0f), 11, 0.24f, 0.05f, 40f);
            AddSmall("plant", "Potted plant", mesh, Space(0.28f, 0.36f, 0.28f));
        }

        void Planter()
        {
            var mesh = new MeshBuilder();
            mesh.Box(assets.accent, new Vector3(0f, 0.24f, 0f), new Vector3(1.05f, 0.44f, 0.42f), 0.03f);
            mesh.Box(assets.wallDark, new Vector3(0f, 0.02f, 0f), new Vector3(0.95f, 0.05f, 0.34f), 0.01f);
            mesh.Box(assets.soil, new Vector3(0f, 0.455f, 0f), new Vector3(0.97f, 0.02f, 0.35f), 0f);
            for (int i = 0; i < 4; i++)
                Leaves(mesh, new Vector3(-0.36f + i * 0.24f, 0.46f, (i % 2 - 0.5f) * 0.08f), 8, 0.32f + i % 2 * 0.1f, 0.06f, 21f, i * 40f);
            Add("planter", "Flower box", mesh, Space(1.05f, 0.95f, 0.42f));
        }

        void GrowRack()
        {
            var mesh = new MeshBuilder();
            foreach (float x in new[] { -0.73f, 0.73f })
                foreach (float z in new[] { -0.22f, 0.22f })
                    mesh.Box(assets.trim, new Vector3(x, 0.975f, z), new Vector3(0.035f, 1.95f, 0.035f), 0.008f);
            mesh.Box(assets.trim, new Vector3(0f, 1.93f, 0f), new Vector3(1.48f, 0.04f, 0.47f), 0.01f);
            for (int shelf = 0; shelf < 3; shelf++)
            {
                float y = 0.18f + shelf * 0.6f;
                mesh.Box(assets.accent, new Vector3(0f, y, 0f), new Vector3(1.42f, 0.14f, 0.44f), 0.02f);
                mesh.Box(assets.soil, new Vector3(0f, y + 0.065f, 0f), new Vector3(1.36f, 0.02f, 0.38f), 0f);
                mesh.Box(assets.growGlow, new Vector3(0f, y + 0.52f, 0f), new Vector3(1.3f, 0.02f, 0.06f), 0.005f);
                for (int i = 0; i < 6; i++)
                    Leaves(mesh, new Vector3(-0.58f + i * 0.232f, y + 0.07f, (i % 2 - 0.5f) * 0.12f), 7, 0.2f + shelf * 0.03f, 0.05f, 48f, i * 53f + shelf * 20f);
            }
            Fitting fitting = Add("growrack", "Grow rack", mesh, Space(1.5f, 1.95f, 0.5f));
            PointLight(fitting.transform, "Grow Light", new Vector3(0f, 1f, 0.3f), new Color(0.85f, 0.5f, 1f), 0.35f, 2f);
        }

        void Aquarium()
        {
            var mesh = new MeshBuilder();
            mesh.Box(assets.wallDark, new Vector3(0f, 0.3f, 0f), new Vector3(1.26f, 0.6f, 0.42f), 0.02f);
            mesh.Box(assets.accent, new Vector3(0f, 0.6f, 0f), new Vector3(1.3f, 0.05f, 0.45f), 0.015f);
            mesh.Box(assets.water, new Vector3(0f, 0.9f, -0.2f), new Vector3(1.24f, 0.56f, 0.01f), 0f);
            mesh.Box(assets.soil, new Vector3(0f, 0.65f, 0f), new Vector3(1.24f, 0.06f, 0.4f), 0.01f);
            for (int i = 0; i < 5; i++)
                Leaves(mesh, new Vector3(-0.5f + i * 0.25f, 0.67f, -0.08f + i % 2 * 0.1f), 5, 0.24f + i % 3 * 0.07f, 0.035f, 14f, i * 70f);
            for (int i = 0; i < 6; i++)
            {
                var fish = new Vector3(-0.45f + i * 0.18f, 0.84f + (i * 5 % 4) * 0.075f, (i % 3 - 1) * 0.08f);
                mesh.Box(i % 2 == 0 ? assets.accent : assets.wall, fish, new Vector3(0.09f, 0.045f, 0.02f), 0.01f);
                mesh.Box(i % 2 == 0 ? assets.accent : assets.wall, fish - new Vector3(0.055f, 0f, 0f), new Vector3(0.03f, 0.055f, 0.008f), 0.003f);
            }
            mesh.Box(assets.console, new Vector3(0f, 1.22f, 0f), new Vector3(1.3f, 0.06f, 0.45f), 0.015f);
            mesh.Box(assets.lightStrip, new Vector3(0f, 1.187f, 0f), new Vector3(1.1f, 0.01f, 0.1f), 0f);
            Fitting fitting = Add("aquarium", "Aquarium", mesh, Space(1.3f, 1.25f, 0.45f));

            var tank = new MeshBuilder();
            tank.Box(assets.glass, new Vector3(0f, 0.905f, 0f), new Vector3(1.28f, 0.57f, 0.43f), 0f);
            MeshObject(fitting.transform, "Glass", tank).shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            PointLight(fitting.transform, "Glow", new Vector3(0f, 0.95f, 0.35f), new Color(0.35f, 0.8f, 1f), 0.3f, 2f);
        }

        // ---------------------------------------------------------------- Decor

        void Rug()
        {
            var mesh = new MeshBuilder();
            mesh.Box(assets.accent, new Vector3(0f, 0.004f, 0f), new Vector3(2f, 0.008f, 1.4f), 0.003f);
            mesh.Box(assets.fabric, new Vector3(0f, 0.006f, 0f), new Vector3(1.84f, 0.012f, 1.24f), 0.003f);
            mesh.Box(assets.accent, new Vector3(0f, 0.007f, 0f), new Vector3(1.6f, 0.014f, 0.05f), 0.003f);
            Fitting fitting = Add("rug", "Rug", mesh, Space(2f, 0.015f, 1.4f));
            fitting.mount = Mount.Rug;
            Object.DestroyImmediate(fitting.GetComponent<BoxCollider>()); // nothing to trip over
        }

        void FloorLamp()
        {
            var mesh = new MeshBuilder();
            mesh.Cylinder(assets.wallDark, Vector3.zero, new Vector3(0f, 0.03f, 0f), 0.16f, 0.15f, 24);
            mesh.Cylinder(assets.trim, new Vector3(0f, 0.03f, 0f), new Vector3(0f, 1.32f, 0f), 0.014f, 0.014f, 10);
            mesh.Cylinder(assets.lampGlow, new Vector3(0f, 1.32f, 0f), new Vector3(0f, 1.6f, 0f), 0.17f, 0.11f, 28);
            foreach (float y in new[] { 1.32f, 1.6f })
                mesh.Torus(assets.accent, new Vector3(0f, y, 0f), Vector3.up, y < 1.5f ? 0.17f : 0.11f, 0.008f, 28, 6);
            Fitting fitting = Add("lamp", "Floor lamp", mesh, Space(0.36f, 1.62f, 0.36f));
            PointLight(fitting.transform, "Light", new Vector3(0f, 1.45f, 0f), LampColor, 0.6f, 3.2f);
        }

        static readonly Color LampColor = new Color(1f, 0.74f, 0.46f);

        void DeskLamp()
        {
            var mesh = new MeshBuilder();
            mesh.Cylinder(assets.accent, Vector3.zero, new Vector3(0f, 0.02f, 0f), 0.075f, 0.07f, 20);
            mesh.Cylinder(assets.trim, new Vector3(0f, 0.02f, 0f), new Vector3(0f, 0.3f, -0.05f), 0.008f, 0.008f, 8);
            mesh.Cylinder(assets.trim, new Vector3(0f, 0.3f, -0.05f), new Vector3(0f, 0.38f, 0.06f), 0.008f, 0.008f, 8);
            mesh.Cylinder(assets.accent, new Vector3(0f, 0.4f, 0.055f), new Vector3(0f, 0.33f, 0.1f), 0.03f, 0.075f, 20, false);
            mesh.Disc(assets.lampGlow, new Vector3(0f, 0.335f, 0.097f), new Vector3(0f, -0.07f, 0.045f), 0.07f, 20);
            Fitting fitting = AddSmall("desklamp", "Desk lamp", mesh, Space(-0.09f, 0.09f, 0f, 0.41f, -0.08f, 0.16f));
            PointLight(fitting.transform, "Light", new Vector3(0f, 0.27f, 0.13f), LampColor, 0.3f, 1.6f);
        }

        void Globe()
        {
            var mesh = new MeshBuilder();
            mesh.Cylinder(assets.accent, Vector3.zero, new Vector3(0f, 0.04f, 0f), 0.2f, 0.18f, 24);
            mesh.Cylinder(assets.trim, new Vector3(0f, 0.04f, 0f), new Vector3(0f, 0.46f, 0f), 0.025f, 0.02f, 12);
            mesh.Torus(assets.trim, new Vector3(0f, 0.75f, 0f), new Vector3(1f, 0f, 0.1f), 0.275f, 0.012f, 48, 8);
            Fitting fitting = Add("globe", "Globe", mesh, Space(0.58f, 1.04f, 0.58f));
            Transform ball = Child(fitting.transform, "Planet");
            ball.localPosition = new Vector3(0f, 0.75f, 0f);
            ball.localRotation = Quaternion.Euler(0f, 0f, 23f);
            ball.localScale = Vector3.one * 0.245f;
            ball.gameObject.AddComponent<MeshFilter>().sharedMesh = assets.Store(SpaceMeshes.Sphere("Globe", 48, 24));
            ball.gameObject.AddComponent<MeshRenderer>().sharedMaterial = assets.globe;
        }

        void ModelSaucer()
        {
            var mesh = new MeshBuilder();
            mesh.Cylinder(assets.accent, Vector3.zero, new Vector3(0f, 0.025f, 0f), 0.09f, 0.08f, 20);
            mesh.Cylinder(assets.trim, new Vector3(0f, 0.02f, 0f), new Vector3(0f, 0.15f, 0f), 0.006f, 0.006f, 8);
            mesh.Transform = Matrix4x4.TRS(new Vector3(0f, 0.18f, 0f), Quaternion.Euler(8f, 0f, 12f), Vector3.one);
            mesh.Revolve(assets.ufoHull, new[] { new Vector2(0.02f, -0.035f), new Vector2(0.08f, -0.028f), new Vector2(0.15f, 0f) }, 32);
            mesh.Revolve(assets.ufoHull, new[] { new Vector2(0.15f, 0f), new Vector2(0.1f, 0.022f), new Vector2(0.055f, 0.03f) }, 32);
            mesh.Revolve(assets.ufoDome, Arc(0.055f, new Vector2(0f, 0.028f)), 24);
            AddSmall("saucer", "Model saucer", mesh, Space(0.3f, 0.28f, 0.3f));
        }

        // ---------------------------------------------------------------- Walls

        void Picture()
        {
            var mesh = new MeshBuilder();
            mesh.Box(assets.accent, new Vector3(0f, 0f, 0.015f), new Vector3(0.76f, 0.56f, 0.03f), 0.01f);
            mesh.Box(assets.picture, new Vector3(0f, 0f, 0.032f), new Vector3(0.68f, 0.48f, 0.006f), 0f);
            AddToWall("picture", "Picture", mesh, Space(-0.38f, 0.38f, -0.28f, 0.28f, 0f, 0.04f));
        }

        void WallScreen()
        {
            var mesh = new MeshBuilder();
            mesh.Box(assets.console, new Vector3(0f, 0f, 0.025f), new Vector3(1.2f, 0.7f, 0.05f), 0.015f);
            mesh.Box(assets.screen, new Vector3(0f, 0f, 0.052f), new Vector3(1.12f, 0.62f, 0.006f), 0f);
            Chart(mesh, new Vector3(0.12f, -0.04f, 0.057f), 0.8f, 0.4f);
            mesh.Box(assets.accent, new Vector3(-0.44f, 0f, 0.057f), new Vector3(0.12f, 0.46f, 0.004f), 0f);
            AddToWall("wallscreen", "Wall screen", mesh, Space(-0.6f, 0.6f, -0.35f, 0.35f, 0f, 0.07f));
        }

        void WallLight()
        {
            var mesh = new MeshBuilder();
            mesh.Box(assets.accent, new Vector3(0f, 0f, 0.012f), new Vector3(0.16f, 0.4f, 0.024f), 0.01f);
            mesh.Box(assets.lampGlow, new Vector3(0f, 0f, 0.05f), new Vector3(0.09f, 0.3f, 0.06f), 0.025f);
            Fitting fitting = AddToWall("walllight", "Wall light", mesh, Space(-0.08f, 0.08f, -0.2f, 0.2f, 0f, 0.09f));
            PointLight(fitting.transform, "Light", new Vector3(0f, 0f, 0.25f), LampColor, 0.45f, 2.6f);
        }

        void Switch()
        {
            var mesh = new MeshBuilder();
            mesh.Box(assets.accent, new Vector3(0f, 0f, 0.012f), new Vector3(0.18f, 0.26f, 0.024f), 0.008f);
            mesh.Box(assets.console, new Vector3(0f, 0f, 0.026f), new Vector3(0.14f, 0.2f, 0.02f), 0.006f);
            mesh.Box(assets.lampGlow, new Vector3(0f, 0.03f, 0.038f), new Vector3(0.06f, 0.07f, 0.01f), 0f);
            Fitting fitting = AddToWall("lightswitch", "Light switch", mesh, Space(-0.1f, 0.1f, -0.14f, 0.14f, 0f, 0.05f));
            var control = fitting.gameObject.AddComponent<LightSwitch>();
            control.structure = Structure;
            control.sound = Sound(fitting.transform, "Audio/click.wav", 0.5f, 1f);
        }

        void Clock()
        {
            var mesh = new MeshBuilder();
            mesh.Cylinder(assets.wall, Vector3.zero, new Vector3(0f, 0f, 0.03f), 0.18f, 0.18f, 36);
            mesh.Torus(assets.accent, new Vector3(0f, 0f, 0.03f), Vector3.forward, 0.18f, 0.014f, 36, 8);
            for (int i = 0; i < 12; i++)
            {
                Quaternion hour = Quaternion.Euler(0f, 0f, i * 30f);
                mesh.Box(assets.console, hour * new Vector3(0f, 0.145f, 0f) + Vector3.forward * 0.032f, new Vector3(0.01f, 0.03f, 0.004f), hour, 0f);
            }
            foreach (var (angle, length, width) in new[] { (60f, 0.085f, 0.014f), (-60f, 0.125f, 0.01f) })
            {
                Quaternion hand = Quaternion.Euler(0f, 0f, angle);
                mesh.Box(assets.console, hand * new Vector3(0f, length * 0.45f, 0f) + Vector3.forward * 0.036f, new Vector3(width, length, 0.004f), hand, 0f);
            }
            AddToWall("clock", "Clock", mesh, Space(-0.2f, 0.2f, -0.2f, 0.2f, 0f, 0.05f));
        }

        void ToolBoard()
        {
            var mesh = new MeshBuilder();
            mesh.Box(assets.wallDark, new Vector3(0f, 0f, 0.012f), new Vector3(1f, 0.6f, 0.024f), 0.01f);
            mesh.Box(assets.trim, new Vector3(0f, -0.27f, 0.045f), new Vector3(0.96f, 0.02f, 0.07f), 0.005f);
            for (int i = 0; i < 6; i++)
            {
                float x = -0.4f + i * 0.16f, length = 0.26f + i % 3 * 0.05f;
                var top = new Vector3(x, 0.2f, 0.045f);
                mesh.Box(assets.accent, top - Vector3.up * (length * 0.22f), new Vector3(0.035f, length * 0.45f, 0.03f), 0.01f);
                mesh.Cylinder(assets.trim, top - Vector3.up * (length * 0.44f), top - Vector3.up * length, 0.009f, 0.009f, 8);
                mesh.Box(assets.trim, top - Vector3.up * length, new Vector3(i % 2 == 0 ? 0.07f : 0.03f, 0.045f, 0.02f), 0.006f);
            }
            AddToWall("toolboard", "Tool board", mesh, Space(-0.5f, 0.5f, -0.3f, 0.3f, 0f, 0.085f));
        }
    }
}

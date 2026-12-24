using UnityEngine;

namespace SpaceGame.EditorTools
{
    /// <summary>The three stations: what their rooms are, what is in them and what happened there.</summary>
    public sealed partial class DerelictBuilder
    {
        // ---------------------------------------------------------------- Meridian

        /// <summary>A small radio relay near the start. One power cell is missing.</summary>
        public void BuildRelay(CelestialBody site, Vector3 position, Quaternion rotation)
        {
            Begin("Meridian", site, position, rotation, assets.relayStyle, 21);
            Room dock = AddRoom("Dock", -1.5f, 1.5f, 0.25f, 3.75f, 2.65f);
            Room hub = AddRoom("Hub", -4f, 4f, 4.25f, 11.25f, 3f);
            Room quarters = AddRoom("Quarters", -9.5f, -4.5f, 4.75f, 10.75f, 2.65f);
            Room power = AddRoom("Generator", 4.5f, 9.5f, 4.75f, 10.75f, 3f);
            Room receiver = AddRoom("Receiver", -3.5f, 3.5f, 11.75f, 17.75f, 3f);
            Port(dock);
            Connect(dock, hub, 0f, Passage.Open);
            Connect(hub, quarters, 7.4f, Passage.Open);
            Connect(hub, power, 7.4f, Passage.Open);
            Connect(hub, receiver, 0f, Passage.Sealed);

            // Dock
            Furnish("locker", dock[Side.Left], 2.1f);
            Log(dock[Side.Right], 2.4f, "MERIDIAN RELAY, DAY 211",
                "Everybody to the shuttle. I took a cell out of the generator and hid it with my things, so that nobody can switch the receiver on again.\n\nCommander Okoro");
            EmergencyLamp(dock[Side.Left], 3.2f);
            Lamp(dock, 0f, 2f);
            Litter(dock, 4);

            // Hub, with a column in the middle
            massive.Cylinder(style.dark, new Vector3(0f, 0f, 7.75f), new Vector3(0f, 0.9f, 7.75f), 0.75f, 0.6f, 16);
            massive.Cylinder(style.wall, new Vector3(0f, 0.9f, 7.75f), new Vector3(0f, 3f, 7.75f), 0.42f, 0.42f, 20, false);
            massive.Cylinder(style.dark, new Vector3(0f, 2.5f, 7.75f), new Vector3(0f, 3f, 7.75f), 0.5f, 0.75f, 16);
            foreach (float y in new[] { 1.2f, 2.2f }) massive.Torus(style.accent, new Vector3(0f, y, 7.75f), Vector3.up, 0.43f, 0.035f, 28, 8);
            Furnish("galley", hub[Side.Back], -2.7f);
            Furnish("sofa", hub[Side.Front], -2.5f);
            Furnish("servers", hub[Side.Front], 2.6f);
            Furnish("planter", hub[Side.Right], 10.3f);
            LooseFurniture(hub, "chair", new Vector3(-2.2f, 1.1f, 6.6f));
            LooseFurniture(hub, "chair", new Vector3(2.4f, 1.5f, 9.4f));
            Screen(hub[Side.Back].At(hub[Side.Back].U(2.5f), 1.55f, 0.04f), Quaternion.identity, new Vector2(1.1f, 0.62f), new Color(0.3f, 0.8f, 1f));
            OpenPanel(hub[Side.Left], 9.7f, 1.7f, 0.7f, 0.5f);
            EmergencyLamp(hub[Side.Front], 1.1f);
            EmergencyLamp(hub[Side.Left], 5.1f);
            Lamp(hub, -2.3f, 7.75f);
            Lamp(hub, 2.3f, 7.75f, true);
            Litter(hub, 14);

            // Quarters, where the cell is
            Furnish("bunks", quarters[Side.Left], 6.4f);
            Furnish("bunks", quarters[Side.Left], 9.1f);
            Furnish("locker", quarters[Side.Front], -8.6f);
            Furnish("locker", quarters[Side.Front], -7.6f);
            Furnish("desk", quarters[Side.Back], -6f);
            LooseFurniture(quarters, "stool", new Vector3(-6.2f, 1.6f, 6.4f));
            Log(quarters[Side.Back], -7.4f, "PRIVATE, DAY 204",
                "It comes every eleven hours, always from the black hole and always the same rhythm. Ines says it is noise.\n\nNoise does not know the name of my daughter.");
            PlaceCell(new Vector3(-7.2f, 1.75f, 9.7f));
            Lamp(quarters, -7f, 7.75f);
            Litter(quarters, 10);

            // Generator
            PlaceGenerator(new Vector3(7.4f, 0f, 7.75f), 90f, 1);
            Furnish("tanks", power[Side.Back], 8.4f);
            Furnish("barrel", power[Side.Front], 8.9f);
            Furnish("barrel", power[Side.Front], 8.1f);
            PlaceOxygen(power[Side.Front], 5.6f);
            OpenPanel(power[Side.Back], 6f, 1.6f, 0.6f, 0.7f);
            EmergencyLamp(power[Side.Right], 9.6f);
            Lamp(power, 5.8f, 7.75f, false, true);
            Litter(power, 6);

            // Receiver, the sealed room
            Window(receiver[Side.Front], 0f, 5.2f, 0.7f, 2.35f, 2);
            Furnish("workstation", receiver[Side.Left], 14.75f);
            Furnish("workstation", receiver[Side.Right], 13.4f);
            Furnish("servers", receiver[Side.Right], 16f);
            Screen(receiver[Side.Left].At(receiver[Side.Left].U(16.7f), 1.6f, 0.04f), receiver[Side.Left].turn, new Vector2(1.2f, 0.7f), new Color(0.35f, 1f, 0.6f));
            Log(receiver[Side.Back], 1.6f, "RECEIVER, LAST ENTRY",
                "We answered. Eleven hours later our own voices came back, talking about things we had not said yet.\n\nThere is somebody in that hole, and they have all the time in the world.");
            PlaceSalvage(new Vector3(-1.1f, 0f, 16.4f), 180f, Upgrade.OxygenTank);
            Lamp(receiver, 0f, 13.6f);
            Lamp(receiver, 0f, 16f, true);
            Litter(receiver, 6);

            // Outside: a mast with a dish, and what is left of the solar panels
            var foot = new Vector3(0f, 3.3f, 7.75f);
            Truss(foot, foot + Vector3.up * 11f, 0.9f);
            Dish(foot + new Vector3(0f, 12.4f, 0f), Quaternion.Euler(-35f, 12f, 0f), 4.2f);
            Boom(new Vector3(-9.7f, 1.4f, 7.75f), Vector3.left, 13f);
            SolarWing(new Vector3(-13.2f, 1.4f, 7.75f), Quaternion.Euler(0f, 0f, 0f), 4, 0);
            Boom(new Vector3(9.7f, 1.4f, 7.75f), Vector3.right, 5f);
            SolarWing(new Vector3(17.4f, -0.4f, 8.6f), Quaternion.Euler(12f, 14f, -38f), 3, 2);
            shell.Cylinder(style.hull, new Vector3(-2.6f, -2.2f, 10f), new Vector3(2.6f, -2.2f, 10f), 1.3f, 1.3f, 24);
            shell.Cylinder(style.hull, new Vector3(-2.6f, -2.2f, 6.4f), new Vector3(2.6f, -2.2f, 6.4f), 1.3f, 1.3f, 24);
            RoomObstacles();
            Obstacle(new Vector3(0f, 9f, 7.75f), 2.5f);
            Obstacle(new Vector3(0f, 14.5f, 7.75f), 4.5f);
            foreach (float x in new[] { -21f, -16.5f, 15f, 19f }) Obstacle(new Vector3(x, 1f, 7.75f), 3.6f);
            Debris(new Vector3(20f, -6f, 16f), 9f, 14);
            Finish(site, new Vector3(0f, 4f, 9f), 24f);
        }

        // ---------------------------------------------------------------- Kessler

        /// <summary>A refinery above the rings of Goliath, with a hole in it. Two power cells are missing.</summary>
        public void BuildRefinery(CelestialBody site, Vector3 position, Quaternion rotation)
        {
            Begin("Kessler Refinery", site, position, rotation, assets.refineryStyle, 34);
            Room dock = AddRoom("Dock", -1.5f, 1.5f, 0.25f, 3.75f, 2.65f);
            Room corridor = AddRoom("Corridor", -1.5f, 1.5f, 4.25f, 18.25f, 2.65f);
            Room hall = AddRoom("Ice melter", -12f, -2f, 5.25f, 15.25f, 7.5f);
            Room bay = AddRoom("Cargo bay", 2f, 10f, 4.25f, 11.25f, 3.6f);
            Room control = AddRoom("Control room", 2f, 9f, 11.75f, 17.25f, 2.9f);
            Room power = AddRoom("Generator", -3.5f, 3.5f, 18.75f, 24.75f, 3.2f);
            Port(dock);
            Connect(dock, corridor, 0f, Passage.Open);
            Connect(corridor, hall, 11f, Passage.Open);
            Connect(corridor, bay, 7.2f, Passage.Bulkhead);
            Connect(corridor, control, 14.6f, Passage.Sealed);
            Connect(corridor, power, 0f, Passage.Open);

            // Dock
            Furnish("locker", dock[Side.Right], 1.2f);
            Furnish("locker", dock[Side.Right], 2.2f);
            EmergencyLamp(dock[Side.Left], 2f);
            Lamp(dock, 0f, 2f, true);
            Litter(dock, 4);

            // Corridor
            Log(corridor[Side.Right], 9.6f, "SHIFT REPORT 1180",
                "A piece of the rings no bigger than a fist went through the cargo bay. We pulled two cells before the generator could burn.\n\nOne is still in the bay. The other got away from me in the melter and went up to the ceiling.");
            Furnish("barrel", corridor[Side.Left], 5.2f);
            Furnish("crate", corridor[Side.Right], 17.5f);
            OpenPanel(corridor[Side.Left], 14.2f, 1.6f, 0.8f, 0.6f);
            OpenPanel(corridor[Side.Right], 5.4f, 1.8f, 0.5f, 0.5f);
            EmergencyLamp(corridor[Side.Left], 8.4f);
            EmergencyLamp(corridor[Side.Right], 16.4f);
            Lamp(corridor, 0f, 6.5f, false, true);
            Lamp(corridor, 0f, 11.2f, true, true);
            Lamp(corridor, 0f, 16f, false, true);
            Litter(corridor, 10);

            // Ice melter: two big tanks, and a walkway high above the floor
            foreach (float z in new[] { 7.9f, 12.6f })
            {
                var tank = new Vector3(-9.6f, 0f, z);
                massive.Cylinder(style.dark, tank, tank + Vector3.up * 0.5f, 1.75f, 1.65f, 24);
                massive.Cylinder(style.wall, tank + Vector3.up * 0.5f, tank + Vector3.up * 5f, 1.5f, 1.5f, 28, false);
                massive.Cylinder(style.wall, tank + Vector3.up * 5f, tank + Vector3.up * 5.8f, 1.5f, 0.6f, 28);
                massive.Cylinder(assets.trim, tank + Vector3.up * 5.8f, tank + Vector3.up * 7.5f, 0.3f, 0.3f, 16, false);
                foreach (float y in new[] { 1.4f, 2.9f, 4.4f }) massive.Torus(style.accent, tank + Vector3.up * y, Vector3.up, 1.52f, 0.06f, 40, 8);
            }
            Catwalk(-5.6f, 5.35f, 15.15f, 4f);
            massive.Cylinder(style.accent, new Vector3(-8.2f, 1f, 7.9f), new Vector3(-4.6f, 1f, 7.9f), 0.16f, 0.16f, 14);
            massive.Cylinder(style.accent, new Vector3(-4.6f, 1.16f, 7.9f), new Vector3(-4.6f, 0f, 7.9f), 0.17f, 0.17f, 14);
            massive.Cylinder(assets.trim, new Vector3(-8.1f, 1.45f, 12.6f), new Vector3(-6f, 1.45f, 12.6f), 0.12f, 0.12f, 14);
            massive.Cylinder(assets.trim, new Vector3(-6f, 1.45f, 12.6f), new Vector3(-6f, 0f, 12.6f), 0.12f, 0.12f, 14);
            Furnish("workstation", hall[Side.Front], -4f);
            Furnish("barrel", hall[Side.Back], -2.9f);
            Furnish("barrel", hall[Side.Back], -3.7f);
            Furnish("crate", hall[Side.Back], -6.3f);
            PlaceCell(new Vector3(-7f, 6.5f, 10.2f));
            EmergencyLamp(hall[Side.Right], 9.6f, 2.2f);
            EmergencyLamp(hall[Side.Left], 10.2f, 5f);
            Lamp(hall, -4f, 7.8f, false, true);
            Lamp(hall, -4f, 12.6f, false, true);
            Lamp(hall, -8f, 10.2f, true, true);
            Litter(hall, 22);

            // Cargo bay, open to space
            Breach(bay[Side.Right], 7.6f, 3.6f, 0.7f, 2.9f);
            Furnish("shelves", bay[Side.Front], 3.4f);
            Furnish("shelves", bay[Side.Front], 4.8f);
            Furnish("crate", bay[Side.Front], 9.3f);
            LooseFurniture(bay, "crate", new Vector3(4.6f, 1.2f, 6f));
            LooseFurniture(bay, "crate", new Vector3(6.4f, 2.3f, 9f));
            LooseFurniture(bay, "crate", new Vector3(8.2f, 0.9f, 5.6f));
            LooseFurniture(bay, "barrel", new Vector3(7.4f, 1.6f, 7f));
            OpenPanel(bay[Side.Back], 8.6f, 1.7f, 0.9f, 0.7f);
            PlaceCell(new Vector3(8.4f, 2.1f, 8.6f));
            EmergencyLamp(bay[Side.Left], 9.4f);
            Litter(bay, 16);

            // Generator
            PlaceGenerator(new Vector3(0f, 0f, 22.2f), 0f, 2);
            Furnish("tanks", power[Side.Left], 21f);
            Furnish("tanks", power[Side.Right], 21f);
            PlaceOxygen(power[Side.Back], 2.2f);
            Log(power[Side.Back], -1.6f, "BEFORE YOU START IT",
                "As soon as there is power, the bulkhead to the cargo bay shuts and stays shut.\n\nBe on this side of it.");
            EmergencyLamp(power[Side.Front], 0f);
            Lamp(power, 0f, 20f);
            Lamp(power, 0f, 23.8f);
            Litter(power, 6);

            // Control room, the sealed one, with a view of the rings
            Window(control[Side.Right], 14.5f, 4.2f, 0.75f, 2.3f, 2);
            Furnish("workstation", control[Side.Front], 4.2f);
            Furnish("workstation", control[Side.Front], 6.4f);
            Furnish("sofa", control[Side.Back], 6.6f);
            Screen(control[Side.Back].At(control[Side.Back].U(4f), 1.6f, 0.04f), Quaternion.identity, new Vector2(1.2f, 0.7f), new Color(1f, 0.62f, 0.2f), true);
            Log(control[Side.Left], 13f, "TO WHOEVER COMES NEXT",
                "The company stopped answering weeks ago. The ice is worth nothing now, but the view still is.\n\nSit down for a while. And take the battery, it is a good one.");
            PlaceSalvage(new Vector3(3.4f, 0f, 16.5f), 90f, Upgrade.DroneBattery);
            Lamp(control, 4f, 14.5f, false, true);
            Lamp(control, 7f, 14.5f, false, true);
            Litter(control, 8);

            // Outside: tanks, pipes, a crane that dropped its load, and a chimney
            foreach (var (x, y, z, radius) in new[] { (-17f, 3.8f, 6.6f, 3.6f), (-17f, 3.8f, 14f, 3.6f), (-9f, 3.4f, 21f, 3.2f) })
            {
                var middle = new Vector3(x, y, z);
                Ball(middle, radius);
                shell.Torus(style.accent, middle, Vector3.up, radius + 0.05f, 0.12f, 48, 8);
                shell.Cylinder(assets.trim, middle, new Vector3(Mathf.Max(x, -12.15f), y, Mathf.Min(z, 15.4f)), 0.4f, 0.4f, 14, false);
                Obstacle(middle, radius + 0.3f);
            }
            Truss(new Vector3(-6f, 7.8f, 10f), new Vector3(-6f, 20f, 10f), 1.2f);
            Truss(new Vector3(-6f, 19f, 10f), new Vector3(17f, 21.5f, 13f), 0.9f);
            shell.Cylinder(assets.console, new Vector3(14f, 21.1f, 12.6f), new Vector3(14.8f, 9.5f, 13.4f), 0.04f, 0.04f, 6);
            shell.Transform = Matrix4x4.TRS(new Vector3(14.8f, 7.9f, 13.4f), Quaternion.Euler(14f, 33f, 9f), Vector3.one);
            shell.Box(style.accent, Vector3.zero, new Vector3(6f, 2.6f, 2.5f), 0.08f);
            for (int i = 0; i < 9; i++) shell.Box(style.hullDark, new Vector3(-2.7f + i * 0.675f, 0f, 0f), new Vector3(0.12f, 2.68f, 2.58f), 0.03f);
            shell.Transform = Matrix4x4.identity;
            shell.Cylinder(style.hullDark, new Vector3(-10f, 7.8f, 12.6f), new Vector3(-10f, 14f, 12.6f), 0.7f, 0.5f, 18);
            shell.Cylinder(style.hull, new Vector3(5.5f, 3.4f, 14.5f), new Vector3(5.5f, 5.2f, 14.5f), 1.4f, 1.1f, 20);
            RoomObstacles();
            Obstacle(new Vector3(-6f, 12f, 10f), 2.5f);
            Obstacle(new Vector3(-6f, 18f, 10f), 3f);
            for (int i = 0; i < 5; i++) Obstacle(new Vector3(-2f + i * 4.5f, 20f + i * 0.4f, 11f), 2.4f);
            Obstacle(new Vector3(14.8f, 8f, 13.4f), 3.6f);
            Debris(new Vector3(19f, 0f, 8f), 9f, 26);
            Finish(site, new Vector3(-1f, 7f, 12.5f), 29f);
        }

        // ---------------------------------------------------------------- Vesper

        /// <summary>An observatory that looks into the black hole. All three power cells are missing.</summary>
        public void BuildObservatory(CelestialBody site, Vector3 position, Quaternion rotation)
        {
            Begin("Vesper Observatory", site, position, rotation, assets.observatoryStyle, 55);
            Room dock = AddRoom("Dock", -1.5f, 1.5f, 0.25f, 3.75f, 2.65f);
            Room foyer = AddRoom("Foyer", -3.5f, 3.5f, 4.25f, 9.25f, 3f);
            Room quarters = AddRoom("Quarters", -9.5f, -4f, 4.25f, 9.25f, 2.65f);
            Room garden = AddRoom("Garden", 4f, 9.5f, 4.25f, 9.25f, 3f);
            Room library = AddRoom("Library", -3.5f, 3.5f, 9.75f, 15.75f, 3f);
            Room power = AddRoom("Generator", -9.5f, -4f, 9.75f, 15.75f, 3f);
            Room lab = AddRoom("Laboratory", 4f, 9.5f, 9.75f, 15.75f, 2.8f);
            Room deck = AddRoom("Observation deck", -6f, 6f, 16.25f, 25.25f, 5f);
            Port(dock);
            Connect(dock, foyer, 0f, Passage.Open);
            Connect(foyer, quarters, 6.7f, Passage.Open);
            Connect(foyer, garden, 6.7f, Passage.Open);
            Connect(foyer, library, 0f, Passage.Open);
            Connect(library, power, 13.6f, Passage.Open);
            Connect(library, lab, 13.6f, Passage.Open);
            Connect(garden, lab, 6.7f, Passage.Open);
            Connect(library, deck, 0f, Passage.Sealed);

            // Dock and foyer
            Furnish("locker", dock[Side.Left], 2f);
            EmergencyLamp(dock[Side.Right], 2f);
            Lamp(dock, 0f, 2f);
            Litter(dock, 3);
            Log(foyer[Side.Back], 2.4f, "WELCOME TO VESPER",
                "Time runs slower this close to the hole. Your year here is almost two at home, so write your letters early.\n\nThe night shift asks for quiet before noon.");
            Furnish("holotable", new Vector3(-1.9f, 0f, 8f), 0f);
            Furnish("sofa", foyer[Side.Front], 2.3f);
            Furnish("tallplant", new Vector3(3f, 0f, 4.8f), 0f);
            Furnish("tallplant", new Vector3(-3f, 0f, 4.8f), 0f);
            EmergencyLamp(foyer[Side.Front], 1.1f);
            Lamp(foyer, 0f, 6.7f, false, true);
            Litter(foyer, 8);

            // Quarters
            Furnish("bunks", quarters[Side.Left], 5.6f);
            Furnish("bunks", quarters[Side.Left], 8f);
            Furnish("desk", quarters[Side.Back], -5.6f);
            Furnish("locker", quarters[Side.Front], -5f);
            LooseFurniture(quarters, "chair", new Vector3(-6.4f, 1.3f, 7.4f));
            PlaceCell(new Vector3(-7.6f, 2.05f, 5.3f));
            OpenPanel(quarters[Side.Front], -7.4f, 1.6f, 0.7f, 0.6f);
            Lamp(quarters, -6.7f, 6.7f);
            Litter(quarters, 10);

            // Garden. Nobody has watered it.
            Furnish("growrack", garden[Side.Right], 5.4f);
            Furnish("growrack", garden[Side.Right], 7.9f);
            Furnish("planter", garden[Side.Back], 5.2f);
            Furnish("planter", garden[Side.Back], 7.2f);
            Furnish("tallplant", new Vector3(4.6f, 0f, 8.7f), 0f);
            PlaceCell(new Vector3(8f, 0.8f, 6.7f));
            EmergencyLamp(garden[Side.Front], 8.6f);
            Lamp(garden, 5.6f, 6.7f, false, true);
            Lamp(garden, 7.8f, 6.7f, true, true);
            Litter(garden, 8);

            // Library
            foreach (float x in new[] { -2.7f, -1.45f, 1.45f, 2.7f }) Furnish("shelves", library[Side.Back], x);
            Furnish("shelves", library[Side.Left], 11f);
            Furnish("shelves", library[Side.Right], 11f);
            Furnish("table", new Vector3(-1.4f, 0f, 12.8f), 0f);
            LooseFurniture(library, "chair", new Vector3(0.9f, 1.4f, 12.2f));
            Log(library[Side.Front], 2.2f, "SHELF FOUR",
                "The same books keep falling out of it. Tomas put them back and wrote down their first letters every time.\n\nS, T, A, Y. He has stopped sleeping.");
            EmergencyLamp(library[Side.Front], -1.4f);
            Lamp(library, 0f, 11.4f);
            Lamp(library, 0f, 14.2f, true);
            Litter(library, 24);

            // Generator
            PlaceGenerator(new Vector3(-7f, 0f, 12.6f), -90f, 3);
            Furnish("tanks", power[Side.Back], -8f);
            Furnish("servers", power[Side.Front], -8.4f);
            PlaceOxygen(power[Side.Front], -5f);
            EmergencyLamp(power[Side.Left], 14.9f);
            Lamp(power, -5.2f, 12.6f, false, true);
            Litter(power, 5);

            // Laboratory
            Furnish("workstation", lab[Side.Right], 11.4f);
            Furnish("workstation", lab[Side.Right], 13.6f);
            Furnish("counter", lab[Side.Front], 6.8f);
            Furnish("servers", lab[Side.Front], 8.8f);
            LooseFurniture(lab, "stool", new Vector3(6.2f, 1.7f, 11.6f));
            Log(lab[Side.Left], 11.6f, "DR. ADEYEMI, NIGHT 900",
                "The dark in the middle is not empty. Behind the last light there are lines that cross at right angles, in every direction, for as far as I can see.\n\nThey look like shelves.");
            PlaceCell(new Vector3(8f, 2.1f, 14.6f));
            Screen(lab[Side.Back].At(lab[Side.Back].U(8.4f), 1.55f, 0.04f), Quaternion.identity, new Vector2(1f, 0.6f), new Color(0.6f, 0.7f, 1f), true);
            Lamp(lab, 6.2f, 12.6f);
            Litter(lab, 9);

            // Observation deck, the sealed room, in front of the black hole
            Window(deck[Side.Front], 0f, 10.4f, 0.5f, 4.35f, 3);
            Window(deck[Side.Left], 21.5f, 5.4f, 0.9f, 3.9f, 1);
            Window(deck[Side.Right], 21.5f, 5.4f, 0.9f, 3.9f, 1);
            Telescope(new Vector3(2.9f, 0f, 21.4f));
            Furnish("armchair", new Vector3(-1.2f, 0f, 20.6f), 0f);
            Furnish("armchair", new Vector3(-2.7f, 0f, 20.6f), 0f);
            Furnish("desk", deck[Side.Back], 4.2f);
            Log(deck[Side.Back], -2.2f, "LAST NOTE",
                "The others went home. I am taking the small ship and the long way down.\n\nIf you come after me: do not fight it. It lets you out again.");
            PlaceSalvage(new Vector3(-4.6f, 0f, 17.4f), 45f, Upgrade.LongTether);
            Lamp(deck, -2.6f, 18.4f);
            Lamp(deck, 2.6f, 18.4f);
            Litter(deck, 10);

            // Outside: what is left of the ring that once turned around it, and a dish on the roof
            var hub = new Vector3(0f, 1.4f, 12.75f);
            const float ring = 21f;
            Ring(hub, ring, 1.5f, -28f, 104f);
            Ring(hub, ring, 1.5f, 128f, 197f);
            Ring(hub, ring, 1.5f, 218f, 288f);
            foreach (float angle in new[] { 25f, 152f, 262f })
            {
                Vector3 outward = Quaternion.Euler(0f, 0f, angle) * Vector3.right;
                Truss(hub + outward * (Mathf.Abs(outward.x) > 0.8f ? 9.5f : 4.6f), hub + outward * (ring - 1.2f), 0.8f);
                for (float r = 8f; r < 20f; r += 3f) Obstacle(hub + outward * r, 1.8f);
            }
            Truss(new Vector3(-6.7f, 3.3f, 12.5f), new Vector3(-6.7f, 6f, 12.5f), 0.7f);
            Dish(new Vector3(-6.7f, 7.2f, 12.5f), Quaternion.Euler(-18f, 8f, 0f), 2.6f);
            shell.Cylinder(style.hull, new Vector3(6.7f, 3.1f, 12.7f), new Vector3(6.7f, 4.3f, 12.7f), 1.9f, 1.9f, 28);
            shell.Transform = Matrix4x4.TRS(new Vector3(6.7f, 5f, 12.7f), Quaternion.Euler(-28f, 0f, 0f), Vector3.one);
            shell.Cylinder(style.hullDark, new Vector3(0f, 0f, -1.4f), new Vector3(0f, 0f, 3f), 1.1f, 1.2f, 28);
            shell.Cylinder(assets.trim, new Vector3(0f, 0f, 2.6f), new Vector3(0f, 0f, 3.1f), 1.28f, 1.28f, 28, false);
            shell.Transform = Matrix4x4.identity;
            RoomObstacles();
            Obstacle(new Vector3(-6.7f, 7f, 12.5f), 2.8f);
            Obstacle(new Vector3(6.7f, 5f, 12.7f), 2.8f);
            Debris(new Vector3(-9f, 21f, 14f), 8f, 16);
            Finish(site, new Vector3(0f, 1.4f, 12.75f), 25f);
        }

        // ---------------------------------------------------------------- Larger things inside

        /// <summary>Along Z, held up by posts, with a railing on both sides.</summary>
        void Catwalk(float x, float back, float front, float y)
        {
            const float half = 0.7f;
            float length = front - back, middle = (back + front) * 0.5f;
            massive.Box(style.dark, new Vector3(x, y - 0.05f, middle), new Vector3(half * 2f, 0.1f, length), 0.02f);
            foreach (float side in new[] { -half, half })
            {
                massive.Box(style.accent, new Vector3(x + side, y, middle), new Vector3(0.07f, 0.18f, length), 0.015f);
                foreach (float rail in new[] { 0.55f, 1.05f })
                    massive.Cylinder(assets.trim, new Vector3(x + side, y + rail, back), new Vector3(x + side, y + rail, front), 0.025f, 0.025f, 8, false);
                for (int i = 0; i <= 6; i++)
                {
                    float z = Mathf.Lerp(back + 0.05f, front - 0.05f, i / 6f);
                    massive.Cylinder(assets.trim, new Vector3(x + side, y, z), new Vector3(x + side, y + 1.05f, z), 0.025f, 0.025f, 8, false);
                    if (i % 3 == 0) massive.Box(style.dark, new Vector3(x + side, y * 0.5f, z), new Vector3(0.12f, y, 0.12f), 0.02f);
                }
            }
        }

        /// <summary>Points out of the window ahead.</summary>
        void Telescope(Vector3 foot)
        {
            massive.Cylinder(style.dark, foot, foot + Vector3.up * 0.25f, 1f, 0.9f, 24);
            massive.Cylinder(assets.trim, foot + Vector3.up * 0.25f, foot + Vector3.up * 1.3f, 0.3f, 0.24f, 20);
            foreach (float x in new[] { -0.52f, 0.52f }) massive.Box(style.dark, foot + new Vector3(x, 1.6f, 0f), new Vector3(0.12f, 0.95f, 0.5f), 0.03f);
            massive.Box(style.dark, foot + new Vector3(0f, 1.24f, 0f), new Vector3(1.16f, 0.14f, 0.5f), 0.03f);
            massive.Transform = Matrix4x4.TRS(foot + Vector3.up * 1.85f, Quaternion.Euler(-9f, 0f, 0f), Vector3.one);
            massive.Cylinder(style.wall, Vector3.back * 1.1f, Vector3.forward * 1.9f, 0.38f, 0.42f, 28);
            massive.Cylinder(style.accent, Vector3.forward * 1.75f, Vector3.forward * 2f, 0.47f, 0.47f, 28, false);
            massive.Cylinder(assets.deadScreen, Vector3.forward * 1.9f, Vector3.forward * 1.95f, 0.4f, 0.4f, 28);
            massive.Cylinder(style.accent, Vector3.back * 0.2f, Vector3.forward * 0.2f, 0.44f, 0.44f, 28);
            massive.Cylinder(assets.trim, Vector3.back * 1.1f, Vector3.back * 1.45f, 0.16f, 0.1f, 18);
            massive.Cylinder(assets.console, Vector3.back * 1.45f, Vector3.back * 1.58f, 0.07f, 0.085f, 16);
            massive.Cylinder(assets.trim, new Vector3(0.3f, 0.45f, -0.9f), new Vector3(0.3f, 0.45f, 0.4f), 0.06f, 0.07f, 14);
            massive.Transform = Matrix4x4.identity;
        }

        // ---------------------------------------------------------------- Outside

        void Ball(Vector3 middle, float radius)
        {
            var outline = new Vector2[17];
            for (int i = 0; i < outline.Length; i++)
            {
                float angle = (i / 16f - 0.5f) * Mathf.PI;
                outline[i] = new Vector2(Mathf.Cos(angle) * radius, Mathf.Sin(angle) * radius);
            }
            shell.Transform = Matrix4x4.Translate(middle);
            shell.Revolve(style.hull, outline, 40);
            shell.Transform = Matrix4x4.identity;
        }

        /// <summary>Four rods with crosspieces.</summary>
        void Truss(Vector3 from, Vector3 to, float width)
        {
            Vector3 along = to - from;
            float length = along.magnitude, half = width * 0.5f;
            shell.Transform = Matrix4x4.TRS(from, Quaternion.LookRotation(along, Mathf.Abs(along.normalized.y) > 0.9f ? Vector3.forward : Vector3.up), Vector3.one);
            var corners = new[] { new Vector3(-half, -half, 0f), new Vector3(half, -half, 0f), new Vector3(half, half, 0f), new Vector3(-half, half, 0f) };
            int count = Mathf.Max(1, Mathf.RoundToInt(length / width));
            for (int i = 0; i < 4; i++)
            {
                Vector3 a = corners[i], b = corners[(i + 1) % 4];
                shell.Cylinder(assets.trim, a, a + Vector3.forward * length, 0.055f, 0.055f, 8);
                for (int j = 0; j < count; j++)
                {
                    float z0 = j * length / count, z1 = (j + 1) * length / count;
                    bool turned = (i + j) % 2 == 0;
                    shell.Cylinder(assets.trim, (turned ? a : b) + Vector3.forward * z0, (turned ? b : a) + Vector3.forward * z1, 0.03f, 0.03f, 6, false);
                }
            }
            shell.Transform = Matrix4x4.identity;
        }

        void Boom(Vector3 from, Vector3 direction, float length) => Truss(from, from + direction * length, 0.7f);

        /// <summary>A bowl that opens towards the front, with a few holes shot through its edge by dust.</summary>
        void Dish(Vector3 middle, Quaternion rotation, float radius)
        {
            shell.Transform = Matrix4x4.TRS(middle, rotation * Quaternion.Euler(90f, 0f, 0f), Vector3.one);
            const int sectors = 24, rings = 6;
            Vector3 At(int sector, int ring)
            {
                float r = radius * ring / rings, angle = sector * Mathf.PI * 2f / sectors;
                return new Vector3(Mathf.Cos(angle) * r, r * r / (radius * 2.4f), Mathf.Sin(angle) * r);
            }
            for (int i = 0; i < sectors; i++)
                for (int j = 0; j < rings; j++)
                {
                    if (j == rings - 1 && random.NextDouble() < 0.3 || j == rings - 2 && random.NextDouble() < 0.08) continue; // missing
                    Vector3 a = At(i, j), b = At(i + 1, j), c = At(i + 1, j + 1), d = At(i, j + 1);
                    Vector3[] points = j == 0 ? new[] { a, c, d } : new[] { a, b, c, d };
                    shell.Polygon(style.hull, points, Vector3.up);
                    shell.Polygon(style.hullDark, points, Vector3.down);
                }
            Vector3 focus = Vector3.up * (radius * 0.75f);
            for (int i = 0; i < 3; i++) shell.Cylinder(assets.trim, At(i * 8 + 1, 4), focus, 0.045f, 0.035f, 6, false);
            shell.Cylinder(style.hullDark, focus - Vector3.up * 0.15f, focus + Vector3.up * 0.3f, 0.22f, 0.15f, 14);
            shell.Cylinder(style.hullDark, Vector3.down * (radius * 0.35f), Vector3.up * 0.05f, radius * 0.12f, radius * 0.3f, 18);
            shell.Transform = Matrix4x4.identity;
        }

        /// <summary>Two rows of solar panels in front of a mast that runs along X.</summary>
        /// <param name="missing">How many panels have come off.</param>
        void SolarWing(Vector3 start, Quaternion rotation, int columns, int missing)
        {
            const float width = 2.3f, length = 3.6f;
            float side = Mathf.Sign(start.x);
            var frame = Matrix4x4.TRS(start, rotation, Vector3.one);
            for (int i = 0; i < columns; i++)
                foreach (float row in new[] { -1f, 1f })
                {
                    if (missing > 0 && i >= columns - missing && row > 0f) continue;
                    var middle = new Vector3(side * i * (width + 0.15f), 0f, row * (length * 0.5f + 0.5f));
                    bool bent = random.NextDouble() < 0.25;
                    shell.Transform = frame * Matrix4x4.TRS(middle, bent ? Quaternion.Euler(Range(-14f, 14f), 0f, Range(-20f, 20f)) : Quaternion.identity, Vector3.one);
                    shell.Box(assets.solarPanel, Vector3.zero, new Vector3(width, 0.05f, length), 0.01f);
                    foreach (float x in new[] { -0.5f, 0f, 0.5f }) shell.Box(assets.trim, new Vector3(x * width, 0f, 0f), new Vector3(0.05f, 0.075f, length), 0.01f);
                    for (int j = 0; j <= 4; j++) shell.Box(assets.trim, new Vector3(0f, 0f, (j / 4f - 0.5f) * length), new Vector3(width, 0.07f, 0.035f), 0.008f);
                }
            shell.Transform = frame;
            shell.Cylinder(assets.trim, new Vector3(-side * width, 0f, 0f), new Vector3(side * columns * width, 0f, 0f), 0.12f, 0.12f, 10);
            shell.Transform = Matrix4x4.identity;
        }

        /// <summary>A piece of a ring around the Z axis, torn off at both ends.</summary>
        void Ring(Vector3 middle, float radius, float tube, float from, float to)
        {
            const float step = 6f;
            int count = Mathf.RoundToInt((to - from) / step);
            for (int i = 0; i < count; i++)
            {
                Vector3 a = At(from + i * step), b = At(from + (i + 1) * step);
                bool end = i == 0 || i == count - 1;
                shell.Cylinder(i % 5 == 2 ? style.hullDark : style.hull, a, b, tube, tube, 18, end);
                if (i % 5 == 2) shell.Cylinder(style.accent, Vector3.Lerp(a, b, 0.4f), Vector3.Lerp(a, b, 0.6f), tube + 0.05f, tube + 0.05f, 18, false);
                if (i % 2 == 0) Obstacle((a + b) * 0.5f, tube + 0.7f);
                if (!end) continue;
                // Bent rods at the torn end
                Vector3 edge = i == 0 ? a : b, outward = (edge - (i == 0 ? b : a)).normalized;
                Quaternion around = Quaternion.LookRotation(outward);
                for (int j = 0; j < 8; j++)
                {
                    Vector3 root = edge + around * Quaternion.Euler(0f, 0f, j * 45f) * Vector3.right * (tube * 0.93f);
                    shell.Cylinder(assets.trim, root, root + outward * Range(0.4f, 1.5f) + SpaceMeshes.RandomDirection(random) * 0.3f, 0.07f, 0.04f, 6);
                }
            }

            Vector3 At(float angle) => middle + Quaternion.Euler(0f, 0f, angle) * Vector3.right * radius;
        }

        /// <summary>Pieces that have come off and turn slowly in the same place.</summary>
        void Debris(Vector3 middle, float spread, int count)
        {
            var shapes = new Mesh[3];
            var materials = new Material[3][];
            for (int i = 0; i < 3; i++)
            {
                var mesh = new MeshBuilder();
                mesh.Box(i == 0 ? style.hull : style.hullDark, Vector3.zero, new Vector3(1.4f - i * 0.3f, 0.07f, 1f + i * 0.4f), 0.02f);
                mesh.Box(assets.trim, new Vector3(0.1f, -0.07f, 0f), new Vector3(0.1f, 0.1f, 1.3f), Quaternion.Euler(0f, 20f * i, 7f), 0.02f);
                if (i > 0) mesh.Cylinder(style.accent, new Vector3(-0.3f, 0.05f, -0.5f), new Vector3(0.4f, 0.4f, 0.6f), 0.06f, 0.05f, 8);
                shapes[i] = assets.Store(mesh.ToMesh($"{station.label} Debris {i + 1}"));
                materials[i] = mesh.Materials;
            }
            for (int i = 0; i < count; i++)
            {
                Transform piece = ShipBuilder.Child(parts, "Debris");
                Vector3 place = middle + SpaceMeshes.RandomDirection(random) * (spread * Mathf.Pow((float)random.NextDouble(), 0.6f));
                place.z = Mathf.Max(place.z, 1.5f); // not in the way of the ship
                piece.localPosition = place;
                piece.localRotation = Quaternion.LookRotation(SpaceMeshes.RandomDirection(random));
                piece.localScale = Vector3.one * Range(0.35f, 1.3f);
                int shape = i % 3;
                piece.gameObject.AddComponent<MeshFilter>().sharedMesh = shapes[shape];
                piece.gameObject.AddComponent<MeshRenderer>().sharedMaterials = materials[shape];
                piece.gameObject.AddComponent<Spin>().degreesPerSecond = SpaceMeshes.RandomDirection(random) * Range(2f, 12f);
            }
        }
    }
}

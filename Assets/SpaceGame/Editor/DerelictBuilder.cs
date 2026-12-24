using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace SpaceGame.EditorTools
{
    /// <summary>The colours of an abandoned station. All of it has seen better days.</summary>
    public sealed class WornStyle
    {
        public Material wall, dark, floor, accent, fabric, hull, hullDark;
    }

    /// <summary>
    /// Builds the abandoned stations. Each is a few rectangular rooms on one floor, side by side with two walls in between.
    /// A station's own space starts at the docking port, on the floor: X to the right, Z into the station.
    /// Nothing sticks out behind the port, because that is where the ship is.
    /// This file has the walls. What is in the rooms is in DerelictBuilder.Things.cs, the stations are in DerelictBuilder.Stations.cs.
    /// </summary>
    public sealed partial class DerelictBuilder
    {
        const float Thick = 0.25f;  // each wall
        const float Slope = 0.45f;  // between the walls and the ceiling
        const float Under = 0.7f;   // under the floor
        const float DoorHalf = ShipBuilder.DoorWidth * 0.5f, DoorTop = ShipBuilder.DoorHeight;

        readonly AssetLibrary assets;
        readonly ShipBuilder ship;
        readonly Transform player;
        readonly Spacewalk spacewalk;
        readonly CameraRig cameraRig;
        readonly Hud hud;

        // The station that is being built
        Derelict station;
        WornStyle style;
        System.Random random;
        Transform parts, inside, solids, emergency;
        MeshBuilder walls, shell, glass, fixtures, massive;
        readonly List<StationLight> lights = new List<StationLight>();
        readonly List<Room> rooms = new List<Room>();

        public DerelictBuilder(AssetLibrary assets, ShipBuilder ship, Transform player, CameraRig cameraRig, Hud hud)
        {
            this.assets = assets;
            this.ship = ship;
            this.player = player;
            this.cameraRig = cameraRig;
            this.hud = hud;
            spacewalk = player.GetComponent<Spacewalk>();
        }

        /// <summary>One wall of a room, seen from inside. U runs along it from its middle, to the right.</summary>
        sealed class Wall
        {
            public Vector3 origin;
            public Quaternion turn; // Z points into the room
            public float half;      // of its length
            public readonly List<Rect> holes = new List<Rect>();

            /// <param name="place">Along the wall, as the X or Z of the station.</param>
            public float U(float place)
            {
                Vector3 along = turn * Vector3.right;
                return along.x * (place - origin.x) + along.z * (place - origin.z);
            }

            /// <param name="away">From the wall, into the room.</param>
            public Vector3 At(float u, float y, float away = 0f) => origin + turn * new Vector3(u, y, away);
            public Matrix4x4 Frame => Matrix4x4.TRS(origin, turn, Vector3.one);
        }

        /// <summary>The walls of a room, going round to the right.</summary>
        enum Side { Front, Right, Back, Left }

        sealed class Room
        {
            public string name;
            public float left, right, back, front, height;
            public readonly Wall[] walls = new Wall[4];

            public Vector3 Center => new Vector3((left + right) * 0.5f, height * 0.5f, (back + front) * 0.5f);
            public Vector3 Size => new Vector3(right - left, height, front - back);
            public Wall this[Side side] => walls[(int)side];
        }

        // ---------------------------------------------------------------- One station

        void Begin(string label, CelestialBody site, Vector3 position, Quaternion rotation, WornStyle look, int seed)
        {
            style = look;
            random = new System.Random(seed);
            Transform root = ShipBuilder.Child(site.transform, label);
            root.localPosition = position;
            root.localRotation = rotation;
            station = root.gameObject.AddComponent<Derelict>();
            station.label = label;
            station.ship = ship.Flight;
            station.port = ShipBuilder.Child(root, "Port");

            parts = ShipBuilder.Child(root, "Parts");
            inside = ShipBuilder.Child(parts, "Inside");
            solids = ShipBuilder.Child(inside, "Collision");
            emergency = ShipBuilder.Child(inside, "Emergency Lights");
            walls = new MeshBuilder();
            shell = new MeshBuilder();
            glass = new MeshBuilder();
            fixtures = new MeshBuilder();
            massive = new MeshBuilder();
            lights.Clear();
            rooms.Clear();
        }

        /// <param name="radius">Of a sphere around the station, with everything that sticks out (m).</param>
        void Finish(CelestialBody site, Vector3 middle, float radius)
        {
            foreach (Room room in rooms) Build(room);

            Renderer surface = ship.MeshObject(parts, "Walls", walls), hull = ship.MeshObject(parts, "Hull", shell);
            hull.shadowCastingMode = ShadowCastingMode.TwoSided;
            ShipBuilder.MeshSolid(solids, surface);
            ShipBuilder.MeshSolid(solids, hull);
            ship.MeshObject(inside, "Fixtures", fixtures);
            if (massive.Materials.Length > 0) ShipBuilder.MeshSolid(solids, ship.MeshObject(inside, "Installations", massive));
            if (glass.Materials.Length > 0) ShipBuilder.MeshSolid(solids, ship.Pane(parts, glass));

            station.inside = inside.gameObject;
            station.emergency = emergency.gameObject;
            station.lights = lights.ToArray();
            station.middle = ShipBuilder.Child(station.transform, "Middle");
            station.middle.localPosition = middle;
            station.size = radius;
            station.hum = ShipBuilder.Sound(inside, "Audio/station_loop.wav", 0f, 0f);
            station.hum.loop = true;
            station.groan = ShipBuilder.Sound(inside, "Audio/groan.wav", 1f, 0f);

            Bounds all = new Bounds(rooms[0].Center, rooms[0].Size);
            foreach (Room room in rooms) all.Encapsulate(new Bounds(room.Center, room.Size));
            var probe = ShipBuilder.Child(inside, "Reflections").gameObject.AddComponent<ReflectionProbe>();
            probe.transform.localPosition = rooms[1].Center;
            probe.mode = ReflectionProbeMode.Realtime;
            probe.refreshMode = ReflectionProbeRefreshMode.ViaScripting;
            probe.center = all.center - rooms[1].Center;
            probe.size = all.size + Vector3.one * 0.6f;
            probe.resolution = 128;
            probe.nearClipPlane = 0.05f;
            probe.farClipPlane = 50f;
            probe.intensity = 0.8f;
            station.reflections = probe;

            NavPoint nav = station.gameObject.AddComponent<NavPoint>();
            nav.label = station.label;
            nav.surfaceRadius = radius * 0.5f;
            nav.warpStop = 1650f; // it needs half of that to brake, and is then close enough to dock
            site.detailDistance = Mathf.Max(site.detailDistance, 60000f);
            site.details = site.details.Append(parts.gameObject).ToArray();
        }

        // ---------------------------------------------------------------- Rooms

        Room AddRoom(string name, float left, float right, float back, float front, float height)
        {
            var room = new Room { name = name, left = left, right = right, back = back, front = front, height = height };
            Vector3 middle = room.Center;
            room.walls[(int)Side.Front] = new Wall { origin = new Vector3(middle.x, 0f, front), turn = Quaternion.Euler(0f, 180f, 0f), half = (right - left) * 0.5f };
            room.walls[(int)Side.Back] = new Wall { origin = new Vector3(middle.x, 0f, back), turn = Quaternion.identity, half = (right - left) * 0.5f };
            room.walls[(int)Side.Left] = new Wall { origin = new Vector3(left, 0f, middle.z), turn = Quaternion.Euler(0f, 90f, 0f), half = (front - back) * 0.5f };
            room.walls[(int)Side.Right] = new Wall { origin = new Vector3(right, 0f, middle.z), turn = Quaternion.Euler(0f, -90f, 0f), half = (front - back) * 0.5f };
            rooms.Add(room);
            return room;
        }

        void Build(Room room)
        {
            float top = room.height - Slope;
            foreach (Wall wall in room.walls)
            {
                float half = wall.half;
                walls.Transform = wall.Frame;
                WithHoles(walls, style.wall, new Rect(-half, 0f, half * 2f, top), wall.holes, 0f, Vector3.forward);
                walls.Quad(style.dark, new Vector3(-half, top, 0f), new Vector3(half, top, 0f), new Vector3(half - Slope, room.height, Slope), new Vector3(Slope - half, room.height, Slope),
                    new Vector3(0f, -1f, 1f));

                // The hull around it, with sloping edges at the top and bottom
                const float edge = 0.5f;
                float outer = half + Thick, high = room.height - 0.2f, low = edge - Under;
                shell.Transform = wall.Frame;
                WithHoles(shell, style.hull, Rect.MinMaxRect(-outer, low, outer, high), wall.holes, -Thick, Vector3.back);
                shell.Quad(style.hullDark, new Vector3(-outer, high, -Thick), new Vector3(outer, high, -Thick), new Vector3(outer - edge, high + edge, edge - Thick), new Vector3(edge - outer, high + edge, edge - Thick),
                    new Vector3(0f, 1f, -1f));
                shell.Quad(style.hullDark, new Vector3(-outer, low, -Thick), new Vector3(outer, low, -Thick), new Vector3(outer - edge, -Under, edge - Thick), new Vector3(edge - outer, -Under, edge - Thick),
                    new Vector3(0f, -1f, -1f));
                Trim(room, wall, top);
            }
            walls.Transform = shell.Transform = fixtures.Transform = Matrix4x4.identity;

            Flat(walls, style.floor, room, 0f, 0f, Vector3.up);
            Flat(walls, style.dark, room, Slope, room.height, Vector3.down);
            Flat(shell, style.hull, room, 0.5f - Thick, room.height + 0.3f, Vector3.up);
            Flat(shell, style.hullDark, room, 0.5f - Thick, -Under, Vector3.down);
            Pipes(room);
            Roof(room);
        }

        static void Flat(MeshBuilder mesh, Material material, Room room, float inset, float y, Vector3 facing)
        {
            float left = room.left + inset, right = room.right - inset, back = room.back + inset, front = room.front - inset;
            mesh.Quad(material, new Vector3(left, y, back), new Vector3(right, y, back), new Vector3(right, y, front), new Vector3(left, y, front), facing);
        }

        /// <summary>A rectangle with rectangular holes in it.</summary>
        static void WithHoles(MeshBuilder mesh, Material material, Rect area, List<Rect> holes, float z, Vector3 facing)
        {
            var xs = new List<float> { area.xMin, area.xMax };
            var ys = new List<float> { area.yMin, area.yMax };
            foreach (Rect hole in holes)
            {
                xs.Add(Mathf.Clamp(hole.xMin, area.xMin, area.xMax));
                xs.Add(Mathf.Clamp(hole.xMax, area.xMin, area.xMax));
                ys.Add(Mathf.Clamp(hole.yMin, area.yMin, area.yMax));
                ys.Add(Mathf.Clamp(hole.yMax, area.yMin, area.yMax));
            }
            xs.Sort();
            ys.Sort();
            for (int i = 1; i < xs.Count; i++)
                for (int j = 1; j < ys.Count; j++)
                {
                    float x0 = xs[i - 1], x1 = xs[i], y0 = ys[j - 1], y1 = ys[j];
                    if (x1 - x0 < 0.001f || y1 - y0 < 0.001f) continue;
                    var middle = new Vector2((x0 + x1) * 0.5f, (y0 + y1) * 0.5f);
                    if (holes.Exists(hole => hole.Contains(middle))) continue;
                    mesh.Quad(material, new Vector3(x0, y0, z), new Vector3(x1, y0, z), new Vector3(x1, y1, z), new Vector3(x0, y1, z), facing);
                }
        }

        /// <summary>The parts of a wall that nothing goes through between two heights.</summary>
        static IEnumerable<(float from, float to)> Free(Wall wall, float y0, float y1, float margin = 0.1f)
        {
            float from = -wall.half;
            foreach (Rect hole in wall.holes.Where(hole => hole.yMin - margin < y1 && hole.yMax + margin > y0).OrderBy(hole => hole.xMin))
            {
                if (hole.xMin - margin > from) yield return (from, hole.xMin - margin);
                from = Mathf.Max(from, hole.xMax + margin);
            }
            if (from < wall.half) yield return (from, wall.half);
        }

        static bool IsFree(Wall wall, float u, float half, float y0, float y1) =>
            Mathf.Abs(u) + half < wall.half && !wall.holes.Exists(hole => hole.xMin < u + half + 0.1f && hole.xMax > u - half - 0.1f && hole.yMin < y1 && hole.yMax > y0);

        /// <summary>Skirting, a stripe in the station's colour, a rail and ribs.</summary>
        void Trim(Room room, Wall wall, float top)
        {
            fixtures.Transform = wall.Frame;
            foreach (var (from, to) in Free(wall, 0f, 0.14f)) Bar(style.dark, from, to, 0.07f, 0.14f, 0.05f);
            foreach (var (from, to) in Free(wall, 1.12f, 1.2f)) Bar(style.accent, from, to, 1.16f, 0.07f, 0.014f);
            foreach (var (from, to) in Free(wall, top - 0.04f, top + 0.04f)) Bar(assets.trim, from, to, top, 0.07f, 0.06f);

            int count = Mathf.Max(1, Mathf.RoundToInt(wall.half * 2f / 1.9f));
            for (int i = 0; i <= count; i++)
            {
                float u = Mathf.Lerp(-wall.half + 0.09f, wall.half - 0.09f, i / (float)count);
                if (wall.holes.Exists(hole => hole.xMin < u + 0.17f && hole.xMax > u - 0.17f)) continue;
                fixtures.Box(style.dark, new Vector3(u, top * 0.5f, 0.04f), new Vector3(0.14f, top, 0.08f), 0.02f);
                if (i > 0 && i < count)
                    fixtures.Box(style.dark, new Vector3(u, top + Slope * 0.5f, Slope * 0.5f), new Vector3(0.14f, Slope * 1.45f, 0.1f), Quaternion.Euler(45f, 0f, 0f), 0.02f);
            }

            // On the outside
            shell.Transform = wall.Frame;
            for (int i = 0; i <= count; i++)
            {
                float u = Mathf.Lerp(-wall.half, wall.half, i / (float)count);
                if (wall.holes.Exists(hole => hole.xMin < u + 0.25f && hole.xMax > u - 0.25f)) continue;
                shell.Box(style.hullDark, new Vector3(u, room.height * 0.5f - 0.1f, -Thick), new Vector3(0.2f, room.height, 0.09f), 0.03f);
            }

            void Bar(Material material, float from, float to, float y, float height, float depth)
            {
                if (to - from > 0.05f) fixtures.Box(material, new Vector3((from + to) * 0.5f, y, depth * 0.5f), new Vector3(to - from, height, depth), 0.006f);
            }
        }

        /// <summary>Along the ceiling. Some have come apart.</summary>
        void Pipes(Room room)
        {
            bool along = room.Size.z >= room.Size.x;
            float length = (along ? room.Size.z : room.Size.x) - 0.1f, half = (along ? room.Size.x : room.Size.z) * 0.5f;
            Quaternion turn = along ? Quaternion.identity : Quaternion.Euler(0f, 90f, 0f);
            var middle = new Vector3(room.Center.x, room.height, room.Center.z);
            foreach (float side in new[] { -1f, 1f })
                for (int i = 0; i < 3; i++)
                {
                    float radius = 0.035f + 0.02f * (i % 2), x = side * (half - Slope - 0.02f - i * 0.13f), y = -radius - 0.05f;
                    Material material = i == 1 ? style.accent : assets.trim;
                    bool broken = random.NextDouble() < 0.35;
                    float gap = broken ? Range(-length * 0.3f, length * 0.3f) : length;
                    Pipe(material, -length * 0.5f, Mathf.Min(gap, length * 0.5f), 0f);
                    if (broken) Pipe(material, gap + 0.5f, length * 0.5f, Range(0.1f, 0.35f));

                    // Its first end hangs loose
                    void Pipe(Material look, float from, float to, float droop) => fixtures.Cylinder(look,
                        middle + turn * new Vector3(x, y - droop, from), middle + turn * new Vector3(x, y, to), radius, radius, 10);
                }
        }

        /// <summary>Beams around the outside, and small things on the roof and below the floor.</summary>
        void Roof(Room room)
        {
            Vector3 size = room.Size, middle = room.Center;
            bool along = size.z >= size.x;
            float length = along ? size.z : size.x, half = (along ? size.x : size.z) * 0.5f + Thick;
            float top = room.height + 0.3f;
            shell.Transform = Matrix4x4.TRS(new Vector3(middle.x, 0f, middle.z), along ? Quaternion.identity : Quaternion.Euler(0f, 90f, 0f), Vector3.one);
            int beams = Mathf.Max(2, Mathf.RoundToInt(length / 2.6f) + 1);
            for (int i = 0; i < beams; i++)
            {
                float z = Mathf.Lerp(0.3f - length * 0.5f, length * 0.5f - 0.3f, i / (beams - 1f));
                shell.Box(style.hullDark, new Vector3(0f, top + 0.04f, z), new Vector3(half * 2f - 0.8f, 0.2f, 0.24f), 0.04f);
                shell.Box(style.hullDark, new Vector3(0f, -Under - 0.04f, z), new Vector3(half * 2f - 0.8f, 0.2f, 0.24f), 0.04f);
            }

            // One thing between each two beams
            for (int i = 1; i < beams; i++)
                foreach (float side in new[] { -1f, 1f })
                {
                    float space = length / (beams - 1f) - 0.6f, z = ((i - 0.5f) / (beams - 1f) - 0.5f) * (length - 0.6f), width = half - 0.9f;
                    if (width < 0.6f && side > 0f) continue;
                    float x = width < 0.6f ? 0f : side * (half * 0.5f - 0.15f);
                    width = Mathf.Clamp(width, 0.6f, 2.6f);
                    space = Mathf.Clamp(space, 0.6f, 1.9f);
                    switch (random.Next(6))
                    {
                        case 0: // hatch
                            shell.Box(style.hull, new Vector3(x, top + 0.07f, z), new Vector3(width * 0.8f, 0.16f, space * 0.85f), 0.05f);
                            shell.Box(style.accent, new Vector3(x, top + 0.16f, z), new Vector3(width * 0.55f, 0.03f, 0.12f), 0.01f);
                            break;
                        case 1: // cooling
                            for (int j = 0; j < 6; j++)
                                shell.Box(assets.trim, new Vector3(x + (j / 5f - 0.5f) * width * 0.75f, top + 0.18f, z), new Vector3(0.05f, 0.38f, space * 0.8f), 0.01f);
                            break;
                        case 2: // tanks
                            foreach (float aside in new[] { -0.32f, 0.32f })
                            {
                                shell.Cylinder(style.hull, new Vector3(x + aside, top + 0.26f, z - space * 0.36f), new Vector3(x + aside, top + 0.26f, z + space * 0.36f), 0.27f, 0.27f, 18);
                                shell.Cylinder(style.accent, new Vector3(x + aside, top + 0.26f, z - 0.06f), new Vector3(x + aside, top + 0.26f, z + 0.06f), 0.285f, 0.285f, 18, false);
                            }
                            break;
                        case 3: // antenna
                            shell.Box(style.hullDark, new Vector3(x, top + 0.12f, z), new Vector3(0.5f, 0.26f, 0.5f), 0.05f);
                            shell.Cylinder(assets.trim, new Vector3(x, top + 0.2f, z), new Vector3(x + Range(-0.2f, 0.2f), top + Range(1.6f, 3f), z + Range(-0.2f, 0.2f)), 0.03f, 0.012f, 7);
                            break;
                        case 4: // vent
                            shell.Cylinder(style.hullDark, new Vector3(x, top - 0.02f, z), new Vector3(x, top + 0.3f, z), 0.42f, 0.34f, 18);
                            shell.Cylinder(assets.console, new Vector3(x, top + 0.29f, z), new Vector3(x, top + 0.31f, z), 0.27f, 0.27f, 18);
                            break;
                    }
                    if (random.NextDouble() < 0.6)
                        shell.Box(random.NextDouble() < 0.5 ? style.hull : style.hullDark, new Vector3(x, -Under - 0.12f, z), new Vector3(width * Range(0.4f, 0.8f), 0.28f, space * Range(0.4f, 0.8f)), 0.06f);
                }

            // A pipe from end to end, along both edges
            foreach (float side in new[] { -1f, 1f })
                shell.Cylinder(side > 0f ? style.accent : assets.trim, new Vector3(side * (half - 0.62f), top + 0.13f, 0.3f - length * 0.5f), new Vector3(side * (half - 0.62f), top + 0.13f, length * 0.5f - 0.3f), 0.07f, 0.07f, 10);
            shell.Transform = Matrix4x4.identity;
        }

        // ---------------------------------------------------------------- Ways through the walls

        enum Passage { Open, Sealed, Bulkhead }

        /// <summary>A door between two rooms.</summary>
        /// <param name="place">Its middle, along the wall.</param>
        SlidingDoor Connect(Room from, Room to, float place, Passage passage)
        {
            Side side = Mathf.Abs(from.front + Thick * 2f - to.back) < 0.01f ? Side.Front : Mathf.Abs(from.right + Thick * 2f - to.left) < 0.01f ? Side.Right : Side.Left;
            if (side == Side.Left && Mathf.Abs(from.left - Thick * 2f - to.right) > 0.01f) throw new InvalidOperationException($"{from.name} is not next to {to.name}");
            Wall near = from[side], far = to[(Side)(((int)side + 2) % 4)];
            Doorway(near, place, Thick * 2f);
            Doorway(far, place, 0f);
            Label(near, place, to.name);
            Label(far, place, from.name);

            Vector3 position = near.At(near.U(place), 0f, -Thick);
            SlidingDoor door = ship.Door(inside, $"Door to {to.name}", position, near.turn);
            foreach (Renderer leaf in door.GetComponentsInChildren<Renderer>()) leaf.sharedMaterials = Worn(leaf.sharedMaterials);
            door.mode = passage == Passage.Sealed ? DoorMode.Closed : DoorMode.Open; // without power they stay the way they are
            if (passage == Passage.Bulkhead) station.bulkheads = station.bulkheads.Append(door).ToArray();
            else station.doors = station.doors.Append(door).ToArray();
            return door;
        }

        /// <summary>A hole for a door, with a frame around it.</summary>
        /// <param name="depth">Of the lining. 0 for the other side of the same door.</param>
        void Doorway(Wall wall, float place, float depth)
        {
            float u = wall.U(place);
            wall.holes.Add(Rect.MinMaxRect(u - DoorHalf, -0.001f, u + DoorHalf, DoorTop));
            fixtures.Transform = wall.Frame * Matrix4x4.Translate(new Vector3(u, 0f, 0f));
            foreach (float x in new[] { -1f, 1f })
            {
                fixtures.Box(style.dark, new Vector3(x * (DoorHalf + 0.08f), DoorTop * 0.5f, 0.03f), new Vector3(0.16f, DoorTop + 0.02f, 0.12f), 0.025f);
                fixtures.Box(style.accent, new Vector3(x * (DoorHalf + 0.08f), 1.05f, 0.092f), new Vector3(0.05f, 1.5f, 0.012f), 0.004f);
            }
            fixtures.Box(style.dark, new Vector3(0f, DoorTop + 0.08f, 0.03f), new Vector3(DoorHalf * 2f + 0.32f, 0.16f, 0.12f), 0.025f);
            fixtures.Transform = Matrix4x4.identity;
            if (depth <= 0f) return;
            walls.Transform = wall.Frame;
            Lining(walls, assets.trim, Rect.MinMaxRect(u - DoorHalf, 0f, u + DoorHalf, DoorTop), depth);
            walls.Transform = Matrix4x4.identity;
        }

        /// <summary>The inside of a hole, through the thickness of the wall.</summary>
        static void Lining(MeshBuilder mesh, Material material, Rect hole, float depth)
        {
            var near = new[] { new Vector3(hole.xMin, hole.yMin, 0f), new Vector3(hole.xMax, hole.yMin, 0f), new Vector3(hole.xMax, hole.yMax, 0f), new Vector3(hole.xMin, hole.yMax, 0f) };
            Vector3 deep = Vector3.back * depth, middle = hole.center;
            for (int i = 0; i < 4; i++)
            {
                Vector3 a = near[i], b = near[(i + 1) % 4];
                mesh.Quad(material, a, b, b + deep, a + deep, middle - (a + b) * 0.5f);
            }
        }

        /// <summary>Glows in the dark, like the signs over real emergency exits.</summary>
        void Label(Wall wall, float place, string text)
        {
            Text sign = ShipBuilder.ScreenText(inside, "Sign", wall.At(wall.U(place), DoorTop + 0.08f, 0.1f), wall.turn * Quaternion.Euler(0f, 180f, 0f), new Vector2(1.3f, 0.12f));
            sign.text = text.ToUpper();
            sign.fontSize = 84;
            sign.alignment = TextAnchor.MiddleCenter;
            sign.color = new Color(0.34f, 0.62f, 0.46f);
        }

        /// <param name="bars">Between the panes.</param>
        void Window(Wall wall, float place, float width, float bottom, float top, int bars)
        {
            float u = wall.U(place);
            var hole = Rect.MinMaxRect(u - width * 0.5f, bottom, u + width * 0.5f, top);
            wall.holes.Add(hole);
            walls.Transform = shell.Transform = glass.Transform = wall.Frame;
            Lining(walls, assets.trim, hole, Thick);
            foreach (float z in new[] { 0.02f, -Thick - 0.02f })
            {
                MeshBuilder mesh = z > 0f ? walls : shell;
                Material frame = z > 0f ? style.dark : style.hullDark;
                foreach (float x in new[] { hole.xMin - 0.05f, hole.xMax + 0.05f })
                    mesh.Box(frame, new Vector3(x, hole.center.y, z), new Vector3(0.14f, hole.height + 0.24f, 0.1f), 0.025f);
                foreach (float y in new[] { hole.yMin - 0.05f, hole.yMax + 0.05f })
                    mesh.Box(frame, new Vector3(hole.center.x, y, z), new Vector3(hole.width, 0.14f, 0.1f), 0.025f);
            }
            for (int i = 1; i <= bars; i++)
                walls.Box(assets.trim, new Vector3(Mathf.Lerp(hole.xMin, hole.xMax, i / (bars + 1f)), hole.center.y, -Thick * 0.5f), new Vector3(0.09f, hole.height, Thick), 0.02f);
            glass.Box(assets.glass, new Vector3(hole.center.x, hole.center.y, -Thick * 0.5f), new Vector3(hole.width, hole.height, 0.03f), 0f);
            walls.Transform = shell.Transform = glass.Transform = Matrix4x4.identity;
        }

        /// <summary>
        /// Something has come through the wall. The skin is torn and bent outwards, but the bars of the frame still hold,
        /// so that nobody floats away.
        /// </summary>
        void Breach(Wall wall, float place, float width, float bottom, float top)
        {
            float u = wall.U(place);
            var hole = Rect.MinMaxRect(u - width * 0.5f, bottom, u + width * 0.5f, top);
            wall.holes.Add(hole);

            // Between the straight edge of the hole and the torn one
            var straight = new List<Vector2>();
            var corners = new[] { new Vector2(hole.xMin, hole.yMin), new Vector2(hole.xMax, hole.yMin), new Vector2(hole.xMax, hole.yMax), new Vector2(hole.xMin, hole.yMax) };
            for (int i = 0; i < 4; i++)
                for (int j = 0; j < 5; j++) straight.Add(Vector2.Lerp(corners[i], corners[(i + 1) % 4], j / 5f));
            List<Vector2> torn = straight.ConvertAll(point => Vector2.Lerp(hole.center, point, Range(0.62f, 0.97f)));

            foreach (var (mesh, material, z, facing) in new[] { (walls, style.wall, 0f, Vector3.forward), (shell, style.hull, -Thick, Vector3.back) })
            {
                mesh.Transform = wall.Frame;
                for (int i = 0; i < torn.Count; i++)
                {
                    int next = (i + 1) % torn.Count;
                    Vector3 a = At(torn[i], z), b = At(torn[next], z);
                    mesh.Polygon(material, new[] { At(straight[i], z), At(straight[next], z), b }, facing);
                    mesh.Polygon(material, new[] { At(straight[i], z), b, a }, facing);
                    if (z == 0f) mesh.Quad(style.dark, a, b, At(torn[next], -Thick), At(torn[i], -Thick), At(hole.center, 0f) - a);
                    else if (random.NextDouble() < 0.75)
                    {
                        // A flap of the skin, bent out
                        Vector3 tip = Vector3.Lerp((a + b) * 0.5f, At(hole.center, z), Range(0.1f, 0.35f)) + Vector3.back * Range(0.25f, 0.8f);
                        mesh.Polygon(style.hullDark, new[] { a, b, tip }, Vector3.back);
                        mesh.Polygon(style.dark, new[] { a, b, tip }, Vector3.forward);
                    }
                }
                mesh.Transform = Matrix4x4.identity;
            }

            shell.Transform = wall.Frame;
            int bars = Mathf.CeilToInt(width / 0.62f);
            for (int i = 1; i < bars; i++)
            {
                float x = Mathf.Lerp(hole.xMin, hole.xMax, i / (float)bars), bend = 0.25f * Mathf.Sin(i * Mathf.PI / bars);
                Vector3 middle = new Vector3(x + Range(-0.05f, 0.05f), hole.center.y, -Thick * 0.5f - bend);
                shell.Cylinder(assets.trim, new Vector3(x, hole.yMin - 0.1f, -Thick * 0.5f), middle, 0.035f, 0.035f, 8);
                shell.Cylinder(assets.trim, middle, new Vector3(x, hole.yMax + 0.1f, -Thick * 0.5f), 0.035f, 0.035f, 8);
            }
            shell.Transform = Matrix4x4.identity;
            Solid(wall.At(u, hole.center.y, -Thick * 0.5f), wall.turn * new Vector3(hole.width, hole.height, 0.2f));

            static Vector3 At(Vector2 point, float z) => new Vector3(point.x, point.y, z);
        }

        /// <summary>The way in, with a collar for the boarding tube.</summary>
        void Port(Room room)
        {
            Wall wall = room[Side.Back];
            Doorway(wall, 0f, Thick);
            Label(wall, 0f, "Docking port");
            shell.Transform = Matrix4x4.identity;
            foreach (float x in new[] { -0.98f, 0.98f }) shell.Box(style.hullDark, new Vector3(x, 1.05f, -0.02f), new Vector3(0.34f, 2.75f, 0.12f), 0.04f);
            foreach (float y in new[] { -0.21f, 2.31f }) shell.Box(style.hullDark, new Vector3(0f, y, -0.02f), new Vector3(1.7f, 0.24f, 0.12f), 0.04f);
            for (int i = 0; i < 4; i++)
                shell.Box(assets.beaconGlow, new Vector3(i % 2 == 0 ? -0.98f : 0.98f, i < 2 ? 0.1f : 2f, -0.085f), new Vector3(0.09f, 0.09f, 0.02f), 0.006f);

            station.portDoor = ship.Door(parts, "Port Door", new Vector3(0f, 0f, Thick * 0.5f), Quaternion.identity);
            foreach (Renderer leaf in station.portDoor.GetComponentsInChildren<Renderer>()) leaf.sharedMaterials = Worn(leaf.sharedMaterials);
            station.portDoor.mode = DoorMode.Closed;
        }

        // ---------------------------------------------------------------- Helpers

        float Range(float from, float to) => SpaceMeshes.Range(random, from, to);

        /// <summary>Colliders that are only there while the player can get to them.</summary>
        void Solid(Vector3 center, Vector3 size) =>
            ShipBuilder.Solid(solids, "Solid", center, new Vector3(Mathf.Abs(size.x), Mathf.Abs(size.y), Mathf.Abs(size.z)));

        /// <summary>For the ship. Up close the detailed collision takes over.</summary>
        void Obstacle(Vector3 position, float radius)
        {
            Transform holder = ShipBuilder.Child(parts, "Obstacle");
            holder.localPosition = position;
            var obstacle = holder.gameObject.AddComponent<SpaceObstacle>();
            obstacle.radius = radius;
            obstacle.station = station;
        }

        /// <summary>Spheres along the middle of every room.</summary>
        void RoomObstacles()
        {
            foreach (Room room in rooms)
            {
                Vector3 size = room.Size, along = size.z > size.x ? Vector3.forward : Vector3.right;
                float length = Mathf.Max(size.x, size.z), width = Mathf.Min(size.x, size.z);
                float radius = Mathf.Max(width, room.height) * 0.5f + 0.4f;
                int count = Mathf.Max(1, Mathf.CeilToInt((length - width) / radius) + 1);
                for (int i = 0; i < count; i++)
                    Obstacle(room.Center + along * (count == 1 ? 0f : Mathf.Lerp(-0.5f, 0.5f, i / (count - 1f)) * (length - width)), radius);
            }
        }

        /// <summary>The same thing after years without anybody to look after it.</summary>
        Material[] Worn(Material[] materials) => Fitting.Swap(materials,
            assets.wall, style.wall, assets.wallDark, style.dark, assets.floor, style.floor, assets.accent, style.accent, assets.fabric, style.fabric,
            assets.screen, assets.deadScreen, assets.reactor, assets.deadScreen, assets.lightStrip, assets.deadScreen, assets.growGlow, assets.deadScreen,
            assets.lampGlow, assets.deadScreen, assets.water, assets.deadScreen, assets.leaf, assets.deadLeaf);
    }
}

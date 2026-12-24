using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace SpaceGame.EditorTools
{
    /// <summary>Creates and stores the project's generated materials and meshes.</summary>
    public sealed class AssetLibrary
    {
        public const string Root = "Assets/SpaceGame";
        public const string Generated = Root + "/Generated";
        const string MeshPath = Generated + "/Meshes.asset";

        // Ship interior
        public readonly Material wall, wallDark, floor, trim, fabric, accent, lightStrip, screen, console;
        // Ship exterior
        public readonly Material hull, hullDark, hullAccent, engineGlow, exhaust, glass, tetherGlow, tetherLine;
        // Space
        public readonly Material rock, globe, rings, beaconGlow, beaconBeam, warp, reactor, dust, sky, blackHole, tesseract;
        public readonly Material ufoHull, ufoRim, ufoDome, ufoGlow;
        // The android
        public readonly Material chrome, androidJoint, androidVisor, androidGlow;
        // Blocks, by colour. There is one material for all light blocks and one for all neon, which the game tints
        public readonly Material[] hullBlocks, floorBlocks;
        public readonly Material lightBlock, neon;
        public readonly Color[] blockColors, blockLight;
        // Furniture and its colours
        public readonly Material leaf, soil, water, lampGlow, growGlow, picture, hologram, ghost, blockedGhost;
        public readonly ItemColor[] itemColors;
        // Abandoned stations
        public readonly Material deadScreen, deadLeaf, stationLight, cellGlow, emergencyGlow, logGlow, solarPanel;
        public readonly WornStyle relayStyle, refineryStyle, observatoryStyle;

        Object meshContainer;

        public AssetLibrary()
        {
            Directory.CreateDirectory(Generated + "/Materials");
            AssetDatabase.DeleteAsset(MeshPath);
            AssetDatabase.Refresh();

            wall = Lit("Wall", new Color(0.72f, 0.74f, 0.76f), 0.15f, 0.45f, "Panel", 2f);
            wallDark = Lit("Wall Dark", new Color(0.20f, 0.22f, 0.25f), 0.3f, 0.5f, "Panel", 2f);
            floor = Lit("Floor", new Color(0.30f, 0.32f, 0.35f), 0.5f, 0.45f, "Floor", 1f);
            trim = Lit("Trim", new Color(0.42f, 0.45f, 0.48f), 0.75f, 0.6f);
            fabric = Lit("Fabric", new Color(0.20f, 0.28f, 0.42f), 0f, 0.15f);
            accent = Lit("Accent", new Color(0.85f, 0.36f, 0.08f), 0.1f, 0.5f);
            console = Lit("Console", new Color(0.09f, 0.10f, 0.12f), 0.3f, 0.6f);
            lightStrip = Glow("Light Strip", new Color(0.80f, 0.92f, 1f), 1.9f);
            screen = Glow("Screen", new Color(0.02f, 0.10f, 0.16f), 0.15f);

            hull = Lit("Hull", new Color(0.78f, 0.79f, 0.80f), 0.25f, 0.5f, "Hull", 4f);
            hullDark = Lit("Hull Dark", new Color(0.17f, 0.18f, 0.20f), 0.4f, 0.45f, "Hull", 4f);
            hullAccent = Lit("Hull Accent", new Color(0.80f, 0.30f, 0.06f), 0.2f, 0.5f, "Hull", 4f);
            engineGlow = Glow("Engine Glow", new Color(0.35f, 0.75f, 1f), 5f);
            exhaust = Custom("Exhaust", "SpaceGame/Exhaust");
            glass = Custom("Glass", "SpaceGame/Glass");
            tetherGlow = Glow("Tether Glow", new Color(0.2f, 1f, 0.45f), 2.5f);
            tetherLine = Lit("Tether Line", new Color(0.95f, 0.75f, 0.2f), 0f, 0.3f);

            rock = Lit("Rock", new Color(0.52f, 0.48f, 0.44f), 0f, 0.12f, "Rock", 14f);
            globe = Lit("Globe", Color.white, 0f, 0.3f, "Thalassa", 1f);
            rings = Additive("Rings", new Color(0.75f, 0.62f, 0.48f), 0.55f, "Rings");
            beaconGlow = Glow("Beacon Glow", new Color(1f, 0.55f, 0.12f), 6f);
            beaconBeam = Custom("Beacon Beam", "SpaceGame/Exhaust");
            beaconBeam.SetColor("_Color", new Color(1f, 0.45f, 0.08f));
            beaconBeam.SetColor("_CoreColor", new Color(1f, 0.75f, 0.4f));
            beaconBeam.SetFloat("_Intensity", 0.8f);
            beaconBeam.SetFloat("_PlumeLength", 500f);
            warp = Custom("Warp", "SpaceGame/Warp");
            reactor = Glow("Reactor", new Color(0.2f, 0.85f, 1f), 1.6f);
            ufoHull = Lit("Ufo Hull", new Color(0.50f, 0.52f, 0.58f), 0.55f, 0.7f);
            ufoRim = Lit("Ufo Rim", new Color(0.08f, 0.08f, 0.11f), 0.4f, 0.6f);
            ufoDome = Glow("Ufo Dome", new Color(0.45f, 0.2f, 0.9f), 0.7f);
            ufoGlow = Glow("Ufo Glow", new Color(0.7f, 0.3f, 1f), 6f);
            chrome = Lit("Chrome", new Color(0.66f, 0.67f, 0.70f), 1f, 0.84f);
            androidJoint = Lit("Android Joint", new Color(0.07f, 0.075f, 0.085f), 0.85f, 0.6f);
            androidVisor = Lit("Android Visor", new Color(0.008f, 0.008f, 0.012f), 0f, 0.95f);
            androidGlow = Glow("Android Glow", new Color(0.35f, 0.85f, 1f), 2.2f);
            dust = Additive("Dust", Color.white, 1f);
            sky = Custom("Sky", "SpaceGame/Starfield");
            blackHole = Custom("Black Hole", "SpaceGame/Black Hole");
            rings.renderQueue = (int)RenderQueue.Transparent - 9; // in front of the sky of their planet
            tesseract = Custom("Tesseract", "SpaceGame/Tesseract");
            tesseract.SetTexture("_Books", Load<Texture2D>("Textures/Books.png"));

            leaf = Lit("Leaf", new Color(0.16f, 0.42f, 0.13f), 0f, 0.35f);
            soil = Lit("Soil", new Color(0.13f, 0.08f, 0.05f), 0f, 0.05f);
            water = Glow("Water", new Color(0.05f, 0.35f, 0.5f), 0.6f);
            lampGlow = Glow("Lamp Glow", new Color(1f, 0.72f, 0.42f), 1.6f);
            growGlow = Glow("Grow Light", new Color(0.85f, 0.45f, 1f), 1.8f);
            picture = Lit("Picture", Color.white, 0f, 0.2f, "Goliath", 0.7f);
            picture.SetTextureOffset("_BaseMap", new Vector2(0.5f, 0.5f));
            // These are only for the models from Blender, which look them up by name
            Lit("Wood", new Color(0.56f, 0.34f, 0.19f), 0f, 0.45f, "Wood", 0.6f);
            Lit("Dark Wood", new Color(0.36f, 0.21f, 0.12f), 0f, 0.45f, "Wood", 0.6f);
            Lit("Light Wood", new Color(0.74f, 0.54f, 0.33f), 0f, 0.45f, "Wood", 0.6f);
            Lit("Brass", new Color(0.78f, 0.56f, 0.24f), 0.85f, 0.65f);
            Lit("Paper", new Color(0.80f, 0.74f, 0.60f), 0f, 0.2f);
            Lit("Ceramic", new Color(0.82f, 0.81f, 0.78f), 0f, 0.75f);
            Lit("Red", new Color(0.55f, 0.05f, 0.04f), 0.1f, 0.6f);
            Lit("Pine", new Color(0.06f, 0.20f, 0.09f), 0f, 0.2f);
            Lit("Blossom", new Color(0.85f, 0.32f, 0.48f), 0f, 0.3f);
            Lit("Sand", new Color(0.62f, 0.51f, 0.37f), 0f, 0.1f);
            Lit("Meteorite", new Color(0.34f, 0.30f, 0.28f), 0.35f, 0.4f, "Rock", 0.5f);
            Lit("Lens", new Color(0.04f, 0.10f, 0.22f), 0.3f, 0.95f);
            Lit("Visor", new Color(0.95f, 0.62f, 0.20f), 1f, 0.9f);
            Lit("Tea", new Color(0.32f, 0.12f, 0.03f), 0f, 0.9f);
            Glow("Lava", new Color(1f, 0.22f, 0.10f), 1.3f);
            Glow("Crystal", new Color(0.35f, 0.45f, 1f), 0.45f);
            Glow("Neon Pink", new Color(1f, 0.15f, 0.50f), 2.6f);
            Glow("Neon Blue", new Color(0.15f, 0.60f, 1f), 2.6f);
            Paint();
            hologram = Ghost("Hologram", new Color(0.3f, 0.85f, 1.3f, 0.55f));
            ghost = Ghost("Preview", new Color(0.25f, 1.1f, 0.55f, 0.5f));
            blockedGhost = Ghost("Preview Blocked", new Color(1.3f, 0.2f, 0.12f, 0.5f));

            // In the order of BlockColor
            blockColors = new[]
            {
                new Color(0.76f, 0.77f, 0.78f), new Color(0.56f, 0.58f, 0.61f), new Color(0.36f, 0.38f, 0.41f), new Color(0.18f, 0.195f, 0.22f),
                new Color(0.055f, 0.06f, 0.07f), new Color(0.52f, 0.09f, 0.06f), new Color(0.80f, 0.31f, 0.06f), new Color(0.84f, 0.60f, 0.09f),
                new Color(0.70f, 0.60f, 0.44f), new Color(0.32f, 0.20f, 0.12f), new Color(0.15f, 0.36f, 0.15f), new Color(0.36f, 0.42f, 0.27f),
                new Color(0.09f, 0.40f, 0.42f), new Color(0.12f, 0.28f, 0.58f), new Color(0.08f, 0.12f, 0.25f), new Color(0.31f, 0.15f, 0.41f)
            };
            hullBlocks = new Material[blockColors.Length];
            floorBlocks = new Material[blockColors.Length];
            for (int i = 0; i < blockColors.Length; i++)
            {
                hullBlocks[i] = Lit($"Block {(BlockColor)i}", blockColors[i], i == (int)BlockColor.Silver ? 0.55f : 0.2f, 0.45f, "Block", 2f);
                floorBlocks[i] = Lit($"Floor Block {(BlockColor)i}", blockColors[i], 0.4f, 0.45f, "Floor", 1f);
            }
            blockLight = new[]
            {
                new Color(0.88f, 0.95f, 1f), new Color(0.74f, 0.86f, 1f), new Color(0.60f, 0.62f, 0.65f), new Color(0.32f, 0.34f, 0.38f),
                new Color(0.22f, 0.10f, 0.55f), new Color(1f, 0.28f, 0.18f), new Color(1f, 0.58f, 0.26f), new Color(1f, 0.84f, 0.42f),
                new Color(1f, 0.82f, 0.62f), new Color(1f, 0.52f, 0.20f), new Color(0.42f, 1f, 0.48f), new Color(0.72f, 1f, 0.52f),
                new Color(0.32f, 1f, 0.90f), new Color(0.35f, 0.58f, 1f), new Color(0.20f, 0.28f, 0.95f), new Color(0.80f, 0.42f, 1f)
            };
            lightBlock = Glow("Light Block", Color.white, 1f);
            neon = Glow("Neon", Color.white, 1f);
            itemColors = new[]
            {
                new ItemColor { name = "blue", fabric = fabric, accent = accent },
                Colors("white", new Color(0.72f, 0.73f, 0.74f), new Color(0.12f, 0.50f, 0.58f)),
                Colors("rust", new Color(0.50f, 0.19f, 0.10f), new Color(0.82f, 0.74f, 0.58f)),
                Colors("green", new Color(0.16f, 0.32f, 0.20f), new Color(0.80f, 0.62f, 0.18f)),
                Colors("sand", new Color(0.62f, 0.51f, 0.37f), new Color(0.42f, 0.13f, 0.12f)),
                Colors("plum", new Color(0.30f, 0.15f, 0.34f), new Color(0.35f, 0.72f, 0.70f)),
                Colors("black", new Color(0.05f, 0.05f, 0.06f), new Color(0.62f, 0.64f, 0.67f))
            };

            deadScreen = Lit("Dead Screen", new Color(0.015f, 0.018f, 0.02f), 0f, 0.8f);
            deadLeaf = Lit("Dead Leaf", new Color(0.30f, 0.21f, 0.09f), 0f, 0.15f);
            stationLight = Glow("Station Light", Color.white, 1f);
            cellGlow = Glow("Power Cell Glow", new Color(1f, 0.60f, 0.08f), 1.15f);
            emergencyGlow = Glow("Emergency Glow", new Color(1f, 0.10f, 0.06f), 3f);
            logGlow = Glow("Log Glow", new Color(0.25f, 0.85f, 1f), 1.1f);
            solarPanel = Lit("Solar Panel", new Color(0.03f, 0.05f, 0.16f), 0.35f, 0.85f);
            relayStyle = Worn("Relay", new Color(0.62f, 0.65f, 0.64f), new Color(0.19f, 0.22f, 0.23f), new Color(0.08f, 0.40f, 0.44f), new Color(0.74f, 0.75f, 0.74f));
            refineryStyle = Worn("Refinery", new Color(0.62f, 0.47f, 0.33f), new Color(0.23f, 0.17f, 0.13f), new Color(0.85f, 0.56f, 0.07f), new Color(0.72f, 0.50f, 0.32f));
            observatoryStyle = Worn("Observatory", new Color(0.42f, 0.48f, 0.62f), new Color(0.13f, 0.15f, 0.23f), new Color(0.66f, 0.46f, 0.20f), new Color(0.46f, 0.50f, 0.60f));
        }

        /// <summary>All colours of the models from Custom Story Maker in one. Blender/storymaker.py makes the textures.</summary>
        static void Paint()
        {
            Material paint = Lit("Paint", Color.white, 1f, 1f, "Palette");
            paint.SetTexture("_MetallicGlossMap", Load<Texture2D>("Textures/PaletteSurface.png"));
            paint.EnableKeyword("_METALLICSPECGLOSSMAP");
            paint.SetTexture("_EmissionMap", Load<Texture2D>("Textures/PaletteGlow.png"));
            paint.SetColor("_EmissionColor", Color.white * 1.6f); // as BRIGHTEST in that script
            paint.EnableKeyword("_EMISSION");
            paint.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
        }

        static WornStyle Worn(string name, Color wall, Color dark, Color accent, Color hull) => new WornStyle
        {
            wall = Lit($"{name} Wall", wall, 0.1f, 0.35f, "PanelWorn", 2f, "Panel"),
            dark = Lit($"{name} Dark", dark, 0.3f, 0.4f, "PanelWorn", 2f, "Panel"),
            floor = Lit($"{name} Floor", dark * 2f, 0.4f, 0.35f, "Floor", 1f),
            accent = Lit($"{name} Accent", accent, 0.1f, 0.35f, "PanelWorn", 1f, "Panel"),
            fabric = Lit($"{name} Fabric", Color.Lerp(accent, dark, 0.6f), 0f, 0.1f),
            hull = Lit($"{name} Hull", hull, 0.25f, 0.4f, "HullWorn", 4f, "Hull"),
            hullDark = Lit($"{name} Hull Dark", dark, 0.4f, 0.4f, "HullWorn", 4f, "Hull")
        };

        static ItemColor Colors(string name, Color fabric, Color accent) => new ItemColor
        {
            name = name,
            fabric = Lit($"Fabric {name}", fabric, 0f, 0.15f),
            accent = Lit($"Accent {name}", accent, 0.1f, 0.5f)
        };

        static Material Ghost(string name, Color color)
        {
            Material material = Custom(name, "SpaceGame/Ghost");
            material.SetColor("_Color", color);
            return material;
        }

        /// <summary>Stores a mesh in the project so scenes reference it instead of embedding it.</summary>
        public Mesh Store(Mesh mesh)
        {
            if (meshContainer == null)
            {
                AssetDatabase.CreateAsset(mesh, MeshPath);
                meshContainer = mesh;
            }
            else
            {
                AssetDatabase.AddObjectToAsset(mesh, meshContainer);
            }
            return mesh;
        }

        public static T Load<T>(string relativePath) where T : Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>($"{Root}/{relativePath}");
            if (asset == null) throw new FileNotFoundException($"Missing asset: {Root}/{relativePath}");
            return asset;
        }

        /// <summary>A material by the name of its file.</summary>
        public static Material Find(string name) => Load<Material>($"Generated/Materials/{name}.mat");

        /// <param name="bumps">The texture with the bumps, if they are not the ones that belong to <paramref name="texture"/>.</param>
        static Material Lit(string name, Color color, float metallic, float smoothness, string texture = null, float tileMetres = 1f, string bumps = null)
        {
            Material material = Custom(name, "Universal Render Pipeline/Lit");
            material.SetColor("_BaseColor", color);
            material.SetFloat("_Metallic", metallic);
            material.SetFloat("_Smoothness", smoothness);
            if (texture == null) return material;

            var tiling = Vector2.one / tileMetres;
            material.SetTexture("_BaseMap", Load<Texture2D>($"Textures/{texture}.png"));
            material.SetTextureScale("_BaseMap", tiling);
            string normalPath = $"{Root}/Textures/{bumps ?? texture}_Normal.png";
            if (File.Exists(normalPath))
            {
                material.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(normalPath));
                material.EnableKeyword("_NORMALMAP");
            }
            return material;
        }

        static Material Glow(string name, Color color, float strength)
        {
            Material material = Lit(name, color * 0.2f, 0f, 0.6f);
            material.SetColor("_EmissionColor", color * strength);
            material.EnableKeyword("_EMISSION");
            material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            return material;
        }

        static Material Additive(string name, Color color, float intensity, string texture = null)
        {
            Material material = Custom(name, "SpaceGame/Additive");
            material.SetColor("_Color", color);
            material.SetFloat("_Intensity", intensity);
            if (texture != null) material.SetTexture("_MainTex", Load<Texture2D>($"Textures/{texture}.png"));
            return material;
        }

        /// <param name="ground">For the detailed patches around the ship, instead of the whole planet from far away.</param>
        public static Material Planet(string name, bool ground)
        {
            Material material = Custom(ground ? $"{name} Ground" : name, "SpaceGame/Planet");
            material.SetTexture("_BaseMap", Load<Texture2D>($"Textures/{name}.png"));
            material.SetTexture("_BumpMap", Load<Texture2D>($"Textures/{name}_Normal.png"));
            material.SetTexture("_DetailMap", Load<Texture2D>("Textures/Rock.png"));
            material.SetTexture("_DetailBump", Load<Texture2D>("Textures/Rock_Normal.png"));
            if (ground) material.EnableKeyword("_GROUND");
            return material;
        }

        public static Material Air(string name) => Custom($"{name} Air", "SpaceGame/Atmosphere");

        /// <summary>Reuses the existing material file if there is one, so its identity survives a rebuild.</summary>
        static Material Custom(string name, string shaderName)
        {
            Shader shader = Shader.Find(shaderName);
            if (shader == null) throw new System.InvalidOperationException($"Shader not found: {shaderName}");

            string path = $"{Generated}/Materials/{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, path);
            }
            material.shader = shader;
            EditorUtility.SetDirty(material);
            return material;
        }
    }
}

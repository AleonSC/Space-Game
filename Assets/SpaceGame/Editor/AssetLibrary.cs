using System.IO;
using UnityEditor;
using UnityEngine;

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
        public readonly Material rock, planet, moon, gasGiant, planetAir, giantAir, rings, beaconGlow, reactor, dust, sky;
        public readonly Material ufoHull, ufoRim, ufoDome, ufoGlow;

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
            fabric = Lit("Fabric", new Color(0.16f, 0.20f, 0.27f), 0f, 0.15f);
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
            planet = Lit("Planet", Color.white, 0f, 0.3f, "Planet", 1f);
            moon = Lit("Moon", Color.white, 0f, 0.05f, "Moon", 1f);
            gasGiant = Lit("Gas Giant", Color.white, 0f, 0.1f, "GasGiant", 1f);
            planetAir = Air("Planet Air", new Color(0.35f, 0.65f, 1f));
            giantAir = Air("Giant Air", new Color(1f, 0.75f, 0.5f));
            rings = Additive("Rings", new Color(0.75f, 0.62f, 0.48f), 0.55f, "Rings");
            beaconGlow = Glow("Beacon Glow", new Color(1f, 0.55f, 0.12f), 6f);
            reactor = Glow("Reactor", new Color(0.2f, 0.85f, 1f), 1.6f);
            ufoHull = Lit("Ufo Hull", new Color(0.50f, 0.52f, 0.58f), 0.55f, 0.7f);
            ufoRim = Lit("Ufo Rim", new Color(0.08f, 0.08f, 0.11f), 0.4f, 0.6f);
            ufoDome = Glow("Ufo Dome", new Color(0.45f, 0.2f, 0.9f), 0.7f);
            ufoGlow = Glow("Ufo Glow", new Color(0.7f, 0.3f, 1f), 6f);
            dust = Additive("Dust", Color.white, 1f);
            sky = Custom("Sky", "SpaceGame/Starfield");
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

        static Material Lit(string name, Color color, float metallic, float smoothness, string texture = null, float tileMetres = 1f)
        {
            Material material = Custom(name, "Universal Render Pipeline/Lit");
            material.SetColor("_BaseColor", color);
            material.SetFloat("_Metallic", metallic);
            material.SetFloat("_Smoothness", smoothness);
            if (texture == null) return material;

            var tiling = Vector2.one / tileMetres;
            material.SetTexture("_BaseMap", Load<Texture2D>($"Textures/{texture}.png"));
            material.SetTextureScale("_BaseMap", tiling);
            string normalPath = $"{Root}/Textures/{texture}_Normal.png";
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

        static Material Air(string name, Color color)
        {
            Material material = Custom(name, "SpaceGame/Atmosphere");
            material.SetColor("_Color", color);
            return material;
        }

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

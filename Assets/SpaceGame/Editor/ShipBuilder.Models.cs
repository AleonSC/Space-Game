using UnityEngine;

namespace SpaceGame.EditorTools
{
    /// <summary>The furniture that is modelled in Blender, by Blender/decor.py. The id is also the name of the file.</summary>
    public sealed partial class ShipBuilder
    {
        Fitting Model(string id, string label)
        {
            var mesh = new MeshBuilder();
            mesh.Model(AssetLibrary.Load<GameObject>($"Models/{id}.fbx"), AssetLibrary.Find);
            return Add(id, label, mesh, mesh.Extent());
        }

        Fitting SmallModel(string id, string label)
        {
            Fitting fitting = Model(id, label);
            fitting.small = true;
            return fitting;
        }

        Fitting WallModel(string id, string label)
        {
            Fitting fitting = Model(id, label);
            fitting.mount = Mount.Wall;
            return fitting;
        }

        // ---------------------------------------------------------------- With a light

        void ArcadeCabinet() => PointLight(Model("arcade", "Arcade cabinet").transform, "Light", new Vector3(0f, 1.25f, 0.4f), new Color(0.5f, 0.95f, 0.9f), 0.3f, 2f);

        void LavaLamp() => PointLight(SmallModel("lavalamp", "Lava lamp").transform, "Light", new Vector3(0f, 0.24f, 0.12f), new Color(1f, 0.35f, 0.2f), 0.3f, 1.8f);

        void CrystalLamp() => PointLight(SmallModel("crystals", "Crystal lamp").transform, "Light", new Vector3(0f, 0.2f, 0.14f), new Color(0.45f, 0.55f, 1f), 0.3f, 1.8f);

        void Orrery() => PointLight(Model("orrery", "Orrery").transform, "Sun", new Vector3(0f, 1.09f, 0f), LampColor, 0.4f, 2.4f);

        void ChristmasTree() => PointLight(Model("christmastree", "Christmas tree").transform, "Light", new Vector3(0f, 1f, 0.55f), LampColor, 0.5f, 3f);

        void NeonSign() => PointLight(WallModel("neon", "Neon sign").transform, "Light", new Vector3(0f, 0f, 0.3f), new Color(0.85f, 0.4f, 1f), 0.5f, 2.8f);

        void FairyLights() => PointLight(WallModel("fairylights", "Fairy lights").transform, "Light", new Vector3(0f, -0.05f, 0.35f), LampColor, 0.35f, 2.8f);
    }
}

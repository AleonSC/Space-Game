using UnityEngine;

namespace SpaceGame.EditorTools
{
    /// <summary>
    /// The furniture that is modelled in Blender, by Blender/decor.py, or comes from Custom Story Maker, by Blender/storymaker.py.
    /// The id is also the name of the file.
    /// </summary>
    public sealed partial class ShipBuilder
    {
        /// <param name="boxes">The space it takes up. By default one box around everything.</param>
        Fitting Model(string id, string label, params Bounds[] boxes)
        {
            var mesh = new MeshBuilder();
            mesh.Model(AssetLibrary.Load<GameObject>($"Models/{id}.fbx"), AssetLibrary.Find);
            return Add(id, label, mesh, boxes.Length > 0 ? boxes : new[] { mesh.Extent() });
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

        void ControlConsole() => PointLight(Model("controlconsole", "Control console",
            Space(-1.03f, 1.03f, 0f, 0.95f, -0.42f, 0.42f), Space(-1.1f, 1.1f, 0.95f, 1.52f, -0.39f, -0.05f)).transform, "Light", new Vector3(0f, 1.25f, 0.3f), ScreenColor, 0.35f, 2.2f);

        void Nightstand() => PointLight(Model("nightstand", "Nightstand",
            Space(0.54f, 0.58f, 0.48f), Space(-0.24f, 0.04f, 0.58f, 0.98f, -0.2f, 0.08f)).transform, "Light", new Vector3(-0.1f, 0.88f, -0.06f), LampColor, 0.5f, 2.8f);

        void HomeBar() => PointLight(Model("homebar", "Bar",
            Space(-1.4f, 1.4f, 0f, 1.1f, 0.21f, 0.91f), Space(-1.3f, 1.3f, 0f, 2.2f, -0.91f, -0.49f)).transform, "Light", new Vector3(0f, 1.9f, 0f), LampColor, 0.5f, 3.2f);

        void VendingMachine() => PointLight(Model("vendingmachine", "Vending machine").transform, "Light", new Vector3(0.15f, 1.2f, 0.65f), ScreenColor, 0.3f, 2f);

        void HotTub() => PointLight(Model("hottub", "Hot tub",
            Space(-1.15f, 1.15f, 0f, 0.86f, -1.41f, 0.88f), Space(-0.45f, 0.45f, 0f, 0.48f, 0.88f, 1.19f), Space(-0.45f, 0.45f, 0f, 0.24f, 1.19f, 1.41f)).transform,
            "Light", new Vector3(0f, 1.05f, -0.26f), new Color(0.3f, 0.85f, 1f), 0.45f, 2.8f);

        void Jukebox() => PointLight(Model("jukebox", "Jukebox").transform, "Light", new Vector3(0f, 1.1f, 0.5f), new Color(1f, 0.55f, 0.45f), 0.4f, 2.4f);

        void HologramKoi() => PointLight(Model("hologramkoi", "Hologram koi").transform, "Light", new Vector3(0f, 1.3f, 0f), new Color(0.35f, 0.9f, 1f), 0.4f, 2.8f);

        void GiantCrystals() => PointLight(Model("bigcrystals", "Giant crystals").transform, "Light", new Vector3(0f, 0.9f, 0.6f), new Color(0.5f, 0.75f, 1f), 0.45f, 3f);

        void PhoneBooth() => PointLight(Model("phonebooth", "Phone booth").transform, "Light", new Vector3(0f, 1.9f, 0f), LampColor, 0.35f, 2.4f);

        void Candelabra() => PointLight(SmallModel("candelabra", "Candelabra").transform, "Light", new Vector3(0f, 0.55f, 0.1f), LampColor, 0.35f, 2.2f);

        void Candles() => PointLight(SmallModel("candles", "Candles").transform, "Light", new Vector3(0f, 0.5f, 0.1f), LampColor, 0.35f, 2.2f);

        void Lantern() => PointLight(SmallModel("lantern", "Lantern").transform, "Light", new Vector3(0f, 0.2f, 0.16f), LampColor, 0.4f, 2.4f);

        void Pumpkin() => PointLight(SmallModel("jackolantern", "Jack-o'-lantern").transform, "Light", new Vector3(0f, 0.22f, 0.4f), new Color(1f, 0.6f, 0.2f), 0.35f, 2f);

        void BirthdayCake() => PointLight(SmallModel("cake", "Birthday cake").transform, "Light", new Vector3(0f, 0.38f, 0.05f), LampColor, 0.25f, 1.6f);

        static readonly Color ScreenColor = new Color(0.55f, 0.85f, 1f);
    }
}

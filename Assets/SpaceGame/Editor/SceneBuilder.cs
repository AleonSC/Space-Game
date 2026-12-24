using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace SpaceGame.EditorTools
{
    /// <summary>
    /// Builds the playable scene. Runs by itself the first time the project is opened, and again on demand
    /// from the Space Game menu.
    /// </summary>
    public static class SceneBuilder
    {
        public const string ScenePath = AssetLibrary.Root + "/Scenes/Main.unity";

        /// <summary>Raise this when the builders change, so projects with an older scene are offered a rebuild.</summary>
        const string Version = "17";
        const string VersionPath = AssetLibrary.Generated + "/SceneVersion.txt";
        const string AskedKey = "SpaceGame.AskedToRebuild";

        static bool Outdated => !File.Exists(VersionPath) || File.ReadAllText(VersionPath) != Version;

        [InitializeOnLoadMethod]
        static void CheckOnLoad()
        {
            if (Application.isBatchMode || EditorApplication.isPlayingOrWillChangePlaymode) return;
            EditorApplication.update += WaitForEditor;
        }

        static void WaitForEditor()
        {
            if (EditorApplication.isCompiling || EditorApplication.isUpdating) return;
            EditorApplication.update -= WaitForEditor;
            if (!File.Exists(ScenePath))
            {
                Build();
            }
            else if (Outdated && !SessionState.GetBool(AskedKey, false))
            {
                SessionState.SetBool(AskedKey, true);
                AskToRebuild("The game has changed since Main.unity was built. Rebuild it now?");
            }
        }

        [MenuItem("Space Game/Rebuild Scene")]
        static void Rebuild() => AskToRebuild("This replaces Main.unity and the generated meshes.");

        [MenuItem("Space Game/Delete Saved Ship")]
        static void DeleteSavedShip() =>
            Delete(ShipStructure.SavePath, "Delete saved ship?", "The game starts again with the default ship.");

        [MenuItem("Space Game/Delete Station Progress")]
        static void DeleteStationProgress() =>
            Delete(StationSave.SavePath, "Delete station progress?", "The derelict stations start as new, without what you found there.");

        [MenuItem("Space Game/Delete Flight Progress")]
        static void DeleteFlightProgress() =>
            Delete(FlightSave.SavePath, "Delete flight progress?", "The ship starts again near home without damage, and all beacons are back.");

        // While playing, the game would write the files again
        [MenuItem("Space Game/Delete Saved Ship", true)]
        [MenuItem("Space Game/Delete Station Progress", true)]
        [MenuItem("Space Game/Delete Flight Progress", true)]
        static bool CanDelete() => !Application.isPlaying;

        static void Delete(string path, string title, string text)
        {
            if (EditorUtility.DisplayDialog(title, text, "Delete", "Cancel")) FileUtil.DeleteFileOrDirectory(path);
        }

        static void AskToRebuild(string reason)
        {
            if (EditorUtility.DisplayDialog("Rebuild scene?", reason + " Manual changes to the scene will be lost.", "Rebuild", "Cancel") &&
                EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                Build();
        }

        public static void Build()
        {
            try
            {
                EditorUtility.DisplayProgressBar("Space Game", "Building the scene...", 0.3f);
                RenderSetup.Apply();
                BuildScene();
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }
            Debug.Log("Space Game: scene ready. Press Play.");
        }

        static void BuildScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var assets = new AssetLibrary();

            Transform player = BuildPlayer(assets, out PlayerController controller, out Interactor interactor);
            CameraRig rig = BuildCamera(controller.head);

            var ship = new ShipBuilder(assets, player, rig);
            ship.Build();

            var space = new SpaceBuilder(assets);
            space.Build();
            ship.Flight.universe = space.Root;
            ship.Flight.space = space.Space;
            space.Space.ship = ship.Flight;
            space.Space.view = rig.cameraTransform;
            foreach (Beacon beacon in space.Beacons)
            {
                beacon.player = player;
                beacon.drone = ship.Drone;
            }
            controller.space = space.Space;
            controller.ship = ship.Flight;

            var dustObject = new GameObject("Space Dust", typeof(MeshFilter), typeof(MeshRenderer));
            dustObject.GetComponent<MeshRenderer>().sharedMaterial = assets.dust;
            var dust = dustObject.AddComponent<SpaceDust>();
            dust.ship = ship.Flight;
            dust.blackHole = space.Hole;
            dust.tesseract = space.Tesseract;
            dust.drone = ship.Drone;

            Hud hud = HudBuilder.Build(assets.blockColors);
            var game = new GameObject("Game", typeof(GameSession));
            var session = game.GetComponent<GameSession>();
            session.menu = MenuBuilder.Build(session);
            var mission = game.AddComponent<Mission>();
            mission.seat = ship.Seat;
            mission.hud = hud;
            mission.beacons = space.Beacons;
            mission.recoverSound = game.AddComponent<AudioSource>();
            mission.recoverSound.clip = AssetLibrary.Load<AudioClip>("Audio/recover.wav");
            mission.recoverSound.playOnAwake = false;
            mission.recoverSound.volume = 0.6f;
            ship.Display.mission = mission;
            ship.Airlock.hud = hud;
            ship.Drone.hud = hud;
            ship.Warp.space = space.Space;
            ship.Warp.blackHole = space.Hole;
            ship.Warp.mission = mission;
            ship.Warp.hud = hud;
            ship.Gear.space = space.Space;
            ship.Gear.mission = mission;
            ship.Gear.hud = hud;
            ship.Airlock.ramp.space = space.Space;
            ship.Docking.hud = hud;
            var derelicts = new DerelictBuilder(assets, ship, player, rig, hud);
            derelicts.BuildRelay(space.Relay.site, space.Relay.position, space.Relay.rotation);
            derelicts.BuildRefinery(space.Refinery.site, space.Refinery.position, space.Refinery.rotation);
            derelicts.BuildObservatory(space.Observatory.site, space.Observatory.position, space.Observatory.rotation);

            ship.Crew.mission = mission;
            ship.Crew.hud = hud;
            ship.Crew.ufo = space.Ufo;

            hud.ship = ship.Flight;
            hud.hull = ship.Hull;
            hud.seat = ship.Seat;
            hud.interactor = interactor;
            hud.spacewalk = interactor.spacewalk;
            hud.airlock = ship.Airlock;
            hud.drone = ship.Drone;
            hud.mission = mission;
            hud.space = space.Space;
            hud.player = controller;
            hud.view = rig.cameraTransform.GetComponent<Camera>();

            space.Ufo.ship = ship.Flight;
            space.Ufo.space = space.Space;
            space.Ufo.player = controller;
            space.Ufo.seat = ship.Seat;
            space.Ufo.spacewalk = interactor.spacewalk;
            space.Ufo.drone = ship.Drone;
            space.Ufo.view = hud.view;
            space.Ufo.hud = hud;

            ship.Flight.blackHole = space.Hole;
            space.Hole.ship = ship.Flight;
            space.Hole.cameraRig = rig;
            space.Hole.hud = hud;
            space.Hole.rumble = Loop(space.Hole.gameObject, "Audio/rumble_loop.wav", 0f);
            space.Hole.roar = Loop(space.Hole.gameObject, "Audio/disc_loop.wav", 0f);
            space.Hole.tesseract = space.Tesseract;
            hud.blackHole = space.Hole;

            ship.Flight.tesseract = space.Tesseract;
            space.Tesseract.ship = ship.Flight;
            space.Tesseract.space = space.Space;
            space.Tesseract.mission = mission;
            space.Tesseract.hud = hud;
            space.Tesseract.sun = space.Sun;
            hud.tesseract = space.Tesseract;

            var music = game.AddComponent<Music>();
            music.ship = ship.Flight;
            music.space = AssetLibrary.Load<AudioClip>("Audio/Music/space.ogg");
            music.planet = AssetLibrary.Load<AudioClip>("Audio/Music/planet.ogg");
            music.station = AssetLibrary.Load<AudioClip>("Audio/Music/station.ogg");
            music.blackHole = AssetLibrary.Load<AudioClip>("Audio/Music/black_hole.ogg");
            music.tesseract = AssetLibrary.Load<AudioClip>("Audio/tesseract_loop.wav");

            var building = player.gameObject.AddComponent<BuildMode>();
            building.player = controller;
            building.structure = ship.Structure;
            building.outside = ship.Outside;
            building.airlock = ship.Airlock;
            building.hud = hud;
            building.sound = Loop(game, "Audio/click.wav", 0.6f);
            building.sound.loop = false;
            hud.building = building;
            interactor.building = building;
            var lifeSupport = player.gameObject.AddComponent<LifeSupport>();
            lifeSupport.player = controller;
            lifeSupport.spacewalk = interactor.spacewalk;
            lifeSupport.structure = ship.Structure;
            lifeSupport.building = building;
            lifeSupport.airlock = ship.Airlock;
            lifeSupport.ship = ship.Flight;
            lifeSupport.hud = hud;

            controller.structure = ship.Structure;
            ship.Structure.ufo = space.Ufo;
            ship.Structure.reflections = RenderSetup.ApplyToScene(assets, space.Sun);
            ship.Structure.Preview();
            space.Space.Prepare();

            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            File.WriteAllText(VersionPath, Version);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }

        static Transform BuildPlayer(AssetLibrary assets, out PlayerController controller, out Interactor interactor)
        {
            var player = new GameObject("Player");
            player.transform.position = new Vector3(0f, 0.05f, 2.75f);

            var body = player.AddComponent<CharacterController>();
            body.height = 1.75f;
            body.radius = 0.28f;
            body.center = new Vector3(0f, 0.88f, 0f);
            body.stepOffset = 0.25f;
            body.skinWidth = 0.03f;
            body.minMoveDistance = 0f;
            body.slopeLimit = 50f; // up a slope of blocks

            controller = player.AddComponent<PlayerController>();
            controller.head = ShipBuilder.Child(player.transform, "Head");
            controller.head.localPosition = new Vector3(0f, 1.62f, 0f);
            controller.footsteps = player.AddComponent<AudioSource>();
            controller.footsteps.clip = AssetLibrary.Load<AudioClip>("Audio/footstep.wav");
            controller.footsteps.playOnAwake = false;
            controller.footsteps.volume = 0.25f;

            interactor = player.AddComponent<Interactor>();
            interactor.player = controller;
            interactor.spacewalk = BuildSuit(assets, player, controller);
            return player.transform;
        }

        static Spacewalk BuildSuit(AssetLibrary assets, GameObject player, PlayerController controller)
        {
            player.layer = Tether.IgnoredLayer;

            var line = new GameObject("Tether Line").AddComponent<LineRenderer>();
            line.sharedMaterial = assets.tetherLine;
            line.widthMultiplier = 0.016f;
            line.numCornerVertices = 3;
            line.generateLightingData = true;
            var tether = player.AddComponent<Tether>();
            tether.line = line;

            Transform lampHolder = ShipBuilder.Child(controller.head, "Helmet Lamp");
            lampHolder.localPosition = new Vector3(0f, 0.12f, 0.1f);
            var lamp = lampHolder.gameObject.AddComponent<Light>();
            lamp.type = LightType.Spot;
            lamp.spotAngle = 75f;
            lamp.range = 14f;
            lamp.intensity = 1.2f;
            lamp.color = new Color(0.9f, 0.95f, 1f);
            lamp.shadows = LightShadows.None;

            var suit = player.AddComponent<Spacewalk>();
            suit.player = controller;
            suit.tether = tether;
            suit.helmetLamp = lamp;
            suit.thrusterSound = Loop(player, "Audio/rcs_loop.wav", 0f);
            suit.breathingSound = Loop(player, "Audio/breathing.wav", 0.3f);
            return suit;
        }

        static AudioSource Loop(GameObject target, string clip, float volume)
        {
            var source = target.AddComponent<AudioSource>();
            source.clip = AssetLibrary.Load<AudioClip>(clip);
            source.loop = true;
            source.playOnAwake = false;
            source.volume = volume;
            return source;
        }

        static CameraRig BuildCamera(Transform anchor)
        {
            var rig = new GameObject("Camera Rig").AddComponent<CameraRig>();
            rig.anchor = anchor;
            rig.transform.position = anchor.position;

            var cameraObject = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener)) { tag = "MainCamera" };
            cameraObject.transform.SetParent(rig.transform, false);
            rig.cameraTransform = cameraObject.transform;

            var camera = cameraObject.GetComponent<Camera>();
            camera.clearFlags = CameraClearFlags.Skybox;
            camera.fieldOfView = 68f;
            camera.nearClipPlane = 0.05f;
            camera.farClipPlane = 500000f;
            camera.GetUniversalAdditionalCameraData().renderPostProcessing = true;
            return rig;
        }
    }
}

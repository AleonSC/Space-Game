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

        [InitializeOnLoadMethod]
        static void BuildOnFirstOpen()
        {
            if (File.Exists(ScenePath) || Application.isBatchMode) return;
            EditorApplication.update += WaitForEditor;
        }

        static void WaitForEditor()
        {
            if (EditorApplication.isCompiling || EditorApplication.isUpdating) return;
            EditorApplication.update -= WaitForEditor;
            if (!File.Exists(ScenePath)) Build();
        }

        [MenuItem("Space Game/Rebuild Scene")]
        static void Rebuild()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if (EditorUtility.DisplayDialog("Rebuild scene?",
                    "This replaces Main.unity and the generated meshes. Manual changes to the scene will be lost.",
                    "Rebuild", "Cancel"))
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

            Transform player = BuildPlayer(out PlayerController controller, out Interactor interactor);
            CameraRig rig = BuildCamera(controller.head);

            var ship = new ShipBuilder(assets, player, rig);
            ship.Build();

            var space = new SpaceBuilder(assets);
            space.Build();
            ship.Flight.universe = space.Root;

            var dustObject = new GameObject("Space Dust", typeof(MeshFilter), typeof(MeshRenderer));
            dustObject.GetComponent<MeshRenderer>().sharedMaterial = assets.dust;
            dustObject.AddComponent<SpaceDust>().ship = ship.Flight;

            Hud hud = HudBuilder.Build();
            var game = new GameObject("Game", typeof(GameSession));
            var mission = game.AddComponent<Mission>();
            mission.seat = ship.Seat;
            mission.hud = hud;
            mission.beacons = space.Beacons;
            mission.recoverSound = game.AddComponent<AudioSource>();
            mission.recoverSound.clip = AssetLibrary.Load<AudioClip>("Audio/recover.wav");
            mission.recoverSound.playOnAwake = false;
            mission.recoverSound.volume = 0.6f;
            ship.Display.mission = mission;

            hud.ship = ship.Flight;
            hud.hull = ship.Hull;
            hud.seat = ship.Seat;
            hud.interactor = interactor;
            hud.mission = mission;
            hud.view = rig.cameraTransform.GetComponent<Camera>();

            RenderSetup.ApplyToScene(assets, space.Sun);

            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            AssetDatabase.SaveAssets();
        }

        static Transform BuildPlayer(out PlayerController controller, out Interactor interactor)
        {
            var player = new GameObject("Player");
            player.transform.position = new Vector3(0f, 0.05f, -2.9f);

            var body = player.AddComponent<CharacterController>();
            body.height = 1.75f;
            body.radius = 0.28f;
            body.center = new Vector3(0f, 0.88f, 0f);
            body.stepOffset = 0.25f;
            body.skinWidth = 0.03f;
            body.minMoveDistance = 0f;

            controller = player.AddComponent<PlayerController>();
            controller.head = ShipBuilder.Child(player.transform, "Head");
            controller.head.localPosition = new Vector3(0f, 1.62f, 0f);
            controller.footsteps = player.AddComponent<AudioSource>();
            controller.footsteps.clip = AssetLibrary.Load<AudioClip>("Audio/footstep.wav");
            controller.footsteps.playOnAwake = false;
            controller.footsteps.volume = 0.25f;

            interactor = player.AddComponent<Interactor>();
            interactor.player = controller;
            return player.transform;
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
            camera.farClipPlane = 80000f;
            camera.GetUniversalAdditionalCameraData().renderPostProcessing = true;
            return rig;
        }
    }
}

using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace SpaceGame.EditorTools
{
    /// <summary>Render pipeline, post-processing and environment lighting.</summary>
    public static class RenderSetup
    {
        const string Folder = AssetLibrary.Root + "/Settings";
        const string PipelinePath = Folder + "/SpaceGame URP.asset";
        const string RendererPath = Folder + "/SpaceGame Renderer.asset";
        const string ProfilePath = Folder + "/SpaceGame Post Processing.asset";

        /// <summary>Creates the URP assets if they are missing and makes them the project default.</summary>
        public static void Apply()
        {
            PlayerSettings.colorSpace = ColorSpace.Linear;
            Directory.CreateDirectory(Folder);
            AssetDatabase.Refresh();

            var pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(PipelinePath);
            if (pipeline == null)
            {
                var renderer = ScriptableObject.CreateInstance<UniversalRendererData>();
                AssetDatabase.CreateAsset(renderer, RendererPath);
                ResourceReloader.ReloadAllNullIn(renderer, UniversalRenderPipelineAsset.packagePath);
                renderer.postProcessData = AssetDatabase.LoadAssetAtPath<PostProcessData>(
                    UniversalRenderPipelineAsset.packagePath + "/Runtime/Data/PostProcessData.asset");
                renderer.renderingMode = RenderingMode.ForwardPlus; // no per-object limit on lights

                pipeline = UniversalRenderPipelineAsset.Create(renderer);
                pipeline.supportsHDR = true;
                pipeline.msaaSampleCount = 4;
                pipeline.shadowDistance = 60f;
                pipeline.shadowCascadeCount = 3;
                AssetDatabase.CreateAsset(pipeline, PipelinePath);
            }

            GraphicsSettings.defaultRenderPipeline = pipeline;
            QualitySettings.renderPipeline = pipeline;
        }

        /// <returns>The reflections in the ship, which have to fit its size.</returns>
        public static ReflectionProbe ApplyToScene(AssetLibrary assets, Light sun)
        {
            RenderSettings.skybox = assets.sky;
            RenderSettings.sun = sun;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.12f, 0.13f, 0.165f);
            RenderSettings.fog = false;

            var volume = new GameObject("Post Processing").AddComponent<Volume>();
            volume.isGlobal = true;
            volume.sharedProfile = PostProcessing();

            // One capture at startup, and after building, gives metal surfaces in the cabin something to reflect.
            var probe = new GameObject("Cabin Reflections").AddComponent<ReflectionProbe>();
            probe.transform.position = new Vector3(0f, 1.3f, -1.2f);
            probe.mode = ReflectionProbeMode.Realtime;
            probe.refreshMode = ReflectionProbeRefreshMode.ViaScripting;
            probe.size = new Vector3(4.6f, 3f, 15.5f);
            probe.resolution = 128;
            probe.nearClipPlane = 0.05f;
            probe.farClipPlane = 50f;
            probe.cullingMask = ~(1 << Tether.IgnoredLayer); // not what moves around
            probe.intensity = 0.8f;
            return probe;
        }

        static VolumeProfile PostProcessing()
        {
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(ProfilePath);
            if (profile != null) return profile;

            profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, ProfilePath);

            var tonemapping = Add<Tonemapping>(profile);
            tonemapping.mode.Override(TonemappingMode.ACES);
            var bloom = Add<Bloom>(profile);
            bloom.threshold.Override(1.1f);
            bloom.intensity.Override(0.7f);
            bloom.scatter.Override(0.65f);
            var vignette = Add<Vignette>(profile);
            vignette.intensity.Override(0.22f);

            EditorUtility.SetDirty(profile);
            return profile;
        }

        static T Add<T>(VolumeProfile profile) where T : VolumeComponent
        {
            var component = profile.Add<T>();
            component.name = typeof(T).Name;
            AssetDatabase.AddObjectToAsset(component, profile);
            return component;
        }
    }
}

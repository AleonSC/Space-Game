using UnityEditor;
using UnityEngine;

namespace SpaceGame.EditorTools
{
    /// <summary>Your own music is read from disk while it plays, because whole pieces take a lot of memory.</summary>
    class MusicImporter : AssetPostprocessor
    {
        void OnPreprocessAudio()
        {
            // Only the first time, so the settings can still be changed in the inspector
            if (!assetPath.StartsWith("Assets/Resources/My Music/") || !assetImporter.importSettingsMissing) return;
            var importer = (AudioImporter)assetImporter;
            AudioImporterSampleSettings settings = importer.defaultSampleSettings;
            settings.loadType = AudioClipLoadType.Streaming;
            importer.defaultSampleSettings = settings;
        }
    }
}

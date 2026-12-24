using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace SpaceGame
{
    /// <summary>What the player has done in one <see cref="Derelict"/>.</summary>
    [Serializable]
    public class StationRecord
    {
        public string label;
        /// <summary>The power cells that were found, by their order in the station.</summary>
        public List<int> cells = new List<int>();
        public bool powered, salvaged, refilled;
    }

    /// <summary>Keeps the progress in all stations between sessions, in stations.json.</summary>
    public static class StationSave
    {
        [Serializable]
        class Content
        {
            public List<StationRecord> stations = new List<StationRecord>();
        }

        public static string SavePath => Path.Combine(Application.persistentDataPath, "stations.json");

        /// <returns>Null if the player has not done anything there yet.</returns>
        public static StationRecord Read(string label)
        {
            try
            {
                if (!File.Exists(SavePath)) return null;
                Content content = Parse(File.ReadAllText(SavePath));
                if (content != null) return content.stations.Find(record => record != null && record.label == label);
                Debug.LogWarning($"{SavePath} is damaged, so the stations start as new. The file is kept as stations.damaged.json.");
                File.Copy(SavePath, Path.ChangeExtension(SavePath, ".damaged.json"), true);
                File.Delete(SavePath);
            }
            catch (Exception error) when (error is IOException || error is UnauthorizedAccessException)
            {
                Debug.LogWarning($"The station progress could not be read: {error.Message}");
            }
            return null;
        }

        static Content Parse(string json)
        {
            try
            {
                var content = JsonUtility.FromJson<Content>(json);
                return content?.stations == null ? null : content;
            }
            catch (ArgumentException)
            {
                return null;
            }
        }

        public static void Write(IEnumerable<Derelict> stations)
        {
            var content = new Content();
            foreach (Derelict station in stations) content.stations.Add(station.Record());
            SaveFile.Write(SavePath, JsonUtility.ToJson(content, true), "station progress");
        }
    }
}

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
        const string What = "station progress";

        [Serializable]
        class Content
        {
            public List<StationRecord> stations = new List<StationRecord>();
        }

        public static string SavePath => Path.Combine(Application.persistentDataPath, "stations.json");

        /// <returns>Null if the player has not done anything there yet.</returns>
        public static StationRecord Read(string label) =>
            SaveFile.Read<Content>(SavePath, What)?.stations?.Find(record => record != null && record.label == label);

        public static void Write(IEnumerable<Derelict> stations)
        {
            var content = new Content();
            foreach (Derelict station in stations) content.stations.Add(station.Record());
            SaveFile.Write(SavePath, JsonUtility.ToJson(content, true), What);
        }
    }
}

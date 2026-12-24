using System;
using System.IO;
using UnityEngine;

namespace SpaceGame
{
    /// <summary>Reads and writes files that keep things between sessions.</summary>
    public static class SaveFile
    {
        /// <param name="what">For the message when it goes wrong, like "ship".</param>
        public static void Write(string path, string text, string what)
        {
            try
            {
                // Write a new file first, so a crash halfway never damages the old one.
                string fresh = path + ".new";
                File.WriteAllText(fresh, text);
                File.Copy(fresh, path, true);
                File.Delete(fresh);
            }
            catch (Exception error) when (error is IOException || error is UnauthorizedAccessException)
            {
                Debug.LogWarning($"The {what} could not be saved: {error.Message}");
            }
        }

        /// <returns>Null if nothing was saved, or if the file is damaged. Then it is kept under another name.</returns>
        public static T Read<T>(string path, string what) where T : class
        {
            try
            {
                if (!File.Exists(path)) return null;
                var saved = Parse<T>(File.ReadAllText(path));
                if (saved != null) return saved;
                string kept = Path.ChangeExtension(path, ".damaged.json");
                Debug.LogWarning($"{path} is damaged, so the {what} starts as new. The file is kept as {Path.GetFileName(kept)}.");
                File.Copy(path, kept, true);
                File.Delete(path);
            }
            catch (Exception error) when (error is IOException || error is UnauthorizedAccessException)
            {
                Debug.LogWarning($"The saved {what} could not be read: {error.Message}");
            }
            return null;
        }

        static T Parse<T>(string json) where T : class
        {
            try
            {
                return JsonUtility.FromJson<T>(json);
            }
            catch (ArgumentException)
            {
                return null;
            }
        }
    }
}

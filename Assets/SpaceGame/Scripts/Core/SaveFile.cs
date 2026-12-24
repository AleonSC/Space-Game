using System;
using System.IO;
using UnityEngine;

namespace SpaceGame
{
    /// <summary>Writes files that keep things between sessions.</summary>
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
    }
}

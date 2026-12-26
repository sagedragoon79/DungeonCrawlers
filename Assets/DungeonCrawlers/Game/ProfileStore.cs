using System;
using System.IO;
using DungeonCrawlers.Sim;
using UnityEngine;

namespace DungeonCrawlers.Game
{
    /// <summary>Keeps the player's progress in one file on the device.</summary>
    public sealed class ProfileStore
    {
        private readonly string _path;

        public ProfileStore(string folder) => _path = Path.Combine(folder, "profile.json");

        public Profile Load()
        {
            // The backup is there if the game was stopped between the two steps of a save.
            return new Profile(Read(_path) ?? Read(_path + ".old"), Environment.TickCount);
        }

        public void Save(Profile profile)
        {
            string fresh = _path + ".new", backup = _path + ".old";
            try
            {
                // Writing next to the old save means a full disk or a crash cannot destroy it.
                File.WriteAllText(fresh, JsonUtility.ToJson(profile.Data, true));
                if (File.Exists(_path))
                {
                    File.Delete(backup);
                    File.Move(_path, backup);
                }

                File.Move(fresh, _path);
            }
            catch (Exception problem) when (problem is IOException || problem is UnauthorizedAccessException)
            {
                Debug.LogError($"Progress could not be saved: {problem.Message}");
            }
        }

        private static SaveData Read(string path)
        {
            if (!File.Exists(path)) return null;
            try
            {
                return JsonUtility.FromJson<SaveData>(File.ReadAllText(path));
            }
            catch (Exception problem) when (problem is IOException || problem is UnauthorizedAccessException ||
                                            problem is ArgumentException)
            {
                Debug.LogError($"{path} could not be read: {problem.Message}");
                return null;
            }
        }
    }
}

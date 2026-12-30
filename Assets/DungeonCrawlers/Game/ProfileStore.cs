using System;
using System.IO;
using System.Linq;
using DungeonCrawlers.Sim;
using UnityEngine;

namespace DungeonCrawlers.Game
{
    /// <summary>One of the places for a game, as the menu shows it.</summary>
    public sealed class SaveSlot
    {
        /// <summary>Counts from 1.</summary>
        public int Number;

        /// <summary>The progress in it, only to look at. Null if the slot is empty or cannot be read.</summary>
        public Profile Profile;

        /// <summary>There is a file, but nothing can be read from it.</summary>
        public bool IsDamaged;

        public DateTime PlayedAt;

        public bool IsEmpty => Profile == null && !IsDamaged;
    }

    /// <summary>Keeps the progress of up to three games on the device, each in a file of its own.</summary>
    public sealed class ProfileStore
    {
        public const int SlotCount = 3;

        private readonly string _folder;

        public ProfileStore(string folder) => _folder = folder;

        /// <summary>What is in every slot. Changes nothing on the device.</summary>
        public SaveSlot[] Look() => Enumerable.Range(1, SlotCount).Select(Look).ToArray();

        private SaveSlot Look(int slot)
        {
            string path = PathOf(slot), backup = path + ".old";
            var found = new SaveSlot { Number = slot };
            if (!File.Exists(path) && !File.Exists(backup)) return found;
            SaveData data = Read(path) ?? Read(backup);
            found.IsDamaged = data == null;
            if (data != null) found.Profile = new Profile(data);
            found.PlayedAt = File.GetLastWriteTime(File.Exists(path) ? path : backup);
            return found;
        }

        /// <summary>The game in a slot, or a new one if it is empty.</summary>
        public Profile Load(int slot)
        {
            string path = PathOf(slot);
            // The backup is there if the game was stopped between the two steps of a save.
            SaveData data = Read(path) ?? Read(path + ".old");
            if (data != null && data.Version < SaveData.CurrentVersion) KeepCopy(path, data);
            return new Profile(data, Environment.TickCount);
        }

        public void Save(int slot, Profile profile)
        {
            string path = PathOf(slot), fresh = path + ".new", backup = path + ".old";
            try
            {
                // Writing next to the old save means a full disk or a crash cannot destroy it.
                File.WriteAllText(fresh, JsonUtility.ToJson(profile.Data, true));
                if (File.Exists(path))
                {
                    File.Delete(backup);
                    File.Move(path, backup);
                }

                File.Move(fresh, path);
            }
            catch (Exception problem) when (problem is IOException || problem is UnauthorizedAccessException)
            {
                Debug.LogError($"Progress could not be saved: {problem.Message}");
            }
        }

        /// <summary>Empties a slot for good, with every copy the game itself made of it.</summary>
        public void Delete(int slot)
        {
            string path = PathOf(slot);
            try
            {
                for (int version = 1; version < SaveData.CurrentVersion; version++) File.Delete($"{path}.v{version}");
                File.Delete(path + ".new");
                // Before the save itself, or a crash in between would bring the backup back.
                File.Delete(path + ".old");
                File.Delete(path);
            }
            catch (Exception problem) when (problem is IOException || problem is UnauthorizedAccessException)
            {
                Debug.LogError($"The save could not be deleted: {problem.Message}");
            }
        }

        /// <summary>The first slot has the name from when there was only one, so older progress is in it.</summary>
        private string PathOf(int slot) => Path.Combine(_folder, slot == 1 ? "profile.json" : $"profile-{slot}.json");

        /// <summary>Puts a save aside before this version of the game changes it for good.</summary>
        private static void KeepCopy(string path, SaveData data)
        {
            string copy = $"{path}.v{data.Version}";
            try
            {
                if (!File.Exists(copy)) File.WriteAllText(copy, JsonUtility.ToJson(data, true));
            }
            catch (Exception problem) when (problem is IOException || problem is UnauthorizedAccessException)
            {
                Debug.LogError($"The old save could not be copied: {problem.Message}");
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

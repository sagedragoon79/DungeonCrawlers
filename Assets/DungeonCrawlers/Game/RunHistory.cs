using System;
using System.IO;
using DungeonCrawlers.Sim;
using UnityEngine;

namespace DungeonCrawlers.Game
{
    /// <summary>
    /// Adds each run to a file next to the player's progress, one line of JSON per run. It never leaves the
    /// device, and the game itself never reads it.
    /// </summary>
    public sealed class RunHistory
    {
        private readonly string _path;

        public RunHistory(string folder) => _path = Path.Combine(folder, "runs.jsonl");

        public void Add(RunRecord run)
        {
            try
            {
                File.AppendAllText(_path, JsonUtility.ToJson(run) + "\n");
            }
            catch (Exception problem) when (problem is IOException || problem is UnauthorizedAccessException)
            {
                Debug.LogWarning($"The run could not be added to the history: {problem.Message}");
            }
        }
    }
}

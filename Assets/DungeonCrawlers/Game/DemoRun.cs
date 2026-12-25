using System;
using System.IO;
using DungeonCrawlers.Sim;
using UnityEngine;

namespace DungeonCrawlers.Game
{
    /// <summary>
    /// Plays the prototype without a person, so a build can be checked from a script. Start the game
    /// with "-demo folder" to get a screenshot of each formation, then frame times for a full room in
    /// the player log. The game closes by itself.
    /// </summary>
    public sealed class DemoRun
    {
        private const float SecondsPerFormation = 12f;
        private const float StressWarmupSeconds = 5f;
        private const float StressSeconds = 15f;

        private readonly string _folder;
        private readonly FrameStats _frames = new FrameStats();
        private float _time;
        private int _shots;

        private DemoRun(string folder)
        {
            _folder = folder;
            Directory.CreateDirectory(folder);
            // Otherwise the demo pauses as soon as another window takes focus.
            Application.runInBackground = true;
            // Uncapped, so the log shows how much headroom is left.
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = -1;
        }

        /// <summary>Returns null in normal play.</summary>
        public static DemoRun FromCommandLine()
        {
            string[] arguments = Environment.GetCommandLineArgs();
            int index = Array.IndexOf(arguments, "-demo");
            return index >= 0 && index + 1 < arguments.Length ? new DemoRun(arguments[index + 1]) : null;
        }

        public Vector2 Drive(CombatSim sim)
        {
            _time += Time.unscaledDeltaTime;
            int stage = (int)(_time / SecondsPerFormation);
            if (stage < 3)
            {
                sim.Formation = (Formation)stage;
                if (_shots == stage && _time > (stage + 1) * SecondsPerFormation - 1f) Capture(sim.Formation.ToString());
            }
            else
            {
                Stress(sim);
            }

            return new Vector2(Mathf.Cos(_time * 0.8f), Mathf.Sin(_time * 0.8f));
        }

        private void Stress(CombatSim sim)
        {
            sim.FillRoom = true;
            foreach (Hero hero in sim.Heroes) hero.Health = hero.Stats.MaxHealth;

            float elapsed = _time - 3f * SecondsPerFormation;
            if (elapsed < StressWarmupSeconds) return;
            _frames.Add(Time.unscaledDeltaTime);
            if (_shots == 3 && elapsed > StressSeconds - 2f) Capture("Stress");
            if (elapsed < StressSeconds) return;

            _frames.Refresh();
            Debug.Log($"DEMO {sim.EnemyCount} enemies, average {_frames.AverageMilliseconds:0.00} ms, " +
                      $"slow frames {_frames.SlowMilliseconds:0.00} ms");
            Application.Quit();
        }

        private void Capture(string label)
        {
            _shots++;
            ScreenCapture.CaptureScreenshot(Path.Combine(_folder, label + ".png"));
        }
    }
}

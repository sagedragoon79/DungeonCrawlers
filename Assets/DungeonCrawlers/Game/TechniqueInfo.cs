using DungeonCrawlers.Sim;
using UnityEngine;

namespace DungeonCrawlers.Game
{
    /// <summary>How team techniques are coloured and explained on screen.</summary>
    public static class TechniqueInfo
    {
        public static Color ColorOf(TechniqueKind kind)
        {
            switch (kind)
            {
                case TechniqueKind.MeteorVolley: return new Color(1f, 0.45f, 0.15f);
                case TechniqueKind.SunfireBlade: return new Color(1f, 0.65f, 0.2f);
                case TechniqueKind.DawnAegis: return new Color(1f, 0.92f, 0.6f);
                case TechniqueKind.Sunlance: return new Color(1f, 0.9f, 0.35f);
                case TechniqueKind.BlessedBarrage: return new Color(0.85f, 1f, 0.5f);
                case TechniqueKind.Judgement: return new Color(1f, 0.97f, 0.75f);
                case TechniqueKind.DaggerDance: return new Color(0.5f, 0.95f, 0.95f);
                case TechniqueKind.KissOfDeath: return new Color(1f, 0.25f, 0.55f);
                case TechniqueKind.FuneralSong: return new Color(0.75f, 0.45f, 1f);
                case TechniqueKind.Stampede: return new Color(0.8f, 0.95f, 0.45f);
                case TechniqueKind.Thornwall: return new Color(0.6f, 0.85f, 0.3f);
                case TechniqueKind.Whirlwind: return new Color(0.8f, 0.9f, 1f);
                case TechniqueKind.ThousandCuts: return new Color(0.95f, 0.95f, 1f);
                case TechniqueKind.WarDrums: return new Color(1f, 0.6f, 0.35f);
                default: return new Color(0.6f, 0.8f, 0.35f);
            }
        }

        /// <summary>Tells the player what the latest use of a technique achieved.</summary>
        public static string Result(TeamTechnique team)
        {
            string done = team.Technique.Kind == TechniqueKind.DawnAegis ? "healed and blocked" : "dealt";
            return $"{team.Technique.Name} {done} {Mathf.RoundToInt(team.Total):N0}";
        }

        /// <summary>The two upgrades a technique needs, and how far the party is with them.</summary>
        /// <param name="sim">The current run, or null in town.</param>
        public static string Recipe(Technique technique, CombatSim sim) =>
            $"{Half(technique.First, sim)} + {Half(technique.Second, sim)}";

        public static string Half(Upgrade half, CombatSim sim) =>
            sim == null ? half.Name : $"{half.Name} {sim.LevelOf(half)}/{Technique.Mastery}";
    }
}

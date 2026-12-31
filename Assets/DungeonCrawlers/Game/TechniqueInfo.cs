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
                case TechniqueKind.BlightedGrove: return new Color(0.6f, 0.8f, 0.35f);
                case TechniqueKind.SilentVerdict: return new Color(1f, 0.95f, 0.6f);
                case TechniqueKind.SacredGrove: return new Color(0.7f, 1f, 0.5f);
                case TechniqueKind.Eclipse: return new Color(0.85f, 0.45f, 0.75f);
                case TechniqueKind.HammersOfDawn: return new Color(1f, 0.8f, 0.25f);
                case TechniqueKind.RicochetShield: return new Color(0.5f, 0.7f, 1f);
                case TechniqueKind.BattleHymn: return new Color(0.75f, 0.8f, 1f);
                case TechniqueKind.Crossfire: return new Color(0.6f, 1f, 0.75f);
                case TechniqueKind.FalconDive: return new Color(0.8f, 0.7f, 0.45f);
                case TechniqueKind.BlackArrow: return new Color(0.6f, 0.35f, 0.9f);
                case TechniqueKind.GiantSlayer: return new Color(1f, 0.5f, 0.35f);
                case TechniqueKind.SpearRain: return new Color(0.55f, 0.9f, 0.4f);
                case TechniqueKind.WhistlingArrows: return new Color(0.65f, 0.95f, 0.8f);
                case TechniqueKind.Shadowflame: return new Color(0.8f, 0.4f, 0.9f);
                case TechniqueKind.Wildfire: return new Color(1f, 0.55f, 0.2f);
                case TechniqueKind.VoidRift: return new Color(0.55f, 0.35f, 1f);
                case TechniqueKind.Earthquake: return new Color(0.85f, 0.65f, 0.45f);
                case TechniqueKind.DragonLance: return new Color(1f, 0.4f, 0.2f);
                case TechniqueKind.ChainLightning: return new Color(0.45f, 0.85f, 1f);
                case TechniqueKind.LastRites: return new Color(1f, 0.9f, 0.75f);
                case TechniqueKind.SpringRain: return new Color(0.45f, 0.8f, 1f);
                case TechniqueKind.SoulHarvest: return new Color(0.8f, 1f, 0.85f);
                case TechniqueKind.WrathOfHeaven: return new Color(1f, 0.9f, 0.4f);
                case TechniqueKind.SpiritGuard: return new Color(0.7f, 0.9f, 1f);
                case TechniqueKind.ChoirOfLight: return new Color(1f, 0.95f, 0.7f);
                case TechniqueKind.ViperNest: return new Color(0.55f, 0.95f, 0.35f);
                case TechniqueKind.BloodFrenzy: return new Color(1f, 0.3f, 0.3f);
                case TechniqueKind.AngrySwarm: return new Color(1f, 0.85f, 0.25f);
                case TechniqueKind.InfernalAxe: return new Color(1f, 0.35f, 0.25f);
                case TechniqueKind.GhostRiders: return new Color(0.6f, 0.9f, 0.85f);
                case TechniqueKind.GrandFinale: return new Color(1f, 0.75f, 0.4f);
                case TechniqueKind.AncestralShield: return new Color(0.65f, 0.8f, 1f);
                case TechniqueKind.StormArrow: return new Color(0.5f, 0.95f, 0.9f);
                case TechniqueKind.Thunderstorm: return new Color(0.55f, 0.7f, 1f);
                case TechniqueKind.SpiritSpring: return new Color(0.5f, 1f, 0.9f);
                case TechniqueKind.BallLightning: return new Color(0.7f, 0.95f, 1f);
                case TechniqueKind.Cyclone: return new Color(0.75f, 0.95f, 0.8f);
                case TechniqueKind.RestlessDead: return new Color(0.7f, 0.5f, 0.95f);
                case TechniqueKind.FistOfThunder: return new Color(1f, 0.8f, 0.4f);
                case TechniqueKind.StormSpear: return new Color(0.6f, 0.8f, 1f);
                case TechniqueKind.SongOfAges: return new Color(0.9f, 0.75f, 1f);
                default: return Color.white;
            }
        }

        /// <summary>Tells the player what the latest use of a technique achieved.</summary>
        public static string Result(TeamTechnique team)
        {
            string done = team.Technique.Shields ? "healed and blocked"
                : team.Technique.Shape == TechniqueShape.Shelter ? "healed and dealt" : "dealt";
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

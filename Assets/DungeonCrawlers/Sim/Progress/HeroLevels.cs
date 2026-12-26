using System;

namespace DungeonCrawlers.Sim
{
    /// <summary>How heroes grow with experience they keep between runs.</summary>
    public static class HeroLevels
    {
        public const int Max = 30;

        /// <summary>From this level a hero can take a prestige class.</summary>
        public const int PrestigeLevel = 10;

        /// <summary>Health and power gained per level, as a share of what a level 1 hero has.</summary>
        private const float GrowthPerLevel = 0.02f;

        public static int ExperienceForNext(int level) => (int)(60f * MathF.Pow(level, 1.4f));

        /// <summary>Gives stats at one level what the hero should have at another.</summary>
        public static void Grow(HeroStats stats, int fromLevel, int toLevel)
        {
            float factor = Factor(toLevel) / Factor(fromLevel);
            stats.ScaleHealth(factor);
            stats.ScalePower(factor);
        }

        private static float Factor(int level) => 1f + GrowthPerLevel * (level - 1);
    }
}

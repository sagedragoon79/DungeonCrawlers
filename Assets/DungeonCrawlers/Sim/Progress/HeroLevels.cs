using System;

namespace DungeonCrawlers.Sim
{
    /// <summary>How heroes grow with experience they keep between runs.</summary>
    public static class HeroLevels
    {
        public const int Max = 60;

        /// <summary>From this level a hero can take a prestige class.</summary>
        public const int PrestigeLevel = 10;

        /// <summary>From this level a hero can master skills, which doubles their ranks.</summary>
        public const int MasteryLevel = 30;

        /// <summary>From this level a hero can take a second prestige class.</summary>
        public const int SecondPrestigeLevel = 40;

        /// <summary>From this level a hero can start a run with the second level of an upgrade.</summary>
        public const int DeepTalentLevel = 50;

        /// <summary>The levels from <see cref="MasteryLevel"/> on are meant for the experience of depth 15 and deeper.</summary>
        private const float MasteryExperience = 50000f;
        private const float MasteryExperienceGrowth = 1.08f;

        /// <summary>Health and power gained per level, as a share of what a level 1 hero has.</summary>
        private const float GrowthPerLevel = 0.02f;

        public static int ExperienceForNext(int level) => level < MasteryLevel
            ? (int)(60f * MathF.Pow(level, 1.4f))
            : (int)(MasteryExperience * MathF.Pow(MasteryExperienceGrowth, level - MasteryLevel));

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

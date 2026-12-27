using System;

namespace DungeonCrawlers.Sim
{
    /// <summary>Beating the boss opens the next depth, where enemies are tougher and rewards are better.
    /// The dungeons take turns, and every full round adds something to them.</summary>
    public static class Depths
    {
        public const int Max = 20;

        private const float HealthGrowth = 1.3f;
        private const float DamageGrowth = 1.17f;
        private const float RewardGrowth = 1.25f;

        /// <summary>From the second round on, some enemies are champions and bosses get angry.</summary>
        private const float ChampionsPerRound = 0.03f;

        public static Dungeon DungeonAt(int depth) => Dungeon.All[(depth - 1) % Dungeon.All.Count];

        /// <summary>0 on the first visit to every dungeon, 1 on the second.</summary>
        private static int RoundOf(int depth) => (depth - 1) / Dungeon.All.Count;

        public static float HealthAt(int depth) => MathF.Pow(HealthGrowth, depth - 1);
        public static float DamageAt(int depth) => MathF.Pow(DamageGrowth, depth - 1);
        public static float RewardAt(int depth) => MathF.Pow(RewardGrowth, depth - 1);

        public static void ApplyTo(SimConfig config, int depth)
        {
            config.Depth = depth;
            DungeonAt(depth).ApplyTo(config);
            int round = RoundOf(depth);
            config.ChampionChance = ChampionsPerRound * round;
            if (round > 0) config.BossRageBelow = 0.5f;
            config.RuneStones = 1 + round;
            config.EnemyHealthScale *= HealthAt(depth);
            config.EnemyDamageScale *= DamageAt(depth);
            config.GoldScale *= RewardAt(depth);
            config.HeroExperienceScale *= RewardAt(depth);
        }
    }
}

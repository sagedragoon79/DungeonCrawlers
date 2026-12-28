using System;

namespace DungeonCrawlers.Sim
{
    /// <summary>Beating the boss opens the next depth, where enemies are tougher and rewards are better.
    /// The dungeons take turns, and every full round adds something to them.</summary>
    public static class Depths
    {
        public const int Max = 30;

        private const float HealthGrowth = 1.3f;
        private const float DamageGrowth = 1.17f;
        private const float ExperienceGrowth = 1.25f;
        private const float GoldGrowth = 1.25f;

        /// <summary>From here on gold grows more slowly, because prices stay the same however deep the party goes.</summary>
        private const int RichDepth = 10;
        private const float RichGoldGrowth = 1.15f;

        /// <summary>From here on enemies grow more slowly, because heroes do too.</summary>
        private const int AbyssDepth = 20;
        private const float AbyssHealthGrowth = 1.2f;
        private const float AbyssDamageGrowth = 1.12f;

        /// <summary>From the second round on, some enemies are champions and bosses get angry.</summary>
        private const float ChampionsPerRound = 0.03f;

        public static Dungeon DungeonAt(int depth) => Dungeon.All[(depth - 1) % Dungeon.All.Count];

        /// <summary>0 on the first visit to every dungeon, 1 on the second.</summary>
        private static int RoundOf(int depth) => (depth - 1) / Dungeon.All.Count;

        public static float HealthAt(int depth) => Grow(depth, HealthGrowth, AbyssDepth, AbyssHealthGrowth);
        public static float DamageAt(int depth) => Grow(depth, DamageGrowth, AbyssDepth, AbyssDamageGrowth);
        public static float GoldAt(int depth) => Grow(depth, GoldGrowth, RichDepth, RichGoldGrowth);
        public static float ExperienceAt(int depth) => MathF.Pow(ExperienceGrowth, depth - 1);

        /// <summary>1 at the first depth. Grows by one factor down to a certain depth, and by another below it.</summary>
        private static float Grow(int depth, float factor, int until, float factorBelow) =>
            MathF.Pow(factor, Math.Min(depth, until) - 1) * MathF.Pow(factorBelow, Math.Max(0, depth - until));

        public static void ApplyTo(SimConfig config, int depth)
        {
            config.Depth = depth;
            DungeonAt(depth).ApplyTo(config);
            int round = RoundOf(depth);
            config.ChampionChance = ChampionsPerRound * round;
            if (round > 0) config.BossRageBelow = 0.5f;
            config.BossKnowsDeepMove = round > 1;
            config.RuneStones = 1 + round;
            config.EnemyHealthScale *= HealthAt(depth);
            config.EnemyDamageScale *= DamageAt(depth);
            config.GoldScale *= GoldAt(depth);
            config.HeroExperienceScale *= ExperienceAt(depth);
        }
    }
}

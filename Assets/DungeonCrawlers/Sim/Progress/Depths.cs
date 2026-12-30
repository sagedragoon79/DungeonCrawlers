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

        /// <summary>
        /// From here on marked attacks grow more slowly than bites, because health does not keep up with damage. Otherwise
        /// one mistake would kill at once instead of taking about half a hero's health. Bosses and bites, which are hard
        /// enough down there by themselves, slow down a little too.
        /// </summary>
        private const int MercyDepth = 7;

        /// <summary>
        /// Heroes wear more kinds of gear the deeper they are, and all of it together makes them this much stronger. Enemies
        /// grow by the same, on top of what they always did, so new gear is a choice rather than an easier game.
        /// </summary>
        private const float GearGrowth = 0.5f, AbyssGearGrowth = 0.01f;

        /// <summary>
        /// Marked attacks grow by this share of it only: most of the strength is damage, and one mistake shall still take
        /// about half a hero's health.
        /// </summary>
        private const float MarkedGearShare = 0.5f;

        /// <summary>By then a party has found something for every place.</summary>
        private const int DressedDepth = 13;

        /// <summary>From the second round on, some enemies are champions and bosses get angry.</summary>
        private const float ChampionsPerRound = 0.03f;

        public static Dungeon DungeonAt(int depth) => Dungeon.All[(depth - 1) % Dungeon.All.Count];

        /// <summary>0 on the first visit to every dungeon, 1 on the second.</summary>
        private static int RoundOf(int depth) => (depth - 1) / Dungeon.All.Count;

        public static float HealthAt(int depth) => Grow(depth, HealthGrowth, AbyssDepth, AbyssHealthGrowth);
        public static float DamageAt(int depth) => Grow(depth, DamageGrowth, AbyssDepth, AbyssDamageGrowth) * BiteEaseAt(depth);
        public static float MarkedDamageAt(int depth) => Ease(depth, 0.94f, 0.5f);
        public static float BossHealthAt(int depth) => Ease(depth, 0.96f, 0.7f);
        private static float BiteEaseAt(int depth) => Ease(depth, 0.98f, 0.85f);
        public static float GoldAt(int depth) => Grow(depth, GoldGrowth, RichDepth, RichGoldGrowth);
        public static float ExperienceAt(int depth) => MathF.Pow(ExperienceGrowth, depth - 1);

        public static float GearAt(int depth) =>
            1f + GearGrowth * MathF.Min(1f, (depth - 1f) / (DressedDepth - 1f)) + AbyssGearGrowth * Math.Max(0, depth - DressedDepth);

        /// <summary>1 down to <see cref="MercyDepth"/>, then smaller by a factor for every depth, but never less than the end.</summary>
        private static float Ease(int depth, float factor, float end) => MathF.Max(end, MathF.Pow(factor, Math.Max(0, depth - MercyDepth)));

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
            config.EnemyHealthScale *= HealthAt(depth) * GearAt(depth);
            config.EnemyDamageScale *= DamageAt(depth) * GearAt(depth);
            config.BossHealthScale *= BossHealthAt(depth);
            config.MarkedDamageScale *= MarkedDamageAt(depth) * (1f + MarkedGearShare * (GearAt(depth) - 1f)) / GearAt(depth);
            config.GoldScale *= GoldAt(depth);
            config.HeroExperienceScale *= ExperienceAt(depth);
        }
    }
}

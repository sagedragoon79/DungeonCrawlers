using System;

namespace DungeonCrawlers.Sim
{
    /// <summary>Beating the boss opens the next depth, where enemies are tougher and rewards are better.</summary>
    public static class Depths
    {
        public const int Max = 20;

        private const float HealthGrowth = 1.3f;
        private const float DamageGrowth = 1.17f;
        private const float RewardGrowth = 1.25f;

        public static float HealthAt(int depth) => MathF.Pow(HealthGrowth, depth - 1);
        public static float DamageAt(int depth) => MathF.Pow(DamageGrowth, depth - 1);
        public static float RewardAt(int depth) => MathF.Pow(RewardGrowth, depth - 1);

        public static void ApplyTo(SimConfig config, int depth)
        {
            config.Depth = depth;
            config.EnemyHealthScale *= HealthAt(depth);
            config.EnemyDamageScale *= DamageAt(depth);
            config.GoldScale *= RewardAt(depth);
            config.HeroExperienceScale *= RewardAt(depth);
        }
    }
}

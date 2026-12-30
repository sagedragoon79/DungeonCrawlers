using System;
using System.Collections.Generic;

namespace DungeonCrawlers.Sim
{
    /// <summary>The first boss of every dungeon comes first, in the order of <see cref="DungeonKind"/>.</summary>
    public enum BossType
    {
        BoneKing,
        Broodmother,
        CinderGolem,
        MireQueen,
        PaleLich
    }

    /// <summary>Who waits at the end of a dungeon, and how it fights. What the moves do is in <see cref="CombatSim"/>.</summary>
    public sealed class DungeonBoss
    {
        public readonly BossType Type;
        public readonly string Name;
        private readonly Action<SimConfig> _change;

        private DungeonBoss(BossType type, string name, Action<SimConfig> change)
        {
            Type = type;
            Name = name;
            _change = change;
        }

        /// <summary>The numbers in <see cref="SimConfig"/> are this boss's.</summary>
        public static readonly DungeonBoss BoneKing = new DungeonBoss(BossType.BoneKing, "The Bone King", config => { });

        public static readonly DungeonBoss Broodmother = new DungeonBoss(BossType.Broodmother, "The Broodmother", config =>
        {
            config.BossMoves = new[] { BossMove.Fan, BossMove.Charge, BossMove.Charge, BossMove.Summon };
            config.BossLastMoves = new[] { BossMove.Eggs, BossMove.Fan, BossMove.Charge, BossMove.Fan, BossMove.Charge };
            config.BossDeepMove = BossMove.Pools;
            config.BossSummon = EnemyType.Spiderling;
            config.BossSummons = 12;
            config.BossShotSlow = 1.5f;
            config.Boss.Speed *= 1.25f;
            config.Boss.Health *= 1.15f;
            config.Boss.IsUndead = false;
        });

        public static readonly DungeonBoss CinderGolem = new DungeonBoss(BossType.CinderGolem, "The Cinder Golem", config =>
        {
            config.BossMoves = new[] { BossMove.Eruptions, BossMove.Burst, BossMove.Eruptions, BossMove.Summon };
            config.BossLastMoves = new[] { BossMove.FireLines, BossMove.Eruptions, BossMove.Burst, BossMove.FireLines, BossMove.Summon };
            config.BossDeepMove = BossMove.Fan;
            config.BossSummon = EnemyType.Ember;
            config.BossSummons = 6;
            config.Boss.Speed *= 0.8f;
            config.Boss.Health *= 0.9f;
            config.Boss.Radius = 1.25f;
            config.Boss.IsUndead = false;
        });

        public static readonly DungeonBoss MireQueen = new DungeonBoss(BossType.MireQueen, "The Mire Queen", config =>
        {
            config.BossMoves = new[] { BossMove.Pools, BossMove.Charge, BossMove.Summon };
            config.BossLastMoves = new[] { BossMove.Dive, BossMove.Pools, BossMove.Charge, BossMove.Dive, BossMove.Summon };
            config.BossDeepMove = BossMove.Eruptions;
            config.BossSummon = EnemyType.Sporecap;
            config.Boss.IsUndead = false;
        });

        public static readonly DungeonBoss PaleLich = new DungeonBoss(BossType.PaleLich, "The Pale Lich", config =>
        {
            config.BossMoves = new[] { BossMove.Spiral, BossMove.Blink, BossMove.Summon };
            config.BossLastMoves = new[] { BossMove.Lanterns, BossMove.Blink, BossMove.Spiral, BossMove.Summon, BossMove.Blink };
            config.BossDeepMove = BossMove.Burst;
            config.BossSummon = EnemyType.Wraith;
            config.BossSummons = 5;
        });

        /// <summary>The bosses of all dungeons, indexed by <see cref="BossType"/>.</summary>
        public static readonly IReadOnlyList<DungeonBoss> All = new[]
        {
            BoneKing, Broodmother, CinderGolem, MireQueen, PaleLich
        };

        internal void ApplyTo(SimConfig config) => _change(config);
    }
}

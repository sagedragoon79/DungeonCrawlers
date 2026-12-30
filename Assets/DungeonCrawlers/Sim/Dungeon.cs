using System;
using System.Collections.Generic;
using System.Numerics;

namespace DungeonCrawlers.Sim
{
    public enum DungeonKind
    {
        Crypt,
        Caverns,
        Forge,
        Marsh,
        Sanctum
    }

    /// <summary>A place with its own room, enemies and boss. <see cref="Depths"/> decides which depth is where.</summary>
    public sealed class Dungeon
    {
        public readonly DungeonKind Kind;
        public readonly string Name;
        public readonly string BossName;

        /// <summary>One line for the player about what to watch out for.</summary>
        public readonly string Hint;

        /// <summary>
        /// What this place is made of: its traps, the magic of its boss, and the weapons that are found here more often.
        /// </summary>
        public readonly DamageKind Element;

        /// <summary>Elements that do more to everything in here, and those that do less.</summary>
        public readonly IReadOnlyList<DamageKind> Weak;
        public readonly IReadOnlyList<DamageKind> Tough;

        private readonly Action<SimConfig> _change;

        private Dungeon(DungeonKind kind, string name, string bossName, string hint, DamageKind element, DamageKind[] weak, DamageKind[] tough,
            Action<SimConfig> change)
        {
            Kind = kind;
            Name = name;
            BossName = bossName;
            Hint = hint;
            Element = element;
            Weak = weak;
            Tough = tough;
            _change = change;
        }

        /// <summary>The numbers in <see cref="SimConfig"/> describe the Crypt, so it only adds the hallways.</summary>
        public static readonly Dungeon Crypt = new Dungeon(DungeonKind.Crypt, "The Crypt", "The Bone King",
            "Halls full of undead, and a locked treasury",
            DamageKind.Shadow, new[] { DamageKind.Holy }, new[] { DamageKind.Poison, DamageKind.Shadow }, config =>
            {
                config.Map = new MapPlan();
                config.PillarCount = 3;
            });

        /// <summary>Indexed by <see cref="DungeonKind"/>.</summary>
        public static readonly IReadOnlyList<Dungeon> All = new[]
        {
            Crypt,
            new Dungeon(DungeonKind.Caverns, "Spider Caverns", "The Broodmother", "Swarms, and webs that slow you",
            DamageKind.Poison, new[] { DamageKind.Poison, DamageKind.Shadow }, Array.Empty<DamageKind>(), config =>
            {
                config.Map = new MapPlan
                {
                    HallWidth = 20, HallHeight = 16, ChamberWidth = 13, BendChance = 0.9f, Roughness = 3, Trap = TrapKind.Webs,
                    Layouts = new[] { MapLayout.Winding, MapLayout.Crossroads, MapLayout.Cloister },
                    Shapes = new[] { RoomShape.Open, RoomShape.Island, RoomShape.Island, RoomShape.Dividers }
                };
                config.PillarCount = 9;
                config.Spawns = new[]
                {
                    new SpawnRule(EnemyType.Spiderling, 1, 4f, 4),
                    new SpawnRule(EnemyType.Bat, 1, 4f),
                    new SpawnRule(EnemyType.Webspinner, 2, 2.5f),
                    new SpawnRule(EnemyType.Slime, 3, 3f),
                    new SpawnRule(EnemyType.Brute, 5, 2f)
                };
                config.BossMoves = new[] { BossMove.Fan, BossMove.Charge, BossMove.Charge, BossMove.Summon };
                config.BossLastMoves = new[] { BossMove.Eggs, BossMove.Fan, BossMove.Charge, BossMove.Fan, BossMove.Charge };
                config.BossDeepMove = BossMove.Pools;
                config.BossSummon = EnemyType.Spiderling;
                config.BossSummons = 12;
                config.BossShotSlow = 1.5f;
                config.EscapeDanger = EscapeDanger.Hatching;
                config.EscapeDangerSeconds = 2f;
                config.Boss.Speed *= 1.25f;
                config.Boss.Health *= 1.15f;
                config.Boss.IsUndead = false;
            }),
            new Dungeon(DungeonKind.Forge, "The Ember Forge", "The Cinder Golem", "The floor erupts, so keep moving",
            DamageKind.Fire, new[] { DamageKind.Frost }, new[] { DamageKind.Fire }, config =>
            {
                config.Map = new MapPlan
                {
                    HallWidth = 24, HallHeight = 18, ChamberWidth = 14, HallwayWidth = 7, HallwayLength = 10, BendChance = 0.3f, Traps = 3, Trap = TrapKind.Flames,
                    Layouts = new[] { MapLayout.LongHalls, MapLayout.Cloister, MapLayout.Crossroads },
                    Shapes = new[] { RoomShape.Open, RoomShape.Block, RoomShape.Columns, RoomShape.Dividers }
                };
                config.PillarCount = 4;
                config.EruptionSeconds = 5f;
                config.Spawns = new[]
                {
                    new SpawnRule(EnemyType.Skeleton, 1, 7f),
                    new SpawnRule(EnemyType.Ember, 1, 2f),
                    // Few Imps and Brutes, because there is little room in a hallway to step out of fire or around someone big.
                    new SpawnRule(EnemyType.Imp, 2, 0.8f),
                    new SpawnRule(EnemyType.Shieldbearer, 4, 1.6f),
                    new SpawnRule(EnemyType.Brute, 5, 0.5f)
                };
                config.BossMoves = new[] { BossMove.Eruptions, BossMove.Burst, BossMove.Eruptions, BossMove.Summon };
                config.BossLastMoves = new[] { BossMove.FireLines, BossMove.Eruptions, BossMove.Burst, BossMove.FireLines, BossMove.Summon };
                config.BossDeepMove = BossMove.Fan;
                config.BossSummon = EnemyType.Ember;
                config.BossSummons = 6;
                config.EscapeDanger = EscapeDanger.Cracks;
                config.EscapeDangerSeconds = 1.5f;
                config.Boss.Speed *= 0.8f;
                config.Boss.Health *= 0.9f;
                config.Boss.Radius = 1.25f;
                config.Boss.IsUndead = false;
            }),
            new Dungeon(DungeonKind.Marsh, "Rotting Marsh", "The Mire Queen", "Poison pools and charging boars",
            DamageKind.Poison, new[] { DamageKind.Fire }, new[] { DamageKind.Holy }, config =>
            {
                config.Map = new MapPlan
                {
                    HallWidth = 28, ChamberWidth = 16, HallwayWidth = 7, HallwayLength = 7, BendChance = 0.7f, Roughness = 2, Trap = TrapKind.Spores,
                    Layouts = new[] { MapLayout.Galleries, MapLayout.Winding, MapLayout.Crossroads },
                    Shapes = new[] { RoomShape.Open, RoomShape.Island, RoomShape.Island, RoomShape.Cross }
                };
                config.PillarCount = 6;
                config.Spawns = new[]
                {
                    new SpawnRule(EnemyType.Sporecap, 1, 6f),
                    new SpawnRule(EnemyType.Slime, 2, 2.5f),
                    new SpawnRule(EnemyType.Bat, 2, 4f),
                    new SpawnRule(EnemyType.Boar, 3, 1.7f),
                    new SpawnRule(EnemyType.WitchDoctor, 4, 0.8f)
                };
                config.BossMoves = new[] { BossMove.Pools, BossMove.Charge, BossMove.Summon };
                config.BossLastMoves = new[] { BossMove.Dive, BossMove.Pools, BossMove.Charge, BossMove.Dive, BossMove.Summon };
                config.BossDeepMove = BossMove.Eruptions;
                config.EscapeDanger = EscapeDanger.Flood;
                config.EscapeDangerSeconds = 0.8f;
                config.BossSummon = EnemyType.Sporecap;
                config.Boss.IsUndead = false;
            }),
            new Dungeon(DungeonKind.Sanctum, "Pale Sanctum", "The Pale Lich", "Necromancers raise the dead",
            DamageKind.Frost, new[] { DamageKind.Holy }, new[] { DamageKind.Frost }, config =>
            {
                config.Map = new MapPlan
                {
                    HallWidth = 32, HallHeight = 12, ChamberWidth = 12, BendChance = 0.2f, Traps = 5, Trap = TrapKind.Frost,
                    Layouts = new[] { MapLayout.LongHalls, MapLayout.Galleries, MapLayout.Cloister },
                    Shapes = new[] { RoomShape.Columns, RoomShape.Columns, RoomShape.Niches, RoomShape.Cross }
                };
                config.PillarCount = 8;
                config.Spawns = new[]
                {
                    new SpawnRule(EnemyType.Skeleton, 1, 8f),
                    new SpawnRule(EnemyType.Wraith, 2, 3f),
                    new SpawnRule(EnemyType.Shieldbearer, 3, 3f),
                    new SpawnRule(EnemyType.Archer, 3, 1.5f),
                    new SpawnRule(EnemyType.Necromancer, 4, 1.2f)
                };
                config.BossMoves = new[] { BossMove.Spiral, BossMove.Blink, BossMove.Summon };
                config.BossLastMoves = new[] { BossMove.Lanterns, BossMove.Blink, BossMove.Spiral, BossMove.Summon, BossMove.Blink };
                config.BossDeepMove = BossMove.Burst;
                config.EscapeDanger = EscapeDanger.Volleys;
                config.EscapeDangerSeconds = 2.2f;
                config.BossSummon = EnemyType.Wraith;
                config.BossSummons = 5;
            })
        };

        public void ApplyTo(SimConfig config)
        {
            config.Dungeon = this;
            config.BossKind = Element;
            _change(config);
        }

        /// <summary>Turns a run that is under way into this dungeon. Keeps everything a dungeon has no say in.</summary>
        public void ReplaceIn(SimConfig config)
        {
            var fresh = new SimConfig();
            ApplyTo(fresh);
            config.Dungeon = this;
            config.Map = fresh.Map;
            config.PillarCount = fresh.PillarCount;
            config.EruptionSeconds = fresh.EruptionSeconds;
            config.Spawns = fresh.Spawns;
            config.Boss = fresh.Boss;
            config.BossKind = fresh.BossKind;
            config.BossMoves = fresh.BossMoves;
            config.BossLastMoves = fresh.BossLastMoves;
            config.BossDeepMove = fresh.BossDeepMove;
            config.BossSummon = fresh.BossSummon;
            config.BossSummons = fresh.BossSummons;
            config.BossShotSlow = fresh.BossShotSlow;
            config.EscapeDanger = fresh.EscapeDanger;
            config.EscapeDangerSeconds = fresh.EscapeDangerSeconds;
        }
    }
}

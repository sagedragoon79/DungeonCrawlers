using System;
using System.Collections.Generic;
using System.Linq;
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

    /// <summary>A place with its own room, enemies and bosses. How hard it is depends on the depth, see <see cref="Depths"/>.</summary>
    public sealed class Dungeon
    {
        public readonly DungeonKind Kind;
        public readonly string Name;

        /// <summary>One of them waits at the end. The first is the one everybody meets first. See <see cref="SimConfig.BossIndex"/>.</summary>
        public readonly IReadOnlyList<DungeonBoss> Bosses;

        /// <summary>One line for the player about what to watch out for.</summary>
        public readonly string Hint;

        /// <summary>
        /// What this place is made of: its traps, the magic of its boss, and the weapons that are found here more often.
        /// </summary>
        public readonly DamageKind Element;

        /// <summary>Elements that do more to everything in here, and those that do less.</summary>
        public readonly IReadOnlyList<DamageKind> Weak;
        public readonly IReadOnlyList<DamageKind> Tough;

        /// <summary>Joins the others from <see cref="NewcomerDepth"/> on, and the second one from <see cref="StrangerDepth"/>.</summary>
        public readonly IReadOnlyList<SpawnRule> Deeper;
        public const int NewcomerDepth = 6;
        public const int StrangerDepth = 16;

        /// <summary>From here on the maps are larger, and those two come more often.</summary>
        public const int OldestDepth = 21;
        private const float OldestShare = 1.5f;
        private const int OldestRooms = 2, OldestWidth = 12, OldestHeight = 8;

        /// <summary>What this place is called further down, one name for every five depths. See <see cref="Depths.LookOf"/>.</summary>
        public IReadOnlyList<string> Places => PlacesOf[(int)Kind];

        private static readonly string[][] PlacesOf =
        {
            new[] { "Tidy Tombs", "Broken Tombs", "Flooded Tombs", "Bone Halls", "Oldest Vaults" },
            new[] { "Web Tunnels", "Moss Caves", "Crystal Caves", "Dead Nests", "The First Nest" },
            new[] { "Forge Halls", "Cold Forges", "Burning Halls", "Ash Halls", "Star Forge" },
            new[] { "Green Marsh", "Drowned Woods", "Mushroom Bog", "Black Water", "Old Roots" },
            new[] { "White Halls", "Fallen Halls", "Frozen Halls", "Night Halls", "Golden Halls" }
        };

        /// <summary>That many more lie around a key from <see cref="StrangerDepth"/> on.</summary>
        private const int MoreSleepers = 4;

        /// <summary>Makes up for enemies that are more dangerous than elsewhere, so that a depth is equally hard in every dungeon.</summary>
        private float EnemyDamage { get; set; } = 1f;

        private readonly Action<SimConfig> _change;

        private Dungeon(DungeonKind kind, string name, string hint, DamageKind element, DamageKind[] weak, DamageKind[] tough,
            SpawnRule newcomer, SpawnRule stranger, Action<SimConfig> change, params DungeonBoss[] bosses)
        {
            Kind = kind;
            Name = name;
            Bosses = bosses;
            Hint = hint;
            Element = element;
            Weak = weak;
            Tough = tough;
            Deeper = new[] { newcomer, stranger };
            _change = change;
        }

        /// <summary>The numbers in <see cref="SimConfig"/> describe the Crypt, so it only adds the hallways.</summary>
        public static readonly Dungeon Crypt = new Dungeon(DungeonKind.Crypt, "The Crypt",
            "Hordes of undead in narrow halls",
            DamageKind.Shadow, new[] { DamageKind.Holy }, new[] { DamageKind.Poison, DamageKind.Shadow },
            new SpawnRule(EnemyType.Ghoul, 2, 2.5f), new SpawnRule(EnemyType.Banshee, 3, 1.5f), config =>
            {
                config.Map = new MapPlan { SpecialRooms = SpecialRoom.For(DungeonKind.Crypt) };
                config.PillarCount = 3;
            }, DungeonBoss.BoneKing, DungeonBoss.HeadlessRider);

        /// <summary>Indexed by <see cref="DungeonKind"/>.</summary>
        public static readonly IReadOnlyList<Dungeon> All = new[]
        {
            Crypt,
            new Dungeon(DungeonKind.Caverns, "Spider Caverns", "Swarms, and webs that slow you",
            DamageKind.Poison, new[] { DamageKind.Poison, DamageKind.Shadow }, Array.Empty<DamageKind>(),
            new SpawnRule(EnemyType.BroodCarrier, 2, 1.2f), new SpawnRule(EnemyType.Leaper, 3, 2f), config =>
            {
                config.Map = new MapPlan
                {
                    HallWidth = 20, HallHeight = 16, ChamberWidth = 13, BendChance = 0.9f, Roughness = 3, Trap = TrapKind.Webs,
                    Style = MapStyle.Winding, SpecialRooms = SpecialRoom.For(DungeonKind.Caverns), Winding = 0.65f, OpenLoops = 2,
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
                config.EscapeDanger = EscapeDanger.Hatching;
                config.EscapeDangerSeconds = 2f;
            }, DungeonBoss.Broodmother, DungeonBoss.NightShrieker) { EnemyDamage = 1.1f },
            new Dungeon(DungeonKind.Forge, "The Ember Forge", "The floor erupts, so keep moving",
            DamageKind.Fire, new[] { DamageKind.Frost }, new[] { DamageKind.Fire },
            new SpawnRule(EnemyType.Salamander, 2, 1.1f), new SpawnRule(EnemyType.HollowArmor, 3, 1.2f), config =>
            {
                config.Map = new MapPlan
                {
                    HallWidth = 24, HallHeight = 18, ChamberWidth = 14, HallwayWidth = 7, HallwayLength = 10, BendChance = 0.3f, Traps = 3, Trap = TrapKind.Flames,
                    Style = MapStyle.LongHalls, SpecialRooms = SpecialRoom.For(DungeonKind.Forge), LongRooms = 0.6f, LargestWidth = 116, LargestHeight = 84,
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
                config.EscapeDanger = EscapeDanger.Cracks;
                config.EscapeDangerSeconds = 1.5f;
            }, DungeonBoss.CinderGolem, DungeonBoss.EmberDrake) { EnemyDamage = 0.6f },
            new Dungeon(DungeonKind.Marsh, "Rotting Marsh", "Poison pools and charging boars",
            DamageKind.Poison, new[] { DamageKind.Fire }, new[] { DamageKind.Holy },
            new SpawnRule(EnemyType.BileToad, 2, 0.7f), new SpawnRule(EnemyType.Wisp, 3, 1.2f), config =>
            {
                config.Map = new MapPlan
                {
                    HallWidth = 28, ChamberWidth = 16, HallwayWidth = 7, HallwayLength = 7, BendChance = 0.7f, Roughness = 2, Trap = TrapKind.Spores,
                    Style = MapStyle.Islands, SpecialRooms = SpecialRoom.For(DungeonKind.Marsh), Rooms = 11, ChamberShrink = 6, LargeRooms = 0.25f, Loops = 8,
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
                config.EscapeDanger = EscapeDanger.Flood;
                config.EscapeDangerSeconds = 0.8f;
            }, DungeonBoss.MireQueen, DungeonBoss.HungryBloom) { EnemyDamage = 0.43f },
            new Dungeon(DungeonKind.Sanctum, "Pale Sanctum", "Necromancers raise the dead",
            DamageKind.Frost, new[] { DamageKind.Holy }, new[] { DamageKind.Frost },
            new SpawnRule(EnemyType.Gargoyle, 2, 2.2f), new SpawnRule(EnemyType.Cantor, 3, 0.8f), config =>
            {
                config.Map = new MapPlan
                {
                    HallWidth = 32, HallHeight = 12, ChamberWidth = 12, BendChance = 0.2f, Traps = 5, Trap = TrapKind.Frost,
                    Style = MapStyle.Mirrored, SpecialRooms = SpecialRoom.For(DungeonKind.Sanctum),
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
                config.EscapeDanger = EscapeDanger.Volleys;
                config.EscapeDangerSeconds = 2.2f;
            }, DungeonBoss.PaleLich, DungeonBoss.FallenSeraph)
        };

        /// <summary>The boss is the one <see cref="SimConfig.BossIndex"/> asks for, so set that first.</summary>
        public void ApplyTo(SimConfig config)
        {
            config.Dungeon = this;
            config.BossKind = Element;
            _change(config);
            Deepen(config);
            config.BossHere.ApplyTo(config);
        }

        /// <summary>Evens out how dangerous the dungeons are. Marked attacks change by half of it, because each of them shall still hurt.</summary>
        public void EaseIn(SimConfig config)
        {
            config.EnemyDamageScale *= EnemyDamage;
            config.MarkedDamageScale *= (1f + EnemyDamage) * 0.5f / EnemyDamage;
        }

        private void Deepen(SimConfig config)
        {
            if (config.Depth < NewcomerDepth) return;
            bool isStrange = config.Depth >= StrangerDepth;
            bool isOldest = config.Depth >= OldestDepth;
            float share = isOldest ? OldestShare : 1f;
            config.Spawns = config.Spawns
                .Concat(Deeper.Take(isStrange ? 2 : 1).Select(r => new SpawnRule(r.Type, r.FromWave, r.Weight * share, r.Pack))).ToArray();
            if (isStrange) config.Map.Sleepers += MoreSleepers;
            if (!isOldest) return;
            config.Map.MostRooms += OldestRooms;
            config.Map.LargestWidth += OldestWidth;
            config.Map.LargestHeight += OldestHeight;
        }

        /// <summary>
        /// Turns a run that is under way into this dungeon, with the boss <see cref="SimConfig.BossIndex"/> asks for.
        /// Keeps everything a dungeon has no say in.
        /// </summary>
        /// <param name="floorsBelow">How many stairs the party has taken, because what waits there depends on the depth it has reached.</param>
        public void ReplaceIn(SimConfig config, int floorsBelow = 0)
        {
            var fresh = new SimConfig { BossIndex = config.BossIndex, Depth = config.Depth + floorsBelow };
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

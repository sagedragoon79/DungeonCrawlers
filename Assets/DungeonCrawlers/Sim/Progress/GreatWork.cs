using System;
using System.Collections.Generic;

namespace DungeonCrawlers.Sim
{
    /// <summary>
    /// Something big the guild builds in town for a lot of gold. Unlike a <see cref="GuildUpgrade"/> it changes what
    /// happens in a run. <see cref="Profile"/> puts it to work.
    /// </summary>
    public sealed class GreatWork
    {
        /// <summary>Written to save files, so it must never change.</summary>
        public readonly string Id;

        public readonly string Name;
        public readonly int MaxRank;
        private readonly float _firstCost;
        private readonly float _costGrowth;
        private readonly Func<int, string> _describe;

        private GreatWork(string id, string name, int maxRank, float firstCost, float costGrowth, Func<int, string> describe)
        {
            Id = id;
            Name = name;
            MaxRank = maxRank;
            _firstCost = firstCost;
            _costGrowth = costGrowth;
            _describe = describe;
        }

        /// <summary>What it does now, or for one that is not built yet what the first rank would do.</summary>
        public string Describe(int rank) => _describe(Math.Max(1, rank));

        public int CostAfter(int rank) => Prices.RoundDown(_firstCost * MathF.Pow(_costGrowth, rank));

        public static readonly GreatWork WarRoom = new GreatWork("war-room", "War room", 3, 75000f, 2.5f,
            rank => rank == 1 ? "Every run begins with a free upgrade card." : $"Every run begins with {rank} free upgrade cards.");

        public static readonly GreatWork RunicAnvil = new GreatWork("runic-anvil", "Runic anvil", 1, 300000f, 1f,
            rank => "Every weapon holds one more rune.");

        public static readonly GreatWork PhoenixStatue = new GreatWork("phoenix-statue", "Phoenix statue", 1, 1000000f, 1f,
            rank => "Once per run, when all four heroes have fallen, they rise again in a burst of flame.");

        private const int HallPercent = 2;

        /// <summary>There is always a next rank to save for.</summary>
        public static readonly GreatWork HallOfHeroes = new GreatWork("hall-of-heroes", "Hall of heroes", 50, 50000f, 1.15f,
            rank => $"Every hero has {HallPercent * rank}% more health, damage and healing.");

        /// <summary>How much stronger the <see cref="HallOfHeroes"/> makes every hero, as a factor.</summary>
        public static float HallStrength(int rank) => 1f + HallPercent * rank / 100f;

        public static readonly IReadOnlyList<GreatWork> All = new[] { WarRoom, RunicAnvil, PhoenixStatue, HallOfHeroes };
    }
}

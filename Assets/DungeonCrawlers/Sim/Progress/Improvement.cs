using System;
using System.Collections.Generic;

namespace DungeonCrawlers.Sim
{
    /// <summary>A permanent improvement bought rank by rank. <typeparamref name="T"/> is what it changes.</summary>
    public abstract class Improvement<T>
    {
        /// <summary>Written to save files, so it must never change.</summary>
        public readonly string Id;

        public readonly string Name;
        public readonly int MaxRank;
        private readonly string _effect;
        private readonly int _percentPerRank;
        private readonly Action<T, float> _apply;

        /// <param name="effect">What gets better, such as "Health". Shown with the total percentage.</param>
        /// <param name="apply">Receives the total bonus as a factor, such as 1.24 for 24%.</param>
        protected Improvement(string id, string name, string effect, int percentPerRank, int maxRank, Action<T, float> apply)
        {
            Id = id;
            Name = name;
            MaxRank = maxRank;
            _effect = effect;
            _percentPerRank = percentPerRank;
            _apply = apply;
        }

        public string Describe(int rank) => Describe(rank, MaxRank);

        /// <param name="maxRank">The highest rank that can be reached for now.</param>
        public string Describe(int rank, int maxRank) =>
            rank == 0 ? $"{_effect} +{_percentPerRank}%"
            : rank >= maxRank ? $"{_effect} +{rank * _percentPerRank}%"
            : $"{_effect} +{rank * _percentPerRank}%, next +{(rank + 1) * _percentPerRank}%";

        public void ApplyTo(T target, int rank) => _apply(target, 1f + rank * _percentPerRank / 100f);
    }

    /// <summary>Learnt in the training hall for skill points, one point per rank.</summary>
    public sealed class Skill : Improvement<HeroStats>
    {
        /// <summary>The most ranks before <see cref="HeroLevels.MasteryLevel"/>.</summary>
        public const int BasicRanks = 5;
        private const int MasteredRanks = 10;

        /// <summary>What it costs to always start with one more level of one of the class's run upgrades.</summary>
        public const int TalentPoints = 2;
        public const int TalentLevel = 5;

        private Skill(string id, string name, string effect, int percentPerRank, Action<HeroStats, float> apply)
            : base(id, name, effect, percentPerRank, MasteredRanks, apply)
        {
        }

        /// <summary>The highest rank a hero of this level can learn.</summary>
        public static int RanksAt(int level) => level < HeroLevels.MasteryLevel ? BasicRanks : MasteredRanks;

        /// <summary>How many levels of one run upgrade a hero of this level can start with.</summary>
        public static int TalentRanksAt(int level) =>
            level < TalentLevel ? 0 : level < HeroLevels.DeepTalentLevel ? 1 : 2;

        // Only numbers that mean the same thing for every class belong here.
        public static readonly IReadOnlyList<Skill> All = new[]
        {
            new Skill("might", "Might", "Damage and healing", 6, (s, factor) => s.ScalePower(factor)),
            new Skill("toughness", "Toughness", "Health", 8, (s, factor) => s.ScaleHealth(factor)),
            new Skill("quickness", "Quickness", "Attack speed", 5, (s, factor) => s.Cooldown /= factor),
            new Skill("focus", "Focus", "Ability recharge", 6, (s, factor) => s.SignatureCooldown /= factor)
        };
    }

    /// <summary>Forged at the blacksmith for gold. Every class has its own set.</summary>
    public sealed class Gear : Improvement<HeroStats>
    {
        /// <summary>The weapon also decides how many runes a hero can use.</summary>
        internal const string WeaponId = "weapon";

        /// <summary>Ranks above this one are masterwork, for heroes who have been deep down.</summary>
        public const int PlainRanks = 10;
        private const int MasterworkRanks = 20;
        private const float FirstCost = 60f;
        private const float CostGrowth = 1.45f;

        private Gear(string id, string name, string effect, int percentPerRank, Action<HeroStats, float> apply)
            : base(id, name, effect, percentPerRank, MasterworkRanks, apply)
        {
        }

        public static int CostAfter(int rank) => Prices.RoundDown(FirstCost * MathF.Pow(CostGrowth, rank));

        public static readonly IReadOnlyList<Gear> All = new[]
        {
            new Gear(WeaponId, "Weapon", "Damage and healing", 8, (s, factor) => s.ScalePower(factor)),
            new Gear("armour", "Armour", "Health", 8, (s, factor) => s.ScaleHealth(factor)),
            new Gear("charm", "Charm", "Ability recharge", 5, (s, factor) => s.SignatureCooldown /= factor)
        };
    }

    /// <summary>Bought at the guild hall for gold. Helps every party, whatever its classes.</summary>
    public sealed class GuildUpgrade : Improvement<SimConfig>
    {
        private const float FirstCost = 150f;
        private const float CostGrowth = 1.8f;

        private GuildUpgrade(string id, string name, string effect, int percentPerRank, Action<SimConfig, float> apply)
            : base(id, name, effect, percentPerRank, 5, apply)
        {
        }

        public static int CostAfter(int rank) => Prices.RoundDown(FirstCost * MathF.Pow(CostGrowth, rank));

        public static readonly IReadOnlyList<GuildUpgrade> All = new[]
        {
            new GuildUpgrade("treasure-maps", "Treasure maps", "Gold found", 10, (c, factor) => c.GoldScale *= factor),
            new GuildUpgrade("old-stories", "Old stories", "Hero experience", 10, (c, factor) => c.HeroExperienceScale *= factor),
            new GuildUpgrade("lodestone", "Lodestone", "Pickup reach", 15, (c, factor) => c.PickupRadius *= factor),
            new GuildUpgrade("field-medicine", "Field medicine", "Revive speed", 20, (c, factor) => c.ReviveSeconds /= factor)
        };
    }

    internal static class Prices
    {
        /// <summary>A new round of adventurers in the tavern.</summary>
        public const int NewOffers = 250;

        /// <summary>Three other omens at the fortune teller.</summary>
        public const int NewOmens = 150;

        /// <summary>What the next hero asks. Fame makes heroes expensive.</summary>
        public static int HeroAfter(int heroes) => RoundDown(600f * MathF.Pow(1.06f, Math.Max(0, heroes - CombatSim.PartySize)));

        public static int RoundDown(float cost) => (int)(cost / 5f) * 5;
    }
}

using System;
using System.Collections.Generic;
using System.Numerics;

namespace DungeonCrawlers.Sim
{
    public enum ShrineKind
    {
        /// <summary>Offers a choice of blessings.</summary>
        Altar,

        /// <summary>Offers gold for a harder run. It falls asleep when the boss arrives.</summary>
        Idol
    }

    public sealed class ShrineStats
    {
        public ShrineKind Kind;

        /// <summary>When it appears, in seconds since the start of the run.</summary>
        public float AppearsAt;

        /// <summary>Seconds to charge with nobody who can pray.</summary>
        public float ChargeSeconds;
    }

    /// <summary>Charges while the party stays beside it, then makes an offer once.</summary>
    public sealed class Shrine : Locked
    {
        public readonly ShrineStats Stats;

        /// <summary>What an altar has to offer. Empty for an idol, whose bargains are in <see cref="SimConfig"/>.</summary>
        public readonly IReadOnlyList<Blessing> Blessings;

        public Shrine(ShrineStats stats, Vector2 position, IReadOnlyList<Blessing> blessings) : base(position, stats.ChargeSeconds)
        {
            Stats = stats;
            Blessings = blessings;
        }

        public ShrineKind Kind => Stats.Kind;
    }

    /// <summary>What a cursed idol asks for its gold.</summary>
    public sealed class Bargain
    {
        public string Name;

        /// <summary>Before <see cref="SimConfig.GoldScale"/>.</summary>
        public int Gold;

        /// <summary>Each one makes every enemy stronger until the run ends.</summary>
        public int Curses;
    }

    public enum BlessingKind
    {
        War,
        Swiftness,
        Stone,
        Life,
        Renewal,
        Insight,
        Wind
    }

    /// <summary>A gift of an altar to the whole party, which lasts until the run ends.</summary>
    public sealed class Blessing
    {
        public readonly BlessingKind Kind;
        public readonly string Name;
        public readonly string Description;

        /// <summary>How fast the party walks, compared with before.</summary>
        public readonly float WalkSpeed;
        private readonly Action<HeroStats> _apply;

        private Blessing(BlessingKind kind, string name, string description, Action<HeroStats> apply, float walkSpeed = 1f)
        {
            Kind = kind;
            Name = name;
            Description = description;
            WalkSpeed = walkSpeed;
            _apply = apply;
        }

        public void ApplyTo(HeroStats stats) => _apply(stats);

        /// <summary>In the order of <see cref="BlessingKind"/>.</summary>
        public static readonly IReadOnlyList<Blessing> All = new[]
        {
            new Blessing(BlessingKind.War, "War", "Everyone deals 12% more damage and heals 12% more", s => s.ScalePower(1.12f)),
            new Blessing(BlessingKind.Swiftness, "Swiftness", "Everyone attacks 12% faster", s => s.Cooldown /= 1.12f),
            new Blessing(BlessingKind.Stone, "Stone", "Everyone takes 12% less damage", s => s.DamageTaken *= 0.88f),
            new Blessing(BlessingKind.Life, "Life", "Everyone has 20% more health", s => s.ScaleHealth(1.2f)),
            new Blessing(BlessingKind.Renewal, "Renewal", "Everyone regains 1% of their health each second", s => s.Renewal += 0.01f),
            new Blessing(BlessingKind.Insight, "Insight", "Signature abilities return 25% sooner", s => s.SignatureCooldown *= 0.75f),
            new Blessing(BlessingKind.Wind, "Wind", "The party walks 15% faster and attacks 5% faster", s => s.Cooldown /= 1.05f, 1.15f)
        };
    }
}

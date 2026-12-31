using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace DungeonCrawlers.Sim
{
    /// <summary>A random bonus on an item. Its size is rolled for each item and grows with the item's level.</summary>
    public sealed class Affix
    {
        /// <summary>A bonus at item level 1, as a share of the same bonus at the highest level.</summary>
        private const float FirstShare = 0.25f;

        /// <summary>The same for bonuses that would do too little otherwise, such as a cloak against fire.</summary>
        private const float SteadyShare = 0.6f;

        /// <summary>The worst roll, as a share of the best one.</summary>
        private const float WorstRoll = 0.6f;

        /// <summary>Written to save files, so it must never change.</summary>
        public readonly string Id;

        /// <summary>What gets better, such as "Attack speed". Has a {0} for the number if it doesn't come last.</summary>
        private readonly string _effect;

        /// <summary>For names such as "Cruel Bow of Haste".</summary>
        public readonly string Prefix;
        public readonly string Suffix;

        /// <summary>The best roll at the highest item level, in percent.</summary>
        private readonly float _best;

        /// <summary>Values are whole numbers of these, in percent. Small bonuses are counted in tenths.</summary>
        private readonly float _unit;

        /// <summary>What one percent is worth to a hero, compared with one percent of damage.</summary>
        private readonly float _worth;
        private readonly float _first;
        private readonly Action<HeroStats, float> _apply;

        private Affix(string id, string effect, string prefix, string suffix, float best, float worth, Action<HeroStats, float> apply,
            float unit = 1f, float first = FirstShare)
        {
            Id = id;
            _effect = effect;
            Prefix = prefix;
            Suffix = suffix;
            _best = best;
            _worth = worth;
            _apply = apply;
            _unit = unit;
            _first = first;
        }

        /// <summary>What only one kind of charm does, told in a whole sentence.</summary>
        private static Affix Charm(string id, string effect, float best, float worth, Action<HeroStats, float> apply, float unit = 1f) =>
            new Affix(id, effect, "", "", best, worth, apply, unit, SteadyShare);

        /// <summary>Of several heroes who bring this to the party, only the one with the most counts.</summary>
        public bool OnlyBestCounts => this == PartyPower || this == PartyGuard || this == PartyRenewal || this == PartyRecharge
            || this == PartySpeed || this == SureFooting || this == TornMap;

        /// <summary>The best roll at an item level, in units.</summary>
        private float BestAt(int level) => _best / _unit * (_first + (1f - _first) * (level - 1) / (Item.MaxLevel - 1));

        /// <param name="roll">From 0 for the worst to 1 for the best.</param>
        /// <param name="share">How big the bonus is on this kind of item.</param>
        public int Roll(int level, float roll, float share = 1f) =>
            Math.Max(1, (int)MathF.Round(BestAt(level) * share * (WorstRoll + (1f - WorstRoll) * roll)));

        /// <summary>The same roll on an item of another level.</summary>
        public int Rescale(int value, int fromLevel, int toLevel) =>
            Math.Max(value, (int)MathF.Round(value * BestAt(toLevel) / BestAt(fromLevel)));

        /// <param name="leaning">What the hero should be good at. Null for a bit of everything.</param>
        public float WorthOf(float value, HeroRole? leaning = null)
        {
            float worth = value * _unit * _worth;
            if (leaning == null) return worth;
            HeroRole? role = ForDamage.Contains(this) ? HeroRole.Damage : ForTanks.Contains(this) ? HeroRole.Tank
                : ForSupport.Contains(this) ? HeroRole.Support : (HeroRole?)null;
            return role == null ? worth : worth * (role == leaning ? WantedWorth : UnwantedWorth);
        }

        /// <summary>The number on the item, to find the biggest one.</summary>
        public float PercentOf(float value) => value * _unit;

        public string Describe(int value)
        {
            string number = (value * _unit).ToString("0.##", CultureInfo.InvariantCulture);
            return _effect.Contains("{0}") ? string.Format(_effect, number) : $"{_effect} +{number}%";
        }

        /// <param name="value">All bonuses of this kind the hero wears, added together.</param>
        public void ApplyTo(HeroStats stats, float value) => _apply(stats, value * _unit / 100f);

        /// <summary>Wasted on a hero who never heals anyone.</summary>
        public bool IsFor(HeroClass heroClass) => this != Healing || heroClass == HeroClass.Cleric || heroClass == HeroClass.Paladin ||
            heroClass == HeroClass.Druid || heroClass == HeroClass.Bard || heroClass == HeroClass.Shaman;

        // How strong and how tough a hero is

        public static readonly Affix Power = new Affix("power", "Damage and healing", "Cruel", "Might", 16f, 1f, (s, by) => s.ScalePower(1f + by));
        public static readonly Affix Health = new Affix("health", "Health", "Sturdy", "the Bear", 16f, 0.8f, (s, by) => s.ScaleHealth(1f + by));
        public static readonly Affix Recharge = new Affix("recharge", "Ability recharge", "Mystic", "Focus", 14f, 0.6f,
            (s, by) => s.ScaleRecharge(1f / (1f + by)));
        public static readonly Affix Haste = new Affix("haste", "Attack speed", "Swift", "Haste", 10f, 1.2f, (s, by) => s.Cooldown /= 1f + by);
        public static readonly Affix CritChance = new Affix("crit-chance", "Critical hit chance", "Keen", "Precision", 7f, 1f,
            (s, by) => s.CritChance += by, 0.5f);
        public static readonly Affix CritDamage = new Affix("crit-damage", "Critical damage", "Savage", "Slaughter", 35f, 0.2f,
            (s, by) => s.CritDamage += by);
        public static readonly Affix BigEnemies = new Affix("big-enemies", "Damage to brutes and bosses", "Giant's", "the Giantslayer", 20f, 0.35f,
            (s, by) => s.BigEnemyDamage *= 1f + by);
        public static readonly Affix AbilityPower = new Affix("ability-power", "Power of abilities", "Arcane", "Sorcery", 20f, 0.45f,
            (s, by) => s.ScaleAbilities(1f + by));
        public static readonly Affix AbilityArea = new Affix("ability-area", "Size of the button ability", "Vast", "the Horizon", 18f, 0.45f,
            (s, by) => s.SignatureRadius *= 1f + by);
        public static readonly Affix LifeSteal = new Affix("life-steal", "Damage returned as health", "Vampiric", "the Leech", 0.6f, 16f,
            (s, by) => s.LifeSteal += by, 0.1f);
        public static readonly Affix Healing = new Affix("healing", "Healing", "Blessed", "Mercy", 16f, 0.5f, (s, by) => s.ScaleHealing(1f + by));
        public static readonly Affix Protection = new Affix("protection", "Damage blocked", "Hardened", "Warding", 7f, 1.2f,
            (s, by) => s.DamageTaken *= 1f - by, 0.5f);
        public static readonly Affix Renewal = new Affix("renewal", "Health regained each second", "Trollblood", "Renewal", 0.3f, 25f,
            (s, by) => s.Renewal += by, 0.05f);
        public static readonly Affix Thorns = new Affix("thorns", "Damage back to biters", "Spiked", "Thorns", 60f, 0.08f, (s, by) => s.Thorns += by);
        public static readonly Affix Block = new Affix("block", "Chance to block a hit", "Watchful", "the Wall", 12f, 0.9f,
            (s, by) => s.BlockChance += by, 0.5f);
        public static readonly Affix Learning = new Affix("learning", "Experience", "Clever", "the Scholar", 8f, 0.4f, (s, by) => s.Learning *= 1f + by);

        /// <summary>Works for the whole party, so <see cref="Profile"/> adds it to the run and not to the hero.</summary>
        public static readonly Affix Luck = new Affix("luck", "Chance of rare loot", "Lucky", "Fortune", 25f, 0.15f, (s, by) => { });

        // Protection from one kind of damage

        public static readonly Affix Armor = new Affix("armor", "Armor", "Plated", "Iron", 10f, 0.7f, (s, by) => s.Resistance.Physical += by, 0.5f);
        public static readonly Affix ResistFire = Resist("fire", "Fire", "Sooty", "Embers", DamageKind.Fire);
        public static readonly Affix ResistFrost = Resist("frost", "Frost", "Furry", "the Hearth", DamageKind.Frost);
        public static readonly Affix ResistPoison = Resist("poison", "Poison", "Oiled", "the Herbalist", DamageKind.Poison);
        public static readonly Affix ResistShadow = Resist("shadow", "Shadow", "Bright", "the Candle", DamageKind.Shadow);
        public static readonly Affix ResistHoly = Resist("holy", "Holy", "Veiled", "the Heretic", DamageKind.Holy);

        public static readonly Affix ResistAll = new Affix("resist-all", "Every resistance", "Runic", "the Traveler", 12f, 0.8f, (s, by) =>
        {
            s.Resistance.Fire += by;
            s.Resistance.Frost += by;
            s.Resistance.Poison += by;
            s.Resistance.Shadow += by;
            s.Resistance.Holy += by;
        }, 1f, SteadyShare);

        private static Affix Resist(string id, string name, string prefix, string suffix, DamageKind kind) =>
            new Affix("resist-" + id, name + " resistance", prefix, suffix, 30f, 0.25f, (s, by) => s.Resistance[kind] += by, 1f, SteadyShare);

        // Getting around

        public static readonly Affix PartySpeed = new Affix("party-speed", "Speed of the party", "Fleet", "the Wind", 6f, 1.6f,
            (s, by) => s.PartySpeed += by, 0.5f, SteadyShare);
        public static readonly Affix TrapSense = new Affix("trap-sense", "Chance to escape a trap unhurt", "Wary", "the Scout", 40f, 0.18f,
            (s, by) => s.TrapSense += by, 1f, SteadyShare);
        public static readonly Affix SureFooting = new Affix("sure-footing", "Webs and frost slow the party {0}% less", "Steady", "the Goat", 50f, 0.14f,
            (s, by) => s.SureFooting += by, 1f, SteadyShare);
        public static readonly Affix LightStep = new Affix("light-step", "Pools on the floor hurt {0}% less", "Light", "the Heron", 45f, 0.16f,
            (s, by) => s.LightStep += by, 1f, SteadyShare);
        public static readonly Affix Momentum = new Affix("momentum", "Damage while the party moves", "Rushing", "the Charge", 10f, 0.8f,
            (s, by) => s.Momentum += by);

        // What a belt does for the trinket on it

        public static readonly Affix TrinketPower = new Affix("trinket-power", "Strength of the trinket", "Buckled", "Craft", 40f, 0.2f,
            (s, by) => s.TrinketPower += by, 1f, SteadyShare);
        public static readonly Affix TrinketReach = new Affix("trinket-reach", "Out of position the trinket works at {0}%", "Loose", "the Wanderer",
            50f, 0.14f, (s, by) => s.TrinketReach += by, 1f, SteadyShare);
        public static readonly Affix TrinketShare = new Affix("trinket-share", "The other heroes get {0}% of what the trinket does", "Generous", "Fellowship",
            20f, 0.4f, (s, by) => s.TrinketShare += by, 1f, SteadyShare);

        // For the whole party. Of two that are the same only the stronger one counts.

        public static readonly Affix PartyPower = new Affix("party-power", "Damage of the party", "Commanding", "the Captain", 5f, 3f,
            (s, by) => s.NeckPower += by, 0.5f, SteadyShare);
        public static readonly Affix PartyGuard = new Affix("party-guard", "The party takes {0}% less damage", "Guardian's", "the Shepherd", 5f, 3f,
            (s, by) => s.NeckGuard += by, 0.5f, SteadyShare);
        public static readonly Affix PartyRenewal = new Affix("party-renewal", "The party regains {0}% health each second", "Kindly", "the Spring", 0.25f, 60f,
            (s, by) => s.NeckRenewal += by, 0.05f, SteadyShare);
        public static readonly Affix PartyRecharge = new Affix("party-recharge", "Ability recharge of the party", "Harmonious", "the Choir", 8f, 1.8f,
            (s, by) => s.NeckRecharge += by, 0.5f, SteadyShare);

        /// <summary>Only on the Uno Loop. The same at every level.</summary>
        public static readonly Affix AllStats = new Affix("all-stats", "All stats", "", "", 1f, 6f, (s, by) =>
        {
            foreach (Affix affix in InAllStats) affix._apply(s, by);
        }, 1f, 1f);

        // Wild cards

        public static readonly Affix LoadedDie = Charm("loaded-die",
            "Rolls a new bonus of {0}% on every floor: damage, attack speed, critical hits or less damage taken.", 25f, 0.8f, (s, by) => s.LoadedDie += by);
        public static readonly Affix PocketGhost = Charm("pocket-ghost", "When this hero falls, their ghost fights on for {0} seconds.", 12f, 1.5f,
            (s, by) => s.GhostSeconds += by * 100f);
        public static readonly Affix FrogTotem = Charm("frog-totem", "Turns {0} enemies a minute into harmless frogs.", 10f, 2f, (s, by) => s.FrogsPerMinute += by * 100f);
        public static readonly Affix TameMimic = Charm("tame-mimic", "An opened chest has a {0}% chance to join the fight for a while.", 60f, 0.3f,
            (s, by) => s.TameMimic += by);
        public static readonly Affix GreedyCoin = Charm("greedy-coin", "Up to {0}% more damage, the more gold is picked up on this floor.", 30f, 0.65f,
            (s, by) => s.GreedyCoin += by);
        public static readonly Affix RedString = Charm("red-string", "Shares every blow with the next hero, and both take {0}% less damage.", 10f, 2f,
            (s, by) => s.RedString += by);
        public static readonly Affix CopycatShell = Charm("copycat-shell", "Every 20 seconds it repeats the button ability of another hero at {0}% strength.",
            50f, 0.4f, (s, by) => s.Copycat += by);
        public static readonly Affix CursedDoll = Charm("cursed-doll", "{0}% more damage, but healing works only half as well on this hero.", 30f, 0.65f,
            (s, by) => s.CursedDoll += by);
        public static readonly Affix TornMap = Charm("torn-map", "Shows a hidden room on every floor, and enemies drop {0}% more gold.", 20f, 0.6f,
            (s, by) => s.TornMap += by);
        public static readonly Affix PartyPopper = Charm("party-popper", "Every 60th kill bursts into confetti that stuns everyone near for {0} seconds.", 4f, 5f,
            (s, by) => s.PopperSeconds += by * 100f, 0.5f);

        public static readonly IReadOnlyList<Affix> All = new[]
        {
            Power, Health, Recharge, Haste, CritChance, CritDamage, BigEnemies, AbilityPower, AbilityArea, LifeSteal, Healing, Protection, Renewal,
            Thorns, Block, Learning, Luck, Armor, ResistFire, ResistFrost, ResistPoison, ResistShadow, ResistHoly, ResistAll, PartySpeed, TrapSense, SureFooting,
            LightStep, Momentum, TrinketPower, TrinketReach, TrinketShare, PartyPower, PartyGuard, PartyRenewal, PartyRecharge, AllStats, LoadedDie, PocketGhost,
            FrogTotem, TameMimic, GreedyCoin, RedString, CopycatShell, CursedDoll, TornMap, PartyPopper
        };

        private static readonly Affix[] InAllStats =
        {
            Power, Health, Recharge, Haste, CritChance, CritDamage, BigEnemies, AbilityPower, AbilityArea, Healing, Protection, Block, Learning, Armor,
            ResistAll, PartySpeed
        };

        /// <summary>Of these only the strongest in the party counts.</summary>
        private static readonly HashSet<Affix> Once = new HashSet<Affix>
        {
            PartySpeed, SureFooting, PartyPower, PartyGuard, PartyRenewal, PartyRecharge, TornMap
        };

        /// <summary>True when two heroes with the same bonus are no better off than one.</summary>
        public bool CountsOnce => Once.Contains(this);

        // Who likes what most. A hero who leans towards one of these cares less about the others.

        private const float WantedWorth = 1.6f;
        private const float UnwantedWorth = 0.6f;

        private static readonly HashSet<Affix> ForDamage = new HashSet<Affix>
        {
            Power, Haste, CritChance, CritDamage, BigEnemies, AbilityPower, AbilityArea, Momentum, LoadedDie, GreedyCoin, CursedDoll
        };

        private static readonly HashSet<Affix> ForTanks = new HashSet<Affix>
        {
            Health, LifeSteal, Protection, Renewal, Thorns, Block, Armor, ResistFire, ResistFrost, ResistPoison, ResistShadow, ResistHoly, ResistAll, RedString
        };

        private static readonly HashSet<Affix> ForSupport = new HashSet<Affix>
        {
            Healing, Recharge, PartySpeed, SureFooting, LightStep, TrapSense, TrinketShare, PartyPower, PartyGuard, PartyRenewal, PartyRecharge,
            FrogTotem, CopycatShell, PartyPopper
        };

        /// <returns>Null for an unknown id.</returns>
        public static Affix Find(string id) => id != null && ById.TryGetValue(id, out Affix affix) ? affix : null;

        private static readonly Dictionary<string, Affix> ById = All.ToDictionary(a => a.Id);
    }
}

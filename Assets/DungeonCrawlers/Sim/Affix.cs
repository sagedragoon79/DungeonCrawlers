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

        /// <summary>The worst roll, as a share of the best one.</summary>
        private const float WorstRoll = 0.6f;

        /// <summary>Written to save files, so it must never change.</summary>
        public readonly string Id;

        /// <summary>What gets better, such as "Attack speed".</summary>
        public readonly string Effect;

        /// <summary>For names such as "Cruel Bow of Haste".</summary>
        public readonly string Prefix;
        public readonly string Suffix;

        /// <summary>The best roll at the highest item level, in percent.</summary>
        private readonly float _best;

        /// <summary>Values are whole numbers of these, in percent. Small bonuses are counted in tenths.</summary>
        private readonly float _unit;

        /// <summary>What one percent is worth to a hero, compared with one percent of damage.</summary>
        private readonly float _worth;
        private readonly ItemSlot[] _slots;
        private readonly Action<HeroStats, float> _apply;

        private Affix(string id, string effect, string prefix, string suffix, float best, float worth, Action<HeroStats, float> apply,
            float unit, params ItemSlot[] slots)
        {
            Id = id;
            Effect = effect;
            Prefix = prefix;
            Suffix = suffix;
            _best = best;
            _worth = worth;
            _apply = apply;
            _unit = unit;
            _slots = slots;
        }

        /// <summary>The best roll at an item level, in units.</summary>
        private float BestAt(int level) => _best / _unit * (FirstShare + (1f - FirstShare) * (level - 1) / (Item.MaxLevel - 1));

        /// <param name="roll">From 0 for the worst to 1 for the best.</param>
        public int Roll(int level, float roll) => Math.Max(1, (int)MathF.Round(BestAt(level) * (WorstRoll + (1f - WorstRoll) * roll)));

        /// <summary>The same roll on an item of another level.</summary>
        public int Rescale(int value, int fromLevel, int toLevel) =>
            Math.Max(value, (int)MathF.Round(value * BestAt(toLevel) / BestAt(fromLevel)));

        public float WorthOf(int value) => value * _unit * _worth;

        public string Describe(int value) => $"{Effect} +{(value * _unit).ToString("0.#", CultureInfo.InvariantCulture)}%";

        /// <param name="value">All bonuses of this kind the hero wears, added together.</param>
        public void ApplyTo(HeroStats stats, int value) => _apply(stats, value * _unit / 100f);

        public bool FitsIn(ItemSlot slot) => _slots.Contains(slot);

        /// <summary>Wasted on a hero who never heals anyone.</summary>
        public bool IsFor(HeroClass heroClass) => this != Healing || heroClass == HeroClass.Cleric || heroClass == HeroClass.Paladin ||
            heroClass == HeroClass.Druid || heroClass == HeroClass.Bard || heroClass == HeroClass.Shaman;

        public static readonly Affix Power = new Affix("power", "Damage and healing", "Cruel", "Might", 16f, 1f,
            (s, by) => s.ScalePower(1f + by), 1f, ItemSlot.Weapon, ItemSlot.Charm);
        public static readonly Affix Health = new Affix("health", "Health", "Sturdy", "the Bear", 16f, 0.8f,
            (s, by) => s.ScaleHealth(1f + by), 1f, ItemSlot.Armour, ItemSlot.Charm);
        public static readonly Affix Recharge = new Affix("recharge", "Ability recharge", "Mystic", "Focus", 14f, 0.6f,
            (s, by) => s.ScaleRecharge(1f / (1f + by)), 1f, ItemSlot.Weapon, ItemSlot.Armour, ItemSlot.Charm);
        public static readonly Affix Haste = new Affix("haste", "Attack speed", "Swift", "Haste", 10f, 1.2f,
            (s, by) => s.Cooldown /= 1f + by, 1f, ItemSlot.Weapon, ItemSlot.Charm);
        public static readonly Affix CritChance = new Affix("crit-chance", "Critical hit chance", "Keen", "Precision", 7f, 1f,
            (s, by) => s.CritChance += by, 0.5f, ItemSlot.Weapon, ItemSlot.Charm);
        public static readonly Affix CritDamage = new Affix("crit-damage", "Critical damage", "Savage", "Slaughter", 35f, 0.2f,
            (s, by) => s.CritDamage += by, 1f, ItemSlot.Weapon);
        public static readonly Affix BigEnemies = new Affix("big-enemies", "Damage to brutes and bosses", "Giant's", "the Giantslayer", 20f, 0.35f,
            (s, by) => s.BigEnemyDamage *= 1f + by, 1f, ItemSlot.Weapon);
        public static readonly Affix AbilityPower = new Affix("ability-power", "Power of abilities", "Arcane", "Sorcery", 20f, 0.45f,
            (s, by) => s.ScaleAbilities(1f + by), 1f, ItemSlot.Weapon, ItemSlot.Charm);
        public static readonly Affix LifeSteal = new Affix("life-steal", "Damage returned as health", "Vampiric", "the Leech", 0.6f, 16f,
            (s, by) => s.LifeSteal += by, 0.1f, ItemSlot.Weapon);
        public static readonly Affix Healing = new Affix("healing", "Healing", "Blessed", "Mercy", 16f, 0.5f,
            (s, by) => s.ScaleHealing(1f + by), 1f, ItemSlot.Weapon, ItemSlot.Armour, ItemSlot.Charm);
        public static readonly Affix Protection = new Affix("protection", "Damage blocked", "Hardened", "Warding", 7f, 1.2f,
            (s, by) => s.DamageTaken *= 1f - by, 0.5f, ItemSlot.Armour);
        public static readonly Affix Renewal = new Affix("renewal", "Health regained each second", "Trollblood", "Renewal", 0.3f, 25f,
            (s, by) => s.Renewal += by, 0.1f, ItemSlot.Armour, ItemSlot.Charm);
        public static readonly Affix Thorns = new Affix("thorns", "Damage back to biters", "Spiked", "Thorns", 60f, 0.08f,
            (s, by) => s.Thorns += by, 1f, ItemSlot.Armour);
        public static readonly Affix Learning = new Affix("learning", "Experience", "Clever", "the Scholar", 8f, 0.4f,
            (s, by) => s.Learning *= 1f + by, 1f, ItemSlot.Armour, ItemSlot.Charm);

        /// <summary>Works for the whole party, so <see cref="Profile"/> adds it to the run and not to the hero.</summary>
        public static readonly Affix Luck = new Affix("luck", "Chance of rare loot", "Lucky", "Fortune", 25f, 0.15f,
            (s, by) => { }, 1f, ItemSlot.Armour, ItemSlot.Charm);

        public static readonly IReadOnlyList<Affix> All = new[]
        {
            Power, Health, Recharge, Haste, CritChance, CritDamage, BigEnemies, AbilityPower, LifeSteal, Healing, Protection, Renewal,
            Thorns, Learning, Luck
        };

        /// <returns>Null for an unknown id.</returns>
        public static Affix Find(string id) => All.FirstOrDefault(a => a.Id == id);
    }
}

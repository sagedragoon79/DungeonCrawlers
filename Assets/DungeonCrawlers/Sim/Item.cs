using System;
using System.Collections.Generic;
using System.Linq;

namespace DungeonCrawlers.Sim
{
    public enum Rarity
    {
        Common,
        Magic,
        Rare,
        Legendary,

        /// <summary>Part of an <see cref="ItemSet"/>. Never rolled, only dropped by bosses or made from shards.</summary>
        Set
    }

    /// <summary>
    /// A weapon, armour or charm with random bonuses. Written to save files with its rolled numbers, so changing how items
    /// are made never changes the ones a player already has.
    /// </summary>
    [Serializable]
    public sealed class Item
    {
        /// <summary>Items are as good as the depth they come from.</summary>
        public const int MaxLevel = Depths.Max;

        /// <summary>The main bonus of a weapon or armour of level 1, in percent, and how it grows.</summary>
        private const float FirstMain = 11.5f;
        private const float MainGrowth = 0.7f;

        /// <summary>Recharge is worth more, so charms have less of it.</summary>
        private const float CharmShare = 0.625f;

        /// <summary>What a legendary power or an extra rune is worth when items are compared, in percent of damage.</summary>
        private const float PowerWorth = 22f;
        private const float SocketWorth = 6f;

        /// <summary>Id of an <see cref="ItemBase"/>.</summary>
        public string Base = "";
        public string Name = "";

        /// <summary>A <see cref="Sim.Rarity"/> by name.</summary>
        public string Rarity = "";
        public int Level = 1;

        /// <summary>Damage and healing for a weapon, health for armour or ability recharge for a charm, in percent.</summary>
        public int Main;

        /// <summary>The bonus of the kind of item, in the units of its <see cref="Affix"/>.</summary>
        public int Implicit;

        /// <summary>Each random bonus by id, in the units of its <see cref="Affix"/>.</summary>
        public List<Rank> Affixes = new List<Rank>();

        /// <summary>How many runes a weapon holds.</summary>
        public int Sockets;

        /// <summary>Id of a <see cref="LegendaryPower"/>, or empty.</summary>
        public string Power = "";

        /// <summary>Id of the <see cref="Sim.ItemSet"/> it is a piece of, or empty.</summary>
        public string Set = "";

        /// <summary>How often the blacksmith has changed a bonus. It gets dearer each time.</summary>
        public int Rerolls;

        /// <summary>The class and number of the hero who put it on first, such as "Ranger 2". Empty while it is anyone's.</summary>
        public string BoundTo = "";

        /// <summary>Its numbers already include <see cref="StrengthOf"/>. False for items from before 2026-12-30.</summary>
        public bool IsTempered;

        /// <summary>The player has not looked at it yet.</summary>
        public bool IsNew;

        public bool IsBound => !string.IsNullOrEmpty(BoundTo);

        /// <returns>Null for a kind of item this version of the game does not have.</returns>
        public ItemBase Kind => ItemBase.Find(Base);

        public ItemSlot Slot => Kind.Slot;

        public Rarity Quality => Enum.TryParse(Rarity, out Rarity rarity) ? rarity : Sim.Rarity.Common;

        /// <returns>Null for an item without one.</returns>
        public LegendaryPower LegendaryPower => LegendaryPower.Find(Power);

        /// <returns>Null for an item without one.</returns>
        public ItemSet ItemSet => ItemSet.Find(Set);

        /// <summary>Whether a hero of a class can use it. Set pieces are for one class only.</summary>
        public bool IsFor(HeroClass heroClass) => Kind.IsFor(heroClass) && (ItemSet == null || ItemSet.Class == heroClass);

        /// <summary>The bonuses this version of the game knows.</summary>
        public IEnumerable<(Affix Affix, int Value)> KnownAffixes =>
            Affixes.Select(a => (Affix: Affix.Find(a.Id), a.Value)).Where(a => a.Affix != null);

        /// <summary>Such as "Damage and healing +35%".</summary>
        public string MainText => $"{MainEffect(Slot)} +{Main}%";

        /// <summary>All the bonuses that add up, with the main one first.</summary>
        public IEnumerable<(Affix Affix, int Value)> Bonuses =>
            new[] { (MainAffix(Slot), Main), (Kind.Implicit, Implicit) }.Concat(KnownAffixes);

        /// <summary>One number to compare items for a hero of a class. About as much as this many percent of damage. Leaves out what the pieces of a set do together.</summary>
        public float WorthFor(HeroClass heroClass) =>
            Bonuses.Where(b => b.Affix.IsFor(heroClass)).Sum(b => b.Affix.WorthOf(b.Value)) +
            (LegendaryPower == null ? 0f : PowerWorth) + SocketWorth * Math.Max(0, Sockets - 1);

        public static int MainAt(ItemSlot slot, int level) =>
            (int)MathF.Round(FirstMain * MathF.Pow(level, MainGrowth) * (slot == ItemSlot.Charm ? CharmShare : 1f));

        /// <summary>These count in whole percent, like <see cref="Main"/>.</summary>
        private static Affix MainAffix(ItemSlot slot) =>
            slot == ItemSlot.Weapon ? Affix.Power : slot == ItemSlot.Armour ? Affix.Health : Affix.Recharge;

        private static string MainEffect(ItemSlot slot) => MainAffix(slot).Effect;

        /// <summary>How much bigger every number is than on a rare item of the same level. Set pieces are halfway to legendary.</summary>
        private static float StrengthOf(Rarity rarity) => rarity == Sim.Rarity.Legendary ? 1.24f : rarity == Sim.Rarity.Set ? 1.12f : 1f;

        /// <summary>The value of a new bonus on this item.</summary>
        internal int Strengthen(int value) => (int)MathF.Round(value * StrengthOf(Quality));

        /// <summary>Gives an item the numbers its rarity deserves, once.</summary>
        internal void Temper()
        {
            if (IsTempered) return;
            IsTempered = true;
            Main = Strengthen(Main);
            Implicit = Strengthen(Implicit);
            foreach (Rank rank in Affixes) rank.Value = Strengthen(rank.Value);
        }

        /// <summary>Makes an old favourite as strong as if it came from deeper down. Every roll stays as good as it was.</summary>
        internal void RaiseTo(int level)
        {
            Main = Math.Max(Main, (int)MathF.Round(Main * (float)MainAt(Slot, level) / MainAt(Slot, Level)));
            Implicit = Kind.Implicit.Rescale(Implicit, Level, level);
            foreach (Rank rank in Affixes) rank.Value = Affix.Find(rank.Id)?.Rescale(rank.Value, Level, level) ?? rank.Value;
            Level = level;
        }
    }
}

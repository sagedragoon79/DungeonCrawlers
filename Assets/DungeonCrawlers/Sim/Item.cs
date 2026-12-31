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
    /// Something a hero can wear, with random bonuses. Written to save files with its rolled numbers, so changing how items
    /// are made never changes the ones a player already has.
    /// </summary>
    [Serializable]
    public sealed class Item
    {
        /// <summary>Items are as good as the depth they come from.</summary>
        public const int MaxLevel = Depths.Max;

        /// <summary>The damage of a one-handed weapon of level 1, in percent, and how it grows.</summary>
        private const float FirstMain = 11.5f;
        private const float MainGrowth = 0.7f;

        /// <summary>What is left of the damage of a weapon in the second hand.</summary>
        private const float SecondHand = 0.5f;

        /// <summary>What a legendary power or a rune is worth when items are compared, in percent of damage.</summary>
        private const float PowerWorth = 22f;
        private const float SocketWorth = 6f;

        /// <summary>Id of an <see cref="ItemBase"/>.</summary>
        public string Base = "";
        public string Name = "";

        /// <summary>A <see cref="Sim.Rarity"/> by name.</summary>
        public string Rarity = "";
        public int Level = 1;

        /// <summary>In percent, what <see cref="ItemBase.Main"/> says. 0 for kinds of items without one.</summary>
        public int Main;

        /// <summary>In the units of <see cref="Affix.Armor"/>.</summary>
        public int Armor;

        /// <summary>The bonus of the kind of item: the id of an <see cref="Affix"/>, and its size in the units of that.</summary>
        public string Own = "";
        public int Implicit;

        /// <summary>Each random bonus by id, in the units of its <see cref="Affix"/>.</summary>
        public List<Rank> Affixes = new List<Rank>();

        /// <summary>A <see cref="DamageKind"/> by name, and how much extra damage it does, in percent. Empty for most items.</summary>
        public string Element = "";
        public int ElementDamage;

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

        /// <summary>An <see cref="ItemSlot"/> by name, for what is worn in the second of two places. Empty for the first.</summary>
        public string Place = "";

        /// <summary>Tells it apart from every other item, for an <see cref="Outfit"/>. 0 while it is in none.</summary>
        public int Serial;

        /// <summary>The player keeps it where it is: nothing sells it or swaps it by itself.</summary>
        public bool IsLocked;

        /// <summary>The player has not looked at it yet.</summary>
        public bool IsNew;

        public bool IsBound => !string.IsNullOrEmpty(BoundTo);

        /// <returns>Null for a kind of item this version of the game does not have.</returns>
        public ItemBase Kind => ItemBase.Find(Base);

        public ItemSlot Slot => Kind.Slot;

        /// <summary>Where its hero wears it.</summary>
        public ItemSlot WornIn => Enum.TryParse(Place, out ItemSlot place) ? place : Slot;

        public Rarity Quality => Enum.TryParse(Rarity, out Rarity rarity) ? rarity : Sim.Rarity.Common;

        /// <returns>Null for an item without one.</returns>
        public LegendaryPower LegendaryPower => LegendaryPower.Find(Power);

        /// <returns>Null for an item without one.</returns>
        public ItemSet ItemSet => ItemSet.Find(Set);

        /// <summary>Physical for an item without an element.</summary>
        public DamageKind ElementKind => Enum.TryParse(Element, out DamageKind kind) ? kind : DamageKind.Physical;

        /// <summary>Whether a hero of a class can use it. Set pieces are for one class only, unless they are made for a role.</summary>
        public bool IsFor(HeroClass heroClass) => Kind.IsFor(heroClass) && (ItemSet == null || ItemSet.IsFor(heroClass));

        /// <summary>The random bonuses this version of the game knows.</summary>
        public IEnumerable<(Affix Affix, int Value)> KnownAffixes =>
            Affixes.Select(a => (Affix: Affix.Find(a.Id), a.Value)).Where(a => a.Affix != null);

        /// <summary>The bonus of its kind, or null.</summary>
        public Affix OwnAffix => Affix.Find(Own);

        /// <summary>Everything about an item that is not random, as lines of text such as "Damage and healing +35%".</summary>
        public IEnumerable<string> RawTexts
        {
            get
            {
                if (Main > 0) yield return Kind.Main.Describe(Main);
                if (Armor > 0) yield return Affix.Armor.Describe(Armor);
                if (Implicit > 0) yield return OwnAffix.Describe(Implicit);
                if (ElementDamage > 0) yield return $"{Element} damage +{ElementDamage}%";
                string runes = Sockets == 0 ? "" : Sockets == 1 ? "Holds 1 rune" : $"Holds {Sockets} runes";
                if (Kind.IsTwoHanded) yield return Sockets == 0 ? "Needs both hands" : runes + ", needs both hands";
                else if (Sockets > 0) yield return runes;
            }
        }

        /// <summary>All the bonuses that add up, with the main one first.</summary>
        /// <param name="place">Where a hero wears it. A weapon in the second hand hits half as hard.</param>
        public IEnumerable<(Affix Affix, float Value)> BonusesIn(ItemSlot place)
        {
            if (Main > 0) yield return (Kind.Main, Slot == ItemSlot.Weapon && place == ItemSlot.Offhand ? Main * SecondHand : Main);
            if (Armor > 0) yield return (Affix.Armor, Armor);
            if (Implicit > 0) yield return (OwnAffix, Implicit);
            foreach ((Affix affix, int value) in KnownAffixes) yield return (affix, value);
        }

        /// <summary>
        /// One number to compare items for a hero of a class. About as much as this many percent of damage. Leaves out what the
        /// pieces of a set do together.
        /// </summary>
        /// <param name="leaning">What the hero should be good at. Null for a bit of everything.</param>
        /// <param name="others">What the rest of the party wears. Null to judge the item alone.</param>
        public float WorthFor(HeroClass heroClass, ItemSlot? place = null, HeroRole? leaning = null, PartyGear others = null)
        {
            float worth = ElementDamage + (LegendaryPower == null || others?.Has(LegendaryPower) == true ? 0f : PowerWorth);
            // Runes work in the first hand only.
            if (place != ItemSlot.Offhand) worth += SocketWorth * Sockets;
            foreach ((Affix affix, float value) in BonusesIn(place ?? Slot))
                if (affix.IsFor(heroClass)) worth += affix.WorthOf(others == null || !affix.OnlyBestCounts ? value : value * others.ShareBeyond(affix, TotalOf(affix)), leaning);
            return worth;
        }

        /// <summary>A neck can have the same bonus twice.</summary>
        private float TotalOf(Affix affix) => BonusesIn(Slot).Where(b => b.Affix == affix).Sum(b => b.Value);

        /// <summary>The main bonus of an ordinary item.</summary>
        public static int MainAt(ItemBase kind, int level) =>
            kind.Main == null ? 0 : (int)MathF.Round(FirstMain * MathF.Pow(level, MainGrowth) * kind.MainShare);

        /// <summary>How much bigger every number is than on a rare item of the same level. Set pieces are halfway to legendary.</summary>
        private static float StrengthOf(Rarity rarity) => rarity == Sim.Rarity.Legendary ? 1.24f : rarity == Sim.Rarity.Set ? 1.12f : 1f;

        /// <summary>The value of a new bonus on this item.</summary>
        internal int Strengthen(int value) => (int)MathF.Round(value * StrengthOf(Quality));

        /// <summary>Makes an old favourite as strong as if it came from deeper down. Every roll stays as good as it was.</summary>
        internal void RaiseTo(int level)
        {
            if (Main > 0) Main = Math.Max(Main, (int)MathF.Round(Main * (float)MainAt(Kind, level) / MainAt(Kind, Level)));
            Armor = Affix.Armor.Rescale(Armor, Level, level);
            Implicit = OwnAffix?.Rescale(Implicit, Level, level) ?? Implicit;
            foreach (Rank rank in Affixes) rank.Value = Affix.Find(rank.Id)?.Rescale(rank.Value, Level, level) ?? rank.Value;
            Level = level;
        }
    }
}

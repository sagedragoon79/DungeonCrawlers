using System.Collections.Generic;
using System.Linq;

namespace DungeonCrawlers.Sim
{
    /// <summary>
    /// Three items made for one class. Two of them give a small bonus, and all three change how the class fights. The
    /// numbers are in <see cref="SimConfig"/>, and what happens in a fight is in CombatSim.Sets.cs.
    /// </summary>
    public sealed class ItemSet
    {
        /// <summary>How many worn pieces bring the small bonus, and the one that changes the class.</summary>
        public const int SmallCount = 2;
        public const int FullCount = 3;

        /// <summary>
        /// What the bonuses are worth when items are compared, in percent of damage. A full set is worth about as much as
        /// what three legendary items have on top of it: their powers and better numbers.
        /// </summary>
        private const float SmallWorth = 10f;
        private const float FullWorth = 110f;

        /// <summary>Written to save files, so it must never change.</summary>
        public readonly string Id;
        public readonly HeroClass Class;
        public readonly string Name;

        /// <summary>What all three pieces do together.</summary>
        public readonly string Description;

        private readonly Affix _small;
        private readonly int _smallValue;

        /// <summary>The kind and the name of each piece, in the order of <see cref="ItemSlot"/>.</summary>
        private readonly (string Base, string Name)[] _pieces;

        private ItemSet(string id, HeroClass heroClass, string name, Affix small, int smallValue, string description,
            params (string Base, string Name)[] pieces)
        {
            Id = id;
            Class = heroClass;
            Name = name;
            Description = description;
            _small = small;
            _smallValue = smallValue;
            _pieces = pieces;
        }

        /// <summary>What two pieces do, such as "Health +12%".</summary>
        public string SmallDescription => _small.Describe(_smallValue);

        public string PieceName(ItemSlot slot) => _pieces[(int)slot].Name;

        public ItemBase PieceKind(ItemSlot slot) => ItemBase.Find(_pieces[(int)slot].Base);

        /// <param name="worn">How many pieces the hero wears.</param>
        public static float WorthOf(int worn) => worn >= FullCount ? FullWorth : worn >= SmallCount ? SmallWorth : 0f;

        internal void ApplySmallTo(HeroStats stats) => _small.ApplyTo(stats, _smallValue);

        /// <summary>One for each class, in the order of <see cref="HeroClass"/>.</summary>
        public static readonly IReadOnlyList<ItemSet> All = new[]
        {
            new ItemSet("dawnguard", HeroClass.Paladin, "Dawnguard", Affix.Health, 12,
                "The button ability also shields the whole party, which takes 35% less damage for 4 seconds.",
                ("mace", "Dawnbringer"), ("plate", "Dawnguard Plate"), ("amulet", "First Light")),
            new ItemSet("thousand-quills", HeroClass.Ranger, "Thousand Quills", Affix.Haste, 8,
                "Every fourth attack also shoots in all directions.",
                ("bow", "Quillstorm"), ("leather", "Quillhide"), ("ring", "Fletcher's Eye")),
            new ItemSet("threefold", HeroClass.Wizard, "Threefold Star", Affix.AbilityPower, 15,
                "Every third attack splits into three, and the two new shots hit twice as hard.",
                ("staff", "Threefold Staff"), ("robe", "Robe of Three Skies"), ("ring", "Triune Ring")),
            new ItemSet("overflowing-grace", HeroClass.Cleric, "Overflowing Grace", Affix.Healing, 15,
                "Healing that nobody needs becomes holy fire around the Cleric.",
                ("mace", "Brimming Censer"), ("robe", "Vestment of Plenty"), ("talisman", "Cup of Grace")),
            new ItemSet("nights-edge", HeroClass.Rogue, "Night's Edge", Affix.CritDamage, 30,
                "Every critical hit brings the button ability back 0.9 seconds sooner.",
                ("dagger", "Nightfang"), ("leather", "Shroud of Dusk"), ("ring", "New Moon")),
            new ItemSet("wildheart", HeroClass.Druid, "Wildheart", Affix.Recharge, 12,
                "Every fourth attack roots everyone around its target and heals the party by 2%.",
                ("sickle", "Heartwood Sickle"), ("leather", "Mossmantle"), ("talisman", "Seed of the First Tree")),
            new ItemSet("soulbinder", HeroClass.Warlock, "Soulbinder", Affix.Power, 8,
                "Every sixth cursed enemy that dies rises and fights for the Warlock for 8 seconds.",
                ("wand", "Soulhook"), ("robe", "Gravecloth"), ("amulet", "The Hungry Locket")),
            new ItemSet("red-harvest", HeroClass.Barbarian, "Red Harvest", Affix.LifeSteal, 5,
                "Every kill makes the Barbarian hit 3% harder, up to 75%. It lasts until 4 seconds pass without one.",
                ("axe", "Reaper of Many"), ("leather", "Bloodstained Pelt"), ("talisman", "Tally of Skulls")),
            new ItemSet("unbroken-line", HeroClass.Fighter, "Unbroken Line", Affix.Protection, 14,
                "Every third attack also strikes everyone around the Fighter and throws them back.",
                ("spear", "Linebreaker"), ("plate", "Bulwark of the Line"), ("ring", "Oath of the Shieldwall")),
            new ItemSet("grand-finale", HeroClass.Bard, "Grand Finale", Affix.Recharge, 12,
                "The button ability also readies everyone's automatic ability, and the party attacks 15% faster for 5 seconds.",
                ("lute", "The Last Encore"), ("leather", "Showstopper"), ("amulet", "Silver Tongue")),
            new ItemSet("storm-circle", HeroClass.Shaman, "Storm Circle", Affix.Power, 8,
                "Every fourth attack calls lightning down on five enemies around the party.",
                ("staff", "Thunder Totem"), ("leather", "Rainwalker"), ("talisman", "Eye of the Storm"))
        };

        /// <returns>Null for an empty or unknown id.</returns>
        public static ItemSet Find(string id) => string.IsNullOrEmpty(id) ? null : All.FirstOrDefault(s => s.Id == id);

        public static ItemSet For(HeroClass heroClass) => All[(int)heroClass];
    }
}

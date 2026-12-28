using System.Collections.Generic;
using System.Linq;

namespace DungeonCrawlers.Sim
{
    /// <summary>What a hero can wear, one of each. The order is that of the blacksmith's page.</summary>
    public enum ItemSlot
    {
        Weapon,
        Armour,
        Charm
    }

    /// <summary>The kind of thing an item is, such as a bow. It decides who can use it and what it is always good at.</summary>
    public sealed class ItemBase
    {
        /// <summary>Written to save files, so it must never change.</summary>
        public readonly string Id;
        public readonly string Name;
        public readonly ItemSlot Slot;

        /// <summary>A bonus every item of this kind has, whatever its rarity.</summary>
        public readonly Affix Implicit;

        private readonly HeroClass[] _classes;

        private ItemBase(string id, string name, ItemSlot slot, Affix always, params HeroClass[] classes)
        {
            Id = id;
            Name = name;
            Slot = slot;
            Implicit = always;
            _classes = classes;
        }

        /// <summary>Charms are for everyone.</summary>
        public bool IsFor(HeroClass heroClass) => _classes.Length == 0 || _classes.Contains(heroClass);

        /// <summary>Every class can choose between at least two kinds of weapon.</summary>
        public static readonly IReadOnlyList<ItemBase> All = new[]
        {
            new ItemBase("sword", "Sword", ItemSlot.Weapon, Affix.Power, HeroClass.Paladin, HeroClass.Fighter, HeroClass.Barbarian),
            new ItemBase("axe", "Axe", ItemSlot.Weapon, Affix.CritDamage, HeroClass.Barbarian, HeroClass.Fighter),
            new ItemBase("spear", "Spear", ItemSlot.Weapon, Affix.BigEnemies, HeroClass.Fighter),
            new ItemBase("mace", "Mace", ItemSlot.Weapon, Affix.BigEnemies, HeroClass.Paladin, HeroClass.Cleric, HeroClass.Shaman),
            new ItemBase("dagger", "Dagger", ItemSlot.Weapon, Affix.CritChance, HeroClass.Rogue, HeroClass.Bard),
            new ItemBase("bow", "Bow", ItemSlot.Weapon, Affix.Haste, HeroClass.Ranger),
            new ItemBase("crossbow", "Crossbow", ItemSlot.Weapon, Affix.Power, HeroClass.Ranger, HeroClass.Rogue),
            new ItemBase("staff", "Staff", ItemSlot.Weapon, Affix.AbilityPower, HeroClass.Wizard, HeroClass.Druid, HeroClass.Warlock, HeroClass.Shaman),
            new ItemBase("wand", "Wand", ItemSlot.Weapon, Affix.Haste, HeroClass.Wizard, HeroClass.Warlock, HeroClass.Cleric),
            new ItemBase("sickle", "Sickle", ItemSlot.Weapon, Affix.LifeSteal, HeroClass.Druid, HeroClass.Warlock),
            new ItemBase("lute", "Lute", ItemSlot.Weapon, Affix.Recharge, HeroClass.Bard),

            new ItemBase("plate", "Plate", ItemSlot.Armour, Affix.Protection, HeroClass.Paladin, HeroClass.Fighter, HeroClass.Cleric),
            new ItemBase("leather", "Leathers", ItemSlot.Armour, Affix.Haste, HeroClass.Ranger, HeroClass.Rogue, HeroClass.Druid,
                HeroClass.Barbarian, HeroClass.Bard, HeroClass.Shaman),
            new ItemBase("robe", "Robe", ItemSlot.Armour, Affix.AbilityPower, HeroClass.Wizard, HeroClass.Warlock, HeroClass.Cleric, HeroClass.Druid),

            new ItemBase("ring", "Ring", ItemSlot.Charm, Affix.CritChance),
            new ItemBase("amulet", "Amulet", ItemSlot.Charm, Affix.Health),
            new ItemBase("talisman", "Talisman", ItemSlot.Charm, Affix.Renewal)
        };

        /// <returns>Null for an unknown id.</returns>
        public static ItemBase Find(string id) => All.FirstOrDefault(b => b.Id == id);

        public static IReadOnlyList<ItemBase> For(HeroClass heroClass, ItemSlot slot) =>
            All.Where(b => b.Slot == slot && b.IsFor(heroClass)).ToArray();
    }
}

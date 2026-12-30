using System.Collections.Generic;
using System.Linq;

namespace DungeonCrawlers.Sim
{
    /// <summary>
    /// The places on a hero where items go, one item in each. An item of a kind that fits two places names the first of
    /// them: every charm is a <see cref="Charm"/>, and every weapon is a <see cref="Weapon"/>.
    /// </summary>
    public enum ItemSlot
    {
        Weapon,
        Offhand,
        Helm,
        Chest,
        Legs,
        Gloves,
        Boots,
        Belt,
        Back,
        Neck,
        Charm,
        SecondCharm
    }

    /// <summary>The kind of thing an item is, such as a bow. It decides who can use it and what it is always good at.</summary>
    public sealed class ItemBase
    {
        /// <summary>Weapons and chests are the biggest finds, so their bonuses are too.</summary>
        private const float BigShare = 1.7f;
        private const float SmallShare = 0.85f;

        /// <summary>A two-handed weapon hits this much harder than a one-handed one, and takes the place of an offhand.</summary>
        private const float TwoHandedMain = 4f / 3f;
        private const float TwoHandedBonuses = 1.5f;

        public const string Ring = "ring";
        public const string UnoLoop = "uno-loop";

        /// <summary>Written to save files, so it must never change.</summary>
        public readonly string Id;
        public readonly string Name;
        public readonly ItemSlot Slot;

        /// <summary>The bonus that grows faster with the item level than any other, or null. It counts in whole percent.</summary>
        public Affix Main { get; private set; }

        /// <summary>How big it is, compared with a one-handed weapon.</summary>
        public float MainShare { get; private set; }

        /// <summary>How much armor it has, compared with <see cref="Affix.Armor"/>, or 0.</summary>
        public float ArmorShare { get; private set; }

        /// <summary>Every item of this kind has one of these, whatever its rarity.</summary>
        public IReadOnlyList<Affix> Own { get; private set; }
        public float OwnShare { get; private set; } = 1f;

        /// <summary>What better items of this kind can have on top.</summary>
        public IReadOnlyList<Affix> Bonuses { get; private set; }
        public float BonusShare { get; private set; } = 1f;

        public bool IsTwoHanded { get; private set; }

        /// <summary>Does something no other item can, so it is never common.</summary>
        public bool IsWild { get; private set; }

        /// <summary>There is never more than one. It is found in a way of its own, and nothing about it can be changed.</summary>
        public bool IsUnique { get; private set; }

        private readonly HeroClass[] _classes;

        private ItemBase(string id, string name, ItemSlot slot, params HeroClass[] classes)
        {
            Id = id;
            Name = name;
            Slot = slot;
            _classes = classes;
        }

        /// <summary>Some things are for everyone.</summary>
        public bool IsFor(HeroClass heroClass) => _classes.Length == 0 || _classes.Contains(heroClass);

        /// <summary>These hold a one-handed weapon in either hand.</summary>
        public static bool HoldsTwoWeapons(HeroClass heroClass) => heroClass == HeroClass.Ranger || heroClass == HeroClass.Rogue ||
            heroClass == HeroClass.Fighter || heroClass == HeroClass.Barbarian;

        /// <summary>Whether a hero can wear it in a place, going by the kind alone.</summary>
        public bool Fits(ItemSlot place, HeroClass heroClass) => IsFor(heroClass) &&
            (place == Slot || place == ItemSlot.SecondCharm && Slot == ItemSlot.Charm ||
             place == ItemSlot.Offhand && Slot == ItemSlot.Weapon && !IsTwoHanded && HoldsTwoWeapons(heroClass));

        // What every kind of item can have. Each bonus is in a few places only, so nobody can stack one of them everywhere.
        private static readonly Affix[] WeaponBonuses =
            { Affix.Power, Affix.Recharge, Affix.CritDamage, Affix.BigEnemies, Affix.AbilityPower, Affix.LifeSteal, Affix.Healing };
        private static readonly Affix[] ShieldBonuses = { Affix.Health, Affix.Block, Affix.Protection, Affix.Thorns, Affix.ResistAll };
        private static readonly Affix[] TalismanBonuses = { Affix.Power, Affix.Healing, Affix.LifeSteal, Affix.BigEnemies, Affix.CritChance };
        private static readonly Affix[] TomeBonuses = { Affix.AbilityPower, Affix.Recharge, Affix.AbilityArea, Affix.Healing, Affix.Learning };
        private static readonly Affix[] HelmBonuses = { Affix.AbilityPower, Affix.Recharge, Affix.AbilityArea, Affix.Learning, Affix.Luck };
        private static readonly Affix[] ChestBonuses = { Affix.Health, Affix.Protection, Affix.Renewal, Affix.Thorns, Affix.Recharge };
        private static readonly Affix[] LegBonuses = { Affix.Health, Affix.Renewal, Affix.Thorns, Affix.Protection };
        private static readonly Affix[] GloveBonuses = { Affix.Haste, Affix.CritChance, Affix.CritDamage };
        private static readonly Affix[] BootBonuses = { Affix.PartySpeed, Affix.TrapSense, Affix.SureFooting, Affix.LightStep, Affix.Momentum };
        private static readonly Affix[] BeltBonuses = { Affix.TrinketPower, Affix.TrinketReach, Affix.TrinketShare };
        private static readonly Affix[] CloakBonuses =
            { Affix.Armor, Affix.ResistFire, Affix.ResistFrost, Affix.ResistPoison, Affix.ResistShadow, Affix.ResistHoly, Affix.ResistAll };
        private static readonly Affix[] NeckBonuses = { Affix.PartyPower, Affix.PartyGuard, Affix.PartyRenewal, Affix.PartyRecharge };
        private static readonly Affix[] CharmBonuses =
        {
            Affix.Power, Affix.Health, Affix.Recharge, Affix.Haste, Affix.CritChance, Affix.AbilityPower, Affix.Healing, Affix.Renewal,
            Affix.Learning, Affix.Luck
        };

        private static ItemBase OneHanded(string id, string name, Affix own, params HeroClass[] classes) =>
            new ItemBase(id, name, ItemSlot.Weapon, classes)
            {
                Main = Affix.Power, MainShare = 1f, Own = new[] { own }, Bonuses = WeaponBonuses, BonusShare = BigShare
            };

        private static ItemBase TwoHanded(string id, string name, Affix own, params HeroClass[] classes) =>
            new ItemBase(id, name, ItemSlot.Weapon, classes)
            {
                IsTwoHanded = true, Main = Affix.Power, MainShare = TwoHandedMain, Own = new[] { own }, OwnShare = TwoHandedBonuses,
                Bonuses = WeaponBonuses, BonusShare = BigShare * TwoHandedBonuses
            };

        /// <summary>The helm, chest and legs of a material. Heavier ones have more armor.</summary>
        private static ItemBase[] Suit(float armor, Affix always, (string Id, string Name) helm, (string Id, string Name) chest, (string Id, string Name) legs,
            params HeroClass[] classes) => new[]
        {
            new ItemBase(helm.Id, helm.Name, ItemSlot.Helm, classes)
            {
                ArmorShare = 0.55f * armor, Own = new[] { Affix.AbilityPower, Affix.Recharge, Affix.AbilityArea }, Bonuses = HelmBonuses, BonusShare = SmallShare
            },
            new ItemBase(chest.Id, chest.Name, ItemSlot.Chest, classes)
            {
                Main = Affix.Health, MainShare = 1f, ArmorShare = 1.4f * armor, Own = new[] { always }, Bonuses = ChestBonuses, BonusShare = BigShare
            },
            new ItemBase(legs.Id, legs.Name, ItemSlot.Legs, classes)
            {
                ArmorShare = 0.85f * armor, Own = new[] { Affix.Health, Affix.Renewal, Affix.Thorns }, Bonuses = LegBonuses, BonusShare = SmallShare
            }
        };

        private static ItemBase Simple(string id, string name, ItemSlot slot, Affix own, Affix[] bonuses, float ownShare = 1f) =>
            new ItemBase(id, name, slot) { Own = new[] { own }, OwnShare = ownShare, Bonuses = bonuses, BonusShare = SmallShare };

        private static ItemBase Wild(Affix effect, string name) =>
            new ItemBase(effect.Id, name, ItemSlot.Charm) { IsWild = true, Own = new[] { effect }, Bonuses = CharmBonuses, BonusShare = SmallShare };

        /// <summary>Every class can choose between a two-handed weapon and a one-handed one with something beside it.</summary>
        public static readonly IReadOnlyList<ItemBase> All = new[]
        {
            OneHanded("sword", "Sword", Affix.Power, HeroClass.Paladin, HeroClass.Fighter, HeroClass.Barbarian),
            OneHanded("axe", "Axe", Affix.CritDamage, HeroClass.Barbarian, HeroClass.Fighter),
            OneHanded("mace", "Mace", Affix.BigEnemies, HeroClass.Paladin, HeroClass.Cleric, HeroClass.Shaman),
            OneHanded("dagger", "Dagger", Affix.CritChance, HeroClass.Rogue, HeroClass.Bard, HeroClass.Ranger),
            OneHanded("handcrossbow", "Hand Crossbow", Affix.Haste, HeroClass.Rogue, HeroClass.Ranger),
            OneHanded("wand", "Wand", Affix.Haste, HeroClass.Wizard, HeroClass.Warlock, HeroClass.Cleric),
            OneHanded("sickle", "Sickle", Affix.LifeSteal, HeroClass.Druid, HeroClass.Warlock),
            TwoHanded("greatsword", "Greatsword", Affix.Power, HeroClass.Paladin, HeroClass.Fighter, HeroClass.Barbarian),
            TwoHanded("greataxe", "Great Axe", Affix.CritDamage, HeroClass.Barbarian),
            TwoHanded("spear", "Spear", Affix.BigEnemies, HeroClass.Fighter),
            TwoHanded("warhammer", "Warhammer", Affix.BigEnemies, HeroClass.Paladin, HeroClass.Cleric, HeroClass.Shaman),
            TwoHanded("bow", "Bow", Affix.Haste, HeroClass.Ranger),
            TwoHanded("crossbow", "Crossbow", Affix.Power, HeroClass.Ranger, HeroClass.Rogue),
            TwoHanded("staff", "Staff", Affix.AbilityPower, HeroClass.Wizard, HeroClass.Druid, HeroClass.Warlock, HeroClass.Shaman),
            TwoHanded("lute", "Lute", Affix.Recharge, HeroClass.Bard),

            new ItemBase("shield", "Shield", ItemSlot.Offhand, HeroClass.Paladin, HeroClass.Fighter, HeroClass.Shaman, HeroClass.Cleric)
                { ArmorShare = 0.9f, Own = new[] { Affix.Block }, OwnShare = 1.2f, Bonuses = ShieldBonuses },
            new ItemBase("talisman", "Talisman", ItemSlot.Offhand, HeroClass.Ranger, HeroClass.Rogue, HeroClass.Barbarian, HeroClass.Bard,
                    HeroClass.Wizard, HeroClass.Warlock, HeroClass.Druid, HeroClass.Shaman, HeroClass.Cleric)
                { Main = Affix.Power, MainShare = 0.25f, Own = new[] { Affix.Renewal }, OwnShare = 0.8f, Bonuses = TalismanBonuses },
            new ItemBase("tome", "Tome", ItemSlot.Offhand, HeroClass.Bard, HeroClass.Wizard, HeroClass.Warlock, HeroClass.Druid, HeroClass.Cleric)
                { Main = Affix.Recharge, MainShare = 0.2f, Own = new[] { Affix.AbilityPower }, OwnShare = 1.6f, Bonuses = TomeBonuses }
        }
        .Concat(Suit(1.2f, Affix.Protection, ("greathelm", "Great Helm"), ("plate", "Plate"), ("greaves", "Greaves"),
            HeroClass.Paladin, HeroClass.Fighter, HeroClass.Cleric))
        .Concat(Suit(1f, Affix.Haste, ("hood", "Hood"), ("leather", "Leathers"), ("breeches", "Breeches"),
            HeroClass.Ranger, HeroClass.Rogue, HeroClass.Druid, HeroClass.Barbarian, HeroClass.Bard, HeroClass.Shaman))
        .Concat(Suit(0.8f, Affix.AbilityPower, ("circlet", "Circlet"), ("robe", "Robe"), ("skirts", "Skirts"),
            HeroClass.Wizard, HeroClass.Warlock, HeroClass.Cleric, HeroClass.Druid))
        .Concat(new[]
        {
            Simple("gloves", "Gloves", ItemSlot.Gloves, Affix.Haste, GloveBonuses, 0.8f),
            Simple("handwraps", "Handwraps", ItemSlot.Gloves, Affix.CritChance, GloveBonuses),
            Simple("gauntlets", "Gauntlets", ItemSlot.Gloves, Affix.CritDamage, GloveBonuses),

            Simple("sandals", "Winged Sandals", ItemSlot.Boots, Affix.PartySpeed, BootBonuses, 0.8f),
            Simple("boots", "Scout Boots", ItemSlot.Boots, Affix.TrapSense, BootBonuses),
            Simple("cleats", "Cleats", ItemSlot.Boots, Affix.SureFooting, BootBonuses),
            Simple("waders", "Waders", ItemSlot.Boots, Affix.LightStep, BootBonuses),
            Simple("sabatons", "Sabatons", ItemSlot.Boots, Affix.Momentum, BootBonuses),

            Simple("belt", "Belt", ItemSlot.Belt, Affix.TrinketPower, BeltBonuses),

            new ItemBase("warcloak", "War Cloak", ItemSlot.Back)
                { ArmorShare = 0.8f, Own = new[] { Affix.ResistAll }, OwnShare = 0.7f, Bonuses = CloakBonuses, BonusShare = SmallShare },
            Simple("firecloak", "Salamander Cloak", ItemSlot.Back, Affix.ResistFire, CloakBonuses),
            Simple("frostcloak", "Fur Cloak", ItemSlot.Back, Affix.ResistFrost, CloakBonuses),
            Simple("poisoncloak", "Oilskin Cloak", ItemSlot.Back, Affix.ResistPoison, CloakBonuses),
            Simple("shadowcloak", "Pilgrim Cloak", ItemSlot.Back, Affix.ResistShadow, CloakBonuses),
            Simple("holycloak", "Heretic Cloak", ItemSlot.Back, Affix.ResistHoly, CloakBonuses),

            Simple("torc", "Torc", ItemSlot.Neck, Affix.PartyPower, NeckBonuses, 0.8f),
            Simple("amulet", "Amulet", ItemSlot.Neck, Affix.PartyGuard, NeckBonuses, 0.8f),
            Simple("locket", "Locket", ItemSlot.Neck, Affix.PartyRenewal, NeckBonuses, 0.8f),
            Simple("pendant", "Pendant", ItemSlot.Neck, Affix.PartyRecharge, NeckBonuses, 0.8f),

            new ItemBase(Ring, "Ring", ItemSlot.Charm)
            {
                Main = Affix.Recharge, MainShare = 0.3f, Own = new[] { Affix.CritChance, Affix.Health, Affix.Power, Affix.Haste }, OwnShare = 0.6f,
                Bonuses = CharmBonuses, BonusShare = SmallShare
            },
            new ItemBase(UnoLoop, "Ring", ItemSlot.Charm) { IsUnique = true, Own = new[] { Affix.AllStats }, Bonuses = CharmBonuses },
            Wild(Affix.LoadedDie, "Loaded Die"),
            Wild(Affix.PocketGhost, "Pocket Ghost"),
            Wild(Affix.FrogTotem, "Frog Totem"),
            Wild(Affix.TameMimic, "Tame Mimic"),
            Wild(Affix.GreedyCoin, "Greedy Coin"),
            Wild(Affix.RedString, "Red String"),
            Wild(Affix.CopycatShell, "Copycat Shell"),
            Wild(Affix.CursedDoll, "Cursed Doll"),
            Wild(Affix.TornMap, "Torn Map"),
            Wild(Affix.PartyPopper, "Party Popper")
        }).ToArray();

        /// <summary>How deep the party has to go before items for a place drop.</summary>
        public static int FirstDepth(ItemSlot slot) => slot switch
        {
            ItemSlot.Legs or ItemSlot.Gloves or ItemSlot.Boots => 3,
            ItemSlot.Helm or ItemSlot.Belt => 5,
            ItemSlot.Neck or ItemSlot.Back => 8,
            _ => 1
        };

        /// <returns>Null for an unknown id.</returns>
        public static ItemBase Find(string id) => id != null && ById.TryGetValue(id, out ItemBase kind) ? kind : null;

        private static readonly Dictionary<string, ItemBase> ById = All.ToDictionary(b => b.Id);

        /// <summary>What a hero of a class can wear in a place, without what is unique.</summary>
        public static IReadOnlyList<ItemBase> For(HeroClass heroClass, ItemSlot place) => All.Where(b => !b.IsUnique && b.Fits(place, heroClass)).ToArray();
    }
}

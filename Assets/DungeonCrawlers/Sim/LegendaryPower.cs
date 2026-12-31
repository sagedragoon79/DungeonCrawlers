using System.Collections.Generic;
using System.Linq;

namespace DungeonCrawlers.Sim
{
    public enum PowerKind
    {
        Widowmaker,
        Skybreaker,
        Twinfang,
        Kingsbane,
        Gravecheater,
        StubbornHeart,
        MartyrsVow,
        Winterhide,
        BorrowedTime,
        RedThirst,
        SecondWish,
        FallenStar,
        AnsweringWall,
        GrudgeStone,
        UnfinishedTale,
        EchoingCrown,
        CrowdedMind,
        MercysVisor,
        LastLegs,
        LongRoad,
        StandFast,
        BrawlersFists,
        ReapersGrip,
        ChannelersTouch,
        CinderPath,
        RunningStart,
        ColdFeet,
        UntouchedMantle,
        ChameleonCloak,
        SharedShelter,
        AnyWayBuckle,
        DoubleBuckle,
        Cornerstone,
        Dawnstone,
        WarHorn,
        HeartOfTheCompany
    }

    /// <summary>What only a legendary item can do. The numbers are in <see cref="SimConfig"/>.</summary>
    public sealed class LegendaryPower
    {
        public readonly PowerKind Kind;

        /// <summary>Written to save files, so it must never change.</summary>
        public readonly string Id;

        /// <summary>Also the name of the item.</summary>
        public readonly string Name;
        public readonly ItemSlot Slot;
        public readonly string Description;

        /// <summary>Id of the only <see cref="ItemBase"/> that can have it, or null for every kind of its slot.</summary>
        private readonly string _only;

        private LegendaryPower(PowerKind kind, string id, string name, ItemSlot slot, string description, string only = null)
        {
            Kind = kind;
            Id = id;
            Name = name;
            Slot = slot;
            Description = description;
            _only = only;
        }

        /// <summary>True when a second hero with the same power adds nothing.</summary>
        public bool CountsOnce => Kind == PowerKind.MartyrsVow || Kind == PowerKind.SharedShelter || Kind == PowerKind.CinderPath ||
            Kind == PowerKind.RedThirst || Kind == PowerKind.Dawnstone;

        /// <summary>In the order of <see cref="PowerKind"/>.</summary>
        public static readonly IReadOnlyList<LegendaryPower> All = new[]
        {
            new LegendaryPower(PowerKind.Widowmaker, "widowmaker", "Widowmaker", ItemSlot.Weapon, "Enemies below a third of their health take 60% more damage from this hero."),
            new LegendaryPower(PowerKind.Skybreaker, "skybreaker", "Skybreaker", ItemSlot.Weapon, "Every eighth attack calls down lightning on everyone around its target."),
            new LegendaryPower(PowerKind.Twinfang, "twinfang", "Twinfang", ItemSlot.Weapon, "One attack in five is followed by another at once."),
            new LegendaryPower(PowerKind.Kingsbane, "kingsbane", "Kingsbane", ItemSlot.Weapon, "50% more damage to champions and bosses."),
            new LegendaryPower(PowerKind.Gravecheater, "gravecheater", "Gravecheater", ItemSlot.Chest, "Once on every floor, a deadly blow leaves this hero with 40% health instead."),
            new LegendaryPower(PowerKind.StubbornHeart, "stubborn-heart", "Stubborn Heart", ItemSlot.Chest, "Below 40% health, this hero takes 30% less damage."),
            new LegendaryPower(PowerKind.MartyrsVow, "martyrs-vow", "Martyr's Vow", ItemSlot.Chest, "While this hero stands, the other three take 8% less damage. Two of these don't add up."),
            new LegendaryPower(PowerKind.Winterhide, "winterhide", "Winterhide", ItemSlot.Chest, "Enemies that bite this hero are slowed, and four in ten freeze."),
            new LegendaryPower(PowerKind.BorrowedTime, "borrowed-time", "Borrowed Time", ItemSlot.Charm, "This hero's button ability brings everyone else's back 1.5 seconds sooner."),
            new LegendaryPower(PowerKind.RedThirst, "red-thirst", "Red Thirst", ItemSlot.Charm, "Every tenth kill of the party heals everyone by 1.5%. Only one hero's counts."),
            new LegendaryPower(PowerKind.SecondWish, "second-wish", "Second Wish", ItemSlot.Charm, "The button ability has a 35% chance to be ready again at once."),
            new LegendaryPower(PowerKind.FallenStar, "fallen-star", "Fallen Star", ItemSlot.Charm, "Every 12 seconds a star falls on the biggest crowd nearby."),
            new LegendaryPower(PowerKind.AnsweringWall, "answering-wall", "Answering Wall", ItemSlot.Offhand, "Every blocked hit makes the next attack three times as strong.", "shield"),
            new LegendaryPower(PowerKind.GrudgeStone, "grudge-stone", "Grudge Stone", ItemSlot.Offhand, "Every hit makes the next ones on the same enemy 6% stronger, up to 60%.", "talisman"),
            new LegendaryPower(PowerKind.UnfinishedTale, "unfinished-tale", "Unfinished Tale", ItemSlot.Offhand, "After the button ability, this hero attacks 40% faster for 5 seconds.", "tome"),
            new LegendaryPower(PowerKind.EchoingCrown, "echoing-crown", "Echoing Crown", ItemSlot.Helm, "The button ability strikes a second time at half strength."),
            new LegendaryPower(PowerKind.CrowdedMind, "crowded-mind", "Crowded Mind", ItemSlot.Helm, "The button ability is 5% stronger for every enemy close by, up to 60%."),
            new LegendaryPower(PowerKind.MercysVisor, "mercys-visor", "Mercy's Visor", ItemSlot.Helm, "The button ability also heals the most hurt hero by 15%."),
            new LegendaryPower(PowerKind.LastLegs, "last-legs", "Last Legs", ItemSlot.Legs, "Below a third of their health, this hero recovers 2% every second."),
            new LegendaryPower(PowerKind.LongRoad, "the-long-road", "The Long Road", ItemSlot.Legs, "Every 10 seconds on a floor, this hero takes 1% less damage, up to 25%."),
            new LegendaryPower(PowerKind.StandFast, "stand-fast", "Stand Fast", ItemSlot.Legs, "While the party stands still, this hero takes 30% less damage."),
            new LegendaryPower(PowerKind.BrawlersFists, "brawlers-fists", "Brawler's Fists", ItemSlot.Gloves, "Every fifth attack hits harder and throws enemies back."),
            new LegendaryPower(PowerKind.ReapersGrip, "reapers-grip", "Reaper's Grip", ItemSlot.Gloves, "Every fifth attack also hits everyone near the target."),
            new LegendaryPower(PowerKind.ChannelersTouch, "channelers-touch", "Channeler's Touch", ItemSlot.Gloves, "Every fifth attack spreads the weapon's element to enemies close by."),
            new LegendaryPower(PowerKind.CinderPath, "cinder-path", "Cinder Path", ItemSlot.Boots, "The party leaves a burning trail while it moves. Two leave no more than one."),
            new LegendaryPower(PowerKind.RunningStart, "running-start", "Running Start", ItemSlot.Boots, "After 3 seconds on the move, the next attack is two and a half times as strong."),
            new LegendaryPower(PowerKind.ColdFeet, "cold-feet", "Cold Feet", ItemSlot.Boots, "When a hero drops below 30% health, the party runs 30% faster and takes 25% less damage for 4 seconds."),
            new LegendaryPower(PowerKind.UntouchedMantle, "untouched-mantle", "Untouched Mantle", ItemSlot.Back, "After 5 seconds without being hit, the next hit does nothing."),
            new LegendaryPower(PowerKind.ChameleonCloak, "chameleon-cloak", "Chameleon Cloak", ItemSlot.Back, "After a hit, this hero takes 30% less damage of that kind for 6 seconds."),
            new LegendaryPower(PowerKind.SharedShelter, "shared-shelter", "Shared Shelter", ItemSlot.Back, "The others get a third of this hero's armor and resistances. Only the best counts."),
            new LegendaryPower(PowerKind.AnyWayBuckle, "any-way-buckle", "Any-Way Buckle", ItemSlot.Belt, "The trinket works in every formation and position, a quarter stronger."),
            new LegendaryPower(PowerKind.DoubleBuckle, "double-buckle", "Double Buckle", ItemSlot.Belt, "Holds a second trinket. Pick it on the Trinkets page."),
            new LegendaryPower(PowerKind.Cornerstone, "cornerstone", "Cornerstone", ItemSlot.Belt, "While the trinket works, this hero does 20% more damage."),
            new LegendaryPower(PowerKind.Dawnstone, "dawnstone", "Dawnstone", ItemSlot.Neck, "Every 40 seconds, a shield halves all damage to the party for 5 seconds. Two don't add up."),
            new LegendaryPower(PowerKind.WarHorn, "war-horn", "War Horn", ItemSlot.Neck, "Every 40 seconds, everyone attacks 40% faster for 5 seconds."),
            new LegendaryPower(PowerKind.HeartOfTheCompany, "heart-of-the-company", "Heart of the Company", ItemSlot.Neck, "Every 40 seconds, everyone recovers a fifth of their health.")
        };

        /// <summary>Whether items of a kind can have it.</summary>
        public bool IsFor(ItemBase kind) => kind.Slot == Slot && (_only == null || _only == kind.Id);

        /// <returns>Null for an empty or unknown id.</returns>
        public static LegendaryPower Find(string id) => All.FirstOrDefault(p => p.Id == id);
    }
}

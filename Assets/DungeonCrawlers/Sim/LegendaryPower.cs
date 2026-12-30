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
        FallenStar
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

        private LegendaryPower(PowerKind kind, string id, string name, ItemSlot slot, string description)
        {
            Kind = kind;
            Id = id;
            Name = name;
            Slot = slot;
            Description = description;
        }

        /// <summary>In the order of <see cref="PowerKind"/>.</summary>
        public static readonly IReadOnlyList<LegendaryPower> All = new[]
        {
            new LegendaryPower(PowerKind.Widowmaker, "widowmaker", "Widowmaker", ItemSlot.Weapon, "Enemies below a third of their health take 60% more damage from this hero."),
            new LegendaryPower(PowerKind.Skybreaker, "skybreaker", "Skybreaker", ItemSlot.Weapon, "Every eighth attack calls down lightning on everyone around its target."),
            new LegendaryPower(PowerKind.Twinfang, "twinfang", "Twinfang", ItemSlot.Weapon, "One attack in five is followed by another at once."),
            new LegendaryPower(PowerKind.Kingsbane, "kingsbane", "Kingsbane", ItemSlot.Weapon, "50% more damage to champions and bosses."),
            new LegendaryPower(PowerKind.Gravecheater, "gravecheater", "Gravecheater", ItemSlot.Chest, "Once on every floor, a deadly blow leaves this hero with 40% health instead."),
            new LegendaryPower(PowerKind.StubbornHeart, "stubborn-heart", "Stubborn Heart", ItemSlot.Chest, "Below 40% health, this hero takes 30% less damage."),
            new LegendaryPower(PowerKind.MartyrsVow, "martyrs-vow", "Martyr's Vow", ItemSlot.Chest, "While this hero stands, the other three take 8% less damage."),
            new LegendaryPower(PowerKind.Winterhide, "winterhide", "Winterhide", ItemSlot.Chest, "Enemies that bite this hero are slowed, and four in ten freeze."),
            new LegendaryPower(PowerKind.BorrowedTime, "borrowed-time", "Borrowed Time", ItemSlot.Charm, "This hero's button ability brings everyone else's back 1.5 seconds sooner."),
            new LegendaryPower(PowerKind.RedThirst, "red-thirst", "Red Thirst", ItemSlot.Charm, "Every tenth kill of the party heals everyone by 1.5%."),
            new LegendaryPower(PowerKind.SecondWish, "second-wish", "Second Wish", ItemSlot.Charm, "The button ability has a 35% chance to be ready again at once."),
            new LegendaryPower(PowerKind.FallenStar, "fallen-star", "Fallen Star", ItemSlot.Charm, "Every 12 seconds a star falls on the biggest crowd nearby.")
        };

        /// <summary>Whether items of a kind can have it.</summary>
        public bool IsFor(ItemBase kind) => kind.Slot == Slot;

        /// <returns>Null for an empty or unknown id.</returns>
        public static LegendaryPower Find(string id) => All.FirstOrDefault(p => p.Id == id);
    }
}

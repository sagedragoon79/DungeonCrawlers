using System;
using System.Collections.Generic;
using System.Linq;

namespace DungeonCrawlers.Sim
{
    /// <summary>
    /// The people a hero comes from. Every race is a small bonus without a drawback, so no class has a wrong one.
    /// </summary>
    public sealed class Race
    {
        /// <summary>Written to save files, so it must never change.</summary>
        public readonly string Id;

        public readonly string Name;
        public readonly string Description;

        /// <summary>One name for each class, because there is one hero of every race and class.</summary>
        private readonly string[] _heroNames;
        private readonly Action<HeroStats> _apply;

        private Race(string id, string name, string description, Action<HeroStats> apply, params string[] heroNames)
        {
            Id = id;
            Name = name;
            Description = description;
            _apply = apply;
            _heroNames = heroNames;
        }

        public void ApplyTo(HeroStats stats) => _apply(stats);

        public string NameFor(HeroClass heroClass) => _heroNames[(int)heroClass];

        // Names are in the order of HeroClass: Paladin, Ranger, Wizard, Cleric, Rogue, Druid, Warlock, Barbarian, Fighter, Bard,
        // Shaman.
        public static readonly Race Human = new Race("human", "Human",
            "4% more damage, healing and health. Learns 15% faster.", s =>
            {
                s.ScalePower(1.04f);
                s.ScaleHealth(1.04f);
                s.Learning *= 1.15f;
            }, "Alden", "Mara", "Corwin", "Elise", "Jory", "Wren", "Silas", "Hilde", "Roland", "Tamsin", "Oren");

        public static readonly Race Elf = new Race("elf", "Elf",
            "Attacks 8% faster.", s => s.Cooldown /= 1.08f,
            "Caelith", "Sylwen", "Ilarion", "Lunara", "Vaelis", "Faelar", "Nythera", "Torael", "Aerin", "Lirael", "Isilme");

        public static readonly Race Dwarf = new Race("dwarf", "Dwarf",
            "Takes 10% less damage. Breaks cracked walls.", s => s.DamageTaken *= 0.9f,
            "Borin", "Dagny", "Orsik", "Helga", "Nabbi", "Mossbeard", "Durgan", "Brunhild", "Thrain", "Kettil", "Hroda");

        public static readonly Race Halfling = new Race("halfling", "Halfling",
            "Lucky: 12% more chance of a critical hit. Notices traps and secret passages.", s =>
            {
                s.CritChance += 0.12f;
                s.Scouting++;
            },
            "Perrin", "Rosie", "Milo", "Poppy", "Pip", "Clover", "Tobin", "Bramble", "Corrin", "Fennel", "Barley");

        public static readonly Race Orc = new Race("orc", "Orc",
            "Up to 25% more damage when wounded.", s => s.Rage += 0.25f,
            "Morga", "Ruk", "Zogar", "Shura", "Snik", "Urtha", "Vazgul", "Grosh", "Karga", "Dromm", "Zulka");

        public static readonly Race Gnome = new Race("gnome", "Gnome",
            "Abilities return 15% sooner.", s => s.ScaleRecharge(0.85f),
            "Boddy", "Nissa", "Fizwick", "Tilly", "Zook", "Burdock", "Quill", "Bimble", "Gimble", "Lilli", "Wizzle");

        public static readonly Race Dragonkin = new Race("dragonkin", "Dragonkin",
            "Attacks set enemies on fire, or burn hotter if they already do.", s =>
            {
                if (s.OnHit.HasFlag(Ailments.Burn)) s.BurnPower *= 1.35f;
                else s.BurnPower *= 0.25f;
                s.OnHit |= Ailments.Burn;
            }, "Aurax", "Sesska", "Pyrrhus", "Vaskia", "Kivrin", "Thessar", "Umbrax", "Krazoth", "Drakar", "Zinnara", "Tempest");

        public static readonly Race Fiendkin = new Race("fiendkin", "Fiendkin",
            "1.5% of all damage dealt returns as health.", s => s.LifeSteal += 0.015f,
            "Penance", "Ashka", "Malphas", "Solace", "Shade", "Nettle", "Azra", "Ruin", "Valor", "Lyric", "Cinder");

        public static readonly IReadOnlyList<Race> All = new[] { Human, Elf, Dwarf, Halfling, Orc, Gnome, Dragonkin, Fiendkin };

        /// <returns>Null for an unknown id.</returns>
        public static Race Find(string id) => All.FirstOrDefault(r => r.Id == id);

        /// <summary>The race of the first hero of a class: the ones who were there from the start.</summary>
        public static Race ClassicFor(HeroClass heroClass)
        {
            switch (heroClass)
            {
                case HeroClass.Ranger:
                case HeroClass.Druid: return Elf;
                case HeroClass.Wizard: return Gnome;
                case HeroClass.Cleric: return Dwarf;
                case HeroClass.Rogue: return Halfling;
                case HeroClass.Warlock: return Fiendkin;
                case HeroClass.Barbarian:
                case HeroClass.Shaman: return Orc;
                case HeroClass.Fighter: return Dragonkin;
                default: return Human;
            }
        }
    }
}

using System;
using System.Collections.Generic;

namespace DungeonCrawlers.Sim
{
    /// <summary>
    /// What is written to disk. Plain public fields, because that is what Unity's JSON writer supports.
    /// Things are stored by name, so classes and upgrades can be added or reordered without breaking saves.
    /// </summary>
    [Serializable]
    public sealed class SaveData
    {
        public const int CurrentVersion = 2;

        /// <summary>1 is from before heroes had races, when every class was there from the start.</summary>
        public int Version = CurrentVersion;
        public int Gold;

        /// <summary>The deepest depth the party may enter in any dungeon.</summary>
        public int DeepestDepth = 1;

        /// <summary>The same for each dungeon, in the order of <see cref="DungeonKind"/>. 0 is a dungeon that is still locked.</summary>
        public List<int> DungeonDepths = new List<int>();

        public int ChosenDepth = 1;

        /// <summary>The name of a <see cref="DungeonKind"/>.</summary>
        public string ChosenDungeon = "";

        /// <summary>A class and number for each place, such as "Ranger 2".</summary>
        public List<string> Party = new List<string>();
        public List<HeroProgress> Heroes = new List<HeroProgress>();

        /// <summary>Each <see cref="GuildUpgrade"/> and <see cref="GreatWork"/> that has been bought.</summary>
        public List<Rank> Guild = new List<Rank>();

        /// <summary>How many stones of each <see cref="Rune"/> wait to be carved. New in version 2, so older saves have none.</summary>
        public List<Rank> RuneStones = new List<Rank>();

        /// <summary>Items nobody wears, in the order they were found.</summary>
        public List<Item> Bag = new List<Item>();

        /// <summary>What disenchanted items leave behind. Not in saves from before 2026-12-30.</summary>
        public int Essence;

        /// <summary>What disenchanted set pieces leave behind as well. The blacksmith makes missing pieces from them.</summary>
        public int RelicShards;

        /// <summary>The highest <see cref="Item.Serial"/> so far.</summary>
        public int LastSerial;

        /// <summary>False in saves from before 2026-12-30, when heroes had three places for items. Those items are gone.</summary>
        public bool HasTwelveSlots;

        /// <summary>Common and magic items that nobody needs turn into essence as soon as a run ends.</summary>
        public bool TidiesUp;

        /// <summary>Adventurers waiting in the tavern for someone to hire them.</summary>
        public List<HeroProgress> Offers = new List<HeroProgress>();

        /// <summary>The next run has a captive, even when the player already knows every class.</summary>
        public bool CaptiveDue = true;

        /// <summary>How far along every begun <see cref="Quest"/> is. Those that look at the town are not in here.</summary>
        public List<Rank> QuestProgress = new List<Rank>();

        /// <summary>Ids of the quests whose reward has been collected.</summary>
        public List<string> QuestsClaimed = new List<string>();

        /// <summary>Ids of the omens the fortune teller has drawn.</summary>
        public List<string> Omens = new List<string>();

        /// <summary>Ids of the omen and patron for the next run. Empty for none.</summary>
        public string Omen = "";
        public string Patron = "";

        /// <summary>Ids of the oaths the party has sworn.</summary>
        public List<string> Oaths = new List<string>();

        /// <summary>Ids of the riddles the player has heard, the latest last. Not in saves from before 2026-12-29.</summary>
        public List<string> Riddles = new List<string>();

        /// <summary>The kinds of the last few puzzles the party has found, the latest last.</summary>
        public List<string> Puzzles = new List<string>();
    }

    /// <summary>One hero and everything that hero has earned. Two heroes of the same class share nothing.</summary>
    [Serializable]
    public sealed class HeroProgress
    {
        public string Class;

        /// <summary>Tells heroes of the same class apart, counting from 1.</summary>
        public int Number = 1;

        /// <summary><see cref="Class"/> as the game knows it. Filled in by <see cref="Profile"/>, not saved.</summary>
        [NonSerialized] public HeroClass Type;

        /// <summary>Id of a <see cref="Sim.Race"/>. Empty in old saves, until <see cref="Profile"/> fills it in.</summary>
        public string Race = "";

        /// <summary><see cref="Race"/> as the game knows it. Filled in by <see cref="Profile"/>, not saved.</summary>
        [NonSerialized] public Race People;

        /// <summary>Id of a <see cref="PrestigeClass"/>, or empty.</summary>
        public string Prestige = "";

        /// <summary>Id of the one the hero took on top of <see cref="Prestige"/>, or empty.</summary>
        public string SecondPrestige = "";

        /// <summary>How often the hero has paid to change prestige class. Each time makes the next one dearer, up to a limit.</summary>
        public int PrestigeChanges;

        /// <summary>The player uses this hero's signature ability, instead of leaving it to auto-cast.</summary>
        public bool ManualCast;

        public int Level = 1;
        public int Experience;
        public List<Rank> Skills = new List<Rank>();

        /// <summary>What the hero wears, at most one in each <see cref="ItemSlot"/>.</summary>
        public List<Item> Items = new List<Item>();

        /// <summary>Each <see cref="Rune"/> carved for this hero, and those that are set in the weapon now.</summary>
        public List<Rank> Runes = new List<Rank>();
        public List<string> SetRunes = new List<string>();

        /// <summary>Each <see cref="Sim.Trinket"/> this hero owns, and the id of the one they wear, or empty.</summary>
        public List<Rank> Trinkets = new List<Rank>();
        public string Trinket = "";

        /// <summary>The other one on a Double Buckle, or empty.</summary>
        public string SecondTrinket = "";

        /// <summary>A <see cref="HeroRole"/> by name: what the hero should be good at. Empty for a bit of everything.</summary>
        public string Leaning = "";

        /// <summary>What the hero wears for different runs, and the index of the one they wear now. That one is only as new as the last switch.</summary>
        public List<Outfit> Outfits = new List<Outfit>();
        public int Outfit;

        /// <summary>Names of each <see cref="ItemSlot"/> that is left alone when gear is picked for the hero.</summary>
        public List<string> LockedSlots = new List<string>();

        /// <summary>Names of run upgrades the hero always starts with, twice for one that starts at its second level.</summary>
        public List<string> Talents = new List<string>();

        /// <summary>Ids of the quests that gave this hero a title.</summary>
        public List<string> Titles = new List<string>();

        /// <summary>The one of <see cref="Titles"/> the hero goes by, or empty.</summary>
        public string Title = "";
    }

    [Serializable]
    public sealed class Rank
    {
        public string Id;
        public int Value;
    }
}

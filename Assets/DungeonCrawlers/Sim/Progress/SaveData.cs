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
        public int Version = 1;
        public int Gold;

        /// <summary>The deepest dungeon the party may enter.</summary>
        public int DeepestDepth = 1;

        public int ChosenDepth = 1;
        public List<string> Party = new List<string>();
        public List<HeroProgress> Heroes = new List<HeroProgress>();
        public List<Rank> Guild = new List<Rank>();
    }

    /// <summary>What one class has earned. Two heroes of the same class in a party share it.</summary>
    [Serializable]
    public sealed class HeroProgress
    {
        public string Class;

        /// <summary>Id of a <see cref="PrestigeClass"/>, or empty.</summary>
        public string Prestige = "";

        public int Level = 1;
        public int Experience;
        public List<Rank> Skills = new List<Rank>();
        public List<Rank> Gear = new List<Rank>();

        /// <summary>Names of run upgrades the hero always starts with.</summary>
        public List<string> Talents = new List<string>();
    }

    [Serializable]
    public sealed class Rank
    {
        public string Id;
        public int Value;
    }
}

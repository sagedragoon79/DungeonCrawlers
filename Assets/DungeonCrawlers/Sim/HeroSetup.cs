using System.Collections.Generic;

namespace DungeonCrawlers.Sim
{
    /// <summary>Everything a hero brings into a run.</summary>
    public sealed class HeroSetup
    {
        public readonly HeroClass Class;

        /// <summary>Numbers at the start of the run, with level, skills, gear and prestige already included.</summary>
        public readonly HeroStats Stats;

        /// <summary>The first the hero has chosen, or null. A second one is only in <see cref="Stats"/>.</summary>
        public readonly PrestigeClass Prestige;

        /// <summary>Null for a hero without one. Its bonus is included in <see cref="Stats"/>.</summary>
        public Race Race;

        /// <summary>Whether the hero starts out using their signature ability without being told.</summary>
        public bool AutoCast;

        public int Level = 1;

        /// <summary>Progress towards the next hero level.</summary>
        public int Experience;

        /// <summary>Run upgrades the hero already knows, once for each level. Their effect is included in <see cref="Stats"/>.</summary>
        public readonly List<Upgrade> KnownUpgrades = new List<Upgrade>();

        /// <summary>The runes set in the weapon.</summary>
        public readonly List<(Rune Rune, int Rank)> Runes = new List<(Rune Rune, int Rank)>();

        /// <summary>The one the hero wears, or null.</summary>
        public Trinket Trinket;
        public int TrinketRank;

        /// <summary>Only for a hero with a Double Buckle.</summary>
        public Trinket SecondTrinket;
        public int SecondTrinketRank;

        /// <summary>What the hero's legendary items do. Every other bonus of items is included in <see cref="Stats"/>.</summary>
        public readonly List<LegendaryPower> Powers = new List<LegendaryPower>();

        /// <summary>
        /// The set the hero wears all pieces of, or null. What two pieces do is included in <see cref="Stats"/>.
        /// </summary>
        public ItemSet Set;

        /// <summary>The same for the neck and both charms.</summary>
        public ItemSet RoleSet;

        /// <summary>What the hero took on top of <see cref="Prestige"/>, or null.</summary>
        public PrestigeClass SecondPrestige;

        public HeroSetup(HeroClass heroClass, HeroStats stats, PrestigeClass prestige = null)
        {
            Class = heroClass;
            Stats = stats;
            Prestige = prestige;
        }
    }
}

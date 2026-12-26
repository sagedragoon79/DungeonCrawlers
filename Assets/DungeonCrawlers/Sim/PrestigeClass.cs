using System;
using System.Collections.Generic;
using System.Linq;

namespace DungeonCrawlers.Sim
{
    /// <summary>A stronger form a hero class can take for good once it reaches <see cref="HeroLevels.PrestigeLevel"/>.</summary>
    public sealed class PrestigeClass
    {
        /// <summary>Written to save files, so it must never change.</summary>
        public readonly string Id;

        public readonly HeroClass Class;
        public readonly string Name;
        public readonly string Description;
        private readonly Action<HeroStats> _apply;

        private PrestigeClass(string id, HeroClass heroClass, string name, string description, Action<HeroStats> apply)
        {
            Id = id;
            Class = heroClass;
            Name = name;
            Description = description;
            _apply = apply;
        }

        public void ApplyTo(HeroStats stats) => _apply(stats);

        public static readonly IReadOnlyList<PrestigeClass> All = new PrestigeClass[0];

        public static IReadOnlyList<PrestigeClass> For(HeroClass heroClass) =>
            All.Where(p => p.Class == heroClass).ToArray();

        /// <returns>Null when there is no such prestige class.</returns>
        public static PrestigeClass Find(string id) => All.FirstOrDefault(p => p.Id == id);
    }
}

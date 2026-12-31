using System;
using System.Collections.Generic;
using System.Linq;

namespace DungeonCrawlers.Sim
{
    /// <summary>
    /// What the others in a party already wear of the things that only count once. A hero who brings the same adds nothing,
    /// or only as much as theirs is stronger.
    /// </summary>
    public sealed class PartyGear
    {
        private readonly Dictionary<Affix, float> _bonuses = new Dictionary<Affix, float>();
        private readonly HashSet<PowerKind> _powers = new HashSet<PowerKind>();

        /// <param name="others">What each of the other heroes wears.</param>
        public PartyGear(IEnumerable<IEnumerable<Item>> others)
        {
            foreach (IEnumerable<Item> worn in others)
            {
                var own = new Dictionary<Affix, float>();
                foreach (Item item in worn)
                {
                    if (item.LegendaryPower?.CountsOnce == true) _powers.Add(item.LegendaryPower.Kind);
                    foreach ((Affix affix, float value) in item.BonusesIn(item.WornIn))
                        if (affix.OnlyBestCounts) own[affix] = own.GetValueOrDefault(affix) + value;
                }

                foreach (KeyValuePair<Affix, float> bonus in own)
                    _bonuses[bonus.Key] = MathF.Max(_bonuses.GetValueOrDefault(bonus.Key), bonus.Value);
            }
        }

        public bool Has(LegendaryPower power) => _powers.Contains(power.Kind);

        /// <summary>Which part of a bonus the party would notice, from 0 to 1.</summary>
        public float ShareBeyond(Affix affix, float value) =>
            _bonuses.TryGetValue(affix, out float best) ? MathF.Max(0f, 1f - best / value) : 1f;

        /// <summary>Whether an item has anything that only counts once.</summary>
        public static bool Concerns(Item item) =>
            item != null && (item.LegendaryPower?.CountsOnce == true || item.BonusesIn(item.Slot).Any(b => b.Affix.OnlyBestCounts));
    }
}

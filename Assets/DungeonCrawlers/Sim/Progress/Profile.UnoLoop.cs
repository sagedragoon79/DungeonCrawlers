using System;
using System.Collections.Generic;
using System.Linq;

namespace DungeonCrawlers.Sim
{
    // One ring that looks like nothing much. What it really does is a secret, so no text in the game may tell.
    public sealed partial class Profile
    {
        /// <summary>There is only one. When it is sold it turns up in a dungeon again.</summary>
        public bool HasUnoLoop => Data.Bag.Concat(Known.SelectMany(h => h.Items)).Any(i => i.Base == ItemBase.UnoLoop);

        /// <summary>
        /// Its wearer gets the highest bonus of every other ring in the party. Charms are not rings. On most rings that is
        /// ability recharge, so with a ring on every finger the wearer uses abilities about twice as often.
        /// </summary>
        private IEnumerable<(Affix Affix, float Value)> CopiesFor(HeroProgress hero)
        {
            if (WornItems(hero).All(i => i.Base != ItemBase.UnoLoop)) return Array.Empty<(Affix, float)>();
            IEnumerable<HeroProgress> party = Party.Contains(hero) ? Party : new[] { hero };
            return party.SelectMany(WornItems).Where(i => i.Base == ItemBase.Ring).Select(ring => HighestOf(ring, hero.Type)).Where(b => b.Affix != null).ToArray();
        }

        /// <param name="wearer">Bonuses this class has no use for are left out.</param>
        private static (Affix Affix, float Value) HighestOf(Item ring, HeroClass wearer) => ring.BonusesIn(ring.WornIn)
            .Where(b => b.Affix.IsFor(wearer))
            .GroupBy(b => b.Affix).Select(g => (Affix: g.Key, Value: g.Sum(b => b.Value)))
            .OrderByDescending(b => b.Affix.PercentOf(b.Value)).FirstOrDefault();
    }
}

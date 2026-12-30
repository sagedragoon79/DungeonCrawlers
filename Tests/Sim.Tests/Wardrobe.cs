using System;
using System.Collections.Generic;
using System.Linq;
using DungeonCrawlers.Sim;

namespace DungeonCrawlers.Tests
{
    /// <summary>Dresses heroes for tests.</summary>
    internal static class Wardrobe
    {
        public static readonly ItemSlot[] AllPlaces = (ItemSlot[])Enum.GetValues(typeof(ItemSlot));

        public static Item Make(HeroClass heroClass, ItemSlot place, Rarity rarity, int level = 10, int seed = 1) =>
            ItemRoller.Make(new SimRandom(seed), level, heroClass, place, rarity);

        /// <summary>The best of a few items of one rarity in every place that is open at a level.</summary>
        public static void Dress(Profile profile, HeroProgress hero, Rarity rarity, int level, int seed = 1, int tries = 1, IReadOnlyList<ItemSlot> places = null)
        {
            foreach (ItemSlot place in places ?? ItemRoller.PlacesAt(level))
                for (int i = 0; i < tries; i++)
                    profile.Data.Bag.Add(Make(hero.Type, place, rarity, level, seed * 1000 + (int)hero.Type * 37 + (int)place * 101 + i));
            profile.WearBest(hero);
            foreach (Item left in profile.Bag.Where(i => !i.IsBound).ToArray()) profile.Data.Bag.Remove(left);
        }
    }
}

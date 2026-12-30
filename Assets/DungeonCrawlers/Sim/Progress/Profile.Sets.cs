using System;
using System.Collections.Generic;
using System.Linq;

namespace DungeonCrawlers.Sim
{
    // The items made for one class: which pieces a hero has, how missing ones are made, and which outfit is best.
    public sealed partial class Profile
    {
        /// <summary>What the blacksmith needs for a missing piece. Every set piece that is disenchanted leaves one.</summary>
        public const int ShardsForPiece = 3;

        public int RelicShards => Data.RelicShards;

        public static int PiecesWorn(HeroProgress hero) => PiecesIn(hero, WornItems(hero));

        /// <returns>Null for a hero who misses a piece.</returns>
        private static ItemSet FullSetOf(HeroProgress hero) => PiecesWorn(hero) >= ItemSet.FullCount ? ItemSet.For(hero.Type) : null;

        private static int PiecesIn(HeroProgress hero, IEnumerable<Item> items) => items.Count(i => i?.ItemSet == ItemSet.For(hero.Type));

        /// <summary>The best piece of the hero's set that they wear or could put on.</summary>
        /// <returns>Null when it is missing.</returns>
        public Item PieceFor(HeroProgress hero, ItemSlot slot)
        {
            Item worn = WornBy(hero, slot);
            if (worn?.ItemSet == ItemSet.For(hero.Type)) return worn;
            return Data.Bag.Where(i => i.ItemSet == ItemSet.For(hero.Type) && i.Slot == slot && CanWear(hero, i))
                .OrderByDescending(i => i.WorthFor(hero.Type)).FirstOrDefault();
        }

        /// <summary>One of each is enough, so nobody wastes shards by accident.</summary>
        public bool CanMakePiece(HeroProgress hero, ItemSlot slot) => RelicShards >= ShardsForPiece && PieceFor(hero, slot) == null;

        /// <returns>Null when it is not missing or there are not enough shards.</returns>
        public Item MakePiece(HeroProgress hero, ItemSlot slot)
        {
            if (!CanMakePiece(hero, slot)) return null;
            Data.RelicShards -= ShardsForPiece;
            Item item = ItemRoller.Make(_random, SmithLevel, hero.Type, slot, Rarity.Set);
            Collect(item);
            return item;
        }

        // Outfits. What the pieces of a set do together counts, and so does which hands are free, so one item cannot be judged alone.

        /// <summary>What a hero wears in each place, or null.</summary>
        private Item[] OutfitOf(HeroProgress hero)
        {
            var outfit = new Item[AllSlots.Length];
            foreach (Item item in WornItems(hero)) outfit[(int)item.WornIn] = item;
            return outfit;
        }

        /// <summary>What the hero would wear after putting on an item. Whatever does not go with it comes off.</summary>
        private Item[] With(HeroProgress hero, Item item, ItemSlot place)
        {
            Item[] outfit = OutfitOf(hero);
            outfit[(int)place] = item;
            Item weapon = outfit[(int)ItemSlot.Weapon], other = outfit[(int)ItemSlot.Offhand];
            if (place == ItemSlot.Weapon && (weapon.Kind.IsTwoHanded || !GoTogether(weapon, other))) outfit[(int)ItemSlot.Offhand] = null;
            if (place != ItemSlot.Offhand || weapon != null && !weapon.Kind.IsTwoHanded && GoTogether(weapon, other)) return outfit;
            outfit[(int)ItemSlot.Weapon] = Data.Bag
                .Where(i => i != item && CanWear(hero, i) && i.Slot == ItemSlot.Weapon && !i.Kind.IsTwoHanded && GoTogether(i, item))
                .OrderByDescending(i => i.WorthFor(hero.Type)).FirstOrDefault();
            return outfit;
        }

        /// <summary>Nobody holds the same legendary weapon in both hands.</summary>
        private static bool GoTogether(Item weapon, Item other) => other == null || weapon.LegendaryPower == null || weapon.Power != other.Power;

        private static float WorthOf(HeroProgress hero, Item[] outfit)
        {
            float worth = ItemSet.WorthOf(PiecesIn(hero, outfit));
            for (int i = 0; i < outfit.Length; i++) worth += outfit[i]?.WorthFor(hero.Type, (ItemSlot)i) ?? 0f;
            return worth;
        }

        /// <returns>What the hero should put on from the bag. Nothing when they wear their best already.</returns>
        private IReadOnlyList<(ItemSlot Place, Item Item)> BestOutfitFor(HeroProgress hero)
        {
            Item[] choices = Data.Bag.Where(i => CanWear(hero, i)).ToArray();
            if (choices.Length == 0) return Array.Empty<(ItemSlot, Item)>();
            Item[] worn = OutfitOf(hero), best = worn.ToArray();
            foreach (ItemSlot place in new[] { ItemSlot.Gloves, ItemSlot.Boots, ItemSlot.Belt, ItemSlot.Back, ItemSlot.Neck })
                best[(int)place] = BestIn(hero, place, worn, choices);
            ChooseHands(hero, worn, choices, best);
            ChooseCharms(hero, worn, choices, best);
            ChooseSuit(hero, worn, choices, best);
            return AllSlots.Where(s => best[(int)s] != null && best[(int)s] != worn[(int)s]).Select(s => (s, best[(int)s])).ToArray();
        }

        /// <summary>One big weapon, or the best pair of smaller things.</summary>
        private static void ChooseHands(HeroProgress hero, Item[] worn, Item[] choices, Item[] best)
        {
            Item weapon = worn[(int)ItemSlot.Weapon], other = worn[(int)ItemSlot.Offhand];
            float Worth(Item one, Item two) => (one?.WorthFor(hero.Type) ?? 0f) + (two?.WorthFor(hero.Type, ItemSlot.Offhand) ?? 0f);
            float most = Worth(weapon, other) + 0.001f;
            Item[] others = choices.Append(weapon).Append(other).Where(i => i != null && i.Kind.Fits(ItemSlot.Offhand, hero.Type))
                .OrderByDescending(i => i.WorthFor(hero.Type, ItemSlot.Offhand)).ToArray();
            foreach (Item one in choices.Append(weapon).Append(other))
            {
                if (one == null || one.Slot != ItemSlot.Weapon) continue;
                Item two = one.Kind.IsTwoHanded ? null : others.FirstOrDefault(i => i != one && GoTogether(one, i));
                float worth = Worth(one, two);
                if (worth <= most) continue;
                most = worth;
                best[(int)ItemSlot.Weapon] = one;
                best[(int)ItemSlot.Offhand] = two;
            }
        }

        private static void ChooseCharms(HeroProgress hero, Item[] worn, Item[] choices, Item[] best)
        {
            int first = (int)ItemSlot.Charm;
            foreach (Item item in choices.Where(i => i.Slot == ItemSlot.Charm).OrderByDescending(i => i.WorthFor(hero.Type)).Take(2))
            {
                // It takes the place of the worse one, if that is worse than itself.
                int worse = first + ((best[first]?.WorthFor(hero.Type) ?? 0f) <= (best[first + 1]?.WorthFor(hero.Type) ?? 0f) ? 0 : 1);
                if (item.WorthFor(hero.Type) > (best[worse]?.WorthFor(hero.Type) ?? 0f) + 0.001f) best[worse] = item;
            }
        }

        /// <summary>In each place either the best set piece or the best of the rest: eight suits in all.</summary>
        private static void ChooseSuit(HeroProgress hero, Item[] worn, Item[] choices, Item[] best)
        {
            float SuitWorth(Item[] outfit) => ItemSet.WorthOf(PiecesIn(hero, outfit)) + ItemSet.Places.Sum(p => outfit[(int)p]?.WorthFor(hero.Type) ?? 0f);
            float most = SuitWorth(worn) + 0.001f;
            for (int plan = 0; plan < 1 << ItemSet.Places.Count; plan++)
            {
                Item[] outfit = new Item[AllSlots.Length];
                for (int i = 0; i < ItemSet.Places.Count; i++)
                {
                    bool ofSet = (plan & 1 << i) != 0;
                    outfit[(int)ItemSet.Places[i]] = BestIn(hero, ItemSet.Places[i], worn, choices, item => item.ItemSet != null == ofSet);
                }

                float worth = SuitWorth(outfit);
                if (worth <= most) continue;
                most = worth;
                foreach (ItemSlot place in ItemSet.Places) best[(int)place] = outfit[(int)place];
            }
        }

        private static Item BestIn(HeroProgress hero, ItemSlot place, Item[] worn, Item[] choices, Func<Item, bool> suits = null)
        {
            Item best = null;
            float most = 0f;
            // What the hero wears comes first, so it stays when nothing is better.
            foreach (Item item in choices.Prepend(worn[(int)place]))
            {
                if (item == null || item.Slot != place || suits != null && !suits(item)) continue;
                float worth = item.WorthFor(hero.Type);
                if (best != null && worth <= most) continue;
                best = item;
                most = worth;
            }

            return best;
        }
    }
}

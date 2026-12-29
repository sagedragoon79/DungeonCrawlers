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

        // Outfits. What the pieces of a set do together counts, so one item cannot be judged alone.

        /// <summary>What a hero wears in each place, or null.</summary>
        private Item[] OutfitOf(HeroProgress hero) => AllSlots.Select(s => WornBy(hero, s)).ToArray();

        private static float WorthOf(HeroProgress hero, Item[] outfit) =>
            outfit.Sum(i => i?.WorthFor(hero.Type) ?? 0f) + ItemSet.WorthOf(PiecesIn(hero, outfit));

        /// <returns>What the hero should put on from the bag. Nothing when they wear their best already.</returns>
        private IReadOnlyList<Item> BestOutfitFor(HeroProgress hero)
        {
            Item[] worn = OutfitOf(hero), best = worn;
            Item[] choices = Data.Bag.Where(i => CanWear(hero, i)).ToArray();
            if (choices.Length == 0) return choices;
            float worth = WorthOf(hero, worn);
            // In each place either the best set piece or the best of the rest: eight outfits in all.
            for (int plan = 0; plan < 1 << AllSlots.Length; plan++)
            {
                Item[] outfit = AllSlots.Select(s => BestIn(hero, s, (plan & 1 << (int)s) != 0, worn, choices)).ToArray();
                float planned = WorthOf(hero, outfit);
                if (planned <= worth + 0.001f) continue;
                worth = planned;
                best = outfit;
            }

            return best.Where((item, slot) => item != null && item != worn[slot]).ToArray();
        }

        private static Item BestIn(HeroProgress hero, ItemSlot slot, bool ofSet, Item[] worn, Item[] choices)
        {
            Item best = null;
            // What the hero wears comes first, so it stays when nothing is better.
            foreach (Item item in choices.Prepend(worn[(int)slot]))
                if (item != null && item.Slot == slot && item.ItemSet != null == ofSet && (best == null || item.WorthFor(hero.Type) > best.WorthFor(hero.Type)))
                    best = item;
            return best;
        }
    }
}

using System;
using System.Collections.Generic;
using System.Linq;

namespace DungeonCrawlers.Sim
{
    // Items that a hero has worn belong to that hero. Taking one apart gives essence, which the blacksmith needs for upgrades.
    public sealed partial class Profile
    {
        /// <summary>A new bonus takes a little less than one rare item of the same level.</summary>
        private const float RerollEssenceCost = 4f;

        /// <summary>A reforge takes as much as two such items of the new level.</summary>
        private const int ReforgeItems = 2;

        /// <summary>Items hold this much more essence for each level.</summary>
        private const float EssenceGrowth = 0.1f;

        // Indexed by rarity.
        private static readonly float[] EssenceInside = { 1f, 2f, 5f, 15f, 15f };

        public int Essence => Data.Essence;

        /// <summary>How much an item leaves behind.</summary>
        public static int EssenceFrom(Item item) => EssenceAt(EssenceInside[(int)item.Quality] * PriceShare(item.Slot), item.Level);

        public static int RerollEssence(Item item) => EssenceAt(RerollEssenceCost * PriceShare(item.Slot), item.Level);

        public int ReforgeEssence(Item item) => ReforgeItems * EssenceAt(EssenceInside[(int)item.Quality] * PriceShare(item.Slot), SmithLevel);

        /// <summary>Destroys an item from the bag for its essence.</summary>
        public bool Disenchant(Item item)
        {
            if (item.IsLocked || item.Kind.IsUnique || !Data.Bag.Remove(item)) return false;
            Data.Essence += EssenceFrom(item);
            if (item.ItemSet != null) Data.RelicShards++;
            return true;
        }

        /// <returns>False when there is nothing to disenchant.</returns>
        public bool DisenchantLeftovers()
        {
            IReadOnlyList<Item> leftovers = Leftovers;
            foreach (Item item in leftovers) Disenchant(item);
            return leftovers.Count > 0;
        }

        /// <summary>Common and magic items that nobody needs turn into essence as soon as a run ends.</summary>
        public bool TidiesUp
        {
            get => Data.TidiesUp;
            set => Data.TidiesUp = value;
        }

        private void TidyUp()
        {
            if (!Data.TidiesUp) return;
            foreach (Item item in Leftovers)
                if (item.Quality <= Rarity.Magic && !item.IsBound) Disenchant(item);
        }

        /// <returns>Null for an item that is still anyone's.</returns>
        public HeroProgress OwnerOf(Item item) => item.IsBound ? Known.FirstOrDefault(h => KeyOf(h) == item.BoundTo) : null;

        private static int EssenceAt(float amount, int level) => Math.Max(1, (int)MathF.Round(amount * (1f + EssenceGrowth * level)));
    }
}

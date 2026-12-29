using System;
using System.Collections.Generic;
using System.Linq;

namespace DungeonCrawlers.Sim
{
    // What heroes wear, the bag the party shares, and what the blacksmith does with items.
    public sealed partial class Profile
    {
        /// <summary>When more comes in, the least valuable items are sold.</summary>
        public const int BagSize = 60;

        private const float MysteryCost = 150f;
        private const float RerollCost = 60f;
        private const float RerollGrowth = 1.4f;
        private const float ReforgeCost = 100f;

        /// <summary>Prices at the blacksmith grow this much faster than the gold of a run.</summary>
        private const float PriceGrowth = 1.6f;

        // Indexed by rarity.
        private static readonly float[] SellPrices = { 8f, 15f, 40f, 120f, 120f };
        private static readonly float[] ReforgeFactors = { 1f, 1.5f, 2.5f, 4f, 4f };

        /// <summary>What the slots were called when gear had ranks instead of random bonuses.</summary>
        private static readonly string[] OldGear = { "weapon", "armour", "charm" };

        private static readonly ItemSlot[] AllSlots = (ItemSlot[])Enum.GetValues(typeof(ItemSlot));

        private int _keptItems;

        /// <summary>What nobody wears, with the latest finds first.</summary>
        public IEnumerable<Item> Bag => Enumerable.Reverse(Data.Bag).Where(i => i.Kind != null);

        /// <returns>Null for an empty slot.</returns>
        public Item WornBy(HeroProgress hero, ItemSlot slot) => WornItems(hero).FirstOrDefault(i => i.Slot == slot);

        /// <summary>Leaves out items this version of the game does not know. They stay in the save.</summary>
        public static IEnumerable<Item> WornItems(HeroProgress hero) => hero.Items.Where(i => i.Kind != null);

        /// <summary>An item that someone else has worn stays theirs.</summary>
        public bool CanWear(HeroProgress hero, Item item) =>
            Data.Bag.Contains(item) && item.Kind != null && item.IsFor(hero.Type) && (!item.IsBound || item.BoundTo == KeyOf(hero));

        /// <summary>
        /// How much better the hero would be with an item than with what they have in its place. Below zero it is worse.
        /// </summary>
        public float GainFrom(HeroProgress hero, Item item)
        {
            Item[] outfit = OutfitOf(hero);
            float before = WorthOf(hero, outfit);
            outfit[(int)item.Slot] = item;
            return WorthOf(hero, outfit) - before;
        }

        /// <summary>Puts on an item from the bag, which binds it to the hero. What the hero wore goes into the bag.</summary>
        public bool Wear(HeroProgress hero, Item item)
        {
            if (!CanWear(hero, item)) return false;
            TakeOff(hero, item.Slot);
            Data.Bag.Remove(item);
            hero.Items.Add(item);
            item.BoundTo = KeyOf(hero);
            item.IsNew = false;
            return true;
        }

        /// <summary>The item goes into the bag, but only the same hero can put it on again.</summary>
        public bool TakeOff(HeroProgress hero, ItemSlot slot)
        {
            Item worn = WornBy(hero, slot);
            if (worn == null) return false;
            hero.Items.Remove(worn);
            worn.BoundTo = KeyOf(hero);
            Data.Bag.Add(worn);
            return true;
        }

        /// <summary>True when something in the bag is better than what the hero wears.</summary>
        public bool HasUpgrade(HeroProgress hero) => HasUpgrade(hero, null);

        /// <param name="slot">Null for all of them.</param>
        public bool HasUpgrade(HeroProgress hero, ItemSlot? slot) =>
            BestOutfitFor(hero).Any(i => slot == null || i.Slot == slot);

        /// <summary>Gives everyone in the party the best the bag has for them. The biggest improvement goes first.</summary>
        /// <returns>How many items changed hands.</returns>
        public int WearBest()
        {
            int changes = 0;
            while (true)
            {
                (HeroProgress Hero, Item Item, float Gain) best = (null, null, 0f);
                foreach (HeroProgress hero in Party)
                foreach (Item item in BestOutfitFor(hero))
                {
                    // The first piece of a set can be worse than what it replaces, so only the outfit has to be better.
                    float gain = MathF.Max(0.01f, GainFrom(hero, item));
                    if (gain > best.Gain) best = (hero, item, gain);
                }

                // Everyone works towards their best outfit, so nothing is bound only to be replaced.
                if (!Wear(best.Hero, best.Item)) return changes;
                changes++;
            }
        }

        // Selling

        public static int SellPrice(Item item) => Math.Max(5, Prices.RoundDown(SellPrices[(int)item.Quality] * Depths.GoldAt(item.Level)));

        public bool Sell(Item item)
        {
            if (!Data.Bag.Remove(item)) return false;
            Data.Gold += SellPrice(item);
            return true;
        }

        /// <summary>
        /// What nobody in the party, nor the hero it belongs to, would be better off with. Legendary items and set
        /// pieces are left for the player to decide.
        /// </summary>
        public IReadOnlyList<Item> Leftovers =>
            Bag.Where(i => i.Quality < Rarity.Legendary && !(i.IsBound ? Known : Party).Any(h => CanWear(h, i) && GainFrom(h, i) > 0f)).ToArray();

        /// <returns>False when there is nothing to sell.</returns>
        public bool SellLeftovers()
        {
            IReadOnlyList<Item> leftovers = Leftovers;
            foreach (Item item in leftovers) Sell(item);
            return leftovers.Count > 0;
        }

        // The blacksmith

        private static float PriceAt(int level) => MathF.Pow(Depths.GoldAt(level), PriceGrowth);

        /// <summary>The level of items the blacksmith makes.</summary>
        public int SmithLevel => Math.Min(Data.DeepestDepth, Item.MaxLevel);

        public int MysteryPrice => Prices.RoundDown(MysteryCost * PriceAt(SmithLevel));

        /// <summary>Buys an item that the hero can wear. It is at least magic, and nobody knows more before paying.</summary>
        /// <returns>Null when there is not enough gold.</returns>
        public Item BuyMystery(HeroProgress hero, ItemSlot slot)
        {
            if (Gold < MysteryPrice) return null;
            Data.Gold -= MysteryPrice;
            Item item = ItemRoller.Make(_random, SmithLevel, hero.Type, slot, ItemRoller.RollRarity(_random, Rarity.Magic, 1f));
            Collect(item);
            return item;
        }

        public static int RerollPrice(Item item) =>
            (int)MathF.Min(1e9f, Prices.RoundDown(RerollCost * PriceAt(item.Level) * MathF.Pow(RerollGrowth, Math.Min(item.Rerolls, 30))));

        public bool CanReroll(Item item, int affix) =>
            affix >= 0 && affix < item.Affixes.Count && Gold >= RerollPrice(item) && Data.Essence >= RerollEssence(item);

        /// <summary>Swaps one bonus of an item for another random one.</summary>
        /// <param name="affix">Index in <see cref="Item.Affixes"/>.</param>
        /// <param name="hero">Someone who should have a use for it.</param>
        public bool Reroll(Item item, int affix, HeroProgress hero)
        {
            if (!CanReroll(item, affix)) return false;
            Data.Gold -= RerollPrice(item);
            Data.Essence -= RerollEssence(item);
            item.Rerolls++;
            // Rolled while the old one is still there, so it is always a different one.
            item.Affixes[affix] = ItemRoller.RollAffix(_random, item, hero.Type);
            return true;
        }

        public int ReforgePrice(Item item) => Prices.RoundDown(ReforgeCost * ReforgeFactors[(int)item.Quality] * PriceAt(SmithLevel));

        public bool CanReforge(Item item) => item.Level < SmithLevel && Gold >= ReforgePrice(item) && Data.Essence >= ReforgeEssence(item);

        /// <summary>Raises an item to the level of the deepest dungeon that is open.</summary>
        public bool Reforge(Item item)
        {
            if (!CanReforge(item)) return false;
            Data.Gold -= ReforgePrice(item);
            Data.Essence -= ReforgeEssence(item);
            item.RaiseTo(SmithLevel);
            return true;
        }

        // Between runs and saves

        private void Collect(Item item)
        {
            Data.Bag.Add(item);
            while (Data.Bag.Count > BagSize)
                Sell(Data.Bag.OrderBy(i => i.Quality).ThenBy(i => i.Level).First());
        }

        private void KeepItems(CombatSim run)
        {
            for (; _keptItems < run.FoundItems.Count; _keptItems++) Collect(run.FoundItems[_keptItems]);
        }

        /// <summary>The bonuses of all items together. Those of the same kind are added up first.</summary>
        private static void WearItems(HeroStats stats, HeroProgress hero)
        {
            foreach (var bonus in WornItems(hero).SelectMany(i => i.Bonuses).GroupBy(b => b.Affix))
                bonus.Key.ApplyTo(stats, bonus.Sum(b => b.Value));
            ItemSet set = ItemSet.For(hero.Type);
            if (PiecesWorn(hero) >= ItemSet.SmallCount) set.ApplySmallTo(stats);
        }

        private float LuckOfParty => 1f + Party.SelectMany(WornItems).SelectMany(i => i.KnownAffixes)
            .Where(a => a.Affix == Affix.Luck).Sum(a => a.Value) / 100f;

        /// <summary>
        /// Turns gear from before there were random items into items that are at least as good. The old ranks stay in the
        /// save, so an older version of the game can still read it.
        /// </summary>
        private static void TradeOldGear(HeroProgress hero)
        {
            if (hero.HasTradedGear) return;
            hero.HasTradedGear = true;
            foreach (ItemSlot slot in AllSlots)
            {
                int rank = RankOf(hero.Gear, OldGear[(int)slot]);
                if (rank > 0 && WornItems(hero).All(i => i.Slot != slot)) hero.Items.Add(HeirloomFor(hero, slot, rank));
            }
        }

        private static Item HeirloomFor(HeroProgress hero, ItemSlot slot, int rank)
        {
            int main = rank * (slot == ItemSlot.Charm ? 5 : 8), level = 1;
            while (level < Item.MaxLevel && Item.MainAt(slot, level) < main) level++;
            // The same every time, in case the save is never written.
            var random = new SimRandom((int)hero.Type * 97 + hero.Number * 13 + (int)slot);
            Item item = ItemRoller.Make(random, level, hero.Type, slot, rank < 15 ? Rarity.Magic : Rarity.Rare);
            item.Main = Math.Max(item.Main, main);
            // A weapon used to hold a second rune at +4 and a third at +8.
            if (slot == ItemSlot.Weapon) item.Sockets = Math.Max(item.Sockets, rank >= 8 ? 3 : rank >= 4 ? 2 : 1);
            item.Name = $"{NameOf(hero)}'s {item.Kind.Name}";
            item.IsNew = false;
            return item;
        }
    }
}

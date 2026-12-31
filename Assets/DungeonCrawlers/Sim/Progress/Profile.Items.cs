using System;
using System.Collections.Generic;
using System.Linq;

namespace DungeonCrawlers.Sim
{
    // What heroes wear, the bag the party shares, and what the blacksmith does with items.
    public sealed partial class Profile
    {
        /// <summary>When more comes in, the least valuable items are sold. What belongs to a hero already doesn't count.</summary>
        public const int BagSize = 120;

        private const float MysteryCost = 150f;
        private const float RerollCost = 60f;
        private const float RerollGrowth = 1.4f;
        private const float ReforgeCost = 100f;

        /// <summary>Prices at the blacksmith grow this much faster than the gold of a run.</summary>
        private const float PriceGrowth = 1.6f;

        /// <summary>What anything but a weapon or a chest costs at the blacksmith, and what it sells for, compared with those.</summary>
        private const float SmallPrice = 0.4f;
        private const float SmallSale = 0.6f;

        /// <summary>What a hero wears is old once the party is this many levels deeper.</summary>
        private const int OldAfter = 4;

        // Indexed by rarity.
        private static readonly float[] SellPrices = { 8f, 15f, 40f, 120f, 120f };
        private static readonly float[] ReforgeFactors = { 1f, 1.5f, 2.5f, 4f, 4f };

        private static readonly ItemSlot[] AllSlots = (ItemSlot[])Enum.GetValues(typeof(ItemSlot));

        private int _keptItems;

        /// <summary>What nobody wears, with the latest finds first. Includes what is bound to a hero.</summary>
        public IEnumerable<Item> Bag => Enumerable.Reverse(Data.Bag).Where(i => i.Kind != null);

        /// <summary>How many items take up room in the bag.</summary>
        public int BagCount => Data.Bag.Count(i => !i.IsBound);

        /// <returns>Null for an empty place.</returns>
        public Item WornBy(HeroProgress hero, ItemSlot place) => WornItems(hero).FirstOrDefault(i => i.WornIn == place);

        /// <summary>Leaves out items this version of the game does not know. They stay in the save.</summary>
        public static IEnumerable<Item> WornItems(HeroProgress hero) => hero.Items.Where(i => i.Kind != null);

        /// <summary>An item that someone else has worn stays theirs.</summary>
        public bool CanWear(HeroProgress hero, Item item) =>
            Data.Bag.Contains(item) && item.Kind != null && item.IsFor(hero.Type) && (!item.IsBound || item.BoundTo == KeyOf(hero));

        /// <summary>What a hero could wear in one place, the best first.</summary>
        public Item[] ChoicesFor(HeroProgress hero, ItemSlot place)
        {
            PartyGear others = OthersOf(hero);
            return Bag.Where(i => i.Kind.Fits(place, hero.Type) && CanWear(hero, i)).OrderByDescending(i => WorthOf(hero, i, place, others)).ToArray();
        }

        /// <summary>
        /// How much better the hero would be with an item than with what they have in its place. Below zero it is worse.
        /// What only counts once in a party and is there already is worth nothing.
        /// </summary>
        public float GainFrom(HeroProgress hero, Item item, ItemSlot? place = null) =>
            WorthOf(hero, With(hero, item, place ?? BestPlaceFor(hero, item))) - WorthOf(hero, OutfitOf(hero));

        /// <summary>Where an item helps a hero most. Rings, charms and one-handed weapons can have two places.</summary>
        public ItemSlot BestPlaceFor(HeroProgress hero, Item item) =>
            AllSlots.Where(p => item.Kind.Fits(p, hero.Type)).OrderByDescending(p => WorthOf(hero, With(hero, item, p))).First();

        /// <summary>Puts on an item from the bag where it helps most.</summary>
        public bool Wear(HeroProgress hero, Item item) => CanWear(hero, item) && Wear(hero, item, BestPlaceFor(hero, item));

        /// <summary>
        /// Puts on an item from the bag, which binds it to the hero. What it replaces goes into the bag. That can be two things
        /// for a two-handed weapon, and an offhand brings the best one-handed weapon along if there is none yet.
        /// </summary>
        public bool Wear(HeroProgress hero, Item item, ItemSlot place)
        {
            if (!CanWear(hero, item) || !item.Kind.Fits(place, hero.Type)) return false;
            Item[] outfit = With(hero, item, place);
            foreach (ItemSlot slot in AllSlots)
                if (WornBy(hero, slot) != outfit[(int)slot]) TakeOff(hero, slot);
            foreach (ItemSlot slot in AllSlots)
            {
                Item wanted = outfit[(int)slot];
                if (wanted != null && !hero.Items.Contains(wanted)) PutOn(hero, wanted, slot);
            }

            return true;
        }

        /// <summary>The item goes into the bag, but only the same hero can put it on again.</summary>
        public bool TakeOff(HeroProgress hero, ItemSlot place)
        {
            Item worn = WornBy(hero, place);
            if (worn == null) return false;
            hero.Items.Remove(worn);
            worn.Place = "";
            worn.BoundTo = KeyOf(hero);
            Data.Bag.Add(worn);
            return true;
        }

        /// <summary>True when something in the bag is better than what the hero wears.</summary>
        public bool HasUpgrade(HeroProgress hero) => BestOutfitFor(hero).Count > 0;

        /// <summary>Where the bag has something better for a hero.</summary>
        public IReadOnlyList<ItemSlot> UpgradesFor(HeroProgress hero) => BestOutfitFor(hero).Select(c => c.Place).ToArray();

        /// <summary>Gives everyone in the party the best the bag has for them. The biggest improvement goes first.</summary>
        /// <returns>How many items changed hands.</returns>
        public int WearBest() => WearBest(Party);

        /// <summary>Gives one hero the best the bag has for them, whether they are in the party or not.</summary>
        public int WearBest(HeroProgress hero) => WearBest(new[] { hero });

        private int WearBest(IReadOnlyList<HeroProgress> heroes)
        {
            int changes = 0;
            // Nobody puts on the same thing twice, so two heroes can never take turns forever.
            var tried = new HashSet<Item>();
            // Everyone works towards their best outfit, so nothing is bound only to be replaced.
            var plans = heroes.ToDictionary(h => h, BestOutfitFor);
            while (true)
            {
                (HeroProgress Hero, ItemSlot Place, Item Item, float Gain) best = (null, default, null, 0f);
                foreach (HeroProgress hero in heroes)
                {
                    PartyGear others = OthersOf(hero);
                    foreach ((ItemSlot place, Item item) in plans[hero])
                    {
                        // The first piece of a set can be worse than what it replaces, so only the outfit has to be better.
                        float gain = MathF.Max(0.01f, WorthOf(hero, item, place, others) - WorthOf(hero, WornBy(hero, place), place, others));
                        if (gain > best.Gain && !tried.Contains(item)) best = (hero, place, item, gain);
                    }
                }

                Item before = best.Item == null ? null : WornBy(best.Hero, best.Place);
                if (best.Item == null || !Wear(best.Hero, best.Item, best.Place)) return changes;
                changes++;
                tried.Add(best.Item);
                bool concernsAll = PartyGear.Concerns(best.Item) || PartyGear.Concerns(before);
                foreach (HeroProgress hero in heroes)
                    if (concernsAll || hero == best.Hero || plans[hero].Any(c => c.Item.IsBound)) plans[hero] = BestOutfitFor(hero);
            }
        }

        // Selling

        private static bool IsBig(ItemSlot slot) => slot == ItemSlot.Weapon || slot == ItemSlot.Chest;

        public static int SellPrice(Item item) =>
            Math.Max(5, Prices.RoundDown(SellPrices[(int)item.Quality] * (IsBig(item.Slot) ? 1f : SmallSale) * Depths.GoldAt(item.Level)));

        public bool Sell(Item item)
        {
            if (item.IsLocked || !Data.Bag.Remove(item)) return false;
            Data.Gold += SellPrice(item);
            return true;
        }

        /// <summary>
        /// What no hero would put on, neither those in the party nor those at home. Legendary items and set pieces are left for
        /// the player to decide, and so is what is unique, locked or part of an outfit. The party can change, so what is only of no
        /// use because someone else has the same bonus is kept as well, and so is what only a locked place keeps out.
        /// </summary>
        public IReadOnlyList<Item> Leftovers
        {
            get
            {
                var wanted = new HashSet<Item>(Known.SelectMany(h => BestOutfitFor(h).Concat(BestOutfitFor(h, null, false))).Select(c => c.Item));
                HashSet<int> kept = InOutfits;
                return Bag.Where(i => i.Quality < Rarity.Legendary && !i.IsLocked && !i.Kind.IsUnique && !kept.Contains(i.Serial) && !wanted.Contains(i)).ToArray();
            }
        }

        /// <returns>False when there is nothing to sell.</returns>
        public bool SellLeftovers()
        {
            IReadOnlyList<Item> leftovers = Leftovers;
            foreach (Item item in leftovers) Sell(item);
            return leftovers.Count > 0;
        }

        // The blacksmith

        private static float PriceAt(int level) => MathF.Pow(Depths.GoldAt(level), PriceGrowth);

        private static float PriceShare(ItemSlot slot) => IsBig(slot) ? 1f : SmallPrice;

        /// <summary>The level of items the blacksmith makes.</summary>
        public int SmithLevel => Math.Min(Data.DeepestDepth, Item.MaxLevel);

        public int MysteryPrice(ItemSlot place) => Prices.RoundDown(MysteryCost * PriceShare(place) * PriceAt(SmithLevel));

        /// <summary>The blacksmith only makes what the party could have found by now.</summary>
        public bool CanBuyMystery(ItemSlot place) => ItemBase.FirstDepth(place) <= SmithLevel && Gold >= MysteryPrice(place);

        /// <summary>Buys an item that the hero can wear. It is at least magic, and nobody knows more before paying.</summary>
        /// <returns>Null when that is not possible.</returns>
        public Item BuyMystery(HeroProgress hero, ItemSlot place)
        {
            if (!CanBuyMystery(place)) return null;
            Data.Gold -= MysteryPrice(place);
            Item item = ItemRoller.Make(_random, SmithLevel, hero.Type, place, ItemRoller.RollRarity(_random, Rarity.Magic, 1f));
            Collect(item);
            return item;
        }

        public static int RerollPrice(Item item) => (int)MathF.Min(1e9f, Prices.RoundDown(
            RerollCost * PriceShare(item.Slot) * PriceAt(item.Level) * MathF.Pow(RerollGrowth, Math.Min(item.Rerolls, 30))));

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
            // Rolled while the old one is still there, so it is a different one wherever that is possible.
            item.Affixes[affix] = ItemRoller.RollAffix(_random, item, hero.Type, affix);
            return true;
        }

        public int ReforgePrice(Item item) =>
            Prices.RoundDown(ReforgeCost * ReforgeFactors[(int)item.Quality] * PriceShare(item.Slot) * PriceAt(SmithLevel));

        public bool CanReforge(Item item) => !item.Kind.IsUnique && item.Level < SmithLevel && Gold >= ReforgePrice(item) && Data.Essence >= ReforgeEssence(item);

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
            if (item.Kind.IsUnique && HasUnoLoop) return;
            Data.Bag.Add(item);
            while (BagCount > BagSize)
            {
                Item least = Data.Bag.Where(i => !i.IsBound && !i.IsLocked && i.Kind?.IsUnique != true).OrderBy(i => i.Quality).ThenBy(i => i.Level).FirstOrDefault();
                // Everything is locked.
                if (least == null) return;
                Sell(least);
            }
        }

        private void KeepItems(CombatSim run)
        {
            for (; _keptItems < run.FoundItems.Count; _keptItems++) Collect(run.FoundItems[_keptItems]);
        }

        /// <summary>The bonuses of all items together. Those of the same kind are added up first.</summary>
        private void WearItems(HeroStats stats, HeroProgress hero)
        {
            foreach (var bonus in WornItems(hero).SelectMany(i => i.BonusesIn(i.WornIn)).Concat(CopiesFor(hero)).GroupBy(b => b.Affix))
                bonus.Key.ApplyTo(stats, bonus.Sum(b => b.Value));
            foreach (Item item in WornItems(hero)) stats.ElementDamage[item.ElementKind] += item.ElementDamage / 100f;
            foreach (ItemSet set in SetsOf(hero))
                if (PiecesWorn(hero, set) >= ItemSet.SmallCount) set.ApplySmallTo(stats);
        }

        private float LuckOfParty => 1f + Party.SelectMany(h => WornItems(h).SelectMany(i => i.BonusesIn(i.WornIn)).Concat(CopiesFor(h)))
            .Where(a => a.Affix == Affix.Luck || a.Affix == Affix.AllStats).Sum(a => a.Value) / 100f;

        /// <summary>What the party could use most from a run at a depth.</summary>
        private IEnumerable<GearWish> WishesAt(int depth) => from hero in Party
            from place in AllSlots
            where !(place == ItemSlot.Offhand && WornBy(hero, ItemSlot.Weapon)?.Kind.IsTwoHanded == true)
            let worn = WornBy(hero, place)
            where worn == null || worn.Level <= depth - OldAfter && !worn.Kind.IsUnique
            select new GearWish(hero.Type, place);

        /// <summary>
        /// Items from before there were twelve places for them are gone, along with what came from them. Everyone gets plain
        /// gear instead that fits the deepest dungeon the party has reached.
        /// </summary>
        private void StartOverWithGear()
        {
            Data.HasTwelveSlots = true;
            Data.Bag.Clear();
            Data.Essence = Data.RelicShards = 0;
            foreach (HeroProgress hero in Known)
            {
                hero.Items.Clear();
                if (SmithLevel == 1) continue;
                // The same every time, in case the save is never written.
                var random = new SimRandom((int)hero.Type * 97 + hero.Number * 13);
                foreach (ItemSlot place in ItemRoller.PlacesAt(SmithLevel))
                {
                    if (place == ItemSlot.Offhand && WornBy(hero, ItemSlot.Weapon).Kind.IsTwoHanded) continue;
                    Item item = ItemRoller.Make(random, SmithLevel, hero.Type, place, Rarity.Common);
                    item.Place = place == item.Slot ? "" : place.ToString();
                    item.BoundTo = KeyOf(hero);
                    item.IsNew = false;
                    hero.Items.Add(item);
                }
            }
        }
    }
}

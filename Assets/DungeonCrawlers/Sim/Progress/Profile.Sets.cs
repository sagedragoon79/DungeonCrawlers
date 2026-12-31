using System;
using System.Collections.Generic;
using System.Linq;

namespace DungeonCrawlers.Sim
{
    // Items that belong together: which pieces a hero has, how missing ones are made, and which outfit is best.
    public sealed partial class Profile
    {
        /// <summary>What the blacksmith needs for a missing piece. Every set piece that is disenchanted leaves one.</summary>
        public const int ShardsForPiece = 3;

        public int RelicShards => Data.RelicShards;

        /// <summary>All the sets that do something for a hero now: of their class, of their prestige classes, and of every role.</summary>
        public IReadOnlyList<ItemSet> SetsOf(HeroProgress hero)
        {
            var sets = new List<ItemSet> { ItemSet.For(hero.Type) };
            foreach (PrestigeClass prestige in new[] { PrestigeOf(hero), SecondPrestigeOf(hero) })
                if (prestige != null) sets.Add(ItemSet.For(prestige));
            sets.AddRange(ItemSet.All.Where(s => s.Group == SetGroup.Role));
            return sets;
        }

        public static int PiecesWorn(HeroProgress hero, ItemSet set) => PiecesIn(set, WornItems(hero));

        private static int PiecesIn(ItemSet set, IEnumerable<Item> items) => items.Count(i => i != null && i.Set == set.Id);

        /// <returns>Null for a hero who misses a piece.</returns>
        private ItemSet FullSetOf(HeroProgress hero, bool ofRole) =>
            SetsOf(hero).FirstOrDefault(s => s.Group == SetGroup.Role == ofRole && PiecesWorn(hero, s) >= ItemSet.FullCount);

        /// <summary>The best piece of a set that the hero wears or could put on. The two rings of a role can be any two.</summary>
        /// <returns>Null when it is missing.</returns>
        public Item PieceFor(HeroProgress hero, ItemSet set, ItemSlot place)
        {
            ItemSlot slot = set.PieceKind(place).Slot;
            return WornItems(hero).Where(i => i.Set == set.Id && i.Slot == slot).OrderBy(i => i.WornIn)
                .Concat(Data.Bag.Where(i => i.Set == set.Id && i.Slot == slot && CanWear(hero, i)).OrderByDescending(i => WorthOf(hero, i)))
                .ElementAtOrDefault(place == ItemSlot.SecondCharm ? 1 : 0);
        }

        /// <summary>Puts a piece on without taking off another one of the same set.</summary>
        public bool WearPiece(HeroProgress hero, ItemSet set, ItemSlot place)
        {
            Item piece = PieceFor(hero, set, place);
            if (piece == null) return false;
            if (piece.Slot == ItemSlot.Charm) place = WornBy(hero, ItemSlot.Charm)?.Set == set.Id ? ItemSlot.SecondCharm : ItemSlot.Charm;
            return Wear(hero, piece, place);
        }

        /// <summary>One of each is enough, so nobody wastes shards by accident.</summary>
        public bool CanMakePiece(HeroProgress hero, ItemSet set, ItemSlot place) => RelicShards >= ShardsForPiece && PieceFor(hero, set, place) == null;

        /// <returns>Null when it is not missing or there are not enough shards.</returns>
        public Item MakePiece(HeroProgress hero, ItemSet set, ItemSlot place)
        {
            if (!CanMakePiece(hero, set, place)) return null;
            Data.RelicShards -= ShardsForPiece;
            Item item = ItemRoller.MakePiece(_random, SmithLevel, hero.Type, set, place);
            Collect(item);
            return item;
        }

        // What a hero should be good at

        /// <returns>Null for a bit of everything.</returns>
        public static HeroRole? LeaningOf(HeroProgress hero) => Enum.TryParse(hero.Leaning, out HeroRole role) ? role : (HeroRole?)null;

        /// <summary>Goes through a bit of everything, damage, support and tank.</summary>
        public static void ChangeLeaning(HeroProgress hero) => hero.Leaning = LeaningOf(hero) switch
        {
            null => nameof(HeroRole.Damage),
            HeroRole.Damage => nameof(HeroRole.Support),
            HeroRole.Support => nameof(HeroRole.Tank),
            _ => ""
        };

        /// <summary>What the player has chosen, or what the class and the prestige class are made for.</summary>
        public HeroRole RoleOf(HeroProgress hero)
        {
            if (LeaningOf(hero) is HeroRole chosen) return chosen;
            switch (PrestigeOf(hero)?.Id)
            {
                case "juggernaut":
                case "knight":
                case "shapeshifter": return HeroRole.Tank;
                case "stormcaller":
                case "war-priest":
                case "elementalist": return HeroRole.Damage;
            }

            switch (hero.Type)
            {
                case HeroClass.Paladin: return HeroRole.Tank;
                case HeroClass.Cleric:
                case HeroClass.Druid:
                case HeroClass.Bard:
                case HeroClass.Shaman: return HeroRole.Support;
                default: return HeroRole.Damage;
            }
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
                .OrderByDescending(i => WorthOf(hero, i)).FirstOrDefault();
            return outfit;
        }

        /// <summary>Nobody holds the same legendary weapon in both hands.</summary>
        private static bool GoTogether(Item weapon, Item other) => other == null || weapon.LegendaryPower == null || weapon.Power != other.Power;

        /// <summary>What an item alone is worth to a hero.</summary>
        /// <param name="others">What the rest of the party wears, because some bonuses only count once.</param>
        private static float WorthOf(HeroProgress hero, Item item, ItemSlot? place = null, PartyGear others = null) =>
            item?.WorthFor(hero.Type, place, LeaningOf(hero), others) ?? 0f;

        /// <returns>Null for a hero who stays at home.</returns>
        private PartyGear OthersOf(HeroProgress hero) =>
            Array.IndexOf(Party, hero) < 0 ? null : new PartyGear(Party.Where(h => h != hero).Select(WornItems));

        private float WorthOf(HeroProgress hero, Item[] outfit)
        {
            PartyGear others = OthersOf(hero);
            float worth = SetWorthOf(hero, outfit);
            for (int i = 0; i < outfit.Length; i++) worth += WorthOf(hero, outfit[i], (ItemSlot)i, others);
            return worth;
        }

        private float SetWorthOf(HeroProgress hero, Item[] outfit) =>
            Array.TrueForAll(outfit, i => i?.ItemSet == null) ? 0f : SetsOf(hero).Sum(s => s.WorthOf(PiecesIn(s, outfit), RoleOf(hero)));

        /// <returns>What the hero should put on from the bag. Nothing when they wear their best already.</returns>
        private IReadOnlyList<(ItemSlot Place, Item Item)> BestOutfitFor(HeroProgress hero) => BestOutfitFor(hero, OthersOf(hero));

        private IReadOnlyList<(ItemSlot Place, Item Item)> BestOutfitFor(HeroProgress hero, PartyGear others, bool mindsLocks = true)
        {
            Item[] choices = Data.Bag.Where(i => !i.IsLocked && CanWear(hero, i) && !i.Kind.IsUnique).ToArray();
            if (choices.Length == 0) return Array.Empty<(ItemSlot, Item)>();
            Item[] worn = OutfitOf(hero), best = worn.ToArray();
            foreach (ItemSlot place in new[] { ItemSlot.Gloves, ItemSlot.Boots, ItemSlot.Belt, ItemSlot.Back })
                best[(int)place] = BestIn(hero, others, mindsLocks, place, worn, choices);
            ChooseHands(hero, mindsLocks, worn, choices, best);
            ItemSet[] sets = SetsOf(hero).Where(s => choices.Any(i => i.Set == s.Id) || worn.Any(i => i?.Set == s.Id)).ToArray();
            ChooseTogether(hero, others, mindsLocks, ItemSet.Suit, sets.Where(s => s.Group != SetGroup.Role), worn, choices, best);
            ChooseTogether(hero, others, mindsLocks, ItemSet.Jewelry, sets.Where(s => s.Group == SetGroup.Role), worn, choices, best);
            return AllSlots.Where(s => best[(int)s] != null && best[(int)s] != worn[(int)s]).Select(s => (s, best[(int)s])).ToArray();
        }

        /// <summary>One big weapon, or the best pair of smaller things.</summary>
        private static void ChooseHands(HeroProgress hero, bool mindsLocks, Item[] worn, Item[] choices, Item[] best)
        {
            Item weapon = worn[(int)ItemSlot.Weapon], other = worn[(int)ItemSlot.Offhand];
            // They depend on each other, so a lock on one keeps both.
            if (weapon?.IsLocked == true || other?.IsLocked == true) return;
            float Worth(Item one, Item two) => WorthOf(hero, one) + WorthOf(hero, two, ItemSlot.Offhand);
            bool LetsIn(ItemSlot place, Item now, Item item) => !mindsLocks || Profile.LetsIn(hero, place, now, item);
            float most = Worth(weapon, other) + 0.001f;
            Item[] others = choices.Append(weapon).Append(other).Where(i => i != null && i.Kind.Fits(ItemSlot.Offhand, hero.Type) && LetsIn(ItemSlot.Offhand, other, i))
                .OrderByDescending(i => WorthOf(hero, i, ItemSlot.Offhand)).ToArray();
            foreach (Item one in choices.Append(weapon).Append(other))
            {
                if (one == null || one.Slot != ItemSlot.Weapon || !LetsIn(ItemSlot.Weapon, weapon, one)) continue;
                Item two = one.Kind.IsTwoHanded ? null : others.FirstOrDefault(i => i != one && GoTogether(one, i));
                if (!LetsIn(ItemSlot.Offhand, other, two)) continue;
                float worth = Worth(one, two);
                if (worth <= most) continue;
                most = worth;
                best[(int)ItemSlot.Weapon] = one;
                best[(int)ItemSlot.Offhand] = two;
            }
        }

        /// <summary>Tries every way to mix pieces of a set with the best of everything else, in the three places a set is for.</summary>
        private void ChooseTogether(HeroProgress hero, PartyGear others, bool mindsLocks, IReadOnlyList<ItemSlot> places, IEnumerable<ItemSet> sets,
            Item[] worn, Item[] choices, Item[] best)
        {
            float Worth(Item[] outfit) => SetWorthOf(hero, outfit) + places.Sum(p => WorthOf(hero, outfit[(int)p], p, others));
            var now = new Item[AllSlots.Length];
            foreach (ItemSlot place in places) now[(int)place] = worn[(int)place];
            float most = Worth(now) + 0.001f;
            // The worse one of two rings is replaced first.
            int[] order = Enumerable.Range(0, places.Count).OrderBy(i => WorthOf(hero, worn[(int)places[i]], null, others)).ToArray();
            foreach (ItemSet set in sets.Prepend(null))
            for (int plan = 0; plan < (set == null ? 1 : 1 << places.Count); plan++)
            {
                var outfit = new Item[AllSlots.Length];
                foreach (int i in order)
                {
                    bool ofSet = (plan & 1 << i) != 0;
                    outfit[(int)places[i]] = BestIn(hero, others, mindsLocks, places[i], worn, choices, outfit, item => set == null || item.Set == set.Id == ofSet);
                }

                float worth = Worth(outfit);
                if (worth <= most) continue;
                most = worth;
                foreach (ItemSlot place in places) best[(int)place] = outfit[(int)place];
            }
        }

        /// <param name="taken">What has been chosen for other places.</param>
        private static Item BestIn(HeroProgress hero, PartyGear others, bool mindsLocks, ItemSlot place, Item[] worn, Item[] choices, Item[] taken = null,
            Func<Item, bool> suits = null)
        {
            Item now = worn[(int)place], best = null;
            // Whoever wears the Uno Loop had a reason to put it on.
            if (now != null && (now.IsLocked || now.Kind.IsUnique)) return now;
            if (mindsLocks && IsSlotLocked(hero, place)) suits = item => LetsIn(hero, place, now, item);
            float most = 0f;
            // What the hero wears comes first, so it stays when nothing is better. A ring stays on its own finger.
            foreach (Item item in choices.Prepend(now))
            {
                if (item == null || !item.Kind.Fits(place, hero.Type) || taken != null && taken.Contains(item) || suits != null && !suits(item)) continue;
                float worth = WorthOf(hero, item, null, others);
                if (best != null && worth <= most) continue;
                best = item;
                most = worth;
            }

            return best;
        }
    }
}

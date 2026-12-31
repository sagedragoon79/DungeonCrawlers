using System.Collections.Generic;
using System.Linq;
using DungeonCrawlers.Sim;
using NUnit.Framework;

namespace DungeonCrawlers.Tests
{
    /// <summary>Bonuses that count only once in a party, and what that means for picking gear.</summary>
    public sealed class PartyGearTests
    {
        private static readonly Affix[] NeckBonuses = { Affix.PartyGuard, Affix.PartyPower, Affix.PartyRenewal, Affix.PartyRecharge };
        private static readonly string[] Necks = { "amulet", "torc", "locket", "pendant" };

        private int _serial;

        /// <summary>A neck with nothing but one of the four party bonuses.</summary>
        private Item Neck(int bonus, int value) => new Item
        {
            Base = Necks[bonus], Name = Necks[bonus], Rarity = nameof(Rarity.Common), Level = 5, Own = NeckBonuses[bonus].Id, Implicit = value,
            Serial = 9000 + _serial++
        };

        private static Item Legend(HeroClass wearer, ItemSlot place, PowerKind power, ulong seed = 1)
        {
            for (ulong i = seed; ; i++)
            {
                Item item = ItemRoller.Make(new SimRandom((int)i), 5, wearer, place, Rarity.Legendary);
                if (item.LegendaryPower.Kind == power) return item;
            }
        }

        private static Affix NeckOf(Profile profile, HeroProgress hero) => profile.WornBy(hero, ItemSlot.Neck).OwnAffix;

        [Test]
        public void EveryoneGetsAnotherPartyBonus()
        {
            var profile = new Profile();
            for (int hero = 0; hero < 4; hero++)
            for (int bonus = 0; bonus < 4; bonus++)
                // The guard is the best of all for each hero alone.
                profile.Data.Bag.Add(Neck(bonus, bonus == 0 ? 10 : 4));
            Assert.That(profile.WearBest(), Is.EqualTo(4), "nothing is bound only to be replaced");
            Assert.That(profile.Party.Select(h => NeckOf(profile, h)), Is.EquivalentTo(NeckBonuses));
            Assert.That(profile.Party.Any(profile.HasUpgrade), Is.False);
            Assert.That(profile.WearBest(), Is.Zero);
        }

        [Test]
        public void APartyThatAllWearsTheSameIsSortedOut()
        {
            var profile = new Profile();
            foreach (HeroProgress hero in profile.Party)
            {
                Item neck = Neck(0, 10);
                profile.Data.Bag.Add(neck);
                Assert.That(profile.Wear(hero, neck));
            }

            Assert.That(profile.Party.Any(profile.HasUpgrade), Is.False);
            for (int bonus = 1; bonus < 4; bonus++) profile.Data.Bag.Add(Neck(bonus, 3));
            Assert.That(profile.Party.All(profile.HasUpgrade));
            Assert.That(profile.WearBest(), Is.EqualTo(3), "one of them keeps the old bonus");
            Assert.That(profile.Party.Select(h => NeckOf(profile, h)), Is.EquivalentTo(NeckBonuses));
        }

        [Test]
        public void DressingOneHeroLooksAtWhatTheOthersWear()
        {
            var profile = new Profile();
            Item theirs = Neck(0, 8), same = Neck(0, 8), stronger = Neck(0, 10), other = Neck(1, 4);
            profile.Data.Bag.AddRange(new[] { theirs, same, stronger, other });
            HeroProgress first = profile.Party[0], second = profile.Party[1];
            Assert.That(profile.GainFrom(second, same, ItemSlot.Neck), Is.GreaterThan(0f));
            Assert.That(profile.Wear(first, theirs));
            Assert.That(profile.GainFrom(second, same, ItemSlot.Neck), Is.Zero.Within(0.001f));
            Assert.That(profile.GainFrom(second, stronger, ItemSlot.Neck), Is.GreaterThan(0f), "the difference still helps");
            Assert.That(profile.ChoicesFor(second, ItemSlot.Neck), Is.EqualTo(new[] { other, stronger, same }));
            Assert.That(profile.WearBest(second), Is.EqualTo(1));
            Assert.That(profile.WornBy(second, ItemSlot.Neck), Is.SameAs(other));
        }

        [Test]
        public void AHeroAtHomeIsJudgedAlone()
        {
            var profile = new Profile();
            profile.Data.Heroes.Add(new HeroProgress { Class = "Ranger", Number = 2, Race = "elf" });
            profile = new Profile(profile.Data);
            HeroProgress home = profile.Roster.First(h => !profile.Party.Contains(h));
            Item worn = Neck(0, 8), spare = Neck(0, 8);
            profile.Data.Bag.AddRange(new[] { worn, spare });
            Assert.That(profile.Wear(profile.Party[0], worn));
            Assert.That(profile.GainFrom(home, spare, ItemSlot.Neck), Is.GreaterThan(0f));
        }

        [Test]
        public void ItemsThatOnlyTheseCompanionsMakeUselessAreNotSold()
        {
            var profile = new Profile();
            Item worn = Neck(0, 8), spare = Neck(0, 7);
            profile.Data.Bag.AddRange(new[] { worn, spare });
            Assert.That(profile.Wear(profile.Party[0], worn));
            Assert.That(profile.Party.Any(profile.HasUpgrade), Is.False);
            Assert.That(profile.Leftovers, Is.Empty);
        }

        [Test]
        public void ASecondMartyrIsNoUse()
        {
            var profile = new Profile();
            HeroProgress first = profile.Party[0], second = profile.Party[1];
            Item one = Legend(first.Type, ItemSlot.Chest, PowerKind.MartyrsVow), two = Legend(second.Type, ItemSlot.Chest, PowerKind.MartyrsVow, 500);
            profile.Data.Bag.AddRange(new[] { one, two });
            float alone = profile.GainFrom(second, two, ItemSlot.Chest);
            Assert.That(profile.Wear(first, one));
            Assert.That(profile.GainFrom(second, two, ItemSlot.Chest), Is.LessThan(alone - 5f));
        }

        [Test]
        public void ItAlwaysComesToAnEnd([Range(1, 8)] int seed)
        {
            var profile = new Profile();
            var random = new SimRandom(seed);
            var places = new[] { ItemSlot.Neck, ItemSlot.Boots, ItemSlot.Chest, ItemSlot.Back, ItemSlot.Charm };
            for (int i = 0; i < 100; i++)
                profile.Data.Bag.Add(ItemRoller.Make(random, 1 + i % 12, profile.Party[i % 4].Type, places[i / 4 % places.Length], (Rarity)(i / 5 % 4)));
            for (int i = 0; i < seed % 4; i++) Profile.ChangeLeaning(profile.Party[i]);
            Assert.That(profile.WearBest(), Is.LessThan(60));
            Assert.That(profile.Party.Any(profile.HasUpgrade), Is.False);
            // At least three of the four bonuses, because a neck can also be worn for what else is on it.
            Assert.That(profile.Party.SelectMany(h => Profile.WornItems(h)).Where(i => i.Slot == ItemSlot.Neck)
                .SelectMany(i => i.BonusesIn(ItemSlot.Neck)).Select(b => b.Affix).Where(NeckBonuses.Contains).Distinct().Count(), Is.GreaterThanOrEqualTo(3));
        }

        /// <summary>The rule for picking gear has to match what happens in a fight.</summary>
        [Test]
        public void WhatCountsOnceIsMarked()
        {
            Assert.That(NeckBonuses.All(a => a.OnlyBestCounts));
            Assert.That(Affix.PartySpeed.OnlyBestCounts && Affix.SureFooting.OnlyBestCounts && Affix.TornMap.OnlyBestCounts);
            Assert.That(new[] { Affix.Power, Affix.Health, Affix.Luck, Affix.TrinketShare, Affix.Protection }.Any(a => a.OnlyBestCounts), Is.False);
        }
    }
}

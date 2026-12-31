using System;
using System.Linq;
using DungeonCrawlers.Sim;
using NUnit.Framework;

namespace DungeonCrawlers.Tests
{
    /// <summary>Places on a hero that are left alone when gear is picked, except for stronger copies.</summary>
    public sealed class SlotLockTests
    {
        private Profile _profile;
        private HeroProgress _hero;

        [SetUp]
        public void SetUp()
        {
            _profile = new Profile();
            _hero = _profile.Party[0];
        }

        private Item Add(Item item)
        {
            _profile.Data.Bag.Add(item);
            return item;
        }

        private Item Piece(ItemSlot place, int level, int seed = 1) =>
            Add(ItemRoller.MakePiece(new SimRandom(seed), level, _hero.Type, ItemSet.For(_hero.Type), place));

        private Item Plain(ItemSlot place, int level, Rarity rarity = Rarity.Rare, int seed = 1) =>
            Add(ItemRoller.Make(new SimRandom(seed), level, _hero.Type, place, rarity));

        private void Wear(params Item[] items)
        {
            foreach (Item item in items) Assert.That(_profile.Wear(_hero, item));
        }

        private Item Worn(ItemSlot place) => _profile.WornBy(_hero, place);

        /// <summary>Picking gear knows what a set is worth, so three pieces rarely come off. Two of them do.</summary>
        [Test]
        public void PiecesOfASetStayTogether([Values] bool isLocked)
        {
            ItemSlot[] places = { ItemSlot.Helm, ItemSlot.Chest };
            Item[] set = places.Select(p => Piece(p, 1)).ToArray();
            Wear(set);
            foreach (ItemSlot place in places)
            {
                if (isLocked) Profile.SwitchSlotLock(_hero, place);
                Plain(place, 14, Rarity.Legendary);
            }

            Assert.That(_profile.HasUpgrade(_hero), Is.Not.EqualTo(isLocked));
            _profile.WearBest(_hero);
            Assert.That(places.Select(Worn).SequenceEqual(set), Is.EqualTo(isLocked));
        }

        [Test]
        public void AStrongerCopyOfASetPieceStillGetsIn()
        {
            Wear(ItemSet.Suit.Select(p => Piece(p, 6)).ToArray());
            foreach (ItemSlot place in ItemSet.Suit) Profile.SwitchSlotLock(_hero, place);
            Item helm = Worn(ItemSlot.Helm), chest = Worn(ItemSlot.Chest);
            Item better = Piece(ItemSlot.Helm, 12);
            Piece(ItemSlot.Chest, 1);
            Plain(ItemSlot.Helm, 14, Rarity.Legendary);
            Assert.That(_profile.UpgradesFor(_hero), Is.EqualTo(new[] { ItemSlot.Helm }));
            Assert.That(_profile.WearBest(_hero), Is.EqualTo(1));
            Assert.That(Worn(ItemSlot.Helm), Is.SameAs(better).And.Not.SameAs(helm));
            Assert.That(Worn(ItemSlot.Chest), Is.SameAs(chest), "a weaker copy is no use");
            Assert.That(Profile.IsSlotLocked(_hero, ItemSlot.Helm), "and it stays locked");
        }

        [Test]
        public void ThePiecesOfARoleSetCanBothBeReplaced()
        {
            Item Ring(ItemSlot place, int level, int seed) => Add(ItemRoller.MakePiece(new SimRandom(seed), level, _hero.Type, ItemSet.For(HeroRole.Tank), place));
            foreach (ItemSlot place in ItemSet.Jewelry) Assert.That(_profile.Wear(_hero, Ring(place, 3, 1 + (int)place), place));
            foreach (ItemSlot place in ItemSet.Jewelry) Profile.SwitchSlotLock(_hero, place);
            Item[] better = ItemSet.Jewelry.Select(p => Ring(p, 13, 20 + (int)p)).ToArray();
            Plain(ItemSlot.Charm, 14, Rarity.Legendary);
            Plain(ItemSlot.Neck, 14, Rarity.Legendary);
            _profile.WearBest(_hero);
            Assert.That(ItemSet.Jewelry.Select(Worn), Is.EquivalentTo(better));
        }

        [Test]
        public void OnlyTheSameLegendaryItemReplacesALegendaryOne()
        {
            Item worn = Plain(ItemSlot.Gloves, 3, Rarity.Legendary);
            Wear(worn);
            Profile.SwitchSlotLock(_hero, ItemSlot.Gloves);
            Item[] others = Enumerable.Range(2, 60).Select(i => Plain(ItemSlot.Gloves, 12, Rarity.Legendary, i)).ToArray();
            Assert.That(others.Any(i => i.Power != worn.Power) && others.Any(i => i.Power == worn.Power && i.Base == worn.Base));
            Assert.That(_profile.WearBest(_hero), Is.EqualTo(1));
            Assert.That(Worn(ItemSlot.Gloves).Power, Is.EqualTo(worn.Power));
            Assert.That(Worn(ItemSlot.Gloves).Level, Is.EqualTo(12));
        }

        [Test]
        public void PlainGearAndEmptyPlacesStayAsTheyAre()
        {
            Item boots = Plain(ItemSlot.Boots, 1, Rarity.Common);
            Wear(boots);
            Profile.SwitchSlotLock(_hero, ItemSlot.Boots);
            Profile.SwitchSlotLock(_hero, ItemSlot.Belt);
            Plain(ItemSlot.Boots, 12);
            Plain(ItemSlot.Belt, 12);
            Plain(ItemSlot.Back, 12);
            Assert.That(_profile.WearBest(_hero), Is.EqualTo(1));
            Assert.That(Worn(ItemSlot.Boots), Is.SameAs(boots));
            Assert.That(Worn(ItemSlot.Belt), Is.Null);
            Profile.SwitchSlotLock(_hero, ItemSlot.Boots);
            Assert.That(_profile.WearBest(_hero), Is.EqualTo(1));
        }

        [Test]
        public void EitherHandCanBeLocked([Values(ItemSlot.Weapon, ItemSlot.Offhand)] ItemSlot locked, [Range(1, 6)] int seed)
        {
            for (int i = 0; i < 12; i++)
            {
                Plain(ItemSlot.Weapon, 2, (Rarity)(i % 3), seed * 100 + i);
                Plain(ItemSlot.Offhand, 2, (Rarity)(i % 3), seed * 200 + i);
            }

            Item one = _profile.Bag.First(i => i.Slot == ItemSlot.Weapon && !i.Kind.IsTwoHanded), two = _profile.Bag.First(i => i.Slot == ItemSlot.Offhand);
            Assert.That(_profile.Wear(_hero, one, ItemSlot.Weapon) && _profile.Wear(_hero, two, ItemSlot.Offhand));
            Profile.SwitchSlotLock(_hero, locked);
            for (int i = 0; i < 30; i++)
            {
                Plain(ItemSlot.Weapon, 12, (Rarity)(i % 4), seed * 300 + i);
                Plain(ItemSlot.Offhand, 12, (Rarity)(i % 4), seed * 400 + i);
            }

            Item[] before = { one, two };
            Assert.That(_profile.WearBest(_hero), Is.GreaterThan(0), "the other hand is free");
            Assert.That(Worn(locked), Is.SameAs(before[locked == ItemSlot.Weapon ? 0 : 1]));
            Assert.That(Worn(locked == ItemSlot.Weapon ? ItemSlot.Offhand : ItemSlot.Weapon).Level, Is.EqualTo(12));
            Assert.That(_profile.HasUpgrade(_hero), Is.False);
        }

        [Test]
        public void WhatALockKeepsOutIsNotSold()
        {
            Wear(Plain(ItemSlot.Boots, 1, Rarity.Common));
            Profile.SwitchSlotLock(_hero, ItemSlot.Boots);
            Item better = Plain(ItemSlot.Boots, 12);
            Assert.That(_profile.Leftovers, Has.No.Member(better));
        }

        [Test]
        public void ThePlayerCanStillChangeIt()
        {
            Wear(Plain(ItemSlot.Boots, 1, Rarity.Common));
            Profile.SwitchSlotLock(_hero, ItemSlot.Boots);
            Item better = Plain(ItemSlot.Boots, 12);
            Wear(better);
            Assert.That(Worn(ItemSlot.Boots), Is.SameAs(better));
            Assert.That(new Profile(_profile.Data).Party.Count(h => Profile.IsSlotLocked(h, ItemSlot.Boots)), Is.EqualTo(1), "locks are saved, one hero at a time");
        }
    }
}

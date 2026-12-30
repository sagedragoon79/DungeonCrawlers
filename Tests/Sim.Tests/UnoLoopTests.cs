using System;
using System.Collections.Generic;
using System.Linq;
using DungeonCrawlers.Sim;
using NUnit.Framework;

namespace DungeonCrawlers.Tests
{
    public class UnoLoopTests
    {
        private static Item Loop(Profile profile, int level = 5) => InBag(profile, ItemRoller.MakeUnoLoop(level));

        private static Item InBag(Profile profile, Item item)
        {
            profile.Data.Bag.Add(item);
            return item;
        }

        private static Item Ring(int recharge, Affix own, int value, params (Affix Affix, int Value)[] bonuses) => new Item
        {
            Base = ItemBase.Ring, Name = "Test Ring", Rarity = nameof(Rarity.Rare), Level = 10, Main = recharge, Own = own.Id, Implicit = value,
            Affixes = bonuses.Select(b => new Rank { Id = b.Affix.Id, Value = b.Value }).ToList()
        };

        private static HeroStats StatsOf(Profile profile, HeroProgress hero) => profile.Prepare(hero, new SimConfig()).Stats;

        [Test]
        public void ItLooksLikeAPlainRing()
        {
            Item loop = ItemRoller.MakeUnoLoop(5);
            Assert.That(loop.Name, Is.EqualTo("Uno Loop"));
            Assert.That(loop.Quality, Is.EqualTo(Rarity.Common));
            Assert.That(loop.RawTexts, Is.EqualTo(new[] { "All stats +1%" }), "nothing gives its secret away");
            Assert.That(loop.LegendaryPower, Is.Null);
        }

        [Test]
        public void AloneItOnlyHelpsALittle()
        {
            var profile = new Profile();
            HeroProgress hero = profile.Party[0];
            HeroStats before = StatsOf(profile, hero);
            Assert.That(profile.Wear(hero, Loop(profile)));
            HeroStats after = StatsOf(profile, hero);
            Assert.That(after.MaxHealth / before.MaxHealth, Is.EqualTo(1.01f).Within(0.002f));
            Assert.That(after.CritChance - before.CritChance, Is.EqualTo(0.01f).Within(0.001f));
            Assert.That(after.Damage / before.Damage, Is.InRange(1.005f, 1.025f));
        }

        [Test]
        public void ItCopiesTheHighestBonusOfEveryOtherRingInTheParty()
        {
            var profile = new Profile();
            HeroProgress wearer = profile.Party[0], friend = profile.Party[1];
            // Critical chance counts in halves of a percent, so the biggest whole number is not the biggest bonus.
            Item own = InBag(profile, Ring(5, Affix.CritChance, 14, (Affix.Health, 10)));
            Item other = InBag(profile, Ring(5, Affix.Haste, 3, (Affix.Health, 20), (Affix.CritChance, 8)));
            profile.Wear(wearer, own, ItemSlot.Charm);
            profile.Wear(friend, other, ItemSlot.Charm);
            HeroStats before = StatsOf(profile, wearer), friendBefore = StatsOf(profile, friend);
            profile.Wear(wearer, Loop(profile), ItemSlot.SecondCharm);
            HeroStats after = StatsOf(profile, wearer);
            Assert.That(after.MaxHealth / before.MaxHealth, Is.EqualTo(1.41f / 1.10f).Within(0.02f), "10% and 20% more health, and its own 1%");
            Assert.That(after.CritChance - before.CritChance, Is.EqualTo(0.01f).Within(0.001f), "not the highest of either");
            Assert.That(StatsOf(profile, friend).MaxHealth, Is.EqualTo(friendBefore.MaxHealth), "only its wearer");

            other.Main = 40;
            Assert.That(StatsOf(profile, wearer).SignatureCooldown, Is.EqualTo(before.SignatureCooldown * 1.05f / 1.46f).Within(0.1f), "the recharge every ring has counts too");
        }

        [Test]
        public void CharmsAndHeroesAtHomeDoNotCount()
        {
            var profile = new Profile();
            HeroProgress wearer = profile.Party[0], friend = profile.Party[1];
            profile.Wear(wearer, Loop(profile), ItemSlot.Charm);
            HeroStats before = StatsOf(profile, wearer);
            Item charm = InBag(profile, ItemRoller.Make(new SimRandom(1), 10, friend.Type, ItemSlot.Charm, Rarity.Rare));
            for (int seed = 2; !charm.Kind.IsWild; seed++) charm = InBag(profile, ItemRoller.Make(new SimRandom(seed), 10, friend.Type, ItemSlot.Charm, Rarity.Rare));
            Assert.That(profile.Wear(friend, charm, ItemSlot.Charm));
            Assert.That(StatsOf(profile, wearer).MaxHealth, Is.EqualTo(before.MaxHealth));
            Assert.That(StatsOf(profile, wearer).Damage, Is.EqualTo(before.Damage));

            var stranger = new HeroProgress { Class = nameof(HeroClass.Rogue), Type = HeroClass.Rogue };
            stranger.Items.Add(Ring(5, Affix.Health, 30));
            profile.Data.Heroes.Add(stranger);
            Assert.That(StatsOf(profile, wearer).MaxHealth, Is.EqualTo(before.MaxHealth));
        }

        [Test]
        public void ItCanBeSoldButNotDisenchantedOrChanged()
        {
            var profile = new Profile();
            profile.Data.Gold = 100000;
            profile.Data.Essence = 1000;
            profile.Data.DeepestDepth = 20;
            Item loop = Loop(profile), plain = ItemRoller.Make(new SimRandom(1), 5, HeroClass.Rogue, ItemSlot.Charm, Rarity.Common);
            Assert.That(profile.Disenchant(loop), Is.False);
            Assert.That(profile.CanReforge(loop), Is.False);
            profile.TidiesUp = true;
            Assert.That(profile.Leftovers, Does.Not.Contain(loop));
            profile.SellLeftovers();
            profile.DisenchantLeftovers();
            Assert.That(profile.HasUnoLoop);
            plain.Rarity = nameof(Rarity.Common);
            Assert.That(Profile.SellPrice(loop), Is.EqualTo(Profile.SellPrice(plain)));
            Assert.That(profile.Sell(loop));
            Assert.That(profile.HasUnoLoop, Is.False);
        }

        [Test]
        public void DressingNeverTakesItOff()
        {
            var profile = new Profile();
            HeroProgress hero = profile.Party[0];
            Item loop = Loop(profile);
            profile.Wear(hero, loop, ItemSlot.Charm);
            for (int seed = 0; seed < 6; seed++) InBag(profile, ItemRoller.Make(new SimRandom(seed), 20, hero.Type, ItemSlot.Charm, Rarity.Legendary));
            profile.WearBest();
            Assert.That(profile.WornBy(hero, ItemSlot.Charm), Is.SameAs(loop));
            Assert.That(profile.WornBy(hero, ItemSlot.SecondCharm)?.Quality, Is.EqualTo(Rarity.Legendary));
        }

        [Test]
        public void OnlyALostOneDropsAndOnlyOnce()
        {
            int Found(Profile profile, int seed)
            {
                var config = new SimConfig { UnoLoopChance = 1f };
                CombatSim run = Bots.PlayCasually(profile.StartRun(config, seed), seed);
                profile.Keep(run);
                return run.FoundItems.Count(i => i.Base == ItemBase.UnoLoop);
            }

            var profile = new Profile();
            Assert.That(Found(profile, 1), Is.EqualTo(1));
            Assert.That(profile.HasUnoLoop);
            Assert.That(Found(profile, 2), Is.EqualTo(0), "there is only one");
            Item loop = profile.Bag.Single(i => i.Base == ItemBase.UnoLoop);
            profile.Wear(profile.Party[0], loop);
            Assert.That(Found(profile, 3), Is.EqualTo(0), "worn counts too");
            profile.TakeOff(profile.Party[0], loop.WornIn);
            Assert.That(profile.Sell(loop));
            Assert.That(Found(profile, 4), Is.EqualTo(1), "it always finds its way back");
        }

        [Test]
        public void NothingElseMakesOne()
        {
            var random = new SimRandom(5);
            for (int i = 0; i < 2000; i++)
                Assert.That(ItemRoller.Make(random, 12, HeroClass.Rogue, ItemSlot.Charm, (Rarity)(i % 3)).Kind.IsUnique, Is.False);
        }

        [Test, Explicit("Prints what the ring does for a party in which everyone wears two good rings, and how many runs it takes to find it.")]
        public void UnoLoopReport()
        {
            foreach ((Rarity rarity, int depth) in new[] { (Rarity.Legendary, 10), (Rarity.Legendary, 14), (Rarity.Rare, 8) })
            foreach (bool hasLoop in new[] { false, true })
            {
                const int runs = 40;
                var results = Enumerable.Range(1, runs).AsParallel().Select(seed =>
                {
                    var profile = new Profile();
                    profile.Data.DeepestDepth = profile.Data.ChosenDepth = depth;
                    foreach (HeroProgress hero in profile.Party)
                    {
                        hero.Level = Math.Min(60, 5 + 3 * depth);
                        Wardrobe.Dress(profile, hero, Rarity.Rare, depth, seed);
                        foreach (ItemSlot place in new[] { ItemSlot.Charm, ItemSlot.SecondCharm })
                        {
                            Item ring;
                            int tries = seed * 100;
                            do ring = ItemRoller.Make(new SimRandom(++tries), depth, hero.Type, place, rarity); while (ring.Base != ItemBase.Ring);
                            profile.Wear(hero, InBag(profile, ring), place);
                        }
                    }

                    if (hasLoop) profile.Wear(profile.Party[1], Loop(profile), ItemSlot.Charm);
                    HeroStats stats = StatsOf(profile, profile.Party[1]);
                    CombatSim run = Bots.PlayCasually(profile.StartRun(new SimConfig(), seed), seed);
                    return (Won: run.Outcome == RunOutcome.Won, Share: run.Heroes[1].DamageDealt / run.Heroes.Sum(h => h.DamageDealt), stats.Damage, stats.SignatureCooldown, stats.MaxHealth);
                }).ToArray();
                TestContext.WriteLine($"REPORT depth {depth} {rarity} rings, loop {hasLoop}: won {100 * results.Count(r => r.Won) / runs}%, share {results.Average(r => r.Share):P0}, " +
                                      $"damage {results.Average(r => r.Damage):0.0} ability every {results.Average(r => r.SignatureCooldown):0.0} s, health {results.Average(r => r.MaxHealth):0}");
            }

            if (Environment.GetEnvironmentVariable("QUICK") != null) return;
            var waits = Enumerable.Range(1, 24).AsParallel().Select(player =>
            {
                var profile = new Profile();
                for (int run = 1; run <= 15; run++)
                {
                    profile.Keep(Bots.PlayCasually(profile.StartRun(new SimConfig(), player * 50 + run), run));
                    if (profile.HasUnoLoop) return run;
                }

                return 16;
            }).OrderBy(r => r).ToArray();
            TestContext.WriteLine("REPORT found in run " + string.Join(" ", waits));
        }
    }
}

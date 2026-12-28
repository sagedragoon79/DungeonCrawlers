using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using DungeonCrawlers.Sim;
using NUnit.Framework;

namespace DungeonCrawlers.Tests
{
    public class RecruitTests
    {
        private static readonly HeroClass[] AllClasses = (HeroClass[])Enum.GetValues(typeof(HeroClass));

        /// <summary>What the player's save looked like when races arrived: maxed heroes, gear and gold.</summary>
        private static SaveData OldSave()
        {
            var data = new SaveData { Version = 1, Gold = 308444, DeepestDepth = 20, ChosenDepth = 20 };
            foreach (HeroClass heroClass in AllClasses)
            {
                var hero = new HeroProgress { Class = heroClass.ToString(), Level = 30, Prestige = PrestigeClass.For(heroClass)[0].Id };
                hero.Skills.Add(new Rank { Id = "might", Value = 5 });
                hero.Gear.Add(new Rank { Id = "weapon", Value = 10 });
                data.Heroes.Add(hero);
            }

            data.Heroes.Add(new HeroProgress { Class = "Ranger", Number = 2, Level = 3 });
            data.Party.AddRange(new[] { "Barbarian 1", "Ranger 2", "Bard 1", "Cleric 1" });
            return data;
        }

        private static CombatSim StartWithCaptiveNearby(Profile profile, int seed = 1)
        {
            var config = new SimConfig { CaptiveAppearsAt = 0f, EnemyDamageScale = 0f, Chests = new ChestStats[0] };
            CombatSim run = profile.StartRun(config, seed);
            run.Step(Vector2.Zero);
            return run;
        }

        private static void Free(CombatSim run)
        {
            while (!run.Cage.IsOpen)
            {
                if (run.IsChoosing) run.Choose(0);
                Vector2 way = run.Cage.Position - run.PartyPosition;
                run.Step(way.Length() > 1.5f ? Bots.Toward(run, run.Cage.Position) : Vector2.Zero);
                Assert.That(run.Time, Is.LessThan(60f));
            }
        }

        private static CombatSim Finish(Profile profile, CombatSim run)
        {
            while (!run.IsOver)
            {
                if (run.IsChoosing) run.Choose(0);
                Bots.DecideAtGate(run);
                run.Step(run.IsEscaping ? Bots.ToHoardOrGate(run) : Vector2.Zero);
            }

            profile.Keep(run);
            return run;
        }

        private static CombatSim LoseWithoutCaptive(Profile profile) =>
            Finish(profile, profile.StartRun(new SimConfig { CaptiveAppearsAt = 1000f, EnemyDamageScale = 50f }, 1));

        [Test]
        public void AnOldSaveKeepsEveryHeroAndGivesThemARace()
        {
            SaveData data = OldSave();
            string[] before = data.Heroes.Select(h => $"{h.Class} {h.Number} {h.Level} {h.Prestige} {h.Skills.Sum(s => s.Value)} {h.Gear.Sum(g => g.Value)}").ToArray();
            var profile = new Profile(data);

            Assert.That(data.Heroes.Select(h => $"{h.Class} {h.Number} {h.Level} {h.Prestige} {h.Skills.Sum(s => s.Value)} {h.Gear.Sum(g => g.Value)}"),
                Is.EqualTo(before));
            Assert.That(profile.Gold, Is.EqualTo(308444));
            Assert.That(profile.Party.Select(h => $"{h.Class} {h.Number}"), Is.EqualTo(new[] { "Barbarian 1", "Ranger 2", "Bard 1", "Cleric 1" }));
            Assert.That(data.Heroes.Select(h => Race.Find(h.Race)), Has.None.Null);
            Assert.That(data.Heroes.Select(Profile.NameOf), Is.Unique);
            foreach (HeroProgress first in data.Heroes.Where(h => h.Number == 1)) Assert.That(first.People, Is.SameAs(Race.ClassicFor(first.Type)));
            Assert.That(data.Offers.Count, Is.EqualTo(3));
        }

        [Test]
        public void ANewPlayerStartsWithFourHeroes()
        {
            var profile = new Profile();
            Assert.That(profile.Roster.Select(h => h.Type),
                Is.EqualTo(new[] { HeroClass.Paladin, HeroClass.Ranger, HeroClass.Wizard, HeroClass.Cleric }));
            Assert.That(profile.SetPartyMember(0, HeroClass.Bard), Is.False);
            Assert.That(profile.Party[0].Type, Is.EqualTo(HeroClass.Paladin));
        }

        [Test]
        public void EveryHeroInTheWorldHasTheirOwnName()
        {
            var names = Race.All.SelectMany(r => AllClasses.Select(r.NameFor)).ToList();
            Assert.That(names.Count, Is.EqualTo(Profile.HeroesInTheWorld));
            Assert.That(names, Is.Unique);
        }

        [Test]
        public void NoRaceMakesAHeroWeaker()
        {
            var config = new SimConfig();
            foreach (Race race in Race.All)
            foreach (HeroClass heroClass in AllClasses)
            {
                HeroStats plain = config.StatsFor(heroClass), stats = plain.Clone();
                race.ApplyTo(stats);
                Assert.That(stats.MaxHealth, Is.GreaterThanOrEqualTo(plain.MaxHealth));
                Assert.That(stats.Damage, Is.GreaterThanOrEqualTo(plain.Damage));
                Assert.That(stats.DamageTaken, Is.LessThanOrEqualTo(plain.DamageTaken));
                Assert.That(stats.Cooldown, Is.LessThanOrEqualTo(plain.Cooldown));
                Assert.That(stats.SignatureCooldown, Is.LessThanOrEqualTo(plain.SignatureCooldown));
                if (plain.OnHit.HasFlag(Ailments.Burn)) Assert.That(stats.BurnPower, Is.GreaterThanOrEqualTo(plain.BurnPower));
            }
        }

        [Test]
        public void AFreedCaptiveJoinsOnceEvenIfTheRunIsLost()
        {
            var profile = new Profile();
            CombatSim run = StartWithCaptiveNearby(profile);
            Captive captive = run.Cage.Captive;
            int heroes = profile.HeroCount;
            profile.Keep(run);
            Assert.That(profile.HeroCount, Is.EqualTo(heroes), "still locked up");

            Free(run);
            profile.Keep(run);
            profile.Keep(run);
            Assert.That(profile.HeroCount, Is.EqualTo(heroes + 1));
            HeroProgress freed = profile.Data.Heroes.Last();
            Assert.That(freed.Type, Is.EqualTo(captive.Class));
            Assert.That(Profile.NameOf(freed), Is.EqualTo(captive.Name));
            Assert.That(profile.SetPartyMember(0, freed.Type));
            Assert.That(profile.Party[0], Is.SameAs(freed));
        }

        [Test]
        public void HelpWithChestsAlsoOpensCages()
        {
            float SecondsWith(HeroClass heroClass)
            {
                var config = new SimConfig { Captive = new Captive(HeroClass.Bard, Race.Elf), CaptiveAppearsAt = 0f, EnemyDamageScale = 0f, Chests = new ChestStats[0] };
                var sim = new CombatSim(config, 1, new[] { HeroClass.Paladin, HeroClass.Ranger, heroClass, HeroClass.Cleric });
                sim.Step(Vector2.Zero);
                Free(sim);
                return sim.Time;
            }

            Assert.That(SecondsWith(HeroClass.Rogue), Is.LessThan(SecondsWith(HeroClass.Paladin) - 2f));
        }

        [Test]
        public void EveryClassIsFoundInTheFirstSevenRescues()
        {
            var profile = new Profile();
            for (int i = 0; i < 7; i++)
            {
                CombatSim run = StartWithCaptiveNearby(profile, i);
                Free(run);
                profile.Keep(run);
            }

            Assert.That(profile.Roster.Select(h => h.Type).Distinct().Count(), Is.EqualTo(AllClasses.Length));
        }

        [Test]
        public void OnceAllClassesAreKnownCaptivesComeEveryOtherRun()
        {
            var profile = new Profile(OldSave());
            CombatSim missed = LoseWithoutCaptive(profile);
            Assert.That(missed.Config.Captive, Is.Not.Null);

            CombatSim run = StartWithCaptiveNearby(profile);
            Free(run);
            profile.Keep(run);
            profile.Keep(profile.StartRun(new SimConfig(), 3));
            Assert.That(LoseWithoutCaptive(profile).Config.Captive, Is.Null, "leaving early does not bring the next captive closer");
            Assert.That(profile.StartRun(new SimConfig(), 4).Config.Captive, Is.Not.Null);
        }

        [Test]
        public void DeeperDungeonsHoldStrongerCaptives()
        {
            var profile = new Profile(OldSave());
            CombatSim run = StartWithCaptiveNearby(profile);
            Free(run);
            profile.Keep(run);
            Assert.That(profile.Data.Heroes.Last().Level, Is.EqualTo(15));
            Assert.That(profile.SkillPoints(profile.Data.Heroes.Last()), Is.EqualTo(14));
        }

        [Test]
        public void AStressTestFreesNobody()
        {
            var profile = new Profile();
            CombatSim run = StartWithCaptiveNearby(profile);
            run.FillRoom = true;
            run.FillRoom = false;
            Free(run);
            profile.Keep(run);
            Assert.That(profile.HeroCount, Is.EqualTo(4));
        }

        [Test]
        public void HiringCostsGoldAndMoreEachTime()
        {
            var profile = new Profile();
            HeroProgress first = profile.Data.Offers[0], second = profile.Data.Offers[1];
            int price = profile.HirePrice;
            profile.Data.Gold = price - 1;
            Assert.That(profile.Hire(first), Is.False);
            profile.Data.Gold++;
            Assert.That(profile.Hire(first));
            Assert.That(profile.Gold, Is.Zero);
            Assert.That(profile.Roster, Has.Member(first));
            Assert.That(profile.HirePrice, Is.GreaterThan(price));

            profile.Data.Gold = 10000;
            Assert.That(profile.Hire(first), Is.False, "already hired");
            Assert.That(profile.Hire(second));
        }

        [Test]
        public void TheTavernHasNewFacesAfterEveryFinishedRun()
        {
            var profile = new Profile();
            HeroProgress[] before = profile.Data.Offers.ToArray();
            CombatSim run = profile.StartRun(new SimConfig { EnemyDamageScale = 50f }, 1);
            profile.Keep(run);
            Assert.That(profile.Data.Offers, Is.EqualTo(before));
            Finish(profile, run);
            HeroProgress[] after = profile.Data.Offers.ToArray();
            Assert.That(after.Length, Is.EqualTo(3));
            Assert.That(after.Intersect(before), Is.Empty);
            profile.Keep(run);
            Assert.That(profile.Data.Offers, Is.EqualTo(after));
        }

        [Test]
        public void EveryHeroInTheWorldCanBeFoundExactlyOnce()
        {
            var profile = new Profile { Data = { Gold = 10000000 } };
            var seen = new HashSet<string>(profile.Roster.Select(Profile.NameOf));
            while (profile.Data.Offers.Count > 0)
            {
                HeroProgress offer = profile.Data.Offers[0];
                Assert.That(seen.Add(Profile.NameOf(offer)));
                Assert.That(profile.Hire(offer));
                if (profile.Data.Offers.Count == 0) profile.BuyNewOffers();
            }

            Assert.That(profile.HeroCount, Is.EqualTo(Profile.HeroesInTheWorld));
            Assert.That(profile.CanBuyNewOffers, Is.False);
            Assert.That(profile.StartRun(new SimConfig(), 1).Config.Captive, Is.Null);
            Assert.That(profile.Data.Heroes.GroupBy(h => (h.Class, h.Number)).All(g => g.Count() == 1));
        }

        [Test, Explicit("Prints how each race changes a run, to keep them equally useful.")]
        public void RaceReport([Range(0, 8)] int number)
        {
            const int runs = 200;
            var classes = new[] { HeroClass.Paladin, HeroClass.Ranger, HeroClass.Wizard, HeroClass.Cleric };
            // The first is a party without races, to compare with.
            Race race = number == 0 ? null : Race.All[number - 1];
            int casual = 0, hard = 0;
            System.Threading.Tasks.Parallel.For(1, runs + 1, seed =>
            {
                CombatSim Start(float scale)
                {
                    var config = new SimConfig { EnemyHealthScale = scale, EnemyDamageScale = scale };
                    return new CombatSim(config, seed, classes.Select(c =>
                    {
                        HeroStats stats = config.StatsFor(c).Clone();
                        race?.ApplyTo(stats);
                        return new HeroSetup(c, stats) { Race = race, AutoCast = true };
                    }).ToArray());
                }

                CombatSim slow = Start(1f);
                slow.AutoCast = false;
                if (Bots.PlayCasually(slow, seed).Outcome == RunOutcome.Won) System.Threading.Interlocked.Increment(ref casual);
                CombatSim sharp = Start(1.6f);
                while (!sharp.IsOver && sharp.Time < 600f)
                {
                    if (sharp.IsChoosing) sharp.Choose(0);
                    Bots.DecideAtGate(sharp);
                    sharp.Step(Bots.Kite(sharp));
                }

                if (sharp.Outcome == RunOutcome.Won) System.Threading.Interlocked.Increment(ref hard);
            });
            TestContext.WriteLine($"{race?.Name ?? "None"}: casual {casual * 100 / runs}%, x1.6 {hard * 100 / runs}%");
        }
    }
}

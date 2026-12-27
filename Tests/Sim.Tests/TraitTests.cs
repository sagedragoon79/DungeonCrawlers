using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using DungeonCrawlers.Sim;
using NUnit.Framework;

namespace DungeonCrawlers.Tests
{
    public class TraitTests
    {
        private static readonly HeroClass[] AllClasses = (HeroClass[])Enum.GetValues(typeof(HeroClass));

        private static PartyTraits Of(params (HeroClass, Race)[] party) => new PartyTraits(party);

        /// <summary>Four heroes of one race, or without one.</summary>
        private static (HeroClass, Race)[] Party(Race race, params HeroClass[] classes) => classes.Select(c => (c, race)).ToArray();

        private static CombatSim Start(SimConfig config, params (HeroClass Class, Race Race)[] party) =>
            new CombatSim(config, 1, party.Select(h => new HeroSetup(h.Class, config.StatsFor(h.Class)) { Race = h.Race }).ToArray());

        [Test]
        public void EveryClassAndEveryRaceButHumanBringsExactlyOneTrait()
        {
            foreach (HeroClass heroClass in AllClasses)
                Assert.That(PartyTrait.All.Count(t => t.IsShared && t.Classes.Contains(heroClass)), Is.EqualTo(1), $"{heroClass}");
            foreach (Race race in Race.All)
                Assert.That(PartyTrait.All.Count(t => t.Races.Contains(race)), Is.EqualTo(race == Race.Human ? 0 : 1), race.Name);
            Assert.That(PartyTrait.All.Select(t => t.Kind), Is.EqualTo(Enum.GetValues(typeof(PartyTraitKind))));
        }

        [Test]
        public void FourElfRangersOnlyGetWild() =>
            Assert.That(new PartyTraits(Party(Race.Elf, HeroClass.Ranger, HeroClass.Ranger, HeroClass.Ranger, HeroClass.Ranger)).Active,
                Is.EqualTo(new[] { PartyTrait.Wild }));

        [Test]
        public void OneHeroCannotShareWithThemselves()
        {
            PartyTraits traits = Of((HeroClass.Ranger, Race.Elf), (HeroClass.Paladin, Race.Orc), (HeroClass.Wizard, Race.Halfling),
                (HeroClass.Bard, Race.Gnome));
            Assert.That(traits.CountOf(PartyTrait.Wild), Is.EqualTo(1));
            Assert.That(traits.Active, Is.EqualTo(new[] { PartyTrait.Arcane, PartyTrait.MotleyCrew }));
        }

        [Test]
        public void AWellMixedPartyGetsFourTraitsAndTheMotleyCrew()
        {
            // The example of the design: an Elf, a Gnome, a Dwarf and a Human.
            PartyTraits traits = Of((HeroClass.Wizard, Race.Elf), (HeroClass.Cleric, Race.Gnome), (HeroClass.Druid, Race.Dwarf),
                (HeroClass.Fighter, Race.Human));
            Assert.That(traits.Active, Is.EqualTo(new[]
                { PartyTrait.Martial, PartyTrait.Holy, PartyTrait.Arcane, PartyTrait.Wild, PartyTrait.MotleyCrew }));
            Assert.That(traits.AdaptedBy(3), Is.EqualTo(PartyTrait.Holy));
        }

        [Test]
        public void AHumanNeedsSomeoneToAdaptTo()
        {
            PartyTraits alone = new PartyTraits(Party(Race.Human, Enumerable.Repeat(HeroClass.Rogue, 4).ToArray()));
            Assert.That(alone.Active, Is.EqualTo(new[] { PartyTrait.Shadow }));
            Assert.That(Enumerable.Range(0, 4).Select(alone.AdaptedBy), Has.All.Null);
        }

        [Test]
        public void HumansCompleteAsManyTraitsAsTheyCanInAnyOrder()
        {
            // The Ranger can only complete Holy, and the Paladin only Shadow or Wild, but each can start on the wrong one.
            var party = new[]
            {
                (HeroClass.Ranger, Race.Human), (HeroClass.Paladin, Race.Human), (HeroClass.Rogue, Race.Halfling), (HeroClass.Ranger, Race.Elf)
            };
            foreach (int[] order in Orders(4))
            {
                PartyTraits traits = new PartyTraits(order.Select(i => party[i]));
                Assert.That(traits.Active, Is.EqualTo(new[] { PartyTrait.Holy, PartyTrait.Wild, PartyTrait.Shadow }), string.Join(",", order));
            }
        }

        private static IEnumerable<int[]> Orders(int count) =>
            from a in Enumerable.Range(0, count) from b in Enumerable.Range(0, count)
            from c in Enumerable.Range(0, count) from d in Enumerable.Range(0, count)
            let order = new[] { a, b, c, d }
            where order.Distinct().Count() == count
            select order;

        [Test]
        public void MostPartiesCanStillImprove()
        {
            var heroes = (from c in AllClasses from r in Race.All select (c, r)).ToArray();
            var random = new Random(1);
            var counts = new int[9];
            for (int i = 0; i < 20000; i++)
                counts[Of(heroes[random.Next(80)], heroes[random.Next(80)], heroes[random.Next(80)], heroes[random.Next(80)])
                    .Active.Count(t => t.IsShared)]++;
            TestContext.WriteLine(string.Join(" ", counts.Select(c => $"{c / 200f:0.0}%")));
            Assert.That(counts[4], Is.InRange(1, 2000), "all four slots filled by luck");
            Assert.That(counts[5], Is.Zero);
        }

        [Test]
        public void ANewPlayerStartsWithTraits()
        {
            CombatSim run = new Profile().StartRun(new SimConfig(), 1);
            Assert.That(run.Traits.Active, Is.EqualTo(new[] { PartyTrait.Martial, PartyTrait.Holy, PartyTrait.MotleyCrew }));
        }

        [Test]
        public void TraitsChangeEveryHeroOnceAndNeverTheSharedNumbers()
        {
            var config = new SimConfig();
            float before = config.Ranger.CritChance;
            CombatSim sim = Start(config, Party(null, HeroClass.Rogue, HeroClass.Warlock, HeroClass.Ranger, HeroClass.Rogue));
            Assert.That(sim.Traits.Active, Is.EqualTo(new[] { PartyTrait.Shadow }));
            foreach (Hero hero in sim.Heroes)
                Assert.That(hero.Stats.CritChance, Is.EqualTo(config.StatsFor(hero.Class).CritChance + 0.06f).Within(0.0001f));
            Assert.That(config.Ranger.CritChance, Is.EqualTo(before));
        }

        [Test]
        public void AWildPartyWalksFurther()
        {
            float Walk(HeroClass second)
            {
                CombatSim sim = Start(new SimConfig { EnemyDamageScale = 0f }, Party(null, HeroClass.Ranger, second, HeroClass.Wizard, HeroClass.Fighter));
                for (int i = 0; i < 30; i++) sim.Step(Vector2.UnitX);
                return sim.PartyPosition.X;
            }

            Assert.That(Walk(HeroClass.Druid) / Walk(HeroClass.Rogue), Is.EqualTo(new SimConfig().WildSpeed).Within(0.001f));
        }

        [Test]
        public void PartnersInCrimeFindMoreGold()
        {
            float Collect(HeroClass second)
            {
                var config = new SimConfig { EnemyDamageScale = 0f };
                config.Chests = config.Chests.Take(1).ToArray();
                config.Chests[0].AppearsAt = 0f;
                config.DropChancePerExperience = 0f;
                CombatSim sim = Start(config, Party(null, HeroClass.Rogue, second, HeroClass.Paladin, HeroClass.Ranger));
                float gold = 0f;
                int coins = 0;
                while (coins < config.Chests[0].Coins)
                {
                    Assert.That(sim.Time, Is.LessThan(60f));
                    if (sim.IsChoosing) sim.Choose(0);
                    Vector2 way = sim.Chests.Count == 0 ? Vector2.Zero : sim.Chests[0].Position - sim.PartyPosition;
                    float before = sim.Gold;
                    int kills = sim.Kills;
                    sim.Step(way.Length() > 1f ? Vector2.Normalize(way) : Vector2.Zero);
                    int taken = sim.Events.Count(e => e.Type == SimEventType.PickupTaken && e.Subject == (int)PickupType.Coins);
                    coins += taken;
                    if (taken > 0 && sim.Kills == kills) gold = (sim.Gold - before) / taken;
                }

                return gold;
            }

            var numbers = new SimConfig();
            Assert.That(Collect(HeroClass.Bard) / Collect(HeroClass.Wizard), Is.EqualTo(numbers.PartnersCoinValue).Within(0.01f));
        }

        [Test]
        public void AnUneasyTruceStopsHealingBetweenTheTwoOnly()
        {
            var config = new SimConfig { EnemyDamageScale = 0f };
            CombatSim sim = Start(config, Party(null, HeroClass.Paladin, HeroClass.Warlock, HeroClass.Ranger, HeroClass.Wizard));
            Assert.That(sim.Traits.Has(PartyTrait.UneasyTruce));
            Assert.That(sim.Heroes[1].Stats.Damage, Is.EqualTo(config.Warlock.Damage * 1.15f).Within(0.001f));
            Assert.That(sim.Heroes[2].Stats.Damage, Is.EqualTo(config.Ranger.Damage).Within(0.001f));

            // The Warlock needs it most, but the Paladin helps the Ranger.
            float warlock = sim.Heroes[1].Health = 1f;
            float ranger = sim.Heroes[2].Health = 10f;
            sim.Step(Vector2.Zero);
            Assert.That(sim.Heroes[1].Health, Is.EqualTo(warlock));
            Assert.That(sim.Heroes[2].Health, Is.GreaterThan(ranger));
        }

        [Test, Explicit("Prints how much each trait changes a run, to keep them equally useful.")]
        public void TraitReport([Range(0, 9)] int number)
        {
            const int runs = 200;
            var classes = new[] { HeroClass.Paladin, HeroClass.Ranger, HeroClass.Wizard, HeroClass.Cleric };
            // The bare party first, then every trait on its own, and last what a well-mixed party gets.
            var traits = number == 0 ? new PartyTrait[0]
                : number <= PartyTrait.All.Count ? new[] { PartyTrait.All[number - 1] }
                : new[] { PartyTrait.Martial, PartyTrait.Holy, PartyTrait.Arcane, PartyTrait.Wild, PartyTrait.MotleyCrew };
            int casual = 0, hard = 0;
            System.Threading.Tasks.Parallel.For(1, runs + 1, seed =>
            {
                CombatSim Start(float scale)
                {
                    var config = new SimConfig { EnemyHealthScale = scale, EnemyDamageScale = scale };
                    if (traits.Contains(PartyTrait.Wild)) config.PartySpeed *= config.WildSpeed;
                    var sim = new CombatSim(config, seed, classes) { AutoCast = true };
                    foreach (Hero hero in sim.Heroes)
                    {
                        // Paladin and Cleric are always Holy, so this takes that back out.
                        HeroStats plain = config.StatsFor(hero.Class);
                        hero.Stats.Heal = plain.Heal;
                        hero.Stats.LayOnHands = plain.LayOnHands;
                        hero.Stats.SignatureHeal = plain.SignatureHeal;
                        hero.Stats.PartyRegeneration = plain.PartyRegeneration;
                        foreach (PartyTrait trait in traits) trait.ApplyTo(hero.Class, hero.Stats);
                    }

                    return sim;
                }

                CombatSim slow = Start(1f);
                slow.AutoCast = false;
                if (Bots.PlayCasually(slow, seed).Outcome == RunOutcome.Won) System.Threading.Interlocked.Increment(ref casual);
                CombatSim sharp = Start(1.6f);
                while (!sharp.IsOver && sharp.Time < 600f)
                {
                    Bots.DecideAtGate(sharp);
                    if (sharp.IsChoosing) sharp.Choose(0);
                    sharp.Step(Bots.Kite(sharp));
                }

                if (sharp.Outcome == RunOutcome.Won) System.Threading.Interlocked.Increment(ref hard);
            });
            TestContext.WriteLine($"{(number == 0 ? "None" : string.Join(", ", traits.Select(t => t.Name)))}: casual {casual * 100 / runs}%, x1.6 {hard * 100 / runs}%");
        }
    }
}

using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using DungeonCrawlers.Sim;
using NUnit.Framework;

namespace DungeonCrawlers.Tests
{
    [Parallelizable(ParallelScope.All)]
    public class TechniqueTests
    {
        private static readonly HeroClass[] AllClasses = (HeroClass[])Enum.GetValues(typeof(HeroClass));
        private static readonly HeroClass[] Standard = { HeroClass.Paladin, HeroClass.Ranger, HeroClass.Wizard, HeroClass.Cleric };

        private static Technique Get(TechniqueKind kind) => Technique.All.Single(t => t.Kind == kind);

        /// <summary>The two heroes a technique needs, and two others who cannot use it.</summary>
        private static HeroClass[] PartyFor(Technique technique) => new[] { technique.First.Class, technique.Second.Class }
            .Concat(AllClasses.Where(c => c != technique.First.Class && c != technique.Second.Class)).Take(4).ToArray();

        /// <summary>Plenty of enemies, and heroes who do nothing by themselves, so all that happens is the technique.</summary>
        private static CombatSim OnlyTechnique(Technique technique, float enemyDamage = 0f)
        {
            var config = new SimConfig { BossSeconds = 9999f, FirstLevelExperience = int.MaxValue, EnemyDamageScale = enemyDamage, Chests = new ChestStats[0], DropChancePerExperience = 0f };
            foreach (HeroClass heroClass in AllClasses)
            {
                config.StatsFor(heroClass).Range = -10f;
                config.StatsFor(heroClass).ThrowRange = 0f;
                config.StatsFor(heroClass).LayOnHands = 0f;
            }

            return new CombatSim(config, 4, PartyFor(technique)) { FillRoom = true };
        }

        private static void Run(CombatSim sim, float seconds)
        {
            for (int i = 0; i < seconds * 60f; i++) sim.Step(Vector2.Zero);
        }

        [Test]
        public void AnyFourDifferentClassesShareATechnique()
        {
            foreach (HeroClass heroClass in AllClasses)
                Assert.That(Technique.All.Count(t => t.First.Class == heroClass || t.Second.Class == heroClass), Is.EqualTo(3));
            Upgrade[] halves = Technique.All.SelectMany(t => new[] { t.First, t.Second }).ToArray();
            Assert.That(halves, Is.Unique);
            Assert.That(Technique.All.Select(t => t.Kind), Is.Unique);
            Assert.That(Technique.All.Count, Is.EqualTo(Enum.GetValues(typeof(TechniqueKind)).Length));

            for (int mask = 0; mask < 1 << AllClasses.Length; mask++)
            {
                HeroClass[] party = AllClasses.Where((_, i) => (mask >> i & 1) == 1).ToArray();
                if (party.Length == 4) Assert.That(Technique.For(party), Is.Not.Empty, string.Join(", ", party));
            }
        }

        [Test]
        public void MaxingBothUpgradesTeachesTheTechnique()
        {
            Technique meteors = Get(TechniqueKind.MeteorVolley);
            var sim = new CombatSim(new SimConfig { FirstLevelExperience = 1, EnemyDamageScale = 0f, BossSeconds = 9999f }, 1) { AutoCast = true };
            Hero ranger = sim.Heroes[1], wizard = sim.Heroes[2];
            ranger.Upgrades[meteors.Second] = Technique.Mastery;
            wizard.Upgrades[meteors.First] = Technique.Mastery - 1;
            while (sim.Techniques.Count == 0)
            {
                Assert.That(sim.Time, Is.LessThan(60f));
                sim.Step(Bots.Kite(sim));
                if (!sim.IsChoosing) continue;
                UpgradeChoice last = sim.Choices.Single(c => c.Upgrade == meteors.First);
                Assert.That(last.NextLevel, Is.EqualTo(Technique.Mastery));
                sim.Choose(sim.Choices.ToList().IndexOf(last));
            }

            TeamTechnique team = sim.Techniques.Single();
            Assert.That(team.Technique, Is.SameAs(meteors));
            Assert.That((team.First, team.Second), Is.EqualTo((2, 1)));
            Assert.That(sim.Learn(meteors), Is.False, "known already");
            Assert.That(sim.Learn(Get(TechniqueKind.Stampede)), Is.False, "nobody here can do that");
        }

        [Test]
        public void ABegunTechniqueIsAlwaysOffered()
        {
            Technique judgement = Get(TechniqueKind.Judgement);
            for (int seed = 1; seed <= 30; seed++)
            {
                var sim = new CombatSim(new SimConfig { FirstLevelExperience = 1, EnemyDamageScale = 0f }, seed);
                sim.Heroes[3].Upgrades[judgement.First] = 3;
                while (!sim.IsChoosing) sim.Step(Bots.Kite(sim));
                Assert.That(sim.Choices.Any(c => c.Upgrade == judgement.First || c.Upgrade == judgement.Second));
                Assert.That(sim.Choices.Select(c => (c.HeroIndex, c.Upgrade)), Is.Unique);
                Assert.That(sim.Choices.Count, Is.EqualTo(3));
            }
        }

        [Test]
        public void EveryTechniqueWorksAndBothHeroesGetTheCredit([Values] TechniqueKind kind)
        {
            bool heals = kind == TechniqueKind.DawnAegis;
            CombatSim sim = OnlyTechnique(Get(kind));
            Run(sim, 15f);
            Assert.That(sim.Heroes.Sum(h => h.DamageDealt), Is.Zero);
            Assert.That(sim.Learn(Get(kind)));
            if (heals)
            {
                sim.Config.EnemyDamageScale = 0.02f;
                foreach (Hero hero in sim.Heroes) hero.Health *= 0.5f;
            }

            int started = 0, hits = 0, ended = 0;
            for (int i = 0; i < 20 * 60; i++)
            {
                sim.Step(Vector2.Zero);
                started += sim.Events.Count(e => e.Type == SimEventType.TechniqueStarted);
                hits += sim.Events.Count(e => e.Type == SimEventType.TechniqueHit);
                ended += sim.Events.Count(e => e.Type == SimEventType.TechniqueEnded);
            }

            Assert.That(sim.Techniques[0].RunTotal, Is.GreaterThan(heals ? 30f : 300f));
            Assert.That(started, Is.InRange(heals ? 1 : 2, 4));
            Assert.That(ended, Is.InRange(started - 1, started));
            Assert.That(hits, Is.GreaterThan(started * Get(kind).Beats / 2));
            if (heals) Assert.That(sim.Heroes[1].DamageBlocked, Is.GreaterThan(0f));
            // Curses go off after the technique, and those bursts belong to the Warlock alone.
            else Assert.That(sim.Heroes[1].DamageDealt, Is.EqualTo(sim.Techniques[0].RunTotal * 0.5f).Within(1).Percent);
        }

        [Test]
        public void ATechniqueNeedsBothHeroesStanding()
        {
            CombatSim sim = OnlyTechnique(Get(TechniqueKind.SunfireBlade), 1f);
            sim.Learn(Get(TechniqueKind.SunfireBlade));
            Hero paladin = sim.Heroes[1];
            sim.Heroes[0].Stats.MaxHealth = sim.Heroes[2].Stats.MaxHealth = sim.Heroes[3].Stats.MaxHealth = 1e6f;
            foreach (int i in new[] { 0, 2, 3 }) sim.Heroes[i].Health = 1e6f;
            paladin.Health = 0.1f;
            while (!paladin.IsDown) sim.Step(Vector2.Zero);
            // Running away keeps the Paladin on the floor.
            for (int i = 0; i < 120; i++) sim.Step(Vector2.UnitX);
            float before = sim.Techniques[0].RunTotal;
            for (int i = 0; i < 600; i++) sim.Step(Vector2.UnitX);
            Assert.That(paladin.IsDown);
            Assert.That(sim.Techniques[0].RunTotal, Is.EqualTo(before));
        }

        [Test]
        public void TechniquesGrowWithTheHeroes()
        {
            float weak = Total(1f), strong = Total(2f);
            Assert.That(strong, Is.GreaterThan(weak * 1.5f));

            static float Total(float power)
            {
                CombatSim sim = OnlyTechnique(Get(TechniqueKind.WarDrums));
                foreach (Hero hero in sim.Heroes) hero.Stats.ScalePower(power);
                // Tough enough that no damage is wasted on enemies that are already dead.
                sim.Config.EnemyHealthScale = 100f;
                sim.Learn(Get(TechniqueKind.WarDrums));
                Run(sim, 20f);
                return sim.Techniques[0].RunTotal;
            }
        }

        /// <summary>
        /// Compares the techniques with each other. Each party plays the last 80 seconds before the boss and
        /// the fight itself with one of them, against enemies that are tough enough to lose to.
        /// </summary>
        [Test, Explicit]
        public void TechniqueReport()
        {
            foreach (Technique technique in Technique.All)
            {
                HeroClass[] party = PartyFor(technique);
                string line = $"{technique.Name,-16}";
                foreach (bool learns in new[] { false, true })
                {
                    CombatSim[] runs = Enumerable.Range(1, 100).AsParallel().Select(seed => PlayWith(learns ? technique : null, party, seed)).ToArray();
                    line += $"  wins {runs.Count(r => r.Outcome == RunOutcome.Won),3}";
                    if (learns)
                        line += $"  {runs.Average(r => r.Techniques.Sum(t => t.RunTotal) / Math.Max(1f, r.Time - 100f)):0} per second, " +
                                $"{runs.Sum(r => r.Techniques.Sum(t => t.RunTotal)) / runs.Sum(r => r.Heroes.Sum(h => h.DamageDealt)):P0} of the run's damage";
                }

                TestContext.Out.WriteLine(line);
            }
        }

        private static CombatSim PlayWith(Technique technique, IReadOnlyList<HeroClass> party, int seed)
        {
            var sim = new CombatSim(new SimConfig { EnemyHealthScale = 1.5f, EnemyDamageScale = 1.5f }, seed, party) { AutoCast = true };
            var random = new Random(seed);
            while (!sim.IsOver && sim.Time < 400f)
            {
                if (sim.IsChoosing) sim.Choose(random.Next(sim.Choices.Count));
                Bots.DecideAtGate(sim);
                if (sim.Time >= 100f && technique != null) sim.Learn(technique);
                sim.Step(Bots.Kite(sim));
            }

            return sim;
        }

        /// <summary>How soon a player who aims for a technique gets one, and how often one falls into the lap of others.</summary>
        [Test, Explicit]
        public void LearningReport()
        {
            foreach (bool trained in new[] { false, true })
            foreach (bool aims in new[] { false, true })
            {
                CombatSim[] runs = Enumerable.Range(1, 100).AsParallel().Select(seed =>
                {
                    HeroSetup[] party = Standard.Select(c => new HeroSetup(c, new SimConfig().StatsFor(c).Clone())).ToArray();
                    if (trained)
                        foreach (HeroSetup hero in party) hero.KnownUpgrades.AddRange(Profile.Talents(hero.Class));
                    var sim = new CombatSim(new SimConfig(), seed, party) { AutoCast = true };
                    var random = new Random(seed);
                    while (!sim.IsOver && sim.Time < 400f)
                    {
                        if (sim.IsChoosing) sim.Choose(aims ? Closest(sim) : random.Next(sim.Choices.Count));
                        Bots.DecideAtGate(sim);
                        sim.Step(Bots.Kite(sim));
                    }

                    return sim;
                }).ToArray();
                float[] first = runs.Where(r => r.Techniques.Count > 0).Select(r => r.Techniques[0].LearnedAt).OrderBy(t => t).ToArray();
                TestContext.Out.WriteLine($"trained {trained}, aims {aims}: {first.Length} of 100 runs learn one, " +
                                          $"typically at {(first.Length == 0 ? 0f : first[first.Length / 2]):0}s; {runs.Average(r => r.Techniques.Count):0.0} per run, run level {runs.Average(r => r.Level):0.0}, {runs.Count(r => r.Outcome == RunOutcome.Won)} wins");
            }
        }

        /// <summary>The card that brings the party closest to any technique it does not know.</summary>
        private static int Closest(CombatSim sim)
        {
            int Score(UpgradeChoice choice)
            {
                Technique technique = Technique.With(choice.Upgrade);
                if (technique == null || sim.LevelOf(technique.First.Class == choice.Upgrade.Class ? technique.First : technique.Second) >= Technique.Mastery) return 0;
                return 1 + sim.LevelOf(technique.First) + sim.LevelOf(technique.Second);
            }

            return Enumerable.Range(0, sim.Choices.Count).OrderByDescending(i => Score(sim.Choices[i])).First();
        }
    }
}

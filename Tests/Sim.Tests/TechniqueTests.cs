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
                config.StatsFor(heroClass).Nova = NovaStyle.None;
            }

            return new CombatSim(config, 4, PartyFor(technique)) { FillRoom = true };
        }

        private static void Run(CombatSim sim, float seconds)
        {
            for (int i = 0; i < seconds * 60f; i++) sim.Step(Vector2.Zero);
        }

        /// <summary>Every party of four different classes.</summary>
        private static IEnumerable<HeroClass[]> MixedParties() => Enumerable.Range(0, 1 << AllClasses.Length)
            .Select(mask => AllClasses.Where((_, i) => (mask >> i & 1) == 1).ToArray()).Where(party => party.Length == 4);

        [Test]
        public void EveryTwoClassesShareOneTechnique()
        {
            var pairs = Technique.All.Select(t => t.First.Class < t.Second.Class ? (t.First.Class, t.Second.Class) : (t.Second.Class, t.First.Class)).ToArray();
            Assert.That(pairs, Is.Unique);
            Assert.That(pairs.Length, Is.EqualTo(AllClasses.Length * (AllClasses.Length - 1) / 2));
            Assert.That(Technique.All.Select(t => t.Kind), Is.Unique);
            Assert.That(Technique.All.Select(t => t.Name), Is.Unique);
            Assert.That(Technique.All.Count, Is.EqualTo(Enum.GetValues(typeof(TechniqueKind)).Length));
            foreach (HeroClass[] party in MixedParties())
                Assert.That(Technique.For(party).Count, Is.EqualTo(6), string.Join(", ", party));
        }

        [Test]
        public void NoPartyLearnsMuchMoreCheaplyThanAnother()
        {
            Upgrade[] halves = Technique.All.SelectMany(t => new[] { t.First, t.Second }).ToArray();
            Assert.That(halves.Any(u => u.IsQuestCard), Is.False, "a new player could not learn it");
            foreach (HeroClass[] party in MixedParties())
            {
                int upgrades = Technique.For(party).SelectMany(t => new[] { t.First, t.Second }).Distinct().Count();
                Assert.That(upgrades, Is.InRange(9, 12), string.Join(", ", party));
            }
        }

        [Test]
        public void OneCardCanTeachTwoTechniques()
        {
            Technique charge = Get(TechniqueKind.ShieldCharge), hymn = Get(TechniqueKind.BattleHymn);
            Assert.That(charge.Second, Is.SameAs(hymn.First), "both need this");
            HeroClass[] party = { HeroClass.Paladin, HeroClass.Fighter, HeroClass.Bard, HeroClass.Cleric };
            var sim = new CombatSim(new SimConfig { FirstLevelExperience = 1, EnemyDamageScale = 0f, BossSeconds = 9999f }, 1, party);
            sim.Heroes[0].Upgrades[charge.Second] = Technique.Mastery - 1;
            sim.Heroes[1].Upgrades[charge.First] = sim.Heroes[2].Upgrades[hymn.Second] = Technique.Mastery;
            while (!sim.IsChoosing) sim.Step(Bots.Kite(sim));
            sim.Choose(sim.Choices.ToList().FindIndex(c => c.Upgrade == charge.Second));
            Assert.That(sim.Techniques.Select(t => t.Technique), Is.EquivalentTo(new[] { charge, hymn }));
        }

        [Test]
        public void AVoidRiftPullsEnemiesIn()
        {
            CombatSim sim = OnlyTechnique(Get(TechniqueKind.VoidRift));
            sim.Config.EnemyHealthScale = 100f;
            Run(sim, 6f);
            // Nobody walks any more, so only the rift moves them.
            foreach (EnemyType type in Enum.GetValues(typeof(EnemyType))) sim.Config.StatsFor(type).Speed = 0f;
            sim.Learn(Get(TechniqueKind.VoidRift));
            TeamTechnique rift = sim.Techniques[0];
            while (!rift.IsActive) sim.Step(Vector2.Zero);
            float before = Near().Average(), radius = rift.Technique.Radius;
            int inside = Near().Count(d => d < radius * 0.4f);
            while (rift.IsActive) sim.Step(Vector2.Zero);
            Assert.That(Near().Count(d => d < radius * 0.4f), Is.GreaterThan(inside));
            Assert.That(Near().Average(), Is.LessThan(before));

            float[] Near() => sim.Enemies.ToArray().Select(e => Vector2.Distance(e.Position, rift.Position)).ToArray();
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
            bool heals = Get(kind).Shape == TechniqueShape.Shelter;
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
            if (heals) Assert.That(sim.Heroes[1].DamageBlocked, Get(kind).Shields ? Is.GreaterThan(0f) : (NUnit.Framework.Constraints.IResolveConstraint)Is.Zero);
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

        /// <summary>
        /// How soon a player who aims for techniques gets them, and how often they fall into the lap of others.
        /// The parties need twelve different upgrades for all six techniques, then ten and nine.
        /// </summary>
        [Test, Explicit]
        public void LearningReport()
        {
            HeroClass[][] parties = new[] { Standard }.Concat(new[] { 10, 9 }.Select(n => MixedParties()
                .First(p => Technique.For(p).SelectMany(t => new[] { t.First, t.Second }).Distinct().Count() == n))).ToArray();
            foreach (HeroClass[] classes in parties)
            foreach (bool trained in new[] { false, true })
            foreach (bool aims in new[] { false, true })
            {
                CombatSim[] runs = Enumerable.Range(1, 100).AsParallel().Select(seed =>
                {
                    HeroSetup[] party = classes.Select(c => new HeroSetup(c, new SimConfig().StatsFor(c).Clone())).ToArray();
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
                TestContext.Out.WriteLine($"{string.Join(", ", classes)}, trained {trained}, aims {aims}: {first.Length} of 100 runs learn one, " +
                                          $"typically at {(first.Length == 0 ? 0f : first[first.Length / 2]):0}s; {runs.Average(r => r.Techniques.Count):0.0} per run, run level {runs.Average(r => r.Level):0.0}, {runs.Count(r => r.Outcome == RunOutcome.Won)} wins");
            }
        }

        /// <summary>The card that brings the party closest to any technique it does not know.</summary>
        private static int Closest(CombatSim sim)
        {
            HeroClass[] party = sim.Heroes.Select(h => h.Class).ToArray();
            int Score(UpgradeChoice choice)
            {
                if (choice.Upgrade == null || sim.LevelOf(choice.Upgrade) >= Technique.Mastery) return 0;
                return Technique.For(party).Where(t => t.First == choice.Upgrade || t.Second == choice.Upgrade)
                    .Select(t => 1 + sim.LevelOf(t.First) + sim.LevelOf(t.Second)).DefaultIfEmpty(0).Max();
            }

            return Enumerable.Range(0, sim.Choices.Count).OrderByDescending(i => Score(sim.Choices[i])).FirstOrDefault();
        }
    }
}

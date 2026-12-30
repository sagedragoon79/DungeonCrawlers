using System;
using System.Linq;
using System.Numerics;
using System.Reflection;
using DungeonCrawlers.Sim;
using NUnit.Framework;

namespace DungeonCrawlers.Tests
{
    /// <summary>The hoard, the escape, the gate and the floors below it.</summary>
    [Parallelizable(ParallelScope.All)]
    public class EndingTests
    {
        /// <summary>A run whose boss falls almost at once, in a room without other enemies.</summary>
        private static CombatSim AfterTheBoss(DungeonKind kind = DungeonKind.Crypt, Action<SimConfig> change = null, int seed = 5)
        {
            var config = new SimConfig { FirstLevelExperience = int.MaxValue };
            Dungeon.All[(int)kind].ApplyTo(config);
            if (config.Map != null) config.Map.Sleepers = 0;
            config.BossSeconds = 1f;
            config.Boss.Health = 1f;
            config.FirstWaveSpawnsPerSecond = config.SpawnsPerSecondPerWave = 0f;
            config.EnemyDamageScale = 0f;
            change?.Invoke(config);
            var sim = new CombatSim(config, seed);
            Bots.RevealMap(sim);
            Run(sim, 60f, s => s.IsEscaping);
            Assert.That(sim.IsEscaping);
            return sim;
        }

        private static void Run(CombatSim sim, float seconds, Func<CombatSim, bool> until, Func<CombatSim, Vector2> move = null)
        {
            for (float end = sim.Time + seconds; sim.Time < end && !sim.IsOver && !until(sim);)
            {
                float before = sim.Time;
                if (sim.IsChoosing) sim.Choose(0);
                sim.Step(move?.Invoke(sim) ?? Vector2.Zero);
                if (sim.Time == before) return;
            }
        }

        private static void WalkToGate(CombatSim sim)
        {
            Run(sim, 60f, s => s.AtGate, s => Bots.Toward(s, s.GatePosition));
            Assert.That(sim.AtGate);
        }

        [Test]
        public void ShrinesStayBehindButBlessingsComeAlong()
        {
            CombatSim sim = AfterTheBoss(change: config => config.Shrines = new[]
            {
                new ShrineStats { Kind = ShrineKind.Altar, AppearsAt = 0f, ChargeSeconds = 0.1f }
            });
            Shrine altar = sim.Shrines[0];
            Run(sim, 60f, s => s.Blessings.Count > 0, s => Bots.Toward(s, altar.Position));
            Assert.That(sim.Blessings.Count, Is.EqualTo(1));

            WalkToGate(sim);
            sim.GoDeeper();
            Assert.That(sim.Shrines, Is.Empty);
            Assert.That(sim.Blessings.Count, Is.EqualTo(1));
            Run(sim, 1f, s => false);
            Assert.That(sim.Shrines, Is.Empty);
        }

        [Test]
        public void TheHoardOnlyCountsOnceThePartyIsOut()
        {
            CombatSim sim = AfterTheBoss();
            Assert.That(sim.BossesBeaten, Is.EqualTo(1));
            Assert.That(sim.Gold, Is.EqualTo(sim.Config.BossGold));
            Assert.That(sim.Hoard.Count, Is.EqualTo(sim.Config.HoardPiles));

            Run(sim, 25f, s => s.Hoard.Count <= 4 || s.AtGate, Bots.ToHoardOrGate);
            Assert.That(sim.Sack, Is.EqualTo((sim.Config.HoardPiles - sim.Hoard.Count) * sim.Config.HoardGold).And.GreaterThan(0f));
            Assert.That(sim.Gold, Is.EqualTo(sim.Config.BossGold));

            WalkToGate(sim);
            float time = sim.Time;
            sim.Step(Vector2.One);
            Assert.That(sim.Time, Is.EqualTo(time), "the run waits for a decision");
            sim.Leave();
            Assert.That(sim.Outcome, Is.EqualTo(RunOutcome.Won));
            Assert.That(sim.Gold, Is.EqualTo(sim.Config.BossGold + sim.Sack));
        }

        [Test]
        public void FallingOnTheWayOutLosesTheHoardButStillOpensTheNextDepth()
        {
            var profile = new Profile();
            var config = new SimConfig { BossSeconds = 1f, HoardReach = 99f };
            config.Boss.Health = 1f;
            CombatSim run = profile.StartRun(config, 1);
            Run(run, 60f, s => s.Sack > 0f);
            float gold = run.Gold;
            foreach (Hero hero in run.Heroes) hero.Health = 0.01f;
            config.EnemyDamageScale = 1000f;
            Run(run, 60f, s => false);

            Assert.That(run.Outcome, Is.EqualTo(RunOutcome.Lost));
            Assert.That(run.Gold, Is.LessThan(gold + run.Config.HoardGold), "only what enemies dropped");
            profile.Keep(run);
            Assert.That(profile.Data.DeepestDepth, Is.EqualTo(2));
            RunRecord record = RunRecord.Of(run, profile, DateTime.Now);
            Assert.That((record.Result, record.BossesBeaten, record.Hoard), Is.EqualTo(("Lost", 1, (int)run.Sack)));
        }

        [Test]
        public void GateAndHoardAreAlwaysWithinReach([Values] DungeonKind kind)
        {
            for (int seed = 1; seed <= 20; seed++)
            {
                CombatSim sim = AfterTheBoss(kind, seed: seed);
                Assert.That(sim.Hoard.Count, Is.EqualTo(sim.Config.HoardPiles), $"seed {seed}");
                foreach (Vector2 point in sim.Hoard.Append(sim.GatePosition))
                    Assert.That(sim.Pillars.All(p => Vector2.Distance(p.Position, point) > p.Radius + 0.9f), $"seed {seed}");
                float walk = sim.WalkTo(sim.GatePosition) / sim.Config.PartySpeed;
                Assert.That(walk, Is.InRange(2f, sim.Config.EscapeSeconds * 0.6f), $"seed {seed}");
            }
        }

        [Test]
        public void EveryDungeonIsDangerousToLinger([Values] DungeonKind kind)
        {
            CombatSim sim = AfterTheBoss(kind, c =>
            {
                c.EnemyDamageScale = 1f;
                c.EscapeSeconds = 999f;
                foreach (HeroClass heroClass in Enum.GetValues(typeof(HeroClass))) c.StatsFor(heroClass).MaxHealth *= 100f;
            });
            // They have done their part, and must not hold back what comes now.
            foreach (Hero hero in sim.Heroes) hero.Stats.Range = -10f;
            int hurt = 0;
            Run(sim, 20f, s =>
            {
                hurt += s.Events.Count(e => e.Type == SimEventType.HeroHurt);
                return false;
            });
            Assert.That(hurt, Is.GreaterThan(5));
        }

        [Test]
        public void TheGravewardenComesForThoseWhoLinger()
        {
            CombatSim sim = AfterTheBoss(change: c => c.Gravewarden.Health = 200f);
            Run(sim, sim.Config.EscapeSeconds - 1f, s => false);
            Assert.That(sim.WardenCame, Is.False);
            Run(sim, 2f, s => false);
            Assert.That(sim.WardenCame);
            Assert.That(sim.Enemies.ToArray().Count(e => e.Type == EnemyType.Gravewarden), Is.EqualTo(1));

            float sack = sim.Sack;
            Run(sim, 60f, s => s.WardenBeaten);
            Assert.That(sim.WardenBeaten);
            Assert.That(sim.Sack, Is.EqualTo(sack + sim.Config.WardenGold));
            Run(sim, 10f, s => false);
            Assert.That(sim.EnemyCount, Is.Zero, "it comes only once");
            WalkToGate(sim);
        }

        /// <summary>The Gravewarden is there and nobody can hurt it.</summary>
        private static CombatSim Hunted(Action<SimConfig> change = null)
        {
            CombatSim sim = AfterTheBoss(change: c =>
            {
                c.EscapeSeconds = 0.5f;
                c.EscapeDangerSeconds = 1000f;
                c.EnemyDamageScale = 1f;
                c.Gravewarden.Health = 1e6f;
                change?.Invoke(c);
            });
            Run(sim, 5f, s => s.WardenCame);
            return sim;
        }

        private static Enemy Warden(CombatSim sim) => sim.Enemies.ToArray().First(e => e.Type == EnemyType.Gravewarden);

        [Test]
        public void TheScytheHitsEveryoneWhoStaysInFrontOfIt([Values(Formation.Diamond, Formation.Square)] Formation formation)
        {
            CombatSim sim = Hunted(c => c.WardenTouchKills = false);
            sim.Formation = formation;
            Run(sim, 20f, s => Warden(s).Action == EnemyAction.WindUp);
            foreach (Hero hero in sim.Heroes) hero.Health = hero.Stats.MaxHealth;
            float raised = sim.Time;
            Run(sim, 5f, s => s.Events.Any(e => e.Type == SimEventType.WardenCleaved));
            Assert.That(sim.Time - raised, Is.EqualTo(sim.Config.WardenCleaveWarning).Within(0.05f));
            foreach (Hero hero in sim.Heroes) Assert.That(hero.Health, Is.LessThan(hero.Stats.MaxHealth * 0.7f), hero.Class.ToString());
            Assert.That(sim.Heroes.All(h => h.HealthLostTo(HurtBy.WardenScythe) > 0f));
        }

        [Test]
        public void WalkingAwayInTimeDodgesTheScythe()
        {
            CombatSim sim = Hunted();
            Run(sim, 20f, s => Warden(s).Action == EnemyAction.WindUp);
            // As late as a player who has to notice it first.
            Run(sim, 0.3f, s => false);
            int hurt = 0;
            Run(sim, 5f, s =>
            {
                hurt += s.Events.Count(e => e.Type == SimEventType.HeroHurt || e.Type == SimEventType.HeroDowned);
                return s.Events.Any(e => e.Type == SimEventType.WardenCleaved);
            }, s => Vector2.Normalize(s.PartyPosition - Warden(s).Position));
            Assert.That(hurt, Is.Zero);
        }

        [Test]
        public void TheTouchOfTheGravewardenKillsUnlessThatIsTurnedOff([Values] bool kills)
        {
            CombatSim sim = Hunted(c =>
            {
                c.WardenTouchKills = kills;
                c.EnemyDamageScale = 0.0001f;
            });
            Run(sim, 12f, s => s.Heroes.Any(h => h.IsDown));
            Assert.That(sim.Heroes.Any(h => h.IsDown), Is.EqualTo(kills));
            if (!kills) return;
            Hero touched = sim.Heroes.First(h => h.IsDown);
            Assert.That(touched.Falls.Last().By, Is.EqualTo(HurtBy.WardenTouch));
            Assert.That(touched.HealthLostTo(HurtBy.WardenTouch), Is.GreaterThan(1f));
        }

        [Test]
        public void EachFloorIsInTheSameDungeonAndItsBossDoublesTheSack()
        {
            CombatSim sim = AfterTheBoss(DungeonKind.Marsh, c => c.HoardReach = 99f);
            foreach (int floor in new[] { 2, 3, 4 })
            {
                WalkToGate(sim);
                float sack = sim.Sack;
                sim.Heroes[1].IsDown = true;
                Assert.That(sim.CanGoDeeper);
                (DungeonBoss last, DungeonBoss next) = (sim.Config.BossHere, sim.NextBoss);
                sim.GoDeeper();
                Assert.That((sim.Floor, sim.IsEscaping, sim.AtGate, sim.EnemyCount), Is.EqualTo((floor, false, false, 0)));
                Assert.That(sim.Config.Dungeon.Kind, Is.EqualTo(DungeonKind.Marsh));
                Assert.That(sim.Config.BossHere, Is.SameAs(next).And.Not.SameAs(last));
                Assert.That(sim.BossHealth, Is.EqualTo(-1f));
                Assert.That(sim.Heroes.All(h => !h.IsDown && h.Health >= h.Stats.MaxHealth * sim.Config.StairsHealth));

                float health = sim.Config.Boss.Health = 100f;
                float arrived = 0f, strength = 0f;
                Run(sim, 200f, s =>
                {
                    if (arrived > 0f || s.BossHealth < 0f) return s.IsEscaping;
                    arrived = s.Time - s.BossArrivesAt;
                    strength = s.Enemies.ToArray().Single(e => e.Type == EnemyType.Boss).MaxHealth;
                    return false;
                });
                Assert.That(arrived, Is.InRange(0f, 0.1f));
                Assert.That(strength, Is.EqualTo(health * MathF.Pow(sim.Config.FloorHealth, floor - 1)).Within(1f));
                Run(sim, 1f, s => s.Hoard.Count == 0);
                Assert.That(sim.Sack, Is.EqualTo(sack * 2f + sim.Config.HoardPiles * sim.Config.HoardGold));
            }

            Assert.That(sim.CanGoDeeper, Is.False);
            Assert.That(sim.ChestsSeen, Is.GreaterThan(sim.Chests.Count));
        }

        [Test]
        public void ACaptiveLeftBehindShowsUpBelowButAFreedOneDoesNot([Values] bool freed)
        {
            CombatSim sim = AfterTheBoss(change: c =>
            {
                c.Captive = new Captive(HeroClass.Bard, Race.Elf);
                c.CaptiveAppearsAt = 0f;
                c.CageLockSeconds = freed ? 0.01f : 9999f;
                c.ChestRadius = freed ? 99f : 0f;
            });
            WalkToGate(sim);
            Assert.That(sim.Cage.IsOpen, Is.EqualTo(freed));
            sim.GoDeeper();
            sim.Step(Vector2.Zero);
            Assert.That(sim.Cage.IsOpen, Is.EqualTo(freed));
            Assert.That(sim.CageIsHere, Is.EqualTo(!freed));
        }

        /// <summary>Catches a number that a dungeon changes but that would stay behind on the stairs.</summary>
        [Test]
        public void GoingDeeperChangesEverythingThatADungeonDecides([Values] DungeonKind from, [Values] DungeonKind to)
        {
            var expected = new SimConfig();
            Dungeon.All[(int)to].ApplyTo(expected);
            var config = new SimConfig();
            Dungeon.All[(int)from].ApplyTo(config);
            Dungeon.All[(int)to].ReplaceIn(config);
            foreach (FieldInfo field in typeof(SimConfig).GetFields()) AssertSame(field.GetValue(config), field.GetValue(expected), field.Name);
        }

        private static void AssertSame(object actual, object expected, string name)
        {
            if (expected is EnemyStats or HeroStats or ChestStats or ShrineStats or Bargain or MapPlan)
                foreach (FieldInfo field in expected.GetType().GetFields())
                    AssertSame(field.GetValue(actual), field.GetValue(expected), $"{name}.{field.Name}");
            else if (expected is Array list)
            {
                Assert.That(((Array)actual).Length, Is.EqualTo(list.Length), name);
                for (int i = 0; i < list.Length; i++) AssertSame(((Array)actual).GetValue(i), list.GetValue(i), $"{name}[{i}]");
            }
            else Assert.That(actual, Is.EqualTo(expected), name);
        }

        [Test, Explicit("Shows what the floors below cost and pay. Used to tune them.")]
        public void FloorReport([Values(1, 2, 3, 4)] int floors, [Values(1f, 1.4f)] float scale, [Values] bool casual)
        {
            CombatSim[] runs = Enumerable.Range(1, 40).AsParallel().Select(seed =>
            {
                var config = new SimConfig { EnemyHealthScale = scale, EnemyDamageScale = scale };
                Dungeon.All[seed % 5].ApplyTo(config);
                return casual ? Bots.PlayCasually(new CombatSim(config, seed), seed, floors)
                    : Bots.Play(Bots.Kite, seed, Formation.Diamond, null, config, 1600f, floors);
            }).ToArray();
            CombatSim[] won = runs.Where(r => r.Outcome == RunOutcome.Won).ToArray();
            TestContext.WriteLine($"FLOORS {floors} x{scale} {(casual ? "casual" : "kite  ")}: {won.Length} of 40 out, bosses " +
                                  string.Join("/", Enumerable.Range(1, floors).Select(f => runs.Count(r => r.BossesBeaten >= f))) +
                                  $", lingered {runs.Count(r => r.WardenCame)}, {runs.Average(r => r.Time):0}s, gold {runs.Average(r => r.Gold):0}, " +
                                  $"sack of winners {won.Select(r => r.Sack).DefaultIfEmpty().Average():0}, run level {runs.Average(r => r.Level):0.0}");
        }
    }
}

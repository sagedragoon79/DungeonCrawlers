using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Numerics;
using DungeonCrawlers.Sim;
using NUnit.Framework;

namespace DungeonCrawlers.Tests
{
    [Parallelizable(ParallelScope.All)]
    public class CombatSimTests
    {
        private static CombatSim QuietRoom() =>
            new CombatSim(new SimConfig { FirstWaveSpawnsPerSecond = 0f, SpawnsPerSecondPerWave = 0f }, 1);

        private static void Run(CombatSim sim, float seconds, Vector2 move = default)
        {
            for (int i = 0; i < seconds / CombatSim.StepSeconds; i++) sim.Step(move);
        }

        private static CombatSim RunUntil(CombatSim sim, Func<CombatSim, bool> done, float maxSeconds = 300f)
        {
            while (!done(sim))
            {
                Assert.That(sim.Time, Is.LessThan(maxSeconds), "the expected moment never came");
                Assert.That(sim.IsOver, Is.False, "the party fell first");
                sim.Step(Vector2.Zero);
            }

            return sim;
        }

        [Test]
        public void SameSeedAndInputGiveTheSameRun()
        {
            var first = new CombatSim(new SimConfig(), 42);
            var second = new CombatSim(new SimConfig(), 42);
            for (int i = 0; i < 3600; i++)
            {
                first.Step(Bots.Kite(first));
                second.Step(Bots.Kite(second));
            }

            Assert.That(second.Kills, Is.EqualTo(first.Kills));
            Assert.That(second.PartyPosition, Is.EqualTo(first.PartyPosition));
            Assert.That(second.Enemies.ToArray().Select(e => e.Position),
                Is.EqualTo(first.Enemies.ToArray().Select(e => e.Position)));
            Assert.That(first.Kills, Is.GreaterThan(0));
        }

        [Test]
        public void PartyMovesAtItsSpeedAndHeroesKeepUp()
        {
            CombatSim sim = QuietRoom();
            Run(sim, 2f, new Vector2(5f, 0f));

            Assert.That(sim.PartyPosition.X, Is.EqualTo(sim.Config.PartySpeed * 2f).Within(0.1f));
            foreach (Hero hero in sim.Heroes)
                Assert.That(Vector2.Distance(hero.Position, sim.PartyPosition), Is.LessThan(1.2f));
        }

        [Test]
        public void EveryoneStaysInsideTheRoom()
        {
            var sim = new CombatSim(new SimConfig(), 3) { FillRoom = true };
            Vector2 half = sim.Config.RoomHalfSize;
            for (int i = 0; i < 900; i++)
            {
                sim.Step(new Vector2(1f, 1f));
                foreach (Hero hero in sim.Heroes)
                    Assert.That(Vector2.Abs(hero.Position).X <= half.X && Vector2.Abs(hero.Position).Y <= half.Y);
                foreach (Enemy enemy in sim.Enemies)
                    Assert.That(Vector2.Abs(enemy.Position).X <= half.X && Vector2.Abs(enemy.Position).Y <= half.Y);
            }
        }

        [Test]
        public void KnightTurnsToFaceTheHordeWhileRetreating()
        {
            var sim = new CombatSim(new SimConfig { EnemyHealth = 100000f }, 8);
            RunUntil(sim, s => s.Enemies.ToArray().Any(e => Vector2.Distance(e.Position, s.PartyPosition) < 2.5f));

            Vector2 threat = Vector2.Zero;
            for (int i = 0; i < 30; i++)
            {
                threat = Vector2.Zero;
                foreach (Enemy enemy in sim.Enemies)
                {
                    Vector2 offset = enemy.Position - sim.PartyPosition;
                    float distance = offset.Length();
                    if (distance < sim.Config.ThreatRadius)
                        threat += offset / distance * (1f - distance / sim.Config.ThreatRadius);
                }

                sim.Step(threat.LengthSquared() > 0f ? -Vector2.Normalize(threat) : Vector2.Zero);
            }

            Assert.That(threat.Length(), Is.GreaterThan(0.2f), "enemies should still be close");
            var front = new Vector2(MathF.Cos(sim.Facing), MathF.Sin(sim.Facing));
            Assert.That(Vector2.Dot(front, Vector2.Normalize(threat)), Is.GreaterThan(0.5f));
        }

        [Test]
        public void EveryClassAttacksOnItsOwn()
        {
            var sim = new CombatSim(new SimConfig(), 5);
            bool sweep = false, explosion = false, pulse = false, arrow = false;
            RunUntil(sim, s =>
            {
                sweep |= s.Events.Any(e => e.Type == SimEventType.KnightSweep);
                explosion |= s.Events.Any(e => e.Type == SimEventType.WizardExplosion);
                pulse |= s.Events.Any(e => e.Type == SimEventType.ClericPulse);
                arrow |= s.Projectiles.ToArray().Any(p => p.Source == HeroClass.Ranger);
                return sweep && explosion && pulse && arrow;
            });
            Assert.That(sim.Kills, Is.GreaterThan(0));
        }

        [Test]
        public void OneArrowNeverHitsMoreThanItsPierceOrTheSameEnemyTwice()
        {
            var config = new SimConfig { EnemyHealth = 100000f, EnemyDamage = 0f };
            config.Knight.Range = config.Wizard.Range = config.Cleric.Range = -10f;
            config.Ranger.Cooldown = 3f; // longer than a projectile lives, so hits belong to one arrow
            var sim = new CombatSim(config, 6) { FillRoom = true };

            int volleys = 0;
            float cooldown = 0f;
            var hits = new List<int>();
            for (int i = 0; i < 60 * 60; i++)
            {
                sim.Step(Vector2.Zero);
                if (sim.Heroes[1].Cooldown > cooldown)
                {
                    volleys++;
                    hits.Clear();
                }

                cooldown = sim.Heroes[1].Cooldown;
                hits.AddRange(sim.Events.Where(e => e.Type == SimEventType.EnemyHit).Select(e => e.Subject));
                Assert.That(hits.Count, Is.LessThanOrEqualTo(config.Ranger.Pierce));
                Assert.That(hits, Is.Unique);
            }

            Assert.That(volleys, Is.GreaterThan(5));
        }

        [Test]
        public void StandingBesideADownedHeroRevivesThem()
        {
            CombatSim sim = QuietRoom();
            Hero wizard = sim.Heroes[2];
            wizard.IsDown = true;
            wizard.Health = 0f;

            Run(sim, sim.Config.ReviveSeconds - 0.2f);
            Assert.That(wizard.IsDown, Is.True);
            Run(sim, 0.4f);
            Assert.That(wizard.IsDown, Is.False);
            Assert.That(wizard.Health, Is.EqualTo(wizard.Stats.MaxHealth * sim.Config.ReviveHealthFraction));
        }

        [Test]
        public void WalkingAwayLosesReviveProgressAndLeavesTheHeroBehind()
        {
            CombatSim sim = QuietRoom();
            Hero wizard = sim.Heroes[2];
            wizard.IsDown = true;
            Vector2 fell = wizard.Position;
            Run(sim, 1.5f);
            Assert.That(wizard.ReviveProgress, Is.GreaterThan(0.4f));

            Run(sim, 3f, Vector2.UnitX);
            Assert.That(wizard.ReviveProgress, Is.Zero);
            Assert.That(wizard.Position, Is.EqualTo(fell));
        }

        [Test]
        public void TheRunEndsOnlyWhenAllFourAreDown()
        {
            var sim = new CombatSim(new SimConfig { EnemyDamage = 60f }, 9) { FillRoom = true };
            bool sawPartialLoss = false;
            while (!sim.IsOver && sim.Time < 120f)
            {
                sim.Step(Vector2.Zero);
                int down = sim.Heroes.Count(h => h.IsDown);
                Assert.That(sim.IsOver, Is.EqualTo(down == 4));
                sawPartialLoss |= down > 0 && down < 4;
            }

            Assert.That(sim.IsOver && sawPartialLoss);
        }

        [Test]
        public void EnemiesNeverAppearOnTopOfTheParty()
        {
            foreach (Vector2 corner in new[] { Vector2.Zero, Vector2.One, -Vector2.One, Vector2.UnitX })
            {
                var sim = new CombatSim(new SimConfig { SpawnsPerSecondPerWave = 5f }, 10);
                int highestSeen = 0;
                for (int i = 0; i < 60 * 30 && !sim.IsOver; i++)
                {
                    sim.Step(corner);
                    foreach (Enemy enemy in sim.Enemies)
                    {
                        if (enemy.Id <= highestSeen) continue;
                        Assert.That(Vector2.Distance(enemy.Position, sim.PartyPosition),
                            Is.GreaterThan(sim.Config.MinSpawnDistance - 0.1f));
                    }

                    foreach (Enemy enemy in sim.Enemies) highestSeen = Math.Max(highestSeen, enemy.Id);
                }
            }
        }

        [Test]
        public void FillRoomReachesTheEnemyTarget()
        {
            var sim = new CombatSim(new SimConfig { EnemyDamage = 0f }, 11) { FillRoom = true };
            Run(sim, 5f);
            Assert.That(sim.EnemyCount, Is.GreaterThan(190));
        }

        [Test]
        public void SnakeHeroesWalkThePathTheLeaderTook()
        {
            CombatSim sim = QuietRoom();
            sim.Formation = Formation.Snake;
            Run(sim, 2f, Vector2.UnitX);
            Run(sim, 0.4f, Vector2.UnitY);

            // The leader has turned the corner; the last hero is still on the first, horizontal leg.
            Assert.That(sim.Heroes[0].Position.Y, Is.GreaterThan(1.4f));
            Assert.That(sim.Heroes[3].Position.Y, Is.EqualTo(0f).Within(0.1f));

            Run(sim, 2f, Vector2.UnitY);
            for (int i = 1; i < 4; i++)
            {
                Vector2 step = sim.Heroes[i - 1].Position - sim.Heroes[i].Position;
                Assert.That(step.X, Is.EqualTo(0f).Within(0.1f));
                Assert.That(step.Y, Is.EqualTo(sim.Config.SnakeSpacing).Within(0.12f));
            }
        }

        [Test]
        public void SnakeClosesRanksWhenTheLeaderFalls()
        {
            CombatSim sim = QuietRoom();
            sim.Formation = Formation.Snake;
            sim.Heroes[0].IsDown = true;
            Run(sim, 2f, Vector2.UnitX);
            Assert.That(Vector2.Distance(sim.Heroes[1].Position, sim.PartyPosition), Is.LessThan(0.1f));
        }

        [Test]
        public void FormationCanChangeMidRun()
        {
            CombatSim sim = QuietRoom();
            foreach (Formation formation in new[] { Formation.Snake, Formation.Square, Formation.Diamond })
            {
                sim.Formation = formation;
                Run(sim, 1f, Vector2.UnitX);
                Run(sim, 1f);
                var spots = sim.Heroes.Select(h => h.Position).ToArray();
                for (int a = 0; a < 4; a++)
                for (int b = a + 1; b < 4; b++)
                    Assert.That(Vector2.Distance(spots[a], spots[b]), Is.GreaterThan(0.8f), formation.ToString());
            }
        }

        [TestCase(Formation.Diamond)]
        [TestCase(Formation.Square)]
        [TestCase(Formation.Snake)]
        public void MovingWellLastsLongerThanStandingStill(Formation formation)
        {
            float still = MedianSurvival(Bots.StandStill, formation);
            float kite = MedianSurvival(Bots.Kite, formation);

            Assert.That(still, Is.InRange(60f, 240f), "standing still should lose, but not at once");
            Assert.That(kite, Is.InRange(still * 1.3f, 720f), "moving should clearly help, but not win forever");
        }

        private static float MedianSurvival(Func<CombatSim, Vector2> bot, Formation formation)
        {
            float[] times = Enumerable.Range(1, 9).AsParallel()
                .Select(seed => Bots.Survive(bot, seed, 900f, formation))
                .OrderBy(t => t).ToArray();
            TestContext.Out.WriteLine($"{formation}: {string.Join(" ", times.Select(t => $"{t:0}"))}");
            return times[4];
        }

        [Test]
        public void AFullRoomIsCheapToSimulate()
        {
            var sim = new CombatSim(new SimConfig { EnemyDamage = 0f }, 12) { FillRoom = true };
            Run(sim, 5f);
            var watch = Stopwatch.StartNew();
            Run(sim, 10f);
            double perStep = watch.Elapsed.TotalMilliseconds / 600;
            TestContext.Out.WriteLine($"{perStep:0.000} ms per step with {sim.EnemyCount} enemies");
            Assert.That(perStep, Is.LessThan(2.0));
        }
    }
}

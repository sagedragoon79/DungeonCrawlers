using System;
using System.Linq;
using System.Numerics;
using DungeonCrawlers.Sim;
using NUnit.Framework;

namespace DungeonCrawlers.Tests
{
    [Parallelizable(ParallelScope.All)]
    public class ScootTests
    {
        private static CombatSim QuietRoom() => new CombatSim(new SimConfig
        {
            IsOneRoom = true, FirstWaveSpawnsPerSecond = 0f, SpawnsPerSecondPerWave = 0f, BossSeconds = 9999f, RoomHalfSize = new Vector2(200f, 50f)
        }, 1);

        /// <summary>Returns how far the party came.</summary>
        private static float Walk(CombatSim sim, float seconds, Vector2 move, Action<CombatSim> check = null)
        {
            Vector2 from = sim.PartyPosition;
            for (int i = 0; i < MathF.Round(seconds / CombatSim.StepSeconds); i++)
            {
                sim.Step(move);
                check?.Invoke(sim);
            }

            return Vector2.Distance(from, sim.PartyPosition);
        }

        [Test]
        public void ThePartyRunsFasterForAMomentAndThenWaits()
        {
            CombatSim sim = QuietRoom();
            SimConfig c = sim.Config;
            sim.RequestScoot();
            sim.Step(Vector2.UnitX);
            Assert.That(sim.Events.Count(e => e.Type == SimEventType.Scooted), Is.EqualTo(1));
            Assert.That(sim.IsScooting);

            float burst = Walk(sim, c.ScootSeconds - 2f * CombatSim.StepSeconds, Vector2.UnitX);
            Assert.That(burst, Is.EqualTo(c.PartySpeed * c.ScootSpeed * c.ScootSeconds).Within(0.3f));
            Walk(sim, 0.1f, Vector2.UnitX);
            Assert.That(Walk(sim, 1f, Vector2.UnitX), Is.EqualTo(c.PartySpeed).Within(0.05f));

            sim.RequestScoot();
            Walk(sim, 1f, Vector2.UnitX);
            Assert.That(sim.Scoots, Is.EqualTo(1), "it was not ready");
            Walk(sim, c.ScootCooldown - sim.Config.ScootSeconds - 2f, Vector2.UnitX);
            Assert.That(sim.ScootReady);
            Assert.That(sim.Scoots, Is.EqualTo(1), "an early press must not be kept");
            sim.RequestScoot();
            sim.Step(Vector2.UnitX);
            Assert.That(sim.Scoots, Is.EqualTo(2));
        }

        [TestCase(Formation.Diamond)]
        [TestCase(Formation.Square)]
        [TestCase(Formation.Snake)]
        public void NobodyFallsBehind(Formation formation)
        {
            CombatSim sim = QuietRoom();
            sim.Formation = formation;
            Walk(sim, 1f, Vector2.UnitX);
            float usual = sim.Heroes.Max(h => Vector2.Distance(h.Position, sim.PartyPosition));
            sim.RequestScoot();
            Walk(sim, sim.Config.ScootSeconds, Vector2.UnitX, s =>
                Assert.That(s.Heroes.Max(h => Vector2.Distance(h.Position, s.PartyPosition)), Is.LessThan(usual + 0.5f)));
        }

        [Test]
        public void APressIsNotWastedOnAPartyThatStandsStill()
        {
            CombatSim sim = QuietRoom();
            sim.RequestScoot();
            Walk(sim, 0.2f, Vector2.Zero);
            Assert.That(sim.ScootReady);
            sim.Step(Vector2.UnitY);
            Assert.That(sim.IsScooting, "it starts with the first step");

            CombatSim idle = QuietRoom();
            idle.RequestScoot();
            Walk(idle, idle.Config.ScootPatience + 0.1f, Vector2.Zero);
            Walk(idle, 1f, Vector2.UnitY);
            Assert.That(idle.Scoots, Is.Zero);
            Assert.That(idle.ScootReady);
        }

        [Test]
        public void WallsStillStopTheParty()
        {
            foreach (int seed in Enumerable.Range(1, 6))
            {
                var config = new SimConfig();
                Dungeon.All[seed % 5].ApplyTo(config);
                (config.FirstWaveSpawnsPerSecond, config.SpawnsPerSecondPerWave, config.BossSeconds, config.ScootCooldown) = (0f, 0f, 9999f, 0f);
                config.Shrines = Array.Empty<ShrineStats>();
                var sim = new CombatSim(config, seed);
                for (int i = 0; i < 1800; i++)
                {
                    if (sim.IsChoosing) sim.Choose(0);
                    sim.RequestScoot();
                    sim.Step(new Vector2(MathF.Cos(i * 0.01f * seed), MathF.Sin(i * 0.017f)));
                    Assert.That(sim.Map.Fits(sim.PartyPosition, sim.PartyPosition, 0.3f), $"seed {seed}, step {i}");
                    Assert.That(sim.Map.Fits(sim.PreviousPartyPosition, sim.PartyPosition, 0.1f), $"seed {seed}, step {i}: through a wall");
                }

                Assert.That(sim.Scoots, Is.GreaterThan(5));
            }
        }
    }
}

using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using DungeonCrawlers.Sim;
using NUnit.Framework;

namespace DungeonCrawlers.Tests
{
    /// <summary>Standing in a marked attack has to be a real mistake, and stepping out of it has to be enough.</summary>
    public class DangerTests
    {
        /// <summary>The damage of one hit, before the scales of the depth and what a hero blocks.</summary>
        private static IEnumerable<(string Name, float Damage)> MarkedAttacks(SimConfig c) => new[]
        {
            ("charge", c.BossChargeDamage), ("boss eruption", c.BossEruptionDamage), ("ring", c.BossRingDamage), ("fire line", c.FireLineDamage),
            ("surfacing", c.BossSurfaceDamage), ("boss shot", c.BossShotDamage), ("boss pool 1 s", c.BossPoolDamage * 2f), ("boss bite", c.Boss.Damage),
            ("eruption", c.EruptionDamage), ("trap", c.TrapDamage), ("scythe", c.WardenCleaveDamage), ("ember", c.Ember.Damage), ("boar", c.Boar.Damage), ("imp", c.Imp.Damage),
            ("brute bite", c.Brute.Damage), ("skeleton bite", c.Skeleton.Damage)
        };

        private static string Describe(CombatSim sim) => string.Join(", ", MarkedAttacks(sim.Config).Select(a => $"{a.Name} " +
            string.Join("/", sim.Heroes.Select(h => $"{100f * a.Damage * sim.Config.EnemyDamageScale * (a.Name.EndsWith("bite") ? 1f : sim.Config.MarkedDamageScale) * h.Stats.DamageTaken * (1f - h.Stats.Resistance.Physical) / h.Stats.MaxHealth:0}"))));

        [Test]
        public void OneMarkedBossAttackTakesALargeShareOfAnyHero([Values] HeroClass heroClass)
        {
            var config = new SimConfig();
            HeroStats stats = config.StatsFor(heroClass);
            float Share(float damage) => damage * stats.DamageTaken / stats.MaxHealth;
            float[] areas = { config.BossEruptionDamage, config.BossRingDamage, config.FireLineDamage, config.BossSurfaceDamage };
            TestContext.WriteLine($"{heroClass}: charge {Share(config.BossChargeDamage):P0}, areas {Share(areas.Min()):P0} to {Share(areas.Max()):P0}, scythe {Share(config.WardenCleaveDamage):P0}");
            // Tanks are here to survive two or three.
            bool isTank = stats.MaxHealth >= 150f;
            Assert.That(Share(config.BossChargeDamage), Is.InRange(isTank ? 0.33f : 0.5f, 0.8f));
            Assert.That(areas.Min(d => Share(d)), Is.GreaterThan(isTank ? 0.2f : 0.35f));
        }

        [Test]
        public void MarkedAttacksKeepTheirShareOnTheWayDown()
        {
            // Bots with this much health, armor included, have usually got to these depths, see HitReport.
            foreach ((int depth, float wizard) in new[] { (1, 90f), (5, 191f), (9, 303f), (12, 385f), (14, 435f) })
            {
                var config = new SimConfig();
                Depths.ApplyTo(config, Dungeon.All[(depth - 1) % Dungeon.All.Count], depth);
                float share = config.BossChargeDamage * config.EnemyDamageScale * config.MarkedDamageScale / wizard;
                TestContext.WriteLine($"depth {depth}: {share:P0}");
                Assert.That(share, Is.InRange(0.5f, 0.95f), $"depth {depth}");
            }
        }

        [Test]
        public void StandingInFrontOfTheFirstBossIsAMistake()
        {
            const int runs = 60;
            int Wins(Style style) => Enumerable.Range(1, runs).AsParallel().Count(seed => Play(Dungeon.Crypt, seed, style).BossesBeaten > 0);
            int moving = Wins(Style.Dodges), standing = Wins(Style.StandsAtBoss);
            TestContext.WriteLine($"{moving} and {standing} of {runs}");
            Assert.That(moving, Is.GreaterThan(runs * 0.75f));
            Assert.That(standing, Is.LessThan(runs * 0.7f));
        }

        [Test, Explicit("Prints what one hit takes from the starting party, in percent of full health, on the way down.")]
        public void HitReport()
        {
            var profile = new Profile();
            for (int i = 1; i <= 40; i++)
            {
                CombatSim run = profile.StartRun(new SimConfig(), 100 + i);
                string start = $"depth {run.Config.Depth}, levels {string.Join("/", profile.Party.Select(h => h.Level))}, health {string.Join("/", run.Heroes.Select(h => $"{h.Stats.MaxHealth:0}"))}\n    start: {Describe(run)}";
                Bots.PlayCasually(run, i);
                TestContext.WriteLine($"run {i} {run.Outcome} at {run.Time:0}: {start}");
                if (i % 4 == 1) TestContext.WriteLine($"    end:   {Describe(run)}");
                profile.Keep(run);
                if (run.Outcome == RunOutcome.Won) profile.ChangeDepth(1);
                ProfileTests.SpendEverything(profile);
            }
        }

        /// <summary>How a player treats marked attacks.</summary>
        public enum Style
        {
            Dodges,
            Ignores,

            /// <summary>Plays well until the boss comes, and then does not take one more step.</summary>
            StandsAtBoss
        }

        private static CombatSim Play(Dungeon dungeon, int seed, Style style, Action<CombatSim> watch = null, float maxSeconds = 400f, int boss = 0)
        {
            var config = new SimConfig { BossIndex = boss };
            dungeon.ApplyTo(config);
            // The way the game starts: abilities go off by themselves.
            var sim = new CombatSim(config, seed) { AutoCast = true };
            var random = new Random(seed);
            Vector2 move = Vector2.Zero;
            for (int step = 0; !sim.IsOver && sim.Time < maxSeconds; step++)
            {
                if (sim.IsChoosing) sim.Choose(random.Next(sim.Offer != null ? sim.Offer.Blessings.Count : sim.Choices.Count));
                Bots.DecideAtGate(sim);
                if (step % 12 == 0) move = style == Style.StandsAtBoss && sim.BossHealth > 0f ? Vector2.Zero : style == Style.Dodges ? Bots.Kite(sim) : Bots.Careless(sim);
                sim.Step(move);
                watch?.Invoke(sim);
            }

            return sim;
        }

        [Test, Explicit("Compares players who step out of marked attacks with ones who do not.")]
        public void CarelessReport()
        {
            const int runs = 60;
            foreach (Dungeon dungeon in Dungeon.All)
            for (int boss = 0; boss < dungeon.Bosses.Count; boss++)
            foreach (Style style in (Style[])Enum.GetValues(typeof(Style)))
            {
                var fights = new (float Seconds, float Lost, int Falls)[runs + 1];
                CombatSim[] sims = Enumerable.Range(1, runs).AsParallel().Select(seed =>
                {
                    float before = 1f;
                    return Play(dungeon, seed, style, s =>
                    {
                        float now = s.Heroes.Sum(h => h.Health / h.Stats.MaxHealth);
                        if (s.BossHealth > 0f)
                        {
                            fights[seed].Seconds += CombatSim.StepSeconds;
                            fights[seed].Lost += MathF.Max(0f, before - now) / 4f;
                            fights[seed].Falls += s.Events.Count(e => e.Type == SimEventType.HeroDowned);
                        }

                        before = now;
                    }, boss: boss);
                }).ToArray();
                TestContext.WriteLine($"{dungeon.Bosses[boss].Name,-19} {style,-12}: met the boss {100 * sims.Count(s => s.BossHealth >= 0f) / runs,3}%, beat it {100 * sims.Count(s => s.BossesBeaten > 0) / runs,3}%, " +
                                      $"won {100 * sims.Count(s => s.Outcome == RunOutcome.Won) / runs,3}%, fallen {sims.Average(s => s.HeroesFallen):0.0}; boss fight {fights.Average(f => f.Seconds):0} s, lost {fights.Average(f => f.Lost):0.0} healths, {fights.Average(f => f.Falls):0.0} fell");
            }
        }
    }
}

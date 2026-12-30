using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using DungeonCrawlers.Sim;
using NUnit.Framework;

namespace DungeonCrawlers.Tests
{
    [Parallelizable(ParallelScope.All)]
    public class DungeonTests
    {
        private static readonly HeroClass[] Standard = { HeroClass.Paladin, HeroClass.Ranger, HeroClass.Wizard, HeroClass.Cleric };

        private static SimConfig ConfigFor(DungeonKind kind, float scale = 1f, int boss = 0)
        {
            var config = new SimConfig { EnemyHealthScale = scale, EnemyDamageScale = scale, BossIndex = boss };
            Dungeon.All[(int)kind].ApplyTo(config);
            return config;
        }

        /// <summary>One kind of enemy, no boss, and heroes who neither attack nor choose upgrades.</summary>
        private static CombatSim OnlyEnemy(EnemyType type, Action<SimConfig> change = null)
        {
            var config = new SimConfig
            {
                BossSeconds = 9999f, FirstLevelExperience = int.MaxValue, HeroExperienceScale = 0f,
                Spawns = new[] { new SpawnRule(type, 1, 1f) }
            };
            foreach (HeroClass heroClass in Standard)
            {
                config.StatsFor(heroClass).Range = -10f;
                config.StatsFor(heroClass).Auto = AutoAbility.None;
            }

            change?.Invoke(config);
            return new CombatSim(config, 4);
        }

        private static bool Within(CombatSim sim, float seconds, Func<CombatSim, bool> happened)
        {
            for (int i = 0; i < seconds * 60f && !sim.IsOver; i++)
            {
                if (sim.IsChoosing) sim.Choose(0);
                sim.Step(Vector2.Zero);
                if (happened(sim)) return true;
            }

            return false;
        }

        [Test]
        public void OnlyLaterStagesHaveChampions()
        {
            Assert.That(Dungeon.All.Select(d => (int)d.Kind), Is.EqualTo(Enumerable.Range(0, Dungeon.All.Count)));
            for (int depth = 1; depth <= Depths.Max; depth++)
            {
                var config = new SimConfig();
                Depths.ApplyTo(config, Dungeon.All[(depth - 1) % Dungeon.All.Count], depth);
                Assert.That(config.Dungeon, Is.SameAs(Dungeon.All[(depth - 1) % 5]));
                Assert.That(config.ChampionChance > 0f, Is.EqualTo(depth > 5));
                Assert.That(config.BossRageBelow > 0f, Is.EqualTo(depth > 5));
            }
        }

        [Test]
        public void PillarsLeaveRoomToWalkAndNobodyStandsInside([Values] DungeonKind kind)
        {
            var layouts = new HashSet<Vector2>();
            for (int seed = 1; seed <= 5; seed++)
            {
                SimConfig config = ConfigFor(kind);
                config.FirstLevelExperience = int.MaxValue;
                config.EnemyDamageScale = 0f;
                var sim = new CombatSim(config, seed) { FillRoom = true };
                Assert.That(sim.Pillars.Count > 0, Is.EqualTo(config.PillarCount > 0));
                if (sim.Pillars.Count > 0) layouts.Add(sim.Pillars[0].Position);
                for (int i = 0; i < 900; i++)
                {
                    sim.Step(Vector2.One);
                    foreach (Pillar pillar in sim.Pillars)
                    {
                        foreach (Hero hero in sim.Heroes)
                            Assert.That(Vector2.Distance(hero.Position, pillar.Position), Is.GreaterThan(pillar.Radius));
                        foreach (Enemy enemy in sim.Enemies)
                            if (!config.StatsFor(enemy.Type).Flies)
                                Assert.That(Vector2.Distance(enemy.Position, pillar.Position), Is.GreaterThan(pillar.Radius));
                    }

                    foreach (Enemy enemy in sim.Enemies)
                        Assert.That(MathF.Abs(enemy.Position.X) <= config.RoomHalfSize.X && MathF.Abs(enemy.Position.Y) <= config.RoomHalfSize.Y);
                }
            }

            if (kind != DungeonKind.Crypt) Assert.That(layouts.Count, Is.EqualTo(5), "every run should look different");
        }

        [Test]
        public void ChestsAndPickupsStayClearOfPillars([Values] DungeonKind kind)
        {
            for (int seed = 1; seed <= 20; seed++)
            {
                SimConfig config = ConfigFor(kind);
                config.EnemyDamageScale = 0f;
                config.BossSeconds = 9999f;
                var sim = new CombatSim(config, seed) { AutoCast = true };
                Bots.RevealMap(sim);
                Within(sim, config.Chests.Max(c => c.AppearsAt) + 1f, s =>
                {
                    foreach (Pickup pickup in s.Pickups)
                        if (!pickup.IsPulled) Assert.That(s.Pillars.All(p => Vector2.Distance(p.Position, pickup.Position) > p.Radius));
                    return false;
                });
                Assert.That(sim.Chests.Count, Is.EqualTo(config.Chests.Length));
                foreach (Chest chest in sim.Chests)
                    Assert.That(sim.Pillars.All(p => Vector2.Distance(p.Position, chest.Position) > p.Radius + 1.4f), $"seed {seed}");
            }
        }

        [Test]
        public void EnemiesFindTheirWayAroundPillars()
        {
            CombatSim sim = OnlyEnemy(EnemyType.Skeleton, c =>
            {
                c.PillarCount = 12;
                c.EnemyDamageScale = 0f;
                c.FirstWaveSpawnsPerSecond = 10f;
                c.SpawnsPerSecondPerWave = -10f;
                c.WaveSeconds = 2f;
            });
            Within(sim, 25f, s => false);
            Assert.That(sim.EnemyCount, Is.GreaterThan(10));
            foreach (Enemy enemy in sim.Enemies)
                Assert.That(Vector2.Distance(enemy.Position, sim.PartyPosition), Is.LessThan(5f));
        }

        [Test]
        public void EveryDungeonSendsAllItsEnemiesAndItsBossUsesAllItsMoves([Values] DungeonKind kind, [Values(0, 1)] int boss)
        {
            SimConfig config = ConfigFor(kind, 1f, boss);
            config.EnemyDamageScale = 0f;
            config.BossSeconds = 110f;
            config.Boss.Health = 1e9f;
            config.BossChangesBelow = 0f;
            var sim = new CombatSim(config, 2) { AutoCast = true };
            var seen = new HashSet<EnemyType>();
            var actions = new HashSet<BossAction>();
            bool eruption = false, pool = false, blink = false;
            Within(sim, 160f, s =>
            {
                foreach (Enemy enemy in s.Enemies) seen.Add(enemy.Type);
                actions.Add(s.BossAction);
                eruption |= s.BossHealth > 0f && s.Hazards.ToArray().Any(h => h.Type == HazardType.Eruption);
                pool |= s.BossHealth > 0f && s.Hazards.ToArray().Any(h => h.Type == HazardType.Pool);
                blink |= s.Events.Any(e => e.Type == SimEventType.BossBlinked);
                return false;
            });

            Assert.That(seen, Is.SupersetOf(config.Spawns.Select(s => s.Type)));
            Assert.That(seen, Does.Contain(EnemyType.Boss).And.Contain(config.BossSummon));
            foreach (BossMove move in config.BossMoves)
            {
                bool used = move switch
                {
                    BossMove.Burst => actions.Contains(BossAction.WarnBurst),
                    BossMove.Charge => actions.Contains(BossAction.Charge),
                    BossMove.Fan => actions.Contains(BossAction.WarnFan),
                    BossMove.Spiral => actions.Contains(BossAction.Spiral),
                    BossMove.Eruptions => eruption,
                    BossMove.Pools => pool,
                    BossMove.Blink => blink,
                    _ => true
                };
                Assert.That(used, move.ToString());
            }
        }

        [Test]
        public void WebsSlowThePartyForAWhile()
        {
            CombatSim sim = OnlyEnemy(EnemyType.Webspinner);
            Assert.That(Within(sim, 60f, s => s.WebTime > 0f));
            Vector2 before = sim.PartyPosition;
            sim.Step(Vector2.UnitX);
            Assert.That((sim.PartyPosition - before).Length(),
                Is.EqualTo(sim.Config.PartySpeed * sim.Config.WebbedSpeed * CombatSim.StepSeconds).Within(0.001f));
        }

        [TestCase(EnemyType.Imp)]
        [TestCase(EnemyType.Ember)]
        [TestCase(EnemyType.Boar)]
        public void NewAttacksWarnFirstAndThenHurt(EnemyType type)
        {
            CombatSim sim = OnlyEnemy(type);
            float warnedAt = -1f;
            bool hurt = Within(sim, 60f, s =>
            {
                bool warns = s.Hazards.Length > 0 || s.Enemies.ToArray().Any(e => e.Action == EnemyAction.WindUp);
                if (warns && warnedAt < 0f) warnedAt = s.Time;
                return s.Events.Any(e => e.Type == SimEventType.HeroHurt);
            });
            Assert.That(hurt);
            Assert.That(warnedAt, Is.GreaterThan(0f));
            Assert.That(sim.Time - warnedAt, Is.GreaterThan(sim.Config.WindUpSeconds - 0.05f));
        }

        [Test]
        public void SporecapsLeaveAPoolThatDriesUp()
        {
            CombatSim sim = OnlyEnemy(EnemyType.Sporecap, c =>
            {
                c.Paladin = new SimConfig().Paladin;
                c.EnemyHealthScale = 0.01f;
                c.EnemyDamageScale = 0f;
                c.WaveSeconds = 3f;
                c.SpawnsPerSecondPerWave = -5f;
            });
            Assert.That(Within(sim, 30f, s => s.Hazards.Length > 0));
            Assert.That(Within(sim, 30f, s => s.Hazards.Length == 0));
        }

        [Test]
        public void ShamansHealWoundedEnemies()
        {
            CombatSim sim = OnlyEnemy(EnemyType.WitchDoctor, c =>
            {
                c.EnemyHealthScale = 100f;
                c.EnemyDamageScale = 0f;
                c.Ranger = new SimConfig().Ranger;
            });
            Assert.That(Within(sim, 60f, s => s.Events.Any(e => e.Type == SimEventType.EnemiesHealed)));
        }

        [Test]
        public void NecromancersRaiseSkeletons()
        {
            CombatSim sim = OnlyEnemy(EnemyType.Necromancer);
            Assert.That(Within(sim, 60f, s => s.Enemies.ToArray().Any(e => e.Type == EnemyType.Skeleton)));
        }

        [Test]
        public void ShieldsStopArrowsButNotBlades()
        {
            float FirstHit(HeroClass heroClass)
            {
                CombatSim sim = OnlyEnemy(EnemyType.Shieldbearer, c =>
                {
                    c.EnemyDamageScale = 0f;
                    c.EnemyHealthGrowthPerWave = 0f;
                    if (heroClass == HeroClass.Ranger) c.Ranger = new SimConfig().Ranger;
                    else c.Fighter = new SimConfig { Fighter = { ThrowRange = 0f } }.Fighter;
                });
                if (heroClass == HeroClass.Fighter)
                    sim = new CombatSim(sim.Config, 4, new[] { HeroClass.Fighter, HeroClass.Paladin, HeroClass.Paladin, HeroClass.Paladin });
                Assert.That(Within(sim, 60f, s => s.Heroes.Any(h => h.DamageDealt > 0f)));
                return sim.Heroes.Max(h => h.DamageDealt);
            }

            var config = new SimConfig();
            Assert.That(FirstHit(HeroClass.Ranger), Is.EqualTo(config.Ranger.Damage * config.Shieldbearer.ShotDamageTaken).Within(0.01f));
            Assert.That(FirstHit(HeroClass.Fighter), Is.EqualTo(config.Fighter.Damage).Within(0.01f));
        }

        [Test]
        public void ChampionsStandOutAndPayMore()
        {
            CombatSim sim = OnlyEnemy(EnemyType.Skeleton, c =>
            {
                c.ChampionChance = 1f;
                c.EnemyHealthGrowthPerWave = 0f;
            });
            Within(sim, 20f, s => false);
            Enemy[] enemies = sim.Enemies.ToArray();
            Assert.That(enemies.Select(e => e.Trait).Distinct(),
                Is.EquivalentTo(new[] { ChampionTrait.Giant, ChampionTrait.Swift, ChampionTrait.Volatile }));
            Assert.That(enemies.Select(e => e.MaxHealth), Is.All.EqualTo(sim.Config.Skeleton.Health * sim.Config.ChampionHealth));
        }

        [Test]
        public void AnAngryBossAttacksMoreOften()
        {
            float SecondsBetweenAttacks(float rageBelow)
            {
                var config = new SimConfig { BossSeconds = 1f, BossRageBelow = rageBelow, EnemyDamageScale = 0f, FirstLevelExperience = int.MaxValue };
                config.Boss.Health = 1e6f;
                var sim = new CombatSim(config, 3);
                int attacks = 0;
                Within(sim, 60f, s =>
                {
                    attacks += s.Events.Count(e => e.Type == SimEventType.BossWarnBurst);
                    return false;
                });
                return 60f / attacks;
            }

            // Hurt at the very first scratch, compared with never.
            Assert.That(SecondsBetweenAttacks(0.9999f), Is.LessThan(SecondsBetweenAttacks(0f) * 0.85f));
        }

        [Test]
        public void EveryDungeonIsWinnableButNotByStandingStill([Values] DungeonKind kind)
        {
            int Wins(Func<CombatSim, Vector2> bot, int runs) => Enumerable.Range(1, runs).AsParallel()
                .Count(seed => Bots.Play(bot, seed, Formation.Diamond, null, ConfigFor(kind)).Outcome == RunOutcome.Won);
            // The marsh is the hardest: over 120 seeds this bot wins about 60% there. Fewer runs would mostly measure luck.
            Assert.That(Wins(Bots.Kite, 40), Is.GreaterThan(19));
            Assert.That(Wins(Bots.StandStill, 20), Is.LessThan(5));
        }

        [Test, Explicit("Compares the difficulty and rewards of the dungeons. Used to tune them.")]
        public void DungeonReport()
        {
            var bots = new (string Name, Func<CombatSim, Vector2> Bot)[] { ("kite", Bots.Kite), ("away", Bots.KeepAway) };
            foreach (Dungeon dungeon in Dungeon.All)
            {
                foreach (float scale in new[] { 1f, 1.4f })
                {
                    foreach ((string name, Func<CombatSim, Vector2> bot) in bots)
                        Report($"{dungeon.Name,-15} x{scale} {name,-6}", seed => Bots.Play(bot, seed, Formation.Diamond, null, ConfigFor(dungeon.Kind, scale)));
                }

                Report($"{dungeon.Name,-15} x1 casual", seed => Bots.PlayCasually(new CombatSim(ConfigFor(dungeon.Kind), seed), seed));
            }

            foreach (int round in new[] { 0, 1, 3 })
            {
                var deep = new SimConfig();
                Depths.ApplyTo(deep, Dungeon.All[(1 + round * Dungeon.All.Count - 1) % Dungeon.All.Count], 1 + round * Dungeon.All.Count);
                Report($"Crypt, round {round + 1}, x1.4 kite", seed => Bots.Play(Bots.Kite, seed, Formation.Diamond, null, new SimConfig
                {
                    EnemyHealthScale = 1.4f, EnemyDamageScale = 1.4f, ChampionChance = deep.ChampionChance, BossRageBelow = deep.BossRageBelow
                }));
            }
        }

        private static void Report(string label, Func<int, CombatSim> play)
        {
            CombatSim[] runs = Enumerable.Range(1, 40).AsParallel().Select(play).ToArray();
            CombatSim[] won = runs.Where(r => r.Outcome == RunOutcome.Won).ToArray();
            TestContext.WriteLine($"{label}: {won.Length} of 40 won, {runs.Count(r => r.BossHealth >= 0f)} met the boss, " +
                                  $"{runs.Count(r => r.BossesBeaten > 0)} beat it, {runs.Count(r => r.WardenCame)} lingered, hoard {won.Select(r => r.Sack).DefaultIfEmpty().Average():0}, " +
                                  $"{runs.Average(r => r.Time):0}s, boss took {won.Select(r => r.Time - 180f).DefaultIfEmpty().Average():0}s, " +
                                  $"gold {runs.Average(r => r.Gold):0}, winners {won.Select(r => r.Gold).DefaultIfEmpty().Average():0}, " +
                                  $"run level {runs.Average(r => r.Level):0.0}");
        }
    }
}

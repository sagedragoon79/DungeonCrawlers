using System;
using System.Linq;
using System.Numerics;
using DungeonCrawlers.Sim;
using NUnit.Framework;

namespace DungeonCrawlers.Tests
{
    /// <summary>The ten enemies that wait from depths 6 and 16 on.</summary>
    [Parallelizable(ParallelScope.All)]
    public class DeeperEnemyTests
    {
        private static readonly HeroClass[] Standard = { HeroClass.Paladin, HeroClass.Ranger, HeroClass.Wizard, HeroClass.Cleric };

        /// <summary>An empty room, and heroes who do nothing at all.</summary>
        private static CombatSim Empty(Action<SimConfig> change = null)
        {
            var config = new SimConfig
            {
                BossSeconds = 9999f, FirstLevelExperience = int.MaxValue, HeroExperienceScale = 0f, PillarCount = 0,
                FirstWaveSpawnsPerSecond = 0f, SpawnsPerSecondPerWave = 0f
            };
            foreach (HeroClass heroClass in Standard)
            {
                config.StatsFor(heroClass).Range = -10f;
                config.StatsFor(heroClass).Auto = AutoAbility.None;
            }

            change?.Invoke(config);
            return new CombatSim(config, 4);
        }

        private static CombatSim With(EnemyType type, float distance = 3f, Action<SimConfig> change = null)
        {
            CombatSim sim = Empty(change);
            sim.AddEnemy(type, sim.PartyPosition + new Vector2(distance, 0f));
            return sim;
        }

        private static bool Within(CombatSim sim, float seconds, Func<CombatSim, bool> happened)
        {
            for (int i = 0; i < seconds * 60f && !sim.IsOver; i++)
            {
                sim.Step(Vector2.Zero);
                if (happened(sim)) return true;
            }

            return false;
        }

        private static bool IsHurt(CombatSim sim) => sim.Events.Any(e => e.Type == SimEventType.HeroHurt);
        private static int Count(CombatSim sim, EnemyType type) => sim.Enemies.ToArray().Count(e => e.Type == type);

        [Test]
        public void EachDungeonHasOneNewEnemyFromDepthSixAndOneMoreFromSixteen()
        {
            foreach (Dungeon dungeon in Dungeon.All)
            {
                SimConfig At(int depth)
                {
                    var config = new SimConfig { Depth = depth };
                    dungeon.ApplyTo(config);
                    return config;
                }

                EnemyType[] Deeper(int depth) => At(depth).Spawns.Select(s => s.Type).Except(At(1).Spawns.Select(s => s.Type)).ToArray();
                Assert.That(Deeper(5), Is.Empty);
                Assert.That(Deeper(6), Is.EqualTo(new[] { dungeon.Deeper[0].Type }));
                Assert.That(Deeper(15), Is.EqualTo(new[] { dungeon.Deeper[0].Type }));
                Assert.That(Deeper(16), Is.EqualTo(dungeon.Deeper.Select(d => d.Type)));
                Assert.That(At(16).Map.Sleepers, Is.GreaterThan(At(15).Map.Sleepers));

                SimConfig below = At(16);
                Dungeon.Crypt.ReplaceIn(below);
                Assert.That(below.Spawns.Select(s => s.Type), Does.Contain(EnemyType.Ghoul).And.Contain(EnemyType.Banshee), "stairs");
            }

            Assert.That(Dungeon.All.SelectMany(d => d.Deeper).Select(d => d.Type).Distinct().Count(), Is.EqualTo(10));
        }

        [Test]
        public void StairsLeadToWhatWaitsAtTheirDepth()
        {
            var config = new SimConfig();
            Depths.ApplyTo(config, Dungeon.Crypt, 5);
            EnemyType newcomer = Dungeon.Crypt.Deeper[0].Type;
            Assert.That(config.Spawns.Select(s => s.Type), Does.Not.Contain(newcomer));
            Dungeon.Crypt.ReplaceIn(config, 1);
            Assert.That(config.Spawns.Select(s => s.Type), Does.Contain(newcomer));
            Assert.That(config.Depth, Is.EqualTo(5), "the run still counts from where it began");
        }

        [Test]
        public void TheOldestPlacesAreLargerAndHarderMixed([Values] DungeonKind kind)
        {
            Dungeon dungeon = Dungeon.All[(int)kind];
            SimConfig At(int depth)
            {
                var config = new SimConfig { Depth = depth };
                dungeon.ApplyTo(config);
                return config;
            }

            // Not depth 20, whose map is drawn by hand.
            SimConfig above = At(19), oldest = At(21);
            Assert.That(oldest.Map.MostRooms, Is.GreaterThan(above.Map.MostRooms));
            foreach (SpawnRule rule in dungeon.Deeper)
                Assert.That(oldest.Spawns.Single(s => s.Type == rule.Type).Weight, Is.GreaterThan(above.Spawns.Single(s => s.Type == rule.Type).Weight));

            float Rooms(SimConfig config) => Enumerable.Range(1, 12)
                .Average(seed => (float)new CombatSim(config, seed).Map.Rooms.Count);
            Assert.That(Rooms(oldest), Is.GreaterThan(Rooms(above) + 0.5f));
        }

        [Test]
        public void EveryFiveDepthsHaveANameOfTheirOwn()
        {
            foreach (Dungeon dungeon in Dungeon.All) Assert.That(dungeon.Places, Has.Count.EqualTo(Depths.Looks).And.Unique);
            Assert.That(new[] { 1, 5, 6, 10, 11, 15, 16, 20, 21, Depths.Max }.Select(Depths.LookOf), Is.EqualTo(new[] { 0, 0, 1, 1, 2, 2, 3, 3, 4, 4 }));
        }

        [Test]
        public void EachOfThemShowsUpAndHurts([Values] DungeonKind kind)
        {
            foreach (SpawnRule rule in Dungeon.All[(int)kind].Deeper)
                Assert.That(Within(With(rule.Type, 4f), 20f, IsHurt), rule.Type.ToString());
        }

        [Test]
        public void AWoundedGhoulIsFaster()
        {
            float Walked(float health)
            {
                CombatSim sim = With(EnemyType.Ghoul, 8f, c => c.Ghoul.FrenzyBelow = health);
                Vector2 before = sim.Enemies[0].Position;
                Within(sim, 1f, s => false);
                return Vector2.Distance(before, sim.Enemies[0].Position);
            }

            // Above 1, everybody counts as wounded.
            Assert.That(Walked(1.1f), Is.EqualTo(Walked(0.5f) * new SimConfig().Frenzy).Within(0.05f));
        }

        [Test]
        public void ABansheeWarnsWailsAndFallsSilentWhenItDies()
        {
            CombatSim sim = With(EnemyType.Banshee, 2f);
            Assert.That(Within(sim, 5f, s => s.Hazards.Length == 1));
            float warned = sim.Time;
            Assert.That(Within(sim, 5f, s => IsHurt(s)));
            Assert.That(sim.Time - warned, Is.EqualTo(sim.Config.WailWarning).Within(0.05f));

            // With a Ranger who shoots, it dies while it draws breath.
            sim = With(EnemyType.Banshee, 2f, c =>
            {
                c.WailWarning = 30f;
                c.Ranger = new SimConfig().Ranger;
            });
            Assert.That(Within(sim, 5f, s => s.Hazards.Length == 1));
            Assert.That(Within(sim, 25f, s => s.EnemyCount == 0));
            Assert.That(sim.Hazards.Length, Is.Zero);
        }

        [Test]
        public void TheYoungJumpOffADeadCarrier()
        {
            CombatSim sim = With(EnemyType.BroodCarrier, 3f, c =>
            {
                c.Ranger = new SimConfig().Ranger;
                c.Spiderling.Health = 1e6f;
            });
            Assert.That(Within(sim, 30f, s => Count(s, EnemyType.BroodCarrier) == 0));
            Assert.That(Count(sim, EnemyType.Spiderling), Is.EqualTo(sim.Config.BroodCarrier.Litter));
        }

        [Test]
        public void ALeaperLandsWhereItSaidItWould()
        {
            CombatSim sim = With(EnemyType.Leaper, 5f);
            Assert.That(Within(sim, 5f, s => s.Hazards.Length == 1));
            Vector2 marked = sim.Hazards[0].Position;
            Assert.That(Within(sim, 5f, s => s.Enemies[0].Action == EnemyAction.Leap));
            Assert.That(Within(sim, 5f, s => s.Enemies[0].Action == EnemyAction.Walk));
            Assert.That(Vector2.Distance(sim.Enemies[0].Position, marked), Is.LessThan(0.2f));
        }

        [Test]
        public void ASalamanderSpitsThreeFlamesSideBySide()
        {
            CombatSim sim = With(EnemyType.Salamander, 4f);
            Assert.That(Within(sim, 5f, s => s.EnemyShotCount > 0));
            float[] angles = sim.EnemyShots.ToArray().Select(s => MathF.Atan2(s.Velocity.Y, -s.Velocity.X)).OrderBy(a => a).ToArray();
            Assert.That(angles, Has.Length.EqualTo(3));
            Assert.That(angles[2] - angles[0], Is.EqualTo(sim.Config.ShotSpread * 2f).Within(0.01f));
        }

        [Test]
        public void ArmorStandsUpOnceUnlessItIsSmashed()
        {
            CombatSim sim = With(EnemyType.HollowArmor, 3f, c =>
            {
                c.Ranger = new SimConfig().Ranger;
                c.ArmorHeap.Health = 1e6f;
            });
            Assert.That(Within(sim, 30f, s => Count(s, EnemyType.ArmorHeap) == 1));
            Assert.That(Within(sim, sim.Config.HeapSeconds + 1f, s => Count(s, EnemyType.HollowArmor) == 1));
            Assert.That(sim.Enemies[0].IsRisen);
            Assert.That(Within(sim, 30f, s => s.EnemyCount == 0), "a second time it stays down");

            sim = With(EnemyType.HollowArmor, 3f, c =>
            {
                c.Ranger = new SimConfig().Ranger;
                c.ArmorHeap.Health = 1f;
            });
            Assert.That(Within(sim, 30f, s => Count(s, EnemyType.ArmorHeap) == 1));
            Assert.That(Within(sim, sim.Config.HeapSeconds, s => s.EnemyCount == 0), "smashed");
        }

        [Test]
        public void ABileToadSpitsPools()
        {
            CombatSim sim = With(EnemyType.BileToad, 5f);
            Assert.That(Within(sim, 5f, s => s.Hazards.Length > 0));
            Assert.That(sim.Hazards[0].Type, Is.EqualTo(HazardType.Pool));
            Assert.That(sim.EnemyShotCount, Is.Zero);
        }

        [Test]
        public void TheLightOfAWispTurnsAfterTheParty()
        {
            CombatSim sim = With(EnemyType.Wisp, 6f);
            Assert.That(Within(sim, 5f, s => s.EnemyShotCount > 0));
            Vector2 before = Vector2.Normalize(sim.EnemyShots[0].Velocity);
            for (int i = 0; i < 40 && sim.EnemyShotCount > 0; i++) sim.Step(Vector2.UnitY);
            Assert.That(sim.EnemyShotCount, Is.GreaterThan(0));
            Assert.That(Vector2.Normalize(sim.EnemyShots[0].Velocity).Y, Is.GreaterThan(before.Y + 0.1f));
            Assert.That(sim.EnemyShots[0].Velocity.Length(), Is.EqualTo(sim.Config.EnemyShotSpeed).Within(0.01f));
        }

        [Test]
        public void AGargoyleTurnsToStoneAfterItsDive()
        {
            float Taken(EnemyAction action)
            {
                CombatSim sim = With(EnemyType.Gargoyle, 3f, c =>
                {
                    c.Ranger = new SimConfig().Ranger;
                    c.Ranger.CritChance = 0f;
                    c.Gargoyle.Health = 1e6f;
                    c.Gargoyle.StoneSeconds = 5f;
                });
                float before = 0f;
                Assert.That(Within(sim, 30f, s =>
                {
                    float health = s.Enemies[0].Health;
                    bool isHit = health < before && s.Enemies[0].Action == action;
                    before = isHit ? before - health : health;
                    return isHit;
                }));
                return before;
            }

            Assert.That(Taken(EnemyAction.Stone), Is.EqualTo(Taken(EnemyAction.Walk) * new SimConfig().StoneDamageTaken).Within(0.2f));
        }

        [Test]
        public void ACantorShieldsOthersButNotItself()
        {
            CombatSim sim = Empty();
            sim.AddEnemy(EnemyType.Cantor, sim.PartyPosition + new Vector2(6f, 0f));
            sim.AddEnemy(EnemyType.Brute, sim.PartyPosition + new Vector2(5f, 0f));
            sim.AddEnemy(EnemyType.Brute, sim.PartyPosition + new Vector2(-6f, 0f));
            Within(sim, 0.1f, s => false);
            Assert.That(sim.Enemies.ToArray().Select(e => sim.IsWarded(e)), Is.EqualTo(new[] { false, true, false }));
        }

        [Test, Explicit("Plays each dungeon with the enemies of depths 1, 6, 16 and 21, all of them as strong as at depth 1.")]
        public void DeeperReport()
        {
            const int runs = 120;
            foreach (Dungeon dungeon in Dungeon.All)
            foreach (int depth in new[] { 1, 6, 16, 21 })
            foreach ((string name, Func<CombatSim, Vector2> bot) in new (string, Func<CombatSim, Vector2>)[] { ("kite", Bots.Kite), ("careless", Bots.Careless) })
            {
                CombatSim[] sims = Enumerable.Range(1, runs).AsParallel().Select(seed =>
                {
                    var config = new SimConfig { Depth = depth, EnemyDamageScale = 1f };
                    dungeon.ApplyTo(config);
                    if (config.Map != null) config.Map.Sleepers = 9;
                    return Bots.Play(bot, seed, Formation.Diamond, null, config);
                }).ToArray();
                TestContext.WriteLine($"{dungeon.Name,-15} {depth,2} {name,-8} won {sims.Count(s => s.Outcome == RunOutcome.Won) * 100 / runs,3}%, boss met {sims.Count(s => s.Time >= s.Config.BossSeconds) * 100 / runs,3}%, " +
                    $"falls {sims.Average(s => s.HeroesFallen):0.0}, kills a minute {sims.Average(s => s.Kills / s.Time * 60f):0}, gold a minute {sims.Average(s => s.Gold / s.Time * 60f):0}, level {sims.Average(s => s.Level):0.0}");
            }
        }
    }
}

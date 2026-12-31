using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using DungeonCrawlers.Sim;
using NUnit.Framework;

namespace DungeonCrawlers.Tests
{
    /// <summary>The more the party carries, the more monsters come for it.</summary>
    [Parallelizable(ParallelScope.All)]
    public class HaulTests
    {
        /// <summary>A party that nothing can hurt and that hurts nobody, so everyone who comes stays.</summary>
        private static SimConfig Peaceful(int haulLevel = 0)
        {
            var config = new SimConfig { EnemyDamageScale = 0f, EnemyHealthScale = 1e6f, BossHealthScale = 1e-6f, FirstLevelExperience = int.MaxValue, Chests = new ChestStats[0], Shrines = new ShrineStats[0] };
            // As if the party had come with this much.
            if (haulLevel > 0) config.SmallHaul = -config.HaulPerLevel * haulLevel;
            foreach (HeroClass heroClass in System.Enum.GetValues(typeof(HeroClass))) config.StatsFor(heroClass).Range = -10f;
            return config;
        }

        private static void Run(CombatSim sim, float seconds)
        {
            for (float end = sim.Time + seconds; sim.Time < end && !sim.IsOver;) sim.Step(Vector2.Zero);
        }

        [Test]
        public void EmptyPocketsDrawNobodyExtra()
        {
            var sim = new CombatSim(Peaceful(), 1);
            Run(sim, 10f);
            Assert.That((sim.Haul, sim.HaulLevel, sim.Crowd), Is.EqualTo((0f, 0, 0f)));
        }

        [Test]
        public void ABiggerHaulDrawsMoreEnemiesUpToALimit()
        {
            int Come(int level)
            {
                var sim = new CombatSim(Peaceful(level), 1);
                Run(sim, 40f);
                Assert.That(sim.HaulLevel, Is.EqualTo(System.Math.Min(level, sim.Config.MaxHaulLevel)));
                return sim.EnemyCount;
            }

            int usual = Come(0);
            Assert.That(Come(10), Is.EqualTo(usual * 1.5f).Within(usual * 0.15f));
            Assert.That(Come(20), Is.EqualTo(usual * 2f).Within(usual * 0.15f));
            Assert.That(Come(40), Is.EqualTo(Come(20)));
        }

        [Test]
        public void TheCrowdIsWorstOnTheWayOut()
        {
            int Come(int level)
            {
                SimConfig config = Peaceful(level);
                config.BossSeconds = 1f;
                config.Boss.Health = 1f;
                config.EscapeSeconds = config.EscapeDangerSeconds = 999f;
                config.HoardReach = config.GateReach = 0f;
                config.StatsFor(HeroClass.Ranger).Range = 99f;
                var sim = new CombatSim(config, 1);
                for (int i = 0; i < 3000 && !sim.IsEscaping; i++) sim.Step(Vector2.Zero);
                Assert.That(sim.IsEscaping);
                foreach (Hero hero in sim.Heroes) hero.Stats.Range = -10f;
                int before = sim.EnemyCount;
                Run(sim, 40f);
                return sim.EnemyCount - before;
            }

            // The usual share is 0.4, so half a crowd more than doubles it.
            Assert.That(Come(10) / (float)Come(0), Is.InRange(1.9f, 2.6f));
        }

        [Test]
        public void GoldWeighsTheSameAtEveryDepth([Values(1f, 12f)] float scale)
        {
            SimConfig config = Peaceful();
            config.GoldScale = scale;
            config.BossSeconds = 1f;
            config.Boss.Health = 1f;
            config.HoardReach = 99f;
            config.BossItems = 0;
            config.StatsFor(HeroClass.Ranger).Range = 99f;
            config.FirstWaveSpawnsPerSecond = config.SpawnsPerSecondPerWave = 0f;
            var sim = new CombatSim(config, 1);
            for (int i = 0; i < 3000 && !sim.IsEscaping; i++) sim.Step(Vector2.Zero);
            Run(sim, 1f);

            Assert.That(sim.Haul - sim.FoundItems.Sum(i => config.ItemWorth[(int)i.Quality]),
                Is.EqualTo(config.BossGold + config.HoardPiles * config.HoardGold).Within(0.1f), "the sack counts as well");
            config.SmallHaul = 0f;
            config.HaulPerLevel = 100f;
            sim.Step(Vector2.Zero);
            Assert.That(sim.HaulLevel, Is.EqualTo((int)(sim.Haul / 100f)).And.GreaterThan(1));
            Assert.That(sim.Events.Single(e => e.Type == SimEventType.CrowdGrew).Subject, Is.EqualTo(sim.HaulLevel));

            int level = sim.HaulLevel;
            config.GoldScale *= 100f;
            sim.Step(Vector2.Zero);
            Assert.That(sim.HaulLevel, Is.EqualTo(level), "a crowd never goes home");
        }

        [Test]
        public void SmallStepsAreNoNews()
        {
            SimConfig config = Peaceful();
            var sim = new CombatSim(config, 1);
            var news = new List<int>();
            foreach (int level in new[] { 1, 2, 3, 4, 5, 8, 9, 20 })
            {
                config.SmallHaul = -config.HaulPerLevel * level;
                sim.Step(Vector2.Zero);
                Assert.That(sim.HaulLevel, Is.EqualTo(level));
                news.AddRange(sim.Events.Where(e => e.Type == SimEventType.CrowdGrew).Select(e => e.Subject));
            }

            Assert.That(news, Is.EqualTo(new[] { 1, 3, 8, 9, 20 }));
        }

        [Test]
        public void EveryRarityIsWorthSomething()
        {
            float[] worth = new SimConfig().ItemWorth;
            Assert.That(worth.Length, Is.EqualTo(System.Enum.GetValues(typeof(Rarity)).Length));
            Assert.That(worth, Is.Ordered.And.All.GreaterThan(0f));
        }

        [Test, Explicit("Shows what the crowd does to a party that has played for a while, around the depth it has reached. Used to tune it.")]
        public void LeveledHaulReport([Values(0f, 0.05f)] float crowd, [Values(0)] int deeper, [Values(1, 2)] int floors)
        {
            var results = Enumerable.Range(1, 8).AsParallel().SelectMany(player =>
            {
                var profile = new Profile();
                for (int i = 1; i <= 12; i++)
                {
                    CombatSim run = Bots.PlayCasually(profile.StartRun(new SimConfig { CrowdPerHaulLevel = 0f }, player * 100 + i), i);
                    profile.Keep(run);
                    if (run.Outcome == RunOutcome.Won) profile.ChangeDepth(1);
                    ProfileTests.SpendEverything(profile);
                }

                profile.ChangeDepth(deeper);
                return Enumerable.Range(1, 5).Select(i =>
                {
                    CombatSim sim = profile.StartRun(new SimConfig { CrowdPerHaulLevel = crowd }, player * 1000 + i);
                    sim.AutoCast = true;
                    var alive = new List<int>[] { new List<int>(), new List<int>() };
                    Bots.PlayOn(sim, s =>
                    {
                        alive[s.IsEscaping ? 1 : 0].Add(s.EnemyCount);
                        return Bots.Kite(s);
                    }, 700f * floors, floors);
                    return (sim, alive);
                }).ToArray();
            }).ToArray();
            float Alive(int part) => (float)results.Where(r => r.alive[part].Count > 0).Select(r => r.alive[part].Average()).DefaultIfEmpty().Average();
            TestContext.WriteLine($"LEVELED crowd {crowd} depth {results.Average(r => r.sim.Config.Depth):0.0} floors {floors}: won {results.Count(r => r.sim.Outcome == RunOutcome.Won)} of {results.Length}, " +
                $"bosses {results.Average(r => r.sim.BossesBeaten):0.00}, {results.Average(r => r.sim.Time):0}s, kills {results.Average(r => r.sim.Kills):0}, haul level {results.Average(r => r.sim.HaulLevel):0.0}, " +
                $"alive {Alive(0):0.0}, on the way out {Alive(1):0.0}, most {results.Max(r => r.alive.Max(a => a.DefaultIfEmpty().Max()))}");
        }

        [Test, Explicit("Shows how the haul grows over a run and what the crowd does to it. Used to tune it.")]
        public void HaulReport([Values(3)] int floors, [Values(0f, 0.05f)] float crowd, [Values(1f)] float scale)
        {
            var marks = Enumerable.Range(1, 80).AsParallel().Select(seed =>
            {
                var config = new SimConfig { EnemyHealthScale = scale, EnemyDamageScale = scale };
                Dungeon.All[seed % 5].ApplyTo(config);
                config.CrowdPerHaulLevel = crowd;
                var hauls = new List<(int Floor, bool Escaping, float Haul, int Level, int Enemies)>();
                int most = 0;
                CombatSim run = Bots.Play(s =>
                {
                    most = System.Math.Max(most, s.EnemyCount);
                    bool isBoss = s.BossHealth >= 0f;
                    int stage = s.Floor * 3 + (s.IsEscaping ? 2 : isBoss ? 1 : 0);
                    while (hauls.Count <= stage) hauls.Add(default);
                    hauls[stage] = (s.Floor, s.IsEscaping, s.Haul, s.HaulLevel, s.EnemyCount);
                    return Bots.Kite(s);
                }, seed, Formation.Diamond, null, config, 1600f, floors);
                return (run, hauls, most);
            }).ToArray();
            string stages = string.Join("  ", Enumerable.Range(3, floors * 3).Select(i =>
            {
                float[] at = marks.Where(m => m.hauls.Count > i && m.hauls[i].Floor > 0).Select(m => m.hauls[i].Haul).OrderBy(h => h).ToArray();
                return at.Length == 0 ? "-" : $"{at[at.Length / 10]:0}/{at[at.Length / 2]:0}/{at[at.Length * 9 / 10]:0}";
            }));
            TestContext.WriteLine($"HAUL floors {floors} x{scale} crowd {crowd}: won {marks.Count(m => m.run.Outcome == RunOutcome.Won)}, bosses " +
                string.Join("/", Enumerable.Range(1, floors).Select(f => marks.Count(m => m.run.BossesBeaten >= f))) +
                $", kills {marks.Average(m => m.run.Kills):0}, gold {marks.Average(m => m.run.Gold):0}, level {marks.Average(m => m.run.Level):0.0}, {marks.Average(m => m.run.Time):0}s, most enemies {marks.Average(m => m.most):0}, record {marks.Max(m => m.most)}; end of stages (before boss, boss, escape) {stages}");
        }
    }
}

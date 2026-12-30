using System;
using System.Collections.Generic;
using System.Linq;
using DungeonCrawlers.Sim;
using NUnit.Framework;

namespace DungeonCrawlers.Tests
{
    public class DungeonChoiceTests
    {
        private static readonly Dungeon Crypt = Dungeon.All[0], Caverns = Dungeon.All[1], Forge = Dungeon.All[2];

        /// <summary>A run in which the boss of the first floor fell.</summary>
        private static void Beat(Profile profile, Dungeon dungeon, int depth)
        {
            profile.ChooseDungeon(dungeon);
            profile.ChangeDepth(depth - profile.Data.ChosenDepth);
            Assert.That((profile.ChosenDungeon, profile.Data.ChosenDepth), Is.EqualTo((dungeon, depth)));
            CombatSim run = profile.StartRun(new SimConfig { BossSeconds = 0.5f, BossHealthScale = 0.001f, FirstLevelExperience = int.MaxValue }, depth);
            Assert.That((run.Config.Dungeon, run.Config.Depth), Is.EqualTo((dungeon, depth)));
            for (int i = 0; i < 60 * 30 && run.BossesBeaten == 0; i++)
            {
                run.Step(System.Numerics.Vector2.Zero);
                foreach (Hero hero in run.Heroes) hero.Health = hero.Stats.MaxHealth;
            }

            Assert.That(run.BossesBeaten, Is.EqualTo(1));
            // A pause on the way out saves as well, and must not open anything twice.
            profile.Keep(run);
            profile.Keep(run);
        }

        [Test]
        public void EachDungeonHasItsOwnDepthsAndTheNextOpensAfterTheSecond()
        {
            var profile = new Profile();
            Assert.That(Dungeon.All.Where(profile.IsOpen), Is.EqualTo(new[] { Crypt }));
            profile.ChooseDungeon(Caverns);
            Assert.That(profile.ChosenDungeon, Is.SameAs(Crypt));

            Beat(profile, Crypt, 1);
            Assert.That((profile.DeepestIn(Crypt), profile.IsOpen(Caverns)), Is.EqualTo((2, false)));
            Beat(profile, Crypt, 2);
            Assert.That((profile.DeepestIn(Crypt), profile.DeepestIn(Caverns), profile.IsOpen(Forge)), Is.EqualTo((3, 1, false)));
            Beat(profile, Crypt, 3);
            Assert.That(profile.IsOpen(Forge), Is.False, "only the newest one leads on");
            Beat(profile, Caverns, 1);
            Beat(profile, Caverns, 2);
            Assert.That((profile.DeepestIn(Caverns), profile.DeepestIn(Forge), profile.Data.DeepestDepth), Is.EqualTo((3, 1, 4)));
        }

        [Test]
        public void ANewDungeonStartsCloseToTheDeepestDepthAnywhere()
        {
            var data = new SaveData { DeepestDepth = 12, ChosenDepth = 12, ChosenDungeon = "Crypt" };
            data.DungeonDepths.AddRange(new[] { 12, 1, 0, 0, 0 });
            var profile = new Profile(data);
            Assert.That(profile.DeepestIn(Caverns), Is.EqualTo(12 - Depths.HeadStart));
            Assert.That(profile.DeepestIn(Forge), Is.Zero);
            profile.ChooseDungeon(Caverns);
            Assert.That(profile.Data.ChosenDepth, Is.EqualTo(7));
            profile.ChangeDepth(-4);
            profile.ChooseDungeon(Crypt);
            Assert.That(profile.Data.ChosenDepth, Is.EqualTo(3), "who takes it easy goes on that way");
        }

        [TestCase(1, 1, 1)]
        [TestCase(3, 2, 3)]
        [TestCase(19, 18, 5)]
        public void OldSavesKeepEveryDungeonTheyHaveSeen(int deepest, int chosen, int open)
        {
            var profile = new Profile(new SaveData { DeepestDepth = deepest, ChosenDepth = chosen });
            Assert.That(Dungeon.All.Count(profile.IsOpen), Is.EqualTo(open));
            Assert.That(Dungeon.All.Where(profile.IsOpen).All(d => profile.DeepestIn(d) == deepest));
            Assert.That((profile.ChosenDungeon, profile.Data.ChosenDepth), Is.EqualTo((Dungeon.All[(chosen - 1) % 5], chosen)));
            var again = new Profile(profile.Data);
            Assert.That(Dungeon.All.Count(again.IsOpen), Is.EqualTo(open));
        }

        [Test]
        public void TheMainBossWaitsAtTheStartAndAtEveryFifthDepth()
        {
            foreach (Dungeon dungeon in Dungeon.All)
            for (int depth = 1; depth <= Depths.Max; depth++)
            {
                var seen = new HashSet<int>(Enumerable.Range(1, 40).Select(seed => Depths.BossAt(dungeon, depth, new SimRandom(seed))));
                Assert.That(seen, Is.EquivalentTo(depth == 1 || depth % 5 == 0 ? new[] { 0 } : new[] { 0, 1 }), $"{dungeon.Name} {depth}");
            }
        }

        [Test]
        public void ADepthPaysTheSameEverywhere()
        {
            foreach (int depth in new[] { 1, 7, 30 })
            {
                SimConfig[] configs = Dungeon.All.Select(d =>
                {
                    var config = new SimConfig();
                    Depths.ApplyTo(config, d, depth);
                    return config;
                }).ToArray();
                Assert.That(configs.Select(c => (c.GoldScale, c.HeroExperienceScale, c.EnemyHealthScale, c.RuneStones)).Distinct().Count(), Is.EqualTo(1));
            }
        }
    }
}

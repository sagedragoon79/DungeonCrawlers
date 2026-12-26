using System.Collections.Generic;
using System.Linq;
using DungeonCrawlers.Sim;
using NUnit.Framework;

namespace DungeonCrawlers.Tests
{
    /// <summary>Bots play whole runs. The ranges are wide: they catch a broken difficulty, not a small change.</summary>
    [Parallelizable(ParallelScope.All)]
    public class BalanceTests
    {
        private static CombatSim[] PlayMany(System.Func<CombatSim, System.Numerics.Vector2> bot, Formation formation,
            IReadOnlyList<HeroClass> party = null) =>
            Enumerable.Range(1, 20).AsParallel().Select(seed => Bots.Play(bot, seed, formation, party)).ToArray();

        [Test]
        public void StandingStillLosesBeforeTheBoss([Values] Formation formation)
        {
            CombatSim[] runs = PlayMany(Bots.StandStill, formation);
            Assert.That(runs.All(r => r.Outcome == RunOutcome.Lost));
            Assert.That(runs.Average(r => r.Time), Is.InRange(50f, 175f));
        }

        [TestCase(Formation.Diamond)]
        [TestCase(Formation.Square)]
        public void ASimplePlayerWinsOftenButNotAlways(Formation formation)
        {
            CombatSim[] runs = PlayMany(Bots.Kite, formation);
            Assert.That(runs.Count(r => r.Outcome == RunOutcome.Won), Is.InRange(8, 19));
            Assert.That(runs.Average(r => r.Level), Is.InRange(12, 24));
        }

        [Test]
        public void AMixedPartyBeatsFourOfTheSame([Values] HeroClass heroClass)
        {
            int mixed = PlayMany(Bots.Kite, Formation.Diamond).Count(r => r.Outcome == RunOutcome.Won);
            int same = PlayMany(Bots.Kite, Formation.Diamond, Enumerable.Repeat(heroClass, 4).ToArray())
                .Count(r => r.Outcome == RunOutcome.Won);
            Assert.That(mixed, Is.GreaterThan(same));
        }
    }
}

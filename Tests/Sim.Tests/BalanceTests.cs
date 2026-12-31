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
        public void StandingStillNearlyAlwaysLoses([Values] Formation formation)
        {
            CombatSim[] runs = PlayMany(Bots.StandStill, formation);
            // About one run in twenty is won by luck.
            Assert.That(runs.Count(r => r.Outcome == RunOutcome.Lost), Is.GreaterThan(16));
            Assert.That(runs.Average(r => r.Time), Is.InRange(50f, 175f));
        }

        [TestCase(Formation.Diamond)]
        [TestCase(Formation.Square)]
        public void AQuickPlayerWhoUsesAbilitiesUsuallyWins(Formation formation)
        {
            CombatSim[] runs = PlayMany(Bots.Kite, formation);
            Assert.That(runs.Count(r => r.Outcome == RunOutcome.Won), Is.GreaterThan(13));
            Assert.That(runs.Average(r => r.Level), Is.InRange(12, 24));
        }

        [Test]
        public void ACasualPlayerWinsSometimes()
        {
            // Luck decides many of these runs: twenty of them can all be wins when four in five are.
            int wins = Enumerable.Range(1, 200).AsParallel().Count(seed => Bots.PlayCasually(seed).Outcome == RunOutcome.Won);
            TestContext.WriteLine($"{wins} wins of 200");
            Assert.That(wins, Is.InRange(50, 180));
        }

        [Test]
        public void NoHeroDoesNearlyAllTheDamage([Values] bool careful)
        {
            CombatSim[] runs = PlayMany(careful ? Bots.KeepAway : Bots.Kite, Formation.Diamond);
            float best = runs[0].Heroes.Select((_, i) => runs.Sum(r => r.Heroes[i].DamageDealt)).Max();
            Assert.That(best / runs.Sum(r => r.Heroes.Sum(h => h.DamageDealt)), Is.LessThan(0.55f));
        }

        private static readonly System.Lazy<int> MixedPartyWins = new System.Lazy<int>(() => HardWins(CasterAtTheBack));

        /// <summary>The Cleric beside the tank and the Wizard behind, which suits a Diamond a little better than the other way round.</summary>
        private static readonly HeroClass[] CasterAtTheBack = { HeroClass.Paladin, HeroClass.Ranger, HeroClass.Cleric, HeroClass.Wizard };

        [Test]
        public void AMixedPartyBeatsFourOfTheSame([Values] HeroClass heroClass) =>
            Assert.That(MixedPartyWins.Value, Is.GreaterThan(HardWins(Enumerable.Repeat(heroClass, 4).ToArray())));

        /// <summary>
        /// Harder than intended, because at the usual difficulty a sharp player wins with nearly anything.
        /// Many runs, because the best parties are close to each other.
        /// </summary>
        private static int HardWins(IReadOnlyList<HeroClass> party) => Enumerable.Range(1, 60).AsParallel()
            .Count(seed => Bots.Play(Bots.Kite, seed, Formation.Diamond, party, Harder(1.4f)).Outcome == RunOutcome.Won);

        /// <summary>Everyone plays at a distance here, which once left melee heroes with nothing to do.</summary>
        [Test]
        public void EveryClassPullsItsWeight([Values] HeroClass heroClass)
        {
            var party = (HeroClass[])CasterAtTheBack.Clone();
            int place = System.Array.IndexOf(party, heroClass);
            bool front = heroClass == HeroClass.Barbarian || heroClass == HeroClass.Fighter;
            if (place < 0) party[place = front ? 0 : 1] = heroClass;

            CombatSim[] runs = PlayMany(Bots.KeepAway, Formation.Diamond, party);
            float share = runs.Sum(r => r.Heroes[place].DamageDealt) / runs.Sum(r => r.Heroes.Sum(h => h.DamageDealt));
            TestContext.WriteLine($"{heroClass}: {share:P0} of the damage, {runs.Count(r => r.Outcome == RunOutcome.Won)} wins of 20");
            Assert.That(share, Is.InRange(0.08f, 0.6f));
            Assert.That(runs.Count(r => r.Outcome == RunOutcome.Won), Is.GreaterThan(13));
        }

        private static SimConfig Harder(float scale) => new SimConfig { EnemyHealthScale = scale, EnemyDamageScale = scale };
    }
}

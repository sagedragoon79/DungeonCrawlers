using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using DungeonCrawlers.Sim;
using NUnit.Framework;

namespace DungeonCrawlers.Tests
{
    public class RerollTests
    {
        private static CombatSim AtCards(float gold, int freeCards = 0)
        {
            var sim = new CombatSim(new SimConfig { FirstLevelExperience = 5, FreeCards = freeCards }, 7);
            typeof(CombatSim).GetProperty(nameof(CombatSim.Gold)).SetValue(sim, gold);
            for (int i = 0; i < 60 * 120 && !sim.IsChoosing; i++) sim.Step(Vector2.Zero);
            Assert.That(sim.IsChoosing);
            return sim;
        }

        [Test]
        public void ThreeRerollsCostTheSameAndLeaveNothing()
        {
            CombatSim sim = AtCards(1000f);
            float gold = sim.Gold, cost = sim.RerollCost;
            Assert.That(cost, Is.EqualTo(gold / 3f).Within(0.01f));
            for (int i = 1; i <= 3; i++)
            {
                Assert.That(sim.Reroll());
                Assert.That(sim.RerollCost, Is.EqualTo(cost));
                Assert.That(sim.Gold, Is.EqualTo(gold - i * cost).Within(0.01f));
                Assert.That(sim.RerollsLeft, Is.EqualTo(3 - i));
            }

            Assert.That(sim.Gold, Is.Zero);
            Assert.That(sim.GoldSpent, Is.EqualTo(gold).Within(0.01f));
            Assert.That(sim.Reroll(), Is.False);
            Assert.That(sim.Choices.Count, Is.EqualTo(3));
            Assert.That(sim.IsChoosing, "the run still waits for a card");
        }

        [Test]
        public void EveryRerollBringsOtherCards()
        {
            CombatSim sim = AtCards(1000f);
            var seen = new HashSet<(int, Upgrade)>();
            do
                foreach (UpgradeChoice choice in sim.Choices) Assert.That(seen.Add((choice.HeroIndex, choice.Upgrade)), choice.Upgrade.Name);
            while (sim.Reroll());
            Assert.That(seen.Count, Is.EqualTo(12));
        }

        [Test]
        public void TheNextLevelHasItsOwnPrice()
        {
            CombatSim sim = AtCards(900f);
            sim.Reroll();
            float left = sim.Gold;
            sim.Choose(0);
            for (int i = 0; i < 60 * 120 && !sim.IsChoosing; i++) sim.Step(Vector2.Zero);
            Assert.That(sim.RerollsLeft, Is.EqualTo(3));
            Assert.That(sim.RerollCost, Is.EqualTo(sim.Gold / 3f).Within(0.01f));
            Assert.That(sim.Gold, Is.GreaterThanOrEqualTo(left));
        }

        [Test]
        public void WithoutGoldThereIsNoReroll()
        {
            CombatSim sim = AtCards(0f, 2);
            int dealt = sim.CardsDealt;
            Assert.That(sim.CanReroll, Is.False);
            Assert.That(sim.Reroll(), Is.False);
            Assert.That(sim.CardsDealt, Is.EqualTo(dealt));
            // Free cards come at the same level, and the screen has to notice that they are new.
            sim.Choose(0);
            Assert.That(sim.IsChoosing);
            Assert.That(sim.CardsDealt, Is.EqualTo(dealt + 1));
        }

        [Test]
        public void ThereIsNoRerollBetweenLevels()
        {
            CombatSim sim = AtCards(900f);
            sim.Choose(0);
            Assume.That(sim.IsChoosing, Is.False);
            Assert.That(sim.Reroll(), Is.False);
        }

        [Test]
        public void TheRecordKnowsWhatWasSpent()
        {
            CombatSim sim = AtCards(900f);
            int gold = (int)sim.RerollCost;
            sim.Reroll();
            RunRecord record = RunRecord.Of(sim, new Profile(), default);
            Assert.That(record.Rerolls, Is.EqualTo(1));
            Assert.That(record.GoldSpent, Is.EqualTo(gold));
        }
    }
}

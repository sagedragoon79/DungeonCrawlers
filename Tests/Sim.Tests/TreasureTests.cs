using System;
using System.Linq;
using System.Numerics;
using DungeonCrawlers.Sim;
using NUnit.Framework;

namespace DungeonCrawlers.Tests
{
    [Parallelizable(ParallelScope.All)]
    public class TreasureTests
    {
        private static readonly HeroClass[] NoHelp = Enumerable.Repeat(HeroClass.Ranger, 4).ToArray();

        /// <summary>No enemies, and one chest right at the start.</summary>
        private static SimConfig OneChest(params ChestStats[] chests) => new SimConfig
        {
            FirstWaveSpawnsPerSecond = 0f, SpawnsPerSecondPerWave = 0f, BossSeconds = 9999f, ChestTrapChance = 0f, MimicChance = 0f,
            Chests = chests.Length > 0 ? chests : new[] { new ChestStats { LockSeconds = 6f, Coins = 3, Boosts = 1 } }
        };

        private static HeroClass[] With(params HeroClass[] helpers) => helpers.Concat(NoHelp).Take(4).ToArray();

        private static CombatSim WalkToChest(HeroClass[] party, SimConfig config = null)
        {
            var sim = new CombatSim(config ?? OneChest(), 5, party);
            sim.Step(Vector2.Zero);
            while (Vector2.Distance(sim.PartyPosition, sim.Chests[0].Position) > sim.Config.ChestRadius)
                sim.Step(Vector2.Normalize(sim.Chests[0].Position - sim.PartyPosition));
            return sim;
        }

        private static void WalkTo(CombatSim sim, Vector2 target)
        {
            for (int i = 0; i < 900 && Vector2.Distance(sim.PartyPosition, target) > 0.1f; i++)
                sim.Step(Vector2.Normalize(target - sim.PartyPosition));
        }

        private static float SecondsToOpen(CombatSim sim)
        {
            float start = sim.Time;
            while (!sim.Chests[0].IsOpen)
            {
                sim.Step(Vector2.Zero);
                Assert.That(sim.Time - start, Is.LessThan(30f), "the chest never opened");
            }

            return sim.Time - start;
        }

        private static float SecondsToOpen(params HeroClass[] helpers) => SecondsToOpen(WalkToChest(With(helpers)));

        private static CombatSim WithPickup(PickupType type)
        {
            // Chests hold boosts in a random order, so try seeds until the wanted one comes out.
            for (int seed = 1; seed < 200; seed++)
            {
                SimConfig config = OneChest(new ChestStats { LockSeconds = 0.01f, Boosts = 1 });
                config.MinChestDistance = 0f;
                config.ChestRadius = 99f;
                config.BoostReach = 0f;
                var sim = new CombatSim(config, seed, NoHelp);
                sim.Step(Vector2.Zero);
                if (sim.Pickups[0].Type != type) continue;
                foreach (Hero hero in sim.Heroes)
                {
                    hero.Health = 10f;
                    hero.SignatureWait = 5f;
                }

                config.BoostReach = 99f;
                while (sim.Pickups.Length > 0) sim.Step(Vector2.Zero);
                return sim;
            }

            throw new AssertionException($"no chest held {type}");
        }

        [Test]
        public void ALockTakesTimeAndHelpersShortenIt()
        {
            float alone = SecondsToOpen();
            Assert.That(alone, Is.EqualTo(6f).Within(0.1f));
            foreach (HeroClass helper in new[] { HeroClass.Rogue, HeroClass.Bard, HeroClass.Wizard, HeroClass.Barbarian })
                Assert.That(SecondsToOpen(helper), Is.InRange(2.8f, 3.6f), helper.ToString());
            foreach (HeroClass helper in new[] { HeroClass.Fighter, HeroClass.Druid, HeroClass.Warlock })
                Assert.That(SecondsToOpen(helper), Is.InRange(4f, 5f), helper.ToString());
            Assert.That(SecondsToOpen(HeroClass.Rogue, HeroClass.Wizard, HeroClass.Barbarian), Is.LessThan(1.6f));
        }

        [Test]
        public void ARogueAndABardPickALockTogether() =>
            Assert.That(SecondsToOpen(HeroClass.Rogue, HeroClass.Bard), Is.LessThan(SecondsToOpen(HeroClass.Rogue) - 0.5f));

        [TestCase(HeroClass.Rogue)]
        [TestCase(HeroClass.Wizard)]
        [TestCase(HeroClass.Barbarian)]
        public void TwoOfTheSameClassDoNotAddUp(HeroClass helper) =>
            Assert.That(SecondsToOpen(helper, helper), Is.EqualTo(SecondsToOpen(helper)).Within(0.02f));

        [Test]
        public void AFallenHelperDoesNotHelpAndASecondWizardGetsNoSecondSpell()
        {
            CombatSim sim = WalkToChest(With(HeroClass.Wizard, HeroClass.Wizard));
            sim.Step(Vector2.Zero);
            float knocked = sim.Chests[0].Progress;
            Assert.That(knocked, Is.EqualTo(0.5f).Within(0.02f));
            sim.Heroes[0].IsDown = true;
            sim.Step(Vector2.Zero);
            Assert.That(sim.Chests[0].Progress, Is.LessThan(knocked + 0.01f));

            sim = WalkToChest(With(HeroClass.Rogue));
            sim.Heroes[0].IsDown = true;
            // Far away, so standing still does not revive them.
            sim.Heroes[0].Position = new Vector2(-99f);
            Assert.That(SecondsToOpen(sim), Is.EqualTo(6f).Within(0.1f));
        }

        [Test]
        public void ProgressWaitsForThePartyToComeBack()
        {
            CombatSim sim = WalkToChest(NoHelp);
            for (int i = 0; i < 120; i++) sim.Step(Vector2.Zero);
            Vector2 away = -Vector2.Normalize(sim.Chests[0].Position);
            while (Vector2.Distance(sim.PartyPosition, sim.Chests[0].Position) <= sim.Config.ChestRadius) sim.Step(away);
            float progress = sim.Chests[0].Progress;
            Assert.That(progress, Is.GreaterThan(0.2f));
            for (int i = 0; i < 120; i++) sim.Step(Vector2.Zero);
            Assert.That(sim.Chests[0].Progress, Is.EqualTo(progress));
        }

        [Test]
        public void AnOpenChestGivesItsGoldOnce()
        {
            CombatSim sim = WalkToChest(NoHelp);
            SecondsToOpen(sim);
            foreach (Pickup pickup in sim.Pickups.ToArray()) WalkTo(sim, pickup.Position);
            for (int i = 0; i < 60; i++) sim.Step(Vector2.Zero);
            Assert.That(sim.ChestsOpened, Is.EqualTo(1));
            Assert.That(sim.Gold, Is.EqualTo(3f * sim.Config.CoinGold));
            Assert.That(sim.BoostsTaken, Is.EqualTo(1));
        }

        [Test]
        public void ChestsAppearInsideTheRoomAndAwayFromTheParty()
        {
            for (int seed = 1; seed <= 100; seed++)
            {
                SimConfig config = OneChest(new SimConfig().Chests);
                foreach (ChestStats chest in config.Chests) chest.AppearsAt = 0f;
                var sim = new CombatSim(config, seed, NoHelp);
                for (int i = 0; i < 10; i++) sim.Step(Vector2.Zero);
                Assert.That(sim.Chests.Count, Is.EqualTo(4));
                foreach (Chest chest in sim.Chests)
                {
                    Assert.That(MathF.Abs(chest.Position.X), Is.LessThan(config.RoomHalfSize.X - 2f));
                    Assert.That(MathF.Abs(chest.Position.Y), Is.LessThan(config.RoomHalfSize.Y - 2f));
                    Assert.That(chest.Position.Length(), Is.GreaterThan(config.MinChestDistance - 0.1f));
                }
            }
        }

        [Test]
        public void EveryBoostDoesItsJob()
        {
            Assert.That(WithPickup(PickupType.Potion).Heroes[0].Health, Is.GreaterThan(25f));
            Assert.That(WithPickup(PickupType.Hourglass).Heroes[0].SignatureWait, Is.Zero);
            Assert.That(WithPickup(PickupType.Magnet).BoostsTaken, Is.EqualTo(1));
            foreach (PickupType type in new[] { PickupType.Might, PickupType.Haste, PickupType.Shield })
            {
                CombatSim sim = WithPickup(type);
                Assert.That(sim.BoostTime(type), Is.EqualTo(sim.Config.BoostSeconds).Within(0.1f));
                Vector2 from = sim.PartyPosition;
                sim.Step(Vector2.UnitX);
                float speed = (sim.PartyPosition - from).Length() / CombatSim.StepSeconds / sim.Config.PartySpeed;
                if (sim.Traits.Has(PartyTrait.Wild)) speed /= sim.Config.WildSpeed;
                Assert.That(speed, Is.EqualTo(type == PickupType.Haste ? sim.Config.HasteWalk : 1f).Within(0.01f));
                for (int i = 0; i < 9 * 60; i++) sim.Step(Vector2.Zero);
                Assert.That(sim.BoostTime(type), Is.Zero);
            }
        }

        [Test]
        public void MagnetPullsInEveryGem()
        {
            // With such a short reach, a walk through the room picks up only a few gems without the magnet.
            var config = new SimConfig
            {
                Chests = new[] { new ChestStats { AppearsAt = 40f, LockSeconds = 0.01f, Boosts = 6 } },
                ChestRadius = 99f, PickupRadius = 99f, FirstLevelExperience = int.MaxValue, DropChancePerExperience = 0f,
                EnemyDamageScale = 0f
            };
            var sim = new CombatSim(config, 3, NoHelp);
            while (sim.Time < 39.9f)
            {
                config.PickupRadius = 0f;
                sim.Step(Vector2.Zero);
            }

            int gems = sim.GemCount;
            Assert.That(gems, Is.GreaterThan(20));
            while (sim.Pickups.Length == 0) sim.Step(Vector2.Zero);
            config.PickupRadius = 1f;
            foreach (Pickup pickup in sim.Pickups.ToArray()) WalkTo(sim, pickup.Position);
            for (int i = 0; i < 90; i++) sim.Step(Vector2.Zero);
            Assert.That(sim.GemCount, Is.LessThan(gems / 2));
        }

        [Test]
        public void EnemiesDropBoostsNowAndThenAndTheyDoNotStayForever()
        {
            var config = new SimConfig
            {
                Chests = Array.Empty<ChestStats>(), PickupRadius = 0f, BoostReach = 0f, EnemyDamageScale = 0f, FirstLevelExperience = int.MaxValue
            };
            var sim = new CombatSim(config, 8, NoHelp);
            int seen = 0, before = 0;
            while (sim.Time < 170f)
            {
                sim.Step(Vector2.Zero);
                if (sim.Pickups.Length > before) seen++;
                before = sim.Pickups.Length;
                Assert.That(before, Is.LessThanOrEqualTo(2));
            }

            Assert.That(seen, Is.InRange(1, 8));
        }
    }
}

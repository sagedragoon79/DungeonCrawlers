using System;
using System.Linq;
using System.Numerics;
using DungeonCrawlers.Sim;
using NUnit.Framework;

namespace DungeonCrawlers.Tests
{
    /// <summary>Chests with a trap, and chests with teeth.</summary>
    [Parallelizable(ParallelScope.All)]
    public class ChestSecretTests
    {
        private static readonly HeroClass[] Plain = Enumerable.Repeat(HeroClass.Paladin, 4).ToArray();

        /// <summary>No other enemies, and one chest in sight from the start.</summary>
        private static SimConfig OneChest(float trap, float mimic) => new SimConfig
        {
            FirstWaveSpawnsPerSecond = 0f, SpawnsPerSecondPerWave = 0f, BossSeconds = 9999f, ChestTrapChance = trap, MimicChance = mimic,
            Chests = new[] { new ChestStats { LockSeconds = 6f, Coins = 3, Boosts = 1 } }
        };

        private static HeroClass[] With(HeroClass helper) => new[] { helper }.Concat(Plain).Take(4).ToArray();

        private static bool Has(CombatSim sim, SimEventType type) => sim.Events.Any(e => e.Type == type);

        private static float PlayUntil(CombatSim sim, Func<bool> done, bool walks = true, float seconds = 30f)
        {
            float start = sim.Time;
            do
            {
                Vector2 way = sim.Chests.Count == 0 ? Vector2.Zero : sim.Chests[0].Position - sim.PartyPosition;
                sim.Step(walks && way.Length() > 1.5f ? Vector2.Normalize(way) : Vector2.Zero);
                Assert.That(sim.Time - start, Is.LessThan(seconds), "it never happened");
            } while (!done());

            return sim.Time - start;
        }

        private static float SecondsToNotice(HeroSetup[] party)
        {
            var sim = new CombatSim(OneChest(1f, 0f), 5, party);
            return PlayUntil(sim, () => Has(sim, SimEventType.ChestTrapFound), false);
        }

        private static HeroSetup[] Party(HeroClass first, Race race = null)
        {
            var config = new SimConfig();
            HeroSetup[] party = With(first).Select(c => new HeroSetup(c, config.StatsFor(c).Clone())).ToArray();
            race?.ApplyTo(party[0].Stats);
            return party;
        }

        [Test]
        public void ATrapShowsAfterFiveSecondsOrHalfThatWithAScout()
        {
            Assert.That(SecondsToNotice(Party(HeroClass.Paladin)), Is.EqualTo(5f).Within(0.1f));
            foreach (HeroClass scout in new[] { HeroClass.Ranger, HeroClass.Rogue, HeroClass.Bard })
                Assert.That(SecondsToNotice(Party(scout)), Is.EqualTo(2.5f).Within(0.1f), scout.ToString());
            Assert.That(SecondsToNotice(Party(HeroClass.Paladin, Race.Halfling)), Is.EqualTo(2.5f).Within(0.1f));
        }

        [Test]
        public void AKnownTrapHasToBeDisarmedBeforeTheLock()
        {
            var sim = new CombatSim(OneChest(1f, 0f), 5, Plain);
            PlayUntil(sim, () => Has(sim, SimEventType.ChestTrapFound));
            Chest chest = sim.Chests[0];
            float lockBefore = chest.Progress;
            float wait = PlayUntil(sim, () => chest.TrapIsDisarmed);
            Assert.That(wait, Is.EqualTo(sim.Config.ChestDisarmSeconds).Within(0.1f));
            Assert.That(chest.Progress, Is.EqualTo(lockBefore));
            PlayUntil(sim, () => chest.IsOpen);
            Assert.That((sim.ChestsOpened, sim.TrapsDisarmed, sim.ChestTrapsDisarmed, sim.Hazards.Length), Is.EqualTo((1, 1, 1, 0)));
        }

        [Test]
        public void AScoutDisarmsFaster()
        {
            var sim = new CombatSim(OneChest(1f, 0f), 5, With(HeroClass.Rogue));
            // Close by first, so only the work itself is measured.
            PlayUntil(sim, () => sim.Chests.Count > 0 && Vector2.Distance(sim.Chests[0].Position, sim.PartyPosition) < 2f && sim.Chests[0].TrapIsFound);
            Assert.That(PlayUntil(sim, () => sim.Chests[0].TrapIsDisarmed), Is.LessThan(sim.Config.ChestDisarmSeconds * 0.4f));
        }

        [Test]
        public void AHastyPartySetsTheTrapOffAndCanRunFromIt()
        {
            foreach (bool runs in new[] { false, true })
            {
                SimConfig config = OneChest(1f, 0f);
                config.Chests[0].LockSeconds = 0.5f;
                var sim = new CombatSim(config, 5, Plain);
                float full = sim.Heroes.Sum(h => h.Health);
                Chest chest = null;
                while (chest == null || !chest.IsOpen)
                {
                    sim.Step(chest == null ? Vector2.Zero : Vector2.Normalize(chest.Position - sim.PartyPosition));
                    chest = sim.Chests.FirstOrDefault();
                }

                Assert.That(Has(sim, SimEventType.ChestTrapSprung) && Has(sim, SimEventType.ChestOpened));
                Vector2 away = Vector2.Normalize(sim.PartyPosition - chest.Position);
                for (int i = 0; i < 90; i++) sim.Step(runs ? away : -away);
                float left = sim.Heroes.Sum(h => h.Health);
                Assert.That(left, runs ? Is.GreaterThan(full * 0.95f) : Is.LessThan(full * 0.9f));
                Assert.That(sim.ChestTrapsSprung, Is.EqualTo(1));
                if (!runs) Assert.That(sim.Heroes.Sum(h => h.HealthLostTo(HurtBy.ChestTrap)), Is.GreaterThan(0f));
            }
        }

        [Test]
        public void AMimicAttacksWhenTheLockIsHalfOpenAndLeavesItsTreasure()
        {
            var sim = new CombatSim(OneChest(0f, 1f), 5, Plain);
            float full = sim.Heroes.Sum(h => h.Health);
            PlayUntil(sim, () => Has(sim, SimEventType.MimicWoke));
            Chest chest = sim.Chests[0];
            Assert.That(chest.Progress, Is.EqualTo(0.5f).Within(0.02f));
            Assert.That((chest.IsOpen, chest.IsAwake, sim.ChestsOpened, sim.EnemyCount), Is.EqualTo((true, true, 0, 1)));
            PlayUntil(sim, () => sim.Heroes.Sum(h => h.Health) < full - 5f, false, 3f);
            PlayUntil(sim, () => Has(sim, SimEventType.ChestOpened), false, 60f);
            Assert.That((sim.ChestsOpened, sim.EnemyCount, sim.MimicsMet), Is.EqualTo((1, 0, 1)));
            Assert.That(sim.Heroes.Sum(h => h.HealthLostTo(HurtBy.Mimic)), Is.GreaterThan(5f));
            Assert.That(sim.Pickups.Length, Is.EqualTo(3 + sim.Config.MimicCoins + 1));
            Assert.That(sim.ItemDrops.Any(d => d.Item.Quality >= Rarity.Rare));
        }

        [Test]
        public void AMimicWaitsWhileTheRoomIsFull()
        {
            SimConfig config = OneChest(0f, 1f);
            config.MaxEnemies = 0;
            var sim = new CombatSim(config, 5, Plain);
            PlayUntil(sim, () => sim.Chests.Count > 0 && sim.Chests[0].Progress >= 1f);
            for (int i = 0; i < 60; i++) sim.Step(Vector2.Zero);
            Assert.That((sim.Chests[0].IsOpen, sim.ChestsOpened), Is.EqualTo((false, 0)));
        }

        [Test]
        public void GoldenChestsAreNeverMimicsAndTheSharesHold()
        {
            int mimics = 0, traps = 0, others = 0;
            for (int seed = 1; seed <= 150; seed++)
            {
                SimConfig config = OneChest(new SimConfig().ChestTrapChance, new SimConfig().MimicChance);
                config.Chests = new SimConfig().Chests;
                foreach (ChestStats stats in config.Chests) stats.AppearsAt = 0f;
                var sim = new CombatSim(config, seed, Plain);
                for (int i = 0; i < 5; i++) sim.Step(Vector2.Zero);
                Assert.That(sim.Chests.Count, Is.EqualTo(4));
                foreach (Chest chest in sim.Chests)
                {
                    if (chest.Stats.IsGolden) Assert.That(chest.Secret, Is.Not.EqualTo(ChestSecret.Mimic));
                    else if (chest.Secret == ChestSecret.Mimic) mimics++;
                    else if (chest.Secret == ChestSecret.Trap) traps++;
                    else others++;
                }
            }

            Assert.That(mimics / 450f, Is.EqualTo(0.2f).Within(0.06f));
            Assert.That(traps / 450f, Is.EqualTo(0.28f).Within(0.06f));
            Assert.That(others, Is.GreaterThan(0));
        }

        [Test, Explicit("Prints how much traps and mimics in chests change a run on a map, with and without a scout.")]
        public void SecretReport([Values] bool hasScout, [Values] bool hasSecrets)
        {
            const int runs = 80;
            HeroClass[] party = { HeroClass.Paladin, hasScout ? HeroClass.Ranger : HeroClass.Warlock, HeroClass.Wizard, HeroClass.Cleric };
            var all = Enumerable.Range(1, runs).AsParallel().Select(seed =>
            {
                var config = new SimConfig { EnemyHealthScale = 1.3f, EnemyDamageScale = 1.3f };
                if (!hasSecrets) config.ChestTrapChance = config.MimicChance = 0f;
                Dungeon.All[seed % 5].ApplyTo(config);
                var sim = new CombatSim(config, seed, party) { AutoCast = true };
                int found = 0, sprung = 0, woke = 0, died = 0;
                Vector2 move = Vector2.Zero;
                for (int i = 0; !sim.IsOver && sim.Time < 400f; i++)
                {
                    if (sim.IsChoosing) sim.Choose(0);
                    Bots.DecideAtGate(sim);
                    if (i % 12 == 0) move = Bots.Kite(sim);
                    sim.Step(move);
                    foreach (SimEvent e in sim.Events)
                    {
                        if (e.Type == SimEventType.ChestTrapFound) found++;
                        if (e.Type == SimEventType.ChestTrapSprung) sprung++;
                        if (e.Type == SimEventType.MimicWoke) woke++;
                        if (e.Type == SimEventType.ChestOpened && sim.Chests[e.Subject].IsAwake) died++;
                    }
                }

                return (Won: sim.Outcome == RunOutcome.Won, found, sprung, woke, died, sim.ChestsOpened, Rare: sim.FoundItems.Count(i => i.Quality >= Rarity.Rare));
            }).ToArray();
            TestContext.WriteLine($"REPORT scout {hasScout}, secrets {hasSecrets}: won {100 * all.Count(r => r.Won) / runs}%, chests {all.Average(r => r.ChestsOpened):0.0}, " +
                $"traps found {all.Average(r => r.found):0.00}, sprung {all.Average(r => r.sprung):0.00}, mimics {all.Average(r => r.woke):0.00}, killed {all.Average(r => r.died):0.00}, rare or better {all.Average(r => r.Rare):0.0}");
        }
    }
}

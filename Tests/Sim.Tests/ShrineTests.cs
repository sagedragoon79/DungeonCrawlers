using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using DungeonCrawlers.Sim;
using NUnit.Framework;

namespace DungeonCrawlers.Tests
{
    [Parallelizable(ParallelScope.All)]
    public class ShrineTests
    {
        private static readonly HeroClass[] NoPrayer = Enumerable.Repeat(HeroClass.Ranger, 4).ToArray();

        private static HeroClass[] With(params HeroClass[] heroes) => heroes.Concat(NoPrayer).Take(4).ToArray();

        /// <summary>No enemies, and one shrine right at the start.</summary>
        private static SimConfig OneShrine(ShrineKind kind) => new SimConfig
        {
            FirstWaveSpawnsPerSecond = 0f, SpawnsPerSecondPerWave = 0f, BossSeconds = 9999f, Chests = Array.Empty<ChestStats>(),
            Shrines = new[] { new ShrineStats { Kind = kind, ChargeSeconds = 7f } }
        };

        private static CombatSim WalkToShrine(ShrineKind kind, HeroClass[] party, SimConfig config = null, int seed = 5)
        {
            var sim = new CombatSim(config ?? OneShrine(kind), seed, party);
            sim.Step(Vector2.Zero);
            while (Vector2.Distance(sim.PartyPosition, sim.Shrines[0].Position) > sim.Config.ChestRadius)
                sim.Step(Vector2.Normalize(sim.Shrines[0].Position - sim.PartyPosition));
            return sim;
        }

        private static float SecondsToCharge(CombatSim sim)
        {
            float start = sim.Time;
            while (sim.Offer == null)
            {
                sim.Step(Vector2.Zero);
                Assert.That(sim.Time - start, Is.LessThan(30f), "the shrine never charged");
            }

            return sim.Time - start;
        }

        private static CombatSim Charged(ShrineKind kind, HeroClass[] party, SimConfig config = null, int seed = 5)
        {
            CombatSim sim = WalkToShrine(kind, party, config, seed);
            SecondsToCharge(sim);
            return sim;
        }

        private static CombatSim BlessedWith(BlessingKind kind)
        {
            for (int seed = 1; seed < 100; seed++)
            {
                CombatSim sim = Charged(ShrineKind.Altar, NoPrayer, null, seed);
                int index = sim.Offer.Blessings.ToList().FindIndex(b => b.Kind == kind);
                if (index < 0) continue;
                sim.Choose(index);
                return sim;
            }

            throw new AssertionException($"no altar offered {kind}");
        }

        [Test]
        public void PrayerChargesAnAltarFasterButNotAnIdol()
        {
            float Charge(ShrineKind kind, params HeroClass[] heroes) => SecondsToCharge(WalkToShrine(kind, With(heroes)));

            Assert.That(Charge(ShrineKind.Altar), Is.EqualTo(7f).Within(0.1f));
            Assert.That(Charge(ShrineKind.Altar, HeroClass.Cleric), Is.EqualTo(4f).Within(0.1f));
            Assert.That(Charge(ShrineKind.Altar, HeroClass.Paladin), Is.EqualTo(4f).Within(0.1f));
            Assert.That(Charge(ShrineKind.Altar, HeroClass.Cleric, HeroClass.Cleric), Is.EqualTo(4f).Within(0.1f));
            Assert.That(Charge(ShrineKind.Altar, HeroClass.Paladin, HeroClass.Cleric), Is.EqualTo(2.8f).Within(0.1f));
            Assert.That(Charge(ShrineKind.Altar, HeroClass.Rogue), Is.EqualTo(7f).Within(0.1f));
            Assert.That(Charge(ShrineKind.Idol, HeroClass.Paladin, HeroClass.Cleric), Is.EqualTo(7f).Within(0.1f));
        }

        [Test]
        public void TheRunWaitsForAnAnswerAndTheShrineAsksOnce()
        {
            CombatSim sim = Charged(ShrineKind.Altar, NoPrayer);
            float time = sim.Time;
            sim.Step(Vector2.UnitX);
            Assert.That(sim.Time, Is.EqualTo(time));
            Assert.That(sim.IsChoosing);
            Assert.That(sim.Offer.Blessings.Distinct().Count(), Is.EqualTo(3));

            Blessing chosen = sim.Offer.Blessings[1];
            sim.Choose(1);
            Assert.That(sim.Blessings, Is.EqualTo(new[] { chosen }));
            for (int i = 0; i < 20 * 60; i++) sim.Step(Vector2.Zero);
            Assert.That(sim.IsChoosing, Is.False);
            Assert.That(sim.Time, Is.GreaterThan(time + 19f));
        }

        [Test]
        public void UpgradeCardsThatArriveTogetherWithAShrineWaitForIt()
        {
            SimConfig config = OneShrine(ShrineKind.Altar);
            config.FirstWaveSpawnsPerSecond = 3f;
            config.PickupRadius = 99f;
            config.EnemyDamageScale = 0f;
            config.FirstLevelExperience = int.MaxValue;
            CombatSim sim = WalkToShrine(ShrineKind.Altar, NoPrayer, config);
            // Stop one step short of a full charge, and let the experience so far be enough for a level in that step.
            while (sim.Shrines[0].Progress < 1f - 1.5f * CombatSim.StepSeconds / 7f) sim.Step(Vector2.Zero);
            Assert.That(sim.Experience, Is.GreaterThan(0));
            Assert.That(sim.Offer, Is.Null);
            config.FirstLevelExperience = 1;
            config.ExtraExperiencePerLevel = 1000;
            for (int i = 0; i < 3 && sim.Offer == null; i++) sim.Step(Vector2.Zero);
            Assert.That(sim.Offer, Is.Not.Null);
            Assert.That(sim.Choices, Is.Not.Empty);
            Assert.That(sim.Blessings, Is.Empty);
            int cards = sim.Choices.Count;
            sim.Choose(0);
            Assert.That(sim.Blessings.Count, Is.EqualTo(1));
            Assert.That(sim.Offer, Is.Null);
            Assert.That(sim.Choices.Count, Is.EqualTo(cards));
        }

        [Test]
        public void EveryBlessingHelpsTheWholeParty()
        {
            HeroStats before = new SimConfig().Ranger;
            HeroStats After(BlessingKind kind) => BlessedWith(kind).Heroes[3].Stats;

            Assert.That(Blessing.All.Select(b => b.Kind), Is.EqualTo(Enum.GetValues(typeof(BlessingKind))));
            Assert.That(After(BlessingKind.War).Damage, Is.EqualTo(before.Damage * 1.12f).Within(0.01f));
            Assert.That(After(BlessingKind.Swiftness).Cooldown, Is.LessThan(before.Cooldown));
            Assert.That(After(BlessingKind.Stone).DamageTaken, Is.EqualTo(0.88f));
            Assert.That(After(BlessingKind.Insight).SignatureCooldown, Is.LessThan(before.SignatureCooldown));

            CombatSim life = BlessedWith(BlessingKind.Life);
            Assert.That(life.Heroes, Is.All.Matches<Hero>(h => h.Stats.MaxHealth > before.MaxHealth && h.Health == h.Stats.MaxHealth));

            CombatSim renewal = BlessedWith(BlessingKind.Renewal);
            renewal.Heroes[2].Health = 10f;
            for (int i = 0; i < 600; i++) renewal.Step(Vector2.Zero);
            Assert.That(renewal.Heroes[2].Health, Is.EqualTo(10f + before.MaxHealth * 0.1f).Within(0.2f));

            CombatSim wind = BlessedWith(BlessingKind.Wind);
            Vector2 from = wind.PartyPosition;
            wind.Step(from.X > 0f ? -Vector2.UnitX : Vector2.UnitX);
            // Four Rangers also share the Wild trait.
            float usual = wind.Config.PartySpeed * wind.Config.WildSpeed;
            Assert.That((wind.PartyPosition - from).Length() / CombatSim.StepSeconds, Is.EqualTo(usual * 1.15f).Within(0.01f));
        }

        [Test]
        public void AnIdolPaysGoldForCursesUnlessLeftAlone()
        {
            CombatSim sim = Charged(ShrineKind.Idol, NoPrayer);
            sim.Choose(0);
            Assert.That((sim.Gold, sim.Curses), Is.EqualTo((0f, 0)));
            Assert.That(sim.Shrines[0].IsOpen);

            for (int i = 0; i < sim.Config.Bargains.Length; i++)
            {
                SimConfig config = OneShrine(ShrineKind.Idol);
                config.GoldScale = 2f;
                sim = Charged(ShrineKind.Idol, NoPrayer, config);
                sim.Choose(i + 1);
                Assert.That((sim.Gold, sim.Curses), Is.EqualTo((config.Bargains[i].Gold * 2f, config.Bargains[i].Curses)));
            }
        }

        [Test]
        public void AStandingWarlockCarriesOneCurse()
        {
            CombatSim sim = Charged(ShrineKind.Idol, With(HeroClass.Warlock, HeroClass.Warlock));
            Assert.That(sim.Config.Bargains.Select(sim.CursesOf), Is.EqualTo(new[] { 0, 2 }));
            sim.Heroes[0].IsDown = true;
            Assert.That(sim.CursesOf(sim.Config.Bargains[1]), Is.EqualTo(2));
            sim.Heroes[1].IsDown = true;
            Assert.That(sim.CursesOf(sim.Config.Bargains[1]), Is.EqualTo(3));
        }

        [Test]
        public void CursesStrengthenEnemiesAlreadyHereAndThoseStillToCome()
        {
            SimConfig config = OneShrine(ShrineKind.Idol);
            config.FirstWaveSpawnsPerSecond = 1f;
            config.EnemyHealthGrowthPerWave = 0f;
            config.EnemyDamageScale = 0f;
            config.Ranger.Damage = config.Ranger.SignatureDamage = 0f;
            CombatSim sim = Charged(ShrineKind.Idol, NoPrayer, config);
            Assert.That(sim.EnemyCount, Is.GreaterThan(3));
            int before = sim.EnemyCount;
            sim.Choose(2);
            for (int i = 0; i < 300; i++) sim.Step(Vector2.Zero);
            Assert.That(sim.EnemyCount, Is.GreaterThan(before));
            foreach (Enemy enemy in sim.Enemies)
                Assert.That(enemy.MaxHealth, Is.EqualTo(config.StatsFor(enemy.Type).Health * (1f + 3f * config.CurseEnemyHealth)).Within(0.01f));
        }

        [Test]
        public void CursedEnemiesHurtMore()
        {
            float LostWith(int answer)
            {
                SimConfig config = OneShrine(ShrineKind.Idol);
                config.Ranger.MaxHealth = 1e6f;
                // The gold of the idol would draw a crowd.
                config.CrowdPerHaulLevel = 0f;
                // Nobody dies, so both runs meet the same enemies.
                config.Ranger.Damage = config.Ranger.SignatureDamage = 0f;
                config.Ranger.Auto = AutoAbility.None;
                CombatSim sim = Charged(ShrineKind.Idol, NoPrayer, config);
                sim.Choose(answer);
                config.FirstWaveSpawnsPerSecond = 1f;
                for (int i = 0; i < 1800; i++) sim.Step(Vector2.Zero);
                return sim.Heroes.Sum(h => h.Stats.MaxHealth - h.Health);
            }

            Assert.That(LostWith(2) / LostWith(0), Is.EqualTo(1f + 3f * new SimConfig().CurseEnemyDamage).Within(0.02f));
        }

        [Test]
        public void AnIdolSleepsOnceTheBossIsHereButAnAltarDoesNot([Values] ShrineKind kind)
        {
            SimConfig config = OneShrine(kind);
            config.BossSeconds = 0.5f;
            config.EnemyDamageScale = 0f;
            CombatSim sim = WalkToShrine(kind, NoPrayer, config);
            for (int i = 0; i < 8 * 60; i++) sim.Step(Vector2.Zero);
            Assert.That(sim.Offer != null, Is.EqualTo(kind == ShrineKind.Altar));
            Assert.That(sim.Shrines[0].IsOpen);
        }

        [Test]
        public void ShrinesKeepClearOfChestsCagesAndWalls([Values] DungeonKind kind)
        {
            for (int seed = 1; seed <= 40; seed++)
            {
                var config = new SimConfig { Captive = new Captive(HeroClass.Bard, Race.Elf) };
                Dungeon.All.First(d => d.Kind == kind).ApplyTo(config);
                config.FirstWaveSpawnsPerSecond = config.SpawnsPerSecondPerWave = config.CaptiveAppearsAt = 0f;
                foreach (ShrineStats shrine in config.Shrines) shrine.AppearsAt = 0f;
                config.Chests = config.Chests.Take(1).ToArray();
                config.Chests[0].AppearsAt = 0f;
                var sim = new CombatSim(config, seed, NoPrayer);
                Bots.RevealMap(sim);
                for (int i = 0; i < 5; i++) sim.Step(Vector2.Zero);

                Assert.That(sim.Shrines.Count, Is.EqualTo(2));
                Vector2[] places = sim.Shrines.Select(s => s.Position).Append(sim.Chests[0].Position).Append(sim.Cage.Position).ToArray();
                for (int a = 0; a < places.Length; a++)
                {
                    Assert.That(MathF.Abs(places[a].X), Is.LessThan(config.RoomHalfSize.X - 1.4f));
                    Assert.That(MathF.Abs(places[a].Y), Is.LessThan(config.RoomHalfSize.Y - 1.4f));
                    Assert.That(sim.Pillars.All(p => Vector2.Distance(p.Position, places[a]) >= p.Radius + 1.4f));
                    for (int b = 0; b < a; b++)
                        Assert.That(Vector2.Distance(places[a], places[b]), Is.GreaterThan(1.5f), $"seed {seed}");
                }
            }
        }

        [Test, Explicit("Compares the blessings. Used to tune them.")]
        public void BlessingReport()
        {
            Report("No shrines", null, 0);
            foreach (Blessing blessing in Blessing.All)
                Report(blessing.Name, offered => offered.ToList().IndexOf(blessing), 0);
        }

        [Test, Explicit("Compares the bargains, with a party that also got a blessing. Used to tune them.")]
        public void BargainReport()
        {
            Report("Stone, no bargain", offered => offered.ToList().FindIndex(b => b.Kind == BlessingKind.Stone), 0);
            Report("Stone, handful", offered => offered.ToList().FindIndex(b => b.Kind == BlessingKind.Stone), 1);
            Report("Stone, hoard", offered => offered.ToList().FindIndex(b => b.Kind == BlessingKind.Stone), 2);
            var warlock = new[] { HeroClass.Paladin, HeroClass.Warlock, HeroClass.Wizard, HeroClass.Cleric };
            for (int i = 0; i < 3; i++)
                Report($"Warlock, bargain {i}", offered => offered.ToList().FindIndex(b => b.Kind == BlessingKind.Stone), i, warlock);
        }

        private static void Report(string label, Func<IReadOnlyList<Blessing>, int> bless, int bargain, HeroClass[] party = null)
        {
            foreach (bool casual in new[] { false, true })
            {
                CombatSim[] runs = Enumerable.Range(1, 150).AsParallel().Select(seed =>
                {
                    float scale = casual ? 1f : 1.4f;
                    var config = new SimConfig { EnemyHealthScale = scale, EnemyDamageScale = scale, BlessingsPerAltar = Blessing.All.Count };
                    if (bless == null) config.Shrines = Array.Empty<ShrineStats>();
                    var sim = new CombatSim(config, seed, party) { AutoCast = !casual };
                    var random = new Random(seed);
                    Vector2 move = Vector2.Zero;
                    for (int step = 0; !sim.IsOver && sim.Time < 500f; step++)
                    {
                        if (sim.Offer != null) sim.Choose(sim.Offer.Kind == ShrineKind.Altar ? bless(sim.Offer.Blessings) : bargain);
                        else if (sim.IsChoosing) sim.Choose(casual ? random.Next(sim.Choices.Count) : 0);
                        Bots.DecideAtGate(sim);
                        if (!casual || step % 12 == 0) move = Bots.Kite(sim);
                        if (casual && random.Next(600) == 0) sim.RequestCast(random.Next(CombatSim.PartySize));
                        sim.Step(move);
                    }

                    return sim;
                }).ToArray();
                TestContext.WriteLine($"{label,-28} {(casual ? "casual x1" : "sharp x1.4"),-10} won {runs.Count(r => r.Outcome == RunOutcome.Won) / 1.5f:0}%, " +
                                      $"{runs.Average(r => r.Time):0}s, gold {runs.Average(r => r.Gold):0}, level {runs.Average(r => r.Level):0.0}, " +
                                      $"blessed {runs.Count(r => r.Blessings.Count > 0) / 1.5f:0}%, idol {runs.Count(r => r.Shrines.Count > 1 && r.Shrines[1].Progress >= 1f) / 1.5f:0}%");
            }
        }
    }
}

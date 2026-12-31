using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using DungeonCrawlers.Sim;
using NUnit.Framework;

namespace DungeonCrawlers.Tests
{
    [Parallelizable(ParallelScope.All)]
    public class SurpriseTests
    {
        private static readonly HeroClass[] Rangers = Enumerable.Repeat(HeroClass.Ranger, 4).ToArray();

        /// <summary>An empty room with one surprise right at the start, and heroes who hurt nobody.</summary>
        private static SimConfig Quiet(SurpriseKind kind)
        {
            var config = new SimConfig
            {
                FirstWaveSpawnsPerSecond = 0f, SpawnsPerSecondPerWave = 0f, BossSeconds = 9999f, Chests = Array.Empty<ChestStats>(),
                Shrines = Array.Empty<ShrineStats>(), Surprises = new[] { kind }, SurprisesAt = new[] { 0f }
            };
            foreach (HeroClass heroClass in Enum.GetValues(typeof(HeroClass)))
            {
                config.StatsFor(heroClass).Auto = AutoAbility.None;
                HeroStats stats = config.StatsFor(heroClass);
                stats.Damage = stats.SignatureDamage = stats.CurseDamage = 0f;
            }

            return config;
        }

        private static HeroClass[] With(HeroClass first) => new[] { first, HeroClass.Ranger, HeroClass.Ranger, HeroClass.Ranger };

        private static void Wait(CombatSim sim, float seconds, Vector2 move = default)
        {
            for (int i = 0; i < seconds * 60f; i++) sim.Step(move);
        }

        private static void WalkTo(CombatSim sim, Vector2 place, float near = 0.2f)
        {
            float limit = sim.Time + 30f;
            while (Vector2.Distance(sim.PartyPosition, place) > near)
            {
                sim.Step(Vector2.Normalize(place - sim.PartyPosition));
                Assert.That(sim.Time, Is.LessThan(limit), "the party never got there");
            }
        }

        private static bool Has(CombatSim sim, SimEventType type) => sim.Events.Any(e => e.Type == type);

        private static void PlayUntil(CombatSim sim, Func<bool> done, float seconds = 60f)
        {
            float limit = sim.Time + seconds;
            while (!done())
            {
                sim.Step(Vector2.Zero);
                Assert.That(sim.Time, Is.LessThan(limit), "it never happened");
            }
        }

        private static Enemy Goblin(CombatSim sim) => sim.Enemies.ToArray().Single(e => e.Type == EnemyType.Goblin);

        // Which surprises come

        [Test]
        public void AProfileDrawsOneOrTwoDifferentSurprises()
        {
            var seen = new HashSet<SurpriseKind>();
            var counts = new HashSet<int>();
            for (int seed = 1; seed <= 60; seed++)
            {
                Assert.That(Surprise.Draw(1, new SimRandom(seed)).Length, Is.EqualTo(1));
                SurpriseKind[] drawn = Surprise.Draw(2, new SimRandom(seed));
                Assert.That(drawn, Is.Unique);
                counts.Add(drawn.Length);
                seen.UnionWith(drawn);
            }

            Assert.That(counts, Is.EquivalentTo(new[] { 1, 2 }));
            Assert.That(seen, Is.EquivalentTo(Surprise.All));
            Assert.That(new Profile().StartRun(new SimConfig(), 3).Config.Surprises.Length, Is.EqualTo(1));
            Assert.That(new Profile().StartRun(new SimConfig { Surprises = Array.Empty<SurpriseKind>() }, 3).Config.Surprises, Is.Empty);
        }

        [Test]
        public void EverythingButTheVaultIsOverWhenTheBossArrives([Values] SurpriseKind kind)
        {
            SimConfig config = Quiet(kind);
            config.BossSeconds = 12f;
            config.EnemyDamageScale = 0f;
            config.FirstWaveSpawnsPerSecond = 3f;
            config.Chests = new[] { new ChestStats { LockSeconds = 99f } };
            var sim = new CombatSim(config, 4, Rangers);
            Wait(sim, 13f);
            Assert.That(sim.BossHealth, Is.GreaterThan(0f));
            Assert.That((sim.GoblinIsHere, sim.SoulTime, sim.Souls.Count, sim.IsDark, sim.Braziers.Count, sim.IsWaking),
                Is.EqualTo((false, 0f, 0, false, 0, false)));
            Assert.That(sim.Enemies.ToArray().Any(e => e.Type == EnemyType.Goblin), Is.False);
            Assert.That(sim.CrackedWall != null, Is.EqualTo(kind == SurpriseKind.CrackedWall));
        }

        [Test]
        public void NothingOfASurpriseIsLeftOnTheNextFloor([Values] SurpriseKind kind)
        {
            SimConfig config = Quiet(kind);
            config.BossSeconds = 1f;
            config.EnemyDamageScale = 0f;
            config.Ranger.Damage = 1e6f;
            var sim = new CombatSim(config, 4, Rangers);
            while (!sim.AtGate)
            {
                if (sim.IsChoosing) sim.Choose(0);
                sim.Step(sim.IsEscaping ? Vector2.Normalize(sim.GatePosition - sim.PartyPosition) : Vector2.Zero);
                Assert.That(sim.Time, Is.LessThan(120f));
            }

            sim.GoDeeper();
            Wait(sim, 1f);
            Assert.That(sim.CrackedWall, Is.Null);
            Assert.That(sim.VaultIsOpen, Is.False);
            Assert.That(sim.IsDark || sim.IsWaking || sim.GoblinIsHere, Is.False);
        }

        // The goblin

        private static CombatSim WithGoblin(int seed = 5)
        {
            SimConfig config = Quiet(SurpriseKind.TreasureGoblin);
            config.Chests = new[] { new ChestStats { LockSeconds = 6f, Coins = 3, Boosts = 2 } };
            return new CombatSim(config, seed, Rangers);
        }

        [Test]
        public void AGoblinStealsAChestAndIsGoneIfNobodyStopsIt()
        {
            CombatSim sim = WithGoblin();
            PlayUntil(sim, () => sim.GoblinFlees);
            Chest chest = sim.Chests[0];
            Assert.That(sim.Loot, Is.SameAs(chest));
            Assert.That(chest.IsStolen && chest.IsOpen);
            Assert.That(sim.ChestsOpened, Is.Zero);
            PlayUntil(sim, () => Has(sim, SimEventType.GoblinEscaped), sim.Config.GoblinSeconds + 1f);
            Assert.That(sim.GoblinIsHere, Is.False);
            Assert.That(sim.EnemyCount, Is.Zero);
            Assert.That(sim.Pickups.Length, Is.Zero);
            Assert.That(sim.ChestsOpened, Is.Zero);
        }

        [Test]
        public void ACaughtGoblinDropsItsCoinsAndTheChest()
        {
            CombatSim sim = WithGoblin();
            PlayUntil(sim, () => sim.GoblinFlees);
            sim.Config.Ranger.Damage = 0f;
            foreach (Hero hero in sim.Heroes) hero.Stats.Damage = 1e5f;
            while (sim.GoblinIsHere) sim.Step(Vector2.Normalize(Goblin(sim).Position - sim.PartyPosition));
            Assert.That(Has(sim, SimEventType.GoblinCaught));
            Assert.That((sim.ChestsOpened, sim.GoblinsCaught, sim.GoblinIsHere), Is.EqualTo((1, 1, false)));
            Assert.That(sim.Pickups.ToArray().Count(p => p.Type != PickupType.Coins) + sim.BoostsTaken, Is.GreaterThanOrEqualTo(2));
        }

        [Test]
        public void AGoblinThatComesTooLateRunsWithOnlyItsOwnCoins()
        {
            CombatSim sim = WithGoblin();
            sim.Config.Chests[0].LockSeconds = 0.01f;
            Wait(sim, 0.05f);
            WalkTo(sim, sim.Chests[0].Position, 2.5f);
            PlayUntil(sim, () => sim.GoblinFlees);
            if (sim.ChestsOpened == 0) Assert.Ignore("the goblin was faster");
            Assert.That(sim.Loot, Is.Null);
            Assert.That(sim.Chests[0].IsStolen, Is.False);
        }

        [Test]
        public void AGoblinWaitsForAChestAndHurtsNobody()
        {
            CombatSim sim = WithGoblin();
            sim.Config.Chests[0].AppearsAt = 5f;
            Wait(sim, 4f);
            Assert.That(sim.GoblinIsHere, Is.False);
            Wait(sim, 3f);
            Assert.That(Goblin(sim).Health, Is.GreaterThan(0f));
            Wait(sim, 20f);
            Assert.That(sim.Heroes, Is.All.Matches<Hero>(h => h.Health == h.Stats.MaxHealth));
        }

        // Souls

        private static CombatSim WithSouls(HeroClass first, float damage = 1e5f)
        {
            SimConfig config = Quiet(SurpriseKind.RestlessSouls);
            config.FirstWaveSpawnsPerSecond = 3f;
            config.EnemyDamageScale = 0f;
            config.SoulChance = 1f;
            config.FirstLevelExperience = int.MaxValue;
            foreach (HeroClass heroClass in Enum.GetValues(typeof(HeroClass))) config.StatsFor(heroClass).Damage = damage;
            return new CombatSim(config, 7, With(first));
        }

        [Test]
        public void SoulsRiseAsWraithsThatLeaveNone()
        {
            CombatSim sim = WithSouls(HeroClass.Ranger);
            PlayUntil(sim, () => sim.Souls.Count > 0);
            // From here on nothing new comes, and the party keeps away from the souls.
            sim.Config.FirstWaveSpawnsPerSecond = 0f;
            foreach (Hero hero in sim.Heroes) hero.Stats.Damage = 0f;
            sim.Config.SoulReach = 0f;
            PlayUntil(sim, () => Has(sim, SimEventType.SoulRose), sim.Config.SoulRiseSeconds + 1f);
            Assert.That(sim.Enemies.ToArray().Any(e => e.Type == EnemyType.Wraith && e.IsRisen));
            Wait(sim, sim.Config.SoulRiseSeconds);
            Assert.That(sim.Souls, Is.Empty);
            foreach (Hero hero in sim.Heroes) hero.Stats.Damage = 1e5f;
            PlayUntil(sim, () => !sim.Enemies.ToArray().Any(e => e.IsRisen));
            Assert.That(sim.Souls, Is.Empty);
        }

        [Test]
        public void EveryFewFreedSoulsLeaveABoostAndHolyHeroesReachFurther()
        {
            CombatSim sim = WithSouls(HeroClass.Cleric);
            Assert.That(sim.SoulReach, Is.EqualTo(sim.Config.HolySoulReach));
            sim.Heroes[0].IsDown = true;
            Assert.That(sim.SoulReach, Is.EqualTo(sim.Config.SoulReach));
            sim.Config.SoulReach = sim.Config.HolySoulReach = 99f;
            sim.Config.DropChancePerExperience = 0f;
            PlayUntil(sim, () => sim.SoulsFreed == sim.Config.SoulsPerBoost - 1);
            Assert.That(sim.Pickups.Length + sim.BoostsTaken, Is.Zero);
            PlayUntil(sim, () => sim.SoulsFreed == sim.Config.SoulsPerBoost);
            Assert.That(sim.Pickups.Length + sim.BoostsTaken, Is.EqualTo(1));
        }

        // The vault

        private static CombatSim AtWall(HeroClass first, int seed = 3) => AtWall(With(first).Select(c => Fresh(c)).ToArray(), seed);

        private static CombatSim AtWall(HeroSetup[] party, int seed = 3)
        {
            var sim = new CombatSim(Quiet(SurpriseKind.CrackedWall), seed, party);
            sim.Step(Vector2.Zero);
            WalkTo(sim, sim.CrackedWall.Position, sim.Config.ChestRadius);
            return sim;
        }

        /// <param name="isSecond">The hero has taken the prestige class on top of another one.</param>
        private static HeroSetup Fresh(HeroClass heroClass, Race race = null, string prestige = null, bool isSecond = false)
        {
            HeroStats stats = Quiet(SurpriseKind.CrackedWall).StatsFor(heroClass);
            PrestigeClass chosen = PrestigeClass.For(heroClass).FirstOrDefault(p => p.Id == prestige);
            chosen?.ApplyTo(stats);
            return new HeroSetup(heroClass, stats, isSecond ? PrestigeClass.For(heroClass).First(p => p != chosen) : chosen) { Race = race };
        }

        private static float SecondsToBreak(params HeroSetup[] strong)
        {
            CombatSim sim = AtWall(strong.Concat(With(HeroClass.Ranger).Select(c => Fresh(c))).Take(4).ToArray());
            float start = sim.Time;
            PlayUntil(sim, () => sim.VaultIsOpen);
            return sim.Time - start;
        }

        [Test]
        public void OnlyTheStrongBreakWallsAndABarbarianIsFastest()
        {
            Assert.That(SecondsToBreak(Fresh(HeroClass.Paladin)), Is.EqualTo(8f).Within(0.1f));
            Assert.That(SecondsToBreak(Fresh(HeroClass.Wizard, Race.Dwarf)), Is.EqualTo(8f).Within(0.1f), "any Dwarf");
            Assert.That(SecondsToBreak(Fresh(HeroClass.Druid, prestige: "shapeshifter")), Is.EqualTo(8f).Within(0.1f), "a bear");
            Assert.That(SecondsToBreak(Fresh(HeroClass.Druid, prestige: "shapeshifter", isSecond: true)), Is.EqualTo(8f).Within(0.1f), "a bear by the second prestige");
            Assert.That(SecondsToBreak(Fresh(HeroClass.Fighter)), Is.InRange(5f, 6.5f));
            Assert.That(SecondsToBreak(Fresh(HeroClass.Barbarian)), Is.InRange(1.5f, 3f));
            Assert.That(SecondsToBreak(Fresh(HeroClass.Paladin), Fresh(HeroClass.Cleric, Race.Dwarf)), Is.EqualTo(4f).Within(0.1f), "they share the work");
        }

        [Test]
        public void EveryPrestigeOfAStrongClassBreaksWalls()
        {
            foreach (PrestigeClass prestige in PrestigeClass.All)
            {
                bool isStrong = prestige.Class is HeroClass.Paladin or HeroClass.Fighter or HeroClass.Barbarian || prestige.Id == "shapeshifter";
                var sim = new CombatSim(new SimConfig(), 1, new[] { Fresh(prestige.Class, prestige: prestige.Id) }.Concat(With(HeroClass.Ranger).Take(3).Select(c => Fresh(c))).ToArray());
                Assert.That(sim.Heroes[0].BreaksWalls, Is.EqualTo(isStrong), prestige.Name);
                Assert.That(sim.CanBreakWall, Is.EqualTo(isStrong), prestige.Name);
            }
        }

        [Test]
        public void AWallHoldsAgainstTheOthersAndSaysSoOnce()
        {
            foreach (HeroClass weak in new[] { HeroClass.Ranger, HeroClass.Rogue, HeroClass.Wizard, HeroClass.Cleric, HeroClass.Druid })
            {
                var sim = new CombatSim(Quiet(SurpriseKind.CrackedWall), 3, With(weak));
                int refusals = 0;
                void Go(Vector2 goal, float seconds)
                {
                    for (float until = sim.Time + seconds; sim.Time < until;)
                    {
                        Vector2 way = goal - sim.PartyPosition;
                        sim.Step(way.Length() > 0.3f ? Vector2.Normalize(way) : Vector2.Zero);
                        foreach (SimEvent e in sim.Events)
                            if (e.Type == SimEventType.WallTooSolid) refusals++;
                    }
                }

                sim.Step(Vector2.Zero);
                Vector2 front = sim.CrackedWall.Position - new Vector2(sim.CrackedWall.Side * 1.5f, 0f);
                Go(front, 25f);
                Assert.That(sim.WallIsTooSolid);
                Assert.That(sim.CrackedWall.Progress, Is.Zero, weak.ToString());
                Assert.That(refusals, Is.EqualTo(1));
                Go(Vector2.Zero, 6f);
                Assert.That(sim.WallIsTooSolid, Is.False);
                Go(front, 8f);
                Assert.That(refusals, Is.EqualTo(2), "it says so again when the party comes back");
            }
        }

        [Test]
        public void AFallenHeroBreaksNoWallButTheWorkStays()
        {
            CombatSim sim = AtWall(HeroClass.Paladin);
            Wait(sim, 4f);
            float done = sim.CrackedWall.Progress;
            Assert.That(done, Is.InRange(0.4f, 0.9f));
            sim.Heroes[0].IsDown = true;
            sim.Step(Vector2.Zero);
            Assert.That(sim.WallIsTooSolid);
            Assert.That(sim.CrackedWall.Progress, Is.EqualTo(done).Within(0.01f));
        }

        [Test]
        public void TheVaultCanOnlyBeEnteredThroughItsHoleAndHoldsAChest()
        {
            for (int seed = 1; seed <= 6; seed++)
            {
                SimConfig config = Quiet(SurpriseKind.CrackedWall);
                config.FirstWaveSpawnsPerSecond = config.SpawnsPerSecondPerWave = 0f;
                config.CrackedWallSeconds = 0.5f;
                var sim = new CombatSim(config, seed, With(HeroClass.Paladin));
                sim.Step(Vector2.Zero);
                CrackedWall wall = sim.CrackedWall;
                Assert.That(MathF.Abs(wall.Position.Y) + config.VaultHalfWidth, Is.LessThan(config.RoomHalfSize.Y));
                var outward = new Vector2(wall.Side, 0f);
                WalkTo(sim, wall.Position, 2f);
                Wait(sim, 0.4f, outward);
                PlayUntil(sim, () => sim.VaultIsOpen);
                // Straight at the wall beside the hole: the party stays in the room.
                float beside = wall.Position.Y > 0f ? -1f : 1f;
                WalkTo(sim, wall.Position + new Vector2(-wall.Side * 2f, beside * (config.VaultHalfWidth + 2f)), 0.3f);
                Wait(sim, 2f, outward);
                Assert.That(MathF.Abs(sim.PartyPosition.X), Is.LessThan(config.RoomHalfSize.X));

                Chest chest = sim.Chests.Single();
                WalkTo(sim, wall.Position - outward * 2f, 0.3f);
                WalkTo(sim, chest.Position, 0.5f);
                Wait(sim, 0.5f);
                foreach (Hero hero in sim.Heroes) Assert.That(MathF.Abs(hero.Position.X), Is.GreaterThan(config.RoomHalfSize.X));
                PlayUntil(sim, () => chest.IsOpen, 4f);
                WalkTo(sim, Vector2.Zero, 3f);
            }
        }

        [Test]
        public void EnemiesFollowIntoTheVaultAndHeroesFightThere()
        {
            CombatSim sim = AtWall(HeroClass.Barbarian);
            PlayUntil(sim, () => sim.VaultIsOpen);
            WalkTo(sim, sim.Chests[0].Position, 0.5f);
            sim.Config.VaultCalmSeconds = 999f;
            sim.Config.EnemyDamageScale = 0f;
            sim.Config.FirstWaveSpawnsPerSecond = 2f;
            Wait(sim, 25f);
            Assert.That(sim.Enemies.ToArray().Count(e => MathF.Abs(e.Position.X) > sim.Config.RoomHalfSize.X), Is.GreaterThan(3));
            Vector2 min = sim.VaultMin, max = sim.VaultMax;
            foreach (Enemy enemy in sim.Enemies)
            {
                if (MathF.Abs(enemy.Position.X) <= sim.Config.RoomHalfSize.X) continue;
                Assert.That(Vector2.Clamp(enemy.Position, min, max), Is.EqualTo(enemy.Position));
            }

            foreach (Hero hero in sim.Heroes) hero.Stats.Damage = 1e5f;
            int kills = sim.Kills;
            Wait(sim, 3f);
            Assert.That(sim.Kills, Is.GreaterThan(kills + 3));
        }

        [Test]
        public void TheVaultFallsInOnAPartyThatStays()
        {
            CombatSim sim = AtWall(HeroClass.Barbarian);
            PlayUntil(sim, () => sim.VaultIsOpen);
            WalkTo(sim, sim.Chests[0].Position, 0.5f);
            Wait(sim, sim.Config.VaultCalmSeconds - 3f);
            Assert.That(sim.Hazards.Length, Is.Zero);
            Wait(sim, 5f);
            Assert.That(sim.VaultIsFalling);
            Assert.That(sim.Heroes.Any(h => h.Health < h.Stats.MaxHealth));
        }

        // Darkness

        [Test]
        public void TheTorchBurnsDownUntilABrazierLightsItAgain()
        {
            SimConfig config = Quiet(SurpriseKind.LightsOut);
            var sim = new CombatSim(config, 6, Rangers);
            sim.Step(Vector2.Zero);
            Assert.That(sim.Braziers.Count, Is.EqualTo(config.Braziers));
            Assert.That(sim.LightRadius, Is.EqualTo(config.TorchLight).Within(0.05f));
            Wait(sim, config.TorchSeconds + 1f);
            Assert.That(sim.LightRadius, Is.EqualTo(config.TorchGlow));
            WalkTo(sim, sim.Braziers[0], config.BrazierReach);
            sim.Step(Vector2.Zero);
            Assert.That(sim.LightRadius, Is.EqualTo(config.TorchLight).Within(0.1f));
            Assert.That(sim.Braziers.Count, Is.EqualTo(config.Braziers - 1));
            Wait(sim, config.DarkSeconds);
            Assert.That(sim.IsDark, Is.False);
            Assert.That(sim.Braziers, Is.Empty);
        }

        [Test]
        public void AFallenBearerPassesTheTorchOn()
        {
            var sim = new CombatSim(Quiet(SurpriseKind.LightsOut), 6, Rangers);
            sim.Step(Vector2.Zero);
            Assert.That(sim.TorchBearer, Is.Zero);
            sim.Heroes[0].IsDown = true;
            sim.Step(Vector2.Zero);
            Assert.That(sim.TorchBearer, Is.Not.Zero);
            Assert.That(sim.Heroes[sim.TorchBearer].IsDown, Is.False);
        }

        [Test]
        public void EnemiesInTheDarkAreFasterTougherAndRicher()
        {
            CombatSim Dark(float light, float damage)
            {
                SimConfig config = Quiet(SurpriseKind.LightsOut);
                config.TorchLight = config.TorchGlow = light;
                config.Braziers = 0;
                config.FirstWaveSpawnsPerSecond = 1f;
                config.EnemyHealthGrowthPerWave = 0f;
                config.FirstLevelExperience = int.MaxValue;
                config.EnemyDamageScale = 0f;
                config.Ranger.Damage = damage;
                return new CombatSim(config, 9, Rangers);
            }

            float Nearest(CombatSim sim) => sim.Enemies.ToArray().Min(e => Vector2.Distance(e.Position, sim.PartyPosition));
            CombatSim lit = Dark(99f, 0f), dark = Dark(0f, 0f);
            Wait(lit, 3f);
            Wait(dark, 3f);
            Assert.That(Nearest(dark), Is.LessThan(Nearest(lit)));

            lit = Dark(99f, 1e5f);
            dark = Dark(0f, 1e5f);
            Wait(lit, 20f);
            Wait(dark, 20f);
            Assert.That(dark.Gold / dark.Kills, Is.EqualTo(lit.Gold / lit.Kills * dark.Config.DarkTreasure).Within(0.6f));
        }

        // The waking dungeon

        [Test]
        public void ManyKillsWakeTheDungeonWhichSendsChampionsWithTreasure()
        {
            SimConfig config = Quiet(SurpriseKind.WakingDungeon);
            config.FirstWaveSpawnsPerSecond = 4f;
            config.EnemyDamageScale = 0f;
            config.FirstLevelExperience = int.MaxValue;
            config.KillsToWake = 10;
            config.MoreKillsToWake = 0;
            config.DropChancePerExperience = 0f;
            config.Ranger.Damage = 1e5f;
            var sim = new CombatSim(config, 2, Rangers);
            PlayUntil(sim, () => sim.TimesWoken == 1);
            Enemy champion = sim.Enemies.ToArray().Single(e => e.CarriesTreasure);
            Assert.That(champion.Trait, Is.Not.EqualTo(ChampionTrait.None));
            Assert.That(sim.Unrest, Is.LessThan(0.5f));
            PlayUntil(sim, () => sim.Enemies.ToArray().All(e => e.Id != champion.Id));
            Assert.That(sim.Pickups.Length, Is.EqualTo(config.WokenCoins + config.WokenBoosts));
            PlayUntil(sim, () => sim.TimesWoken == 2);
            Assert.That(sim.Enemies.ToArray().Count(e => e.CarriesTreasure), Is.EqualTo(2));
        }

        [Test]
        public void TheDungeonCalmsDownWhenNothingDiesOrAHeroFalls()
        {
            SimConfig config = Quiet(SurpriseKind.WakingDungeon);
            config.FirstWaveSpawnsPerSecond = 4f;
            config.FirstLevelExperience = int.MaxValue;
            config.Ranger.Damage = 1e5f;
            var sim = new CombatSim(config, 2, Rangers);
            PlayUntil(sim, () => sim.Unrest > 0.3f);
            foreach (Hero hero in sim.Heroes) hero.Stats.Damage = 0f;
            Wait(sim, 1f);
            float before = sim.Unrest;
            Wait(sim, 2f);
            Assert.That(sim.Unrest, Is.LessThan(before));
            sim.Heroes[1].Health = 0.01f;
            foreach (Hero hero in sim.Heroes) hero.Stats.MaxHealth = 1e5f;
            PlayUntil(sim, () => sim.HeroesFallen > 0);
            Assert.That(sim.Unrest, Is.Zero);
        }

        // Balance

        [Test]
        public void NoSurpriseDecidesTheRunByItself([Values] SurpriseKind kind)
        {
            int wins = Enumerable.Range(1, 60).AsParallel()
                .Count(seed => Bots.PlayCasually(new CombatSim(new SimConfig { Surprises = new[] { kind } }, seed), seed).Outcome == RunOutcome.Won);
            TestContext.WriteLine($"{wins} wins of 60");
            // Without any surprise it is a little more than half of them.
            Assert.That(wins, Is.InRange(20, 50));
        }

        [Test, Explicit("Compares runs with each surprise. Used to tune them.")]
        public void SurpriseReport([Values] bool casual)
        {
            var withBarbarian = new[] { HeroClass.Paladin, HeroClass.Barbarian, HeroClass.Wizard, HeroClass.Cleric };
            Report("none", casual, null);
            foreach (SurpriseKind kind in Surprise.All) Report(kind.ToString(), casual, new[] { kind });
            for (int i = 0; i < Surprise.All.Count; i++)
                Report($"{Surprise.All[i]} and next", casual, new[] { Surprise.All[i], Surprise.All[(i + 2) % Surprise.All.Count] });
            Report("Vault, Barbarian", casual, new[] { SurpriseKind.CrackedWall }, withBarbarian);
            Report("None, Barbarian", casual, null, withBarbarian);
        }

        private static void Report(string label, bool casual, SurpriseKind[] surprises, HeroClass[] party = null)
        {
            const int count = 120;
            CombatSim[] runs = Enumerable.Range(1, count).AsParallel().Select(seed =>
            {
                float scale = casual ? 1.1f : 1.4f;
                var sim = new CombatSim(new SimConfig { EnemyHealthScale = scale, EnemyDamageScale = scale, Surprises = surprises }, seed, party);
                if (casual) return Bots.PlayCasually(sim, seed);
                sim.AutoCast = true;
                while (!sim.IsOver && sim.Time < 500f)
                {
                    if (sim.IsChoosing) sim.Choose(0);
                    Bots.DecideAtGate(sim);
                    sim.Step(Bots.Kite(sim));
                }

                return sim;
            }).ToArray();
            double Share(Func<CombatSim, bool> test) => runs.Count(test) * 100.0 / count;
            TestContext.WriteLine($"{label,-28} won {Share(r => r.Outcome == RunOutcome.Won):0}%, gold {runs.Average(r => r.Gold):0}, " +
                                  $"level {runs.Average(r => r.Level):0.0}, chests {runs.Average(r => r.ChestsOpened):0.0}, " +
                                  $"goblin {Share(r => r.GoblinsCaught > 0):0}%, souls {runs.Average(r => r.SoulsFreed):0}, " +
                                  $"vault {Share(r => r.VaultOpened):0}%, woken {runs.Average(r => r.TimesWoken):0.0}");
        }

        [Test]
        public void HidingInTheVaultDoesNotWinRuns()
        {
            int wins = Enumerable.Range(1, 40).AsParallel().Count(seed =>
            {
                var config = new SimConfig { Surprises = new[] { SurpriseKind.CrackedWall }, CrackedWallSeconds = 1f };
                var sim = new CombatSim(config, seed) { AutoCast = true };
                while (!sim.IsOver && sim.Time < 500f)
                {
                    if (sim.IsChoosing) sim.Choose(0);
                    Bots.DecideAtGate(sim);
                    if (sim.CrackedWall == null || sim.IsEscaping)
                    {
                        sim.Step(Bots.Kite(sim));
                        continue;
                    }

                    Vector2 hide = (sim.VaultIsOpen ? (sim.VaultMin + sim.VaultMax) / 2f : sim.CrackedWall.Position) - sim.PartyPosition;
                    sim.Step(hide.Length() > 0.5f ? Vector2.Normalize(hide) : Vector2.Zero);
                }

                Assert.That(sim.VaultOpened || sim.Outcome == RunOutcome.Lost);
                return sim.Outcome == RunOutcome.Won;
            });
            TestContext.WriteLine($"{wins} wins of 40");
            Assert.That(wins, Is.LessThan(20));
        }
    }
}

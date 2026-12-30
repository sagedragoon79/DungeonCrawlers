using System;
using System.Linq;
using System.Numerics;
using System.Threading.Tasks;
using DungeonCrawlers.Sim;
using NUnit.Framework;

namespace DungeonCrawlers.Tests
{
    public class ExplorationTests
    {
        private static SimConfig WithMap(DungeonKind kind = DungeonKind.Crypt)
        {
            var config = new SimConfig();
            Dungeon.All[(int)kind].ApplyTo(config);
            return config;
        }

        private static readonly HeroClass[] NoScouts = { HeroClass.Paladin, HeroClass.Wizard, HeroClass.Cleric, HeroClass.Fighter };
        private static readonly HeroClass[] OneScout = { HeroClass.Rogue, HeroClass.Wizard, HeroClass.Cleric, HeroClass.Fighter };
        private static readonly HeroClass[] ThreeScouts = { HeroClass.Rogue, HeroClass.Ranger, HeroClass.Bard, HeroClass.Fighter };

        /// <summary>A map without anything that hurts.</summary>
        private static CombatSim Quiet(HeroClass[] party, int seed = 1, DungeonKind kind = DungeonKind.Crypt, Action<SimConfig> change = null)
        {
            SimConfig config = WithMap(kind);
            config.FirstWaveSpawnsPerSecond = config.SpawnsPerSecondPerWave = config.EruptionSeconds = config.EnemyDamageScale = 0f;
            config.BossSeconds = 9999f;
            config.FirstLevelExperience = int.MaxValue;
            config.Map.Sleepers = 0;
            // A wrong answer brings monsters.
            config.Map.Puzzles = Array.Empty<PuzzleKind>();
            change?.Invoke(config);
            return new CombatSim(config, seed, party);
        }

        private static void WalkTo(CombatSim sim, Vector2 place, float near = 0.6f)
        {
            float limit = sim.Time + 60f;
            while (Vector2.Distance(sim.PartyPosition, place) > near)
            {
                if (sim.IsChoosing) sim.Choose(0);
                sim.Step(Bots.Toward(sim, place));
                Assert.That(sim.Time, Is.LessThan(limit), $"stuck at {sim.PartyPosition} on the way to {place}");
            }
        }

        /// <summary>The side of a door that can be reached.</summary>
        private static Vector2 FrontOf(CombatSim sim, MapDoor door, float distance)
        {
            Vector2 side = (door.IsSideways ? Vector2.UnitX : Vector2.UnitY) * distance;
            return sim.WalkTo(door.Position + side) < sim.WalkTo(door.Position - side) ? door.Position + side : door.Position - side;
        }

        private static bool Within(CombatSim sim, float seconds, Func<bool> done)
        {
            for (float end = sim.Time + seconds; sim.Time < end && !sim.IsOver && !done();)
            {
                if (sim.IsChoosing) sim.Choose(0);
                sim.Step(Vector2.Zero);
            }

            return done();
        }

        [Test]
        public void NobodyEndsUpInsideAWall([Values] DungeonKind kind)
        {
            Parallel.For(1, 5, seed =>
            {
                SimConfig config = WithMap(kind);
                config.EnemyDamageScale = 0.2f;
                config.Surprises = new[] { SurpriseKind.TreasureGoblin, SurpriseKind.CrackedWall };
                var sim = new CombatSim(config, seed) { AutoCast = true };
                Vector2 move = Vector2.Zero;
                for (int i = 0; i < 260 * 60 && !sim.IsOver; i++)
                {
                    if (sim.IsChoosing) sim.Choose(0);
                    Bots.DecideAtGate(sim);
                    if (i % 10 == 0) move = Bots.Kite(sim);
                    sim.Step(move);
                    bool fine = Array.TrueForAll(sim.Heroes, h => sim.Map.IsOpenAt(h.Position));
                    foreach (Enemy enemy in sim.Enemies) fine &= config.StatsFor(enemy.Type).PassesWalls || sim.Map.IsOpenAt(enemy.Position);
                    foreach (Gem gem in sim.Gems) fine &= gem.IsPulled || sim.Map.IsFloorAt(gem.Position);
                    if (!fine) Assert.Fail($"seed {seed} at {sim.Time:0.0} seconds");
                }
            });
        }

        [Test]
        public void EnemiesFindThePartyInEveryRoom([Values] DungeonKind kind)
        {
            CombatSim sim = Quiet(NoScouts, 3, kind, c => c.FirstWaveSpawnsPerSecond = 3f);
            foreach (Hero hero in sim.Heroes) (hero.Stats.Range, hero.Stats.Auto) = (-10f, AutoAbility.None);
            foreach (MapRoom room in sim.Map.Rooms.Where(r => r.Kind == RoomKind.Chamber))
            {
                WalkTo(sim, room.Middle, 1f);
                Within(sim, 4f, () => false);
                // New ones keep appearing further away, so only those that have had time to walk here count. Some have come and died.
                var early = sim.Enemies.ToArray().Select(e => e.Id).ToHashSet();
                Assert.That(early, Is.Not.Empty);
                Within(sim, 10f, () => false);
                int astray = sim.Enemies.ToArray().Count(e => early.Contains(e.Id) && Vector2.Distance(e.Position, sim.PartyPosition) >= 8f);
                Assert.That(astray, Is.LessThanOrEqualTo(early.Count / 10));
            }
        }

        [Test]
        public void ThePartySlidesAroundAPillarInItsWay([Values(0f, -0.5f)] float aside)
        {
            CombatSim sim = Quiet(NoScouts, 1, DungeonKind.Caverns);
            Assert.That(sim.Pillars, Is.Not.Empty);
            foreach (Pillar pillar in sim.Pillars)
            {
                WalkTo(sim, pillar.Position + new Vector2(-pillar.Radius - 1.5f, aside), 0.04f);
                Vector2 far = pillar.Position + new Vector2(pillar.Radius + 1.5f, 0f);
                float start = sim.Time;
                while (Vector2.Distance(sim.PartyPosition, far) > 0.3f && sim.Time < start + 5f) sim.Step(Bots.Toward(sim, far));
                Assert.That(sim.Time - start, Is.LessThan(3.5f), $"pillar at {pillar.Position}");
            }
        }

        /// <summary>Walks through a gate with this many enemies behind the party, and stops on the other side.</summary>
        private static MapGate LeadThroughAGate(CombatSim sim, int followers)
        {
            foreach (Hero hero in sim.Heroes) (hero.Stats.Range, hero.Stats.ThrowRange, hero.Stats.Auto) = (-10f, -10f, AutoAbility.None);
            MapGate gate = sim.Map.Gates[0];
            Vector2 axis = gate.IsSideways ? Vector2.UnitX : Vector2.UnitY;
            WalkTo(sim, gate.Position - axis * 3f);
            for (int i = 0; i < followers; i++) sim.AddEnemy(EnemyType.Skeleton, gate.Position - axis * 3f + new Vector2(0.1f * (i - followers / 2)));
            for (int i = 0; i < 90 && !gate.IsShut; i++) sim.Step(axis);
            return gate;
        }

        [Test]
        public void AGateFallsBehindThePartyAndHoldsTheHorde([Values] DungeonKind kind, [Range(1, 6)] int seed)
        {
            CombatSim sim = Quiet(NoScouts, seed, kind, c => c.Map.Traps = c.Map.Sleepers = 0);
            MapGate gate = LeadThroughAGate(sim, 8);
            Assert.That(gate.IsShut);
            Vector2 axis = gate.IsSideways ? Vector2.UnitX : Vector2.UnitY;
            Assert.That(sim.Heroes.All(h => Vector2.Dot(h.Position - gate.Position, axis) > 0f), "nobody is locked out");
            Assert.That(sim.Map.Sees(gate.Position - axis * 2f, gate.Position + axis * 2f), "bars do not block the view");
            Within(sim, 2f, () => false);
            Assert.That(sim.Enemies.ToArray().All(e => Vector2.Dot(e.Position - gate.Position, axis) < 0f), "they wait at the bars");
            Assert.That(Within(sim, 5f, () => !gate.IsShut));
            Assert.That(sim.Map.IsOpenAt(gate.Position));
        }

        [Test]
        public void AGateStaysOpenWithoutAChase()
        {
            Assert.That(LeadThroughAGate(Quiet(NoScouts), 1).IsShut, Is.False);
        }

        [Test]
        public void ABossSmashesAGate()
        {
            CombatSim sim = Quiet(NoScouts, 1, DungeonKind.Crypt, c => c.Map.Traps = 0);
            MapGate gate = LeadThroughAGate(sim, 8);
            sim.AddEnemy(EnemyType.Boss, gate.Position - (gate.IsSideways ? Vector2.UnitX : Vector2.UnitY) * 1.5f);
            Within(sim, 0.1f, () => false);
            Assert.That((gate.IsBroken, gate.IsShut), Is.EqualTo((true, false)));
        }

        [Test]
        public void ASpringHealsAHurtPartyOnce([Values] DungeonKind kind)
        {
            CombatSim sim = Quiet(NoScouts, 2, kind);
            Vector2 spring = sim.SpringPosition.Value;
            WalkTo(sim, spring);
            Assert.That((sim.SpringIsFound, sim.SpringIsDry), Is.EqualTo((true, false)), "nobody is thirsty");
            foreach (Hero hero in sim.Heroes) hero.Health = hero.Stats.MaxHealth * 0.3f;
            sim.Step(Vector2.Zero);
            Assert.That(sim.SpringIsDry);
            Assert.That(sim.Heroes.All(h => h.Health > h.Stats.MaxHealth * 0.7f));
            foreach (Hero hero in sim.Heroes) hero.Health = hero.Stats.MaxHealth * 0.3f;
            sim.Step(Vector2.Zero);
            // The Cleric and the Paladin may help one of them.
            Assert.That(sim.Heroes.Average(h => h.Health / h.Stats.MaxHealth), Is.LessThan(0.6f));
        }

        [Test]
        public void MonstersSleepAroundTheKeyUntilThePartyComesClose([Values] DungeonKind kind)
        {
            CombatSim sim = Quiet(NoScouts, 4, kind, c => c.Map.Sleepers = 6);
            foreach (Hero hero in sim.Heroes) (hero.Stats.Range, hero.Stats.ThrowRange, hero.Stats.Auto) = (-10f, -10f, AutoAbility.None);
            Assert.That(sim.EnemyCount, Is.Zero);
            for (int i = 0; i < 60 * 60 && sim.EnemyCount == 0; i++) sim.Step(Bots.Toward(sim, sim.KeyPosition));
            Assert.That(sim.EnemyCount, Is.EqualTo(6));
            Vector2 bed = sim.Enemies[0].Position;
            Within(sim, 1f, () => false);
            Assert.That(sim.Enemies.ToArray().All(e => e.IsAsleep));
            Assert.That(sim.Enemies[0].Position, Is.EqualTo(bed));
            WalkTo(sim, sim.KeyPosition, 3f);
            Assert.That(sim.Enemies.ToArray().Any(e => e.IsAsleep), Is.False);
        }

        [Test]
        public void SleepersAreSeenBeforeTheyWake([Values] DungeonKind kind)
        {
            for (int seed = 1; seed <= 20; seed++)
            {
                CombatSim sim = Quiet(NoScouts, seed, kind, c => c.Map.Sleepers = 9);
                foreach (Hero hero in sim.Heroes) (hero.Stats.Range, hero.Stats.ThrowRange, hero.Stats.Auto) = (-10f, -10f, AutoAbility.None);
                int seen = 0;
                for (int i = 0; i < 60 * 60 && !sim.HasKey; i++)
                {
                    // A riddle can lie on the way.
                    if (sim.IsChoosing) sim.Choose(0);
                    sim.Step(Bots.Toward(sim, sim.KeyPosition));
                    if (sim.Enemies.ToArray().Any(e => e.IsAsleep && sim.Map.Sees(e.Position, sim.PartyPosition))) seen++;
                }

                Assert.That(sim.HasKey);
                Assert.That(seen, Is.GreaterThan(5), $"seed {seed}");
            }
        }

        [Test]
        public void HeroesDoNotShootThroughWalls()
        {
            CombatSim sim = Quiet(ThreeScouts);
            // Just outside the right wall of the hall, where a hallway or rock is.
            var beside = new Vector2(sim.Map.Plan.HallWidth * 0.5f + 1.5f, 6.5f);
            Assert.That(sim.Map.IsOpenAt(beside), Is.False);
            sim.AddEnemy(EnemyType.Wraith, beside);
            WalkTo(sim, new Vector2(beside.X - 3f, 5f));
            foreach (Hero hero in sim.Heroes) Assert.That(sim.Map.Sees(hero.Position, new Vector2(beside.X + 2f, 6.5f)), Is.False);
        }

        [Test]
        public void OnlyScoutsFindSecretsAndOnlyAtTheWall()
        {
            Assert.That(Quiet(NoScouts).Scouting, Is.Zero);
            Assert.That(Quiet(OneScout).Scouting, Is.EqualTo(1));
            Assert.That(Quiet(ThreeScouts).Scouting, Is.EqualTo(3));
            Assert.That(Quiet(new[] { HeroClass.Rogue, HeroClass.Rogue, HeroClass.Ranger, HeroClass.Bard }).Scouting, Is.EqualTo(3), "there is a limit");
            var halfling = new HeroStats();
            Race.Halfling.ApplyTo(halfling);
            Assert.That(halfling.Scouting, Is.EqualTo(1));

            foreach ((HeroClass[] party, bool notices) in new[] { (NoScouts, false), (OneScout, true) })
            {
                CombatSim sim = Quiet(party);
                MapDoor door = sim.Map.Doors.First(d => d.IsSecret && !float.IsInfinity(sim.WalkTo(FrontOf(sim, d, 4f))));
                WalkTo(sim, FrontOf(sim, door, 4f), 1.3f);
                Assert.That(door.IsFound, Is.False, "nobody sees it from afar");

                bool sawCrack = false;
                for (int i = 0; i < 600 && !door.IsOpen; i++)
                {
                    sim.Step(Bots.Toward(sim, FrontOf(sim, door, 1.8f)));
                    sawCrack |= door.IsFound && !door.IsOpen;
                }

                Assert.That(door.IsFound, Is.EqualTo(notices));
                Assert.That(sawCrack, Is.EqualTo(notices), "the crack shows before the wall gives way");
                Assert.That(door.IsOpen, Is.EqualTo(notices));
                Assert.That(sim.SecretsFound, Is.EqualTo(notices ? 1 : 0));
                Assert.That(sim.Map.IsOpenAt(door.Position + new Vector2(0.1f)), Is.EqualTo(notices));
            }
        }

        [Test]
        public void TheLockedDoorOpensWithTimeOrAKey([Values] bool withKey, [Range(1, 5)] int seed)
        {
            CombatSim sim = Quiet(NoScouts, seed);
            MapDoor door = sim.Map.Doors.Single(d => !d.IsSecret);
            if (withKey)
            {
                WalkTo(sim, sim.KeyPosition, 1f);
                Assert.That(sim.HasKey);
            }

            WalkTo(sim, FrontOf(sim, door, 2f));
            Assert.That(door.IsOpen, Is.EqualTo(withKey));
            Assert.That(Within(sim, 11f, () => door.IsOpen));
            Assert.That(sim.DoorsOpened, Is.EqualTo(1));
            Assert.That(sim.KeyIsHere, Is.False, "it has no use any more");

            MapRoom treasury = sim.Map.Rooms.Single(r => r.Kind == RoomKind.Treasury);
            WalkTo(sim, treasury.Middle);
            Assert.That(sim.Chests.Count(c => c.Stats.IsGolden), Is.EqualTo(1));
        }

        [Test]
        public void TrapsHurtWhoeverStandsOnThem([Values] DungeonKind kind)
        {
            CombatSim sim = Quiet(NoScouts, 2, kind, c => (c.EnemyDamageScale, c.Map.Sleepers) = (1f, 0));
            Trap trap = sim.Traps[0];
            WalkTo(sim, trap.Position, 1f);
            Assert.That(trap.IsFound);
            Assert.That(Within(sim, 1f, () => sim.Events.Any(e => e.Type == SimEventType.TrapSprung)));
            Within(sim, 0.6f, () => false);
            Assert.That(sim.Heroes.Any(h => h.Health < h.Stats.MaxHealth));
            // Standing around on it is a bad idea, but the party can still take it apart.
            sim.AddEnemy(EnemyType.Brute, trap.Position);
            float health = sim.Enemies[0].Health;
            Within(sim, 4f, () => sim.Events.Any(e => e.Type == SimEventType.TrapSprung));
            Assert.That(sim.EnemyCount == 0 || sim.Enemies[0].Health < health);
        }

        [Test]
        public void ScoutsDisarmTrapsFasterAndTurnThemOnEnemies()
        {
            float Disarm(HeroClass[] party, out CombatSim sim, out Trap trap)
            {
                sim = Quiet(party, 2);
                trap = sim.Traps[0];
                Trap goal = trap;
                // As close as possible without stepping on it.
                WalkTo(sim, goal.Position, sim.Config.DisarmReach - 0.2f);
                goal.IsFound = true;
                float start = sim.Time;
                Assert.That(Within(sim, 10f, () => goal.IsDisarmed));
                Assert.That(sim.TrapsDisarmed, Is.EqualTo(1));
                return sim.Time - start;
            }

            float slow = Disarm(NoScouts, out CombatSim plain, out Trap dead);
            float fast = Disarm(OneScout, out CombatSim scouted, out Trap turned);
            Assert.That(fast, Is.LessThan(slow * 0.5f));
            Assert.That((dead.Charges, turned.Charges), Is.EqualTo((0, scouted.Config.TrapCharges)));

            foreach (CombatSim sim in new[] { plain, scouted })
            {
                foreach (Hero hero in sim.Heroes) (hero.Stats.Range, hero.Stats.ThrowRange, hero.Stats.Auto) = (-10f, -10f, AutoAbility.None);
                Trap trap = sim == plain ? dead : turned;
                WalkTo(sim, trap.Position, 0.3f);
                for (int i = 0; i < 3; i++) sim.AddEnemy(EnemyType.Brute, trap.Position + new Vector2(0.2f * i, 0f));
                float health = sim.Heroes.Sum(h => h.Health);
                Within(sim, 1f, () => false);
                Assert.That(sim.Enemies[0].Health < sim.Enemies[0].MaxHealth, Is.EqualTo(sim == scouted));
                Assert.That(sim.Heroes.Sum(h => h.Health), Is.GreaterThanOrEqualTo(health), "it leaves heroes alone");
            }
        }

        [Test]
        public void TheVaultIsDugOutOfTheRock([Values] DungeonKind kind)
        {
            for (int seed = 1; seed <= 6; seed++)
            {
                CombatSim sim = Quiet(NoScouts, seed, kind, c =>
                {
                    c.Surprises = new[] { SurpriseKind.CrackedWall };
                    c.SurprisesAt = new[] { 0f };
                });
                sim.Step(Vector2.Zero);
                CrackedWall wall = sim.CrackedWall;
                Vector2 middle = (sim.VaultMin + sim.VaultMax) * 0.5f;
                Assert.That(sim.Map.IsOpenAt(middle), Is.False);
                WalkTo(sim, wall.Position - new Vector2(wall.Side * 1.5f, 0f), 0.5f);
                Assert.That(Within(sim, 13f, () => sim.VaultIsOpen));
                WalkTo(sim, middle, 0.5f);
                Assert.That(sim.Chests.Any(c => c.Stats == sim.Config.VaultChest));
                WalkTo(sim, Vector2.Zero, 3f);
            }
        }

        [Test, Explicit("Compares every dungeon with one open room of about the old size.")]
        public void DungeonMapReport()
        {
            string only = Environment.GetEnvironmentVariable("DUNGEONS");
            var rooms = new[] { new Vector2(20f, 13f), new Vector2(18f, 15f), new Vector2(16f, 16f), new Vector2(24f, 14f), new Vector2(25f, 10f) };
            foreach (Dungeon dungeon in Dungeon.All.Where(d => only == null || only.Contains(d.Kind.ToString())))
            foreach (float power in new[] { 1f, 1.4f })
            foreach (bool casual in new[] { false, true })
            {
                if (casual && power > 1f) continue;
                foreach (bool map in new[] { true })
                {
                    int runs = int.Parse(Environment.GetEnvironmentVariable("RUNS") ?? "40");
                    var sims = new CombatSim[runs];
                    Parallel.For(0, runs, seed =>
                    {
                        SimConfig config = WithMap(dungeon.Kind);
                        if (!map)
                        {
                            config.Map = null;
                            config.RoomHalfSize = rooms[(int)dungeon.Kind];
                        }

                        config.EnemyHealthScale = power;
                        config.EnemyDamageScale = power;
                        dungeon.EaseIn(config);
                        sims[seed] = casual ? Bots.PlayCasually(new CombatSim(config, seed), seed) : Bots.Play(Bots.Kite, seed, config: config, maxSeconds: 400f);
                    });
                    double Mean(Func<CombatSim, double> of) => sims.Average(of);
                    TestContext.Out.WriteLine($"{dungeon.Name,-15} x{power,-3} {(casual ? "casual" : "kite  ")} {(map ? "map " : "room")}: beat {sims.Count(s => s.BossesBeaten > 0),2} won {sims.Count(s => s.Outcome == RunOutcome.Won),2}/{runs}" +
                        $" {Mean(s => s.Time):0}s kills {Mean(s => s.Kills):0} level {Mean(s => s.Level):0.0} chests {Mean(s => s.ChestsOpened):0.0} gold {Mean(s => s.Gold):0} seen {Mean(s => s.Map?.Explored ?? 0f):0.00} fallen {Mean(s => s.HeroesFallen):0.0}");
                }
            }
        }

        [Test, Explicit("Prints how a party does that never leaves one good spot.")]
        public void CampReport()
        {
            const int runs = 24;
            foreach ((string name, Func<CombatSim, Vector2> place) in new (string, Func<CombatSim, Vector2>)[]
                     { ("hallway", Bots.Hallway), ("dead end", Bots.DeadEnd), ("secret room", Bots.SecretRoom) })
            foreach (float power in new[] { 0.7f, 1f, 1.4f })
            {
                var sims = new CombatSim[runs];
                Parallel.For(0, runs, seed =>
                {
                    SimConfig config = WithMap();
                    config.EnemyHealthScale = config.EnemyDamageScale = power;
                    sims[seed] = Bots.Play(Bots.Camp(place), seed, config: config, maxSeconds: 400f);
                });
                TestContext.Out.WriteLine($"{name,-12} x{power}: beat boss {sims.Count(s => s.BossesBeaten > 0),3}/{runs} time {sims.Average(s => s.Time):0} level {sims.Average(s => s.Level):0.0} fallen {sims.Average(s => s.HeroesFallen):0.0}");
            }
        }

        [Test, Explicit("Prints how bots do with and without a map.")]
        public void MapReport()
        {
            const int runs = 24;
            foreach (string bot in new[] { "still", "kite", "away", "casual" })
            foreach (bool map in new[] { true })
            foreach (float power in new[] { 1f, 1.4f })
            {
                var sims = new CombatSim[runs];
                Parallel.For(0, runs, seed =>
                {
                    SimConfig config = WithMap();
                    if (!map) config.Map = null;
                    config.EnemyHealthScale = config.EnemyDamageScale = power;
                    sims[seed] = bot switch
                    {
                        "casual" => Bots.PlayCasually(new CombatSim(config, seed), seed),
                        "still" => Bots.Play(Bots.StandStill, seed, config: config, maxSeconds: 400f),
                        "kite" => Bots.Play(Bots.Kite, seed, config: config, maxSeconds: 400f),
                        _ => Bots.Play(Bots.KeepAway, seed, config: config, maxSeconds: 400f)
                    };
                });
                double Mean(Func<CombatSim, double> of) => sims.Average(of);
                TestContext.Out.WriteLine($"{bot,-7}{(map ? "map " : "room")} x{power}: beat boss {sims.Count(s => s.BossesBeaten > 0),3}/{runs} won {sims.Count(s => s.Outcome == RunOutcome.Won),3}" +
                    $" time {Mean(s => s.Time):0} kills {Mean(s => s.Kills):0} level {Mean(s => s.Level):0.0} chests {Mean(s => s.ChestsOpened):0.0} gold {Mean(s => s.Gold):0}" +
                    $" explored {Mean(s => s.Map?.Explored ?? 0f):0.00} secrets {Mean(s => s.SecretsFound):0.0} doors {Mean(s => s.DoorsOpened):0.0} traps {Mean(s => s.TrapsDisarmed):0.0} fallen {Mean(s => s.HeroesFallen):0.0}");
            }
        }
    }
}

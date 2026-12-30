using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Threading.Tasks;
using DungeonCrawlers.Sim;
using NUnit.Framework;

namespace DungeonCrawlers.Tests
{
    public class DesignedMapTests
    {
        private static readonly DungeonKind[] Kinds = (DungeonKind[])Enum.GetValues(typeof(DungeonKind));

        private static SimConfig At(DungeonKind kind, int depth = 5)
        {
            var config = new SimConfig { Depth = depth };
            Dungeon.All[(int)kind].ApplyTo(config);
            config.Depth = depth;
            return config;
        }

        /// <summary>Nobody comes, so the map can be tried in peace.</summary>
        private static SimConfig Quiet(DungeonKind kind, int depth = 5)
        {
            SimConfig config = At(kind, depth);
            config.FirstWaveSpawnsPerSecond = config.SpawnsPerSecondPerWave = 0f;
            config.BossSeconds = 9999f;
            config.Map.Sleepers = config.Map.Traps = 0;
            config.Shrines = Array.Empty<ShrineStats>();
            config.Surprises = Array.Empty<SurpriseKind>();
            config.EruptionSeconds = 0f;
            return config;
        }

        private static bool WalkTo(CombatSim sim, Vector2 goal, Func<bool> isDone, float seconds = 90f)
        {
            for (int i = 0; i < seconds / CombatSim.StepSeconds; i++)
            {
                if (isDone()) return true;
                if (sim.IsChoosing) sim.Choose(0);
                sim.Step(Bots.Toward(sim, goal));
            }

            return isDone();
        }

        private static DungeonMap MapOf(DungeonKind kind, int depth = 5)
        {
            SimConfig config = At(kind, depth);
            return new DungeonMap(config.Map, DesignedMap.For(kind, depth), new SimRandom(3));
        }

        [Test]
        public void EveryFifthDepthHasOne([Values] DungeonKind kind)
        {
            for (int depth = 5; depth <= 20; depth += 5) Assert.That(DesignedMap.For(kind, depth).Depth, Is.EqualTo(depth));
            Assert.That(DesignedMap.For(kind, 25), Is.Not.Null, "an older one stands in");
            Assert.That(DesignedMap.For(kind, 4), Is.Null);
            Assert.That(new CombatSim(At(kind), 1).Map.Design, Is.SameAs(DesignedMap.For(kind, 5)));
            Assert.That(new CombatSim(At(kind, 6), 1).Map.Design, Is.Null);
            SimConfig without = At(kind);
            without.HasDesignedMaps = false;
            Assert.That(new CombatSim(without, 1).Map.Design, Is.Null);
        }

        [Test]
        public void TheDrawingIsSound([Values] DungeonKind kind, [Values(5, 10, 15, 20)] int depth)
        {
            DesignedMap design = DesignedMap.For(kind, depth);
            Assert.That(design.Rows.All(r => r.Length == design.Width), "every row is as long as the others");
            Assert.That($"{design.Name}: {design.Hint}".Length, Is.LessThanOrEqualTo(46), "the banner has no more room");
            DungeonMap map = MapOf(kind, depth);
            foreach (DesignedMap.Spot spot in design.Spots)
            {
                Vector2 place = map.PlaceOf(spot.Left, spot.Top);
                Assert.That(map.PushOutOfWalls(place, 1f), Is.EqualTo(place), $"{spot.Kind} at {spot.Left}, {spot.Top} is in the way");
                Assert.That(map.Contains(map.PuzzleRoom.Cells, place), Is.False, $"{spot.Kind} at {spot.Left}, {spot.Top} is in the puzzle");
            }

            Assert.That(map.Portals.Count % 2, Is.Zero);
            foreach (Vector2 portal in map.Portals)
            {
                Assert.That(map.PushOutOfWalls(portal, 1f), Is.EqualTo(portal));
                Assert.That(map.Contains(map.PuzzleRoom.Cells, portal), Is.False);
            }

            Assert.That(map.StartRoom, Is.Not.Null);
            Assert.That(map.PuzzleRoom, Is.Not.Null);
            Assert.That(map.Rooms.Count(r => r.Kind == RoomKind.Treasury), Is.EqualTo(1));
            Assert.That(map.Rooms.Count(r => r.Kind == RoomKind.Secret), Is.EqualTo(1));
            Assert.That(map.Rooms.Count(r => r.Kind == RoomKind.Chamber), Is.GreaterThanOrEqualTo(6));
            Assert.That(map.Doors.Count(d => !d.IsSecret), Is.EqualTo(1));
            Assert.That(map.TrapSpots.Count, Is.GreaterThanOrEqualTo(5));
            for (float y = -5.5f; y < 6f; y++)
            for (float x = -9.5f; x < 10f; x++) Assert.That(map.IsOpenAt(new Vector2(x, y)), $"the boss needs the hall at {x} {y}");
        }

        [Test]
        public void NobodyIsEverLockedOut([Values] DungeonKind kind, [Values(5, 10, 15, 20)] int depth)
        {
            DungeonMap map = MapOf(kind, depth);
            var field = new FlowField(map);
            void AllReached(string when)
            {
                field.Lead(map.StartRoom.Middle);
                foreach (MapRoom room in map.Rooms)
                    Assert.That(float.IsInfinity(field.DistanceFrom(room.Middle)), Is.EqualTo(room.Kind == RoomKind.Treasury || room.Kind == RoomKind.Secret), $"{room.Kind} {when}");
                foreach (DesignedMap.Spot spot in map.Design.Spots) Assert.That(float.IsInfinity(field.DistanceFrom(map.PlaceOf(spot.Left, spot.Top))), Is.False, $"{spot.Kind} {when}");
                foreach (Vector2 tomb in map.TombSpots) Assert.That(float.IsInfinity(field.DistanceFrom(tomb)), Is.False);
            }

            AllReached("at first");
            // The tide takes only one at a time, but this asks for more.
            for (int i = 0; i < map.Causeways.Count; i++)
            {
                map.Sink(map.Causeways[i]);
                AllReached($"after the water took {i + 1}");
            }

            if (map.Design.Water != WaterKind.Rises)
                foreach (Causeway path in map.Causeways) map.Drain(path);
            foreach (WebWall web in map.Webs) map.Cut(web);
            foreach (MapDoor door in map.Doors) map.Open(door);
            field.Lead(map.StartRoom.Middle);
            Assert.That(map.Floor.Count(c => float.IsInfinity(field.DistanceFrom(map.CentreOf(c)))), Is.Zero, "floor that nobody can reach");
        }

        [Test]
        public void ATombHoldsAGiftAndItsDead()
        {
            var sim = new CombatSim(Quiet(DungeonKind.Crypt), 4);
            Assert.That(sim.Tombs.Count, Is.EqualTo(12));
            Tomb tomb = sim.Tombs[0];
            Assert.That(WalkTo(sim, tomb.Position, () => tomb.IsOpen));
            Assert.That(sim.TombsOpened, Is.EqualTo(1));
            Assert.That(sim.Enemies.ToArray().Count(e => e.Type == EnemyType.Skeleton), Is.EqualTo(sim.Config.TombDead));
        }

        [Test]
        public void TheBossCallsTheDead()
        {
            SimConfig config = Quiet(DungeonKind.Crypt);
            config.BossSeconds = 1f;
            foreach (HeroClass hero in Enum.GetValues(typeof(HeroClass))) config.StatsFor(hero).MaxHealth = 1e6f;
            var sim = new CombatSim(config, 4);
            for (int i = 0; i < 29f / CombatSim.StepSeconds; i++)
            {
                if (sim.IsChoosing) sim.Choose(0);
                sim.Step(Vector2.Zero);
            }

            Assert.That(sim.Tombs.Count(t => t.IsOpen), Is.EqualTo(2));
            Assert.That(sim.TombsOpened, Is.Zero);
        }

        [Test]
        public void AWebClosesAShortCutUntilItIsCut()
        {
            var sim = new CombatSim(Quiet(DungeonKind.Caverns), 4);
            WebWall web = sim.Map.Webs.OrderBy(w => Vector2.Distance(w.Position, sim.PartyPosition)).First();
            Assert.That(sim.Map.IsOpenAt(web.Position + new Vector2(0.1f)), Is.False);
            Assert.That(sim.Map.IsFloorAt(web.Position + new Vector2(0.1f)), "everyone sees through");
            Vector2 beside = sim.Map.PushOutOfWalls(web.Position + new Vector2(0f, 2.2f), 0.6f);
            Assert.That(WalkTo(sim, beside, () => web.IsCut));
            Assert.That(sim.Map.IsOpenAt(web.Position + new Vector2(0.1f)));
        }

        [Test]
        public void FireSweepsAHallButNotItsNiches()
        {
            SimConfig config = Quiet(DungeonKind.Forge);
            var sim = new CombatSim(config, 4);
            FireHall hall = sim.Map.FireHalls[2];
            Assert.That(hall.IsSideways);
            Vector2 middle = new Vector2((hall.Min.X + hall.Max.X) * 0.5f, (hall.Min.Y + hall.Max.Y) * 0.5f);
            Assert.That(WalkTo(sim, middle, () => Vector2.Distance(sim.PartyPosition, middle) < 1f));
            float before = sim.Heroes.Sum(h => h.Health);
            var fires = new List<SimEventType>();
            sim.AddEnemy(EnemyType.Brute, middle + new Vector2(0f, 2f));
            for (int i = 0; i < config.FireBeat / CombatSim.StepSeconds; i++)
            {
                if (sim.IsChoosing) sim.Choose(0);
                sim.Step(Vector2.Zero);
                fires.AddRange(sim.Events.Where(e => e.Type == SimEventType.FireStarted && e.Subject == 2).Select(e => e.Type));
            }

            Assert.That(fires.Count, Is.EqualTo(1), "once in every beat");
            Assert.That(sim.Heroes.Sum(h => h.Health), Is.LessThan(before));
            Assert.That(hall.Contains(new Vector2(middle.X, hall.Max.Y + 2f)), Is.False);
        }

        [Test]
        public void TheWaterClosesPathsOneByOne()
        {
            var sim = new CombatSim(Quiet(DungeonKind.Marsh), 4);
            var gone = new List<float>();
            for (int i = 0; i < 175f / CombatSim.StepSeconds; i++)
            {
                if (sim.IsChoosing) sim.Choose(0);
                sim.Step(Vector2.Zero);
                gone.AddRange(sim.Events.Where(e => e.Type == SimEventType.CausewayGone).Select(e => sim.Time));
            }

            Assert.That(gone.Count, Is.EqualTo(8), "all of them before the boss comes");
            Assert.That(sim.Map.Causeways.All(c => c.IsGone));
        }

        [Test]
        public void ThePartyIsNeverUnderWater()
        {
            var sim = new CombatSim(Quiet(DungeonKind.Marsh), 4);
            Causeway first = sim.Map.Causeways[1];
            Vector2 on = sim.Map.PushOutOfWalls(first.Middle, 1f);
            WalkTo(sim, on, () => Vector2.Distance(sim.PartyPosition, on) < 0.5f);
            for (int i = 0; i < 90f / CombatSim.StepSeconds; i++) sim.Step(Vector2.Zero);
            Assert.That(first.IsSinking);
            Assert.That(first.IsGone, Is.False);
            WalkTo(sim, Vector2.Zero, () => first.IsGone);
            Assert.That(first.IsGone);
        }

        [Test]
        public void TheGreatPuzzleFitsAndWeakensTheBoss([Range(0, 20)] int seed)
        {
            SimConfig config = Quiet(DungeonKind.Sanctum);
            config.BossSeconds = 2f;
            var sim = new CombatSim(config, seed);
            Assert.That(sim.Puzzle, Is.InstanceOf<MirrorPuzzle>());
            var puzzle = (MirrorPuzzle)sim.Puzzle;
            Assert.That(puzzle.Mirrors.Count, Is.GreaterThanOrEqualTo(7));
            if (seed > 3) return;
            foreach (HeroClass hero in Enum.GetValues(typeof(HeroClass))) config.StatsFor(hero).MaxHealth = 1e6f;
            List<Mirror> toTurn = puzzle.ToTurn();
            foreach (Mirror mirror in toTurn.Skip(1)) mirror.IsRising = !mirror.IsRising;
            Vector2 last = toTurn[0].Position;
            for (int i = 0; i < 60f / CombatSim.StepSeconds && !sim.BossIsWeakened && !sim.IsOver; i++)
            {
                if (sim.IsChoosing) sim.Choose(0);
                sim.Step(Vector2.Distance(sim.PartyPosition, last) < 1f ? Vector2.Zero : Bots.Toward(sim, last));
            }

            Assert.That(sim.BossIsWeakened);
            Assert.That(sim.BossHealth, Is.InRange(0f, 1f - config.WeakenedShare + 0.001f));
        }

        [Test]
        public void TheStairsLeadToTheMainBossOnADesignedMap()
        {
            SimConfig config = Quiet(DungeonKind.Crypt);
            config.Depth = 4;
            config.BossSeconds = 1f;
            config.Boss.Health = 1f;
            config.GateReach = 999f;
            var sim = new CombatSim(config, 2);
            Assert.That(sim.Map.Design, Is.Null);
            Assert.That(sim.NextBoss, Is.SameAs(config.Dungeon.Bosses[0]));
            for (int i = 0; i < 200f / CombatSim.StepSeconds && !sim.AtGate && !sim.IsOver; i++)
            {
                if (sim.IsChoosing) sim.Choose(0);
                sim.Step(Vector2.Zero);
            }

            Assert.That(sim.AtGate);
            sim.GoDeeper();
            Assert.That(sim.Map.Design, Is.Not.Null);
            Assert.That(sim.Config.BossHere, Is.SameAs(sim.Config.Dungeon.Bosses[0]));
            Assert.That(sim.Tombs.Count, Is.EqualTo(12));
        }

        // The ideas for depth 10 and below

        /// <summary>Heroes who can't fall, so that only the thing in question matters.</summary>
        private static CombatSim Sturdy(DungeonKind kind, int depth, Action<SimConfig> change = null)
        {
            SimConfig config = Quiet(kind, depth);
            foreach (HeroClass hero in Enum.GetValues(typeof(HeroClass))) config.StatsFor(hero).MaxHealth = 1e6f;
            change?.Invoke(config);
            return new CombatSim(config, 4);
        }

        private static void Rest(CombatSim sim, float seconds, Action afterStep = null)
        {
            for (int i = 0; i < seconds / CombatSim.StepSeconds; i++)
            {
                if (sim.IsChoosing) sim.Choose(0);
                sim.Step(Vector2.Zero);
                afterStep?.Invoke();
            }
        }

        /// <summary>Heroes hold their fire, so enemies live long enough to be watched.</summary>
        private static void HoldFire(CombatSim sim)
        {
            sim.AutoCast = false;
            foreach (Hero hero in sim.Heroes) hero.Stats.Range = -10f;
        }

        [Test]
        public void EverySealWeakensTheKing()
        {
            CombatSim sim = Sturdy(DungeonKind.Crypt, 10);
            Device[] seals = sim.Devices.Where(d => d.Kind == DeviceKind.Seal).ToArray();
            Assert.That(seals.Length, Is.EqualTo(5));
            foreach (Device seal in seals.Take(2)) Assert.That(WalkTo(sim, seal.Position, () => seal.IsOpen));
            Assert.That(sim.DevicesUsed, Is.EqualTo(2));
            HoldFire(sim);
            sim.Config.BossSeconds = sim.Time + 0.1f;
            for (int i = 0; i < 300 && sim.BossHealth < 0f; i++) sim.Step(Vector2.Zero);
            Assert.That(sim.BossHealth, Is.InRange(0.9f - 2f * sim.Config.SealShare, 1.001f - 2f * sim.Config.SealShare));
        }

        [Test]
        public void EggsHatchUnlessTheyAreBroken()
        {
            CombatSim sim = Sturdy(DungeonKind.Caverns, 20);
            HoldFire(sim);
            Device next = sim.Devices.OrderBy(d => sim.WalkTo(d.Position)).First();
            Assert.That(WalkTo(sim, next.Position, () => next.IsOpen));
            Assert.That(next.HasHatched, Is.False);
            Assert.That(sim.EnemyCount, Is.Zero);
            Rest(sim, sim.Config.FirstHatching + 1f - sim.Time + sim.Config.SecondsBetweenHatchings);
            Assert.That(sim.Devices.Count(d => d.HasHatched), Is.InRange(1, 2));
            Assert.That(sim.EnemyCount, Is.GreaterThanOrEqualTo(sim.Config.ClutchSize));
            sim.Config.BossSeconds = sim.Time + 0.1f;
            Rest(sim, 6f);
            Assert.That(sim.Devices.All(d => d.IsOpen), "the rest comes with the boss");
        }

        [Test]
        public void ACrystalHoldsEnemiesAndRests()
        {
            CombatSim sim = Sturdy(DungeonKind.Caverns, 15);
            HoldFire(sim);
            Device crystal = sim.Devices.OrderBy(d => sim.WalkTo(d.Position)).First();
            Assert.That(WalkTo(sim, crystal.Position, () => Vector2.Distance(sim.PartyPosition, crystal.Position) < 1f));
            Rest(sim, 2f);
            Assert.That(crystal.IsOpen, Is.False, "nobody is there to hold");
            sim.AddEnemy(EnemyType.Brute, crystal.Position + new Vector2(5f, 0f));
            Rest(sim, 1f);
            Assert.That(crystal.IsOpen);
            Assert.That(sim.Enemies[0].FreezeTime, Is.GreaterThan(1f));
            Rest(sim, sim.Config.CrystalRest + 1f);
            Assert.That(crystal.IsOpen, "not before the party has stepped back");
            WalkTo(sim, Vector2.Zero, () => Vector2.Distance(sim.PartyPosition, crystal.Position) > sim.Config.ChestRadius + 1f);
            Rest(sim, 0.1f);
            Assert.That(crystal.IsOpen, Is.False);
        }

        [Test]
        public void ACannonFiresOnlyWhenItsLeverIsPulled()
        {
            CombatSim sim = Sturdy(DungeonKind.Forge, 15);
            HoldFire(sim);
            Rest(sim, 15f, () => Assert.That(sim.Map.FireHalls.All(h => h.Front < 0f && h.Warning <= 0f)));
            Device lever = sim.Devices.OrderBy(d => sim.WalkTo(d.Position)).First();
            FireHall hall = sim.Map.FireHalls[lever.Target];
            Assert.That(WalkTo(sim, lever.Position, () => Vector2.Distance(sim.PartyPosition, lever.Position) < 2f));
            float ahead = hall.IsReversed ? hall.Length - 14f : 14f;
            Vector2 target = hall.IsSideways ? new Vector2(hall.Min.X + ahead, (hall.Min.Y + hall.Max.Y) * 0.5f) : new Vector2((hall.Min.X + hall.Max.X) * 0.5f, hall.Min.Y + ahead);
            sim.AddEnemy(EnemyType.Brute, target);
            Assert.That(hall.Contains(sim.Enemies[0].Position));
            float before = sim.Enemies[0].Health;
            float least = before;
            bool ran = false;
            Rest(sim, 5f, () =>
            {
                ran |= hall.Front >= 0f;
                least = Math.Min(least, sim.EnemyCount == 0 ? 0f : sim.Enemies[0].Health);
            });
            Assert.That(lever.IsOpen && ran);
            Assert.That(least, Is.LessThan(before));
        }

        [Test]
        public void ASluiceDrainsItsBasin()
        {
            CombatSim sim = Sturdy(DungeonKind.Marsh, 15);
            Assert.That(sim.Map.Causeways.All(c => c.IsGone), "all under water at first");
            foreach (Device sluice in sim.Devices)
            {
                Causeway basin = sim.Map.Causeways[sluice.Target];
                Assert.That(WalkTo(sim, sluice.Position, () => sluice.IsOpen));
                Assert.That(basin.IsGone, Is.False);
                Assert.That(sim.Map.StonesOf(basin).All(sim.Map.IsOpenAt));
            }

            Assert.That(sim.Map.Causeways.Any(c => c.IsGone), Is.False);
        }

        [Test]
        public void TheTideTakesOnePathAtATime()
        {
            CombatSim sim = Sturdy(DungeonKind.Marsh, 10);
            int most = 0, gone = 0, rose = 0;
            Rest(sim, 150f, () =>
            {
                most = Math.Max(most, sim.Map.Causeways.Count(c => c.IsGone));
                gone += sim.Events.Count(e => e.Type == SimEventType.CausewayGone);
                rose += sim.Events.Count(e => e.Type == SimEventType.CausewayRose);
            });
            Assert.That(most, Is.EqualTo(1));
            Assert.That(gone, Is.GreaterThanOrEqualTo(2));
            Assert.That(rose, Is.InRange(gone - 1, gone));
        }

        [TestCase(DungeonKind.Forge, 10)]
        [TestCase(DungeonKind.Forge, 20)]
        [TestCase(DungeonKind.Marsh, 20)]
        public void MovingFloorCarriesEveryoneButNeverIntoAWall(DungeonKind kind, int depth)
        {
            CombatSim sim = Sturdy(kind, depth);
            HoldFire(sim);
            DungeonMap map = sim.Map;
            Vector2 start = map.Floor.Select(c => map.CentreOf(c)).Where(p => map.FlowAt(p) != Vector2.Zero && map.FlowAt(p + map.FlowAt(p) * 4f) == map.FlowAt(p) && map.PushOutOfWalls(p, 1f) == p).OrderBy(sim.WalkTo).First();
            Assert.That(WalkTo(sim, start, () => map.FlowAt(sim.PartyPosition) != Vector2.Zero));
            Vector2 from = sim.PartyPosition, way = map.FlowAt(from);
            Rest(sim, 1f);
            Assert.That(Vector2.Dot(sim.PartyPosition - from, way), Is.GreaterThan(0.5f));
            // A party that wants to go against the flow still can.
            from = sim.PartyPosition;
            way = map.FlowAt(from);
            for (int i = 0; i < 0.5f / CombatSim.StepSeconds; i++) sim.Step(-way);
            Assert.That(Vector2.Dot(sim.PartyPosition - from, way), Is.LessThan(0f));
            Rest(sim, 40f, () => Assert.That(map.IsOpenAt(sim.PartyPosition)));
        }

        [Test]
        public void ThePartySlidesOnIce()
        {
            CombatSim sim = Sturdy(DungeonKind.Sanctum, 15);
            DungeonMap map = sim.Map;
            Vector2 lake = map.Floor.Select(c => map.CentreOf(c)).Where(p => map.IsIceAt(p) && new[] { -4f, 4f }.All(d => map.IsIceAt(p + new Vector2(d, 0f)) && map.IsIceAt(p + new Vector2(0f, d))))
                .OrderBy(sim.WalkTo).First();
            Assert.That(WalkTo(sim, lake, () => Vector2.Distance(sim.PartyPosition, lake) < 1f));
            for (int i = 0; i < 0.6f / CombatSim.StepSeconds; i++) sim.Step(Vector2.UnitX);
            float from = sim.PartyPosition.X;
            sim.Step(Vector2.Zero);
            sim.Step(Vector2.Zero);
            Rest(sim, 1f);
            Assert.That(sim.PartyPosition.X - from, Is.InRange(0.4f, 4f), "it stops, but not at once");
        }

        [Test]
        public void EveryPortalLeadsToItsTwinAndBack()
        {
            CombatSim sim = Sturdy(DungeonKind.Sanctum, 10);
            for (int i = 0; i < sim.Map.Portals.Count; i++)
            {
                Vector2 portal = sim.Map.Portals[i], twin = sim.Map.Portals[i ^ 1];
                bool taken = false;
                // Whoever has just come through one has to step off it first.
                WalkTo(sim, Vector2.Zero, () => Vector2.Distance(sim.PartyPosition, portal) > 2f);
                Rest(sim, 0.1f);
                // Others may lie on the way, so what counts is which one was used last.
                Assert.That(WalkTo(sim, portal, () =>
                {
                    foreach (SimEvent e in sim.Events) taken |= e.Type == SimEventType.PortalTaken && e.Subject == (i ^ 1);
                    return taken;
                }), $"portal {i}");
                Assert.That(Vector2.Distance(sim.PartyPosition, twin), Is.LessThan(1f));
                Assert.That(sim.Heroes.All(h => Vector2.Distance(h.Position, twin) < 6f && sim.Map.IsOpenAt(h.Position)));
                Vector2 there = sim.PartyPosition;
                Rest(sim, sim.Config.PortalRest + 1f);
                Assert.That(Vector2.Distance(sim.PartyPosition, there), Is.LessThan(1f), "nobody is thrown back and forth");
            }
        }

        [Test]
        public void AWaveCarriesEveryoneAlongAndHurtsOnlyEnemies()
        {
            CombatSim sim = Sturdy(DungeonKind.Crypt, 15);
            FireHall hall = sim.Map.FireHalls[0];
            Vector2 middle = (hall.Min + hall.Max) * 0.5f;
            Assert.That(WalkTo(sim, middle, () => Vector2.Distance(sim.PartyPosition, middle) < 1f));
            HoldFire(sim);
            for (int i = 0; i < 60f / CombatSim.StepSeconds && !(hall.Front >= 0f && hall.Front < 1f); i++) sim.Step(Bots.Toward(sim, middle));
            float health = sim.Heroes.Sum(h => h.Health), along = hall.Along(sim.PartyPosition);
            Rest(sim, hall.Length / sim.Config.WaveSpeed);
            Assert.That(hall.Along(sim.PartyPosition), Is.GreaterThan(along + 3f));
            Assert.That(sim.Heroes.Sum(h => h.Health), Is.GreaterThanOrEqualTo(health - 1f));
        }

        [Test]
        public void TheGreatLightBurnsEnemiesAndHealsHeroes()
        {
            CombatSim sim = Sturdy(DungeonKind.Sanctum, 20);
            HoldFire(sim);
            Assert.That(sim.IsInBeam(new Vector2(MathF.Cos(sim.BeamAngle), MathF.Sin(sim.BeamAngle)) * 4f));
            Assert.That(sim.IsInBeam(-new Vector2(MathF.Cos(sim.BeamAngle), MathF.Sin(sim.BeamAngle)) * 4f), Is.False);
            WalkTo(sim, Vector2.Zero, () => sim.PartyPosition.Length() < 1f);
            sim.AddEnemy(EnemyType.Brute, new Vector2(6f, 0f));
            float most = sim.Enemies[0].Health, least = most;
            foreach (Hero hero in sim.Heroes) hero.Health *= 0.5f;
            float hurt = sim.Heroes.Sum(h => h.Health);
            Rest(sim, sim.Config.BeamTurn, () => least = Math.Min(least, sim.EnemyCount == 0 ? 0f : sim.Enemies[0].Health));
            Assert.That(least, Is.LessThan(most));
            Assert.That(sim.Heroes.Sum(h => h.Health), Is.GreaterThan(hurt));
        }

        [Test]
        public void TheLightlessHallsStayDarkAndBraziersFeedTheTorch()
        {
            CombatSim sim = Sturdy(DungeonKind.Crypt, 20);
            Assert.That(sim.IsDark && sim.IsAlwaysDark);
            Rest(sim, 60f);
            Assert.That(sim.IsDark);
            float low = sim.LightRadius;
            Assert.That(low, Is.LessThan(sim.Config.TorchLight).And.GreaterThan(1f));
            Device brazier = sim.Devices.OrderBy(d => sim.WalkTo(d.Position)).First();
            Assert.That(WalkTo(sim, brazier.Position, () => brazier.IsOpen));
            Assert.That(sim.LightRadius, Is.GreaterThan(low));
            Assert.That(sim.Braziers, Has.No.Member(brazier.Position));
            WalkTo(sim, Vector2.Zero, () => Vector2.Distance(sim.PartyPosition, brazier.Position) > 6f);
            Rest(sim, sim.Config.BrazierRest);
            Assert.That(sim.Braziers, Has.Member(brazier.Position), "it burns again");
        }

        [Test]
        public void ABoulderHurtsWhoeverStandsInItsWay()
        {
            CombatSim sim = Sturdy(DungeonKind.Caverns, 10);
            FireHall hall = sim.Map.FireHalls[0];
            Vector2 middle = (hall.Min + hall.Max) * 0.5f;
            Assert.That(WalkTo(sim, middle, () => Vector2.Distance(sim.PartyPosition, middle) < 1f));
            HoldFire(sim);
            sim.AddEnemy(EnemyType.Brute, middle + new Vector2(1.5f, 1.5f));
            float before = sim.Heroes.Sum(h => h.Health), enemy = sim.Enemies[0].Health, least = enemy;
            float lowest = before;
            Rest(sim, sim.Config.FireBeat + 3f, () =>
            {
                lowest = Math.Min(lowest, sim.Heroes.Sum(h => h.Health));
                least = Math.Min(least, sim.EnemyCount == 0 ? 0f : sim.Enemies[0].Health);
            });
            Assert.That(lowest, Is.LessThan(before));
            Assert.That(least, Is.LessThan(enemy));
        }

        [Test, Explicit("Prints how bots fare on the maps drawn by hand, beside random maps of the same depth.")]
        public void DesignedMapReport()
        {
            int runs = int.Parse(Environment.GetEnvironmentVariable("RUNS") ?? "40");
            int depth = int.Parse(Environment.GetEnvironmentVariable("DEPTH") ?? "5");
            string only = Environment.GetEnvironmentVariable("DUNGEONS");
            foreach (DungeonKind kind in Kinds.Where(k => only == null || only.Contains(k.ToString())))
            foreach (bool casual in new[] { false, true })
            foreach (bool designed in new[] { false, true })
            {
                var sims = new CombatSim[runs];
                Parallel.For(0, runs, seed =>
                {
                    SimConfig config = At(kind, depth);
                    config.HasDesignedMaps = designed;
                    Dungeon.All[(int)kind].EaseIn(config);
                    sims[seed] = casual ? Bots.PlayCasually(new CombatSim(config, seed), seed) : Bots.Play(Bots.Kite, seed, config: config, maxSeconds: 400f);
                });
                double Mean(Func<CombatSim, double> of) => sims.Average(of);
                TestContext.Out.WriteLine($"{kind,-9} {(casual ? "casual" : "kite  ")} {(designed ? "drawn " : "random")}: beat {sims.Count(s => s.BossesBeaten > 0),2} won {sims.Count(s => s.Outcome == RunOutcome.Won),2}/{runs} {Mean(s => s.Time):0}s" +
                    $" kills {Mean(s => s.Kills):0} level {Mean(s => s.Level):0.0} chests {Mean(s => s.ChestsOpened):0.0} gold {Mean(s => s.Gold):0} seen {Mean(s => s.Map?.Explored ?? 0f):0.00} fallen {Mean(s => s.HeroesFallen):0.0}" +
                    $" tombs {Mean(s => s.TombsOpened):0.0} webs {Mean(s => s.WebsCut):0.0} used {Mean(s => s.DevicesUsed):0.0} puzzle {sims.Count(s => s.BossIsWeakened)}");
            }
        }

        [Test, Explicit("Prints how several ways to play fare on the maps for one DEPTH, to find those that are too good.")]
        public void DesignedMapWays()
        {
            int runs = int.Parse(Environment.GetEnvironmentVariable("RUNS") ?? "24"), depth = int.Parse(Environment.GetEnvironmentVariable("DEPTH") ?? "10");
            string only = Environment.GetEnvironmentVariable("DUNGEONS"), ways = Environment.GetEnvironmentVariable("WAYS");
            var bots = new Dictionary<string, Func<Func<CombatSim, Vector2>>>
            {
                ["casual"] = null,
                ["kite"] = () => Bots.Kite,
                ["handy"] = () => Bots.Handy,
                ["middle"] = () => Bots.Camp(s => Vector2.Zero),
                ["start"] = () => Bots.Camp(s => s.Map.StartRoom.Middle),
                ["corner"] = () => Bots.Camp(Bots.DeadEnd),
                ["special"] = () => Bots.Camp(s => s.Devices.Count > 0 ? s.Devices[0].Position + new Vector2(0f, -1f) : s.Map.Portals.Count > 0 ? s.Map.Portals[0] + new Vector2(2f, 0f)
                    : s.Map.FireHalls.Count > 0 ? (s.Map.FireHalls[0].Min + s.Map.FireHalls[0].Max) * 0.5f : new Vector2(3f, 0f))
            };
            foreach (DungeonKind kind in Kinds.Where(k => only == null || only.Contains(k.ToString())))
            {
                var line = new List<string>();
                foreach (string way in bots.Keys.Where(w => ways == null || ways.Contains(w)))
                {
                    var sims = new CombatSim[runs];
                    Parallel.For(0, runs, seed =>
                    {
                        SimConfig config = At(kind, depth);
                        Dungeon.All[(int)kind].EaseIn(config);
                        sims[seed] = way == "casual" ? Bots.PlayCasually(new CombatSim(config, seed), seed) : Bots.Play(bots[way](), seed, config: config, maxSeconds: 400f);
                    });
                    line.Add($"{way} {sims.Count(s => s.BossesBeaten > 0)} ({sims.Average(s => s.Kills):0} kills, {sims.Average(s => s.Gold):0} gold, {sims.Average(s => s.DevicesUsed):0.0} used)");
                }

                TestContext.Out.WriteLine($"{kind} {depth}: " + string.Join(", ", line));
            }
        }
    }
}

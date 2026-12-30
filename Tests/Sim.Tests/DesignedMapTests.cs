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
        private static SimConfig Quiet(DungeonKind kind)
        {
            SimConfig config = At(kind);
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

        private static DungeonMap MapOf(DungeonKind kind)
        {
            SimConfig config = At(kind);
            return new DungeonMap(config.Map, DesignedMap.For(kind, 5), new SimRandom(3));
        }

        [Test]
        public void EveryFifthDepthHasOne([Values] DungeonKind kind)
        {
            Assert.That(DesignedMap.For(kind, 5), Is.Not.Null);
            Assert.That(DesignedMap.For(kind, 10), Is.Not.Null);
            Assert.That(DesignedMap.For(kind, 4), Is.Null);
            Assert.That(new CombatSim(At(kind), 1).Map.Design, Is.SameAs(DesignedMap.For(kind, 5)));
            Assert.That(new CombatSim(At(kind, 6), 1).Map.Design, Is.Null);
            SimConfig without = At(kind);
            without.HasDesignedMaps = false;
            Assert.That(new CombatSim(without, 1).Map.Design, Is.Null);
        }

        [Test]
        public void TheDrawingIsSound([Values] DungeonKind kind)
        {
            DesignedMap design = DesignedMap.For(kind, 5);
            Assert.That(design.Rows.All(r => r.Length == design.Width), "every row is as long as the others");
            Assert.That($"{design.Name}: {design.Hint}".Length, Is.LessThanOrEqualTo(46), "the banner has no more room");
            DungeonMap map = MapOf(kind);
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
        public void NobodyIsEverLockedOut([Values] DungeonKind kind)
        {
            DungeonMap map = MapOf(kind);
            var field = new FlowField(map);
            void AllReached(string when)
            {
                field.Lead(map.StartRoom.Middle);
                foreach (MapRoom room in map.Rooms)
                    Assert.That(float.IsInfinity(field.DistanceFrom(room.Middle)), Is.EqualTo(room.Kind == RoomKind.Treasury || room.Kind == RoomKind.Secret), $"{room.Kind} {when}");
                foreach (Vector2 tomb in map.TombSpots) Assert.That(float.IsInfinity(field.DistanceFrom(tomb)), Is.False);
            }

            AllReached("at first");
            for (int i = 0; i < map.Causeways.Count; i++)
            {
                map.Sink(map.Causeways[i]);
                AllReached($"after the water took {i + 1}");
            }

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

        [Test, Explicit("Prints how bots fare on the maps drawn by hand, beside random maps of the same depth.")]
        public void DesignedMapReport()
        {
            int runs = int.Parse(Environment.GetEnvironmentVariable("RUNS") ?? "40");
            string only = Environment.GetEnvironmentVariable("DUNGEONS");
            foreach (DungeonKind kind in Kinds.Where(k => only == null || only.Contains(k.ToString())))
            foreach (bool casual in new[] { false, true })
            foreach (bool designed in new[] { false, true })
            {
                var sims = new CombatSim[runs];
                Parallel.For(0, runs, seed =>
                {
                    SimConfig config = At(kind);
                    config.HasDesignedMaps = designed;
                    Dungeon.All[(int)kind].EaseIn(config);
                    sims[seed] = casual ? Bots.PlayCasually(new CombatSim(config, seed), seed) : Bots.Play(Bots.Kite, seed, config: config, maxSeconds: 400f);
                });
                double Mean(Func<CombatSim, double> of) => sims.Average(of);
                TestContext.Out.WriteLine($"{kind,-9} {(casual ? "casual" : "kite  ")} {(designed ? "drawn " : "random")}: beat {sims.Count(s => s.BossesBeaten > 0),2} won {sims.Count(s => s.Outcome == RunOutcome.Won),2}/{runs} {Mean(s => s.Time):0}s" +
                    $" kills {Mean(s => s.Kills):0} level {Mean(s => s.Level):0.0} chests {Mean(s => s.ChestsOpened):0.0} gold {Mean(s => s.Gold):0} seen {Mean(s => s.Map?.Explored ?? 0f):0.00} fallen {Mean(s => s.HeroesFallen):0.0}" +
                    $" tombs {Mean(s => s.TombsOpened):0.0} webs {Mean(s => s.WebsCut):0.0} puzzle {sims.Count(s => s.BossIsWeakened)}");
            }
        }
    }
}

using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using DungeonCrawlers.Sim;
using NUnit.Framework;

namespace DungeonCrawlers.Tests
{
    [Parallelizable(ParallelScope.All)]
    public class PuzzleTests
    {
        /// <summary>None of them helps with any puzzle.</summary>
        private static readonly HeroClass[] Nobody = { HeroClass.Rogue, HeroClass.Rogue, HeroClass.Rogue, HeroClass.Rogue };

        private static SimConfig With(DungeonKind dungeon, params PuzzleKind[] kinds)
        {
            var config = new SimConfig();
            Dungeon.All[(int)dungeon].ApplyTo(config);
            config.Map.Puzzles = kinds;
            return config;
        }

        /// <summary>A map without anything that hurts or gets in the way.</summary>
        private static CombatSim Quiet(PuzzleKind kind, int seed = 1, DungeonKind dungeon = DungeonKind.Crypt, HeroClass[] party = null, Action<SimConfig> change = null)
        {
            SimConfig config = With(dungeon, kind);
            config.FirstWaveSpawnsPerSecond = config.SpawnsPerSecondPerWave = config.EruptionSeconds = config.EnemyDamageScale = 0f;
            config.BossSeconds = 9999f;
            config.FirstLevelExperience = int.MaxValue;
            config.Map.Sleepers = config.Map.Traps = 0;
            change?.Invoke(config);
            return new CombatSim(config, seed, party);
        }

        private static void WalkTo(CombatSim sim, Vector2 place, float near = 0.1f)
        {
            float limit = sim.Time + 60f;
            while (Vector2.Distance(sim.PartyPosition, place) > near)
            {
                sim.Step(Bots.Toward(sim, place));
                if (sim.IsChoosing) return;
                Assert.That(sim.Time, Is.LessThan(limit), $"stuck at {sim.PartyPosition} on the way to {place}");
            }
        }

        private static bool Within(CombatSim sim, float seconds, Func<bool> done)
        {
            for (float end = sim.Time + seconds; sim.Time < end && !sim.IsChoosing && !done();) sim.Step(Vector2.Zero);
            return done();
        }

        /// <summary>Lets the test solver play until the puzzle is over.</summary>
        private static void Solve(CombatSim sim, float seconds = 90f)
        {
            Func<CombatSim, Vector2> solver = Bots.PuzzleSolver();
            for (float end = sim.Time + seconds; sim.Time < end && !sim.Puzzle.IsOver;)
            {
                if (sim.Question != null) sim.Choose(sim.Question.Answers.ToList().IndexOf(sim.Question.Riddle.Answer));
                else if (sim.IsChoosing) sim.Choose(0);
                sim.Step(solver(sim));
            }
        }

        private static int Count(CombatSim sim, SimEventType type) => sim.Events.Count(e => e.Type == type);

        [Test]
        public void EveryPuzzleCanBeSolvedInEveryDungeon([Values] PuzzleKind kind, [Values] DungeonKind dungeon, [Range(1, 6)] int seed)
        {
            CombatSim sim = Quiet(kind, seed, dungeon);
            Assert.That(sim.Puzzle.Kind, Is.EqualTo(kind));
            Solve(sim, 150f);
            Assert.That(sim.Puzzle.IsSolved);
            Assert.That(sim.Puzzle.Mistakes, Is.Zero);
            Assert.That(Count(sim, SimEventType.PuzzleSolved), Is.EqualTo(1));
            Assert.That(sim.PuzzlesSolved, Is.EqualTo(1));

            Chest chest = sim.Chests.Last();
            Assert.That(chest.Stats, Is.SameAs(sim.Config.PuzzleChest));
            Assert.That(chest.Secret, Is.EqualTo(ChestSecret.None));
            WalkTo(sim, chest.Position, 1f);
            Assert.That(Within(sim, 5f, () => chest.IsOpen));
        }

        [Test]
        public void ThePuzzleRoomHasSpaceAndNothingElse([Values] DungeonKind dungeon, [Range(1, 12)] int seed)
        {
            SimConfig config = With(dungeon, PuzzleKind.Riddle);
            var sim = new CombatSim(config, seed);
            MapRoom room = sim.Map.PuzzleRoom;
            Assert.That(room.Kind, Is.EqualTo(RoomKind.Chamber));
            Assert.That(sim.Puzzle.Position, Is.EqualTo(room.Middle));
            for (float x = -4f; x <= 4f; x += 0.5f)
            for (float y = -3f; y <= 3f; y += 0.5f)
                Assert.That(sim.Map.IsOpenAt(room.Middle + new Vector2(x, y)), $"{x}, {y}");

            bool IsInside(Vector2 place) => Vector2.Distance(place, Vector2.Clamp(place, room.Middle - new Vector2(5f, 4f), room.Middle + new Vector2(5f, 4f))) == 0f;
            Assert.That(sim.SpringPosition is Vector2 spring && IsInside(spring), Is.False);
            Assert.That(IsInside(sim.KeyPosition), Is.False);
            // Everything the party can find, once it has seen the whole map.
            foreach (MapRoom other in sim.Map.Rooms) sim.Map.Look(other.Middle, 40f);
            sim.Step(Vector2.UnitX);
            Assert.That(sim.Chests.Any(c => IsInside(c.Position)), Is.False);
            Assert.That(sim.Shrines.Any(s => IsInside(s.Position)), Is.False);
        }

        [Test]
        public void WithoutPuzzlesTheMapHasNoRoomForThem()
        {
            var sim = new CombatSim(With(DungeonKind.Crypt), 1);
            Assert.That(sim.Puzzle, Is.Null);
            Assert.That(sim.Map.PuzzleRoom, Is.Null);
            for (int i = 0; i < 60; i++) sim.Step(Vector2.UnitX);
        }

        [Test]
        public void EveryKindComesUp()
        {
            PuzzleKind[] all = Enum.GetValues(typeof(PuzzleKind)).Cast<PuzzleKind>().ToArray();
            var seen = Enumerable.Range(1, 40).Select(seed => new CombatSim(With(DungeonKind.Crypt, all), seed).Puzzle.Kind).ToHashSet();
            Assert.That(seen, Is.EquivalentTo(all));
        }

        [Test]
        public void TheOathOfTheLongRoadHasNoPlates()
        {
            for (int seed = 1; seed < 20; seed++)
            {
                SimConfig config = With(DungeonKind.Crypt, PuzzleKind.Plates, PuzzleKind.Stones);
                config.Rules.Add(RunRule.LongRoad);
                Assert.That(new CombatSim(config, seed).Puzzle.Kind, Is.EqualTo(PuzzleKind.Stones));
            }
        }

        // Plates

        [Test]
        public void PlatesWantTheRightFormation()
        {
            for (int seed = 1; seed < 12; seed++)
            {
                CombatSim sim = Quiet(PuzzleKind.Plates, seed, party: Nobody);
                var plates = (PlatePuzzle)sim.Puzzle;
                Assert.That(plates.Figures, Is.EquivalentTo(new[] { Formation.Diamond, Formation.Square, Formation.Snake }));
                if (plates.Figure == Formation.Snake) continue;
                sim.Formation = plates.Figure == Formation.Diamond ? Formation.Square : Formation.Diamond;
                WalkTo(sim, plates.Position);
                Within(sim, 4f, () => false);
                Assert.That(plates.Done, Is.Zero, "the wrong one");
                sim.Formation = plates.Figure;
                Assert.That(Within(sim, 4f, () => plates.Done == 1), "the right one");
            }
        }

        [Test]
        public void NobodyWaitsForAFallenHeroOnThePlates([Range(0, 3)] int fallen, [Range(1, 4)] int seed)
        {
            CombatSim sim = Quiet(PuzzleKind.Plates, seed, change: c => c.ReviveSeconds = 9999f);
            Hero hero = sim.Heroes[fallen];
            WalkTo(sim, sim.Puzzle.Position, 5f);
            hero.IsDown = true;
            Solve(sim);
            Assert.That(sim.Puzzle.IsSolved);
        }

        // Stones

        [Test]
        public void TheStonesSingATuneThatThePartyWalks()
        {
            CombatSim sim = Quiet(PuzzleKind.Stones, party: Nobody);
            var puzzle = (StonePuzzle)sim.Puzzle;
            WalkTo(sim, puzzle.Position);
            var heard = new List<int>();
            for (int i = 0; i < 60 * 5 && !puzzle.IsListening; i++)
            {
                sim.Step(Vector2.Zero);
                heard.AddRange(sim.Events.Where(e => e.Type == SimEventType.StoneSang).Select(e => e.Subject));
            }

            Assert.That(heard, Is.EqualTo(puzzle.Tune));
            Assert.That(heard.Zip(heard.Skip(1), (a, b) => a == b), Has.None.True);
        }

        [Test]
        public void WrongStonesBringMonstersAndTheThirdIsTheLast()
        {
            CombatSim sim = Quiet(PuzzleKind.Stones, change: c => c.StoneHintSeconds = 9999f);
            var puzzle = (StonePuzzle)sim.Puzzle;
            foreach (Hero hero in sim.Heroes) (hero.Stats.Range, hero.Stats.ThrowRange, hero.Stats.Auto) = (-10f, -10f, AutoAbility.None);
            for (int mistake = 1; mistake <= 3; mistake++)
            {
                WalkTo(sim, puzzle.Position);
                Assert.That(Within(sim, 6f, () => puzzle.IsListening));
                int before = sim.EnemyCount;
                WalkTo(sim, puzzle.Stones[(puzzle.Tune[0] + 1) % StonePuzzle.StoneCount], 0.5f);
                Assert.That(puzzle.Mistakes, Is.EqualTo(mistake));
                Assert.That(sim.EnemyCount, Is.EqualTo(before + sim.Config.PuzzleAmbush));
                Assert.That(puzzle.IsBroken, Is.EqualTo(mistake == 3));
            }

            WalkTo(sim, puzzle.Position);
            Assert.That(Within(sim, 5f, () => puzzle.IsSinging), Is.False);
        }

        [Test]
        public void ThePartyCanHearTheTuneAgain()
        {
            CombatSim sim = Quiet(PuzzleKind.Stones);
            var puzzle = (StonePuzzle)sim.Puzzle;
            WalkTo(sim, puzzle.Position);
            Within(sim, 6f, () => puzzle.IsListening);
            Assert.That(Within(sim, sim.Config.TuneAgainSeconds - 0.2f, () => puzzle.IsSinging), Is.False);
            Assert.That(Within(sim, 0.4f, () => puzzle.IsSinging));
            Assert.That(puzzle.Mistakes, Is.Zero);
        }

        [Test]
        public void AScoutSeesTheNextStone([Values] bool withScout)
        {
            var party = withScout ? new[] { HeroClass.Ranger, HeroClass.Wizard, HeroClass.Cleric, HeroClass.Paladin }
                : new[] { HeroClass.Fighter, HeroClass.Wizard, HeroClass.Cleric, HeroClass.Paladin };
            CombatSim sim = Quiet(PuzzleKind.Stones, party: party);
            var puzzle = (StonePuzzle)sim.Puzzle;
            WalkTo(sim, puzzle.Position);
            Within(sim, 6f, () => puzzle.IsListening);
            WalkTo(sim, puzzle.Position + new Vector2(1.2f, 0f));
            Assert.That(Within(sim, 5f, () => puzzle.Hint == puzzle.Tune[0]), Is.EqualTo(withScout));
        }

        // Mirrors

        [Test]
        public void TheLightLeadsThroughSeveralRooms([Values] DungeonKind dungeon, [Range(1, 20)] int seed)
        {
            CombatSim sim = Quiet(PuzzleKind.Mirrors, seed, dungeon);
            Assert.That(sim.Puzzle.Kind, Is.EqualTo(PuzzleKind.Mirrors), "there is room for it");
            var puzzle = (MirrorPuzzle)sim.Puzzle;
            Assert.That(puzzle.Shine(), Is.False);
            Assert.That(puzzle.ToTurn().Count, Is.GreaterThanOrEqualTo(sim.Config.FewestMirrorTurns));
            Vector2[] parts = puzzle.Mirrors.Select(m => m.Position).Append(puzzle.Lamp).Append(puzzle.Crystal).ToArray();
            for (int i = 0; i < parts.Length; i++)
            for (int k = 0; k < i; k++) Assert.That(Vector2.Distance(parts[i], parts[k]), Is.GreaterThanOrEqualTo(sim.Config.MirrorsApart));

            foreach (Mirror mirror in puzzle.ToTurn()) mirror.IsRising = !mirror.IsRising;
            Assert.That(puzzle.Shine());
            Assert.That(puzzle.Light.Count, Is.GreaterThanOrEqualTo(6), "a lamp, four mirrors or more, and the crystal");
            float length = puzzle.Light.Zip(puzzle.Light.Skip(1), Vector2.Distance).Sum();
            Assert.That(length, Is.InRange(sim.Config.ShortestLight * 0.6f, sim.Config.LongestLight + 1f));
            float span = parts.Max(p => p.X) - parts.Min(p => p.X) + parts.Max(p => p.Y) - parts.Min(p => p.Y);
            Assert.That(span, Is.GreaterThanOrEqualTo(28f), "further than any one room");
        }

        [Test]
        public void AMirrorTurnsOnceUntilThePartyStepsBack()
        {
            CombatSim sim = Quiet(PuzzleKind.Mirrors, party: Nobody);
            Mirror mirror = ((MirrorPuzzle)sim.Puzzle).Mirrors[0];
            bool before = mirror.IsRising;
            WalkTo(sim, mirror.Position, 0.5f);
            Assert.That(Within(sim, 2f, () => mirror.IsRising != before));
            Assert.That(Within(sim, 3f, () => mirror.IsRising == before), Is.False);
        }

        [Test]
        public void TheLightStaysInsideTheDungeon([Values] DungeonKind dungeon, [Range(1, 8)] int seed)
        {
            CombatSim sim = Quiet(PuzzleKind.Mirrors, seed, dungeon);
            IReadOnlyList<Vector2> light = ((MirrorPuzzle)sim.Puzzle).Light;
            Assert.That(light.Count, Is.GreaterThan(1));
            for (int i = 1; i < light.Count; i++)
            for (float t = 0f; t <= 1f; t += 0.05f)
                Assert.That(sim.Map.IsFloorAt(Vector2.Lerp(light[i - 1], light[i], t)));
        }

        // The riddle

        private static void Check(Riddle riddle)
        {
            Assert.That(riddle.Wrong.Append(riddle.Answer), Is.Unique, riddle.Question);
            Assert.That(riddle.Wrong.Count, Is.EqualTo(3), riddle.Question);
            Assert.That(riddle.Question.Length, Is.LessThanOrEqualTo(255), riddle.Question);
            Assert.That(riddle.Wrong.Append(riddle.Answer).Max(a => a.Length), Is.LessThanOrEqualTo(26), riddle.Question);
        }

        [Test]
        public void RiddlesHaveFourDifferentAnswers()
        {
            Assert.That(Riddle.Written.Select(r => r.Question).Where(q => !q.StartsWith("Three belong")), Is.Unique);
            Assert.That(Riddle.Ids, Is.Unique);
            foreach (Riddle riddle in Riddle.Written)
            {
                Check(riddle);
                Assert.That(riddle.Question.Length, Is.LessThanOrEqualTo(130), riddle.Question);
            }
        }

        [Test]
        public void TheFacesAskEverythingBeforeTheyAskAnythingAgain()
        {
            CombatSim sim = AtTheFace();
            var random = new SimRandom(5);
            var asked = new List<string>();
            var last = new Dictionary<string, int>();
            var kinds = new List<RiddleKind>();
            var perKind = Riddle.Ids.GroupBy(id => id.Split('-')[0]).ToDictionary(g => g.Key, g => g.Count());
            for (int i = 0; i < 4000; i++)
            {
                Riddle riddle = Riddle.Choose(sim, asked, random);
                Check(riddle);
                string id = asked[^1];
                if (last.TryGetValue(id, out int before) && riddle.Kind != RiddleKind.Journey)
                    Assert.That(kinds.Skip(before + 1).Count(k => k == riddle.Kind), Is.GreaterThanOrEqualTo(perKind[riddle.Kind.ToString()] - 1), riddle.Question);
                last[id] = i;
                Assert.That(kinds.TakeLast(6), Has.None.EqualTo(riddle.Kind));
                kinds.Add(riddle.Kind);
            }

            Assert.That(asked, Is.Unique);
            Assert.That(kinds.Distinct().Count(), Is.EqualTo(Enum.GetValues(typeof(RiddleKind)).Length));
        }

        [Test]
        public void HiddenWordsFitOnlyOneAnswer()
        {
            string Bare(string word) => new string(word.ToUpperInvariant().Where(l => !"AEIOU".Contains(l)).ToArray());
            string Sorted(string word) => new string(word.ToUpperInvariant().OrderBy(l => l).ToArray());
            CombatSim sim = AtTheFace();
            var random = new SimRandom(9);
            var asked = new List<string>();
            for (int i = 0; i < 3000; i++)
            {
                Riddle riddle = Riddle.Choose(sim, asked, random);
                if (riddle.Kind != RiddleKind.Inscription) continue;
                Assert.That(riddle.Wrong.Append(riddle.Answer).Select(Bare), Is.Unique);
                Assert.That(riddle.Wrong.Append(riddle.Answer).Select(Sorted), Is.Unique);
            }
        }

        [Test]
        public void TheNextRunBringsSomethingElse()
        {
            var profile = new Profile();
            var heard = new List<string>();
            PuzzleKind? before = null;
            for (int run = 1; run <= 12; run++)
            {
                SimConfig config = With(DungeonKind.Crypt, new MapPlan().Puzzles);
                CombatSim sim = profile.StartRun(config, run);
                Assert.That(sim.Puzzle.Kind, Is.Not.EqualTo(before));
                before = sim.Puzzle.Kind;
                sim.Puzzle.IsFound = true;
                if (sim.Puzzle is RiddlePuzzle puzzle)
                {
                    puzzle.Ask(Riddle.Choose(sim, sim.RiddlesHeard, new SimRandom(run)), new SimRandom(run));
                    heard.Add(puzzle.Riddle.Question);
                    Assert.That(RunRecord.Of(sim, profile, DateTime.Now).Puzzles[0], Does.StartWith("Riddle: found, ").And.EndsWith(puzzle.Riddle.Question));
                }

                // Saving often must not count anything twice.
                profile.Keep(sim);
                profile.Keep(sim);
                Assert.That(profile.Data.Riddles.Count, Is.EqualTo(heard.Count));
                Assert.That(profile.Data.Puzzles.Count, Is.EqualTo(Math.Min(run, 8)));
            }

            Assert.That(heard.Count, Is.GreaterThan(1));
            Assert.That(heard, Is.Unique);
        }

        [Test, Explicit("Prints how big the mirror puzzles are, and how long they take to lay out.")]
        public void MirrorReport([Values] DungeonKind dungeon)
        {
            CombatSim[] sims = Enumerable.Range(1, 200).Select(seed => Quiet(PuzzleKind.Mirrors, seed, dungeon)).ToArray();
            MirrorPuzzle[] all = sims.Select(s => s.Puzzle).OfType<MirrorPuzzle>().ToArray();
            string Spread(Func<MirrorPuzzle, float> measure) => string.Join(" ", all.Select(measure).OrderBy(v => v).Where((v, i) => i == 0 || i == all.Length / 10 || i == all.Length / 2 || i == all.Length - 1).Select(v => $"{v:0}"));
            var clock = System.Diagnostics.Stopwatch.StartNew();
            for (int seed = 1; seed <= 40; seed++) Quiet(PuzzleKind.Mirrors, seed, dungeon);
            double with = clock.Elapsed.TotalMilliseconds;
            clock.Restart();
            for (int seed = 1; seed <= 40; seed++) Quiet(PuzzleKind.Riddle, seed, dungeon);
            float[] seconds = sims.Where(s => s.Puzzle is MirrorPuzzle).Select(s =>
            {
                Solve(s, 200f);
                return s.Puzzle.IsSolved ? s.Time : 999f;
            }).ToArray();
            string mirrors = Spread(p => p.Mirrors.Count);
            TestContext.WriteLine($"REPORT {dungeon}: {all.Length} of 200, mirrors {mirrors}, from lamp to crystal {Spread(p => Vector2.Distance(p.Lamp, p.Crystal))}, " +
                $"solved in {seconds.Min():0} to {seconds.Max():0}, on average {seconds.Average():0} seconds; {(with - clock.Elapsed.TotalMilliseconds) / 40:0.0} ms");
        }

        [Test, Explicit("Prints riddles, to read them.")]
        public void RiddleReport()
        {
            CombatSim sim = AtTheFace();
            var random = new SimRandom(3);
            var asked = new List<string>();
            foreach (Riddle riddle in Enumerable.Range(0, 1500).Select(i => Riddle.Choose(sim, asked, random)).Where(r => !Riddle.Written.Contains(r)).GroupBy(r => r.Kind).SelectMany(g => g.Take(14)))
                TestContext.WriteLine($"REPORT {riddle.Kind}: {riddle.Question} -> {riddle.Answer} | {string.Join(", ", riddle.Wrong)}");
        }

        private static CombatSim AtTheFace(HeroClass[] party = null)
        {
            CombatSim sim = Quiet(PuzzleKind.Riddle, party: party);
            WalkTo(sim, sim.Puzzle.Position);
            Assert.That(sim.Question, Is.Not.Null);
            Assert.That(sim.IsChoosing);
            float time = sim.Time;
            sim.Step(Vector2.UnitX);
            Assert.That(sim.Time, Is.EqualTo(time), "the run waits");
            return sim;
        }

        [Test]
        public void AWrongAnswerIsTheOnlyOne()
        {
            CombatSim sim = AtTheFace(Nobody);
            RiddlePuzzle puzzle = sim.Question;
            Assert.That(puzzle.Answers.Count, Is.EqualTo(4));
            sim.Choose(puzzle.Answers.ToList().FindIndex(a => a != puzzle.Riddle.Answer));
            int before = sim.EnemyCount;
            sim.Step(Vector2.Zero);
            Assert.That(Count(sim, SimEventType.PuzzleFailed), Is.EqualTo(1));
            Assert.That(sim.EnemyCount, Is.EqualTo(before + sim.Config.PuzzleAmbush));
            Assert.That(puzzle.IsBroken);
            Assert.That(Within(sim, 3f, () => sim.IsChoosing), Is.False);
        }

        [Test]
        public void ThePartyCanWalkAwayAndComeBack()
        {
            CombatSim sim = AtTheFace();
            RiddlePuzzle puzzle = sim.Question;
            string[] answers = puzzle.Answers.ToArray();
            sim.Choose(answers.Length);
            Assert.That(Within(sim, 3f, () => sim.IsChoosing), Is.False, "it does not ask twice");
            WalkTo(sim, puzzle.Position + new Vector2(0f, -3.45f));
            Assert.That(puzzle.IsOver, Is.False);
            WalkTo(sim, puzzle.Position);
            Assert.That(sim.Question, Is.SameAs(puzzle));
            Assert.That(puzzle.Answers, Is.EqualTo(answers));
        }

        [TestCase(new[] { HeroClass.Fighter, HeroClass.Fighter, HeroClass.Fighter, HeroClass.Fighter }, 4)]
        [TestCase(new[] { HeroClass.Wizard, HeroClass.Wizard, HeroClass.Fighter, HeroClass.Fighter }, 3)]
        [TestCase(new[] { HeroClass.Wizard, HeroClass.Bard, HeroClass.Fighter, HeroClass.Fighter }, 2)]
        [TestCase(new[] { HeroClass.Wizard, HeroClass.Bard, HeroClass.Warlock, HeroClass.Fighter }, 2)]
        public void LearnedHeroesRuleOutWrongAnswers(HeroClass[] party, int left)
        {
            RiddlePuzzle puzzle = AtTheFace(party).Question;
            Assert.That(puzzle.Answers.Count, Is.EqualTo(left));
            Assert.That(puzzle.Answers, Does.Contain(puzzle.Riddle.Answer));
            Assert.That(puzzle.RuledOut.Count, Is.EqualTo(4 - left));
            Assert.That(puzzle.RuledOut.Select(r => r.Answer), Has.None.EqualTo(puzzle.Riddle.Answer));
        }

        [Test]
        public void HelpersMakePlatesAndMirrorsFaster([Values(PuzzleKind.Plates, PuzzleKind.Mirrors)] PuzzleKind kind)
        {
            float SecondsFor(HeroClass[] party)
            {
                CombatSim sim = Quiet(kind, 3, party: party);
                WalkTo(sim, sim.Puzzle.Position, 5f);
                float start = sim.Time;
                Solve(sim);
                Assert.That(sim.Puzzle.IsSolved);
                return sim.Time - start;
            }

            HeroClass helper = kind == PuzzleKind.Plates ? HeroClass.Druid : HeroClass.Barbarian;
            Assert.That(SecondsFor(new[] { helper, HeroClass.Rogue, HeroClass.Rogue, HeroClass.Rogue }), Is.LessThan(SecondsFor(Nobody) - 0.7f));
        }

        [Test]
        public void EveryFloorHasAnotherPuzzle()
        {
            CombatSim sim = Quiet(PuzzleKind.Riddle, change: c =>
            {
                c.Map.Puzzles = new MapPlan().Puzzles;
                c.BossSeconds = 1f;
            });
            for (int floor = 1; floor <= 3; floor++)
            {
                Assert.That(sim.Puzzles.Count, Is.EqualTo(floor));
                Assert.That(sim.Puzzle.IsFound, Is.False);
                if (floor == 3) break;
                sim.Config.Boss.Health = 1f;
                for (int i = 0; i < 60 * 120 && !sim.AtGate; i++)
                {
                    if (sim.IsChoosing) sim.Choose(0);
                    sim.Step(sim.IsEscaping ? Bots.Toward(sim, sim.GatePosition) : Vector2.Zero);
                }

                sim.GoDeeper();
            }

            Assert.That(sim.Puzzles.Select(p => p.Kind), Is.Unique);
        }

        [Test, Explicit("Prints what puzzles do to a run: without them, with them for a player who does not care, and for one who solves them.")]
        public void PuzzleReport([Values(0, 1, 2)] int style)
        {
            const int runs = 300;
            var all = Enumerable.Range(1, runs).AsParallel().Select(seed =>
            {
                var config = new SimConfig { EnemyHealthScale = 1.3f, EnemyDamageScale = 1.3f };
                Dungeon.All[seed % 5].ApplyTo(config);
                if (style == 0) config.Map.Puzzles = Array.Empty<PuzzleKind>();
                var sim = new CombatSim(config, seed) { AutoCast = true };
                Func<CombatSim, Vector2> solver = Bots.PuzzleSolver();
                Vector2 move = Vector2.Zero;
                float spent = 0f;
                for (int i = 0; !sim.IsOver && sim.Time < 400f; i++)
                {
                    bool isSolving = style == 2 && !sim.Puzzle.IsOver && sim.Time > 40f && spent < 90f && !sim.IsEscaping && sim.Offer == null;
                    if (sim.Question != null && isSolving) sim.Choose(sim.Question.Answers.ToList().IndexOf(sim.Question.Riddle.Answer));
                    else if (sim.IsChoosing) sim.Choose(0);
                    Bots.DecideAtGate(sim);
                    if (i % 12 == 0) move = Bots.Kite(sim);
                    if (isSolving) spent += CombatSim.StepSeconds;
                    sim.Step(isSolving ? solver(sim) : move);
                }

                return (sim, spent);
            }).ToArray();
            CombatSim[] sims = all.Select(r => r.sim).ToArray();
            string kinds = string.Join(", ", sims.Where(r => r.Puzzle != null).GroupBy(r => r.Puzzle.Kind)
                .Select(g => $"{g.Key} {g.Count(r => r.Puzzle.IsSolved)} solved, {g.Count(r => r.Puzzle.IsBroken)} lost of {g.Count()}, {g.Average(r => r.Puzzle.Mistakes):0.0} mistakes"));
            TestContext.WriteLine($"REPORT style {style}: won {sims.Count(r => r.Outcome == RunOutcome.Won) * 100 / runs}%, level {sims.Average(r => r.Level):0.0}, kills {sims.Average(r => r.Kills):0}, " +
                $"gold {sims.Average(r => r.Gold):0}, chests {sims.Average(r => r.ChestsOpened):0.0}, items {sims.Average(r => r.FoundItems.Count):0.0}, " +
                $"rare or better {sims.Average(r => r.FoundItems.Count(i => i.Quality >= Rarity.Rare)):0.00}, {all.Average(r => r.spent):0} seconds; {kinds}");
        }

        [Test, Explicit("Prints how often a careful bot wins a dungeon with each kind of puzzle, and without any.")]
        public void DungeonReport([Values] DungeonKind dungeon, [Values(-1, 0, 1, 2, 3)] int kind)
        {
            const int runs = 120;
            CombatSim[] all = Enumerable.Range(1, runs).AsParallel().Select(seed => Bots.Play(Bots.Kite, seed, Formation.Diamond, null,
                With(dungeon, kind < 0 ? Array.Empty<PuzzleKind>() : new[] { (PuzzleKind)kind }))).ToArray();
            TestContext.WriteLine($"REPORT {dungeon} {(kind < 0 ? "none" : ((PuzzleKind)kind).ToString()),-8} won {100 * all.Count(r => r.Outcome == RunOutcome.Won) / runs}%, " +
                $"mistakes {all.Average(r => r.Puzzles.Sum(p => p.Mistakes)):0.00}");
        }
    }
}

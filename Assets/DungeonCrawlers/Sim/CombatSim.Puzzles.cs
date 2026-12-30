using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace DungeonCrawlers.Sim
{
    // One room of every map has a puzzle. Solving it brings up a chest, and most mistakes bring monsters.
    public sealed partial class CombatSim
    {
        /// <summary>Within this distance of the middle the formation lines up with the plates.</summary>
        private const float PlatePull = 1.3f;
        private const float StoneRelease = 0.3f;
        private const float MirrorRelease = 0.3f;
        private const float RiddleRelease = 1.5f;

        /// <summary>Separate, so puzzles do not change the map or what lies in it.</summary>
        private readonly SimRandom _puzzleRandom;
        private readonly List<Puzzle> _puzzles = new List<Puzzle>();

        /// <summary>Ids of the riddles the player has met, in this run and before, the latest last.</summary>
        public List<string> RiddlesHeard { get; }

        /// <summary>The puzzles of all floors so far.</summary>
        public IReadOnlyList<Puzzle> Puzzles => _puzzles;

        /// <summary>The one on this floor, or null.</summary>
        public Puzzle Puzzle { get; private set; }
        public int PuzzlesSolved => _puzzles.Count(p => p.IsSolved);

        /// <summary>
        /// The riddle that waits for an answer, or null. Meanwhile the run stands still, and <see cref="Choose"/> takes the
        /// index of one of its answers, or the number of answers to walk away.
        /// </summary>
        public RiddlePuzzle Question { get; private set; }

        private void PlacePuzzle()
        {
            Puzzle = null;
            if (Map?.PuzzleRoom == null) return;
            // The Oath of the Long Road leaves only one formation.
            List<PuzzleKind> kinds = Map.Plan.Puzzles.Where(k => k != PuzzleKind.Plates || !Config.Rules.Contains(RunRule.LongRoad)).ToList();
            if (kinds.Count == 0) return;
            List<PuzzleKind> fresh = kinds.Where(k => !_puzzles.Exists(p => p.Kind == k)).ToList();
            if (fresh.Count > 0) kinds = fresh;
            // Those of the last runs stay away as long as there are two others to choose from.
            foreach (string met in Config.PuzzlesMet.Reverse())
                if (kinds.Count > 2) kinds.RemoveAll(k => k.ToString() == met);
            PuzzleKind kind = kinds[(int)(_puzzleRandom.Next() * kinds.Count)];
            Puzzle = NewPuzzle(kind, Map.PuzzleRoom.Middle) ?? NewPuzzle(PuzzleKind.Riddle, Map.PuzzleRoom.Middle);
            _puzzles.Add(Puzzle);
        }

        private Puzzle NewPuzzle(PuzzleKind kind, Vector2 position)
        {
            switch (kind)
            {
                case PuzzleKind.Plates: return new PlatePuzzle(position, Config, _puzzleRandom);
                case PuzzleKind.Stones: return new StonePuzzle(position, Config, _puzzleRandom);
                case PuzzleKind.Mirrors: return MirrorPuzzle.Lay(Map, Config, _puzzleRandom, MayStand, IsUnderPillar);
                default: return new RiddlePuzzle(position);
            }
        }

        /// <summary>No light gets through there.</summary>
        private bool IsUnderPillar(int cell)
        {
            Vector2 place = Map.CentreOf(cell);
            return _pillars.Exists(p => Vector2.Distance(p.Position, place) < p.Radius + 0.3f);
        }

        /// <summary>Whether a lamp, mirror or crystal may stand in a cell. The party has to get there without a key or a secret.</summary>
        private bool MayStand(int cell)
        {
            const float apart = 2.5f, start = 4f;
            if (Map.Clearance(cell) < 2 || float.IsInfinity(_toParty.DistanceFrom(Map.CentreOf(cell)))) return false;
            Vector2 place = Map.CentreOf(cell);
            // Nobody should have to turn a mirror among sleeping monsters.
            if (_den != null && IsIn(_den.Cells)) return false;
            // Turning a mirror should not open a chest or wake a shrine as well.
            float ring = Config.ChestRadius + Config.MirrorReach + 1f;
            if (_unseenChests.Exists(c => Vector2.Distance(c.Position, place) < ring) || _unseenShrines.Exists(c => Vector2.Distance(c.Position, place) < ring)) return false;
            return place.Length() > start && !_pillars.Exists(p => Vector2.Distance(p.Position, place) < p.Radius + 1.5f) && !IsTaken(place) && !_traps.Exists(t => Vector2.Distance(t.Position, place) < Config.TrapRadius + apart)
                   && !Map.Gates.Any(g => Vector2.Distance(g.Position, place) < apart + 1f);

            bool IsIn(CellRect cells)
            {
                Vector2 corner = Map.MinOf(cells);
                return place.X >= corner.X && place.Y >= corner.Y && place.X <= corner.X + cells.Width && place.Y <= corner.Y + cells.Height;
            }
        }

        private void UpdatePuzzle()
        {
            if (Puzzle == null || Puzzle.IsOver) return;
            if (!Puzzle.IsFound)
            {
                if (!Map.IsExploredAt(Puzzle.Position) && !(Puzzle is MirrorPuzzle far && far.Mirrors.Any(m => Map.IsExploredAt(m.Position)))) return;
                Puzzle.IsFound = true;
                Emit(SimEventType.PuzzleFound, Puzzle.Position, Vector2.Zero, 1f, (int)Puzzle.Kind);
            }

            switch (Puzzle)
            {
                case PlatePuzzle plates: UpdatePlates(plates); break;
                case StonePuzzle stones: UpdateStones(stones); break;
                case MirrorPuzzle mirrors: UpdateMirrors(mirrors); break;
                case RiddlePuzzle riddle: UpdateRiddle(riddle); break;
            }
        }

        /// <summary>True if a standing hero makes this puzzle easier. Says so the first time it matters.</summary>
        private bool HasPuzzleHelp()
        {
            int helper = Array.FindIndex(Heroes, h => !h.IsDown && Puzzle.Helps(Puzzle.Kind, h));
            if (helper < 0) return false;
            if (Puzzle.Helpers.Count == 0 && Puzzle.Helpers.Add(helper))
                Emit(SimEventType.PuzzleHelped, Heroes[helper].Position, Vector2.Zero, 0f, helper);
            return true;
        }

        private void Solve()
        {
            Puzzle.IsSolved = true;
            if (Map?.Design != null && Map.Design.Mirrors > 0) WeakenBoss();
            Emit(SimEventType.PuzzleSolved, Puzzle.Position, Vector2.Zero, 2.5f, (int)Puzzle.Kind);
            _chests.Add(new Chest(Config.PuzzleChest, ClampToRoom(Puzzle.ChestPlace, 1f)));
            Emit(SimEventType.ChestAppeared, _chests[_chests.Count - 1].Position, Vector2.Zero, 1f, _chests.Count - 1);
        }

        private void MakeMistake(int allowed)
        {
            Puzzle.Mistakes++;
            Puzzle.IsBroken = Puzzle.Mistakes >= allowed;
            Emit(SimEventType.PuzzleFailed, Puzzle.Position, Vector2.Zero, 3f, allowed - Puzzle.Mistakes);
            for (int i = 0; i < Config.PuzzleAmbush; i++) AddEnemy(ChooseSpawn().Type, FindSpawnPoint(Config.PuzzleAmbushDistance));
        }

        // Plates

        /// <summary>Which way the party has to face to fit on the plates, or null when it is nowhere near them.</summary>
        private float? FacingOnPlates()
        {
            if (!(Puzzle is PlatePuzzle plates) || plates.IsOver || Vector2.Distance(PartyPosition, plates.Position) > PlatePull) return null;
            const float quarter = MathF.PI * 0.5f;
            return MathF.Round(Facing / quarter) * quarter;
        }

        private void UpdatePlates(PlatePuzzle puzzle)
        {
            int down = 0, standing = 0;
            for (int i = 0; i < puzzle.Plates.Count; i++)
            {
                Vector2 plate = puzzle.Plates[i];
                bool wasDown = puzzle.IsDown[i];
                puzzle.IsDown[i] = Array.Exists(Heroes, h => !h.IsDown && h.LeapTime <= 0f && Vector2.Distance(h.Position, plate) <= Config.PlateReach);
                if (puzzle.IsDown[i]) down++;
                if (puzzle.IsDown[i] && !wasDown) Emit(SimEventType.PlatePressed, plate, Vector2.Zero, Config.PlateReach, i);
            }

            foreach (Hero hero in Heroes)
                if (!hero.IsDown) standing++;
            // Plates can lie so close together that one hero holds two, so the formation counts too. Nobody waits for a fallen hero.
            if (down < standing || Formation != puzzle.Figure)
            {
                puzzle.Progress = 0f;
                return;
            }

            puzzle.Progress += StepSeconds / Config.PlateSeconds * (HasPuzzleHelp() ? Config.PuzzleHelp : 1f);
            if (puzzle.Progress < 1f) return;
            puzzle.Progress = 0f;
            puzzle.Done++;
            Array.Clear(puzzle.IsDown, 0, puzzle.IsDown.Length);
            if (puzzle.Done == puzzle.Figures.Count) Solve();
            else Emit(SimEventType.FigureDone, puzzle.Position, Vector2.Zero, 1.6f, puzzle.Figures.Count - puzzle.Done);
        }

        // Stones

        private void UpdateStones(StonePuzzle puzzle)
        {
            float fromSlab = Vector2.Distance(PartyPosition, puzzle.Position);
            if (fromSlab > Config.PuzzleLeaveDistance) QuietStones(puzzle);

            if (puzzle.StandsOn >= 0 && Vector2.Distance(puzzle.Stones[puzzle.StandsOn], PartyPosition) > Config.StoneReach + StoneRelease)
                puzzle.StandsOn = -1;
            int stone = Array.FindIndex(puzzle.Stones, s => Vector2.Distance(s, PartyPosition) <= Config.StoneReach);
            puzzle.OnSlab = fromSlab <= Config.StoneReach ? puzzle.OnSlab + StepSeconds : 0f;

            puzzle.Wait -= StepSeconds;
            if (puzzle.IsSinging)
            {
                if (puzzle.Wait > 0f) return;
                if (puzzle.Notes < puzzle.Tune.Count)
                {
                    Ring(puzzle, puzzle.Tune[puzzle.Notes++], SimEventType.StoneSang);
                    puzzle.Wait = Config.NoteSeconds;
                    return;
                }

                puzzle.IsSinging = false;
                puzzle.IsListening = true;
                puzzle.Notes = 0;
                puzzle.Lit = -1;
                puzzle.Idle = puzzle.OnSlab = 0f;
                puzzle.StandsOn = stone;
                return;
            }

            if (puzzle.Wait <= 0f) puzzle.Lit = -1;
            // The first time it is enough to walk over the slab. Between two stones the party crosses it, so later they have to wait there.
            if (puzzle.OnSlab > (puzzle.IsListening ? Config.TuneAgainSeconds : 0f))
            {
                QuietStones(puzzle);
                puzzle.IsSinging = true;
                puzzle.Wait = Config.NoteSeconds * 0.5f;
                return;
            }

            if (!puzzle.IsListening) return;
            puzzle.Idle += StepSeconds;
            puzzle.Hint = puzzle.Idle > Config.StoneHintSeconds && HasPuzzleHelp() ? puzzle.Tune[puzzle.Notes] : -1;
            if (stone < 0 || stone == puzzle.StandsOn) return;
            puzzle.StandsOn = stone;
            puzzle.Idle = 0f;
            puzzle.Hint = -1;
            if (stone != puzzle.Tune[puzzle.Notes])
            {
                QuietStones(puzzle);
                MakeMistake(Config.StoneMistakes);
                return;
            }

            Ring(puzzle, stone, SimEventType.StoneStruck);
            puzzle.Wait = Config.NoteSeconds;
            if (++puzzle.Notes == puzzle.Tune.Count) Solve();
        }

        private void Ring(StonePuzzle puzzle, int stone, SimEventType type)
        {
            puzzle.Lit = stone;
            Emit(type, puzzle.Stones[stone], Vector2.Zero, 1f, stone);
        }

        private static void QuietStones(StonePuzzle puzzle)
        {
            puzzle.IsSinging = puzzle.IsListening = false;
            puzzle.Notes = 0;
            puzzle.Lit = puzzle.Hint = -1;
        }

        // Mirrors

        private void UpdateMirrors(MirrorPuzzle puzzle)
        {
            // Mirrors stand in the way through the dungeon, and nobody wants to turn one in passing.
            bool isStanding = Vector2.Distance(PartyPosition, PreviousPartyPosition) < StepSeconds;
            for (int i = 0; i < puzzle.Mirrors.Count; i++)
            {
                Mirror mirror = puzzle.Mirrors[i];
                float distance = Vector2.Distance(mirror.Position, PartyPosition);
                if (distance > Config.MirrorReach + MirrorRelease) mirror.IsResting = false;
                if (distance > Config.MirrorReach || mirror.IsResting)
                {
                    mirror.Progress = 0f;
                    continue;
                }

                if (!isStanding) continue;
                mirror.Progress += StepSeconds / Config.MirrorSeconds * (HasPuzzleHelp() ? Config.PuzzleHelp : 1f);
                if (mirror.Progress < 1f) continue;
                mirror.Progress = 0f;
                mirror.IsResting = true;
                mirror.IsRising = !mirror.IsRising;
                Emit(SimEventType.MirrorTurned, mirror.Position, Vector2.Zero, 1f, i);
                if (puzzle.Shine()) Solve();
            }
        }

        // The riddle

        private void UpdateRiddle(RiddlePuzzle puzzle)
        {
            if (puzzle.Said != null)
            {
                if (puzzle.Said == puzzle.Riddle.Answer) Solve();
                else MakeMistake(1);
                return;
            }

            float distance = Vector2.Distance(puzzle.Position, PartyPosition);
            if (distance > Config.RiddleReach + RiddleRelease) puzzle.IsPutOff = false;
            if (distance > Config.RiddleReach || puzzle.IsPutOff || IsChoosing) return;
            if (puzzle.Riddle == null) puzzle.Ask(Riddle.Choose(this, RiddlesHeard, _puzzleRandom), _puzzleRandom);
            for (int i = 0; i < PartySize && puzzle.RuledOut.Count < Config.MostRuledOut; i++)
                if (Puzzle.Helps(puzzle.Kind, Heroes[i]) && IsFirstOfClass(i) && puzzle.Helpers.Add(i)) puzzle.RuleOut(i, _puzzleRandom);
            Question = puzzle;
            Emit(SimEventType.RiddleAsked, puzzle.Position, Vector2.Zero, 1f, 0);
        }

        private void AnswerRiddle(int index)
        {
            // The face answers in the next step, because what happens between two steps is not shown.
            if (index < Question.Answers.Count) Question.Said = Question.Answers[index];
            Question.IsPutOff = true;
            Question = null;
        }
    }
}

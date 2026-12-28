using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace DungeonCrawlers.Sim
{
    /// <summary>Asks for wits instead of weapons. One room of every map has one, and nobody has to solve it.</summary>
    public enum PuzzleKind
    {
        /// <summary>Plates in the floor that fit one formation after the other.</summary>
        Plates,

        /// <summary>Stones that sing a tune, which the party has to walk.</summary>
        Stones,

        /// <summary>Mirrors that have to be turned until light falls on a crystal.</summary>
        Mirrors,

        /// <summary>A stone face that asks a riddle and hears one answer.</summary>
        Riddle
    }

    public abstract class Puzzle
    {
        public readonly PuzzleKind Kind;

        /// <summary>Its middle, which is also the middle of a stretch of open floor.</summary>
        public readonly Vector2 Position;

        /// <summary>The party has seen it.</summary>
        public bool IsFound { get; internal set; }
        public bool IsSolved { get; internal set; }

        /// <summary>One mistake too many. It cannot be solved any more.</summary>
        public bool IsBroken { get; internal set; }
        public bool IsOver => IsSolved || IsBroken;
        public int Mistakes { get; internal set; }

        /// <summary>Heroes whose help has been announced.</summary>
        internal readonly HashSet<int> Helpers = new HashSet<int>();

        protected Puzzle(PuzzleKind kind, Vector2 position)
        {
            Kind = kind;
            Position = position;
        }

        /// <summary>Whether heroes of a class make it easier. Everybody can solve it without them.</summary>
        public static bool Helps(PuzzleKind kind, Hero hero)
        {
            switch (kind)
            {
                case PuzzleKind.Plates: return hero.Class == HeroClass.Cleric || hero.Class == HeroClass.Druid || hero.Class == HeroClass.Shaman;
                case PuzzleKind.Stones: return hero.Stats.Scouting > 0;
                case PuzzleKind.Mirrors: return hero.Class == HeroClass.Paladin || hero.Class == HeroClass.Fighter || hero.Class == HeroClass.Barbarian;
                default: return hero.Class == HeroClass.Wizard || hero.Class == HeroClass.Warlock || hero.Class == HeroClass.Bard;
            }
        }

        protected static int Pick(SimRandom random, int count) => (int)(random.Next() * count);
    }

    /// <summary>Three figures of four plates. The party has to stand on all four of each at once.</summary>
    public sealed class PlatePuzzle : Puzzle
    {
        /// <summary>In the order they come up.</summary>
        public readonly IReadOnlyList<Formation> Figures;
        private readonly Vector2[][] _plates;

        /// <summary>How many figures are done.</summary>
        public int Done { get; internal set; }

        /// <summary>The plates of the figure that is up now, or of the last one.</summary>
        public IReadOnlyList<Vector2> Plates => _plates[Math.Min(Done, _plates.Length - 1)];
        public Formation Figure => Figures[Math.Min(Done, Figures.Count - 1)];

        /// <summary>Which of the four are held down.</summary>
        public readonly bool[] IsDown = new bool[CombatSim.PartySize];

        /// <summary>From 0 to 1, when the party has stood still for long enough.</summary>
        public float Progress { get; internal set; }

        internal PlatePuzzle(Vector2 position, SimConfig config, SimRandom random) : base(PuzzleKind.Plates, position)
        {
            var left = new List<Formation> { Formation.Diamond, Formation.Square, Formation.Snake };
            var figures = new Formation[left.Count];
            _plates = new Vector2[figures.Length][];
            for (int i = 0; i < figures.Length; i++)
            {
                int pick = Pick(random, left.Count);
                figures[i] = left[pick];
                left.RemoveAt(pick);
                Vector2[] places = figures[i] == Formation.Diamond ? config.DiamondSlots : figures[i] == Formation.Square ? config.SquareSlots
                    : Path(config.SnakeSpacing, random);
                _plates[i] = places.Select(p => position + p).ToArray();
            }

            Figures = figures;
        }

        /// <summary>A path that single file fits on: straight, or around a corner.</summary>
        private static Vector2[] Path(float spacing, SimRandom random)
        {
            float half = spacing * 0.5f, mirror = random.Next() < 0.5f ? -1f : 1f, flip = random.Next() < 0.5f ? -1f : 1f;
            Vector2[] path = random.Next() < 0.5f
                ? new[] { new Vector2(-3f, 0f), new Vector2(-1f, 0f), new Vector2(1f, 0f), new Vector2(3f, 0f) }
                : new[] { new Vector2(-2f, -1f), new Vector2(0f, -1f), new Vector2(2f, -1f), new Vector2(2f, 1f) };
            return path.Select(p => p * new Vector2(mirror, flip) * half).ToArray();
        }
    }

    /// <summary>Five stones in a ring around a slab. Whoever steps on the slab hears the tune.</summary>
    public sealed class StonePuzzle : Puzzle
    {
        public const int StoneCount = 5;

        /// <summary>The first is at the top, the others follow clockwise.</summary>
        public readonly Vector2[] Stones = new Vector2[StoneCount];

        /// <summary>The stones in the order to walk them. Never the same one twice in a row.</summary>
        public readonly IReadOnlyList<int> Tune;

        /// <summary>The tune is playing.</summary>
        public bool IsSinging { get; internal set; }

        /// <summary>The party has heard the tune and can walk it.</summary>
        public bool IsListening { get; internal set; }

        /// <summary>How many notes have been played or walked.</summary>
        public int Notes { get; internal set; }

        /// <summary>The stone that is glowing, or -1.</summary>
        public int Lit { get; internal set; } = -1;

        /// <summary>The stone a scout points out, or -1.</summary>
        public int Hint { get; internal set; } = -1;

        /// <summary>Seconds until the next note, or the glow has to end.</summary>
        internal float Wait;

        /// <summary>Seconds since the last right step.</summary>
        internal float Idle;

        /// <summary>Seconds on the slab.</summary>
        internal float OnSlab;

        /// <summary>The stone the party stands on, or -1. It counts again only after they have left it.</summary>
        internal int StandsOn = -1;

        internal StonePuzzle(Vector2 position, SimConfig config, SimRandom random) : base(PuzzleKind.Stones, position)
        {
            for (int i = 0; i < StoneCount; i++)
            {
                float angle = MathF.PI * (0.5f - 2f * i / StoneCount);
                Stones[i] = position + new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * config.StoneRing;
            }

            var tune = new int[config.Depth >= config.LongTuneDepth ? config.LongTune : config.ShortTune];
            for (int i = 0; i < tune.Length; i++)
                tune[i] = i == 0 ? Pick(random, StoneCount) : (tune[i - 1] + 1 + Pick(random, StoneCount - 1)) % StoneCount;
            Tune = tune;
        }
    }

    public sealed class Mirror
    {
        public readonly Vector2 Position;

        /// <summary>It leans like a slash. Otherwise it leans like a backslash. Light is thrown back from both sides.</summary>
        public bool IsRising { get; internal set; }

        /// <summary>From 0 to 1, when it turns.</summary>
        public float Progress { get; internal set; }

        /// <summary>It has just been turned, and turns again only after the party has stepped back.</summary>
        internal bool IsResting;

        internal Mirror(Vector2 position) => Position = position;
    }

    /// <summary>A lamp, four mirrors that can be turned, and a crystal that wants the light.</summary>
    public sealed class MirrorPuzzle : Puzzle
    {
        public const int MirrorCount = 4;
        private const int Columns = 4;
        private const int Rows = 3;

        /// <summary>So few turns that luck would do are not worth a puzzle.</summary>
        private const int FewestTurns = 2;

        /// <summary>How far apart the things stand.</summary>
        private static readonly Vector2 Spacing = new Vector2(2.4f, 2.1f);

        public Vector2 Lamp { get; }
        public Vector2 Crystal { get; }
        public IReadOnlyList<Mirror> Mirrors { get; }

        /// <summary>Where the light goes: from the lamp to each mirror it meets, and to where it ends.</summary>
        public IReadOnlyList<Vector2> Light => _light;
        private readonly List<Vector2> _light = new List<Vector2>();

        // Places are numbered along the rows, from the lower left corner.
        private readonly int _lamp;
        private readonly int _crystal;
        private readonly int[] _mirrors;
        private readonly (int X, int Y) _aim;

        /// <summary>Which way the light flies when it hits nothing more.</summary>
        internal Vector2 Heading { get; private set; }

        internal MirrorPuzzle(Vector2 position, SimRandom random) : base(PuzzleKind.Mirrors, position)
        {
            // Most ways to place the things make no puzzle, and about one in fifteen makes a good one.
            int start;
            do
            {
                int[] places = Enumerable.Range(0, Columns * Rows).ToArray();
                for (int i = 0; i < MirrorCount + 2; i++)
                {
                    int other = i + Pick(random, places.Length - i);
                    (places[i], places[other]) = (places[other], places[i]);
                }

                _lamp = places[0];
                _crystal = places[1];
                _mirrors = places.Skip(2).Take(MirrorCount).ToArray();
                _aim = random.Next() < 0.5f ? (_lamp % Columns < Columns / 2 ? 1 : -1, 0) : (0, _lamp / Columns < Rows / 2 ? 1 : -1);
                start = Pick(random, 1 << MirrorCount);
            } while (!IsGood(start));

            Lamp = PlaceOf(_lamp);
            Crystal = PlaceOf(_crystal);
            Mirrors = _mirrors.Select((place, i) => new Mirror(PlaceOf(place)) { IsRising = (start >> i & 1) != 0 }).ToArray();
        }

        private Vector2 PlaceOf(int place) =>
            Position + new Vector2(place % Columns - (Columns - 1) * 0.5f, place / Columns - (Rows - 1) * 0.5f) * Spacing;

        /// <summary>It can be solved, but not without some thought: enough mirrors matter, and enough stand wrong.</summary>
        private bool IsGood(int start)
        {
            int solutions = 0;
            for (int turned = 0; turned < 1 << MirrorCount; turned++)
            {
                if (!Follow(turned, null)) continue;
                solutions++;
                int wrong = 0;
                for (int i = 0; i < MirrorCount; i++) wrong += (turned ^ start) >> i & 1;
                if (wrong < FewestTurns) return false;
            }

            // Each mirror that does not matter doubles the number.
            return solutions == 1 || solutions == 2;
        }

        /// <summary>Lets the light run through the mirrors as they stand.</summary>
        /// <returns>True if it falls on the crystal.</returns>
        internal bool Shine()
        {
            int turned = 0;
            for (int i = 0; i < MirrorCount; i++)
                if (Mirrors[i].IsRising) turned |= 1 << i;
            _light.Clear();
            _light.Add(Lamp);
            return Follow(turned, _light);
        }

        internal void EndLight(Vector2 at) => _light.Add(at);

        private bool Follow(int turned, List<Vector2> path)
        {
            int x = _lamp % Columns, y = _lamp / Columns;
            (int dx, int dy) = _aim;
            // Light never runs in circles here, because it would have to come out of the lamp again.
            while (true)
            {
                x += dx;
                y += dy;
                Heading = new Vector2(dx, dy);
                if (x < 0 || y < 0 || x >= Columns || y >= Rows) return false;
                int place = y * Columns + x;
                if (place == _lamp) return false;
                int mirror = Array.IndexOf(_mirrors, place);
                if (mirror < 0 && place != _crystal) continue;
                path?.Add(PlaceOf(place));
                if (place == _crystal) return true;
                (dx, dy) = (turned >> mirror & 1) != 0 ? (dy, dx) : (-dy, -dx);
            }
        }
    }

    public sealed class RiddlePuzzle : Puzzle
    {
        public readonly Riddle Riddle;

        /// <summary>What there is to choose from, without what the party knows to be wrong.</summary>
        public IReadOnlyList<string> Answers => _answers;
        private readonly List<string> _answers;

        /// <summary>Who knew better, and which answer they ruled out.</summary>
        public IReadOnlyList<(int Hero, string Answer)> RuledOut => _ruledOut;
        private readonly List<(int Hero, string Answer)> _ruledOut = new List<(int Hero, string Answer)>();

        /// <summary>The party has walked away from the question and is still close.</summary>
        internal bool IsPutOff;

        /// <summary>What the party has answered, or null.</summary>
        internal string Said;

        internal RiddlePuzzle(Vector2 position, SimRandom random) : base(PuzzleKind.Riddle, position)
        {
            Riddle = Riddle.All[Pick(random, Riddle.All.Count)];
            _answers = new List<string>(Riddle.Wrong);
            _answers.Insert(Pick(random, _answers.Count + 1), Riddle.Answer);
        }

        internal void RuleOut(int hero, SimRandom random)
        {
            var wrong = _answers.Where(a => a != Riddle.Answer).ToList();
            string answer = wrong[Pick(random, wrong.Count)];
            _answers.Remove(answer);
            _ruledOut.Add((hero, answer));
        }
    }
}

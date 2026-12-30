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

        /// <summary>How far a place is from the closest part of it.</summary>
        public virtual float DistanceTo(Vector2 place) => Vector2.Distance(place, Position);

        /// <summary>Where its chest comes up.</summary>
        internal virtual Vector2 ChestPlace => Position;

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

    /// <summary>
    /// A lamp whose light runs through several rooms, mirrors that can be turned, and a crystal far away that wants the light.
    /// Everything stands in the middle of a cell of the map.
    /// </summary>
    public sealed class MirrorPuzzle : Puzzle
    {
        /// <summary>The most tries to find a good way for the light. Most take a fraction of this.</summary>
        private const int Tries = 1500;

        /// <summary>How far the parts lie apart at least, across and up together. More than any one room.</summary>
        private const int LeastSpan = 28;

        /// <summary>Enough good ways to choose the one that leads furthest.</summary>
        private const int GoodWays = 6;

        private static readonly (int X, int Y)[] Ways = { (1, 0), (0, 1), (-1, 0), (0, -1) };

        public Vector2 Lamp => Position;
        public Vector2 Crystal { get; }
        public IReadOnlyList<Mirror> Mirrors { get; }

        /// <summary>Where the light goes: from the lamp to each mirror it meets, and to where it ends.</summary>
        public IReadOnlyList<Vector2> Light => _light;
        private readonly List<Vector2> _light = new List<Vector2>();

        /// <summary>The lamp, or the last mirror that the light reaches. This is where the party has something to do.</summary>
        public Vector2 LastLit => _light[Math.Max(0, _light.Count - 2)];

        /// <summary>The chest comes up beside the crystal, where the party is not standing in its light.</summary>
        internal override Vector2 ChestPlace => Crystal - new Vector2(0f, 1.6f);

        private readonly DungeonMap _map;
        private readonly Func<int, bool> _isSolid;
        private readonly int _lamp;
        private readonly int _crystal;
        private readonly (int X, int Y) _aim;
        private readonly Dictionary<int, Mirror> _mirrorAt = new Dictionary<int, Mirror>();

        private MirrorPuzzle(DungeonMap map, Plan plan, Func<int, bool> isSolid) : base(PuzzleKind.Mirrors, map.CentreOf(plan.Lamp))
        {
            _map = map;
            _isSolid = isSolid;
            _lamp = plan.Lamp;
            _crystal = plan.Crystal;
            _aim = plan.Aim;
            Crystal = map.CentreOf(plan.Crystal);
            var mirrors = new List<Mirror>();
            foreach (int cell in plan.Mirrors)
            {
                var mirror = new Mirror(map.CentreOf(cell));
                mirrors.Add(mirror);
                _mirrorAt.Add(cell, mirror);
            }

            Mirrors = mirrors;
        }

        public override float DistanceTo(Vector2 place)
        {
            float nearest = Math.Min(base.DistanceTo(place), Vector2.Distance(place, Crystal));
            foreach (Mirror mirror in Mirrors) nearest = Math.Min(nearest, Vector2.Distance(place, mirror.Position));
            return nearest;
        }

        // Building

        /// <summary>One way for the light, while it is being laid out.</summary>
        private sealed class Plan
        {
            public int Lamp;
            public int Crystal;
            public (int X, int Y) Aim;
            public readonly List<int> Mirrors = new List<int>();

            /// <summary>Which way the light leaves each mirror when that one is turned wrong.</summary>
            public readonly List<(int X, int Y)> Astray = new List<(int X, int Y)>();

            /// <summary>Every cell the light runs through.</summary>
            public readonly HashSet<int> Lit = new HashSet<int>();
        }

        /// <param name="mayStand">Whether something may stand in a cell: the party can get there, and nothing else is close.</param>
        /// <returns>Null if the map has no room for it.</returns>
        internal static MirrorPuzzle Lay(DungeonMap map, SimConfig config, SimRandom random, Func<int, bool> mayStand, Func<int, bool> isSolid)
        {
            var free = new HashSet<int>();
            var clear = new HashSet<int>();
            var lamps = new List<int>();
            CellRect room = map.PuzzleRoom.Cells;
            for (int i = 0; i < map.Width * map.Height; i++)
            {
                if (map.IsFloor(i) && !isSolid(i)) clear.Add(i);
                if (!mayStand(i)) continue;
                free.Add(i);
                int x = i % map.Width, y = i / map.Width;
                if (x >= room.X && x < room.Right && y >= room.Y && y < room.Top) lamps.Add(i);
            }

            var anywhere = free.ToList();
            for (int mirrors = map.Design?.Mirrors > 0 ? map.Design.Mirrors : config.MirrorsToCrystal; mirrors > 1 && free.Count > 0; mirrors--)
            foreach (List<int> starts in new[] { lamps, anywhere })
            {
                // Best if it begins in the room that is kept free for puzzles.
                if (starts.Count == 0) continue;
                var good = new List<Plan>();
                for (int i = 0; i < Tries && good.Count < GoodWays; i++)
                    if (FindWay(map, config, random, clear, free, starts[Pick(random, starts.Count)], mirrors) is Plan plan) good.Add(plan);

                foreach (Plan plan in good.OrderByDescending(p => Vector2.Distance(map.CentreOf(p.Lamp), map.CentreOf(p.Crystal))))
                {
                    AddDecoys(map, config, random, clear, free, plan);
                    var puzzle = new MirrorPuzzle(map, plan, isSolid);
                    if (puzzle.Muddle(Math.Min(config.FewestMirrorTurns, mirrors), random)) return puzzle;
                }
            }

            return null;
        }

        /// <summary>Turns every mirror one way or the other, until enough of them stand wrong.</summary>
        /// <returns>False if the light finds a short cut however they stand.</returns>
        private bool Muddle(int fewestTurns, SimRandom random)
        {
            for (int i = 0; i < 60; i++)
            {
                foreach (Mirror mirror in Mirrors) mirror.IsRising = random.Next() < 0.5f;
                if (ToTurn().Count < fewestTurns) continue;
                Shine();
                return true;
            }

            return false;
        }

        private static Plan FindWay(DungeonMap map, SimConfig config, SimRandom random, HashSet<int> clear, HashSet<int> free, int lamp, int mirrors)
        {
            var plan = new Plan { Lamp = lamp, Aim = Ways[Pick(random, Ways.Length)] };
            var places = new List<int> { lamp };
            (int X, int Y) way = plan.Aim;
            int from = lamp, length = 0;
            for (int i = 0; i <= mirrors; i++)
            {
                List<int> open = PlacesOn(map, config, clear, free, places, plan.Lit, from, way);
                if (open.Count == 0) return null;
                // Rather further away than close by.
                int next = open[Math.Max(Pick(random, open.Count), Pick(random, open.Count))];
                for (int cell = from; cell != next;)
                {
                    cell += way.X + way.Y * map.Width;
                    plan.Lit.Add(cell);
                    length++;
                }

                if (length > (map.Design?.Mirrors > 0 ? map.Design.LongestLight : config.LongestLight)) return null;
                places.Add(next);
                from = next;
                if (i == mirrors) break;
                plan.Mirrors.Add(next);
                (int X, int Y) left = (way.Y, way.X), right = (-way.Y, -way.X);
                bool isLeft = random.Next() < 0.5f;
                way = isLeft ? left : right;
                plan.Astray.Add(isLeft ? right : left);
            }

            plan.Crystal = from;
            int span = places.Max(p => p % map.Width) - places.Min(p => p % map.Width) + places.Max(p => p / map.Width) - places.Min(p => p / map.Width);
            return length < (map.Design?.Mirrors > 0 ? map.Design.ShortestLight : config.ShortestLight) || span < LeastSpan ? null : plan;
        }

        /// <summary>Places along a straight line, the closest first. They end at a wall, or at something that already stands there.</summary>
        private static List<int> PlacesOn(DungeonMap map, SimConfig config, HashSet<int> clear, HashSet<int> free, List<int> taken, HashSet<int> lit, int from, (int X, int Y) way)
        {
            var found = new List<int>();
            for (int steps = 1, cell = from + way.X + way.Y * map.Width; clear.Contains(cell) && !taken.Contains(cell); steps++, cell += way.X + way.Y * map.Width)
            {
                if (steps < config.MirrorsApart || !free.Contains(cell) || lit.Contains(cell)) continue;
                Vector2 place = map.CentreOf(cell);
                if (taken.TrueForAll(t => Vector2.Distance(map.CentreOf(t), place) >= config.MirrorsApart)) found.Add(cell);
            }

            return found;
        }

        /// <summary>Mirrors that catch the light when another one is turned wrong, so that it does not always end at a wall.</summary>
        private static void AddDecoys(DungeonMap map, SimConfig config, SimRandom random, HashSet<int> clear, HashSet<int> free, Plan plan)
        {
            var taken = new List<int>(plan.Mirrors) { plan.Lamp, plan.Crystal };
            int left = config.FalseMirrors;
            int first = Pick(random, plan.Astray.Count);
            for (int i = 0; i < plan.Astray.Count && left > 0; i++)
            {
                int from = (first + i) % plan.Astray.Count;
                List<int> open = PlacesOn(map, config, clear, free, taken, plan.Lit, plan.Mirrors[from], plan.Astray[from]);
                if (open.Count == 0) continue;
                int place = open[Pick(random, open.Count)];
                taken.Add(place);
                plan.Mirrors.Add(place);
                left--;
            }
        }

        // Light

        /// <summary>Lets the light run through the mirrors as they stand.</summary>
        /// <returns>True if it falls on the crystal.</returns>
        internal bool Shine()
        {
            _light.Clear();
            _light.Add(Lamp);
            (int X, int Y) way = _aim;
            int cell = _lamp;
            // Light never runs in circles, because it would have to come out of the lamp again.
            while (true)
            {
                int next = cell + way.X + way.Y * _map.Width;
                if (!LetsLightThrough(next) || next == _lamp)
                {
                    // Up to the wall, half a cell further.
                    _light.Add(_map.CentreOf(cell) + new Vector2(way.X, way.Y) * 0.499f);
                    return false;
                }

                cell = next;
                if (cell == _crystal)
                {
                    _light.Add(Crystal);
                    return true;
                }

                if (!_mirrorAt.TryGetValue(cell, out Mirror mirror)) continue;
                _light.Add(mirror.Position);
                way = Reflect(way, mirror.IsRising);
            }
        }

        private bool LetsLightThrough(int cell) => _map.IsFloor(cell) && !_isSolid(cell);

        private static (int X, int Y) Reflect((int X, int Y) way, bool isRising) => isRising ? (way.Y, way.X) : (-way.Y, -way.X);

        /// <summary>The fewest mirrors that have to be turned, in the order the light reaches them.</summary>
        internal List<Mirror> ToTurn()
        {
            List<Mirror> best = null;
            Follow(_lamp, _aim, new Dictionary<Mirror, bool>(), new List<Mirror>());
            return best;

            void Follow(int cell, (int X, int Y) way, Dictionary<Mirror, bool> met, List<Mirror> turned)
            {
                if (best != null && turned.Count >= best.Count) return;
                while (true)
                {
                    cell += way.X + way.Y * _map.Width;
                    if (!LetsLightThrough(cell) || cell == _lamp) return;
                    if (cell == _crystal)
                    {
                        best = new List<Mirror>(turned);
                        return;
                    }

                    if (!_mirrorAt.TryGetValue(cell, out Mirror mirror)) continue;
                    if (met.TryGetValue(mirror, out bool isRising))
                    {
                        way = Reflect(way, isRising);
                        continue;
                    }

                    foreach (bool turn in new[] { false, true })
                    {
                        met[mirror] = mirror.IsRising != turn;
                        if (turn) turned.Add(mirror);
                        Follow(cell, Reflect(way, met[mirror]), met, turned);
                        if (turn) turned.RemoveAt(turned.Count - 1);
                        met.Remove(mirror);
                    }

                    return;
                }
            }
        }
    }

    public sealed class RiddlePuzzle : Puzzle
    {
        /// <summary>Chosen when the party first hears it. Null before that.</summary>
        public Riddle Riddle { get; private set; }

        /// <summary>What there is to choose from, without what the party knows to be wrong.</summary>
        public IReadOnlyList<string> Answers => _answers;
        private readonly List<string> _answers = new List<string>();

        /// <summary>Who knew better, and which answer they ruled out.</summary>
        public IReadOnlyList<(int Hero, string Answer)> RuledOut => _ruledOut;
        private readonly List<(int Hero, string Answer)> _ruledOut = new List<(int Hero, string Answer)>();

        /// <summary>The party has walked away from the question and is still close.</summary>
        internal bool IsPutOff;

        /// <summary>What the party has answered, or null.</summary>
        internal string Said;

        /// <summary>A stone face stays where it is, so its chest comes up in front of it.</summary>
        internal override Vector2 ChestPlace => Position - new Vector2(0f, 2f);

        internal RiddlePuzzle(Vector2 position) : base(PuzzleKind.Riddle, position)
        {
        }

        internal void Ask(Riddle riddle, SimRandom random)
        {
            Riddle = riddle;
            _answers.AddRange(riddle.Wrong);
            _answers.Insert(Pick(random, _answers.Count + 1), riddle.Answer);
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

using System;
using System.Linq;

namespace DungeonCrawlers.Sim
{
    /// <summary>A whole floor drawn by hand, for the depths that end a stage. What lies in its rooms still changes from run to run.</summary>
    public sealed partial class DesignedMap
    {
        /// <summary>A block of cells, counted from the upper left corner of the drawing.</summary>
        internal readonly struct Room
        {
            public readonly RoomKind Kind;
            public readonly CellRect Cells;
            public readonly bool IsStart;
            public readonly bool HasPuzzle;

            public Room(RoomKind kind, int left, int top, int width, int height, bool isStart = false, bool hasPuzzle = false)
            {
                Kind = kind;
                Cells = new CellRect(left, top, width, height);
                IsStart = isStart;
                HasPuzzle = hasPuzzle;
            }
        }

        /// <summary>Something to stand beside until it is done.</summary>
        internal readonly struct Spot
        {
            public readonly DeviceKind Kind;
            public readonly int Left;
            public readonly int Top;

            /// <summary>The number of the hall or path that it moves, from 0.</summary>
            public readonly int Target;

            public Spot(DeviceKind kind, int left, int top, int target = 0)
            {
                Kind = kind;
                Left = left;
                Top = top;
                Target = target;
            }
        }

        /// <summary>A hall that fire sweeps through from one end to the other.</summary>
        internal readonly struct Fire
        {
            public readonly CellRect Cells;
            public readonly bool IsSideways;

            /// <summary>It runs to the left, or down.</summary>
            public readonly bool IsReversed;

            public Fire(int left, int top, int width, int height, bool isSideways, bool isReversed)
            {
                Cells = new CellRect(left, top, width, height);
                IsSideways = isSideways;
                IsReversed = isReversed;
            }
        }

        public readonly DungeonKind Dungeon;

        /// <summary>The first depth it is for. It also stands in for deeper ones that have no drawing of their own.</summary>
        public readonly int Depth;
        public readonly string Name;

        /// <summary>What is special here, short enough for a banner.</summary>
        public readonly string Hint;

        /// <summary>The great hall comes first.</summary>
        internal Room[] Rooms { get; private set; }
        internal Fire[] Fires { get; private set; } = Array.Empty<Fire>();
        internal Spot[] Spots { get; private set; } = Array.Empty<Spot>();

        /// <summary>Two gates that belong together follow each other. Counted from the upper left corner.</summary>
        internal (int Left, int Top)[] Portals { get; private set; } = Array.Empty<(int, int)>();
        internal string[] Rows { get; private set; }

        /// <summary>What runs through the halls in <see cref="Fires"/>.</summary>
        public SweepKind Sweep { get; private set; }

        /// <summary>Nothing runs through a hall until somebody pulls its lever.</summary>
        public bool HasLevers => Spots.Any(s => s.Kind == DeviceKind.Lever);

        /// <summary>What happens to the numbered paths.</summary>
        public WaterKind Water { get; private set; }

        /// <summary>Moving floor is a river here, and a belt elsewhere.</summary>
        public bool IsRiver { get; private set; }

        /// <summary>There is no light but the torch, from the first moment to the last.</summary>
        public bool IsDark { get; private set; }

        /// <summary>A great lamp turns in the middle of the hall.</summary>
        public bool HasBeam { get; private set; }

        /// <summary>Multiplies what enemies do, so that this floor is as hard as others. Water, for one, makes them easy to shoot.</summary>
        public float Danger { get; private set; } = 1f;

        /// <summary>How long the way of the light is if one puzzle takes up the whole map. 0 for an ordinary puzzle.</summary>
        public int Mirrors { get; private set; }
        public int ShortestLight { get; private set; }
        public int LongestLight { get; private set; }

        private DesignedMap(DungeonKind dungeon, int depth, string name, string hint)
        {
            Dungeon = dungeon;
            Depth = depth;
            Name = name;
            Hint = hint;
        }

        public int Width => Rows[0].Length;
        public int Height => Rows.Length;

        /// <summary>Counted from the lower left corner, like the cells of a map.</summary>
        internal char LetterAt(int x, int y) => Rows[Height - 1 - y][x];
        internal CellRect Turned(CellRect cells) => new CellRect(cells.X, Height - cells.Y - cells.Height, cells.Width, cells.Height);

        /// <returns>Null for a depth in the middle of a stage, where maps are random.</returns>
        public static DesignedMap For(DungeonKind dungeon, int depth) =>
            depth % Stage != 0 ? null : All.Where(m => m.Dungeon == dungeon && m.Depth <= depth).OrderByDescending(m => m.Depth).FirstOrDefault();

        /// <summary>Depths from one designed map to the next.</summary>
        public const int Stage = 5;
    }

    /// <summary>What runs through a hall from one end to the other.</summary>
    public enum SweepKind
    {
        Fire,

        /// <summary>Hurts enemies more than fire does.</summary>
        Boulder,

        /// <summary>Carries everyone along, and hurts only enemies.</summary>
        Wave,

        /// <summary>Only when somebody pulls a lever.</summary>
        Cannon
    }

    public enum WaterKind
    {
        /// <summary>Takes one path after the other, for good.</summary>
        Rises,

        /// <summary>Takes two paths in turn, and gives them back.</summary>
        Tide,

        /// <summary>Covers all paths until somebody opens their sluices.</summary>
        Dammed
    }

    public enum DeviceKind
    {
        /// <summary>Breaking it weakens the boss and wakes the dead.</summary>
        Seal,

        /// <summary>Hatches after a while, or when the boss comes, unless the party breaks it first.</summary>
        Clutch,

        /// <summary>Holds all enemies around it for a moment, and then has to rest.</summary>
        Crystal,

        /// <summary>Fires a cannon, and then has to rest.</summary>
        Lever,

        /// <summary>Drains a path, and shows what the water hid.</summary>
        Sluice,

        /// <summary>Feeds the torch, and then has to rest.</summary>
        Brazier
    }

    public sealed class Device : Locked
    {
        public readonly DeviceKind Kind;
        public readonly int Target;

        /// <summary>Seconds until it can be used again, or until a clutch hatches.</summary>
        public float Wait { get; internal set; }

        /// <summary>Nobody came in time.</summary>
        public bool HasHatched { get; internal set; }

        internal Device(DeviceKind kind, System.Numerics.Vector2 position, int target, float seconds) : base(position, seconds)
        {
            Kind = kind;
            Target = target;
        }
    }

    /// <summary>A stone coffin in a niche. It holds a gift, and those who guard it.</summary>
    public sealed class Tomb : Locked
    {
        public Tomb(System.Numerics.Vector2 position, float lockSeconds) : base(position, lockSeconds)
        {
        }
    }

    /// <summary>Closes a short cut until the party cuts it. Everyone sees and shoots through.</summary>
    public sealed class WebWall
    {
        public readonly CellRect Cells;
        public readonly System.Numerics.Vector2 Position;
        public bool IsCut { get; internal set; }

        /// <summary>From 0 to 1, when it falls.</summary>
        public float Progress { get; internal set; }

        internal WebWall(CellRect cells, System.Numerics.Vector2 position)
        {
            Cells = cells;
            Position = position;
        }
    }

    /// <summary>A hall with a bellows at one end. Fire runs through it again and again.</summary>
    public sealed class FireHall
    {
        public readonly CellRect Cells;
        public readonly System.Numerics.Vector2 Min;
        public readonly System.Numerics.Vector2 Max;
        public readonly bool IsSideways;
        public readonly bool IsReversed;

        /// <summary>From 1 down to 0 while the bellows fill, and 0 the rest of the time.</summary>
        public float Warning { get; internal set; }

        /// <summary>How far the fire has come, in units from the bellows. Negative when there is none.</summary>
        public float Front { get; internal set; } = -1f;

        /// <summary>When it runs next, if somebody has pulled its lever.</summary>
        internal float FiresAt = float.PositiveInfinity;

        internal readonly System.Collections.Generic.HashSet<int> Burnt = new System.Collections.Generic.HashSet<int>();

        internal FireHall(CellRect cells, System.Numerics.Vector2 min, bool isSideways, bool isReversed)
        {
            Cells = cells;
            Min = min;
            Max = min + new System.Numerics.Vector2(cells.Width, cells.Height);
            IsSideways = isSideways;
            IsReversed = isReversed;
        }

        public float Length => IsSideways ? Cells.Width : Cells.Height;

        /// <summary>How far a place is from the bellows, along the hall.</summary>
        public float Along(System.Numerics.Vector2 place)
        {
            float from = IsSideways ? place.X - Min.X : place.Y - Min.Y;
            return IsReversed ? Length - from : from;
        }

        /// <summary>Not in one of the niches beside it.</summary>
        public bool Contains(System.Numerics.Vector2 place, float margin = 0f) =>
            place.X >= Min.X - margin && place.Y >= Min.Y - margin && place.X <= Max.X + margin && place.Y <= Max.Y + margin;
    }

    /// <summary>A path that sinks when the water rises.</summary>
    public sealed class Causeway
    {
        /// <summary>Indexes of its cells on the map.</summary>
        internal readonly System.Collections.Generic.List<int> Cells = new System.Collections.Generic.List<int>();
        public System.Numerics.Vector2 Middle { get; internal set; }

        public bool Covers(DungeonMap map, int x, int y) => Cells.Contains(y * map.Width + x);

        /// <summary>The water already covers the stones, and will close the path soon.</summary>
        public bool IsSinking { get; internal set; }
        public bool IsGone { get; internal set; }
    }
}

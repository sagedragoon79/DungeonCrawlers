namespace DungeonCrawlers.Sim
{
    public enum TrapKind
    {
        /// <summary>Hurt the most.</summary>
        Spikes,

        /// <summary>Hold enemies and slow the party.</summary>
        Webs,

        /// <summary>Hurt again and again for a moment.</summary>
        Flames,

        /// <summary>Slow everyone and hurt for a while.</summary>
        Spores,

        /// <summary>Freeze enemies and slow the party.</summary>
        Frost
    }

    /// <summary>How the rooms around the great hall hang together. Every one of them can also be turned and mirrored.</summary>
    public enum MapStyle
    {
        /// <summary>Rooms and hallways in straight lines.</summary>
        Orderly,

        /// <summary>One long way that turns back on itself.</summary>
        Winding,

        /// <summary>Few rooms, but long ones.</summary>
        LongHalls,

        /// <summary>Rooms of all sizes with many ways between them.</summary>
        Islands,

        /// <summary>The left half is the mirror image of the right half.</summary>
        Mirrored
    }

    /// <summary>What stands inside a side room.</summary>
    public enum RoomShape
    {
        Open,

        /// <summary>Solid rock in the middle, with a way around it.</summary>
        Block,

        /// <summary>The same with broken corners.</summary>
        Island,
        Columns,

        /// <summary>Walls that reach far into the room from one side and then the other.</summary>
        Dividers,

        /// <summary>Short walls on both sides, with niches between them.</summary>
        Niches,

        /// <summary>The corners are missing.</summary>
        Cross
    }

    /// <summary>
    /// What the maps of one dungeon look like: a great hall, chambers around it, and hallways between them. All sizes are in cells of one unit.
    /// </summary>
    public sealed class MapPlan
    {
        /// <summary>Both even, because the party starts in the middle.</summary>
        public int HallWidth = 24;
        public int HallHeight = 14;

        /// <summary>The largest a chamber can be, and how much smaller some are.</summary>
        public int ChamberWidth = 14;
        public int ChamberHeight = 10;
        public int ChamberShrink = 3;

        /// <summary>The shortest a hallway can be. At least 9, so that one with a bend has walls on both sides.</summary>
        public int HallwayLength = 9;
        public int HallwayWidth = 5;

        /// <summary>Chance that a hallway has a bend where it could be straight.</summary>
        public float BendChance = 0.5f;

        /// <summary>How many cells the corners of rooms can lose, which makes a cave of them.</summary>
        public int Roughness;

        public MapStyle Style = MapStyle.Orderly;

        /// <summary>With the great hall and the closed rooms.</summary>
        public int Rooms = 10;

        /// <summary>A map gets one more room for each of these depths, up to a limit.</summary>
        public int DepthsPerRoom = 5;
        public int MostRooms = 14;

        /// <summary>The largest the whole map can be.</summary>
        public int LargestWidth = 104;
        public int LargestHeight = 72;

        /// <summary>How much longer than the shortest a hallway between neighbours can be.</summary>
        public int HallwayStretch = 2;

        /// <summary>Chance that the next room leads on from the last one.</summary>
        public float Winding = 0.2f;

        /// <summary>Share of rooms that are much longer than wide, and of those that are larger all around.</summary>
        public float LongRooms = 0.15f;
        public float LargeRooms = 0.25f;

        /// <summary>Ways around, before some are closed or hidden, and those that have to stay open.</summary>
        public int Loops = 7;
        public int OpenLoops = 3;

        /// <summary>Rooms with one open way at most.</summary>
        public int DeadEnds = 1;

        /// <summary>Hallways with hidden doors, if there are enough to hide.</summary>
        public int HiddenWays = 3;

        /// <summary>The same plan with the hall of a drawing, and its puzzle if it has one of its own.</summary>
        internal MapPlan For(DesignedMap design)
        {
            var plan = (MapPlan)MemberwiseClone();
            plan.HallWidth = design.Rooms[0].Cells.Width;
            plan.HallHeight = design.Rooms[0].Cells.Height;
            if (design.Mirrors > 0 && Puzzles.Length > 0) plan.Puzzles = new[] { PuzzleKind.Mirrors };
            return plan;
        }

        /// <summary>Rooms stand in line with each other.</summary>
        public bool IsOrderly => Style == MapStyle.Orderly || Style == MapStyle.Mirrored;

        /// <summary>One room more or less from run to run.</summary>
        public int RoomsAt(int depth, SimRandom random) =>
            System.Math.Min(MostRooms, Rooms + (depth - 1) / DepthsPerRoom + (int)(random.Next() * 3f) - 1);

        /// <summary>One of these is drawn for each side room.</summary>
        public RoomShape[] Shapes = { RoomShape.Open, RoomShape.Block, RoomShape.Columns, RoomShape.Cross };

        /// <summary>Hallways with an iron gate that falls shut behind the party.</summary>
        public int Gates = 2;

        /// <summary>One side room has a healing spring.</summary>
        public bool HasSpring = true;

        /// <summary>How many monsters sleep around the key.</summary>
        public int Sleepers = 9;

        /// <summary>One of these stands in a room of its own on each floor. None if this is empty.</summary>
        public PuzzleKind[] Puzzles = { PuzzleKind.Plates, PuzzleKind.Stones, PuzzleKind.Mirrors, PuzzleKind.Riddle };

        /// <summary>A few of these stand between the others.</summary>
        public SpecialRoom[] SpecialRooms = System.Array.Empty<SpecialRoom>();

        public int Traps = 4;
        public TrapKind Trap = TrapKind.Spikes;
    }
}

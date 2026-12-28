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
    public enum MapLayout
    {
        /// <summary>A way out on every side of the hall, and small loops around it.</summary>
        Crossroads,

        /// <summary>Two long galleries on opposite sides.</summary>
        Galleries,

        /// <summary>Two ways out that meet far away from the hall. The secret room is right behind its wall.</summary>
        Cloister,

        /// <summary>One loop, and one long way to a distant gallery with a hidden shortcut back.</summary>
        Winding,

        /// <summary>Long halls above and below the great one.</summary>
        LongHalls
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
    /// What the maps of one dungeon look like: a great hall in the middle, chambers all around it, and hallways between
    /// them. All sizes are in cells of one unit.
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

        /// <summary>The shortest a hallway can be. At least 8, so that one with a bend has walls on both sides.</summary>
        public int HallwayLength = 8;
        public int HallwayWidth = 4;

        /// <summary>Chance that a hallway has a bend where it could be straight.</summary>
        public float BendChance = 0.5f;

        /// <summary>How many cells the corners of rooms can lose, which makes a cave of them.</summary>
        public int Roughness;

        /// <summary>One of these is drawn for each floor.</summary>
        public MapLayout[] Layouts = { MapLayout.Crossroads, MapLayout.Galleries, MapLayout.Cloister, MapLayout.Winding, MapLayout.LongHalls };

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

        public int Traps = 4;
        public TrapKind Trap = TrapKind.Spikes;
    }
}

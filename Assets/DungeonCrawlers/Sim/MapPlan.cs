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

        public int Traps = 4;
        public TrapKind Trap = TrapKind.Spikes;
    }
}

namespace DungeonCrawlers.Sim
{
    /// <summary>How the four heroes arrange themselves around the point the player steers.</summary>
    public enum Formation
    {
        /// <summary>One hero on each side, the first hero in front. Turns as a block to face the horde.</summary>
        Diamond,

        /// <summary>Two heroes in front and two behind. Turns as a block to face the horde.</summary>
        Square,

        /// <summary>Single file. Each hero walks the path the leader took.</summary>
        Snake
    }
}

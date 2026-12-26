namespace DungeonCrawlers.Sim
{
    public enum EnemyType
    {
        Skeleton,

        /// <summary>Weak but quick.</summary>
        Bat,

        /// <summary>Keeps its distance and shoots.</summary>
        Archer,

        /// <summary>Splits into two slimelets when it dies.</summary>
        Slime,
        Slimelet,

        /// <summary>Slow, tough and hard to push.</summary>
        Brute,
        Boss
    }
}

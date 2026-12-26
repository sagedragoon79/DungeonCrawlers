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

        /// <summary>Tiny and always in a pack.</summary>
        Spiderling,

        /// <summary>Its webs slow the whole party.</summary>
        Webspinner,

        /// <summary>Throws fire at the spot where a hero stands.</summary>
        Imp,

        /// <summary>Runs up to a hero and blows itself up.</summary>
        Ember,

        /// <summary>Lowers its head, then dashes in a straight line.</summary>
        Boar,

        /// <summary>Leaves a poison pool where it dies.</summary>
        Sporecap,

        /// <summary>Heals the enemies around it.</summary>
        Shaman,

        /// <summary>Its shield stops most of an arrow, but not blades, blasts or pulses.</summary>
        Shieldbearer,

        /// <summary>Drifts straight through pillars.</summary>
        Wraith,

        /// <summary>Raises skeletons from a distance.</summary>
        Necromancer,

        /// <summary>The boss of the dungeon, whichever that is.</summary>
        Boss
    }

    /// <summary>What makes a champion more than an ordinary enemy. They only appear in deeper dungeons.</summary>
    public enum ChampionTrait
    {
        None,
        Giant,
        Swift,

        /// <summary>Explodes a moment after it dies.</summary>
        Volatile
    }

    /// <summary>One attack in a boss's routine.</summary>
    public enum BossMove
    {
        /// <summary>Shots in every direction.</summary>
        Burst,

        /// <summary>A dash along a marked lane.</summary>
        Charge,

        /// <summary>Calls more enemies.</summary>
        Summon,

        /// <summary>A cone of shots at the nearest hero.</summary>
        Fan,

        /// <summary>The floor erupts under every hero.</summary>
        Eruptions,

        /// <summary>Poison pools around the party.</summary>
        Pools,

        /// <summary>A stream of shots that turns like a clock hand.</summary>
        Spiral,

        /// <summary>Vanishes, reappears elsewhere and follows up with a fan.</summary>
        Blink
    }
}

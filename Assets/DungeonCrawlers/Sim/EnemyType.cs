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
        WitchDoctor,

        /// <summary>Its shield stops most of an arrow, but not blades, blasts or pulses.</summary>
        Shieldbearer,

        /// <summary>Drifts straight through pillars.</summary>
        Wraith,

        /// <summary>Raises skeletons from a distance.</summary>
        Necromancer,

        // These wait deeper down. See Dungeon.Deeper.

        /// <summary>Goes into a frenzy once it is badly hurt.</summary>
        Ghoul,

        /// <summary>Stops to wail, which hurts everybody around it. It falls silent when it dies.</summary>
        Banshee,

        /// <summary>Its young jump off when it dies.</summary>
        BroodCarrier,

        /// <summary>Jumps on the spot where a hero stands.</summary>
        Leaper,

        /// <summary>Spits three flames at once.</summary>
        Salamander,

        /// <summary>Falls to pieces when it is beaten. See <see cref="ArmorHeap"/>.</summary>
        HollowArmor,

        /// <summary>Stands up again unless it is smashed in time.</summary>
        ArmorHeap,

        /// <summary>Spits poison that stays on the floor.</summary>
        BileToad,

        /// <summary>Its lights turn after the hero they fly at.</summary>
        Wisp,

        /// <summary>Dives at heroes, then turns to stone for a moment and hardly feels anything.</summary>
        Gargoyle,

        /// <summary>Its song shields the enemies around it, but no Cantor.</summary>
        Cantor,

        /// <summary>Hunts a party that lingers after the boss is dead. Drifts through pillars.</summary>
        Gravewarden,

        /// <summary>Hurts nobody, but runs off with a chest.</summary>
        Goblin,

        /// <summary>Laid by the Broodmother. Hatches into a pack of spiderlings unless it is smashed in time.</summary>
        Egg,

        /// <summary>Raised by the Pale Lich, who hardly feels anything while one of them burns.</summary>
        SoulLantern,

        /// <summary>Looks like a chest until someone has half opened it. Then it lunges at heroes.</summary>
        Mimic,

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

    /// <summary>What happens to a dungeon once its boss is dead.</summary>
    public enum EscapeDanger
    {
        /// <summary>Pieces of the ceiling come down.</summary>
        FallingStones,

        /// <summary>Packs of spiderlings break out of their eggs.</summary>
        Hatching,

        /// <summary>Lines of eruptions run across the floor.</summary>
        Cracks,

        /// <summary>Poison wells up everywhere.</summary>
        Flood,

        /// <summary>Rows of shots cross the room.</summary>
        Volleys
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
        Blink,

        // Bosses only use these in the second part of the fight.

        /// <summary>Rings of bone break through the floor, one further out after the other.</summary>
        Rings,

        /// <summary>Lays eggs around itself.</summary>
        Eggs,

        /// <summary>Fire runs outward in a cross, then along the lines in between. The boss has to cool down afterwards.</summary>
        FireLines,

        /// <summary>Sinks into the ground, hunts the party and bursts out of the floor.</summary>
        Dive,

        /// <summary>Hides behind lanterns that have to be broken.</summary>
        Lanterns,

        /// <summary>Several charges in a row, each aimed anew, which leave fire behind.</summary>
        Gallop,

        /// <summary>Rings of shots with one gap, which moves on from ring to ring.</summary>
        Shriek,

        /// <summary>Breathes fire from one side to the other.</summary>
        Breath,

        /// <summary>Draws the party in and bites whoever is close at the end.</summary>
        Gulp,

        /// <summary>Light falls on every other square, then on those in between.</summary>
        Judgement
    }
}

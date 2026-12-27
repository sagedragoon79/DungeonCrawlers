using System;

namespace DungeonCrawlers.Sim
{
    public enum HeroClass
    {
        Paladin,
        Ranger,
        Wizard,
        Cleric,
        Rogue,
        Druid,
        Warlock,
        Barbarian,
        Fighter,
        Bard,
        Shaman
    }

    /// <summary>How a hero attacks on their own. Prestige classes can change it.</summary>
    public enum AttackStyle
    {
        /// <summary>Hits everything in an arc. Heroes with a throw range use a ranged attack when nobody is close.</summary>
        Sweep,

        /// <summary>Fires projectiles at the nearest enemy.</summary>
        Shoot,

        /// <summary>Hurts enemies and heals heroes all around.</summary>
        Pulse,

        /// <summary>Grows a patch of thorns under the nearest enemy.</summary>
        Thorns,

        /// <summary>Strikes the nearest enemy and jumps to others close to it. A Bard's music works the same way.</summary>
        Lightning
    }

    /// <summary>The ability with a cooldown and a button of its own.</summary>
    public enum Signature
    {
        Taunt,
        Volley,

        /// <summary>Snows on the biggest group in reach for a while, which hurts and slows a little.</summary>
        IceStorm,

        /// <summary>A Cryomancer's. Freezes the biggest group in reach.</summary>
        Blizzard,
        Sanctuary,
        ShadowStrike,
        Entangle,
        SoulDrain,
        Leap,
        Rally,
        Encore,

        /// <summary>A Pyromancer's. Throws everyone around the hero back and sets them on fire.</summary>
        Blastnova,

        /// <summary>An Archmage's. Stops every enemy around the hero completely, and slows bosses.</summary>
        TimeStop,

        /// <summary>A Shapeshifter's Taunt. It hurts enemies and heals the bear.</summary>
        Roar,

        /// <summary>A Knight's Taunt. The rest of the party takes less damage too.</summary>
        ShieldWall,

        /// <summary>A Shaman's. Heals the whole party and hurts enemies around it for as long as it stands.</summary>
        SpiritTotem
    }

    /// <summary>The spell a Wizard casts without being asked when enemies crowd around them.</summary>
    public enum NovaStyle
    {
        None,

        /// <summary>Only damage, all around.</summary>
        Arcane,

        /// <summary>A short cone of fire towards the most enemies. It leaves them burning.</summary>
        Flame,

        /// <summary>Little damage, but it freezes everyone around.</summary>
        Frost
    }

    public enum ShotStyle
    {
        Arrow,
        Firebolt,
        Frostbolt,
        Dagger,
        ShadowBolt,
        Spear,

        /// <summary>Turns towards the nearest enemy as it flies.</summary>
        Missile,
        Fireball
    }

    public enum CompanionType
    {
        Wolf,
        Skeleton
    }

    /// <summary>What an attack leaves on the enemies it hits.</summary>
    [Flags]
    public enum Ailments
    {
        None = 0,

        /// <summary>Loses health over time. Burning enemies that die in a Sanctuary heal the party.</summary>
        Burn = 1,

        /// <summary>Takes more damage from everyone.</summary>
        Mark = 2,

        /// <summary>Walks at reduced speed.</summary>
        Slow = 4,

        /// <summary>Cannot walk but can still attack. The boss is slowed instead.</summary>
        Hold = 8,

        /// <summary>Bursts on death and hurts enemies nearby.</summary>
        Curse = 16,

        /// <summary>Deals less damage.</summary>
        Weaken = 32,

        /// <summary>Walks a little slower.</summary>
        Chill = 64
    }
}

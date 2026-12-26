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
        Bard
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
        FrostNova,
        Sanctuary,
        ShadowStrike,
        Entangle,
        SoulDrain,
        Leap,
        Rally,
        Encore
    }

    public enum ShotStyle
    {
        Arrow,
        Firebolt,
        Frostbolt,
        Dagger,
        ShadowBolt,
        Spear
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
        Curse = 16
    }
}

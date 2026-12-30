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
        SpiritTotem,

        // The rest come with prestige classes.

        /// <summary>Holy fire on the floor around the hero.</summary>
        Consecration,

        /// <summary>A Taunt during which nothing hurts the hero.</summary>
        DivineShield,

        /// <summary>A Taunt that strikes back at everyone who hits the hero.</summary>
        DayOfWrath,

        /// <summary>One enormous hit on the healthiest enemy in reach.</summary>
        KillingShot,
        Assassinate,
        CallOfThePack,
        Starfall,

        /// <summary>Heals everyone and raises the fallen.</summary>
        Miracle,
        HolyWrath,

        /// <summary>A dummy that enemies run after until it blows up.</summary>
        Decoy,
        Tempest,

        /// <summary>Hurts and holds enemies, and heals heroes inside.</summary>
        AncientGrove,

        /// <summary>Skeletons that fight for a while.</summary>
        RaiseTheDead,
        SummonDemon,

        /// <summary>A curse on everyone far around.</summary>
        Doom,

        /// <summary>The hero attacks much faster.</summary>
        Frenzy,

        /// <summary>Pulls a crowd together and holds it. Heals the party too.</summary>
        SirensCall
    }

    /// <summary>
    /// The third ability of a hero. It goes off by itself when its <see cref="AutoMoment"/> comes. What most of
    /// them do is only a matter of numbers and ailments in <see cref="HeroStats"/>.
    /// </summary>
    public enum AutoAbility
    {
        None,

        // Paladin
        LayOnHands,
        HolyFlare,
        Rebuke,

        // Ranger
        Caltrops,
        BearTrap,
        WolfGuard,
        ArcaneBurst,

        // Wizard
        ArcaneNova,

        /// <summary>A short cone of fire towards the most enemies. It leaves them burning.</summary>
        FlameWave,

        /// <summary>Little damage, but it freezes everyone around.</summary>
        FrostNova,

        // Cleric
        Prayer,

        /// <summary>Waits until a hero has almost fallen.</summary>
        GuardianAngel,
        Smite,

        /// <summary>Every hero takes less damage for a moment.</summary>
        Foresight,

        // Rogue
        SmokeBomb,

        /// <summary>A sure critical hit on the healthiest enemy close by.</summary>
        Backstab,
        Shadowstep,
        FlashPowder,

        // Druid
        HealingBloom,
        Regrowth,
        Thunderclap,

        // Warlock
        Dread,
        BoneSpikes,
        Hellfire,
        Hex,

        // Barbarian
        GroundStomp,
        Bloodlust,

        /// <summary>The hero takes half damage for a while.</summary>
        Unstoppable,
        BloodNova,

        // Fighter
        Parry,

        /// <summary>Several swings all around, one after another.</summary>
        BladeStorm,
        SpearSweep,

        /// <summary>The hurt hero takes less damage for a while.</summary>
        HoldTheLine,

        // Bard
        SoothingSong,
        BattleShout,
        Lullaby,

        // Shaman
        ThunderWard,
        SpiritLink,
        LavaBurst,
        StoneSpikes
    }

    /// <summary>What an automatic ability waits for.</summary>
    public enum AutoMoment
    {
        EnemiesClose,
        HeroHurt,
        PartyHurt,
        SelfHurt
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
        Skeleton,

        /// <summary>A chest that a charm has talked into helping.</summary>
        Mimic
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

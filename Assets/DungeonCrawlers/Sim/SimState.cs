using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace DungeonCrawlers.Sim
{
    public enum RunOutcome
    {
        Playing,
        Won,
        Lost
    }

    public sealed class Hero
    {
        public readonly HeroClass Class;

        /// <summary>Null for a hero without one.</summary>
        public readonly PrestigeClass Prestige;

        /// <summary>Null for a hero without one.</summary>
        public readonly Race Race;

        /// <summary>This hero's own numbers, including upgrades.</summary>
        public readonly HeroStats Stats;

        /// <summary>A Druid who fights as a bear.</summary>
        public bool IsBear => Class == HeroClass.Druid && Stats.Attack == AttackStyle.Sweep;

        /// <summary>Strong enough for a cracked wall. Any prestige class of these will do, but only the bear among the Druids.</summary>
        public bool BreaksWalls => Class == HeroClass.Paladin || Class == HeroClass.Fighter || Class == HeroClass.Barbarian || IsBear || Race == Race.Dwarf;

        public readonly Dictionary<Upgrade, int> Upgrades = new Dictionary<Upgrade, int>();

        /// <summary>In this hero's weapon. Often empty.</summary>
        public readonly IReadOnlyList<WeaponRune> Runes;

        /// <summary>Null for a hero who wears none.</summary>
        public readonly Trinket Trinket;
        public readonly int TrinketRank;

        /// <summary>Of the legendary items the hero wears. Often empty.</summary>
        public readonly IReadOnlyList<LegendaryPower> Powers;
        private readonly int[] _powers = new int[Enum.GetValues(typeof(PowerKind)).Length];

        /// <summary>What the hero took on top of <see cref="Prestige"/>, or null.</summary>
        public readonly PrestigeClass SecondPrestige;

        /// <summary>The set for a class or a prestige class that the hero wears all pieces of, or null.</summary>
        public readonly ItemSet Set;

        /// <summary>The same for the neck and both charms.</summary>
        public readonly ItemSet RoleSet;

        /// <summary>What the set of a prestige class counts: kills, blows, songs. And the seconds until it is over or happens again.</summary>
        internal float SetCount;
        internal float SetTime;
        internal float SetWait;

        /// <summary>A Mountain Bear is huge for so many more seconds.</summary>
        public float HugeTime;

        /// <summary>Kills that the next attack of a Tally counts.</summary>
        internal int TallyKills;

        /// <summary>Damage that is taken off before the hero loses any health.</summary>
        public float Barrier;

        /// <summary>Recent kills of a Red Harvest, and the seconds until they are forgotten.</summary>
        public int Harvest;
        internal float HarvestTime;

        /// <summary>Healing that an Overflowing Grace has not turned into fire yet, and the seconds until it does.</summary>
        internal float WastedHealing;
        internal float GraceWait;

        /// <summary>Cursed enemies that have died since a Soulbinder last raised one.</summary>
        internal int SoulsBound;

        /// <summary>Automatic attacks in this run.</summary>
        internal int Attacks;

        /// <summary>The floor on which a Gravecheater was last used.</summary>
        internal int CheatedOnFloor;

        /// <summary>Seconds until a Fallen Star comes down again.</summary>
        internal float StarWait;

        // What the powers of legendary gear remember.
        internal bool IsAnswering;
        internal float TaleTime;
        internal bool EchoIsDue;
        internal float WalkTime;
        internal float ColdFeetWait;
        internal float UnhurtTime;
        internal DamageKind ChameleonKind;
        internal float ChameleonTime;
        internal float NeckWait = 10f;

        /// <summary>Only on a Double Buckle.</summary>
        public readonly Trinket SecondTrinket;
        public readonly int SecondTrinketRank;

        // Charms.
        public DieFace Die;
        internal bool DieIsNew;

        /// <summary>Seconds in which the ghost of a fallen hero still fights.</summary>
        public float GhostTime;
        internal float FrogWait = 6f;
        internal float CopycatWait = 10f;
        internal int PopperKills;

        /// <summary>The time from which a holy weapon can heal again.</summary>
        internal float HolyWait;

        /// <summary>Kept between runs, unlike the level of the run itself.</summary>
        public int Level;

        /// <summary>The hero level at the start of the run.</summary>
        public readonly int StartingLevel;

        /// <summary>Progress towards the next hero level. Fractions add up, so no bonus is lost to rounding.</summary>
        public float Experience;

        public Vector2 Position;
        public Vector2 PreviousPosition;
        public float Health;
        public float Cooldown;
        public bool IsDown;

        /// <summary>0 when nobody is helping, 1 when the hero stands back up.</summary>
        public float ReviveProgress;

        /// <summary>Seconds until the signature ability is ready again.</summary>
        public float SignatureWait;

        /// <summary>The hero uses their signature ability without being told.</summary>
        public bool AutoCast;

        /// <summary>Seconds left of taking less damage, and the hero who gets the credit for it.</summary>
        public float GuardTime;
        public float GuardDamageTaken;
        public Hero GuardedBy;

        /// <summary>Seconds left of attacking much faster.</summary>
        public float FrenzyTime;

        // Swings all around that are still to come after a Dragon Leap or in a Blade Storm.
        public int SpinsLeft;
        public float SpinWait;
        public float SpinRadius;
        public float SpinDamage;
        public bool SpinIsButton;

        /// <summary>Seconds left of a Taunt.</summary>
        public float TauntTime;

        /// <summary>How far the current Taunt reaches.</summary>
        public float TauntRadius;

        /// <summary>Seconds until this hero's automatic ability is ready again.</summary>
        public float AutoWait;

        /// <summary>Seconds left in the air. Nothing can hurt a leaping hero.</summary>
        public float LeapTime;
        public Vector2 LeapFrom;
        public Vector2 LeapTo;

        /// <summary>Seconds left of a Rally, and the index of the hero who called it.</summary>
        public float RallyTime;
        public int RalliedBy;

        /// <summary>True while the ability is ready and this is a good moment for it.</summary>
        public bool SignatureUseful;

        /// <summary>Seconds left of the latest signature ability.</summary>
        public float SignatureTime;

        /// <summary>
        /// What the latest signature ability has achieved: damage blocked by a Taunt, enemies frozen by a
        /// Blizzard or stopped by a Time Stop, health restored by a Sanctuary, seconds saved by an Encore, or damage dealt (by a
        /// Rally, the extra damage).
        /// </summary>
        public float SignatureTotal;

        /// <summary>Health restored by the latest Encore, which also saves time.</summary>
        public float EncoreHealed;

        // Totals for the whole run.
        public float DamageDealt;
        public float HealthRestored;
        public float DamageBlocked;
        public int EnemiesFrozen;
        private readonly float[] _healthLost = new float[Enum.GetValues(typeof(HurtBy)).Length];
        private readonly List<HeroFall> _falls = new List<HeroFall>();

        /// <summary>Every time the hero went down, in order.</summary>
        public IReadOnlyList<HeroFall> Falls => _falls;

        public float HealthLostTo(HurtBy source) => _healthLost[(int)source];

        internal void LoseHealth(float amount, HurtBy source)
        {
            // Not what a blow had left over.
            _healthLost[(int)source] += Math.Clamp(amount, 0f, Math.Max(0f, Health));
            Health -= amount;
        }

        internal void AddFall(HurtBy source, float time) => _falls.Add(new HeroFall(source, time));

        public Hero(HeroSetup setup)
        {
            Class = setup.Class;
            Prestige = setup.Prestige;
            Race = setup.Race;
            AutoCast = setup.AutoCast;
            Runes = setup.Runes.Select(r => new WeaponRune(r.Rune, r.Rank)).ToArray();
            Trinket = setup.Trinket;
            TrinketRank = setup.TrinketRank;
            SecondTrinket = setup.SecondTrinket;
            SecondTrinketRank = setup.SecondTrinketRank;
            Powers = setup.Powers.ToArray();
            foreach (LegendaryPower power in Powers) _powers[(int)power.Kind]++;
            Set = setup.Set;
            RoleSet = setup.RoleSet;
            SecondPrestige = setup.SecondPrestige;
            Level = StartingLevel = setup.Level;
            Experience = setup.Experience;
            Stats = setup.Stats.Clone();
            Health = Stats.MaxHealth;
            foreach (Upgrade upgrade in setup.KnownUpgrades)
            {
                Upgrades.TryGetValue(upgrade, out int level);
                Upgrades[upgrade] = level + 1;
            }
        }

        public bool Has(PowerKind power) => _powers[(int)power] > 0;

        /// <summary>How many items with this power the hero wears. Two is only possible for rings and charms.</summary>
        public int Count(PowerKind power) => _powers[(int)power];

        public bool SignatureReady => !IsDown && SignatureWait <= 0f;
    }

    public enum EnemyAction
    {
        Walk,

        /// <summary>Standing still before a dash or an explosion.</summary>
        WindUp,
        Dash,

        /// <summary>In the air. <see cref="Enemy.DashDirection"/> is its speed.</summary>
        Leap,

        /// <summary>Turned to stone.</summary>
        Stone,

        /// <summary>The Gravewarden's scythe is stuck in the floor for a moment.</summary>
        Spent
    }

    public struct Enemy
    {
        /// <summary>Unique for the whole run, so a view can tell a new enemy from the one it replaced.</summary>
        public int Id;
        public EnemyType Type;
        public ChampionTrait Trait;
        public Vector2 Position;
        public Vector2 PreviousPosition;
        public float Radius;
        public float Health;
        public float MaxHealth;
        public float Speed;
        public float Damage;
        public float AttackCooldown;

        public EnemyAction Action;

        /// <summary>Seconds left of a wind-up or a dash.</summary>
        public float ActionTime;
        public Vector2 DashDirection;

        /// <summary>A Cantor's song shields it until this moment of the run.</summary>
        internal float WardedUntil;

        public float FreezeTime;
        public float BurnTime;

        /// <summary>Index of the hero who set this enemy on fire.</summary>
        public int BurnedBy;
        public float MarkTime;
        public float SlowTime;
        public float ChillTime;

        /// <summary>Like a freeze, but there is no ice to shatter.</summary>
        public float StopTime;

        /// <summary>Seconds left as a harmless frog.</summary>
        public float FrogTime;

        /// <summary>Hits of a hero with a Grudge Stone so far.</summary>
        internal int Grudge;

        /// <summary>Seconds left in the reach of an Earth Totem with Deep Roots.</summary>
        internal float RootedTime;

        // Poison adds up with every drop, and all of it wears off together.
        public int PoisonDrops;
        public float PoisonTime;
        internal int PoisonedBy;
        public float HoldTime;
        public float CurseTime;
        public float WeakenTime;

        /// <summary>Index of the hero whose curse this is.</summary>
        public int CursedBy;

        /// <summary>It died under a curse, which has burst since.</summary>
        internal bool WasCursed;

        /// <summary>A Wraith that was a soul, or an armor that stood up again. It is worth little and leaves nothing behind.</summary>
        public bool IsRisen;

        /// <summary>Sent by a waking dungeon. Drops coins and a boost.</summary>
        public bool CarriesTreasure;

        /// <summary>Stays where it is until the party comes close or something hurts one of the sleepers.</summary>
        public bool IsAsleep;

        /// <summary>The biggest of the sleepers. Drops a boost.</summary>
        public bool IsGuardian;

        /// <summary>Too mighty to be pushed around, healed or frozen for long.</summary>
        public bool IsBoss => Type == EnemyType.Boss || Type == EnemyType.Gravewarden;

        /// <summary>Some classes do extra damage to these.</summary>
        public bool IsBig => IsBoss || Type == EnemyType.Brute || Trait == ChampionTrait.Giant;
    }

    public struct Projectile
    {
        public int Id;
        public int HeroIndex;
        public ShotStyle Style;
        public Vector2 Position;
        public Vector2 PreviousPosition;
        public Vector2 Velocity;
        public float Damage;
        public float Life;
        public int HitsLeft;

        /// <summary>Ids of enemies already hit, so a piercing arrow hurts each one once.</summary>
        public int HitA;
        public int HitB;
    }

    /// <summary>An animal or servant fighting for a hero. Enemies ignore it.</summary>
    public struct Companion
    {
        public CompanionType Type;
        public int HeroIndex;
        public Vector2 Position;
        public Vector2 PreviousPosition;
        public float Cooldown;

        /// <summary>Raised ones crumble when their seconds run out.</summary>
        public bool IsRaised;
        public float Life;

        /// <summary>Raised by a Soulbinder and not by a button.</summary>
        public bool IsBound;
    }

    /// <summary>An arrow or bolt that hurts heroes.</summary>
    public struct EnemyShot
    {
        public Vector2 Position;
        public Vector2 PreviousPosition;
        public Vector2 Velocity;
        public float Damage;
        public float Life;

        /// <summary>Above zero, this is a web that slows the party for so many seconds.</summary>
        public float Slow;

        /// <summary>A boss's shots go through heroes and hit everyone in their way once.</summary>
        public bool Pierces;

        internal HurtBy Source;
        public DamageKind Kind;

        /// <summary>Radians per second it can turn after the nearest hero.</summary>
        public float Turn;

        /// <summary>One bit for each hero it has hit.</summary>
        internal int HeroesHit;
    }

    /// <summary>A round obstacle.</summary>
    public readonly struct Pillar
    {
        public readonly Vector2 Position;
        public readonly float Radius;

        public Pillar(Vector2 position, float radius)
        {
            Position = position;
            Radius = radius;
        }
    }

    public enum HazardType
    {
        /// <summary>Hurts once.</summary>
        Eruption,

        /// <summary>Hurts for as long as heroes stand in it.</summary>
        Pool
    }

    /// <summary>A patch of floor that hurts heroes, always after a warning.</summary>
    public struct Hazard
    {
        public HazardType Type;
        public Vector2 Position;
        public float Radius;
        public float Damage;

        /// <summary>Seconds until it starts to hurt, out of <see cref="WarningSeconds"/>.</summary>
        public float Warning;
        public float WarningSeconds;

        internal HurtBy Source;
        public DamageKind Kind;

        /// <summary>One more than the id of the enemy whose death puts an end to it, or 0.</summary>
        internal int Owner;

        /// <summary>Falls from the sky and hurts enemies too.</summary>
        public bool IsStar;
        public float Life;
        public float NextTick;
    }

    /// <summary>Experience dropped by an enemy.</summary>
    public struct Gem
    {
        public Vector2 Position;
        public Vector2 PreviousPosition;
        public int Value;

        /// <summary>Once a gem starts flying to the party it never lets go.</summary>
        public bool IsPulled;
    }

    public enum ZoneType
    {
        Volley,
        Sanctuary,
        Thorns,
        Entangle,
        SoulDrain,
        SpiritTotem,
        IceStorm,

        /// <summary>What it does comes from the numbers of the hero's button.</summary>
        Field,

        /// <summary>A dummy that enemies run after. It blows up in the end.</summary>
        Decoy
    }

    /// <summary>An area on the floor that keeps working after the ability is cast.</summary>
    public struct Zone
    {
        public ZoneType Type;
        public int HeroIndex;
        public Vector2 Position;
        public float Radius;
        public float Life;
        public float NextTick;

        /// <summary>Below one when a Copycat Shell has made it.</summary>
        internal float Strength;

        /// <summary>A storm that has come out of another one, or has split already.</summary>
        internal bool HasSplit;
    }

    public enum BossAction
    {
        Chase,
        WarnBurst,
        WarnCharge,
        Charge,
        WarnFan,
        Spiral,

        /// <summary>Ran into something or is worn out. Takes extra damage.</summary>
        Dazed,

        /// <summary>Under the floor and on the hunt. Hardly anything hurts it there.</summary>
        Dive,

        /// <summary>About to burst out of the floor where it is.</summary>
        Surface,

        /// <summary>Screams in waves. <see cref="CombatSim.BossAim"/> points to the gap in the next one.</summary>
        Shriek,

        /// <summary>Fire from its mouth goes across the hall.</summary>
        Breathes,

        /// <summary>Draws the party in.</summary>
        Gulp,

        /// <summary>Calls light down, wave after wave.</summary>
        Judges
    }

    public enum SimEventType
    {
        Sweep,

        /// <summary>One attack, however many shots it sends off.</summary>
        HeroShot,
        ThornsGrew,
        Explosion,
        Pulse,

        /// <summary>Direction leads to the enemy that was struck.</summary>
        Lightning,
        CurseBurst,
        CriticalHit,
        EnemyHit,
        EnemyDied,
        HeroHurt,
        HeroDowned,
        HeroRevived,
        Taunt,
        VolleyHit,
        /// <summary>Each time the storm hurts those inside it.</summary>
        IceStorm,
        Blizzard,
        Blastnova,
        TimeStop,

        /// <summary>A button that a prestige class brought. Direction leads to the target if there is only one.</summary>
        PrestigeAbility,

        /// <summary>Each time a lasting button of a prestige class hurts those inside it.</summary>
        FieldHit,

        /// <summary>One more swing all around the hero.</summary>
        Spin,

        /// <summary>Any automatic ability without an event of its own.</summary>
        AutoAbility,

        // These go off by themselves when enemies come close.
        ArcaneNova,
        FrostNova,

        /// <summary>Direction leads through the middle of the flames.</summary>
        FlameWave,
        Shout,
        SpiritTotem,

        /// <summary>Direction leads to the hero who was healed.</summary>
        LightningHeal,
        Sanctuary,
        Shatter,

        /// <summary>Direction leads to the enemy that was struck.</summary>
        ShadowStrike,
        Entangle,
        SoulDrain,
        LeapLanded,
        Rally,
        Encore,

        /// <summary>Direction leads to the hero who was healed.</summary>
        LayOnHands,

        /// <summary>A Druid healed every standing hero.</summary>
        Bloom,
        SignatureEnded,

        /// <summary>For all three, Subject is the index in <see cref="CombatSim.Techniques"/>.</summary>
        TechniqueStarted,

        /// <summary>One beat. With a direction it is a beam that ends there, otherwise a circle.</summary>
        TechniqueHit,
        TechniqueEnded,
        LevelUp,
        HeroLevelUp,
        GemTaken,

        /// <summary>The haul draws clearly more enemies than at the last such event. Subject is the new <see cref="CombatSim.HaulLevel"/>.</summary>
        CrowdGrew,
        BossArrived,
        BossWarnBurst,
        BossWarnCharge,

        /// <summary>Direction points along the middle of the cone.</summary>
        BossWarnFan,

        /// <summary>The floor around the boss or under the heroes is about to break open.</summary>
        BossWarnFloor,

        /// <summary>A charge begins after its warning.</summary>
        BossCharged,

        /// <summary>A burst or a fan of shots flies off.</summary>
        BossShot,
        BossSummoned,

        /// <summary>Direction leads to where the boss reappears.</summary>
        BossBlinked,
        BossEnraged,

        /// <summary>The boss has lost enough health to show what it kept back.</summary>
        BossChanged,

        /// <summary>Radius is the boss's own.</summary>
        BossDazed,
        BossDived,

        /// <summary>Direction points to the gap in the first ring of shots.</summary>
        BossWarnShriek,

        /// <summary>One ring of shots flies off, with a gap in this direction.</summary>
        BossShrieked,

        /// <summary>Radius is how far the pull reaches.</summary>
        BossInhaled,
        BossGulped,
        BossSurfaced,
        EggLaid,
        EggHatched,

        /// <summary>Direction leads to the boss.</summary>
        LanternRaised,

        /// <summary>The last lantern is gone, so the boss can be hurt again.</summary>
        LanternsBroken,

        /// <summary>The boss is dead. Direction leads to the gate.</summary>
        EscapeStarted,
        HoardTaken,
        WardenArrived,

        /// <summary>It raises its scythe. Direction is the middle of the half circle where it will come down.</summary>
        WardenWarned,

        /// <summary>The scythe came down. Direction is the middle of its half circle.</summary>
        WardenCleaved,

        /// <summary>The Gravewarden touched a hero. Subject is the hero.</summary>
        WardenTouched,
        WardenBeaten,

        /// <summary>A boss left rune stones behind. Subject is the <see cref="RuneKind"/> of its own.</summary>
        RuneFound,

        /// <summary>An attack set off a rune. Subject is the <see cref="RuneKind"/>.</summary>
        RuneReleased,

        /// <summary>Subject is the <see cref="DamageKind"/>.</summary>
        Eruption,
        EnemiesHealed,

        /// <summary>A Banshee has wailed.</summary>
        EnemyWailed,

        /// <summary>A heap of armor stood up again.</summary>
        ArmorRose,

        /// <summary>Subject is the index of the chest.</summary>
        ChestAppeared,
        CageAppeared,

        /// <summary>The captive has joined the player's heroes.</summary>
        CageOpened,

        /// <summary>A hero started to help with a chest or a cage.</summary>
        ChestHelped,
        ChestSmashed,

        /// <summary>Subject is the index of the chest.</summary>
        ChestOpened,

        /// <summary>For these four, Subject is the index of the chest.</summary>
        ChestTrapFound,
        ChestTrapDisarmed,

        /// <summary>The lock opened before anyone noticed the trap. An eruption follows.</summary>
        ChestTrapSprung,
        MimicWoke,

        /// <summary>Subject is the <see cref="PickupType"/>.</summary>
        PickupTaken,

        /// <summary>Subject is the <see cref="Rarity"/>.</summary>
        ItemDropped,

        /// <summary>Subject is the index in <see cref="CombatSim.FoundItems"/>.</summary>
        ItemTaken,

        /// <summary>A legendary item did something. Subject is the <see cref="PowerKind"/>.</summary>
        PowerReleased,

        /// <summary>A full set of items did something. Subject is the index of the hero.</summary>
        SetReleased,

        /// <summary>Subject is the index of the shrine.</summary>
        ShrineAppeared,

        /// <summary>A hero started to pray at an altar.</summary>
        ShrineHelped,

        /// <summary>Subject is the index of the shrine.</summary>
        ShrineCharged,

        /// <summary>An omen struck enemies. Subject is the index in <see cref="RunRule.All"/>.</summary>
        RuleStruck,

        /// <summary>A gift of the patron did something. Subject is the <see cref="PatronCardKind"/>.</summary>
        PatronHelped,

        /// <summary>A hero stayed on their feet after a deadly blow.</summary>
        DeathCheated,

        /// <summary>The whole party had fallen and stands again.</summary>
        PhoenixRose,

        /// <summary>Subject is the <see cref="SurpriseKind"/>.</summary>
        SurpriseStarted,

        /// <summary>For these three, Subject is 1 if the goblin has a chest.</summary>
        GoblinGrabbed,
        GoblinCaught,
        GoblinEscaped,

        /// <summary>The party laid a soul to rest. Subject is how many that makes.</summary>
        SoulFreed,
        SoulRose,

        /// <summary>The party came to the cracked wall without anyone who can break it.</summary>
        WallTooSolid,

        /// <summary>A hero started to help with the cracked wall.</summary>
        WallHelped,
        WallSmashed,
        WallBroken,

        /// <summary>The party has been in the vault for too long.</summary>
        VaultFalling,

        /// <summary>For these two, Subject is the hero with the torch.</summary>
        TorchLit,
        TorchPassed,

        /// <summary>Subject is how many champions the dungeon sent.</summary>
        DungeonWoke,

        KeyFound,
        KeyTaken,

        /// <summary>The party has entered a special room for the first time. Subject is the index of the room on the map.</summary>
        RoomFound,

        /// <summary>For these three, Subject is the index of the door on the map.</summary>
        DoorFound,
        SecretFound,
        DoorOpened,

        /// <summary>For these four, Subject is the index of the trap.</summary>
        TrapFound,
        TrapTriggered,
        TrapSprung,
        TrapDisarmed,

        /// <summary>The party stands on a map drawn by hand. Subject is the kind of dungeon.</summary>
        DesignedMapEntered,

        /// <summary>For these two, Subject is the index of the tomb. A boss has called the dead from the second one.</summary>
        TombOpened,
        TombCalled,

        /// <summary>Subject is the index of the web on the map.</summary>
        WebCut,

        /// <summary>For these two, Subject is the index of the hall of fire on the map.</summary>
        FireWarned,
        FireStarted,

        /// <summary>The water covers a path, and then closes it.</summary>
        CausewaySinks,
        CausewayGone,

        /// <summary>The great puzzle of the floor is solved.</summary>
        BossWeakened,

        /// <summary>For these two, Subject is the index of the device. The party has used the first one, and came too late for the second.</summary>
        DeviceUsed,
        ClutchHatched,

        /// <summary>The water gives a path back.</summary>
        CausewayRose,

        /// <summary>The party has stepped through a portal and stands here now.</summary>
        PortalTaken,

        /// <summary>For these three, Subject is the index of the gate on the map.</summary>
        GateFell,
        GateRose,
        GateBroken,

        SpringFound,
        SpringUsed,

        /// <summary>The party sees monsters asleep around the key.</summary>
        SleepersFound,
        SleepersWoke,

        /// <summary>For these two, Subject is the kind of the puzzle.</summary>
        PuzzleFound,
        PuzzleSolved,

        /// <summary>Subject is the hero who makes the puzzle easier.</summary>
        PuzzleHelped,

        /// <summary>A mistake. Subject is how many more the puzzle forgives, and at 0 it is lost.</summary>
        PuzzleFailed,
        PlatePressed,

        /// <summary>Subject is how many figures are left.</summary>
        FigureDone,

        /// <summary>For these two, Subject is the stone. The first is part of the tune, the second is the party's step.</summary>
        StoneSang,
        StoneStruck,

        /// <summary>Subject is the mirror.</summary>
        MirrorTurned,
        RiddleAsked,

        /// <summary>A hit that did nothing. Subject is the hero.</summary>
        HitBlocked,

        /// <summary>For the charms, Subject is the hero who wears it.</summary>
        DieRolled,
        FrogMade,
        MimicTamed,

        /// <summary>Direction leads to the hero whose ability it was.</summary>
        AbilityCopied,
        PopperBurst,

        /// <summary>The party runs faster for a moment. Direction is the way it goes.</summary>
        Scooted
    }

    /// <summary>Something the presentation layer may want to show. Cleared at the start of each step.</summary>
    public readonly struct SimEvent
    {
        public readonly SimEventType Type;
        public readonly Vector2 Position;
        public readonly Vector2 Direction;
        public readonly float Radius;

        /// <summary>Hero index or enemy id, depending on the type.</summary>
        public readonly int Subject;

        public SimEvent(SimEventType type, Vector2 position, Vector2 direction, float radius, int subject)
        {
            Type = type;
            Position = position;
            Direction = direction;
            Radius = radius;
            Subject = subject;
        }
    }
}

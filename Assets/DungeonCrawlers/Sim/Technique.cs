using System;
using System.Collections.Generic;
using System.Linq;

namespace DungeonCrawlers.Sim
{
    public enum TechniqueKind
    {
        MeteorVolley,
        SunfireBlade,
        DawnAegis,
        Sunlance,
        BlessedBarrage,
        Judgement,
        DaggerDance,
        KissOfDeath,
        FuneralSong,
        Stampede,
        Thornwall,
        Whirlwind,
        ThousandCuts,
        WarDrums,
        BlightedGrove,
        SilentVerdict,
        SacredGrove,
        Eclipse,
        HammersOfDawn,
        RicochetShield,
        BattleHymn,
        Crossfire,
        FalconDive,
        BlackArrow,
        GiantSlayer,
        SpearRain,
        WhistlingArrows,
        Shadowflame,
        Wildfire,
        VoidRift,
        Earthquake,
        DragonLance,
        ChainLightning,
        LastRites,
        SpringRain,
        SoulHarvest,
        WrathOfHeaven,
        SpiritGuard,
        ChoirOfLight,
        ViperNest,
        BloodFrenzy,
        AngrySwarm,
        InfernalAxe,
        GhostRiders,
        GrandFinale,
        AncestralShield,
        StormArrow,
        Thunderstorm,
        SpiritSpring,
        BallLightning,
        Cyclone,
        RestlessDead,
        FistOfThunder,
        StormSpear,
        SongOfAges
    }

    /// <summary>The ways a technique can work. The numbers, ailments and look make each one its own.</summary>
    public enum TechniqueShape
    {
        /// <summary>Lands on enemies picked at random.</summary>
        Rain,

        /// <summary>Spreads out from the party, a little further with every beat.</summary>
        Wave,

        /// <summary>Hits everyone around the party, and moves with it.</summary>
        Field,

        /// <summary>Stays where the party stood.</summary>
        Ground,

        /// <summary>Stays on the biggest crowd.</summary>
        Crowd,

        /// <summary>Pierces everything in one line.</summary>
        Beam,

        /// <summary>Pierces everything in <see cref="Technique.Rays"/> lines, turned a little every beat.</summary>
        Star,

        /// <summary>One line that sweeps all the way round the party.</summary>
        Spin,

        /// <summary>Lands on whoever has the most health left.</summary>
        Smite,

        /// <summary>One great blow to a single enemy. Those beside it only feel a tenth.</summary>
        Execute,

        /// <summary>Runs from behind the party through the biggest crowd.</summary>
        Charge,

        /// <summary>Follows enemies around.</summary>
        Chase,

        /// <summary>Jumps between single enemies.</summary>
        Cuts,

        /// <summary>Bounces from enemy to enemy, and off walls, and hits harder with every bounce.</summary>
        Ricochet,

        /// <summary>Waits until the party is hurt, and heals it.</summary>
        Shelter
    }

    /// <summary>
    /// A shared attack that two heroes learn during a run, once each of them has the right upgrade at
    /// <see cref="Mastery"/>. It is used by itself every few seconds, on top of everything the two already do.
    /// </summary>
    public sealed class Technique
    {
        /// <summary>The level both upgrades have to reach.</summary>
        public const int Mastery = Upgrade.MaxLevel;

        /// <summary>Lines of a <see cref="TechniqueShape.Star"/>.</summary>
        public const int Rays = 6;

        public readonly TechniqueKind Kind;
        public readonly TechniqueShape Shape;
        public readonly string Name;
        public readonly string Description;

        /// <summary>The first hero's bonuses count for the damage, and any burns and curses are theirs.</summary>
        public readonly Upgrade First;
        public readonly Upgrade Second;

        /// <summary>Seconds from the end of one use to the start of the next.</summary>
        public float Cooldown { get; private set; }

        /// <summary>A technique does its work in this many equal steps.</summary>
        public int Beats { get; private set; }
        public float BeatSeconds { get; private set; }

        /// <summary>How far away it can land. A phone screen shows about 5.5 units above and below the party.</summary>
        public float Reach { get; private set; }

        /// <summary>Size of one beat. For a beam, half its width.</summary>
        public float Radius { get; private set; }

        /// <summary>Damage of one beat to each enemy it hits, before the heroes' level, skills and gear.</summary>
        public float Damage { get; private set; }

        /// <summary>The share of the damage that heals each hero. For a shelter, the health each hero gains per beat.</summary>
        public float Heal { get; private set; }

        /// <summary>What happens to every enemy it hits.</summary>
        public Ailments Ailments { get; private set; }

        /// <summary>How far one beat throws enemies back. Below zero, it pulls them in.</summary>
        public float Push { get; private set; }

        /// <summary>True if the party takes less damage while it lasts.</summary>
        public bool Shields { get; private set; }

        /// <summary>For a ricochet, how much of its first damage every bounce adds.</summary>
        public float Growth { get; private set; }

        /// <summary>For a ricochet, how many shots bounce around at the same time.</summary>
        public int Shots { get; private set; } = 1;

        /// <summary>True for a ricochet that flies through enemies up to the wall behind them, if one is near.</summary>
        public bool Pierces { get; private set; }

        private Technique(TechniqueKind kind, TechniqueShape shape, string name, string description, Upgrade first, Upgrade second)
        {
            Kind = kind;
            Shape = shape;
            Name = name;
            Description = description;
            First = first;
            Second = second;
        }

        /// <summary>
        /// One for every two classes, so any four different ones share six. An upgrade can lead to several
        /// techniques, but with different partners. No party finds more than three such double uses, and which
        /// upgrade goes with which partner was chosen to spread them evenly.
        /// </summary>
        public static readonly IReadOnlyList<Technique> All = new[]
        {
            new Technique(TechniqueKind.MeteorVolley, TechniqueShape.Rain, "Meteor Volley", "Burning meteors crash down on enemies all around.",
                Half(HeroClass.Wizard, "Big Blast"), Half(HeroClass.Ranger, "Split Shot"))
            { Cooldown = 7f, Beats = 6, BeatSeconds = 0.2f, Reach = 6.5f, Radius = 1.9f, Damage = 42f, Ailments = Ailments.Burn },

            new Technique(TechniqueKind.SunfireBlade, TechniqueShape.Wave, "Sunfire Blade", "Three rings of holy fire spread out from the party.",
                Half(HeroClass.Wizard, "Hot Flames"), Half(HeroClass.Paladin, "Heavy Blade"))
            { Cooldown = 7f, Beats = 3, BeatSeconds = 0.35f, Reach = 4f, Radius = 4.8f, Damage = 34f, Ailments = Ailments.Burn, Push = 0.4f },

            new Technique(TechniqueKind.DawnAegis, TechniqueShape.Shelter, "Dawn Aegis", "When the party is hurt, a shield of light heals it and blocks most damage for 3 seconds.",
                Half(HeroClass.Cleric, "Mending"), Half(HeroClass.Paladin, "Iron Skin"))
            { Cooldown = 12f, Beats = 6, BeatSeconds = 0.5f, Heal = 5f, Shields = true },

            new Technique(TechniqueKind.Sunlance, TechniqueShape.Ricochet, "Sunlance", "A lance of light pierces enemies and glances off walls, stronger every time.",
                Half(HeroClass.Paladin, "Long Reach"), Half(HeroClass.Ranger, "Sharp Arrows"))
            { Cooldown = 6f, Beats = 6, BeatSeconds = 0.2f, Reach = 6.5f, Radius = 0.7f, Damage = 24f, Growth = 0.15f, Pierces = true },

            new Technique(TechniqueKind.BlessedBarrage, TechniqueShape.Field, "Blessed Barrage", "Holy arrows rain all around the party and mark enemies to take 30% more damage.",
                Half(HeroClass.Cleric, "Wide Grace"), Half(HeroClass.Ranger, "Quick Draw"))
            { Cooldown = 8f, Beats = 5, BeatSeconds = 0.3f, Reach = 5.5f, Radius = 5.5f, Damage = 12f, Ailments = Ailments.Mark },

            new Technique(TechniqueKind.Judgement, TechniqueShape.Smite, "Judgement", "Pillars of light strike the strongest enemies nearby.",
                Half(HeroClass.Cleric, "Holy Might"), Half(HeroClass.Wizard, "Quick Casting"))
            { Cooldown = 7f, Beats = 5, BeatSeconds = 0.22f, Reach = 6.5f, Radius = 1.2f, Damage = 75f },

            new Technique(TechniqueKind.DaggerDance, TechniqueShape.Field, "Dagger Dance", "Daggers circle the party to the music and cut anyone who comes close.",
                Half(HeroClass.Rogue, "Quick Hands"), Half(HeroClass.Bard, "Quick Fingers"))
            { Cooldown = 5f, Beats = 12, BeatSeconds = 0.33f, Reach = 3.5f, Radius = 3.5f, Damage = 19f },

            new Technique(TechniqueKind.KissOfDeath, TechniqueShape.Execute, "Kiss of Death", "One terrible blow to the strongest enemy nearby, and a curse on everyone beside it.",
                Half(HeroClass.Warlock, "Dark Power"), Half(HeroClass.Rogue, "Weak Spots"))
            { Cooldown = 5f, Beats = 1, BeatSeconds = 0.3f, Reach = 6.5f, Radius = 2.8f, Damage = 420f, Ailments = Ailments.Curse },

            new Technique(TechniqueKind.FuneralSong, TechniqueShape.Wave, "Funeral Song", "Three waves of dark music curse and slow every enemy they reach.",
                Half(HeroClass.Warlock, "Fast Whispers"), Half(HeroClass.Bard, "Echo"))
            { Cooldown = 7f, Beats = 3, BeatSeconds = 0.5f, Reach = 5f, Radius = 7f, Damage = 18f, Ailments = Ailments.Curse | Ailments.Slow },

            new Technique(TechniqueKind.Stampede, TechniqueShape.Charge, "Stampede", "Spirit beasts charge past the party and trample the biggest crowd.",
                Half(HeroClass.Barbarian, "Great Axe"), Half(HeroClass.Druid, "Wild Power"))
            { Cooldown = 7f, Beats = 10, BeatSeconds = 0.1f, Reach = 7f, Radius = 1.8f, Damage = 32f, Ailments = Ailments.Slow, Push = 0.3f },

            new Technique(TechniqueKind.Thornwall, TechniqueShape.Ground, "Thornwall", "Spears of thorn burst from the floor, and hold and hurt everyone around the party.",
                Half(HeroClass.Druid, "Spreading Reach"), Half(HeroClass.Fighter, "Long Arm"))
            { Cooldown = 8f, Beats = 8, BeatSeconds = 0.5f, Reach = 3.4f, Radius = 3.8f, Damage = 16f, Ailments = Ailments.Hold },

            new Technique(TechniqueKind.Whirlwind, TechniqueShape.Chase, "Whirlwind", "A whirlwind of blades chases enemies and pulls them in.",
                Half(HeroClass.Barbarian, "Wild Swings"), Half(HeroClass.Fighter, "Footwork"))
            { Cooldown = 7f, Beats = 14, BeatSeconds = 0.25f, Reach = 8f, Radius = 2.2f, Damage = 14f, Push = -0.35f },

            new Technique(TechniqueKind.ThousandCuts, TechniqueShape.Cuts, "Thousand Cuts", "Twenty lightning-fast cuts jump from enemy to enemy.",
                Half(HeroClass.Rogue, "Keen Edge"), Half(HeroClass.Fighter, "Weapon Drill"))
            { Cooldown = 6f, Beats = 20, BeatSeconds = 0.08f, Reach = 6.5f, Damage = 26f },

            new Technique(TechniqueKind.WarDrums, TechniqueShape.Field, "War Drums", "Three thundering beats throw enemies back and stop them in their tracks.",
                Half(HeroClass.Barbarian, "Thick Hide"), Half(HeroClass.Bard, "Sharp Notes"))
            { Cooldown = 7f, Beats = 3, BeatSeconds = 0.6f, Reach = 4f, Radius = 5f, Damage = 30f, Ailments = Ailments.Hold, Push = 1.2f },

            new Technique(TechniqueKind.BlightedGrove, TechniqueShape.Crowd, "Blighted Grove", "Cursed roots hold a whole crowd and feed its life to the party.",
                Half(HeroClass.Warlock, "Spite"), Half(HeroClass.Druid, "Deep Roots"))
            { Cooldown = 8f, Beats = 10, BeatSeconds = 0.4f, Reach = 8f, Radius = 3f, Damage = 13f, Heal = 0.015f, Ailments = Ailments.Hold | Ailments.Curse },

            new Technique(TechniqueKind.SilentVerdict, TechniqueShape.Smite, "Silent Verdict", "Ghostly blades fall on the strongest enemies nearby and mark them to take 30% more damage.",
                Half(HeroClass.Paladin, "Heavy Blade"), Half(HeroClass.Rogue, "Shadow Flurry"))
            { Cooldown = 6f, Beats = 7, BeatSeconds = 0.16f, Reach = 6.5f, Radius = 1.4f, Damage = 52f, Ailments = Ailments.Mark },

            new Technique(TechniqueKind.SacredGrove, TechniqueShape.Ground, "Sacred Grove", "Holy roots hold everyone around the party, and their life heals it.",
                Half(HeroClass.Paladin, "Iron Skin"), Half(HeroClass.Druid, "Spreading Reach"))
            { Cooldown = 9f, Beats = 7, BeatSeconds = 0.5f, Reach = 3.4f, Radius = 3.6f, Damage = 15f, Heal = 0.012f, Ailments = Ailments.Hold },

            new Technique(TechniqueKind.Eclipse, TechniqueShape.Wave, "Eclipse", "Rings of light and shadow spread out from the party, burning and cursing enemies.",
                Half(HeroClass.Warlock, "Soul Hunger"), Half(HeroClass.Paladin, "Challenge"))
            { Cooldown = 7f, Beats = 4, BeatSeconds = 0.3f, Reach = 4f, Radius = 5f, Damage = 30f, Ailments = Ailments.Burn | Ailments.Curse },

            new Technique(TechniqueKind.HammersOfDawn, TechniqueShape.Rain, "Hammers of Dawn", "Golden hammers crash down all around and stop enemies in their tracks.",
                Half(HeroClass.Barbarian, "Earthshaker"), Half(HeroClass.Paladin, "Long Reach"))
            { Cooldown = 7f, Beats = 5, BeatSeconds = 0.28f, Reach = 6.5f, Radius = 2f, Damage = 48f, Ailments = Ailments.Hold },

            new Technique(TechniqueKind.RicochetShield, TechniqueShape.Ricochet, "Ricochet Shield", "A thrown shield bounces from enemy to enemy and off walls, harder every time.",
                Half(HeroClass.Fighter, "War Cry"), Half(HeroClass.Paladin, "Challenge"))
            { Cooldown = 6f, Beats = 9, BeatSeconds = 0.18f, Reach = 6.5f, Radius = 0.7f, Damage = 37f, Growth = 0.15f, Push = 0.7f },

            new Technique(TechniqueKind.BattleHymn, TechniqueShape.Wave, "Battle Hymn", "Three waves of song slow enemies, and every blow heals the party.",
                Half(HeroClass.Paladin, "Challenge"), Half(HeroClass.Bard, "Showstopper"))
            { Cooldown = 8f, Beats = 3, BeatSeconds = 0.5f, Reach = 5f, Radius = 6f, Damage = 32f, Heal = 0.012f, Ailments = Ailments.Slow },

            new Technique(TechniqueKind.Crossfire, TechniqueShape.Ricochet, "Crossfire", "Arrows and daggers ricochet between enemies and off walls, harder every time.",
                Half(HeroClass.Ranger, "Sharp Arrows"), Half(HeroClass.Rogue, "Weak Spots"))
            { Cooldown = 6f, Beats = 8, BeatSeconds = 0.16f, Reach = 6.5f, Radius = 0.35f, Damage = 17f, Growth = 0.12f, Shots = 3 },

            new Technique(TechniqueKind.FalconDive, TechniqueShape.Rain, "Falcon Dive", "A flock of falcons dives at enemies all around and slows them.",
                Half(HeroClass.Druid, "Fast Growth"), Half(HeroClass.Ranger, "Arrow Storm"))
            { Cooldown = 6f, Beats = 12, BeatSeconds = 0.12f, Reach = 6.5f, Radius = 1f, Damage = 34f, Ailments = Ailments.Slow },

            new Technique(TechniqueKind.BlackArrow, TechniqueShape.Beam, "Black Arrow", "A giant cursed arrow flies through everything in a long line.",
                Half(HeroClass.Warlock, "Soul Hunger"), Half(HeroClass.Ranger, "Split Shot"))
            { Cooldown = 6f, Beats = 2, BeatSeconds = 0.4f, Reach = 11f, Radius = 1.3f, Damage = 62f, Ailments = Ailments.Curse },

            new Technique(TechniqueKind.GiantSlayer, TechniqueShape.Execute, "Giant Slayer", "One enormous shot at the strongest enemy nearby, which throws back everyone beside it.",
                Half(HeroClass.Ranger, "Arrow Storm"), Half(HeroClass.Barbarian, "Thick Hide"))
            { Cooldown = 5f, Beats = 1, BeatSeconds = 0.3f, Reach = 6.5f, Radius = 2.6f, Damage = 440f, Ailments = Ailments.Slow, Push = 1.2f },

            new Technique(TechniqueKind.SpearRain, TechniqueShape.Crowd, "Spear Rain", "Spears rain on the biggest crowd and pin it to the floor.",
                Half(HeroClass.Ranger, "Arrow Storm"), Half(HeroClass.Fighter, "Weapon Drill"))
            { Cooldown = 7f, Beats = 7, BeatSeconds = 0.22f, Reach = 6.5f, Radius = 2.5f, Damage = 24f, Ailments = Ailments.Hold },

            new Technique(TechniqueKind.WhistlingArrows, TechniqueShape.Spin, "Whistling Arrows", "A singing stream of arrows sweeps all the way round the party.",
                Half(HeroClass.Ranger, "Quick Draw"), Half(HeroClass.Bard, "Showstopper"))
            { Cooldown = 6f, Beats = 16, BeatSeconds = 0.09f, Reach = 6.5f, Radius = 0.8f, Damage = 40f, Ailments = Ailments.Slow },

            new Technique(TechniqueKind.Shadowflame, TechniqueShape.Chase, "Shadowflame", "A black flame hunts enemies down and sets them alight.",
                Half(HeroClass.Wizard, "Big Blast"), Half(HeroClass.Rogue, "Keen Edge"))
            { Cooldown = 7f, Beats = 14, BeatSeconds = 0.25f, Reach = 6.5f, Radius = 1.9f, Damage = 26f, Ailments = Ailments.Burn },

            new Technique(TechniqueKind.Wildfire, TechniqueShape.Crowd, "Wildfire", "Thorns grow under the biggest crowd and go up in flames.",
                Half(HeroClass.Wizard, "Hot Flames"), Half(HeroClass.Druid, "Fast Growth"))
            { Cooldown = 7f, Beats = 8, BeatSeconds = 0.3f, Reach = 6.5f, Radius = 2.7f, Damage = 25f, Ailments = Ailments.Burn | Ailments.Slow },

            new Technique(TechniqueKind.VoidRift, TechniqueShape.Crowd, "Void Rift", "A hole in the world opens under the biggest crowd and pulls everyone in.",
                Half(HeroClass.Wizard, "Deep Freeze"), Half(HeroClass.Warlock, "Spite"))
            { Cooldown = 8f, Beats = 12, BeatSeconds = 0.2f, Reach = 6.5f, Radius = 3.2f, Damage = 19f, Push = -0.4f },

            new Technique(TechniqueKind.Earthquake, TechniqueShape.Field, "Earthquake", "The whole floor shakes, and enemies near and far can hardly walk.",
                Half(HeroClass.Wizard, "Deep Freeze"), Half(HeroClass.Barbarian, "Earthshaker"))
            { Cooldown = 8f, Beats = 5, BeatSeconds = 0.35f, Reach = 5.5f, Radius = 6f, Damage = 16f, Ailments = Ailments.Slow },

            new Technique(TechniqueKind.DragonLance, TechniqueShape.Beam, "Dragon Lance", "Dragon fire bursts from a spear and burns everything in a long line.",
                Half(HeroClass.Wizard, "Deep Freeze"), Half(HeroClass.Fighter, "War Cry"))
            { Cooldown = 6f, Beats = 6, BeatSeconds = 0.15f, Reach = 9f, Radius = 1.1f, Damage = 24f, Ailments = Ailments.Burn },

            new Technique(TechniqueKind.ChainLightning, TechniqueShape.Ricochet, "Chain Lightning", "Lightning leaps from enemy to enemy in time with the music, harder every time.",
                Half(HeroClass.Wizard, "Quick Casting"), Half(HeroClass.Bard, "Showstopper"))
            { Cooldown = 6f, Beats = 10, BeatSeconds = 0.14f, Reach = 6.5f, Radius = 0.3f, Damage = 38f, Growth = 0.12f, Ailments = Ailments.Slow },

            new Technique(TechniqueKind.LastRites, TechniqueShape.Execute, "Last Rites", "A final blow to the strongest enemy nearby. Its life heals the party.",
                Half(HeroClass.Rogue, "Shadow Flurry"), Half(HeroClass.Cleric, "Hallowed Ground"))
            { Cooldown = 5f, Beats = 1, BeatSeconds = 0.3f, Reach = 6.5f, Radius = 2f, Damage = 380f, Heal = 0.02f },

            new Technique(TechniqueKind.SpringRain, TechniqueShape.Shelter, "Spring Rain", "When the party is hurt, warm rain heals it and slows every enemy nearby.",
                Half(HeroClass.Cleric, "Holy Might"), Half(HeroClass.Druid, "Wild Power"))
            { Cooldown = 11f, Beats = 8, BeatSeconds = 0.4f, Reach = 5f, Radius = 5f, Damage = 8f, Heal = 5f, Ailments = Ailments.Slow },

            new Technique(TechniqueKind.SoulHarvest, TechniqueShape.Wave, "Soul Harvest", "Rings of pale light draw the life out of enemies and give it to the party.",
                Half(HeroClass.Cleric, "Hallowed Ground"), Half(HeroClass.Warlock, "Soul Hunger"))
            { Cooldown = 8f, Beats = 4, BeatSeconds = 0.4f, Reach = 4.5f, Radius = 5.5f, Damage = 18f, Heal = 0.015f, Push = -0.3f },

            new Technique(TechniqueKind.WrathOfHeaven, TechniqueShape.Smite, "Wrath of Heaven", "Lightning strikes the strongest enemies nearby and stuns everyone beside them.",
                Half(HeroClass.Cleric, "Mending"), Half(HeroClass.Barbarian, "Wild Swings"))
            { Cooldown = 7f, Beats = 4, BeatSeconds = 0.3f, Reach = 6.5f, Radius = 1.8f, Damage = 70f, Ailments = Ailments.Hold },

            new Technique(TechniqueKind.SpiritGuard, TechniqueShape.Field, "Spirit Guard", "Ghostly shields circle the party and push away anyone who comes close.",
                Half(HeroClass.Cleric, "Wide Grace"), Half(HeroClass.Fighter, "War Cry"))
            { Cooldown = 6f, Beats = 12, BeatSeconds = 0.33f, Reach = 3.2f, Radius = 3.2f, Damage = 18f, Push = 0.35f },

            new Technique(TechniqueKind.ChoirOfLight, TechniqueShape.Star, "Choir of Light", "Beams of light shine out in six directions and mark enemies to take 30% more damage.",
                Half(HeroClass.Cleric, "Hallowed Ground"), Half(HeroClass.Bard, "Sharp Notes"))
            { Cooldown = 7f, Beats = 6, BeatSeconds = 0.3f, Reach = 6.5f, Radius = 0.6f, Damage = 18f, Ailments = Ailments.Mark },

            new Technique(TechniqueKind.ViperNest, TechniqueShape.Crowd, "Viper Nest", "Snakes pour over the biggest crowd. Their venom makes it take 30% more damage.",
                Half(HeroClass.Rogue, "Shadow Flurry"), Half(HeroClass.Druid, "Deep Roots"))
            { Cooldown = 7f, Beats = 10, BeatSeconds = 0.25f, Reach = 6.5f, Radius = 2.5f, Damage = 15f, Ailments = Ailments.Mark | Ailments.Slow },

            new Technique(TechniqueKind.BloodFrenzy, TechniqueShape.Cuts, "Blood Frenzy", "Axe and dagger tear from enemy to enemy, and every cut heals the party.",
                Half(HeroClass.Barbarian, "Earthshaker"), Half(HeroClass.Rogue, "Quick Hands"))
            { Cooldown = 6f, Beats = 14, BeatSeconds = 0.1f, Reach = 6.5f, Damage = 34f, Heal = 0.01f },

            new Technique(TechniqueKind.AngrySwarm, TechniqueShape.Chase, "Angry Swarm", "Bees follow the tune, chase enemies and slow them.",
                Half(HeroClass.Druid, "Fast Growth"), Half(HeroClass.Bard, "Echo"))
            { Cooldown = 6f, Beats = 18, BeatSeconds = 0.2f, Reach = 6.5f, Radius = 2f, Damage = 13f, Ailments = Ailments.Slow },

            new Technique(TechniqueKind.InfernalAxe, TechniqueShape.Spin, "Infernal Axe", "A demon's axe sweeps all the way round the party and curses everyone it hits.",
                Half(HeroClass.Warlock, "Dark Power"), Half(HeroClass.Barbarian, "Great Axe"))
            { Cooldown = 7f, Beats = 12, BeatSeconds = 0.12f, Reach = 5f, Radius = 1.1f, Damage = 42f, Ailments = Ailments.Curse },

            new Technique(TechniqueKind.GhostRiders, TechniqueShape.Charge, "Ghost Riders", "Dead knights ride through the biggest crowd and leave a curse behind.",
                Half(HeroClass.Warlock, "Fast Whispers"), Half(HeroClass.Fighter, "Footwork"))
            { Cooldown = 7f, Beats = 10, BeatSeconds = 0.1f, Reach = 6.5f, Radius = 1.7f, Damage = 36f, Ailments = Ailments.Curse },

            new Technique(TechniqueKind.GrandFinale, TechniqueShape.Star, "Grand Finale", "On the last note, spears shoot out in six directions and throw enemies back.",
                Half(HeroClass.Fighter, "Long Arm"), Half(HeroClass.Bard, "Quick Fingers"))
            { Cooldown = 7f, Beats = 3, BeatSeconds = 0.4f, Reach = 6f, Radius = 0.8f, Damage = 44f, Push = 0.8f },

            new Technique(TechniqueKind.AncestralShield, TechniqueShape.Shelter, "Ancestral Shield", "When the party is hurt, the spirits of old heroes heal it and block most damage for 3 seconds.",
                Half(HeroClass.Shaman, "Quick Spirits"), Half(HeroClass.Paladin, "Heavy Blade"))
            { Cooldown = 13f, Beats = 6, BeatSeconds = 0.5f, Heal = 3f, Shields = true },

            new Technique(TechniqueKind.StormArrow, TechniqueShape.Beam, "Storm Arrow", "An arrow of lightning tears through everything in a long line and slows it.",
                Half(HeroClass.Shaman, "Forked Lightning"), Half(HeroClass.Ranger, "Sharp Arrows"))
            { Cooldown = 6f, Beats = 4, BeatSeconds = 0.2f, Reach = 11f, Radius = 1f, Damage = 38f, Ailments = Ailments.Slow },

            new Technique(TechniqueKind.Thunderstorm, TechniqueShape.Rain, "Thunderstorm", "A storm breaks over the party, and lightning strikes all around.",
                Half(HeroClass.Shaman, "Ancient Totem"), Half(HeroClass.Wizard, "Quick Casting"))
            { Cooldown = 7f, Beats = 12, BeatSeconds = 0.15f, Reach = 6.5f, Radius = 1.4f, Damage = 30f },

            new Technique(TechniqueKind.SpiritSpring, TechniqueShape.Ground, "Spirit Spring", "A spring wells up where the party stands. It slows enemies, and their life heals the party.",
                Half(HeroClass.Shaman, "Thunderstruck"), Half(HeroClass.Cleric, "Wide Grace"))
            { Cooldown = 9f, Beats = 8, BeatSeconds = 0.5f, Reach = 3.6f, Radius = 4f, Damage = 16f, Heal = 0.012f, Ailments = Ailments.Slow },

            new Technique(TechniqueKind.BallLightning, TechniqueShape.Ricochet, "Ball Lightning", "A crackling ball of lightning shoots through enemies and bounces off walls, harder every time.",
                Half(HeroClass.Shaman, "Ancient Totem"), Half(HeroClass.Rogue, "Quick Hands"))
            { Cooldown = 6f, Beats = 10, BeatSeconds = 0.22f, Reach = 6.5f, Radius = 0.9f, Damage = 22f, Growth = 0.08f, Pierces = true },

            new Technique(TechniqueKind.Cyclone, TechniqueShape.Crowd, "Cyclone", "A cyclone settles on the biggest crowd, slows it and pulls it together.",
                Half(HeroClass.Shaman, "Thunderstruck"), Half(HeroClass.Druid, "Spreading Reach"))
            { Cooldown = 7f, Beats = 10, BeatSeconds = 0.25f, Reach = 6.5f, Radius = 3f, Damage = 17f, Ailments = Ailments.Slow, Push = -0.35f },

            new Technique(TechniqueKind.RestlessDead, TechniqueShape.Smite, "Restless Dead", "Angry spirits rise from under the strongest enemies and curse everyone beside them.",
                Half(HeroClass.Warlock, "Spite"), Half(HeroClass.Shaman, "Quick Spirits"))
            { Cooldown = 7f, Beats = 6, BeatSeconds = 0.25f, Reach = 6.5f, Radius = 1.8f, Damage = 42f, Ailments = Ailments.Curse },

            new Technique(TechniqueKind.FistOfThunder, TechniqueShape.Execute, "Fist of Thunder", "One thundering blow to the strongest enemy nearby, which stuns everyone beside it.",
                Half(HeroClass.Shaman, "Thunderstruck"), Half(HeroClass.Barbarian, "Thick Hide"))
            { Cooldown = 5f, Beats = 1, BeatSeconds = 0.3f, Reach = 6.5f, Radius = 3f, Damage = 420f, Ailments = Ailments.Hold },

            new Technique(TechniqueKind.StormSpear, TechniqueShape.Spin, "Storm Spear", "A spear of lightning sweeps all the way round the party and throws enemies back.",
                Half(HeroClass.Shaman, "Quick Spirits"), Half(HeroClass.Fighter, "Weapon Drill"))
            { Cooldown = 6f, Beats = 14, BeatSeconds = 0.1f, Reach = 6f, Radius = 0.9f, Damage = 40f, Push = 0.5f },

            new Technique(TechniqueKind.SongOfAges, TechniqueShape.Wave, "Song of Ages", "Three waves of an old song mark enemies to take 30% more damage, and every hit heals the party.",
                Half(HeroClass.Shaman, "Forked Lightning"), Half(HeroClass.Bard, "Echo"))
            { Cooldown = 8f, Beats = 3, BeatSeconds = 0.5f, Reach = 5f, Radius = 6.5f, Damage = 22f, Heal = 0.01f, Ailments = Ailments.Mark }
        };

        /// <summary>Every technique an upgrade leads to, whether or not the party has the other hero.</summary>
        public static IEnumerable<Technique> With(Upgrade upgrade) => All.Where(t => t.First == upgrade || t.Second == upgrade);

        /// <summary>The upgrade that has to go with this one.</summary>
        public Upgrade Other(Upgrade half) => half == First ? Second : First;

        /// <summary>The techniques a party of these classes could learn.</summary>
        public static IReadOnlyList<Technique> For(IReadOnlyCollection<HeroClass> party) =>
            All.Where(t => party.Contains(t.First.Class) && party.Contains(t.Second.Class)).ToArray();

        private static Upgrade Half(HeroClass heroClass, string name) =>
            Upgrade.All.First(u => u.Class == heroClass && u.Name == name);
    }

    /// <summary>A technique two heroes have learned in this run.</summary>
    public sealed class TeamTechnique
    {
        public readonly Technique Technique;

        /// <summary>Indexes of the two heroes. Both have to be standing.</summary>
        public readonly int First;
        public readonly int Second;

        /// <summary>When it was learned, in seconds since the run began.</summary>
        public readonly float LearnedAt;

        /// <summary>Seconds until it is ready again.</summary>
        public float Wait;
        public int BeatsLeft;
        public float NextBeat;

        /// <summary>Where the current use is aimed or has got to.</summary>
        public System.Numerics.Vector2 Position;
        public System.Numerics.Vector2 Direction;

        /// <summary>Where each shot of a ricochet is.</summary>
        internal readonly System.Numerics.Vector2[] Shots;

        /// <summary>The enemy that each shot bounced off last, or 0.</summary>
        internal readonly int[] LastHit;

        /// <summary>Ids of enemies that a shot has bounced off in this use. The others come first.</summary>
        internal readonly HashSet<int> Struck = new HashSet<int>();

        /// <summary>What the latest use did: damage dealt, or for a Dawn Aegis the health it restored and damage it blocked.</summary>
        public float Total;
        public float RunTotal;

        public TeamTechnique(Technique technique, int first, int second, float learnedAt)
        {
            Technique = technique;
            First = first;
            Second = second;
            LearnedAt = learnedAt;
            Shots = new System.Numerics.Vector2[technique.Shots];
            LastHit = new int[technique.Shots];
            // Short enough that the player still remembers the card.
            Wait = 0.5f;
        }

        public bool IsActive => BeatsLeft > 0;
    }
}

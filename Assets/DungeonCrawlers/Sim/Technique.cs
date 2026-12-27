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
        BlightedGrove
    }

    /// <summary>
    /// A shared attack that two heroes learn during a run, once each of them has the right upgrade at
    /// <see cref="Mastery"/>. It is used by itself every few seconds, on top of everything the two already do.
    /// </summary>
    public sealed class Technique
    {
        /// <summary>The level both upgrades have to reach.</summary>
        public const int Mastery = Upgrade.MaxLevel;

        public readonly TechniqueKind Kind;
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

        /// <summary>Health each hero gains per beat, or the share of the damage that heals them.</summary>
        public float Heal { get; private set; }

        private Technique(TechniqueKind kind, string name, string description, Upgrade first, Upgrade second)
        {
            Kind = kind;
            Name = name;
            Description = description;
            First = first;
            Second = second;
        }

        /// <summary>
        /// Every class has three. The classes are paired so that any four different ones share at least one
        /// technique, and each upgrade belongs to one technique at most.
        /// </summary>
        public static readonly IReadOnlyList<Technique> All = new[]
        {
            new Technique(TechniqueKind.MeteorVolley, "Meteor Volley", "Burning meteors crash down on enemies all around.",
                Half(HeroClass.Wizard, "Big Blast"), Half(HeroClass.Ranger, "Split Shot"))
            { Cooldown = 7f, Beats = 6, BeatSeconds = 0.2f, Reach = 6.5f, Radius = 1.9f, Damage = 42f },

            new Technique(TechniqueKind.SunfireBlade, "Sunfire Blade", "Three rings of holy fire spread out from the party.",
                Half(HeroClass.Wizard, "Hot Flames"), Half(HeroClass.Paladin, "Heavy Blade"))
            { Cooldown = 7f, Beats = 3, BeatSeconds = 0.35f, Reach = 4f, Radius = 4.8f, Damage = 34f },

            new Technique(TechniqueKind.DawnAegis, "Dawn Aegis", "When the party is hurt, a shield of light heals it and blocks most damage for 3 seconds.",
                Half(HeroClass.Cleric, "Mending"), Half(HeroClass.Paladin, "Iron Skin"))
            { Cooldown = 12f, Beats = 6, BeatSeconds = 0.5f, Heal = 5f },

            new Technique(TechniqueKind.Sunlance, "Sunlance", "Three beams of light pierce everything in a long line.",
                Half(HeroClass.Paladin, "Long Reach"), Half(HeroClass.Ranger, "Sharp Arrows"))
            { Cooldown = 6f, Beats = 3, BeatSeconds = 0.25f, Reach = 11f, Radius = 0.9f, Damage = 55f },

            new Technique(TechniqueKind.BlessedBarrage, "Blessed Barrage", "Holy arrows rain all around the party and mark enemies to take 30% more damage.",
                Half(HeroClass.Cleric, "Wide Grace"), Half(HeroClass.Ranger, "Quick Draw"))
            { Cooldown = 8f, Beats = 5, BeatSeconds = 0.3f, Reach = 5.5f, Radius = 5.5f, Damage = 12f },

            new Technique(TechniqueKind.Judgement, "Judgement", "Pillars of light strike the strongest enemies nearby.",
                Half(HeroClass.Cleric, "Holy Might"), Half(HeroClass.Wizard, "Quick Casting"))
            { Cooldown = 7f, Beats = 5, BeatSeconds = 0.22f, Reach = 6.5f, Radius = 1.2f, Damage = 75f },

            new Technique(TechniqueKind.DaggerDance, "Dagger Dance", "Daggers circle the party to the music and cut anyone who comes close.",
                Half(HeroClass.Rogue, "Quick Hands"), Half(HeroClass.Bard, "Quick Fingers"))
            { Cooldown = 5f, Beats = 12, BeatSeconds = 0.33f, Reach = 3.5f, Radius = 3.5f, Damage = 19f },

            new Technique(TechniqueKind.KissOfDeath, "Kiss of Death", "One terrible blow to the strongest enemy nearby, and a curse on everyone beside it.",
                Half(HeroClass.Warlock, "Dark Power"), Half(HeroClass.Rogue, "Weak Spots"))
            { Cooldown = 5f, Beats = 1, BeatSeconds = 0.3f, Reach = 6.5f, Radius = 2.8f, Damage = 420f },

            new Technique(TechniqueKind.FuneralSong, "Funeral Song", "Three waves of dark music curse and slow every enemy they reach.",
                Half(HeroClass.Warlock, "Fast Whispers"), Half(HeroClass.Bard, "Echo"))
            { Cooldown = 7f, Beats = 3, BeatSeconds = 0.5f, Reach = 5f, Radius = 7f, Damage = 18f },

            new Technique(TechniqueKind.Stampede, "Stampede", "Spirit beasts charge past the party and trample the biggest crowd.",
                Half(HeroClass.Barbarian, "Great Axe"), Half(HeroClass.Druid, "Wild Power"))
            { Cooldown = 7f, Beats = 10, BeatSeconds = 0.1f, Reach = 7f, Radius = 1.8f, Damage = 32f },

            new Technique(TechniqueKind.Thornwall, "Thornwall", "Spears of thorn burst from the floor, and hold and hurt everyone around the party.",
                Half(HeroClass.Druid, "Spreading Reach"), Half(HeroClass.Fighter, "Long Arm"))
            { Cooldown = 8f, Beats = 8, BeatSeconds = 0.5f, Reach = 3.4f, Radius = 3.8f, Damage = 16f },

            new Technique(TechniqueKind.Whirlwind, "Whirlwind", "A whirlwind of blades chases enemies and pulls them in.",
                Half(HeroClass.Barbarian, "Wild Swings"), Half(HeroClass.Fighter, "Footwork"))
            { Cooldown = 7f, Beats = 14, BeatSeconds = 0.25f, Reach = 8f, Radius = 2.2f, Damage = 14f },

            new Technique(TechniqueKind.ThousandCuts, "Thousand Cuts", "Twenty lightning-fast cuts jump from enemy to enemy.",
                Half(HeroClass.Rogue, "Keen Edge"), Half(HeroClass.Fighter, "Weapon Drill"))
            { Cooldown = 6f, Beats = 20, BeatSeconds = 0.08f, Reach = 6.5f, Damage = 26f },

            new Technique(TechniqueKind.WarDrums, "War Drums", "Three thundering beats throw enemies back and stop them in their tracks.",
                Half(HeroClass.Barbarian, "Thick Hide"), Half(HeroClass.Bard, "Sharp Notes"))
            { Cooldown = 7f, Beats = 3, BeatSeconds = 0.6f, Reach = 4f, Radius = 5f, Damage = 30f },

            new Technique(TechniqueKind.BlightedGrove, "Blighted Grove", "Cursed roots hold a whole crowd and feed its life to the party.",
                Half(HeroClass.Warlock, "Spite"), Half(HeroClass.Druid, "Deep Roots"))
            { Cooldown = 8f, Beats = 10, BeatSeconds = 0.4f, Reach = 8f, Radius = 3f, Damage = 13f, Heal = 0.015f }
        };

        /// <returns>Null for an upgrade that is not part of any technique.</returns>
        public static Technique With(Upgrade upgrade) => All.FirstOrDefault(t => t.First == upgrade || t.Second == upgrade);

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

        /// <summary>What the latest use did: damage dealt, or for a Dawn Aegis the health it restored and damage it blocked.</summary>
        public float Total;
        public float RunTotal;

        public TeamTechnique(Technique technique, int first, int second, float learnedAt)
        {
            Technique = technique;
            First = first;
            Second = second;
            LearnedAt = learnedAt;
            // Short enough that the player still remembers the card.
            Wait = 0.5f;
        }

        public bool IsActive => BeatsLeft > 0;
    }
}

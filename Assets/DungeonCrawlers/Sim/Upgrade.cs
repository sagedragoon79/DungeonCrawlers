using System;
using System.Collections.Generic;

namespace DungeonCrawlers.Sim
{
    /// <summary>One improvement a hero of a given class can take on level-up, up to <see cref="MaxLevel"/> times.</summary>
    public sealed class Upgrade
    {
        public const int MaxLevel = 5;

        public readonly HeroClass Class;
        public readonly string Name;
        public readonly string Description;

        /// <summary>Only on offer once a <see cref="Quest"/> has unlocked it.</summary>
        public bool IsQuestCard { get; private set; }
        private readonly Action<HeroStats> _apply;

        private Upgrade(HeroClass heroClass, string name, string description, Action<HeroStats> apply)
        {
            Class = heroClass;
            Name = name;
            Description = description;
            _apply = apply;
        }

        // What the card does instead for a hero whose prestige class changed the attack or ability it improves.
        private readonly List<(Func<HeroStats, bool> Fits, string Description, Action<HeroStats> Apply)> _others =
            new List<(Func<HeroStats, bool>, string, Action<HeroStats>)>();

        private Upgrade When(Func<HeroStats, bool> fits, string description, Action<HeroStats> apply)
        {
            _others.Add((fits, description, apply));
            return this;
        }

        public string DescriptionFor(HeroStats stats)
        {
            foreach (var other in _others)
                if (other.Fits(stats)) return other.Description;
            return Description;
        }

        public void ApplyTo(HeroStats stats)
        {
            foreach (var other in _others)
            {
                if (!other.Fits(stats)) continue;
                other.Apply(stats);
                return;
            }

            _apply(stats);
        }

        public static readonly IReadOnlyList<Upgrade> All = new[]
        {
            new Upgrade(HeroClass.Paladin, "Heavy Blade", "Sweep deals 25% more damage", s => s.Damage *= 1.25f),
            new Upgrade(HeroClass.Paladin, "Long Reach", "Sweep reaches further and wider", s =>
            {
                s.Range *= 1.12f;
                s.ArcDegrees = MathF.Min(360f, s.ArcDegrees + 25f);
            }),
            new Upgrade(HeroClass.Paladin, "Iron Skin", "25% more health", s => s.MaxHealth *= 1.25f),
            new Upgrade(HeroClass.Paladin, "Challenge", "Taunt lasts longer and returns sooner", s =>
            {
                s.SignatureDuration += 0.5f;
                s.SignatureCooldown *= 0.88f;
            }),

            new Upgrade(HeroClass.Ranger, "Sharp Arrows", "Arrows deal 25% more damage", s => s.Damage *= 1.25f),
            new Upgrade(HeroClass.Ranger, "Quick Draw", "Shoots 14% faster", s => s.Cooldown *= 0.88f),
            new Upgrade(HeroClass.Ranger, "Split Shot", "One more arrow per shot, each 8% weaker", s =>
            {
                s.Shots++;
                s.Damage *= 0.92f;
            }),
            new Upgrade(HeroClass.Ranger, "Arrow Storm", "Volley is wider and hits 25% harder", s =>
            {
                s.SignatureRadius *= 1.1f;
                s.SignatureDamage *= 1.25f;
            }).When(s => s.Signature == Signature.KillingShot, "Killing Shot hits 35% harder and returns sooner", s =>
            {
                s.SignatureDamage *= 1.35f;
                s.SignatureCooldown *= 0.93f;
            }),

            new Upgrade(HeroClass.Wizard, "Hot Flames", "Firebolt deals 25% more damage", s => s.Damage *= 1.25f),
            new Upgrade(HeroClass.Wizard, "Big Blast", "Arcane Nova reaches further and is 25% stronger", s =>
            {
                s.AutoRadius *= 1.1f;
                s.AutoDamage *= 1.25f;
                s.AutoSeconds *= 1.15f;
            }).When(s => s.Shot == ShotStyle.Fireball, "Fireball explodes 15% wider", s => s.BlastRadius *= 1.15f),
            new Upgrade(HeroClass.Wizard, "Quick Casting", "Casts 14% faster", s => s.Cooldown *= 0.88f)
                .When(s => s.Shot == ShotStyle.Missile, "One more Magic Missile per cast", s => s.Shots++),
            new Upgrade(HeroClass.Wizard, "Deep Freeze", "Ice Storm is wider, lasts longer and hits 10% harder", s =>
            {
                s.SignatureDamage *= 1.1f;
                s.SignatureRadius *= 1.1f;
                s.SignatureDuration += 0.4f;
            }).When(s => s.Signature == Signature.Blastnova, "Blastnova reaches further and hits 25% harder", s =>
            {
                s.SignatureDamage *= 1.25f;
                s.SignatureRadius *= 1.1f;
            }).When(s => s.Signature == Signature.TimeStop, "Time Stop reaches further, lasts longer and returns sooner", s =>
            {
                s.SignatureRadius *= 1.1f;
                s.SignatureDuration += 0.3f;
                s.SignatureCooldown *= 0.93f;
            }),

            new Upgrade(HeroClass.Cleric, "Holy Might", "Pulse deals 30% more damage", s => s.Damage *= 1.3f),
            new Upgrade(HeroClass.Cleric, "Mending", "Pulse heals 40% more", s => s.Heal *= 1.4f),
            new Upgrade(HeroClass.Cleric, "Wide Grace", "Pulse reaches 14% further", s =>
            {
                s.Radius *= 1.14f;
                s.Range *= 1.14f;
            }),
            new Upgrade(HeroClass.Cleric, "Hallowed Ground", "Sanctuary lasts longer and heals more", s =>
            {
                s.SignatureDuration += 0.8f;
                s.SignatureHeal *= 1.2f;
            }).When(s => s.Signature == Signature.Miracle, "Miracle heals 25% more and returns sooner", s =>
            {
                s.SignatureHeal *= 1.25f;
                s.SignatureCooldown *= 0.92f;
            }).When(s => s.Signature == Signature.HolyWrath, "Holy Wrath is wider and hits 25% harder", s =>
            {
                s.SignatureRadius *= 1.08f;
                s.SignatureDamage *= 1.25f;
            }),

            new Upgrade(HeroClass.Rogue, "Keen Edge", "Attacks deal 25% more damage", s => s.Damage *= 1.25f),
            new Upgrade(HeroClass.Rogue, "Quick Hands", "Attacks 14% faster", s => s.Cooldown *= 0.88f),
            new Upgrade(HeroClass.Rogue, "Weak Spots", "10% more critical hits, and they hurt more", s =>
            {
                s.CritChance += 0.1f;
                s.CritDamage += 0.15f;
            }),
            new Upgrade(HeroClass.Rogue, "Shadow Flurry", "Shadow Strike hits once more and 15% harder", s =>
            {
                s.Strikes++;
                s.SignatureDamage *= 1.15f;
            }).When(s => s.Signature == Signature.Assassinate, "Assassinate hits 30% harder and returns sooner", s =>
            {
                s.SignatureDamage *= 1.3f;
                s.SignatureCooldown *= 0.93f;
            }).When(s => s.Signature == Signature.Decoy, "Decoy lasts longer and blows up 25% harder", s =>
            {
                s.SignatureDuration += 0.5f;
                s.SignatureDamage *= 1.25f;
            }),

            new Upgrade(HeroClass.Druid, "Wild Power", "Attacks deal 25% more damage", s => s.Damage *= 1.25f),
            new Upgrade(HeroClass.Druid, "Fast Growth", "Attacks and Healing Bloom come 14% faster", s =>
            {
                s.Cooldown *= 0.88f;
                s.AutoCooldown *= 0.88f;
            }),
            new Upgrade(HeroClass.Druid, "Spreading Reach", "Attacks reach further", s =>
            {
                s.Radius *= 1.15f;
                s.Range *= 1.08f;
                s.ThrowRange *= 1.08f;
            }),
            new Upgrade(HeroClass.Druid, "Deep Roots", "Entangle is wider, longer and hits 20% harder", s =>
            {
                s.SignatureRadius *= 1.08f;
                s.SignatureDuration += 0.4f;
                s.SignatureDamage *= 1.2f;
            }),

            new Upgrade(HeroClass.Warlock, "Dark Power", "Shadow bolts deal 25% more damage", s => s.Damage *= 1.25f),
            new Upgrade(HeroClass.Warlock, "Fast Whispers", "Casts 14% faster", s => s.Cooldown *= 0.88f),
            new Upgrade(HeroClass.Warlock, "Spite", "Curses burst wider and 30% harder", s =>
            {
                s.CurseDamage *= 1.3f;
                s.CurseRadius *= 1.08f;
            }),
            new Upgrade(HeroClass.Warlock, "Soul Hunger", "Soul Drain is wider and drains 25% more", s =>
            {
                s.SignatureRadius *= 1.08f;
                s.SignatureDamage *= 1.25f;
            }).When(s => s.Signature == Signature.RaiseTheDead, "Raise the Dead calls one more skeleton, for longer", s =>
            {
                s.Raised++;
                s.SignatureDuration += 0.5f;
            }).When(s => s.Signature == Signature.SummonDemon, "Summon Demon is wider and hits 25% harder", s =>
            {
                s.SignatureRadius *= 1.08f;
                s.SignatureDamage *= 1.25f;
            }).When(s => s.Signature == Signature.Doom, "Doom is wider and hits 25% harder", s =>
            {
                s.SignatureRadius *= 1.08f;
                s.SignatureDamage *= 1.25f;
            }),

            new Upgrade(HeroClass.Barbarian, "Great Axe", "Axe deals 25% more damage", s => s.Damage *= 1.25f),
            new Upgrade(HeroClass.Barbarian, "Wild Swings", "Swings 14% faster and reaches further", s =>
            {
                s.Cooldown *= 0.88f;
                s.Range *= 1.06f;
            }),
            new Upgrade(HeroClass.Barbarian, "Thick Hide", "20% more health and more rage", s =>
            {
                s.MaxHealth *= 1.2f;
                s.Rage += 0.1f;
            }),
            new Upgrade(HeroClass.Barbarian, "Earthshaker", "Leap returns sooner and hits 25% harder", s =>
            {
                s.SignatureCooldown *= 0.9f;
                s.SignatureDamage *= 1.25f;
            }).When(s => s.Signature == Signature.Frenzy, "Frenzy lasts longer and returns sooner", s =>
            {
                s.SignatureDuration += 0.5f;
                s.SignatureCooldown *= 0.94f;
            }),

            new Upgrade(HeroClass.Fighter, "Weapon Drill", "Thrusts and throws deal 25% more damage", s => s.Damage *= 1.25f),
            new Upgrade(HeroClass.Fighter, "Footwork", "Attacks 14% faster", s => s.Cooldown *= 0.88f),
            new Upgrade(HeroClass.Fighter, "Long Arm", "Thrusts and throws reach further", s =>
            {
                s.Range *= 1.12f;
                s.ThrowRange *= 1.12f;
                s.ArcDegrees = MathF.Min(360f, s.ArcDegrees + 20f);
            }),
            new Upgrade(HeroClass.Fighter, "War Cry", "Rally is stronger and lasts longer", s =>
            {
                s.RallyHaste += 0.08f;
                s.SignatureDuration += 0.5f;
            }),

            new Upgrade(HeroClass.Bard, "Sharp Notes", "Music deals 25% more damage", s => s.Damage *= 1.25f),
            new Upgrade(HeroClass.Bard, "Quick Fingers", "Plays 14% faster", s => s.Cooldown *= 0.88f),
            new Upgrade(HeroClass.Bard, "Echo", "Music reaches one more enemy and jumps further", s =>
            {
                s.Jumps++;
                s.Radius *= 1.08f;
            }),
            new Upgrade(HeroClass.Bard, "Showstopper", "Encore saves another second and returns sooner. Songs heal 15% more", s =>
            {
                s.SignatureHeal *= 1.15f;
                s.AutoHeal *= 1.15f;
                s.EncoreSeconds += 1f;
                s.SignatureCooldown *= 0.94f;
            }).When(s => s.Signature == Signature.Rally, "War Song is stronger, lasts longer and heals 15% more", s =>
            {
                s.RallyHaste += 0.08f;
                s.SignatureDuration += 0.4f;
                s.SignatureHeal *= 1.15f;
            }).When(s => s.Signature == Signature.SirensCall, "Siren's Call reaches further, hits 25% harder and heals 15% more", s =>
            {
                s.SignatureRadius *= 1.08f;
                s.SignatureDamage *= 1.25f;
                s.SignatureHeal *= 1.15f;
            }),

            new Upgrade(HeroClass.Shaman, "Thunderstruck", "Lightning deals 25% more damage", s => s.Damage *= 1.25f),
            new Upgrade(HeroClass.Shaman, "Quick Spirits", "Lightning strikes 14% faster", s => s.Cooldown *= 0.88f),
            new Upgrade(HeroClass.Shaman, "Forked Lightning", "Lightning strikes one more enemy and jumps further", s =>
            {
                s.Jumps++;
                s.Radius *= 1.08f;
            }),
            new Upgrade(HeroClass.Shaman, "Ancient Totem", "Spirit Totem heals and hurts 20% more, for longer", s =>
            {
                s.SignatureHeal *= 1.2f;
                s.SignatureDamage *= 1.2f;
                s.SignatureDuration += 0.5f;
            }),

            // One for each class, in the order of HeroClass.
            new Upgrade(HeroClass.Paladin, "Retribution", "Enemies that bite the Paladin are struck back. 10% more health", s =>
            {
                s.Thorns += 0.4f;
                s.MaxHealth *= 1.1f;
            }) { IsQuestCard = true },
            new Upgrade(HeroClass.Ranger, "Heartseeker", "Arrows deal 15% more damage, and hit brutes and bosses even harder", s =>
            {
                s.BigEnemyDamage += 0.15f;
                s.Damage *= 1.15f;
            }) { IsQuestCard = true },
            new Upgrade(HeroClass.Wizard, "Twin Flames", "One more bolt per cast, each 14% weaker", s =>
            {
                s.Shots++;
                s.Damage *= 0.86f;
            }) { IsQuestCard = true },
            new Upgrade(HeroClass.Cleric, "Radiance", "Pulse pushes enemies back and comes 10% faster", s =>
            {
                s.Knockback += 0.2f;
                s.Cooldown /= 1.1f;
            }) { IsQuestCard = true },
            new Upgrade(HeroClass.Rogue, "Fan of Knives", "One more dagger per throw, each 14% weaker", s =>
            {
                s.Shots++;
                s.Damage *= 0.86f;
            }) { IsQuestCard = true },
            new Upgrade(HeroClass.Druid, "Heart of the Forest", "The whole party slowly regains health", s => s.PartyRegeneration += 0.4f * s.Power)
                { IsQuestCard = true },
            new Upgrade(HeroClass.Warlock, "Blood Pact", "1% of damage dealt returns as health. 5% more damage", s =>
            {
                s.LifeSteal += 0.01f;
                s.Damage *= 1.05f;
            }) { IsQuestCard = true },
            new Upgrade(HeroClass.Barbarian, "Savage Blows", "10% more critical hits, and they hurt much more", s =>
            {
                s.CritChance += 0.1f;
                s.CritDamage += 0.3f;
            }) { IsQuestCard = true },
            new Upgrade(HeroClass.Fighter, "Battle Hardened", "Takes 10% less damage and deals 10% more", s =>
            {
                s.DamageTaken *= 0.9f;
                s.Damage *= 1.1f;
            }) { IsQuestCard = true },
            new Upgrade(HeroClass.Bard, "Grand Chorus", "The whole party attacks 5% faster", s => s.PartyHaste += 0.05f)
                { IsQuestCard = true },
            new Upgrade(HeroClass.Shaman, "Ancestral Rage", "The whole party deals 4% more damage", s => s.PartyDamage += 0.04f)
                { IsQuestCard = true }
        };
    }

    /// <summary>One card on the level-up screen: an upgrade for a hero, or a gift of the patron to everyone.</summary>
    public readonly struct UpgradeChoice
    {
        /// <summary>-1 for a patron's card.</summary>
        public readonly int HeroIndex;

        /// <summary>Null for a patron's card.</summary>
        public readonly Upgrade Upgrade;

        /// <summary>Null for an upgrade.</summary>
        public readonly PatronCard PatronCard;

        /// <summary>The level it will have after taking it.</summary>
        public readonly int NextLevel;

        public UpgradeChoice(int heroIndex, Upgrade upgrade, int nextLevel)
        {
            HeroIndex = heroIndex;
            Upgrade = upgrade;
            PatronCard = null;
            NextLevel = nextLevel;
        }

        public UpgradeChoice(PatronCard patronCard, int nextLevel)
        {
            HeroIndex = -1;
            Upgrade = null;
            PatronCard = patronCard;
            NextLevel = nextLevel;
        }
    }
}

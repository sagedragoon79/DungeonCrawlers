using System;
using System.Collections.Generic;
using System.Linq;

namespace DungeonCrawlers.Sim
{
    /// <summary>
    /// A stronger form a hero class can take for good once it reaches <see cref="HeroLevels.PrestigeLevel"/>.
    /// </summary>
    public sealed class PrestigeClass
    {
        /// <summary>Written to save files, so it must never change.</summary>
        public readonly string Id;

        public readonly HeroClass Class;
        public readonly string Name;
        public readonly string Description;
        private readonly Action<HeroStats> _apply;

        /// <summary>
        /// Gives the hero a button and an automatic ability of its own, and a new kind of shot if it has one. A hero with
        /// two such classes keeps what the first one brought.
        /// </summary>
        private Action<HeroStats> _form;
        public bool BringsAbility => _form != null;

        /// <summary>The hero attacks in another way, instead of better in the same way.</summary>
        private bool _replacesAttack;

        private PrestigeClass(string id, HeroClass heroClass, string name, string description, Action<HeroStats> apply)
        {
            Id = id;
            Class = heroClass;
            Name = name;
            Description = description;
            _apply = apply;
        }

        public void ApplyTo(HeroStats stats)
        {
            _form?.Invoke(stats);
            _apply(stats);
        }

        /// <summary>Applies the two prestige classes of one hero.</summary>
        /// <param name="first">The one the hero took first. Null for a hero without any.</param>
        /// <param name="second">Null for a hero who has only one.</param>
        public static void ApplyTo(HeroStats stats, PrestigeClass first, PrestigeClass second)
        {
            Ailments ownAilments = stats.OnHit;
            (first != null && first.BringsAbility ? first : second)?._form?.Invoke(stats);
            // Always in the same order, so apart from the ability it does not matter which one came first.
            foreach (PrestigeClass prestige in All)
                if (prestige == first || prestige == second) prestige._apply(stats);
            // One of the two may trade an ailment for something else, but the other one can still need it.
            if (second != null) stats.OnHit |= ownAilments;
        }

        /// <summary>Whether one hero can take both.</summary>
        public bool GoesWith(PrestigeClass other) => other != this && !(_replacesAttack && other._replacesAttack);

        public static readonly IReadOnlyList<PrestigeClass> All = new[]
        {
            new PrestigeClass("crusader", HeroClass.Paladin, "Crusader",
                "A Burning Blade. Consecration burns enemies and heals heroes. Holy Flare weakens.", s =>
                {
                    s.OnHit |= Ailments.Burn;
                    s.Damage *= 1.3f;
                    s.DamageTaken *= 0.92f;
                    s.HolyDamage += 0.4f;
                })
                {
                    _form = s =>
                    {
                        Button(s, Signature.Consecration, 11f, 3.4f, damage: 14f, seconds: 5f, heal: 6f, ailments: Ailments.Burn);
                        Auto(s, AutoAbility.HolyFlare, 7f, 2.6f, damage: 25f, ailments: Ailments.Weaken);
                    }
                },
            new PrestigeClass("guardian", HeroClass.Paladin, "Guardian",
                "Bashes weaken. Divine Shield draws enemies in vain. The party takes 8% less damage.", s =>
                {
                    s.PartyDamageTaken = 0.92f;
                    s.DamageTaken *= 0.92f;
                    s.Damage *= 1.4f;
                    s.MaxHealth *= 1.1f;
                    s.OnHit |= Ailments.Weaken;
                    s.Knockback *= 1.3f;
                })
                {
                    _form = s =>
                    {
                        Button(s, Signature.DivineShield, 13f, 7f, seconds: 3f);
                        Auto(s, AutoAbility.LayOnHands, 10f, heal: 24f, name: "Greater Lay on Hands");
                    }
                },
            new PrestigeClass("avenger", HeroClass.Paladin, "Avenger",
                "Hits harder when hurt, and every hit heals. Day of Wrath strikes back, Rebuke throws.", s =>
                {
                    s.Thorns = 0.7f;
                    s.Rage += 0.6f;
                    s.LifeSteal = 0.02f;
                    s.DamageTaken *= 0.92f;
                    s.MaxHealth *= 1.2f;
                })
                {
                    _form = s =>
                    {
                        Button(s, Signature.DayOfWrath, 10f, 7f, damage: 30f, seconds: 4f);
                        Auto(s, AutoAbility.Rebuke, 6f, 2.6f, damage: 25f, push: 1.5f);
                    }
                },
            new PrestigeClass("monster-hunter", HeroClass.Ranger, "Monster Hunter",
                "Arrows mark and hurt big enemies more. Killing Shot. Bear Traps hold enemies close by.", s =>
                {
                    s.OnHit |= Ailments.Mark;
                    s.BigEnemyDamage = 1.6f;
                    s.Damage *= 1.1f;
                })
                {
                    _form = s =>
                    {
                        Button(s, Signature.KillingShot, 9f, reach: 9f, damage: 260f, ailments: Ailments.Mark);
                        Auto(s, AutoAbility.BearTrap, 7f, 2.4f, damage: 20f, ailments: Ailments.Hold);
                    }
                },
            new PrestigeClass("beastmaster", HeroClass.Ranger, "Beastmaster",
                "Two wolves, Call of the Pack for a crowd, and a Wolf Guard against enemies close by.", s =>
                {
                    s.Companions = 2;
                    s.Companion = CompanionType.Wolf;
                    s.CompanionDamage = 1.2f;
                })
                {
                    _form = s =>
                    {
                        Button(s, Signature.CallOfThePack, 12f, 2.8f, reach: 8f, damage: 16f, seconds: 2.5f, ailments: Ailments.Slow);
                        Auto(s, AutoAbility.WolfGuard, 6f, 2.5f, damage: 25f, push: 0.8f);
                    }
                },
            new PrestigeClass("arcane-archer", HeroClass.Ranger, "Arcane Archer",
                "Exploding arrows, a Starfall on the biggest crowd, and an Arcane Burst that throws back.", s =>
                {
                    s.BlastRadius = 1.4f;
                    s.Damage *= 1.4f;
                })
                {
                    _form = s =>
                    {
                        Button(s, Signature.Starfall, 12f, 3f, reach: 8f, damage: 20f, seconds: 2f, ailments: Ailments.Mark);
                        Auto(s, AutoAbility.ArcaneBurst, 6f, 2.6f, damage: 20f, push: 2f);
                    }
                },
            new PrestigeClass("pyromancer", HeroClass.Wizard, "Pyromancer",
                "Exploding Fireballs, a Blastnova all around, and a Flame Wave at whoever comes close.", s =>
                {
                    s.OnHit |= Ailments.Burn;
                    s.BurnPower *= 3f;
                })
                {
                    _form = s =>
                    {
                        s.Shot = ShotStyle.Fireball;
                        s.BlastRadius = 1.8f;
                        s.Damage *= 0.85f;
                        Button(s, Signature.Blastnova, 10f, 4.5f, damage: 55f);
                        Auto(s, AutoAbility.FlameWave, 5f, 3.2f, damage: 25f);
                    }
                },
            new PrestigeClass("cryomancer", HeroClass.Wizard, "Cryomancer",
                "Frostbolts slow, Blizzard freezes a wide area, and Frost Nova freezes whoever is close.", s =>
                {
                    s.OnHit = Ailments.Slow;
                    s.Damage *= 1.5f;
                })
                {
                    _form = s =>
                    {
                        s.Shot = ShotStyle.Frostbolt;
                        Button(s, Signature.Blizzard, 12f, 3.75f, reach: 7.5f, damage: 60f, seconds: 2.5f);
                        Auto(s, AutoAbility.FrostNova, 6f, 2.6f, damage: 30f, seconds: 2f);
                    }
                },
            new PrestigeClass("archmage", HeroClass.Wizard, "Archmage",
                "Magic Missiles that grow in number, Time Stop, and a far stronger Arcane Nova.", s =>
                {
                    s.Shots += 2;
                    s.Damage *= 0.6f;
                })
                {
                    _form = s =>
                    {
                        s.Shot = ShotStyle.Missile;
                        Button(s, Signature.TimeStop, 20f, 6f, seconds: 3.5f);
                        Auto(s, AutoAbility.ArcaneNova, 5f, 3.2f, damage: 80f);
                    }
                },
            new PrestigeClass("high-priest", HeroClass.Cleric, "High Priest",
                "Heals and revives better. Miracle raises the fallen, a Guardian Angel saves the dying.", s =>
                {
                    s.Heal *= 1.7f;
                    s.PartyReviveSpeed = 2.5f;
                })
                {
                    _form = s =>
                    {
                        Button(s, Signature.Miracle, 20f, heal: 45f);
                        Auto(s, AutoAbility.GuardianAngel, 20f, heal: 50f);
                    }
                },
            new PrestigeClass("war-priest", HeroClass.Cleric, "War Priest",
                "The pulse is a hammer that pushes. Holy Wrath strikes a crowd, Smite whoever is close.", s =>
                {
                    s.Damage *= 1.6f;
                    s.Radius *= 1.2f;
                    s.Range *= 1.2f;
                    s.Knockback = 0.6f;
                })
                {
                    _form = s =>
                    {
                        Button(s, Signature.HolyWrath, 11f, 3f, reach: 7.5f, damage: 80f, ailments: Ailments.Weaken);
                        Auto(s, AutoAbility.Smite, 6f, 2.8f, damage: 30f, ailments: Ailments.Weaken);
                    }
                },
            new PrestigeClass("oracle", HeroClass.Cleric, "Oracle",
                "The pulse slows. Hallowed Sanctuary halves damage, Foresight softens blows for everyone.", s =>
                {
                    s.OnHit |= Ailments.Slow;
                    s.SanctuaryDamageTaken = 0.5f;
                    s.Heal *= 1.2f;
                })
                {
                    _form = s =>
                    {
                        Button(s, Signature.Sanctuary, 13f, 3.4f, seconds: 5f, heal: 7f, name: "Hallowed Sanctuary");
                        Auto(s, AutoAbility.Foresight, 14f, seconds: 3f);
                    }
                },
            new PrestigeClass("assassin", HeroClass.Rogue, "Assassin",
                "Deadlier critical hits, Assassinate for the strongest enemy, and a sure Backstab.", s =>
                {
                    s.CritChance += 0.12f;
                    s.CritDamage += 1f;
                })
                {
                    _form = s =>
                    {
                        Button(s, Signature.Assassinate, 9f, reach: 7f, damage: 260f);
                        Auto(s, AutoAbility.Backstab, 4f, 2.4f, damage: 60f);
                    }
                },
            new PrestigeClass("shadowdancer", HeroClass.Rogue, "Shadowdancer",
                "Daggers pass through enemies. Shadow Dance strikes ten times, Shadowstep all around.", s =>
                {
                    s.Pierce += 1;
                    s.SignatureCooldown *= 0.85f;
                })
                {
                    _form = s =>
                    {
                        Button(s, Signature.ShadowStrike, 10f, 2.2f, reach: 7f, damage: 60f, name: "Shadow Dance");
                        s.Strikes = 10;
                        Auto(s, AutoAbility.Shadowstep, 5f, 2.5f, damage: 40f);
                    }
                },
            new PrestigeClass("trickster", HeroClass.Rogue, "Trickster",
                "A fan of slowing daggers, a Decoy that enemies run after, and Flash Powder that stuns.", s =>
                {
                    s.Shots += 2;
                    s.Damage *= 0.6f;
                    s.OnHit |= Ailments.Slow;
                })
                {
                    _form = s =>
                    {
                        Button(s, Signature.Decoy, 13f, 3f, reach: 6f, damage: 80f, seconds: 3f);
                        Auto(s, AutoAbility.FlashPowder, 8f, 2.5f, damage: 10f, seconds: 1.5f);
                    }
                },
            new PrestigeClass("shapeshifter", HeroClass.Druid, "Shapeshifter",
                "A bear with twice the health. Its Roar draws enemies, and Regrowth heals its wounds.", s =>
                {
                    s.Attack = AttackStyle.Sweep;
                    s.ThrowRange = s.Range;
                    s.PatchDamage = 0.2f;
                    s.Damage *= 4.3f;
                    s.Cooldown *= 0.7f;
                    s.Range = 3.2f;
                    s.ArcDegrees = 200f;
                    s.Knockback = 0.6f;
                    s.MaxHealth *= 2f;
                })
                {
                    _replacesAttack = true,
                    _form = s =>
                    {
                        Button(s, Signature.Roar, 12f, 6f, damage: 20f, seconds: 3f, heal: 15f);
                        Auto(s, AutoAbility.Regrowth, 9f, heal: 60f);
                    }
                },
            new PrestigeClass("stormcaller", HeroClass.Druid, "Stormcaller",
                "Jumping lightning, a Tempest whose rain heals the party, and a Thunderclap close by.", s =>
                {
                    s.Attack = AttackStyle.Lightning;
                    s.Damage *= 3.7f;
                    s.Radius = 2.8f;
                    s.Jumps = 4;
                    s.OnHit = Ailments.None;
                })
                {
                    _replacesAttack = true,
                    _form = s =>
                    {
                        Button(s, Signature.Tempest, 12f, 3f, reach: 8f, damage: 16f, seconds: 3.5f, heal: 25f, ailments: Ailments.Slow);
                        Auto(s, AutoAbility.Thunderclap, 6f, 2.7f, damage: 30f, push: 1.5f);
                    }
                },
            new PrestigeClass("grove-keeper", HeroClass.Druid, "Grove Keeper",
                "Wider thorns, an Ancient Grove that heals and roots, and a Great Bloom. Faster revives.", s =>
                {
                    s.PartyRegeneration = 0.8f;
                    s.PartyReviveSpeed = 1.25f;
                    s.Radius *= 1.25f;
                })
                {
                    _form = s =>
                    {
                        Button(s, Signature.AncientGrove, 13f, 3.4f, reach: 6f, damage: 10f, seconds: 4f, heal: 6f, ailments: Ailments.Hold);
                        Auto(s, AutoAbility.HealingBloom, 8f, heal: 16f, name: "Great Bloom");
                    }
                },
            new PrestigeClass("necromancer", HeroClass.Warlock, "Necromancer",
                "Two skeletons, more when you Raise the Dead, and Bone Spikes that hold enemies close by.", s =>
                {
                    s.Companions = 2;
                    s.Companion = CompanionType.Skeleton;
                    s.CompanionDamage = 0.6f;
                })
                {
                    _form = s =>
                    {
                        Button(s, Signature.RaiseTheDead, 15f, 5f, seconds: 8f);
                        s.Raised = 4;
                        Auto(s, AutoAbility.BoneSpikes, 7f, 2.6f, damage: 25f, ailments: Ailments.Hold);
                    }
                },
            new PrestigeClass("demonologist", HeroClass.Warlock, "Demonologist",
                "Exploding, burning bolts. Summon Demon crushes a crowd, Hellfire burns all around.", s =>
                {
                    s.BlastRadius = 1.6f;
                    s.Damage *= 1.3f;
                    s.OnHit |= Ailments.Burn;
                })
                {
                    _form = s =>
                    {
                        Button(s, Signature.SummonDemon, 12f, 3f, reach: 7.5f, damage: 90f, ailments: Ailments.Burn);
                        Auto(s, AutoAbility.Hellfire, 6f, 2.7f, damage: 25f, ailments: Ailments.Burn);
                    }
                },
            new PrestigeClass("hexer", HeroClass.Warlock, "Hexer",
                "Curses spread. Doom curses and marks everyone far around, Hex whoever comes close.", s =>
                {
                    s.CurseSpreads = true;
                    s.CurseDamage *= 1.15f;
                    s.CurseRadius *= 1.15f;
                })
                {
                    _form = s =>
                    {
                        Button(s, Signature.Doom, 12f, 6.5f, damage: 25f, ailments: Ailments.Curse | Ailments.Mark);
                        Auto(s, AutoAbility.Hex, 6f, 2.7f, damage: 15f, ailments: Ailments.Curse | Ailments.Weaken);
                    }
                },
            new PrestigeClass("berserker", HeroClass.Barbarian, "Berserker",
                "A faster axe and twice the rage, but less health. Frenzy, and Bloodlust when hurt.", s =>
                {
                    s.Cooldown *= 0.85f;
                    s.Rage *= 2f;
                    s.MaxHealth *= 0.9f;
                })
                {
                    _form = s =>
                    {
                        Button(s, Signature.Frenzy, 12f, seconds: 5f);
                        Auto(s, AutoAbility.Bloodlust, 5f, 3f, damage: 60f);
                    }
                },
            new PrestigeClass("juggernaut", HeroClass.Barbarian, "Juggernaut",
                "Takes 20% less damage. Hits weaken, Leap ends in a drawing shout. Unstoppable when hurt.", s =>
                {
                    s.DamageTaken *= 0.8f;
                    s.OnHit |= Ailments.Weaken;
                })
                {
                    _form = s =>
                    {
                        Button(s, Signature.Leap, 11f, 3.4f, reach: 7f, damage: 78f, seconds: 0.35f, heal: 1.5f);
                        s.ShoutSeconds = 3.5f;
                        Auto(s, AutoAbility.Unstoppable, 12f, seconds: 5f);
                    }
                },
            new PrestigeClass("blood-reaver", HeroClass.Barbarian, "Blood Reaver",
                "Every wound the axe deals heals. Crimson Leap and Blood Nova drain whoever they hit.", s =>
                {
                    s.LifeSteal = 0.04f;
                    s.Damage *= 1.15f;
                })
                {
                    _form = s =>
                    {
                        Button(s, Signature.Leap, 11f, 3f, reach: 7f, damage: 60f, seconds: 0.35f, heal: 4f, name: "Crimson Leap");
                        Auto(s, AutoAbility.BloodNova, 7f, 2.8f, damage: 25f, heal: 2f);
                    }
                },
            new PrestigeClass("blademaster", HeroClass.Fighter, "Blademaster",
                "Swings all around, 10% faster. A longer Rally, and a Blade Storm when enemies are close.", s =>
                {
                    s.ArcDegrees = 360f;
                    s.Cooldown /= 1.1f;
                    s.Range *= 1.1f;
                })
                {
                    _form = s =>
                    {
                        Button(s, Signature.Rally, 14f, 8f, seconds: 7f);
                        Auto(s, AutoAbility.BladeStorm, 7f, 2.8f, damage: 12f);
                        s.AutoSpins = 2;
                    }
                },
            new PrestigeClass("dragoon", HeroClass.Fighter, "Dragoon",
                "Two far-flying spears. Dragon Leap lands in a whirl of the spear, Spear Sweep throws back.", s =>
                {
                    s.Shots++;
                    s.ThrowRange += 1.5f;
                    s.Pierce += 2;
                    s.Damage *= 1.5f;
                    s.MaxHealth *= 1.15f;
                    s.DamageTaken *= 0.8f;
                })
                {
                    _form = s =>
                    {
                        Button(s, Signature.Leap, 11f, 3f, reach: 8f, damage: 80f, seconds: 0.4f, heal: 1f, name: "Dragon Leap");
                        s.SignatureSpins = 2;
                        Auto(s, AutoAbility.SpearSweep, 6f, 2.6f, damage: 25f, push: 2f);
                    }
                },
            new PrestigeClass("knight", HeroClass.Fighter, "Knight",
                "Much tougher. Shield Wall draws enemies and protects all, Hold the Line whoever is hurt.", s =>
                {
                    s.Damage *= 1.4f;
                    s.MaxHealth *= 1.3f;
                    s.DamageTaken *= 0.75f;
                })
                {
                    _form = s =>
                    {
                        Button(s, Signature.ShieldWall, 12f, 7f, seconds: 3.5f);
                        Auto(s, AutoAbility.HoldTheLine, 10f, seconds: 4f);
                    }
                },
            new PrestigeClass("skald", HeroClass.Bard, "Skald",
                "Everyone attacks 20% faster. War Song: far faster still. Battle Shout weakens.", s =>
                {
                    s.PartyHaste = 0.2f;
                    s.Damage *= 1.1f;
                })
                {
                    _form = s =>
                    {
                        Button(s, Signature.Rally, 14f, 8f, seconds: 6f, heal: 20f, name: "War Song");
                        s.RallyHaste = 0.5f;
                        Auto(s, AutoAbility.BattleShout, 7f, 3.2f, damage: 20f, ailments: Ailments.Weaken);
                    }
                },
            new PrestigeClass("virtuoso", HeroClass.Bard, "Virtuoso",
                "Faster music that jumps on. Grand Encore saves nine seconds, Soothing Song comes sooner.", s =>
                {
                    s.Damage *= 1.1f;
                    s.Cooldown *= 0.9f;
                    s.Jumps++;
                })
                {
                    _form = s =>
                    {
                        Button(s, Signature.Encore, 12f, heal: 8f, name: "Grand Encore");
                        s.EncoreSeconds = 9f;
                        Auto(s, AutoAbility.SoothingSong, 9f, heal: 20f);
                    }
                },
            new PrestigeClass("siren", HeroClass.Bard, "Siren",
                "Slowing music. Siren's Call pulls a crowd together, Lullaby puts enemies to sleep.", s =>
                {
                    s.OnHit |= Ailments.Slow;
                    s.Damage *= 1.2f;
                    s.Jumps++;
                })
                {
                    _form = s =>
                    {
                        Button(s, Signature.SirensCall, 12f, 3.6f, reach: 8f, damage: 40f, heal: 20f, ailments: Ailments.Hold, push: -2.5f);
                        Auto(s, AutoAbility.Lullaby, 9f, 2.8f, seconds: 2f);
                    }
                },
            new PrestigeClass("spiritwalker", HeroClass.Shaman, "Spiritwalker",
                "Lightning mends too. A Greater Spirit Totem, and a Spirit Link for the most hurt hero.", s =>
                {
                    s.LightningHeal = 1.2f;
                    s.PartyReviveSpeed = 1.75f;
                })
                {
                    _form = s =>
                    {
                        Button(s, Signature.SpiritTotem, 15f, 3.2f, damage: 8f, seconds: 7f, heal: 5.5f, name: "Greater Spirit Totem");
                        Auto(s, AutoAbility.SpiritLink, 12f, heal: 18f);
                    }
                },
            new PrestigeClass("elementalist", HeroClass.Shaman, "Elementalist",
                "Stronger lightning that jumps twice more. Fire Totem and Lava Burst set enemies alight.", s =>
                {
                    s.Damage *= 1.35f;
                    s.Jumps += 2;
                })
                {
                    _form = s =>
                    {
                        Button(s, Signature.SpiritTotem, 15f, 3.4f, damage: 14f, seconds: 7f, heal: 4.3f, name: "Fire Totem");
                        s.TotemAilments = Ailments.Burn;
                        Auto(s, AutoAbility.LavaBurst, 6f, 2.8f, damage: 30f, ailments: Ailments.Burn);
                    }
                },
            new PrestigeClass("earthbinder", HeroClass.Shaman, "Earthbinder",
                "Lightning slows. Earth Totem holds enemies in place, Stone Spikes hurt and slow.", s =>
                {
                    s.OnHit |= Ailments.Slow;
                    s.Damage *= 1.1f;
                })
                {
                    _form = s =>
                    {
                        Button(s, Signature.SpiritTotem, 14f, 4.2f, damage: 12f, seconds: 7f, heal: 4.5f, name: "Earth Totem");
                        s.TotemAilments = Ailments.Hold;
                        Auto(s, AutoAbility.StoneSpikes, 6f, 2.8f, damage: 30f, ailments: Ailments.Slow);
                    }
                }
        };

        /// <summary>Gives a hero another button, with nothing left of the old one.</summary>
        private static void Button(HeroStats s, Signature signature, float cooldown, float radius = 0f, float reach = 0f, float damage = 0f,
            float seconds = 0f, float heal = 0f, Ailments ailments = Ailments.None, float push = 0f, string name = null)
        {
            s.Signature = signature;
            s.SignatureName = name;
            s.SignatureCooldown = cooldown;
            s.SignatureRadius = radius;
            s.SignatureReach = reach;
            s.SignatureDamage = damage;
            s.SignatureDuration = seconds;
            s.SignatureHeal = heal;
            s.SignatureAilments = ailments;
            s.SignaturePush = push;
        }

        /// <summary>Gives a hero another automatic ability, with nothing left of the old one.</summary>
        private static void Auto(HeroStats s, AutoAbility ability, float cooldown, float radius = 0f, float damage = 0f, float seconds = 0f,
            float heal = 0f, Ailments ailments = Ailments.None, float push = 0f, string name = null)
        {
            s.Auto = ability;
            s.AutoName = name;
            s.AutoCooldown = cooldown;
            s.AutoRadius = radius;
            s.AutoDamage = damage;
            s.AutoSeconds = seconds;
            s.AutoHeal = heal;
            s.AutoAilments = ailments;
            s.AutoPush = push;
        }

        public static IReadOnlyList<PrestigeClass> For(HeroClass heroClass) =>
            All.Where(p => p.Class == heroClass).ToArray();

        /// <returns>Null when there is no such prestige class.</returns>
        public static PrestigeClass Find(string id) => All.FirstOrDefault(p => p.Id == id);
    }
}

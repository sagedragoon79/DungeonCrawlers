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
        /// Gives the hero a signature ability of its own, and a new kind of shot if it has one. A hero with two such
        /// classes keeps what the first one brought.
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
                "Holy strikes set enemies on fire and hit the undead much harder.", s =>
                {
                    s.OnHit |= Ailments.Burn;
                    s.Damage *= 1.45f;
                    s.HolyDamage += 0.4f;
                }),
            new PrestigeClass("guardian", HeroClass.Paladin, "Guardian",
                "The whole party takes 15% less damage. Much more health.", s =>
                {
                    s.PartyDamageTaken = 0.85f;
                    s.MaxHealth *= 1.25f;
                    s.SignatureDuration += 0.5f;
                }),
            new PrestigeClass("avenger", HeroClass.Paladin, "Avenger",
                "Enemies that bite the Avenger are struck back. Taunt returns sooner.", s =>
                {
                    s.Thorns = 1f;
                    s.Damage *= 1.15f;
                    s.MaxHealth *= 1.2f;
                    s.SignatureCooldown *= 0.75f;
                }),
            new PrestigeClass("monster-hunter", HeroClass.Ranger, "Monster Hunter",
                "Arrows mark enemies and deal 60% more damage to brutes and bosses.", s =>
                {
                    s.OnHit |= Ailments.Mark;
                    s.BigEnemyDamage = 1.6f;
                    s.Damage *= 1.15f;
                }),
            new PrestigeClass("beastmaster", HeroClass.Ranger, "Beastmaster",
                "Two wolves hunt beside the party.", s =>
                {
                    s.Companions = 2;
                    s.Companion = CompanionType.Wolf;
                    s.CompanionDamage = 1.2f;
                }),
            new PrestigeClass("arcane-archer", HeroClass.Ranger, "Arcane Archer",
                "Arrows explode when they hit, hurting everything nearby.", s =>
                {
                    s.BlastRadius = 1.4f;
                    s.Damage *= 1.5f;
                }),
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
                        SetSignature(s, Signature.Blastnova, 10f, 4.5f, 55f);
                        SetNova(s, NovaStyle.Flame, 5f, 3.2f, 25f);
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
                        SetSignature(s, Signature.Blizzard, 12f, 3.75f, 60f, 2.5f);
                        SetNova(s, NovaStyle.Frost, 6f, 2.6f, 30f, 2f);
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
                        SetSignature(s, Signature.TimeStop, 20f, 6f, 0f, 3.5f);
                        SetNova(s, NovaStyle.Arcane, 5f, 3.2f, 80f);
                    }
                },
            new PrestigeClass("high-priest", HeroClass.Cleric, "High Priest",
                "Heals 60% more and revives fallen heroes 2.5 times as fast.", s =>
                {
                    s.Heal *= 1.6f;
                    s.SignatureHeal *= 1.6f;
                    s.PartyReviveSpeed = 2.5f;
                }),
            new PrestigeClass("war-priest", HeroClass.Cleric, "War Priest",
                "The pulse hits 70% harder, reaches further and pushes enemies back.", s =>
                {
                    s.Damage *= 1.7f;
                    s.Radius *= 1.2f;
                    s.Range *= 1.2f;
                    s.Knockback = 0.6f;
                }),
            new PrestigeClass("oracle", HeroClass.Cleric, "Oracle",
                "Heroes in a Sanctuary take half damage. It is wider and returns sooner.", s =>
                {
                    s.SanctuaryDamageTaken = 0.5f;
                    s.SignatureRadius *= 1.3f;
                    s.SignatureCooldown *= 0.8f;
                }),
            new PrestigeClass("assassin", HeroClass.Rogue, "Assassin",
                "Critical hits come more often and deal far more damage.", s =>
                {
                    s.CritChance += 0.12f;
                    s.CritDamage += 1f;
                }),
            new PrestigeClass("shadowdancer", HeroClass.Rogue, "Shadowdancer",
                "Shadow Strike hits four more times and returns 25% sooner.", s =>
                {
                    s.Strikes += 4;
                    s.SignatureCooldown *= 0.75f;
                }),
            new PrestigeClass("trickster", HeroClass.Rogue, "Trickster",
                "Throws a fan of three daggers that slow enemies.", s =>
                {
                    s.Shots += 2;
                    s.Damage *= 0.6f;
                    s.OnHit |= Ailments.Slow;
                }),
            new PrestigeClass("shapeshifter", HeroClass.Druid, "Shapeshifter",
                "A bear with heavy claws and twice the health. Its Roar draws enemies to it.", s =>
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
                    SetSignature(s, Signature.Roar, 12f, 6f, 20f, 3f);
                    s.SignatureHeal = 15f;
                }) { _replacesAttack = true },
            new PrestigeClass("stormcaller", HeroClass.Druid, "Stormcaller",
                "Calls lightning that jumps between enemies instead of growing thorns.", s =>
                {
                    s.Attack = AttackStyle.Lightning;
                    s.Damage *= 4f;
                    s.Radius = 2.8f;
                    s.Jumps = 4;
                    s.OnHit = Ailments.None;
                }) { _replacesAttack = true },
            new PrestigeClass("grove-keeper", HeroClass.Druid, "Grove Keeper",
                "Heroes slowly regain health and revive 25% faster. Thorns spread wider.", s =>
                {
                    s.PartyRegeneration = 1.2f;
                    s.PartyReviveSpeed = 1.25f;
                    s.Radius *= 1.25f;
                }),
            new PrestigeClass("necromancer", HeroClass.Warlock, "Necromancer",
                "Two raised skeletons fight for the party.", s =>
                {
                    s.Companions = 2;
                    s.Companion = CompanionType.Skeleton;
                    s.CompanionDamage = 0.6f;
                }),
            new PrestigeClass("demonologist", HeroClass.Warlock, "Demonologist",
                "Shadow bolts explode and set enemies on fire.", s =>
                {
                    s.BlastRadius = 1.6f;
                    s.Damage *= 1.4f;
                    s.OnHit |= Ailments.Burn;
                }),
            new PrestigeClass("hexer", HeroClass.Warlock, "Hexer",
                "Bursting curses spread to everyone they hit, and burst 20% harder.", s =>
                {
                    s.CurseSpreads = true;
                    s.CurseDamage *= 1.2f;
                    s.CurseRadius *= 1.15f;
                }),
            new PrestigeClass("berserker", HeroClass.Barbarian, "Berserker",
                "Attacks 25% faster and rages twice as hard, but has less health.", s =>
                {
                    s.Cooldown *= 0.8f;
                    s.Rage *= 2f;
                    s.MaxHealth *= 0.9f;
                }),
            new PrestigeClass("juggernaut", HeroClass.Barbarian, "Juggernaut",
                "Takes 30% less damage. Leap ends in a shout that draws enemies and weakens them.", s =>
                {
                    s.DamageTaken *= 0.7f;
                    s.ShoutSeconds = 3.5f;
                    s.SignatureRadius *= 1.25f;
                    s.SignatureDamage *= 1.3f;
                }),
            new PrestigeClass("blood-reaver", HeroClass.Barbarian, "Blood Reaver",
                "Regains health from every wound the axe deals, and hits harder.", s =>
                {
                    s.LifeSteal = 0.05f;
                    s.Damage *= 1.2f;
                }),
            new PrestigeClass("warlord", HeroClass.Fighter, "Warlord",
                "The whole party deals 12% more damage. Rally lasts longer.", s =>
                {
                    s.PartyDamage = 1.12f;
                    s.SignatureDuration += 2f;
                }),
            new PrestigeClass("blademaster", HeroClass.Fighter, "Blademaster",
                "Every swing hits all around and comes 20% faster.", s =>
                {
                    s.ArcDegrees = 360f;
                    s.Cooldown /= 1.2f;
                    s.Range *= 1.1f;
                }),
            new PrestigeClass("dragoon", HeroClass.Fighter, "Dragoon",
                "Throws two spears at once, further and through more enemies.", s =>
                {
                    s.Shots++;
                    s.ThrowRange += 1.5f;
                    s.Pierce += 2;
                    s.Damage *= 1.15f;
                }),
            new PrestigeClass("knight", HeroClass.Fighter, "Knight",
                "Shield Wall draws enemies and protects everyone. Much tougher.", s =>
                {
                    s.MaxHealth *= 1.4f;
                    s.DamageTaken *= 0.8f;
                    s.Damage *= 1.15f;
                }) { _form = s => SetSignature(s, Signature.ShieldWall, 12f, 7f, 0f, 3.5f) },
            new PrestigeClass("skald", HeroClass.Bard, "Skald",
                "War songs make the whole party attack 25% faster instead of 10%.",
                s => s.PartyHaste = 0.25f),
            new PrestigeClass("virtuoso", HeroClass.Bard, "Virtuoso",
                "Encore saves four more seconds and returns 30% sooner. Music hits 20% harder.", s =>
                {
                    s.EncoreSeconds += 4f;
                    s.SignatureCooldown *= 0.7f;
                    s.Damage *= 1.2f;
                }),
            new PrestigeClass("siren", HeroClass.Bard, "Siren",
                "Music slows enemies, hits 20% harder and reaches one more of them.", s =>
                {
                    s.OnHit |= Ailments.Slow;
                    s.Damage *= 1.2f;
                    s.Jumps++;
                }),
            new PrestigeClass("spiritwalker", HeroClass.Shaman, "Spiritwalker",
                "Lightning also mends the most hurt hero. Spirit Totem heals 25% more.", s =>
                {
                    s.LightningHeal = 1.5f;
                    s.SignatureHeal *= 1.25f;
                    s.PartyReviveSpeed = 1.75f;
                }),
            new PrestigeClass("elementalist", HeroClass.Shaman, "Elementalist",
                "Lightning hits 40% harder and jumps twice more. Spirit Totem sets enemies on fire.", s =>
                {
                    s.Damage *= 1.4f;
                    s.Jumps += 2;
                    s.TotemAilments |= Ailments.Burn;
                }),
            new PrestigeClass("earthbinder", HeroClass.Shaman, "Earthbinder",
                "Lightning slows enemies. Spirit Totem is wider and holds them in place.", s =>
                {
                    s.OnHit |= Ailments.Slow;
                    s.TotemAilments |= Ailments.Hold;
                    s.SignatureRadius *= 1.3f;
                    s.SignatureDamage *= 1.5f;
                })
        };

        private static void SetSignature(HeroStats s, Signature signature, float cooldown, float radius, float damage, float duration = 0f)
        {
            s.Signature = signature;
            s.SignatureCooldown = cooldown;
            s.SignatureRadius = radius;
            s.SignatureDamage = damage;
            s.SignatureDuration = duration;
        }

        private static void SetNova(HeroStats s, NovaStyle nova, float cooldown, float radius, float damage, float seconds = 0f)
        {
            s.Nova = nova;
            s.NovaCooldown = cooldown;
            s.NovaRadius = radius;
            s.NovaDamage = damage;
            s.NovaSeconds = seconds;
        }

        public static IReadOnlyList<PrestigeClass> For(HeroClass heroClass) =>
            All.Where(p => p.Class == heroClass).ToArray();

        /// <returns>Null when there is no such prestige class.</returns>
        public static PrestigeClass Find(string id) => All.FirstOrDefault(p => p.Id == id);
    }
}

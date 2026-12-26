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
        private readonly Action<HeroStats> _apply;

        private Upgrade(HeroClass heroClass, string name, string description, Action<HeroStats> apply)
        {
            Class = heroClass;
            Name = name;
            Description = description;
            _apply = apply;
        }

        public void ApplyTo(HeroStats stats) => _apply(stats);

        public static readonly IReadOnlyList<Upgrade> All = new[]
        {
            new Upgrade(HeroClass.Knight, "Heavy Blade", "Sweep deals 25% more damage", s => s.Damage *= 1.25f),
            new Upgrade(HeroClass.Knight, "Long Reach", "Sweep reaches further and wider", s =>
            {
                s.Range *= 1.12f;
                s.ArcDegrees = MathF.Min(360f, s.ArcDegrees + 25f);
            }),
            new Upgrade(HeroClass.Knight, "Iron Skin", "25% more health", s => s.MaxHealth *= 1.25f),
            new Upgrade(HeroClass.Knight, "Challenge", "Taunt lasts longer and returns sooner", s =>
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
            }),

            new Upgrade(HeroClass.Wizard, "Hot Flames", "Firebolt deals 25% more damage", s => s.Damage *= 1.25f),
            new Upgrade(HeroClass.Wizard, "Big Blast", "Firebolt explodes 15% wider", s => s.Radius *= 1.15f),
            new Upgrade(HeroClass.Wizard, "Quick Casting", "Casts 14% faster", s => s.Cooldown *= 0.88f),
            new Upgrade(HeroClass.Wizard, "Deep Freeze", "Frost Nova is wider and lasts longer", s =>
            {
                s.SignatureRadius *= 1.1f;
                s.SignatureDuration += 0.4f;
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
            })
        };
    }

    /// <summary>One card on the level-up screen.</summary>
    public readonly struct UpgradeChoice
    {
        public readonly int HeroIndex;
        public readonly Upgrade Upgrade;

        /// <summary>The level the hero will have after taking it.</summary>
        public readonly int NextLevel;

        public UpgradeChoice(int heroIndex, Upgrade upgrade, int nextLevel)
        {
            HeroIndex = heroIndex;
            Upgrade = upgrade;
            NextLevel = nextLevel;
        }
    }
}

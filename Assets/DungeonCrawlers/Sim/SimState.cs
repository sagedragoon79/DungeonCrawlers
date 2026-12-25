using System.Numerics;

namespace DungeonCrawlers.Sim
{
    public sealed class Hero
    {
        public readonly HeroClass Class;
        public readonly HeroStats Stats;

        public Vector2 Position;
        public Vector2 PreviousPosition;
        public float Health;
        public float Cooldown;
        public bool IsDown;

        /// <summary>0 when nobody is helping, 1 when the hero stands back up.</summary>
        public float ReviveProgress;

        public Hero(HeroClass heroClass, HeroStats stats)
        {
            Class = heroClass;
            Stats = stats;
            Health = stats.MaxHealth;
        }
    }

    public struct Enemy
    {
        /// <summary>Unique for the whole run, so a view can tell a new enemy from the one it replaced.</summary>
        public int Id;
        public Vector2 Position;
        public Vector2 PreviousPosition;
        public float Health;
        public float Speed;
        public float Damage;
        public float AttackCooldown;
    }

    public struct Projectile
    {
        public int Id;
        public HeroClass Source;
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

    public enum SimEventType
    {
        KnightSweep,
        WizardExplosion,
        ClericPulse,
        EnemyHit,
        EnemyDied,
        HeroHurt,
        HeroDowned,
        HeroRevived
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

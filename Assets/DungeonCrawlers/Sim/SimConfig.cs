using System.Numerics;

namespace DungeonCrawlers.Sim
{
    /// <summary>Stats for one hero class. Distances are world units, times are seconds.</summary>
    public sealed class HeroStats
    {
        public float MaxHealth;
        public float Damage;
        public float Cooldown;

        /// <summary>How far away an enemy can be for this hero to start an attack.</summary>
        public float Range;

        /// <summary>Blast radius for the Wizard, pulse radius for the Cleric.</summary>
        public float Radius;

        public float ProjectileSpeed;

        /// <summary>How many enemies one projectile can hit before it disappears.</summary>
        public int Pierce = 1;

        /// <summary>Full width of the Knight's sweep, in degrees.</summary>
        public float ArcDegrees;

        public float Knockback;

        /// <summary>Health restored to each hero inside the Cleric's pulse.</summary>
        public float Heal;

        /// <summary>Projectiles per shot, fanned out around the target.</summary>
        public int Shots = 1;

        public float SignatureCooldown;
        public float SignatureRadius;
        public float SignatureDuration;

        /// <summary>Damage of the Frost Nova, or of each wave of arrows in a Volley.</summary>
        public float SignatureDamage;

        /// <summary>Health per second for each hero standing in a Sanctuary.</summary>
        public float SignatureHeal;

        /// <summary>Everything the hero does to enemies or allies gets this much stronger.</summary>
        public void ScalePower(float factor)
        {
            Damage *= factor;
            Heal *= factor;
            SignatureDamage *= factor;
            SignatureHeal *= factor;
        }

        public void ScaleHealth(float factor) => MaxHealth *= factor;

        /// <summary>Upgrades change one hero's own copy, never the shared starting numbers.</summary>
        public HeroStats Clone() => (HeroStats)MemberwiseClone();
    }

    public sealed class EnemyStats
    {
        public float Health;
        public float Speed;
        public float Damage;
        public float Radius;
        public float AttackCooldown = 1f;

        /// <summary>Above zero, the enemy stops at this distance and shoots instead of biting.</summary>
        public float ShootRange;

        /// <summary>Share of any push the enemy feels.</summary>
        public float KnockbackTaken = 1f;

        public int Experience;
        public bool IsUndead;
    }

    public readonly struct SpawnRule
    {
        public readonly EnemyType Type;
        public readonly int FromWave;
        public readonly float Weight;

        public SpawnRule(EnemyType type, int fromWave, float weight)
        {
            Type = type;
            FromWave = fromWave;
            Weight = weight;
        }
    }

    /// <summary>Every tunable number in the game's combat, except the upgrades in <see cref="Upgrade"/>.</summary>
    public sealed class SimConfig
    {
        /// <summary>The room is centred on the origin.</summary>
        public Vector2 RoomHalfSize = new Vector2(20f, 13f);

        public float PartySpeed = 4.2f;

        /// <summary>Single file moves faster, in exchange for leaving everyone exposed.</summary>
        public float SnakeSpeedBonus = 1.15f;
        public float HeroSpeed = 6.5f;
        public float HeroRadius = 0.35f;

        /// <summary>
        /// Slot offsets with the party facing +X, indexed by hero: Knight, Ranger, Wizard, Cleric.
        /// </summary>
        public Vector2[] DiamondSlots =
        {
            new Vector2(0.95f, 0f),
            new Vector2(0f, 0.85f),
            new Vector2(-0.95f, 0f),
            new Vector2(0f, -0.85f)
        };

        public Vector2[] SquareSlots =
        {
            new Vector2(0.65f, 0.65f),
            new Vector2(-0.65f, 0.65f),
            new Vector2(-0.65f, -0.65f),
            new Vector2(0.65f, -0.65f)
        };

        /// <summary>Distance along the path between heroes walking in single file.</summary>
        public float SnakeSpacing = 0.95f;

        /// <summary>Enemies inside this distance decide which way the formation faces.</summary>
        public float ThreatRadius = 5f;

        /// <summary>How fast the formation turns, in radians per second.</summary>
        public float TurnSpeed = 5f;

        public float ReviveRadius = 2f;
        public float ReviveSeconds = 3f;
        public float ReviveHealthFraction = 0.5f;

        public int MaxEnemies = 200;

        /// <summary>Multiplies every enemy's health. 1 is the intended difficulty.</summary>
        public float EnemyHealthScale = 1f;

        /// <summary>Multiplies all damage heroes take. 1 is the intended difficulty.</summary>
        public float EnemyDamageScale = 1f;

        /// <summary>Enemies never appear closer to the party than this.</summary>
        public float MinSpawnDistance = 9f;

        public float WaveSeconds = 20f;
        public float FirstWaveSpawnsPerSecond = 1.6f;
        public float SpawnsPerSecondPerWave = 0.55f;
        public float EnemyHealthGrowthPerWave = 0.07f;
        public float EnemyDamageGrowthPerWave = 0.05f;
        public float EnemySpeedGrowthPerWave = 0.03f;

        /// <summary>Enemies never get faster than this, so the party can always outrun them.</summary>
        public float MaxEnemySpeed = 3.8f;

        /// <summary>The boss arrives at this time. Defeating it wins the run.</summary>
        public float BossSeconds = 180f;

        /// <summary>Other enemies keep coming during the boss fight, at this share of the usual rate.</summary>
        public float SpawnShareDuringBoss = 0.4f;

        public float BossActionSeconds = 3f;
        public float BossWarningSeconds = 0.9f;
        public float BossChargeSpeed = 10f;
        public float BossChargeSeconds = 0.7f;
        public float BossChargeDamage = 30f;
        public int BossBurstShots = 16;
        public float BossShotDamage = 10f;
        public int BossSummons = 8;

        public float EnemyShotSpeed = 5f;

        /// <summary>Which enemies appear, from which wave, and how often relative to each other.</summary>
        public SpawnRule[] Spawns =
        {
            new SpawnRule(EnemyType.Skeleton, 1, 10f),
            new SpawnRule(EnemyType.Bat, 2, 4f),
            new SpawnRule(EnemyType.Archer, 3, 2f),
            new SpawnRule(EnemyType.Slime, 4, 3f),
            new SpawnRule(EnemyType.Brute, 5, 1.5f)
        };

        public EnemyStats Skeleton = new EnemyStats { Health = 20f, Speed = 1.9f, Damage = 6f, Radius = 0.32f, Experience = 1, IsUndead = true };
        public EnemyStats Bat = new EnemyStats { Health = 9f, Speed = 3.1f, Damage = 4f, Radius = 0.25f, Experience = 1 };
        public EnemyStats Archer = new EnemyStats { Health = 16f, Speed = 1.7f, Damage = 8f, Radius = 0.32f, Experience = 2, IsUndead = true, ShootRange = 6f, AttackCooldown = 2.4f };
        public EnemyStats Slime = new EnemyStats { Health = 36f, Speed = 1.4f, Damage = 7f, Radius = 0.42f, Experience = 1 };
        public EnemyStats Slimelet = new EnemyStats { Health = 12f, Speed = 2.2f, Damage = 4f, Radius = 0.24f, Experience = 1 };
        public EnemyStats Brute = new EnemyStats { Health = 120f, Speed = 1.3f, Damage = 16f, Radius = 0.55f, Experience = 5, KnockbackTaken = 0.25f, AttackCooldown = 1.4f };
        public EnemyStats Boss = new EnemyStats { Health = 3400f, Speed = 1.7f, Damage = 18f, Radius = 1.1f, IsUndead = true, KnockbackTaken = 0f };

        /// <summary>Freezing the boss works, but only for this share of the usual time.</summary>
        public float BossFreezeShare = 0.35f;

        /// <summary>Which dungeon this is. <see cref="Depths"/> sets the scales that go with it.</summary>
        public int Depth = 1;

        /// <summary>Multiplies the gold enemies drop.</summary>
        public float GoldScale = 1f;

        /// <summary>Multiplies the experience heroes keep. It does not make upgrade cards come faster.</summary>
        public float HeroExperienceScale = 1f;

        public int BossGold = 100;

        /// <summary>Experience every standing hero keeps for beating the boss.</summary>
        public int BossHeroExperience = 150;

        public float PickupRadius = 2.6f;
        public int MaxGems = 200;
        public int FirstLevelExperience = 8;
        public int ExtraExperiencePerLevel = 7;
        public int ChoicesPerLevel = 3;

        /// <summary>Damage taken by enemies marked by a Volley.</summary>
        public float MarkedDamage = 1.3f;
        public float MarkSeconds = 4f;

        /// <summary>The Cleric's bonus against undead enemies.</summary>
        public float HolyDamage = 1.5f;

        public float BurnSeconds = 3f;
        public float BurnDamagePerSecond = 8f;

        /// <summary>Health each living hero gains when a burning enemy dies inside a Sanctuary.</summary>
        public float HolyFireHeal = 3f;

        public float ShatterDamage = 18f;
        public float ShatterRadius = 1.4f;

        /// <summary>Damage the Knight still takes while taunting.</summary>
        public float TauntDamageTaken = 0.25f;

        /// <summary>How much faster enemies run at a taunting Knight.</summary>
        public float TauntRush = 2.5f;

        public HeroStats Knight = new HeroStats
        {
            MaxHealth = 180f, Damage = 24f, Cooldown = 0.8f, Range = 2.4f, ArcDegrees = 130f, Knockback = 0.7f,
            SignatureCooldown = 12f, SignatureRadius = 7f, SignatureDuration = 3.5f
        };

        public HeroStats Ranger = new HeroStats
        {
            MaxHealth = 95f, Damage = 13f, Cooldown = 0.55f, Range = 8f, ProjectileSpeed = 14f, Pierce = 3, Radius = 0.12f,
            SignatureCooldown = 12f, SignatureRadius = 2.4f, SignatureDuration = 1.5f, SignatureDamage = 10f
        };

        public HeroStats Wizard = new HeroStats
        {
            MaxHealth = 90f, Damage = 30f, Cooldown = 1.4f, Range = 7.5f, ProjectileSpeed = 10f, Radius = 1.8f,
            SignatureCooldown = 12f, SignatureRadius = 3f, SignatureDuration = 2.5f, SignatureDamage = 25f
        };

        public HeroStats Cleric = new HeroStats
        {
            MaxHealth = 110f, Damage = 15f, Cooldown = 1.4f, Range = 2.9f, Radius = 2.9f, Heal = 3.5f,
            SignatureCooldown = 16f, SignatureRadius = 2.6f, SignatureDuration = 5f, SignatureHeal = 7f
        };

        public HeroStats StatsFor(HeroClass heroClass)
        {
            switch (heroClass)
            {
                case HeroClass.Knight: return Knight;
                case HeroClass.Ranger: return Ranger;
                case HeroClass.Wizard: return Wizard;
                default: return Cleric;
            }
        }

        public EnemyStats StatsFor(EnemyType type)
        {
            switch (type)
            {
                case EnemyType.Skeleton: return Skeleton;
                case EnemyType.Bat: return Bat;
                case EnemyType.Archer: return Archer;
                case EnemyType.Slime: return Slime;
                case EnemyType.Slimelet: return Slimelet;
                case EnemyType.Brute: return Brute;
                default: return Boss;
            }
        }
    }
}

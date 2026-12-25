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
    }

    /// <summary>Every tunable number in the combat prototype.</summary>
    public sealed class SimConfig
    {
        /// <summary>The room is centred on the origin.</summary>
        public Vector2 RoomHalfSize = new Vector2(20f, 13f);

        public float PartySpeed = 4.2f;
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
        public float EnemyHealth = 20f;
        public float EnemySpeed = 1.9f;
        public float EnemyRadius = 0.32f;
        public float EnemyDamage = 6f;
        public float EnemyAttackCooldown = 1f;

        /// <summary>Enemies never appear closer to the party than this.</summary>
        public float MinSpawnDistance = 9f;

        public float WaveSeconds = 20f;
        public float FirstWaveSpawnsPerSecond = 1.6f;
        public float SpawnsPerSecondPerWave = 0.55f;
        public float EnemyHealthGrowthPerWave = 0.09f;
        public float EnemyDamageGrowthPerWave = 0.06f;
        public float EnemySpeedGrowthPerWave = 0.03f;

        /// <summary>Enemies never get faster than this, so the party can always outrun them.</summary>
        public float MaxEnemySpeed = 3.8f;

        public HeroStats Knight = new HeroStats
        {
            MaxHealth = 170f, Damage = 15f, Cooldown = 0.8f, Range = 1.9f, ArcDegrees = 130f, Knockback = 0.7f
        };

        public HeroStats Ranger = new HeroStats
        {
            MaxHealth = 95f, Damage = 12f, Cooldown = 0.55f, Range = 8f, ProjectileSpeed = 14f, Pierce = 3, Radius = 0.12f
        };

        public HeroStats Wizard = new HeroStats
        {
            MaxHealth = 80f, Damage = 22f, Cooldown = 1.6f, Range = 7f, ProjectileSpeed = 7f, Radius = 1.6f
        };

        public HeroStats Cleric = new HeroStats
        {
            MaxHealth = 110f, Damage = 8f, Cooldown = 1.5f, Range = 2.4f, Radius = 2.4f, Heal = 3f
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
    }
}

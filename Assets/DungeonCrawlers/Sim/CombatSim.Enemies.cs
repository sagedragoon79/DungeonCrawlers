using System;
using System.Numerics;

namespace DungeonCrawlers.Sim
{
    // Spawning, movement and attacks of everything that wants the party dead.
    public sealed partial class CombatSim
    {
        private const float EnemyShotRadius = 0.15f;
        private const float EnemyShotLifetime = 4f;

        private readonly Enemy[] _enemies;
        private EnemyShot[] _enemyShots = new EnemyShot[64];
        private int _enemyShotCount;
        private float _spawnDebt;

        private bool _bossArrived;
        private float _bossTimer;
        private int _bossTurn;
        private Vector2 _bossChargeDirection;
        private bool _fillRoom;
        private readonly bool[] _hitByCharge = new bool[PartySize];

        /// <summary>The largest enemy that can be in the room, so lookups reach far enough to touch it.</summary>
        private float MaxEnemyRadius => _bossArrived ? Config.Boss.Radius : Config.Brute.Radius;

        public int Wave => 1 + (int)(MathF.Min(Time, Config.BossSeconds) / Config.WaveSeconds);

        /// <summary>Keeps the room full regardless of the wave. Used to measure performance.</summary>
        public bool FillRoom
        {
            get => _fillRoom;
            set
            {
                _fillRoom = value;
                IsPractice |= value;
            }
        }

        /// <summary>True once the room has been filled for a test. Such a run earns nothing to keep.</summary>
        public bool IsPractice { get; private set; }

        public int EnemyCount { get; private set; }
        public ReadOnlySpan<Enemy> Enemies => new ReadOnlySpan<Enemy>(_enemies, 0, EnemyCount);

        public int EnemyShotCount => _enemyShotCount;
        public ReadOnlySpan<EnemyShot> EnemyShots => new ReadOnlySpan<EnemyShot>(_enemyShots, 0, _enemyShotCount);

        public BossAction BossAction { get; private set; }

        /// <summary>The boss's health from 1 to 0, or -1 before it arrives.</summary>
        public float BossHealth
        {
            get
            {
                if (!_bossArrived) return -1f;
                for (int i = 0; i < EnemyCount; i++)
                    if (_enemies[i].Type == EnemyType.Boss) return MathF.Max(0f, _enemies[i].Health / _enemies[i].MaxHealth);
                return 0f;
            }
        }

        /// <summary>
        /// Dead enemies are removed in one pass after all hero damage, so indices from the grid stay
        /// valid while attacks resolve.
        /// </summary>
        private void RemoveDeadEnemies()
        {
            bool removed = false;
            for (int i = EnemyCount - 1; i >= 0; i--)
            {
                if (_enemies[i].Health > 0f) continue;
                Enemy dead = _enemies[i];
                _enemies[i] = _enemies[--EnemyCount];
                removed = true;
                OnEnemyDied(dead);
            }

            if (removed) _grid.Rebuild(_enemies, EnemyCount);
        }

        private void OnEnemyDied(in Enemy dead)
        {
            Kills++;
            Emit(SimEventType.EnemyDied, dead.Position, Vector2.Zero, dead.Radius, dead.Id);
            if (dead.Type == EnemyType.Boss)
            {
                Outcome = RunOutcome.Won;
                Gold += Config.BossGold * Config.GoldScale;
                TeachHeroes(Config.BossHeroExperience);
                return;
            }

            int value = Config.StatsFor(dead.Type).Experience;
            Gold += value * Config.GoldScale;
            DropGem(dead.Position, value);
            MaybeDropBoost(dead.Position, value);
            if (dead.BurnTime > 0f && FindSanctuary(dead.Position, out Hero cleric))
                foreach (Hero hero in Heroes) cleric.SignatureTotal += Heal(hero, Config.HolyFireHeal, cleric);

            if (dead.Type != EnemyType.Slime) return;
            var side = new Vector2(0.25f, 0f);
            AddEnemy(EnemyType.Slimelet, ClampToRoom(dead.Position + side, Config.Slimelet.Radius));
            AddEnemy(EnemyType.Slimelet, ClampToRoom(dead.Position - side, Config.Slimelet.Radius));
        }

        private bool FindSanctuary(Vector2 position, out Hero cleric)
        {
            foreach (Zone zone in Zones)
            {
                if (zone.Type != ZoneType.Sanctuary || Vector2.Distance(position, zone.Position) > zone.Radius) continue;
                cleric = Heroes[zone.HeroIndex];
                return true;
            }

            cleric = null;
            return false;
        }

        private void UpdateEnemies()
        {
            // Summoned enemies join at the end of the list and wait for the next step.
            int count = EnemyCount;
            for (int i = 0; i < count && !IsOver; i++)
            {
                if (_enemies[i].FreezeTime > 0f) continue;
                ref Enemy enemy = ref _enemies[i];
                enemy.AttackCooldown -= StepSeconds;

                int targetIndex = ChooseTarget(enemy.Position);
                Hero target = Heroes[targetIndex];
                if (enemy.Type == EnemyType.Boss && UpdateBoss(ref enemy, target)) continue;

                EnemyStats stats = Config.StatsFor(enemy.Type);
                float gap = Vector2.Distance(enemy.Position, target.Position);
                float reach = stats.ShootRange > 0f ? stats.ShootRange : enemy.Radius + Config.HeroRadius + 0.08f;
                Vector2 chase = gap > reach && enemy.HoldTime <= 0f ? DirectionTo(enemy.Position, target.Position) : Vector2.Zero;
                // Taunted enemies rush in, which bunches them up around the hero.
                float hurry = target.TauntTime > 0f && enemy.Type != EnemyType.Boss ? Config.TauntRush : 1f;
                if (enemy.SlowTime > 0f) hurry *= Config.SlowedSpeed;
                Vector2 velocity = chase * (enemy.Speed * hurry);
                if (enemy.HoldTime <= 0f) velocity += PushFromNeighbours(i) * 3f;
                enemy.Position = ClampToRoom(enemy.Position + velocity * StepSeconds, enemy.Radius);

                if (gap > reach + 0.05f || enemy.AttackCooldown > 0f) continue;
                enemy.AttackCooldown = stats.AttackCooldown;
                if (stats.ShootRange > 0f) FireAt(enemy.Position, DirectionTo(enemy.Position, target.Position), enemy.Damage);
                else HurtHero(targetIndex, enemy.Damage, i);
            }
        }

        /// <summary>Keeps enemies from standing inside each other. Nothing pushes the boss.</summary>
        private Vector2 PushFromNeighbours(int index)
        {
            Enemy enemy = _enemies[index];
            Vector2 push = Vector2.Zero;
            if (enemy.Type == EnemyType.Boss) return push;

            _grid.Query(enemy.Position, enemy.Radius + MaxEnemyRadius, _nearby);
            foreach (int other in _nearby)
            {
                if (other == index) continue;
                float spacing = enemy.Radius + _enemies[other].Radius;
                Vector2 offset = enemy.Position - _enemies[other].Position;
                float distance = offset.Length();
                if (distance >= spacing) continue;
                // Two enemies on the same spot get opposite directions from their order.
                Vector2 away = distance > 0.001f ? offset / distance : new Vector2(index < other ? 1f : -1f, 0f);
                push += away * (1f - distance / spacing);
            }

            return push;
        }

        /// <returns>True while an attack replaces the boss's normal walking and biting.</returns>
        private bool UpdateBoss(ref Enemy boss, Hero target)
        {
            _bossTimer -= StepSeconds;
            switch (BossAction)
            {
                case BossAction.Chase:
                    if (_bossTimer > 0f) return false;
                    StartBossAttack(boss, target);
                    return true;

                case BossAction.WarnBurst:
                    if (_bossTimer > 0f) return true;
                    for (int i = 0; i < Config.BossBurstShots; i++)
                    {
                        float angle = i * MathF.PI * 2f / Config.BossBurstShots;
                        FireAt(boss.Position, new Vector2(MathF.Cos(angle), MathF.Sin(angle)), Config.BossShotDamage);
                    }

                    ReturnToChase();
                    return true;

                case BossAction.WarnCharge:
                    if (_bossTimer > 0f) return true;
                    BossAction = BossAction.Charge;
                    _bossTimer = Config.BossChargeSeconds;
                    Array.Clear(_hitByCharge, 0, PartySize);
                    return true;

                default:
                    boss.Position = ClampToRoom(
                        boss.Position + _bossChargeDirection * Config.BossChargeSpeed * StepSeconds, boss.Radius);
                    for (int i = 0; i < PartySize; i++)
                    {
                        if (_hitByCharge[i] || !Touches(boss, Heroes[i].Position, Config.HeroRadius)) continue;
                        _hitByCharge[i] = true;
                        HurtHero(i, Config.BossChargeDamage);
                    }

                    if (_bossTimer <= 0f) ReturnToChase();
                    return true;
            }
        }

        private void StartBossAttack(in Enemy boss, Hero target)
        {
            int turn = _bossTurn++ % 3;
            _bossTimer = Config.BossWarningSeconds;
            if (turn == 0)
            {
                BossAction = BossAction.WarnBurst;
                Emit(SimEventType.BossWarnBurst, boss.Position, Vector2.Zero, boss.Radius * 2f, boss.Id);
            }
            else if (turn == 1)
            {
                BossAction = BossAction.WarnCharge;
                // The direction is fixed now, so moving during the warning dodges the charge.
                _bossChargeDirection = DirectionTo(boss.Position, target.Position);
                Emit(SimEventType.BossWarnCharge, boss.Position, _bossChargeDirection,
                    Config.BossChargeSpeed * Config.BossChargeSeconds, boss.Id);
            }
            else
            {
                for (int i = 0; i < Config.BossSummons; i++) AddEnemy(EnemyType.Skeleton, FindSpawnPoint());
                ReturnToChase();
            }
        }

        private void ReturnToChase()
        {
            BossAction = BossAction.Chase;
            _bossTimer = Config.BossActionSeconds;
        }

        private void FireAt(Vector2 from, Vector2 direction, float damage) =>
            Add(ref _enemyShots, ref _enemyShotCount, new EnemyShot
            {
                Position = from, PreviousPosition = from, Velocity = direction * Config.EnemyShotSpeed, Damage = damage,
                Life = EnemyShotLifetime
            });

        private void MoveEnemyShots()
        {
            float reach = EnemyShotRadius + Config.HeroRadius;
            for (int s = _enemyShotCount - 1; s >= 0; s--)
            {
                ref EnemyShot shot = ref _enemyShots[s];
                shot.Position += shot.Velocity * StepSeconds;
                shot.Life -= StepSeconds;

                for (int h = 0; h < PartySize && shot.Life > 0f; h++)
                {
                    if (Heroes[h].IsDown || Vector2.Distance(Heroes[h].Position, shot.Position) > reach) continue;
                    HurtHero(h, shot.Damage);
                    shot.Life = 0f;
                }

                if (shot.Life <= 0f || IsOutside(shot.Position)) _enemyShots[s] = _enemyShots[--_enemyShotCount];
            }
        }

        private void SpawnEnemies()
        {
            if (!_bossArrived && Time >= Config.BossSeconds)
            {
                _bossArrived = true;
                ReturnToChase();
                // The boss always gets a place, even in a full room.
                if (EnemyCount == _enemies.Length) EnemyCount--;
                Vector2 entrance = FindSpawnPoint();
                AddEnemy(EnemyType.Boss, entrance);
                Emit(SimEventType.BossArrived, entrance, Vector2.Zero, Config.Boss.Radius, 0);
            }

            float perSecond = Config.FirstWaveSpawnsPerSecond + Config.SpawnsPerSecondPerWave * (Wave - 1);
            if (_bossArrived) perSecond *= Config.SpawnShareDuringBoss;
            if (FillRoom) perSecond = 120f;
            _spawnDebt += perSecond * StepSeconds;

            while (_spawnDebt >= 1f)
            {
                _spawnDebt -= 1f;
                AddEnemy(ChooseSpawn(), FindSpawnPoint());
            }
        }

        private EnemyType ChooseSpawn()
        {
            int wave = Wave;
            float total = 0f;
            foreach (SpawnRule rule in Config.Spawns)
                if (wave >= rule.FromWave) total += rule.Weight;

            float pick = _random.Next() * total;
            foreach (SpawnRule rule in Config.Spawns)
            {
                if (wave < rule.FromWave) continue;
                pick -= rule.Weight;
                if (pick < 0f) return rule.Type;
            }

            return Config.Spawns[0].Type;
        }

        private void AddEnemy(EnemyType type, Vector2 position)
        {
            if (EnemyCount == _enemies.Length) return;
            EnemyStats stats = Config.StatsFor(type);
            int growth = type == EnemyType.Boss ? 0 : Wave - 1;
            float health = stats.Health * (1f + Config.EnemyHealthGrowthPerWave * growth) * Config.EnemyHealthScale;
            float speed = stats.Speed * (1f + Config.EnemySpeedGrowthPerWave * growth) * _random.Range(0.85f, 1.2f);
            _enemies[EnemyCount++] = new Enemy
            {
                Id = _nextId++,
                Type = type,
                Position = position,
                PreviousPosition = position,
                Radius = stats.Radius,
                Health = health,
                MaxHealth = health,
                Speed = MathF.Min(Config.MaxEnemySpeed, speed),
                Damage = stats.Damage * (1f + Config.EnemyDamageGrowthPerWave * growth)
            };
        }

        private Vector2 FindSpawnPoint()
        {
            // Near a wall most of a ring around the party is outside the room, so try several angles
            // and fall back to the far side, which always has space.
            const float margin = 1.1f;
            for (int attempt = 0; attempt < 12; attempt++)
            {
                float angle = _random.Angle();
                Vector2 point = PartyPosition + new Vector2(MathF.Cos(angle), MathF.Sin(angle)) *
                    _random.Range(Config.MinSpawnDistance, Config.MinSpawnDistance + 3f);
                if (ClampToRoom(point, margin) == point) return point;
            }

            float side = PartyPosition.X > 0f ? -1f : 1f;
            return ClampToRoom(
                new Vector2(side * Config.RoomHalfSize.X, _random.Range(-1f, 1f) * Config.RoomHalfSize.Y), margin);
        }

        /// <summary>A taunting hero nearby comes first, then whoever is closest.</summary>
        private int ChooseTarget(Vector2 from)
        {
            int nearest = 0;
            float best = float.MaxValue;
            for (int i = 0; i < PartySize; i++)
            {
                Hero hero = Heroes[i];
                if (hero.IsDown) continue;
                float distance = Vector2.Distance(hero.Position, from);
                if (hero.TauntTime > 0f && distance <= hero.Stats.SignatureRadius) distance -= 1000f;
                if (distance >= best) continue;
                best = distance;
                nearest = i;
            }

            return nearest;
        }
    }
}

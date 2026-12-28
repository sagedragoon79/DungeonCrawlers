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
        private SpawnRule _nextSpawn;

        private const float GiantSize = 1.4f;
        private const float SwiftSpeed = 1.5f;

        private bool _bossArrived;
        private float _spiralAngle;
        private float _spiralDebt;
        private float _bossTimer;
        private int _bossTurn;
        private Vector2 _bossAim;
        private bool _fillRoom;
        private readonly bool[] _hitByCharge = new bool[PartySize];

        /// <summary>The largest enemy that can be in the room, so lookups reach far enough to touch it.</summary>
        private float MaxEnemyRadius => _bossArrived ? Config.Boss.Radius : Config.Brute.Radius * (Config.ChampionChance > 0f ? GiantSize : 1f);

        public int Wave => 1 + (int)(MathF.Max(0f, Config.BossSeconds - MathF.Max(0f, BossArrivesAt - Time)) / Config.WaveSeconds);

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
        public bool BossIsEnraged { get; private set; }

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
            CountKill(dead);
            Remember(dead);
            Emit(SimEventType.EnemyDied, dead.Position, Vector2.Zero, dead.Radius, dead.Id);
            if (dead.Type == EnemyType.Boss)
            {
                OnBossDied(dead);
                return;
            }

            if (dead.Type == EnemyType.Gravewarden)
            {
                OnWardenDied(dead);
                return;
            }

            EnemyStats stats = Config.StatsFor(dead.Type);
            int value = dead.IsRisen ? 1 : stats.Experience * (dead.Trait == ChampionTrait.None ? 1 : Config.ChampionExperience);
            Gold += value * Config.GoldScale * (IsInTheDark(dead.Position) ? Config.DarkTreasure : 1f);
            DropGem(dead.Position, value);
            MaybeDropBoost(dead.Position, value);
            OnSurprisingDeath(dead);
            if (dead.IsGuardian) Scatter(0, 1, dead.Position);
            if (dead.BurnTime > 0f && FindSanctuary(dead.Position, out Hero cleric))
                foreach (Hero hero in Heroes) cleric.SignatureTotal += Heal(hero, Config.HolyFireHeal, cleric);

            if (stats.PoolDamage > 0f && !HasPoolAt(dead.Position)) AddPool(dead.Position, stats.PoolDamage * dead.Damage / stats.Damage);
            if (dead.Trait == ChampionTrait.Volatile)
                AddEruption(dead.Position, Config.ChampionBlastRadius, dead.Damage * 1.5f, Config.WindUpSeconds);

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
                if (_enemies[i].FreezeTime > 0f || _enemies[i].StopTime > 0f || _enemies[i].IsAsleep) continue;
                ref Enemy enemy = ref _enemies[i];
                enemy.AttackCooldown -= StepSeconds;
                if (enemy.Type == EnemyType.Goblin)
                {
                    MoveGoblin(ref enemy);
                    continue;
                }

                int targetIndex = ChooseTarget(enemy.Position);
                Hero target = Heroes[targetIndex];
                if (enemy.Type == EnemyType.Boss && UpdateBoss(ref enemy, target)) continue;

                EnemyStats stats = Config.StatsFor(enemy.Type);
                if (HasLostTheParty(enemy, stats))
                {
                    enemy.Position = enemy.PreviousPosition = FindSpawnPoint();
                    enemy.Action = EnemyAction.Walk;
                    continue;
                }

                if (enemy.Action != EnemyAction.Walk)
                {
                    Act(i, stats);
                    continue;
                }

                Vector2 goal = target.Position;
                bool isFooled = !enemy.IsBoss && FindDecoy(enemy.Position, out goal);
                if (!isFooled) goal = target.Position;
                // Nobody shoots or jumps at a hero they cannot see.
                float gap = Sees(enemy.Position, goal) ? Vector2.Distance(enemy.Position, goal) : float.MaxValue;
                float reach = stats.ShootRange > 0f ? stats.ShootRange : enemy.Radius + Config.HeroRadius + 0.08f;
                if (enemy.HoldTime <= 0f && WindsUp(ref enemy, stats, goal, gap)) continue;
                Vector2 chase = gap <= reach || enemy.HoldTime > 0f ? Vector2.Zero
                    : isFooled ? DirectionTo(enemy.Position, goal) : Chase(enemy, stats, goal);
                // Taunted enemies rush in, which bunches them up around the hero.
                float hurry = target.TauntTime > 0f && !enemy.IsBoss ? Config.TauntRush : 1f;
                hurry *= PaceOf(enemy);
                if (IsInTheDark(enemy.Position)) hurry *= Config.DarkSpeed;
                if (!stats.Flies) chase = AroundPillars(enemy.Position, chase, enemy.Radius);
                Vector2 velocity = chase * (enemy.Speed * hurry);
                if (enemy.HoldTime <= 0f) velocity += PushFromNeighbours(i) * 3f;
                enemy.Position = KeepInRoom(enemy, enemy.Position + velocity * StepSeconds);

                if (isFooled || gap > reach + 0.05f || enemy.AttackCooldown > 0f) continue;
                enemy.AttackCooldown = stats.AttackCooldown;
                if (stats.ShootRange > 0f) AttackFromAfar(i, stats, target.Position);
                else HurtHero(targetIndex, DamageOf(enemy), i);
            }
        }

        /// <summary>The share of its speed that a slowed or chilled enemy has left.</summary>
        private float PaceOf(in Enemy enemy) =>
            enemy.SlowTime > 0f ? Config.SlowedSpeed : enemy.ChillTime > 0f ? Config.ChilledSpeed : 1f;

        private Vector2 KeepInRoom(in Enemy enemy, Vector2 position)
        {
            EnemyStats stats = Config.StatsFor(enemy.Type);
            if (Map != null && stats.PassesWalls) return Vector2.Clamp(position, -Map.HalfSize, Map.HalfSize);
            return stats.Flies ? ClampToWalls(position, enemy.Radius) : ClampToRoom(position, enemy.Radius);
        }

        private void AttackFromAfar(int index, EnemyStats stats, Vector2 target)
        {
            Enemy enemy = _enemies[index];
            if (stats.HealRadius > 0f) HealAround(index, stats.HealRadius);
            if (stats.LobRadius > 0f)
            {
                AddEruption(target, stats.LobRadius, DamageOf(enemy), Config.EruptionWarningSeconds);
                return;
            }

            for (int i = 0; i < stats.Raises; i++)
            {
                float angle = _random.Angle();
                AddEnemy(EnemyType.Skeleton, ClampToRoom(enemy.Position + new Vector2(MathF.Cos(angle), MathF.Sin(angle)), Config.Skeleton.Radius));
            }

            if (stats.Raises == 0) FireAt(enemy.Position, DirectionTo(enemy.Position, target), DamageOf(enemy), stats.WebSeconds);
        }

        private void HealAround(int healer, float radius)
        {
            Vector2 centre = _enemies[healer].Position;
            bool healed = false;
            _grid.Query(centre, radius, _nearby);
            foreach (int i in _nearby)
            {
                ref Enemy enemy = ref _enemies[i];
                // Healing a boss would only make its fight drag on.
                if (i == healer || enemy.IsBoss || enemy.Health <= 0f || enemy.Health >= enemy.MaxHealth) continue;
                if (Vector2.Distance(enemy.Position, centre) > radius) continue;
                enemy.Health = MathF.Min(enemy.MaxHealth, enemy.Health + enemy.MaxHealth * Config.WitchDoctorHeal);
                healed = true;
            }

            if (healed) Emit(SimEventType.EnemiesHealed, centre, Vector2.Zero, radius, 0);
        }

        /// <returns>True if the enemy stops to prepare a dash or its own explosion.</returns>
        private bool WindsUp(ref Enemy enemy, EnemyStats stats, Vector2 target, float gap)
        {
            bool explodes = stats.BlastRadius > 0f && gap <= stats.BlastRadius * 0.7f;
            bool dashes = stats.DashRange > 0f && gap <= stats.DashRange && enemy.AttackCooldown <= 0f;
            if (!explodes && !dashes) return false;

            enemy.Action = EnemyAction.WindUp;
            enemy.ActionTime = Config.WindUpSeconds;
            // Fixed now, so stepping aside dodges the dash.
            enemy.DashDirection = DirectionTo(enemy.Position, target);
            if (explodes) AddEruption(enemy.Position, stats.BlastRadius, DamageOf(enemy), Config.WindUpSeconds);
            return true;
        }

        private void Act(int index, EnemyStats stats)
        {
            ref Enemy enemy = ref _enemies[index];
            enemy.ActionTime -= StepSeconds;
            if (enemy.Action == EnemyAction.WindUp)
            {
                if (enemy.ActionTime > 0f) return;
                if (stats.BlastRadius > 0f)
                {
                    // The eruption does the damage. Heroes still get the experience.
                    enemy.Health = 0f;
                    return;
                }

                enemy.Action = EnemyAction.Dash;
                enemy.ActionTime = Config.DashSeconds;
                return;
            }

            bool stopped = enemy.ActionTime <= 0f || enemy.HoldTime > 0f;
            enemy.Position = KeepInRoom(enemy, enemy.Position + enemy.DashDirection * Config.DashSpeed * StepSeconds);
            for (int i = 0; i < PartySize && !stopped; i++)
            {
                if (Heroes[i].IsDown || !Touches(enemy, Heroes[i].Position, Config.HeroRadius)) continue;
                stopped = true;
                HurtHero(i, DamageOf(enemy), index);
            }

            if (!stopped) return;
            enemy.Action = EnemyAction.Walk;
            enemy.AttackCooldown = stats.AttackCooldown;
        }

        /// <summary>Keeps enemies from standing inside each other. Nothing pushes the boss.</summary>
        private Vector2 PushFromNeighbours(int index)
        {
            Enemy enemy = _enemies[index];
            Vector2 push = Vector2.Zero;
            if (enemy.IsBoss) return push;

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
            if (!BossIsEnraged && boss.Health < boss.MaxHealth * Config.BossRageBelow)
            {
                BossIsEnraged = true;
                Emit(SimEventType.BossEnraged, boss.Position, Vector2.Zero, boss.Radius, boss.Id);
            }

            switch (BossAction)
            {
                case BossAction.Chase:
                    if (_bossTimer > 0f || !Sees(boss.Position, target.Position)) return false;
                    StartBossAttack(ref boss, target);
                    return true;

                case BossAction.WarnBurst:
                    if (_bossTimer > 0f) return true;
                    for (int i = 0; i < Config.BossBurstShots; i++)
                    {
                        float angle = i * MathF.PI * 2f / Config.BossBurstShots;
                        BossShoots(boss, angle);
                    }

                    ReturnToChase();
                    return true;

                case BossAction.WarnCharge:
                    if (_bossTimer > 0f) return true;
                    BossAction = BossAction.Charge;
                    _bossTimer = Config.BossChargeSeconds;
                    Array.Clear(_hitByCharge, 0, PartySize);
                    return true;

                case BossAction.WarnFan:
                    if (_bossTimer > 0f) return true;
                    float middle = MathF.Atan2(_bossAim.Y, _bossAim.X);
                    for (int i = 0; i < Config.BossFanShots; i++)
                        BossShoots(boss, middle + (i / (Config.BossFanShots - 1f) - 0.5f) * Config.BossFanDegrees * MathF.PI / 180f);
                    ReturnToChase();
                    return true;

                case BossAction.Spiral:
                    // The first moment is quiet, as a warning.
                    if (_bossTimer > Config.BossSpiralSeconds) return true;
                    _spiralAngle += Config.BossSpiralTurn * StepSeconds;
                    _spiralDebt += Config.BossSpiralShotsPerSecond * StepSeconds;
                    while (_spiralDebt >= 2f)
                    {
                        _spiralDebt -= 2f;
                        BossShoots(boss, _spiralAngle);
                        BossShoots(boss, _spiralAngle + MathF.PI);
                    }

                    if (_bossTimer <= 0f) ReturnToChase();
                    return true;

                default:
                    boss.Position = ClampToRoom(
                        boss.Position + _bossAim * Config.BossChargeSpeed * StepSeconds, boss.Radius);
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

        private void StartBossAttack(ref Enemy boss, Hero target)
        {
            _bossTimer = Config.BossWarningSeconds;
            // Aimed attacks keep the direction they start with, so moving during the warning dodges them.
            _bossAim = DirectionTo(boss.Position, target.Position);
            switch (Config.BossMoves[_bossTurn++ % Config.BossMoves.Length])
            {
                case BossMove.Burst:
                    BossAction = BossAction.WarnBurst;
                    Emit(SimEventType.BossWarnBurst, boss.Position, Vector2.Zero, boss.Radius * 2f, boss.Id);
                    break;

                case BossMove.Charge:
                    BossAction = BossAction.WarnCharge;
                    Emit(SimEventType.BossWarnCharge, boss.Position, _bossAim,
                        Config.BossChargeSpeed * Config.BossChargeSeconds, boss.Id);
                    break;

                case BossMove.Fan:
                    WarnFan(boss);
                    break;

                case BossMove.Blink:
                    Vector2 from = boss.Position;
                    boss.Position = boss.PreviousPosition = FindSpawnPoint(Config.BossBlinkDistance);
                    _bossAim = DirectionTo(boss.Position, target.Position);
                    Emit(SimEventType.BossBlinked, from, boss.Position - from, boss.Radius, boss.Id);
                    WarnFan(boss);
                    break;

                case BossMove.Spiral:
                    BossAction = BossAction.Spiral;
                    _bossTimer += Config.BossSpiralSeconds;
                    _spiralAngle = MathF.Atan2(_bossAim.Y, _bossAim.X) + MathF.PI * 0.5f;
                    _spiralDebt = 0f;
                    Emit(SimEventType.BossWarnBurst, boss.Position, Vector2.Zero, boss.Radius * 2f, boss.Id);
                    break;

                case BossMove.Eruptions:
                    foreach (Hero hero in Heroes)
                        if (!hero.IsDown) AddEruption(hero.Position, Config.EruptionRadius, Config.BossEruptionDamage, Config.BossWarningSeconds);
                    ReturnToChase();
                    break;

                case BossMove.Pools:
                    for (int i = 0; i < Config.BossPools; i++)
                    {
                        float angle = _random.Angle();
                        Vector2 offset = new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * _random.Range(0f, Config.EruptionSpread);
                        if (Map == null || !IsOutside(PartyPosition + offset)) AddPool(ClampToRoom(PartyPosition + offset, 0f), Config.BossPoolDamage);
                    }

                    ReturnToChase();
                    break;

                default:
                    for (int i = 0; i < Config.BossSummons; i++) AddEnemy(Config.BossSummon, FindSpawnPoint());
                    ReturnToChase();
                    break;
            }
        }

        private void WarnFan(in Enemy boss)
        {
            BossAction = BossAction.WarnFan;
            Emit(SimEventType.BossWarnFan, boss.Position, _bossAim, Config.BossFanLength, boss.Id);
        }

        private void BossShoots(in Enemy boss, float angle) =>
            FireAt(boss.Position, new Vector2(MathF.Cos(angle), MathF.Sin(angle)), Config.BossShotDamage, Config.BossShotSlow);

        private void ReturnToChase()
        {
            BossAction = BossAction.Chase;
            _bossTimer = Config.BossActionSeconds * (BossIsEnraged ? Config.BossRageWait : 1f);
        }

        private void FireAt(Vector2 from, Vector2 direction, float damage, float slow = 0f) =>
            Add(ref _enemyShots, ref _enemyShotCount, new EnemyShot
            {
                Position = from, PreviousPosition = from, Velocity = direction * Config.EnemyShotSpeed, Damage = damage,
                Life = EnemyShotLifetime, Slow = slow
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
                    WebTime = MathF.Max(WebTime, shot.Slow);
                    shot.Life = 0f;
                }

                if (shot.Life <= 0f || IsOutside(shot.Position) || IsInPillar(shot.Position)) _enemyShots[s] = _enemyShots[--_enemyShotCount];
            }
        }

        private void SpawnEnemies()
        {
            if (!_bossArrived && Time >= BossArrivesAt)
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

            if (_nextSpawn.Pack == 0) _nextSpawn = ChooseSpawn();
            while (_spawnDebt >= _nextSpawn.Pack)
            {
                _spawnDebt -= _nextSpawn.Pack;
                SpawnPack(_nextSpawn);
                _nextSpawn = ChooseSpawn();
            }
        }

        private void SpawnPack(SpawnRule rule)
        {
            Vector2 point = FindSpawnPoint();
            bool champion = Config.ChampionChance > 0f && rule.Pack == 1 && _random.Next() < Config.ChampionChance;
            // A pack starts in one place. Its members push each other apart as they walk.
            for (int i = 0; i < rule.Pack; i++)
                AddEnemy(rule.Type, point + new Vector2(0.1f * i, 0f), champion ? (ChampionTrait)(1 + (int)(_random.Next() * 3f)) : ChampionTrait.None);
        }

        private SpawnRule ChooseSpawn()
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
                if (pick < 0f) return rule;
            }

            return Config.Spawns[0];
        }

        internal void AddEnemy(EnemyType type, Vector2 position, ChampionTrait trait = ChampionTrait.None)
        {
            if (EnemyCount == _enemies.Length) return;
            EnemyStats stats = Config.StatsFor(type);
            int growth = type == EnemyType.Boss || type == EnemyType.Gravewarden ? 0 : Wave - 1;
            float health = stats.Health * (1f + Config.EnemyHealthGrowthPerWave * growth) * Config.EnemyHealthScale * FloorHealth * CursedHealth;
            if (type == EnemyType.Boss || type == EnemyType.Gravewarden) health *= Config.BossHealthScale;
            float speed = stats.Speed * (1f + Config.EnemySpeedGrowthPerWave * growth) * _random.Range(0.85f, 1.2f);
            if (trait != ChampionTrait.None) health *= Config.ChampionHealth;
            if (trait == ChampionTrait.Swift) speed *= SwiftSpeed;
            _enemies[EnemyCount++] = new Enemy
            {
                Id = _nextId++,
                Type = type,
                Trait = trait,
                Position = position,
                PreviousPosition = position,
                Radius = stats.Radius * (trait == ChampionTrait.Giant ? GiantSize : 1f),
                Health = health,
                MaxHealth = health,
                Speed = MathF.Min(Config.MaxEnemySpeed, speed),
                Damage = stats.Damage * (1f + Config.EnemyDamageGrowthPerWave * growth)
            };
        }

        private Vector2 FindSpawnPoint() => FindSpawnPoint(Config.MinSpawnDistance);

        private Vector2 FindSpawnPoint(float distance)
        {
            if (Map != null) return FindSpawnPointOnMap(distance);
            // Near a wall most of a ring around the party is outside the room, so try several angles
            // and fall back to the far side, which always has space.
            const float margin = 1.1f;
            for (int attempt = 0; attempt < 12; attempt++)
            {
                float angle = _random.Angle();
                Vector2 point = PartyPosition + new Vector2(MathF.Cos(angle), MathF.Sin(angle)) *
                    _random.Range(distance, distance + 3f);
                if (IsInRoom(point) && ClampToRoom(point, margin) == point) return point;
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
                if (hero.TauntTime > 0f && distance <= hero.TauntRadius) distance -= 1000f;
                if (distance >= best) continue;
                best = distance;
                nearest = i;
            }

            return nearest;
        }
    }
}

using System;
using System.Collections.Generic;
using System.Numerics;

namespace DungeonCrawlers.Sim
{
    /// <summary>
    /// The rules of one combat room. Knows nothing about Unity: the game feeds it a movement direction
    /// and calls <see cref="Step"/> at a fixed rate, then draws whatever state it finds here.
    /// </summary>
    public sealed class CombatSim
    {
        public const float StepSeconds = 1f / 60f;

        private const float GridCellSize = 1.5f;
        private const float ProjectileLifetime = 1.6f;

        public readonly SimConfig Config;
        public readonly Hero[] Heroes;

        private readonly SimRandom _random;
        private readonly SpatialGrid _grid;
        private readonly PathTrail _trail;
        private readonly List<int> _nearby = new List<int>(64);
        private readonly List<SimEvent> _events = new List<SimEvent>(64);
        private readonly Enemy[] _enemies;
        private Projectile[] _projectiles = new Projectile[64];
        private int _nextId = 1;
        private float _spawnDebt;

        public CombatSim(SimConfig config, int seed)
        {
            Config = config;
            _random = new SimRandom(seed);
            _grid = new SpatialGrid(config.RoomHalfSize, GridCellSize);
            _enemies = new Enemy[config.MaxEnemies];

            Heroes = new[]
            {
                new Hero(HeroClass.Knight, config.Knight),
                new Hero(HeroClass.Ranger, config.Ranger),
                new Hero(HeroClass.Wizard, config.Wizard),
                new Hero(HeroClass.Cleric, config.Cleric)
            };

            _trail = new PathTrail(PartyPosition, -Vector2.UnitX, config.SnakeSpacing * Heroes.Length);
            for (int i = 0; i < Heroes.Length; i++)
                Heroes[i].Position = Heroes[i].PreviousPosition = SlotPosition(i);
        }

        public Vector2 PartyPosition { get; private set; }
        public Vector2 PreviousPartyPosition { get; private set; }

        /// <summary>Can change at any moment; heroes walk to their new places.</summary>
        public Formation Formation { get; set; }

        /// <summary>Direction the front of the formation points, in radians.</summary>
        public float Facing { get; private set; }

        public float Time { get; private set; }
        public int Kills { get; private set; }
        public bool IsOver { get; private set; }
        public int Wave => 1 + (int)(Time / Config.WaveSeconds);

        /// <summary>Keeps the room full regardless of the wave. Used to measure performance.</summary>
        public bool FillRoom { get; set; }

        public int EnemyCount { get; private set; }
        public ReadOnlySpan<Enemy> Enemies => new ReadOnlySpan<Enemy>(_enemies, 0, EnemyCount);

        public int ProjectileCount { get; private set; }
        public ReadOnlySpan<Projectile> Projectiles => new ReadOnlySpan<Projectile>(_projectiles, 0, ProjectileCount);

        /// <summary>What happened during the latest step.</summary>
        public IReadOnlyList<SimEvent> Events => _events;

        /// <summary>Advances the room by <see cref="StepSeconds"/>.</summary>
        /// <param name="move">Stick direction. Length is clamped to 1.</param>
        public void Step(Vector2 move)
        {
            _events.Clear();
            RememberPositions();
            if (IsOver) return;

            Time += StepSeconds;
            _grid.Rebuild(_enemies, EnemyCount);

            MoveParty(move);
            MoveHeroes();
            UpdateRevives();
            HeroAttacks();
            MoveProjectiles();
            RemoveDeadEnemies();
            UpdateEnemies();
            SpawnEnemies();
        }

        private void RememberPositions()
        {
            PreviousPartyPosition = PartyPosition;
            foreach (Hero hero in Heroes) hero.PreviousPosition = hero.Position;
            for (int i = 0; i < EnemyCount; i++) _enemies[i].PreviousPosition = _enemies[i].Position;
            for (int i = 0; i < ProjectileCount; i++) _projectiles[i].PreviousPosition = _projectiles[i].Position;
        }

        private void MoveParty(Vector2 move)
        {
            if (move.LengthSquared() > 1f) move = Vector2.Normalize(move);
            PartyPosition = ClampToRoom(PartyPosition + move * Config.PartySpeed * StepSeconds, 1f);
            _trail.Record(PartyPosition);

            // The front row turns toward the horde rather than the stick, so retreating keeps the
            // Knight between the enemies and the casters.
            Vector2 threat = Vector2.Zero;
            _grid.Query(PartyPosition, Config.ThreatRadius, _nearby);
            foreach (int i in _nearby)
            {
                Vector2 offset = _enemies[i].Position - PartyPosition;
                float distance = offset.Length();
                if (distance > Config.ThreatRadius || distance < 0.01f) continue;
                threat += offset / distance * (1f - distance / Config.ThreatRadius);
            }

            Vector2 wanted = threat.LengthSquared() > 0.04f ? threat : _nearby.Count == 0 ? move : Vector2.Zero;
            if (wanted.LengthSquared() < 0.01f) return;

            float turn = MathF.IEEERemainder(MathF.Atan2(wanted.Y, wanted.X) - Facing, MathF.PI * 2f);
            float maxTurn = Config.TurnSpeed * StepSeconds;
            Facing += Math.Clamp(turn, -maxTurn, maxTurn);
        }

        private Vector2 SlotPosition(int heroIndex)
        {
            if (Formation == Formation.Snake) return _trail.Sample(PartyPosition, PlaceInLine(heroIndex) * Config.SnakeSpacing);

            Vector2 slot = (Formation == Formation.Square ? Config.SquareSlots : Config.DiamondSlots)[heroIndex];
            float cos = MathF.Cos(Facing), sin = MathF.Sin(Facing);
            return PartyPosition + new Vector2(slot.X * cos - slot.Y * sin, slot.X * sin + slot.Y * cos);
        }

        /// <summary>Downed heroes are skipped, so the next one steps up to lead.</summary>
        private int PlaceInLine(int heroIndex)
        {
            int place = 0;
            for (int i = 0; i < heroIndex; i++)
                if (!Heroes[i].IsDown) place++;
            return place;
        }

        private void MoveHeroes()
        {
            for (int i = 0; i < Heroes.Length; i++)
            {
                Hero hero = Heroes[i];
                if (hero.IsDown) continue;
                Vector2 target = ClampToRoom(SlotPosition(i), Config.HeroRadius);
                hero.Position = MoveTowards(hero.Position, target, Config.HeroSpeed * StepSeconds);
            }
        }

        private void UpdateRevives()
        {
            for (int i = 0; i < Heroes.Length; i++)
            {
                Hero hero = Heroes[i];
                if (!hero.IsDown) continue;

                bool helped = Vector2.Distance(PartyPosition, hero.Position) <= Config.ReviveRadius;
                float change = StepSeconds / Config.ReviveSeconds;
                hero.ReviveProgress = Math.Clamp(hero.ReviveProgress + (helped ? change : -change), 0f, 1f);
                if (hero.ReviveProgress < 1f) continue;

                hero.IsDown = false;
                hero.ReviveProgress = 0f;
                hero.Health = hero.Stats.MaxHealth * Config.ReviveHealthFraction;
                hero.Cooldown = 0f;
                Emit(SimEventType.HeroRevived, hero.Position, Vector2.Zero, 1f, i);
            }
        }

        private void HeroAttacks()
        {
            foreach (Hero hero in Heroes)
            {
                if (hero.IsDown) continue;
                hero.Cooldown -= StepSeconds;
                if (hero.Cooldown > 0f) continue;

                int target = NearestEnemy(hero.Position, hero.Stats.Range);
                if (target < 0) continue;

                hero.Cooldown = hero.Stats.Cooldown;
                Vector2 direction = DirectionTo(hero.Position, _enemies[target].Position);

                switch (hero.Class)
                {
                    case HeroClass.Knight:
                        Sweep(hero, direction);
                        break;
                    case HeroClass.Ranger:
                    case HeroClass.Wizard:
                        Shoot(hero, direction);
                        break;
                    case HeroClass.Cleric:
                        Pulse(hero);
                        break;
                }
            }
        }

        private void Sweep(Hero hero, Vector2 direction)
        {
            Emit(SimEventType.KnightSweep, hero.Position, direction, hero.Stats.Range, 0);
            float minDot = MathF.Cos(hero.Stats.ArcDegrees * 0.5f * MathF.PI / 180f);
            float reach = hero.Stats.Range + Config.EnemyRadius;

            _grid.Query(hero.Position, reach, _nearby);
            foreach (int i in _nearby)
            {
                Vector2 offset = _enemies[i].Position - hero.Position;
                if (offset.LengthSquared() > reach * reach) continue;
                Vector2 away = DirectionTo(hero.Position, _enemies[i].Position);
                if (Vector2.Dot(away, direction) < minDot) continue;

                _enemies[i].Position = ClampToRoom(_enemies[i].Position + away * hero.Stats.Knockback, Config.EnemyRadius);
                DamageEnemy(i, hero.Stats.Damage);
            }
        }

        private void Pulse(Hero hero)
        {
            Emit(SimEventType.ClericPulse, hero.Position, Vector2.Zero, hero.Stats.Radius, 0);
            DamageArea(hero.Position, hero.Stats.Radius, hero.Stats.Damage);

            foreach (Hero ally in Heroes)
            {
                if (ally.IsDown || Vector2.Distance(ally.Position, hero.Position) > hero.Stats.Radius) continue;
                ally.Health = MathF.Min(ally.Stats.MaxHealth, ally.Health + hero.Stats.Heal);
            }
        }

        private void Shoot(Hero hero, Vector2 direction)
        {
            if (ProjectileCount == _projectiles.Length) Array.Resize(ref _projectiles, _projectiles.Length * 2);
            _projectiles[ProjectileCount++] = new Projectile
            {
                Id = _nextId++,
                Source = hero.Class,
                Position = hero.Position,
                PreviousPosition = hero.Position,
                Velocity = direction * hero.Stats.ProjectileSpeed,
                Damage = hero.Stats.Damage,
                Life = ProjectileLifetime,
                HitsLeft = hero.Stats.Pierce
            };
        }

        private void MoveProjectiles()
        {
            for (int p = ProjectileCount - 1; p >= 0; p--)
            {
                ref Projectile projectile = ref _projectiles[p];
                projectile.Position += projectile.Velocity * StepSeconds;
                projectile.Life -= StepSeconds;

                if (projectile.Source == HeroClass.Wizard) UpdateFirebolt(ref projectile);
                else UpdateArrow(ref projectile);

                bool outside = MathF.Abs(projectile.Position.X) > Config.RoomHalfSize.X ||
                               MathF.Abs(projectile.Position.Y) > Config.RoomHalfSize.Y;
                if (projectile.HitsLeft <= 0 || projectile.Life <= 0f || outside)
                    _projectiles[p] = _projectiles[--ProjectileCount];
            }
        }

        private void UpdateArrow(ref Projectile arrow)
        {
            float reach = Config.Ranger.Radius + Config.EnemyRadius;
            _grid.Query(arrow.Position, reach + Config.HeroRadius, _nearby);
            foreach (int i in _nearby)
            {
                if (arrow.HitsLeft <= 0) return;
                int id = _enemies[i].Id;
                if (_enemies[i].Health <= 0f || id == arrow.HitA || id == arrow.HitB) continue;
                if (Vector2.DistanceSquared(_enemies[i].Position, arrow.Position) > reach * reach) continue;

                arrow.HitB = arrow.HitA;
                arrow.HitA = id;
                arrow.HitsLeft--;
                DamageEnemy(i, arrow.Damage);
            }
        }

        private void UpdateFirebolt(ref Projectile bolt)
        {
            if (NearestEnemy(bolt.Position, Config.EnemyRadius) < 0) return;
            bolt.HitsLeft = 0;
            Emit(SimEventType.WizardExplosion, bolt.Position, Vector2.Zero, Config.Wizard.Radius, 0);
            DamageArea(bolt.Position, Config.Wizard.Radius, bolt.Damage);
        }

        private void DamageArea(Vector2 centre, float radius, float damage)
        {
            float reach = radius + Config.EnemyRadius;
            _grid.Query(centre, reach, _nearby);
            foreach (int i in _nearby)
                if (Vector2.DistanceSquared(_enemies[i].Position, centre) <= reach * reach)
                    DamageEnemy(i, damage);
        }

        private void DamageEnemy(int index, float damage)
        {
            ref Enemy enemy = ref _enemies[index];
            if (enemy.Health <= 0f) return;
            enemy.Health -= damage;
            if (enemy.Health > 0f)
            {
                Emit(SimEventType.EnemyHit, enemy.Position, Vector2.Zero, 0f, enemy.Id);
                return;
            }

            Kills++;
            Emit(SimEventType.EnemyDied, enemy.Position, Vector2.Zero, 0f, enemy.Id);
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
                _enemies[i] = _enemies[--EnemyCount];
                removed = true;
            }

            if (removed) _grid.Rebuild(_enemies, EnemyCount);
        }

        private void UpdateEnemies()
        {
            float spacing = Config.EnemyRadius * 2f;
            float reach = Config.EnemyRadius + Config.HeroRadius + 0.08f;

            for (int i = 0; i < EnemyCount; i++)
            {
                ref Enemy enemy = ref _enemies[i];
                enemy.AttackCooldown -= StepSeconds;

                int targetIndex = NearestLivingHero(enemy.Position);
                if (targetIndex < 0) return;
                Hero target = Heroes[targetIndex];

                Vector2 push = Vector2.Zero;
                _grid.Query(enemy.Position, spacing, _nearby);
                foreach (int other in _nearby)
                {
                    if (other == i) continue;
                    Vector2 offset = enemy.Position - _enemies[other].Position;
                    float distance = offset.Length();
                    if (distance >= spacing) continue;
                    // Two enemies on the same spot get opposite directions from their order.
                    Vector2 away = distance > 0.001f ? offset / distance : new Vector2(i < other ? 1f : -1f, 0f);
                    push += away * (1f - distance / spacing);
                }

                float gap = Vector2.Distance(enemy.Position, target.Position);
                Vector2 chase = gap > reach ? DirectionTo(enemy.Position, target.Position) : Vector2.Zero;
                Vector2 velocity = chase * enemy.Speed + push * 3f;
                enemy.Position = ClampToRoom(enemy.Position + velocity * StepSeconds, Config.EnemyRadius);

                if (gap <= reach + 0.05f && enemy.AttackCooldown <= 0f)
                {
                    enemy.AttackCooldown = Config.EnemyAttackCooldown;
                    HurtHero(targetIndex, enemy.Damage);
                }
            }
        }

        private void HurtHero(int index, float damage)
        {
            Hero hero = Heroes[index];
            hero.Health -= damage;
            Emit(SimEventType.HeroHurt, hero.Position, Vector2.Zero, 0f, index);
            if (hero.Health > 0f) return;

            hero.Health = 0f;
            hero.IsDown = true;
            hero.ReviveProgress = 0f;
            Emit(SimEventType.HeroDowned, hero.Position, Vector2.Zero, 0f, index);
            IsOver = Array.TrueForAll(Heroes, h => h.IsDown);
        }

        private void SpawnEnemies()
        {
            float perSecond = FillRoom
                ? 120f
                : Config.FirstWaveSpawnsPerSecond + Config.SpawnsPerSecondPerWave * (Wave - 1);
            _spawnDebt += perSecond * StepSeconds;

            while (_spawnDebt >= 1f)
            {
                _spawnDebt -= 1f;
                if (EnemyCount < _enemies.Length) SpawnEnemy();
            }
        }

        private void SpawnEnemy()
        {
            Vector2 position = FindSpawnPoint();
            int wavesPassed = Wave - 1;
            float speed = Config.EnemySpeed * (1f + Config.EnemySpeedGrowthPerWave * wavesPassed);
            _enemies[EnemyCount++] = new Enemy
            {
                Id = _nextId++,
                Position = position,
                PreviousPosition = position,
                Health = Config.EnemyHealth * (1f + Config.EnemyHealthGrowthPerWave * wavesPassed),
                Speed = MathF.Min(Config.MaxEnemySpeed, speed * _random.Range(0.85f, 1.2f)),
                Damage = Config.EnemyDamage * (1f + Config.EnemyDamageGrowthPerWave * wavesPassed)
            };
        }

        private Vector2 FindSpawnPoint()
        {
            // Near a wall most of a ring around the party is outside the room, so try several angles
            // and fall back to the far side, which always has space.
            for (int attempt = 0; attempt < 12; attempt++)
            {
                float angle = _random.Angle();
                Vector2 point = PartyPosition + new Vector2(MathF.Cos(angle), MathF.Sin(angle)) *
                    _random.Range(Config.MinSpawnDistance, Config.MinSpawnDistance + 3f);
                if (ClampToRoom(point, Config.EnemyRadius) == point) return point;
            }

            float side = PartyPosition.X > 0f ? -1f : 1f;
            return ClampToRoom(
                new Vector2(side * Config.RoomHalfSize.X, _random.Range(-1f, 1f) * Config.RoomHalfSize.Y),
                Config.EnemyRadius);
        }

        private int NearestEnemy(Vector2 from, float range)
        {
            int nearest = -1;
            float best = range + Config.EnemyRadius;
            best *= best;

            _grid.Query(from, range + Config.EnemyRadius, _nearby);
            foreach (int i in _nearby)
            {
                if (_enemies[i].Health <= 0f) continue;
                float distance = Vector2.DistanceSquared(_enemies[i].Position, from);
                if (distance > best) continue;
                best = distance;
                nearest = i;
            }

            return nearest;
        }

        private int NearestLivingHero(Vector2 from)
        {
            int nearest = -1;
            float best = float.MaxValue;
            for (int i = 0; i < Heroes.Length; i++)
            {
                if (Heroes[i].IsDown) continue;
                float distance = Vector2.DistanceSquared(Heroes[i].Position, from);
                if (distance >= best) continue;
                best = distance;
                nearest = i;
            }

            return nearest;
        }

        private Vector2 ClampToRoom(Vector2 point, float margin)
        {
            Vector2 limit = Config.RoomHalfSize - new Vector2(margin);
            return Vector2.Clamp(point, -limit, limit);
        }

        private static Vector2 DirectionTo(Vector2 from, Vector2 to)
        {
            Vector2 offset = to - from;
            float length = offset.Length();
            return length > 0.0001f ? offset / length : Vector2.UnitX;
        }

        private static Vector2 MoveTowards(Vector2 from, Vector2 to, float maxDistance)
        {
            Vector2 offset = to - from;
            float length = offset.Length();
            return length <= maxDistance ? to : from + offset / length * maxDistance;
        }

        private void Emit(SimEventType type, Vector2 position, Vector2 direction, float radius, int subject) =>
            _events.Add(new SimEvent(type, position, direction, radius, subject));
    }
}

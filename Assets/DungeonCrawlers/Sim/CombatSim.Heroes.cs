using System;
using System.Collections.Generic;
using System.Numerics;

namespace DungeonCrawlers.Sim
{
    // Automatic attacks, signature abilities and everything heroes leave on the battlefield.
    public sealed partial class CombatSim
    {
        private const float ProjectileLifetime = 1.6f;
        private const float VolleyTickSeconds = 0.25f;
        private const float SplitShotDegrees = 9f;

        /// <summary>Auto-cast waits for a crowd of this size. The boss alone counts as a crowd.</summary>
        private const int AutoCastCrowd = 5;

        private readonly bool[] _castRequests = new bool[PartySize];
        private readonly List<Vector2> _shatters = new List<Vector2>();
        private Projectile[] _projectiles = new Projectile[64];
        private int _projectileCount;
        private Zone[] _zones = new Zone[8];
        private int _zoneCount;
        private int _autoCastTurn;

        /// <summary>Uses signature abilities by itself, for one-handed play.</summary>
        public bool AutoCast { get; set; }

        public int ProjectileCount => _projectileCount;
        public ReadOnlySpan<Projectile> Projectiles => new ReadOnlySpan<Projectile>(_projectiles, 0, _projectileCount);
        public ReadOnlySpan<Zone> Zones => new ReadOnlySpan<Zone>(_zones, 0, _zoneCount);

        /// <summary>Uses a hero's signature ability on the next step, if it is ready and has something to do.</summary>
        public void RequestCast(int heroIndex)
        {
            if (!IsOver && !IsChoosing) _castRequests[heroIndex] = true;
        }

        private void CastSignatures()
        {
            for (int i = 0; i < PartySize; i++)
            {
                Hero hero = Heroes[i];
                hero.SignatureWait = MathF.Max(0f, hero.SignatureWait - StepSeconds);
                hero.TauntTime = MathF.Max(0f, hero.TauntTime - StepSeconds);
                if (hero.SignatureTime <= 0f) continue;
                hero.SignatureTime -= StepSeconds;
                if (hero.SignatureTime <= 0f) Emit(SimEventType.SignatureEnded, hero.Position, Vector2.Zero, 0f, i);
            }

            // One hero is considered per step, which spreads out the cost of looking for crowds.
            _autoCastTurn = (_autoCastTurn + 1) % PartySize;
            Hero considered = Heroes[_autoCastTurn];
            considered.SignatureUseful = considered.SignatureReady && WorthCasting(considered);
            if (AutoCast && considered.SignatureUseful) _castRequests[_autoCastTurn] = true;

            for (int i = 0; i < PartySize; i++)
            {
                if (!_castRequests[i]) continue;
                _castRequests[i] = false;
                Hero hero = Heroes[i];
                if (!hero.SignatureReady) continue;
                float previousTotal = hero.SignatureTotal;
                hero.SignatureTotal = 0f;
                if (!Cast(i))
                {
                    hero.SignatureTotal = previousTotal;
                    continue;
                }

                hero.SignatureUseful = false;
                hero.SignatureWait = hero.Stats.SignatureCooldown;
                // A Frost Nova does all its work at once; the others keep going.
                hero.SignatureTime = hero.Class == HeroClass.Wizard ? StepSeconds : hero.Stats.SignatureDuration;
            }
        }

        private bool WorthCasting(Hero hero)
        {
            switch (hero.Class)
            {
                case HeroClass.Ranger:
                case HeroClass.Wizard:
                    return FindCrowd(hero, out _) >= AutoCastCrowd;
                case HeroClass.Cleric:
                    float health = 0f, most = 0f;
                    foreach (Hero ally in Heroes)
                    {
                        if (ally.IsDown) continue;
                        health += ally.Health;
                        most += ally.Stats.MaxHealth;
                    }

                    return health < most * 0.7f;
                default:
                    return CrowdAt(hero.Position, hero.Stats.SignatureRadius) >= AutoCastCrowd;
            }
        }

        /// <returns>False if there was nothing to use the ability on, so it is not wasted.</returns>
        private bool Cast(int heroIndex)
        {
            Hero hero = Heroes[heroIndex];
            HeroStats stats = hero.Stats;
            switch (hero.Class)
            {
                case HeroClass.Knight:
                    hero.TauntTime = stats.SignatureDuration;
                    Emit(SimEventType.Taunt, hero.Position, Vector2.Zero, stats.SignatureRadius, heroIndex);
                    return true;

                case HeroClass.Ranger:
                    if (FindCrowd(hero, out Vector2 volleyTarget) == 0) return false;
                    AddZone(ZoneType.Volley, heroIndex, volleyTarget);
                    return true;

                case HeroClass.Wizard:
                    if (FindCrowd(hero, out Vector2 novaTarget) == 0) return false;
                    Emit(SimEventType.FrostNova, novaTarget, Vector2.Zero, stats.SignatureRadius, heroIndex);
                    Freeze(hero, novaTarget);
                    DamageArea(novaTarget, stats.SignatureRadius, stats.SignatureDamage, heroIndex);
                    return true;

                default:
                    AddZone(ZoneType.Sanctuary, heroIndex, hero.Position);
                    Emit(SimEventType.Sanctuary, hero.Position, Vector2.Zero, stats.SignatureRadius, heroIndex);
                    return true;
            }
        }

        private void AddZone(ZoneType type, int heroIndex, Vector2 position)
        {
            HeroStats stats = Heroes[heroIndex].Stats;
            Add(ref _zones, ref _zoneCount, new Zone
            {
                Type = type, HeroIndex = heroIndex, Position = position, Radius = stats.SignatureRadius,
                Life = stats.SignatureDuration
            });
        }

        private void Freeze(Hero wizard, Vector2 centre)
        {
            HeroStats stats = wizard.Stats;
            _grid.Query(centre, stats.SignatureRadius + MaxEnemyRadius, _nearby);
            foreach (int i in _nearby)
            {
                ref Enemy enemy = ref _enemies[i];
                if (!Touches(enemy, centre, stats.SignatureRadius)) continue;
                float seconds = stats.SignatureDuration * (enemy.Type == EnemyType.Boss ? Config.BossFreezeShare : 1f);
                enemy.FreezeTime = MathF.Max(enemy.FreezeTime, seconds);
                wizard.EnemiesFrozen++;
                wizard.SignatureTotal++;
            }
        }

        private int CrowdAt(Vector2 centre, float radius)
        {
            int crowd = 0;
            _grid.Query(centre, radius + MaxEnemyRadius, _inArea);
            foreach (int i in _inArea)
                if (_enemies[i].Health > 0f && Touches(_enemies[i], centre, radius))
                    crowd += _enemies[i].Type == EnemyType.Boss ? AutoCastCrowd : 1;
            return crowd;
        }

        /// <summary>Finds the enemy in range with the most others around it.</summary>
        private int FindCrowd(Hero hero, out Vector2 target)
        {
            target = default;
            int best = 0;
            _grid.Query(hero.Position, hero.Stats.Range, _nearby);
            foreach (int i in _nearby)
            {
                if (!Touches(_enemies[i], hero.Position, hero.Stats.Range)) continue;
                int crowd = CrowdAt(_enemies[i].Position, hero.Stats.SignatureRadius);
                if (crowd <= best) continue;
                best = crowd;
                target = _enemies[i].Position;
            }

            return best;
        }

        private void HeroAttacks()
        {
            for (int h = 0; h < PartySize; h++)
            {
                Hero hero = Heroes[h];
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
                        Sweep(h, direction);
                        break;
                    case HeroClass.Ranger:
                    case HeroClass.Wizard:
                        Shoot(h, direction);
                        break;
                    default:
                        Pulse(h);
                        break;
                }
            }
        }

        private void Sweep(int heroIndex, Vector2 direction)
        {
            Hero hero = Heroes[heroIndex];
            float range = hero.Stats.Range;
            Emit(SimEventType.KnightSweep, hero.Position, direction, range, 0);
            float minDot = MathF.Cos(hero.Stats.ArcDegrees * 0.5f * MathF.PI / 180f);

            _shatters.Clear();
            _grid.Query(hero.Position, range + MaxEnemyRadius, _nearby);
            foreach (int i in _nearby)
            {
                ref Enemy enemy = ref _enemies[i];
                if (enemy.Health <= 0f || !Touches(enemy, hero.Position, range)) continue;
                Vector2 away = DirectionTo(hero.Position, enemy.Position);
                if (Vector2.Dot(away, direction) < minDot) continue;

                float push = hero.Stats.Knockback * Config.StatsFor(enemy.Type).KnockbackTaken;
                enemy.Position = ClampToRoom(enemy.Position + away * push, enemy.Radius);
                if (enemy.FreezeTime > 0f)
                {
                    enemy.FreezeTime = 0f;
                    _shatters.Add(enemy.Position);
                }

                DamageEnemy(i, hero.Stats.Damage, heroIndex);
            }

            // Shattering waits until the sweep is finished, so ice always breaks from the blade itself.
            foreach (Vector2 position in _shatters)
            {
                Emit(SimEventType.Shatter, position, Vector2.Zero, Config.ShatterRadius, 0);
                DamageArea(position, Config.ShatterRadius, Config.ShatterDamage, heroIndex);
            }
        }

        private void Pulse(int heroIndex)
        {
            Hero hero = Heroes[heroIndex];
            Emit(SimEventType.ClericPulse, hero.Position, Vector2.Zero, hero.Stats.Radius, 0);
            DamageArea(hero.Position, hero.Stats.Radius, hero.Stats.Damage, heroIndex);
            foreach (Hero ally in Heroes)
                if (Vector2.Distance(ally.Position, hero.Position) <= hero.Stats.Radius) Heal(ally, hero.Stats.Heal, hero);
        }

        private void Shoot(int heroIndex, Vector2 direction)
        {
            Hero hero = Heroes[heroIndex];
            float middle = (hero.Stats.Shots - 1) * 0.5f;
            for (int shot = 0; shot < hero.Stats.Shots; shot++)
            {
                float angle = (shot - middle) * SplitShotDegrees * MathF.PI / 180f;
                Add(ref _projectiles, ref _projectileCount, new Projectile
                {
                    Id = _nextId++,
                    HeroIndex = heroIndex,
                    Source = hero.Class,
                    Position = hero.Position,
                    PreviousPosition = hero.Position,
                    Velocity = Rotate(direction, angle) * hero.Stats.ProjectileSpeed,
                    Damage = hero.Stats.Damage,
                    Life = ProjectileLifetime,
                    HitsLeft = hero.Stats.Pierce
                });
            }
        }

        private void MoveProjectiles()
        {
            for (int p = _projectileCount - 1; p >= 0; p--)
            {
                ref Projectile projectile = ref _projectiles[p];
                projectile.Position += projectile.Velocity * StepSeconds;
                projectile.Life -= StepSeconds;

                if (projectile.Source == HeroClass.Wizard) UpdateFirebolt(ref projectile);
                else UpdateArrow(ref projectile);

                if (projectile.HitsLeft <= 0 || projectile.Life <= 0f || IsOutside(projectile.Position))
                    _projectiles[p] = _projectiles[--_projectileCount];
            }
        }

        private void UpdateArrow(ref Projectile arrow)
        {
            float radius = Heroes[arrow.HeroIndex].Stats.Radius;
            _grid.Query(arrow.Position, radius + MaxEnemyRadius, _nearby);
            foreach (int i in _nearby)
            {
                if (arrow.HitsLeft <= 0) return;
                int id = _enemies[i].Id;
                if (_enemies[i].Health <= 0f || id == arrow.HitA || id == arrow.HitB) continue;
                if (!Touches(_enemies[i], arrow.Position, radius)) continue;

                arrow.HitB = arrow.HitA;
                arrow.HitA = id;
                arrow.HitsLeft--;
                DamageEnemy(i, arrow.Damage, arrow.HeroIndex);
            }
        }

        private void UpdateFirebolt(ref Projectile bolt)
        {
            if (NearestEnemy(bolt.Position, 0f) < 0) return;
            bolt.HitsLeft = 0;
            float radius = Heroes[bolt.HeroIndex].Stats.Radius;
            Emit(SimEventType.WizardExplosion, bolt.Position, Vector2.Zero, radius, 0);
            DamageArea(bolt.Position, radius, bolt.Damage, bolt.HeroIndex, burns: true);
        }

        private void UpdateZones()
        {
            for (int z = _zoneCount - 1; z >= 0; z--)
            {
                ref Zone zone = ref _zones[z];
                HeroStats stats = Heroes[zone.HeroIndex].Stats;

                if (zone.Type == ZoneType.Sanctuary)
                {
                    foreach (Hero hero in Heroes)
                        if (Vector2.Distance(hero.Position, zone.Position) <= zone.Radius)
                            Heroes[zone.HeroIndex].SignatureTotal += Heal(hero, stats.SignatureHeal * StepSeconds, Heroes[zone.HeroIndex]);
                }
                else if ((zone.NextTick -= StepSeconds) <= 0f)
                {
                    zone.NextTick += VolleyTickSeconds;
                    Emit(SimEventType.VolleyHit, zone.Position, Vector2.Zero, zone.Radius, zone.HeroIndex);
                    Heroes[zone.HeroIndex].SignatureTotal +=
                        DamageArea(zone.Position, zone.Radius, stats.SignatureDamage, zone.HeroIndex, marks: true);
                }

                zone.Life -= StepSeconds;
                if (zone.Life <= 0f) _zones[z] = _zones[--_zoneCount];
            }
        }

        /// <returns>The damage dealt to all enemies together.</returns>
        private float DamageArea(Vector2 centre, float radius, float damage, int heroIndex, bool burns = false,
            bool marks = false)
        {
            float total = 0f;
            _grid.Query(centre, radius + MaxEnemyRadius, _inArea);
            foreach (int i in _inArea)
            {
                ref Enemy enemy = ref _enemies[i];
                if (enemy.Health <= 0f || !Touches(enemy, centre, radius)) continue;
                if (burns)
                {
                    enemy.BurnTime = Config.BurnSeconds;
                    enemy.BurnedBy = heroIndex;
                }

                if (marks) enemy.MarkTime = Config.MarkSeconds;
                total += DamageEnemy(i, damage, heroIndex);
            }

            return total;
        }

        /// <returns>The health the enemy lost.</returns>
        private float DamageEnemy(int index, float damage, int heroIndex)
        {
            ref Enemy enemy = ref _enemies[index];
            if (enemy.Health <= 0f) return 0f;
            Hero hero = Heroes[heroIndex];
            if (enemy.MarkTime > 0f) damage *= Config.MarkedDamage;
            if (hero.Class == HeroClass.Cleric && Config.StatsFor(enemy.Type).IsUndead) damage *= Config.HolyDamage;

            float dealt = MathF.Min(damage, enemy.Health);
            hero.DamageDealt += dealt;
            enemy.Health -= damage;
            if (enemy.Health > 0f) Emit(SimEventType.EnemyHit, enemy.Position, Vector2.Zero, 0f, enemy.Id);
            return dealt;
        }

        /// <summary>Freezing, marks and fire run out over time. Fire also hurts while it lasts.</summary>
        private void UpdateAilments()
        {
            for (int i = 0; i < EnemyCount; i++)
            {
                ref Enemy enemy = ref _enemies[i];
                enemy.FreezeTime = MathF.Max(0f, enemy.FreezeTime - StepSeconds);
                enemy.MarkTime = MathF.Max(0f, enemy.MarkTime - StepSeconds);
                if (enemy.BurnTime <= 0f || enemy.Health <= 0f) continue;
                enemy.BurnTime -= StepSeconds;
                float burn = Config.BurnDamagePerSecond * StepSeconds;
                Heroes[enemy.BurnedBy].DamageDealt += MathF.Min(burn, enemy.Health);
                enemy.Health -= burn;
                // The last moment of fire still counts as burning, so Holy Fire works on this kill.
                if (enemy.Health <= 0f) enemy.BurnTime = MathF.Max(enemy.BurnTime, StepSeconds);
            }
        }

        private int NearestEnemy(Vector2 from, float range)
        {
            int nearest = -1;
            float best = float.MaxValue;
            _grid.Query(from, range + MaxEnemyRadius, _nearby);
            foreach (int i in _nearby)
            {
                if (_enemies[i].Health <= 0f || !Touches(_enemies[i], from, range)) continue;
                float distance = Vector2.Distance(_enemies[i].Position, from) - _enemies[i].Radius;
                if (distance >= best) continue;
                best = distance;
                nearest = i;
            }

            return nearest;
        }

        private static bool Touches(in Enemy enemy, Vector2 centre, float radius)
        {
            float reach = radius + enemy.Radius;
            return reach > 0f && Vector2.DistanceSquared(enemy.Position, centre) <= reach * reach;
        }

        private bool IsOutside(Vector2 position) =>
            MathF.Abs(position.X) > Config.RoomHalfSize.X || MathF.Abs(position.Y) > Config.RoomHalfSize.Y;

        private static Vector2 Rotate(Vector2 value, float radians)
        {
            float cos = MathF.Cos(radians), sin = MathF.Sin(radians);
            return new Vector2(value.X * cos - value.Y * sin, value.X * sin + value.Y * cos);
        }
    }
}

using System;
using System.Collections.Generic;
using System.Numerics;

namespace DungeonCrawlers.Sim
{
    // The room itself: pillars, and patches of floor that hurt heroes.
    public sealed partial class CombatSim
    {
        private const float PoolTickSeconds = 0.5f;

        /// <summary>Free floor between pillars, and between a pillar and a wall. The biggest boss fits through.</summary>
        private const float PillarGap = 3f;

        private readonly List<Pillar> _pillars = new List<Pillar>();
        private Hazard[] _hazards = new Hazard[16];
        private int _hazardCount;
        private float _nextEruption;

        /// <summary>Nobody walks through these, and they stop enemy shots. Heroes shoot past them.</summary>
        public IReadOnlyList<Pillar> Pillars => _pillars;

        public ReadOnlySpan<Hazard> Hazards => new ReadOnlySpan<Hazard>(_hazards, 0, _hazardCount);

        /// <summary>Seconds the party is still slowed by a web.</summary>
        public float WebTime { get; private set; }

        private void PlacePillars()
        {
            // What stands on a map drawn by hand is part of the drawing.
            if (Map?.Design != null) return;
            // On a map they stand in the great hall.
            Vector2 half = Map == null ? Config.RoomHalfSize : new Vector2(Map.Plan.HallWidth, Map.Plan.HallHeight) * 0.5f;
            // Not every spot is free, so this can end with fewer pillars than asked for.
            for (int attempt = 0; attempt < Config.PillarCount * 20 && _pillars.Count < Config.PillarCount; attempt++)
            {
                float radius = _random.Range(Config.MinPillarRadius, Config.MaxPillarRadius);
                Vector2 limit = half - new Vector2(radius + PillarGap);
                var position = new Vector2(_random.Range(-limit.X, limit.X), _random.Range(-limit.Y, limit.Y));
                // The party starts in the middle.
                bool free = position.Length() > radius + PillarGap;
                foreach (Pillar other in _pillars)
                    free &= Vector2.Distance(position, other.Position) > radius + other.Radius + PillarGap;
                if (free) _pillars.Add(new Pillar(position, radius));
            }
        }

        /// <summary>Moves a point out of any pillar. Pillars are far enough apart for one pass.</summary>
        private Vector2 PushOutOfPillars(Vector2 point, float margin)
        {
            foreach (Pillar pillar in _pillars)
            {
                float reach = pillar.Radius + margin;
                if (Vector2.DistanceSquared(point, pillar.Position) < reach * reach)
                    return pillar.Position + DirectionTo(pillar.Position, point) * reach;
            }

            return point;
        }

        /// <summary>Turns a walking direction along the side of a pillar instead of into it.</summary>
        private Vector2 AroundPillars(Vector2 position, Vector2 direction, float radius)
        {
            foreach (Pillar pillar in _pillars)
            {
                Vector2 toPillar = pillar.Position - position;
                float reach = pillar.Radius + radius + 0.05f;
                if (toPillar.LengthSquared() > reach * reach || Vector2.Dot(direction, toPillar) <= 0f) continue;
                Vector2 side = Vector2.Normalize(new Vector2(-toPillar.Y, toPillar.X));
                return Vector2.Dot(side, direction) >= 0f ? side : -side;
            }

            return direction;
        }

        private bool IsInPillar(Vector2 point)
        {
            foreach (Pillar pillar in _pillars)
                if (Vector2.DistanceSquared(point, pillar.Position) < pillar.Radius * pillar.Radius) return true;
            return false;
        }

        private void AddEruption(Vector2 position, float radius, float damage, float warning, HurtBy source, DamageKind kind) =>
            AddHazard(HazardType.Eruption, position, radius, damage, warning, 0f, source, kind);

        private void AddPool(Vector2 position, float damage, HurtBy source, DamageKind kind) =>
            AddHazard(HazardType.Pool, position, Config.PoolRadius, damage, Config.PoolWarningSeconds, Config.PoolSeconds, source, kind);

        /// <summary>On a map, dead enemies leave pools with gaps between them. Otherwise a hallway would stay closed.</summary>
        private bool HasPoolAt(Vector2 position)
        {
            if (Map == null) return false;
            foreach (Hazard hazard in Hazards)
                if (hazard.Type == HazardType.Pool && Vector2.Distance(hazard.Position, position) < Config.PoolRadius * Config.PoolGap) return true;
            return false;
        }

        private void AddHazard(HazardType type, Vector2 position, float radius, float damage, float warning, float life, HurtBy source, DamageKind kind) =>
            Add(ref _hazards, ref _hazardCount, new Hazard
            {
                Type = type, Position = position, Radius = radius, Damage = damage * Config.MarkedDamageScale,
                Warning = warning, WarningSeconds = warning, Life = life, Source = source, Kind = kind
            });

        /// <summary>Whatever this enemy was about to do is off.</summary>
        private void StopHazardsOf(int enemy)
        {
            for (int i = _hazardCount - 1; i >= 0; i--)
                if (_hazards[i].Owner == enemy + 1 && _hazards[i].Warning > 0f) _hazards[i] = _hazards[--_hazardCount];
        }

        private void UpdateHazards()
        {
            WebTime = MathF.Max(0f, WebTime - StepSeconds);
            EruptAtRandom();

            for (int i = _hazardCount - 1; i >= 0 && !IsOver; i--)
            {
                ref Hazard hazard = ref _hazards[i];
                if (hazard.Warning > 0f)
                {
                    hazard.Warning -= StepSeconds;
                    if (hazard.Warning > 0f) continue;
                    if (hazard.Type == HazardType.Eruption)
                    {
                        Emit(SimEventType.Eruption, hazard.Position, Vector2.Zero, hazard.Radius, (int)hazard.Kind);
                        if (hazard.IsStar) _landedStars.Add(hazard.Position);
                    }
                }

                if ((hazard.NextTick -= StepSeconds) <= 0f)
                {
                    hazard.NextTick += PoolTickSeconds;
                    for (int h = 0; h < PartySize; h++)
                        if (Vector2.Distance(Heroes[h].Position, hazard.Position) <= hazard.Radius) 
                            HurtHero(h, hazard.Damage * GroundDamageTaken(h) * (hazard.Type == HazardType.Pool ? PoolDamageTaken(Heroes[h]) : 1f), hazard.Source, hazard.Kind);
                }

                hazard.Life -= StepSeconds;
                if (hazard.Life <= 0f) _hazards[i] = _hazards[--_hazardCount];
            }
        }

        private float GroundDamageTaken(int heroIndex) =>
            MathF.Max(Config.LeastGroundDamage, 1f - TrinketBonus(heroIndex, TrinketKind.FirewalkerAnklet));

        /// <summary>On a pool, or where something is about to land.</summary>
        private bool IsDangerous(Vector2 position)
        {
            foreach (Hazard hazard in Hazards)
                if (Vector2.Distance(position, hazard.Position) <= hazard.Radius + 0.1f) return true;
            return false;
        }

        /// <summary>
        /// With the right trinket, the last hero gets out of an area as soon as the first: they run ahead of their place while
        /// the party walks, and don't fall back as long as that place is still dangerous.
        /// </summary>
        private bool Sprints(int heroIndex, Vector2 place, out Vector2 ahead)
        {
            Hero hero = Heroes[heroIndex];
            ahead = place;
            if (!_isWalking || _hazardCount == 0) return false;
            if (hero.Trinket?.Kind != TrinketKind.FirewalkerAnklet && hero.SecondTrinket?.Kind != TrinketKind.FirewalkerAnklet) return false;
            if (TrinketBonus(heroIndex, TrinketKind.FirewalkerAnklet) <= 0f) return false;
            bool isBurning = IsDangerous(hero.Position);
            if (!isBurning && !IsDangerous(place)) return false;
            ahead = place + _walk * Config.SprintLead;
            // Out of one danger is no reason to run into another.
            return isBurning || !IsDangerous(ahead);
        }

        private void EruptAtRandom()
        {
            if (Config.EruptionSeconds <= 0f) return;
            _nextEruption -= StepSeconds;
            if (_nextEruption > 0f) return;
            _nextEruption += Config.EruptionSeconds;
            float angle = _random.Angle();
            Vector2 offset = new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * _random.Range(0f, Config.EruptionSpread);
            float damage = Config.EruptionDamage * (1f + Config.EnemyDamageGrowthPerWave * (Wave - 1));
            // In a hallway most of them hit the rock. Moved to the floor, they would leave no way through.
            if (IsOutside(PartyPosition + offset) && Map != null) return;
            AddEruption(ClampToRoom(PartyPosition + offset, 0f), Config.EruptionRadius, damage, Config.EruptionWarningSeconds, HurtBy.Dungeon, Config.Dungeon.Element);
        }
    }
}

using System;
using System.Collections.Generic;
using System.Numerics;

namespace DungeonCrawlers.Sim
{
    // What only happens on maps drawn by hand: tombs, webs that close short cuts, halls full of fire, paths that sink, and
    // one puzzle across the whole floor.
    public sealed partial class CombatSim
    {
        private readonly List<Tomb> _tombs = new List<Tomb>();

        /// <summary>Tombs with an item instead of a boost.</summary>
        private readonly HashSet<Tomb> _richTombs = new HashSet<Tomb>();
        private float _nextCall;
        private float _nextSinking;
        private bool _designIsNews;

        /// <summary>Empty on every map without tombs.</summary>
        public IReadOnlyList<Tomb> Tombs => _tombs;

        /// <summary>The party has solved the great puzzle of this floor, so its boss has lost some of its health.</summary>
        public bool BossIsWeakened { get; private set; }

        // On all floors together.
        public int TombsOpened { get; private set; }
        public int WebsCut { get; private set; }

        /// <summary>What stands on the map to be used, in the order of the drawing.</summary>
        public IReadOnlyList<Device> Devices => _devices;
        private readonly List<Device> _devices = new List<Device>();
        public int DevicesUsed { get; private set; }

        /// <summary>The whole floor lies in the dark, also while the boss is there.</summary>
        public bool IsAlwaysDark => Map?.Design != null && Map.Design.IsDark;

        /// <summary>Where the light of the great lamp points, in radians.</summary>
        public float BeamAngle => (Time - _floorStart) / Config.BeamTurn * MathF.PI * 2f;

        /// <summary>Seconds until portals work again.</summary>
        public float PortalWait { get; private set; }

        /// <summary>Share of its health that the boss has lost before it comes.</summary>
        private float _bossWeakness;
        private Vector2 _slide;
        private float _nextTide;
        private int _tide;

        private DesignedMap FindDesign() =>
            Config.HasDesignedMaps && Config.Dungeon != null ? DesignedMap.For(Config.Dungeon.Kind, Config.Depth + Floor - 1) : null;

        private void FurnishDesign()
        {
            _tombs.Clear();
            _richTombs.Clear();
            BossIsWeakened = false;
            _designIsNews = Map.Design != null;
            _nextSinking = _nextTide = Time + Config.FirstSinking;
            FurnishDevices();
            foreach (Vector2 spot in Map.TombSpots) _tombs.Add(new Tomb(spot, Config.TombLockSeconds));
            for (int i = 0; i < Config.RichTombs && _tombs.Count > 0; i++) _richTombs.Add(_tombs[(int)(_mapRandom.Next() * _tombs.Count)]);
        }

        private void UpdateDesign()
        {
            if (Map.Design == null) return;
            if (_designIsNews)
            {
                _designIsNews = false;
                Emit(SimEventType.DesignedMapEntered, PartyPosition, Vector2.Zero, 1f, (int)Map.Design.Dungeon);
            }

            UpdateTombs();
            UpdateWebs();
            UpdateFireHalls();
            UpdateWater();
            UpdateDevices();
            UpdateFlow();
            UpdatePortals();
            UpdateBeam();
        }

        // Tombs

        private void UpdateTombs()
        {
            foreach (Tomb tomb in _tombs)
                if (WorkOn(tomb)) OpenTomb(tomb, Config.TombDead);

            // A boss calls those who are still at rest, one tomb after another. There is nothing left to find in those.
            if (!_bossArrived || IsEscaping || BossHealth <= 0f) _nextCall = Time + Config.TombCallSeconds;
            if (Time < _nextCall) return;
            _nextCall = Time + Config.TombCallSeconds;
            Tomb next = null;
            foreach (Tomb tomb in _tombs)
                if (!tomb.IsOpen && (next == null || Vector2.Distance(tomb.Position, PartyPosition) < Vector2.Distance(next.Position, PartyPosition))) next = tomb;
            if (next == null) return;
            next.IsOpen = true;
            Emit(SimEventType.TombCalled, next.Position, Vector2.Zero, 2f, _tombs.IndexOf(next));
            WakeDead(next, Config.TombCalled);
        }

        private void OpenTomb(Tomb tomb, int dead)
        {
            tomb.IsOpen = true;
            TombsOpened++;
            Emit(SimEventType.TombOpened, tomb.Position, Vector2.Zero, 2f, _tombs.IndexOf(tomb));
            if (_richTombs.Contains(tomb)) DropItem(tomb.Position, Rarity.Magic);
            else Scatter(0, 1, tomb.Position);
            WakeDead(tomb, dead);
        }

        /// <summary>They need a moment to climb out.</summary>
        private void WakeDead(Tomb tomb, int count)
        {
            for (int i = 0; i < count && EnemyCount < _enemies.Length; i++)
            {
                float angle = i * MathF.PI * 2f / count;
                AddEnemy(EnemyType.Skeleton, ClampToRoom(tomb.Position + new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * 1.4f, 0.5f));
                _enemies[EnemyCount - 1].FreezeTime = Config.TombRiseSeconds;
            }
        }

        // Webs

        private void UpdateWebs()
        {
            for (int i = 0; i < Map.Webs.Count; i++)
            {
                WebWall web = Map.Webs[i];
                if (web.IsCut) continue;
                Vector2 min = Map.MinOf(web.Cells);
                Vector2 edge = Vector2.Clamp(PartyPosition, min, min + new Vector2(web.Cells.Width, web.Cells.Height));
                if (Vector2.Distance(edge, PartyPosition) > Config.WebReach) continue;
                web.Progress += StepSeconds / Config.WebCutSeconds;
                if (web.Progress < 1f) continue;
                Map.Cut(web);
                WebsCut++;
                _toParty.Lead(PartyPosition);
                Emit(SimEventType.WebCut, web.Position, Vector2.Zero, 3f, i);
            }
        }

        // Fire

        /// <summary>One hall after the other, always in the same beat, so that it can be learned.</summary>
        private void UpdateFireHalls()
        {
            for (int i = 0; i < Map.FireHalls.Count; i++)
            {
                FireHall hall = Map.FireHalls[i];
                SweepKind kind = Map.Design.Sweep;
                bool isCannon = kind == SweepKind.Cannon;
                float beat = Config.FireBeat, time = isCannon ? Time - hall.FiresAt : (Time - _floorStart + beat * (1f - (float)i / Map.FireHalls.Count)) % beat;
                float warning = isCannon ? Config.CannonWarning : Config.FireWarning, speed = SpeedOf(kind);
                float running = time - warning;
                bool wasWarning = hall.Warning > 0f, wasBurning = hall.Front >= 0f;
                hall.Warning = running < 0f && time >= 0f ? 1f - time / warning : 0f;
                hall.Front = running >= 0f && running * speed <= hall.Length ? running * speed : -1f;
                bool isNear = hall.Contains(PartyPosition, Sight);
                Vector2 bellows = BellowsOf(hall);
                if (isNear && hall.Warning > 0f && !wasWarning) Emit(SimEventType.FireWarned, bellows, Vector2.Zero, 2f, i);
                if (hall.Front < 0f) continue;
                if (!wasBurning)
                {
                    hall.Burnt.Clear();
                    if (isNear) Emit(SimEventType.FireStarted, bellows, Vector2.Zero, 3f, i);
                }

                Burn(hall, kind);
            }
        }

        private float SpeedOf(SweepKind kind) =>
            kind == SweepKind.Boulder ? Config.BoulderSpeed : kind == SweepKind.Wave ? Config.WaveSpeed : kind == SweepKind.Cannon ? Config.CannonSpeed : Config.FireSpeed;

        private static Vector2 BellowsOf(FireHall hall)
        {
            Vector2 middle = (hall.Min + hall.Max) * 0.5f, half = hall.IsSideways ? new Vector2(hall.Length * 0.5f, 0f) : new Vector2(0f, hall.Length * 0.5f);
            return hall.IsReversed ? middle + half : middle - half;
        }

        private bool IsInFire(FireHall hall, Vector2 place) => hall.Contains(place) && hall.Along(place) is var along && along <= hall.Front && along > hall.Front - Config.FireDepth;

        private void Burn(FireHall hall, SweepKind kind)
        {
            float share = kind == SweepKind.Boulder ? Config.BoulderEnemyShare : kind == SweepKind.Wave ? Config.WaveEnemyShare : kind == SweepKind.Cannon ? Config.CannonEnemyShare : Config.FireEnemyShare;
            float bossShare = kind == SweepKind.Cannon ? Config.CannonBossShare : Config.FireBossShare;
            if (kind == SweepKind.Wave) CarryAway(hall);
            for (int h = 0; h < PartySize; h++)
            {
                // Heroes count from -1 down, because enemies have the other numbers.
                if (kind == SweepKind.Wave || Heroes[h].IsDown || !IsInFire(hall, Heroes[h].Position) || !hall.Burnt.Add(-1 - h)) continue;
                HurtHero(h, Config.FireDamage * (1f + Config.EnemyDamageGrowthPerWave * (Wave - 1)) * Config.MarkedDamageScale, HurtBy.Dungeon, kind == SweepKind.Boulder ? DamageKind.Physical : DamageKind.Fire);
            }

            for (int i = 0; i < EnemyCount; i++)
            {
                Enemy enemy = _enemies[i];
                if (enemy.Health <= 0f || !IsInFire(hall, enemy.Position) || !hall.Burnt.Add(enemy.Id)) continue;
                Smite(i, enemy.MaxHealth * (enemy.IsBoss ? bossShare : share));
            }
        }

        /// <summary>The wave takes everyone it reaches along to the end of the hall. A boss is too heavy.</summary>
        private void CarryAway(FireHall hall)
        {
            Vector2 way = (hall.IsSideways ? Vector2.UnitX : Vector2.UnitY) * ((hall.IsReversed ? -1f : 1f) * Config.WaveSpeed * StepSeconds);
            if (IsInFire(hall, PartyPosition)) PartyPosition = ClampToRoom(PartyPosition + way, 1f);
            for (int i = 0; i < EnemyCount; i++)
                if (!_enemies[i].IsBoss && IsInFire(hall, _enemies[i].Position)) _enemies[i].Position = ClampToRoom(_enemies[i].Position + way, _enemies[i].Radius);
        }

        // Water

        private void UpdateWater()
        {
            if (Map.Design.Water == WaterKind.Rises) UpdateCauseways();
            else if (Map.Design.Water == WaterKind.Tide) UpdateTide();
        }

        /// <summary>One path goes, comes back, and then the other one goes. Both are there for a moment in between.</summary>
        private void UpdateTide()
        {
            Causeway path = Map.Causeways[_tide % Map.Causeways.Count];
            if (path.IsGone)
            {
                if (Time < _nextTide) return;
                Map.Drain(path);
                _toParty.Lead(PartyPosition);
                _tide++;
                _nextTide = Time + Config.TideBoth;
                Emit(SimEventType.CausewayRose, path.Middle, Vector2.Zero, 3f, 0);
                return;
            }

            if (!path.IsSinking && Time >= _nextTide - Config.TideWarning)
            {
                path.IsSinking = true;
                Emit(SimEventType.CausewaySinks, path.Middle, Vector2.Zero, 3f, 0);
            }

            if (Time < _nextTide || !TakePath(path)) return;
            _nextTide = Time + Config.TideGone;
        }

        private void UpdateCauseways()
        {
            if (IsEscaping || Time < _nextSinking) return;
            Causeway next = null;
            foreach (Causeway causeway in Map.Causeways)
                if (!causeway.IsGone)
                {
                    next = causeway;
                    break;
                }

            if (next == null) return;
            if (!next.IsSinking)
            {
                next.IsSinking = true;
                _nextSinking = Time + Config.SinkingWarning;
                Emit(SimEventType.CausewaySinks, next.Middle, Vector2.Zero, 3f, 0);
                return;
            }

            if (TakePath(next)) _nextSinking = Time + Config.SecondsBetweenSinkings;
        }

        /// <returns>False while somebody is still on it.</returns>
        private bool TakePath(Causeway next)
        {
            // Nobody is left in the water, and a boss is too heavy to wash away.
            if (Array.Exists(Heroes, h => IsOn(next, h.Position)) || IsOn(next, PartyPosition)) return false;
            foreach (Enemy enemy in Enemies)
                if (enemy.IsBoss && IsOn(next, enemy.Position)) return false;
            var cells = new HashSet<int>(next.Cells);
            Map.Sink(next);
            _toParty.Lead(PartyPosition);
            Emit(SimEventType.CausewayGone, next.Middle, Vector2.Zero, 3f, 0);

            for (int i = 0; i < EnemyCount; i++)
            {
                ref Enemy enemy = ref _enemies[i];
                if (!cells.Contains(Map.CellAt(enemy.Position)) || Config.StatsFor(enemy.Type).PassesWalls) continue;
                Vector2 shore = ClampToRoom(enemy.Position, enemy.Radius);
                if (Vector2.Distance(shore, enemy.Position) < 2f) enemy.Position = shore;
                else Smite(i, enemy.MaxHealth * 10f);
            }

            // What lay there drifts to the party.
            for (int i = 0; i < GemCount; i++) _gems[i].IsPulled |= cells.Contains(Map.CellAt(_gems[i].Position));
            for (int i = 0; i < _pickupCount; i++) _pickups[i].IsPulled |= cells.Contains(Map.CellAt(_pickups[i].Position));
            return true;
        }

        private bool IsOn(Causeway causeway, Vector2 place)
        {
            const float near = 1.2f;
            for (int dy = -1; dy <= 1; dy++)
            for (int dx = -1; dx <= 1; dx++)
                if (causeway.Cells.Contains(Map.CellAt(place + new Vector2(dx, dy) * near))) return true;
            return false;
        }

        // The great puzzle

        private void WeakenBoss()
        {
            BossIsWeakened = true;
            WeakenBoss(Config.WeakenedShare);
            Emit(SimEventType.BossWeakened, Puzzle.Position, Vector2.Zero, 3f, 0);
        }

        private void WeakenBoss(float share)
        {
            _bossWeakness += share;
            for (int i = 0; i < EnemyCount; i++)
                if (_enemies[i].Type == EnemyType.Boss) Weaken(ref _enemies[i], share);
        }

        private static void Weaken(ref Enemy boss, float share) => boss.Health = MathF.Max(1f, boss.Health - boss.MaxHealth * share);
    }
}

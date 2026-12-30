using System;
using System.Numerics;

namespace DungeonCrawlers.Sim
{
    // What a boss does, and whatever it makes for its fight. The numbers are in SimConfig, the routines in Dungeon.
    public sealed partial class CombatSim
    {
        /// <summary>A charge that gets less far than this share of its way has run into something.</summary>
        private const float CrashShare = 0.4f;

        /// <summary>A boss under the floor surfaces this close to the middle of the party.</summary>
        private const float SurfaceReach = 0.5f;

        /// <summary>Quiet moment after a boss has changed, so nobody misses it.</summary>
        private const float ChangeSeconds = 0.8f;
        /// <summary>Moves that stay around the boss wait until a hero is this close.</summary>
        private const float BossSight = 7f;
        private const float EggDistance = 1.3f;

        private float _spiralAngle;
        private float _spiralDebt;
        private float _bossTimer;
        private int _bossTurn;
        private Vector2 _bossAim = Vector2.UnitX;
        private Vector2 _judgedSpot;
        private float _shriekTurn;

        /// <summary>Way to go before a galloping boss leaves the next fire.</summary>
        private float _nextHoof;
        private readonly bool[] _hitByCharge = new bool[PartySize];

        public BossAction BossAction { get; private set; }

        /// <summary>Where a charge or a fan of shots goes, from the moment the boss warns of it.</summary>
        public Vector2 BossAim => _bossAim;
        public bool BossIsEnraged { get; private set; }

        /// <summary>The boss has lost enough health to use its last moves.</summary>
        public bool BossHasChanged { get; private set; }

        /// <summary>Lanterns that still protect the boss.</summary>
        public int LanternCount { get; private set; }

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

        /// <summary>How long the boss warns of its attack this time.</summary>
        public float BossWarning { get; private set; }

        /// <summary>Waves of an attack that comes in several, and rides of a gallop, that are still to come.</summary>
        public int BossWavesLeft { get; private set; }

        /// <summary>The boss is in the middle of several charges.</summary>
        public bool BossGallops { get; private set; }

        private void ResetBoss()
        {
            BossGallops = false;
            BossWavesLeft = 0;
            BossIsEnraged = BossHasChanged = false;
            BossAction = BossAction.Chase;
            LanternCount = 0;
            _bossTurn = 0;
        }

        /// <summary>The share of all damage that gets through to this enemy. Only a boss's changes.</summary>
        internal float BossOpenness(in Enemy enemy)
        {
            if (enemy.Type != EnemyType.Boss) return 1f;
            if (BossAction == BossAction.Dive) return Config.BossDiveDamage;
            return (LanternCount > 0 ? Config.BossLanternDamage : 1f) * (BossAction == BossAction.Dazed ? Config.BossDazedDamage : 1f);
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

            if (!BossHasChanged && boss.Health < boss.MaxHealth * Config.BossChangesBelow)
            {
                BossHasChanged = true;
                _bossTurn = 0;
                if (BossAction == BossAction.Chase) _bossTimer = ChangeSeconds;
                Emit(SimEventType.BossChanged, boss.Position, Vector2.Zero, boss.Radius, boss.Id);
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

                    Emit(SimEventType.BossShot, boss.Position, Vector2.Zero, boss.Radius, boss.Id);
                    ReturnToChase();
                    return true;

                case BossAction.WarnCharge:
                    if (_bossTimer > 0f) return true;
                    BossAction = BossAction.Charge;
                    _bossTimer = Config.BossChargeSeconds;
                    _nextHoof = 0f;
                    Array.Clear(_hitByCharge, 0, PartySize);
                    Emit(SimEventType.BossCharged, boss.Position, _bossAim, boss.Radius, boss.Id);
                    return true;

                case BossAction.Charge:
                    Charge(ref boss, target);
                    return true;

                case BossAction.Shriek:
                    if (_bossTimer > 0f) return true;
                    Shriek(boss);
                    return true;

                case BossAction.Breathes:
                    if (_bossTimer <= 0f) Daze(boss, Config.BossDazedSeconds);
                    return true;

                case BossAction.Gulp:
                    if (_bossTimer > 0f) return true;
                    Emit(SimEventType.BossGulped, boss.Position, Vector2.Zero, Config.GulpRadius, boss.Id);
                    ReturnToChase();
                    return true;

                case BossAction.Judges:
                    if (_bossTimer > 0f) return true;
                    if (--BossWavesLeft > 0) Judge();
                    else ReturnToChase();
                    return true;

                case BossAction.WarnFan:
                    if (_bossTimer > 0f) return true;
                    float middle = MathF.Atan2(_bossAim.Y, _bossAim.X);
                    for (int i = 0; i < Config.BossFanShots; i++)
                        BossShoots(boss, middle + (i / (Config.BossFanShots - 1f) - 0.5f) * Config.BossFanDegrees * MathF.PI / 180f);
                    Emit(SimEventType.BossShot, boss.Position, _bossAim, boss.Radius, boss.Id);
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
                        Emit(SimEventType.BossShot, boss.Position, Vector2.Zero, boss.Radius, boss.Id);
                    }

                    if (_bossTimer <= 0f) ReturnToChase();
                    return true;

                case BossAction.Dive:
                    if (_bossTimer > 0f && Vector2.Distance(boss.Position, PartyPosition) > SurfaceReach)
                    {
                        Vector2 way = AroundPillars(boss.Position, Chase(boss, Config.Boss, PartyPosition), boss.Radius);
                        boss.Position = ClampToRoom(boss.Position + way * Config.BossDiveSpeed * StepSeconds, boss.Radius);
                        return true;
                    }

                    BossAction = BossAction.Surface;
                    _bossTimer = Config.BossWarningSeconds;
                    AddEruption(boss.Position, Config.BossSurfaceRadius, Config.BossSurfaceDamage, Config.BossWarningSeconds, HurtBy.BossArea, Config.BossKind);
                    return true;

                case BossAction.Surface:
                    if (_bossTimer > 0f) return true;
                    Emit(SimEventType.BossSurfaced, boss.Position, Vector2.Zero, Config.BossSurfaceRadius, boss.Id);
                    ReturnToChase();
                    return true;

                default:
                    if (_bossTimer <= 0f) ReturnToChase();
                    return true;
            }
        }

        private void Charge(ref Enemy boss, Hero target)
        {
            Vector2 from = boss.Position;
            float stride = Config.BossChargeSpeed * StepSeconds;
            boss.Position = ClampToRoom(from + _bossAim * stride, boss.Radius);
            for (int i = 0; i < PartySize; i++)
            {
                if (_hitByCharge[i] || !Touches(boss, Heroes[i].Position, Config.HeroRadius)) continue;
                _hitByCharge[i] = true;
                HurtHero(i, Config.BossChargeDamage * Config.MarkedDamageScale, HurtBy.BossCharge, DamageKind.Physical);
            }

            if (BossGallops) LeaveFire(from);
            bool crashed = Vector2.Dot(boss.Position - from, _bossAim) < stride * CrashShare;
            if (!crashed && _bossTimer > 0f) return;
            if (BossGallops && --BossWavesLeft > 0)
            {
                _bossAim = DirectionTo(boss.Position, target.Position);
                WarnCharge(boss, Config.GallopTurnSeconds);
                return;
            }

            // The last ride leaves even a horse out of breath.
            if (crashed || BossGallops) Daze(boss, Config.BossDazedSeconds);
            else ReturnToChase();
            BossGallops = false;
        }

        private void WarnCharge(in Enemy boss, float seconds)
        {
            BossAction = BossAction.WarnCharge;
            _bossTimer = BossWarning = seconds;
            Emit(SimEventType.BossWarnCharge, boss.Position, _bossAim, Config.BossChargeSpeed * Config.BossChargeSeconds, boss.Id);
        }

        /// <summary>Where the hooves were, fire breaks out a moment later.</summary>
        private void LeaveFire(Vector2 hooves)
        {
            _nextHoof -= Config.BossChargeSpeed * StepSeconds;
            if (_nextHoof > 0f) return;
            _nextHoof = Config.GallopFireRadius * 2f;
            AddEruption(hooves, Config.GallopFireRadius, Config.GallopFireDamage, Config.GallopFireSeconds, HurtBy.BossArea, Config.BossKind);
        }

        /// <summary>Shots in all directions but one. The gap then moves on, and the party has to go with it.</summary>
        private void Shriek(in Enemy boss)
        {
            float gap = MathF.Atan2(_bossAim.Y, _bossAim.X), half = Config.ShriekGapDegrees * 0.5f * MathF.PI / 180f;
            for (int i = 0; i < Config.ShriekShots; i++)
                BossShoots(boss, gap + half + (MathF.PI * 2f - half * 2f) * i / (Config.ShriekShots - 1f));
            Emit(SimEventType.BossShrieked, boss.Position, _bossAim, boss.Radius, boss.Id);
            if (--BossWavesLeft <= 0)
            {
                ReturnToChase();
                return;
            }

            _bossAim = Turned(_bossAim, _shriekTurn);
            _bossTimer = BossWarning = Config.ShriekWaveSeconds;
        }

        private static Vector2 Turned(Vector2 way, float radians)
        {
            float sin = MathF.Sin(radians), cos = MathF.Cos(radians);
            return new Vector2(way.X * cos - way.Y * sin, way.X * sin + way.Y * cos);
        }

        /// <summary>Fire goes across half of the hall like the hand of a clock. Behind the boss it is safe.</summary>
        private void Breathe(in Enemy boss)
        {
            float side = _random.Next() < 0.5f ? -1f : 1f;
            float middle = MathF.Atan2(_bossAim.Y, _bossAim.X);
            for (int step = 0; step < Config.BreathSteps; step++)
            {
                float angle = middle + side * (step / (Config.BreathSteps - 1f) - 0.5f) * Config.BreathDegrees * MathF.PI / 180f;
                for (int i = 0; i < Config.BreathLength; i++)
                    EruptFrom(boss.Position, angle, Config.Boss.Radius + Config.BreathRadius * (2 * i + 1), Config.BreathRadius, Config.BreathDamage,
                        Config.BossWarningSeconds + Config.BreathWait * step);
            }
        }

        /// <summary>Light falls on every other square around the party, and the next wave on the squares between them.</summary>
        private void Judge()
        {
            _bossTimer = BossWarning = Config.JudgementSeconds;
            // Squares that stay where they are from wave to wave, so the safe ones are next to the ones that were hit.
            float size = Config.JudgementRadius * 2f;
            for (int x = -Config.JudgementColumns; x <= Config.JudgementColumns; x++)
            for (int y = -Config.JudgementRows; y <= Config.JudgementRows; y++)
            {
                // The first wave starts with the square under the party.
                if (((x + y + Config.JudgementWaves - BossWavesLeft) & 1) != 0) continue;
                Vector2 point = _judgedSpot + new Vector2(x, y) * size;
                if (IsOutside(point) || IsInPillar(point)) continue;
                AddEruption(point, Config.JudgementRadius, Config.JudgementDamage, Config.JudgementSeconds, HurtBy.BossArea, Config.BossKind);
            }
        }

        /// <summary>How fast the party slides towards a boss that breathes in.</summary>
        private Vector2 PullOfBoss()
        {
            if (BossAction != BossAction.Gulp) return Vector2.Zero;
            for (int i = 0; i < EnemyCount; i++)
            {
                if (_enemies[i].Type != EnemyType.Boss) continue;
                if (_enemies[i].FreezeTime > 0f || _enemies[i].StopTime > 0f || !Sees(_enemies[i].Position, PartyPosition)) break;
                Vector2 way = _enemies[i].Position - PartyPosition;
                float distance = way.Length();
                return distance < 0.5f || distance > Config.GulpReach ? Vector2.Zero : way / distance * Config.GulpPull;
            }

            return Vector2.Zero;
        }

        private void Daze(in Enemy boss, float seconds)
        {
            BossAction = BossAction.Dazed;
            _bossTimer = seconds;
            Emit(SimEventType.BossDazed, boss.Position, _bossAim, boss.Radius, boss.Id);
        }

        private BossMove NextBossMove(float distance)
        {
            BossMove[] moves = BossHasChanged ? Config.BossLastMoves : Config.BossMoves;
            int turn = _bossTurn % (moves.Length + (Config.BossKnowsDeepMove ? 1 : 0));
            BossMove move = turn < moves.Length ? moves[turn] : Config.BossDeepMove;
            // Kept for later while nobody is close enough to see it.
            if (HappensAround(move) && distance > BossSight) return moves[(turn + 1) % moves.Length];
            _bossTurn++;
            return move;
        }

        private static bool HappensAround(BossMove move) =>
            move == BossMove.Rings || move == BossMove.FireLines || move == BossMove.Eggs || move == BossMove.Lanterns ||
            move == BossMove.Shriek || move == BossMove.Breath || move == BossMove.Gulp;

        private void StartBossAttack(ref Enemy boss, Hero target)
        {
            _bossTimer = BossWarning = Config.BossWarningSeconds;
            // Aimed attacks keep the direction they start with, so moving during the warning dodges them.
            _bossAim = DirectionTo(boss.Position, target.Position);
            switch (NextBossMove(Vector2.Distance(boss.Position, target.Position)))
            {
                case BossMove.Burst:
                    BossAction = BossAction.WarnBurst;
                    Emit(SimEventType.BossWarnBurst, boss.Position, Vector2.Zero, boss.Radius * 2f, boss.Id);
                    break;

                case BossMove.Charge:
                    WarnCharge(boss, Config.BossWarningSeconds);
                    break;

                case BossMove.Gallop:
                    BossGallops = true;
                    BossWavesLeft = Config.GallopRides;
                    WarnCharge(boss, Config.BossWarningSeconds);
                    break;

                case BossMove.Shriek:
                    BossAction = BossAction.Shriek;
                    BossWavesLeft = Config.ShriekWaves;
                    _bossTimer = BossWarning = Config.ShriekWarningSeconds;
                    _shriekTurn = (_random.Next() < 0.5f ? -1f : 1f) * Config.ShriekTurnDegrees * MathF.PI / 180f;
                    // Not far from where the party stands, but it has to move.
                    _bossAim = Turned(_bossAim, _shriekTurn);
                    Emit(SimEventType.BossWarnShriek, boss.Position, _bossAim, Config.BossFanLength, boss.Id);
                    break;

                case BossMove.Breath:
                    Breathe(boss);
                    Emit(SimEventType.BossWarnFloor, boss.Position, Vector2.Zero, boss.Radius, boss.Id);
                    BossAction = BossAction.Breathes;
                    _bossTimer += Config.BreathWait * Config.BreathSteps;
                    break;

                case BossMove.Gulp:
                    BossAction = BossAction.Gulp;
                    _bossTimer = BossWarning = Config.GulpSeconds;
                    AddEruption(boss.Position, Config.GulpRadius, Config.GulpDamage, Config.GulpSeconds, HurtBy.BossArea, Config.BossKind);
                    Emit(SimEventType.BossInhaled, boss.Position, Vector2.Zero, Config.GulpReach, boss.Id);
                    break;

                case BossMove.Judgement:
                    BossAction = BossAction.Judges;
                    BossWavesLeft = Config.JudgementWaves;
                    _judgedSpot = PartyPosition;
                    Judge();
                    Emit(SimEventType.BossWarnFloor, boss.Position, Vector2.Zero, boss.Radius, boss.Id);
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
                        if (!hero.IsDown) AddEruption(hero.Position, Config.EruptionRadius, Config.BossEruptionDamage, Config.BossEruptionWarningSeconds, HurtBy.BossArea, Config.BossKind);
                    Emit(SimEventType.BossWarnFloor, boss.Position, Vector2.Zero, boss.Radius, boss.Id);
                    ReturnToChase();
                    break;

                case BossMove.Pools:
                    for (int i = 0; i < Config.BossPools; i++)
                    {
                        float angle = _random.Angle();
                        Vector2 offset = new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * _random.Range(0f, Config.EruptionSpread);
                        if (Map == null || !IsOutside(PartyPosition + offset)) AddPool(ClampToRoom(PartyPosition + offset, 0f), Config.BossPoolDamage, HurtBy.BossArea, Config.BossKind);
                    }

                    Emit(SimEventType.BossWarnFloor, boss.Position, Vector2.Zero, boss.Radius, boss.Id);
                    ReturnToChase();
                    break;

                case BossMove.Rings:
                    SendRings(boss.Position);
                    Emit(SimEventType.BossWarnFloor, boss.Position, Vector2.Zero, boss.Radius, boss.Id);
                    ReturnToChase();
                    break;

                case BossMove.FireLines:
                    SendFireLines(boss.Position);
                    Emit(SimEventType.BossWarnFloor, boss.Position, Vector2.Zero, boss.Radius, boss.Id);
                    Daze(boss, Config.BossWarningSeconds + Config.FireLineTurnSeconds + Config.FireLineWait * Config.FireLineLength);
                    break;

                case BossMove.Eggs:
                    PutAround(EnemyType.Egg, boss.Position, Config.BossEggs, boss.Radius + EggDistance, Config.EggSeconds, SimEventType.EggLaid);
                    ReturnToChase();
                    break;

                case BossMove.Lanterns:
                    // Only the missing ones, or a party that is slow to break them faces more and more.
                    PutAround(EnemyType.SoulLantern, boss.Position, Config.BossLanterns - LanternCount, Config.BossLanternDistance, Config.LanternSeconds, SimEventType.LanternRaised);
                    ReturnToChase();
                    break;

                case BossMove.Dive:
                    BossAction = BossAction.Dive;
                    _bossTimer = Config.BossDiveSeconds;
                    Emit(SimEventType.BossDived, boss.Position, Vector2.Zero, boss.Radius, boss.Id);
                    break;

                default:
                    for (int i = 0; i < Config.BossSummons; i++) AddEnemy(Config.BossSummon, FindSpawnPoint());
                    Emit(SimEventType.BossSummoned, boss.Position, Vector2.Zero, boss.Radius, boss.Id);
                    ReturnToChase();
                    break;
            }
        }

        private void WarnFan(in Enemy boss)
        {
            BossAction = BossAction.WarnFan;
            Emit(SimEventType.BossWarnFan, boss.Position, _bossAim, Config.BossFanLength, boss.Id);
        }

        /// <summary>The floor between two rings stays whole, and where a ring has been it is safe again.</summary>
        private void SendRings(Vector2 centre)
        {
            for (int ring = 0; ring < Config.BossRings; ring++)
            {
                float distance = Config.BossRingSpacing * (ring + 1);
                int count = (int)(MathF.PI * distance / Config.BossRingRadius);
                float start = _random.Angle();
                for (int i = 0; i < count; i++)
                    EruptFrom(centre, start + i * MathF.PI * 2f / count, distance, Config.BossRingRadius, Config.BossRingDamage,
                        Config.BossWarningSeconds + Config.BossRingWait * ring);
            }
        }

        /// <summary>Four lines, one of them at the target, and then four more between them.</summary>
        private void SendFireLines(Vector2 centre)
        {
            float start = MathF.Atan2(_bossAim.Y, _bossAim.X);
            for (int line = 0; line < 8; line++)
            {
                // The second four start an eighth of a circle further.
                float angle = start + (line + (line < 4 ? 0f : 0.5f)) * MathF.PI * 0.5f;
                float warning = Config.BossWarningSeconds + (line < 4 ? 0f : Config.FireLineTurnSeconds);
                for (int i = 0; i < Config.FireLineLength; i++)
                    EruptFrom(centre, angle, Config.Boss.Radius + Config.FireLineRadius * (2 * i + 1), Config.FireLineRadius, Config.FireLineDamage,
                        warning + Config.FireLineWait * i);
            }
        }

        /// <summary>Stops at walls, and nothing breaks out of the inside of a pillar.</summary>
        private void EruptFrom(Vector2 centre, float angle, float distance, float radius, float damage, float warning)
        {
            Vector2 point = centre + new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * distance;
            if (IsOutside(point) || IsInPillar(point) || !Sees(centre, point)) return;
            AddEruption(point, radius, damage, warning, HurtBy.BossArea, Config.BossKind);
        }

        private void PutAround(EnemyType type, Vector2 centre, int count, float distance, float seconds, SimEventType news)
        {
            float start = _random.Angle();
            for (int i = 0; i < count && EnemyCount < _enemies.Length; i++)
            {
                float angle = start + i * MathF.PI * 2f / count;
                float radius = Config.StatsFor(type).Radius;
                Vector2 way = new Vector2(MathF.Cos(angle), MathF.Sin(angle));
                Vector2 point = centre;
                // Further out where a hero is in the way, so nobody disappears behind it.
                for (int step = 0; step < 7; step++)
                {
                    // Sliding there keeps it on this side of a wall.
                    Vector2 offset = way * (distance + step * 0.6f);
                    point = Map == null ? ClampToRoom(centre + offset, radius) : Slide(centre, offset, radius);
                    if (IsClearOfHeroes(point, radius)) break;
                }

                AddEnemy(type, point);
                _enemies[EnemyCount - 1].ActionTime = seconds;
                Emit(news, point, centre - point, radius, _enemies[EnemyCount - 1].Id);
            }
        }

        private bool IsClearOfHeroes(Vector2 point, float radius)
        {
            foreach (Hero hero in Heroes)
                if (Vector2.Distance(hero.Position, point) < Config.HeroRadius + radius + 0.4f) return false;
            return true;
        }

        /// <summary>Eggs hatch and lanterns burn out when their time is up.</summary>
        private void UpdateRooted(int index)
        {
            ref Enemy enemy = ref _enemies[index];
            enemy.ActionTime -= StepSeconds;
            if (enemy.ActionTime > 0f || enemy.Health <= 0f) return;
            if (enemy.Type == EnemyType.ArmorHeap)
            {
                Emit(SimEventType.ArmorRose, enemy.Position, Vector2.Zero, enemy.Radius, enemy.Id);
                enemy = NewEnemy(EnemyType.HollowArmor, enemy.Position);
                enemy.IsRisen = true;
                return;
            }

            if (enemy.Type != EnemyType.Egg)
            {
                enemy.Health = 0f;
                return;
            }

            Vector2 nest = enemy.Position;
            Emit(SimEventType.EggHatched, nest, Vector2.Zero, enemy.Radius, enemy.Id);
            enemy = NewEnemy(Config.BossSummon, nest);
            for (int i = 1; i < Config.EggPack; i++) AddEnemy(Config.BossSummon, nest + new Vector2(0.1f * i, 0f));
        }

        private void CountLanterns()
        {
            int before = LanternCount;
            LanternCount = 0;
            Vector2 boss = Vector2.Zero;
            for (int i = 0; i < EnemyCount; i++)
            {
                if (_enemies[i].Type == EnemyType.SoulLantern && _enemies[i].Health > 0f) LanternCount++;
                if (_enemies[i].Type == EnemyType.Boss) boss = _enemies[i].Position;
            }

            if (before > 0 && LanternCount == 0 && !IsEscaping) Emit(SimEventType.LanternsBroken, boss, Vector2.Zero, Config.Boss.Radius, 0);
        }

        /// <summary>Whatever a boss made for its fight goes with it.</summary>
        private void DestroyBossWork()
        {
            for (int i = 0; i < EnemyCount; i++)
                if (Config.StatsFor(_enemies[i].Type).IsRooted) _enemies[i].Health = 0f;
        }

        private void BossShoots(in Enemy boss, float angle) =>
            FireAt(boss.Position, new Vector2(MathF.Cos(angle), MathF.Sin(angle)), Config.BossShotDamage * Config.MarkedDamageScale, HurtBy.BossShot, Config.BossKind, Config.BossShotSlow, pierces: true);

        private void ReturnToChase()
        {
            BossAction = BossAction.Chase;
            _bossTimer = Config.BossActionSeconds * (BossIsEnraged ? Config.BossRageWait : 1f);
        }
    }
}

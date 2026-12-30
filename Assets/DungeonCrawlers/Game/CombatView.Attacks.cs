using System;
using System.Collections.Generic;
using DungeonCrawlers.Sim;
using UnityEngine;

namespace DungeonCrawlers.Game
{
    // The attacks of enemies and bosses, and the marks on the floor that warn of them. The bright outline says how far a
    // danger reaches, the fill how soon it comes, and what is drawn inside only what it is.
    public sealed partial class CombatView
    {
        // Pictures from one sheet are drawn together only while nothing from another comes between them. So everything from
        // the attack sheet that lies on the floor has its place right next to each other.

        /// <summary>Above the pale circles and below the marks.</summary>
        private const int PoolOrder = GroundOrder + 4;

        /// <summary>What is drawn inside a marked area, just below its outline.</summary>
        private const int MarkOrder = DangerEdgeOrder - 2;
        private const int RoundEdgeOrder = DangerEdgeOrder - 1;

        /// <summary>Dust that somebody kicks up. Not between the characters, where every cloud would be drawn on its own.</summary>
        private const int DustOrder = BacklightOrder;

        /// <summary>What falls from above, next to the shots.</summary>
        private const int FallingOrder = EffectOrder + 4;

        /// <summary>The share that is left of the party's effects where a boss is about to charge.</summary>
        private const float LaneFade = 0.3f;

        /// <summary>For shots, which spin and flicker faster than anybody walks.</summary>
        private const float ShotFramesPerSecond = 12f;

        /// <summary>Of the arrowheads that run along the way of a charge.</summary>
        private const float LaneFramesPerSecond = 14f;

        /// <summary>Rocks and fireballs come into view this long before they land, and fall this many units per second.</summary>
        private const float FallSeconds = 0.4f;
        private const float FallSpeed = 15f;

        /// <summary>An enemy that bites or strikes jumps forward and back within this time.</summary>
        private const float LungeSeconds = 0.22f;

        /// <summary>How far it jumps, as a share of its radius.</summary>
        private const float LungeReach = 0.6f;

        private const int MostSwipes = 4;

        /// <summary>Between two clouds of dust behind somebody who charges, and between two sparks a boss gathers.</summary>
        private const float WakeSeconds = 0.05f;
        private const float GatherSeconds = 0.06f;

        private static readonly Color LaneArrows = new Color(1f, 0.86f, 0.5f);
        private static readonly Color GlowingCracks = new Color(1f, 0.55f, 0.15f, 0.85f);
        private static readonly Color BoneCracks = new Color(0.92f, 0.83f, 0.67f);
        private static readonly Color MudRipple = new Color(0.62f, 0.9f, 0.3f);
        private static readonly Color SummonPurple = new Color(0.71f, 0.33f, 0.53f);
        private static readonly Color SwipeColor = new Color(1f, 0.72f, 0.66f);

        private readonly List<SpriteRenderer> _hazardMarks = new List<SpriteRenderer>();
        private readonly List<SpriteRenderer> _falling = new List<SpriteRenderer>();
        private readonly List<SpriteRenderer> _dashLanes = new List<SpriteRenderer>();
        private readonly List<SpriteRenderer> _songs = new List<SpriteRenderer>();
        private SpriteRenderer _bossFill;
        private SpriteRenderer _bossLane;
        private SimEvent _bossAttack;

        /// <summary>In the fight's own time.</summary>
        private float _bossAttackAt;
        private float _nextGather;
        private float _nextWake;

        private Sprite Flicker(Sprite[] frames, float framesPerSecond, int offset = 0) =>
            frames[((int)(_time * framesPerSecond) + offset) % frames.Length];

        private void DrawEnemyShots(CombatSim sim, float blend)
        {
            ReadOnlySpan<EnemyShot> shots = sim.EnemyShots;
            Match(_enemyShots, shots.Length, null, "Enemy shot", EffectOrder + 5);
            for (int i = 0; i < shots.Length; i++)
            {
                EnemyShot shot = shots[i];
                // Only a boss's shots go through heroes. The others are made of whatever they do.
                Sprite[] frames = shot.Slow > 0f ? _art.Attacks.Web
                    : shot.Pierces ? _art.Attacks.BossShot(sim.Config.BossHere.Type) : _art.Attacks.ShotOf(shot.Kind);
                _enemyShots[i].sprite = Flicker(frames, ShotFramesPerSecond, i);
                _enemyShots[i].transform.SetPositionAndRotation(
                    Vector2.Lerp(shot.PreviousPosition.ToUnity(), shot.Position.ToUnity(), blend),
                    Quaternion.Euler(0f, 0f, Degrees(shot.Velocity.ToUnity())));
            }
        }

        /// <summary>A pale circle shows the size of what is coming, and a second one fills it as time runs out.</summary>
        private void DrawHazards(CombatSim sim)
        {
            ReadOnlySpan<Hazard> hazards = sim.Hazards;
            Match(_hazards, hazards.Length, _art.Circle, "Hazard", GroundOrder + 3);
            Match(_hazardWarnings, hazards.Length, _art.Circle, "Hazard warning", GroundOrder + 4);
            Match(_hazardEdges, hazards.Length, _art.Ring, "Hazard edge", DangerEdgeOrder);
            int marks = 0, falling = 0;
            for (int i = 0; i < hazards.Length; i++)
            {
                Hazard hazard = hazards[i];
                bool warns = hazard.Warning > 0f;
                Vector2 position = hazard.Position.ToUnity();
                _hazards[i].sortingOrder = GroundOrder + 3;
                _hazards[i].transform.position = _hazardWarnings[i].transform.position = position;
                _hazardEdges[i].enabled = _hazardWarnings[i].enabled = warns;
                if (!warns && hazard.Type == HazardType.Pool)
                {
                    DrawPool(_hazards[i], hazard, i, sim.Config.PoolRadius);
                    continue;
                }

                Color color = hazard.IsStar ? UiKit.Gold : hazard.Type == HazardType.Pool ? PoolGreen : Danger;
                color.a = warns ? 0.25f : 0.38f * Mathf.Clamp01(hazard.Life * 2f);
                _hazards[i].color = color;
                _hazards[i].sprite = _hazardWarnings[i].sprite = _art.Fit(_art.Circle, hazard.Radius);
                _hazards[i].transform.localScale = Vector3.one * hazard.Radius;
                if (!warns) continue;

                float done = 1f - hazard.Warning / hazard.WarningSeconds;
                color.a = 0.35f;
                DrawRound(_hazardEdges[i], position, hazard.Radius, color);
                _hazardWarnings[i].color = color;
                _hazardWarnings[i].transform.localScale = Vector3.one * (hazard.Radius * done);
                if (hazard.IsStar) continue;
                DrawMark(sim, hazard, done, ref marks);
                DrawFalling(sim, hazard, ref falling);
            }

            Match(_hazardMarks, marks, null, "Hazard mark", MarkOrder);
            Match(_falling, falling, null, "Falling", FallingOrder);
        }

        private void DrawPool(SpriteRenderer view, in Hazard pool, int index, float drawnRadius)
        {
            view.sortingOrder = PoolOrder;
            view.sprite = Flicker(_art.Attacks.Pool, 5f, index);
            view.color = new Color(1f, 1f, 1f, 0.8f * Mathf.Clamp01(pool.Life * 2f));
            view.transform.localScale = Vector3.one * (pool.Radius / drawnRadius);
            StirPool(pool);
        }

        /// <summary>Cracks that spread as time runs out, or rings on the mud over something that is coming up.</summary>
        private void DrawMark(CombatSim sim, in Hazard hazard, float done, ref int marks)
        {
            bool isMud = hazard.Type == HazardType.Pool || IsUnderground(sim) && Mathf.Approximately(hazard.Radius, sim.Config.BossSurfaceRadius);
            Sprite[] frames = isMud ? _art.Attacks.Ripple(hazard.Radius) : _art.Attacks.Cracks(hazard.Radius);
            // Falling rocks have not touched the floor yet.
            if (frames == null || !isMud && StonesFall(sim)) return;
            SpriteRenderer mark = Next(_hazardMarks, ref marks, "Hazard mark", MarkOrder);
            mark.sprite = isMud ? Flicker(frames, 9f) : frames[Mathf.Min((int)(done * frames.Length), frames.Length - 1)];
            mark.color = isMud ? Faded(MudRipple, 0.8f) : IsBoneRing(sim, hazard.Radius) || hazard.Kind == DamageKind.Physical ? BoneCracks : GlowingCracks;
            mark.transform.position = hazard.Position.ToUnity();
        }

        /// <summary>The Bone King's rings, which bring up bones instead of fire.</summary>
        private static bool IsBoneRing(CombatSim sim, float radius) =>
            !sim.IsEscaping && sim.Config.BossHere.Type == BossType.BoneKing && Mathf.Approximately(radius, sim.Config.BossRingRadius);

        /// <summary>Rocks from the ceiling and the fireballs of imps are seen on their way down.</summary>
        private void DrawFalling(CombatSim sim, in Hazard hazard, ref int falling)
        {
            if (hazard.Type != HazardType.Eruption || hazard.Warning > FallSeconds || hazard.Kind == DamageKind.Physical) return;
            bool isRock = StonesFall(sim);
            if (!isRock && !Mathf.Approximately(hazard.Radius, sim.Config.Imp.LobRadius)) return;
            SpriteRenderer view = Next(_falling, ref falling, "Falling", FallingOrder);
            Vector2 position = hazard.Position.ToUnity() + new Vector2(0f, hazard.Warning * FallSpeed);
            view.sprite = Flicker(isRock ? _art.Attacks.Boulder : _art.Attacks.Fireball, ShotFramesPerSecond);
            view.sortingOrder = BehindHeroes(position, FallingOrder);
            view.transform.position = position;
        }

        private SpriteRenderer Next(List<SpriteRenderer> pool, ref int used, string label, int order)
        {
            if (used == pool.Count) pool.Add(NewRenderer(null, label, order));
            return pool[used++];
        }

        /// <summary>The outline of a dangerous circle, with teeth where one was drawn for its size.</summary>
        private void DrawRound(SpriteRenderer edge, Vector2 position, float radius, Color color)
        {
            Sprite drawn = _art.Attacks.Edge(radius);
            if (drawn == null)
            {
                DrawEdge(edge, _art.Ring, position, Quaternion.identity, radius, color);
                return;
            }

            edge.enabled = true;
            edge.sortingOrder = RoundEdgeOrder;
            edge.sprite = drawn;
            edge.color = EdgeColor(color);
            edge.transform.SetPositionAndRotation(position, Quaternion.identity);
            edge.transform.localScale = Vector3.one;
        }

        /// <summary>A circle before the boss fires in all directions, a lane before it charges, a cone before a fan.</summary>
        private void DrawBossWarning(CombatSim sim)
        {
            // The mark for a spiral stays on, because the shots keep coming from there.
            bool burst = sim.BossAction == BossAction.WarnBurst || sim.BossAction == BossAction.Spiral;
            bool fan = sim.BossAction == BossAction.WarnFan;
            bool charge = sim.BossAction == BossAction.WarnCharge;
            if (sim.BossAction == BossAction.Shriek && !sim.IsOver)
            {
                _bossWarning.enabled = _bossFill.enabled = _bossLane.enabled = false;
                DrawShriek(sim);
                return;
            }

            _bossWarning.enabled = _bossFill.enabled = (burst || charge || fan) && !sim.IsOver;
            _bossLane.enabled = charge && !sim.IsOver;
            foreach (SpriteRenderer edge in _bossEdges) edge.enabled = false;
            if (!_bossWarning.enabled) return;
            // Lanes lie above every other mark, circles and cones among them.
            _bossWarning.sortingOrder = _bossFill.sortingOrder = charge ? LaneOrder : GroundOrder + 4;

            float done = Mathf.Clamp01((_time - _bossAttackAt) / sim.BossWarning);
            Color color = Danger;
            color.a = (charge ? 0.5f : 0.3f) + 0.08f * Mathf.Sin(Time.time * 25f);
            _bossWarning.color = _bossFill.color = color;
            Vector2 position = _bossAttack.Position.ToUnity();
            float radius = _bossAttack.Radius;
            if (burst || fan) GatherPower(sim, position, done);
            if (burst)
            {
                Place(_bossWarning, _art.Circle, position, Quaternion.identity, radius, radius);
                Place(_bossFill, _art.Circle, position, Quaternion.identity, radius, radius * done);
                DrawRound(_bossEdges[0], position, radius, color);
                return;
            }

            Vector2 direction = _bossAttack.Direction.ToUnity();
            Quaternion rotation = Quaternion.Euler(0f, 0f, Degrees(direction));
            if (fan)
            {
                Place(_bossWarning, _art.Cone, position, rotation, radius, radius);
                Place(_bossFill, _art.Cone, position, rotation, radius, radius * done);
                DrawEdge(_bossEdges[0], _art.ConeEdge, position, rotation, radius, color);
                return;
            }

            float width = sim.Config.Boss.Radius * 2f;
            Vector2 middle = position + direction * (radius * 0.5f);
            _bossWarning.sprite = _bossFill.sprite = _art.Square;
            _bossWarning.transform.SetPositionAndRotation(middle, rotation);
            _bossWarning.transform.localScale = new Vector3(radius, width, 1f);
            _bossFill.transform.SetPositionAndRotation(position + direction * (radius * done * 0.5f), rotation);
            _bossFill.transform.localScale = new Vector3(radius * done, width, 1f);
            DrawLane(_bossLane, _art.Attacks.Lane, middle, rotation, radius, width);
            _bossLane.color = LaneArrows;
            DrawLaneEdges(middle, direction, rotation, radius, width, color);
        }

        /// <summary>Four cones cover everything around the boss but the gap the party has to be in.</summary>
        private void DrawShriek(CombatSim sim)
        {
            Vector2 position = _bossAttack.Position.ToUnity();
            float gap = Degrees(sim.BossAim.ToUnity()), wide = sim.Config.BossFanDegrees, radius = _bossAttack.Radius;
            float first = gap + (sim.Config.ShriekGapDegrees + wide) * 0.5f, last = gap + 360f - (sim.Config.ShriekGapDegrees + wide) * 0.5f;
            Color color = Danger;
            color.a = 0.34f + 0.1f * Mathf.Sin(Time.time * 25f);
            for (int i = 0; i < _bossEdges.Length; i++)
            {
                _bossEdges[i].enabled = true;
                _bossEdges[i].sortingOrder = GroundOrder + 4;
                _bossEdges[i].color = color;
                Place(_bossEdges[i], _art.Cone, position, Quaternion.Euler(0f, 0f, Mathf.Lerp(first, last, i / (_bossEdges.Length - 1f))), radius, radius);
            }

            GatherPower(sim, position, 0.5f);
        }

        private void Place(SpriteRenderer area, Sprite shape, Vector2 position, Quaternion rotation, float fullRadius, float radius)
        {
            // The drawing for the full size, even while it grows, so its outline does not jump.
            area.sprite = _art.Fit(shape, fullRadius);
            area.transform.SetPositionAndRotation(position, rotation);
            area.transform.localScale = Vector3.one * radius;
        }

        private void DrawLane(SpriteRenderer lane, Sprite[] frames, Vector2 middle, Quaternion rotation, float length, float width)
        {
            float drawnWidth = frames[0].rect.height / SpriteSheet.PixelsPerUnit;
            lane.sprite = Flicker(frames, LaneFramesPerSecond);
            lane.drawMode = SpriteDrawMode.Tiled;
            lane.size = new Vector2(length, drawnWidth);
            lane.transform.SetPositionAndRotation(middle, rotation);
            lane.transform.localScale = new Vector3(1f, width / drawnWidth, 1f);
        }

        private void DrawLaneEdges(Vector2 middle, Vector2 direction, Quaternion rotation, float length, float width, Color color)
        {
            const float line = 3f / SpriteSheet.PixelsPerUnit;
            for (int i = 0; i < _bossEdges.Length; i++)
            {
                // Two long sides, then the two ends.
                bool isSide = i < 2;
                float end = i % 2 == 0 ? 0.5f : -0.5f;
                Vector2 offset = isSide ? Vector2.Perpendicular(direction) * (end * (width - line)) : direction * (end * (length - line));
                SpriteRenderer edge = _bossEdges[i];
                edge.enabled = true;
                edge.sortingOrder = LaneOrder + 2;
                edge.sprite = _art.Square;
                edge.color = EdgeColor(color);
                edge.transform.SetPositionAndRotation(middle + offset, rotation);
                edge.transform.localScale = isSide ? new Vector3(length, line, 1f) : new Vector3(line, width, 1f);
            }
        }

        private bool IsInBossLane(Vector2 position)
        {
            Vector2 way = _bossAttack.Direction.ToUnity(), to = position - _bossAttack.Position.ToUnity();
            float along = Vector2.Dot(to, way), aside = Vector2.Dot(to, Vector2.Perpendicular(way));
            return along > 0f && along < _bossAttack.Radius && Mathf.Abs(aside) < _bossFill.transform.localScale.y * 0.5f;
        }

        /// <summary>What a boss's shots are made of.</summary>
        private static Element ShotElementOf(BossType kind)
        {
            switch (kind)
            {
                case BossType.Broodmother:
                case BossType.NightShrieker: return Element.Smoke;
                case BossType.FallenSeraph: return Element.Holy;
                case BossType.EmberDrake:
                case BossType.CinderGolem: return Element.Fire;
                case BossType.HungryBloom:
                case BossType.MireQueen: return Element.Nature;
                case BossType.PaleLich: return Element.Shadow;
                default: return Element.Bone;
            }
        }

        /// <summary>Sparks fly to the boss from all sides before it shoots.</summary>
        private void GatherPower(CombatSim sim, Vector2 position, float done)
        {
            if (done >= 1f || _time < _nextGather) return;
            _nextGather = _time + GatherSeconds;
            const float seconds = 0.35f;
            Vector2 way = OnCircle(UnityEngine.Random.Range(0f, 360f)) * (sim.Config.Boss.Radius * 2.2f);
            Play(Fx.Spark(ShotElementOf(sim.Config.BossHere.Type)), position + way, seconds, velocity: way * (-0.75f / seconds), isMinor: true);
        }

        /// <param name="direction">Zero when the shots go in all directions.</param>
        private void AddBossShot(CombatSim sim, Vector2 position, Vector2 direction, float radius)
        {
            Element element = ShotElementOf(sim.Config.BossHere.Type);
            if (sim.BossAction == BossAction.Spiral)
            {
                // Many times a second.
                Play(Fx.Puff(element), position + UnityEngine.Random.insideUnitCircle * (radius * 0.6f), 0.25f, isMinor: true);
                return;
            }

            if (direction != Vector2.zero)
            {
                for (int i = -1; i <= 1; i++) Play(Fx.Burst(element), position + OnCircle(Degrees(direction) + i * 35f) * radius, 0.35f);
                return;
            }

            Wave(position, Color.Lerp(Danger, Color.white, 0.3f), 0.3f, radius, radius * 2f);
            Circle(Fx.Burst(element), position, 6, radius, 0.35f, 0f);
        }

        /// <summary>Up in an arc, while its place on the floor moves on in a line.</summary>
        private static Vector2 LeapHeight(CombatSim sim, in Enemy enemy) =>
            new Vector2(0f, 1.3f * Mathf.Sin(Mathf.Clamp01(enemy.ActionTime / sim.Config.LeapSeconds) * Mathf.PI));

        /// <summary>How far a song shields others.</summary>
        private void DrawSong(Vector2 position, float reach, ref int songs)
        {
            SpriteRenderer ring = Next(_songs, ref songs, "Song", GroundOrder + 2);
            ring.sprite = Fx.Wave(reach, out float stretch, out _);
            ring.color = Faded(UiKit.Gold, 0.4f + 0.15f * Mathf.Sin(_time * 4f));
            ring.transform.position = position;
            ring.transform.localScale = Vector3.one * stretch;
            if (UnityEngine.Random.value < _frameSeconds / 0.3f)
                Rise(_note, position + OnCircle(UnityEngine.Random.Range(0f, 360f)) * (reach * 0.5f), 1, 0.8f, UiKit.Gold);
        }

        /// <summary>Whoever strikes jumps at the hero, and whoever shoots is pushed back a little.</summary>
        private static Vector2 Lunge(CombatSim sim, in Enemy enemy, Vector2 position)
        {
            EnemyStats stats = sim.Config.StatsFor(enemy.Type);
            float since = stats.AttackCooldown - enemy.AttackCooldown;
            if (since < 0f || since >= LungeSeconds || stats.IsRooted || enemy.Action != EnemyAction.Walk || enemy.Type == EnemyType.Goblin) return Vector2.zero;
            Vector2 way = NearestHero(sim, position) - position;
            float reach = enemy.Radius * (stats.ShootRange > 0f ? -0.3f : LungeReach) * Mathf.Sin(since / LungeSeconds * Mathf.PI);
            return way.normalized * reach;
        }

        private static Vector2 NearestHero(CombatSim sim, Vector2 position)
        {
            Vector2 nearest = position;
            float best = float.MaxValue;
            foreach (Hero hero in sim.Heroes)
            {
                float distance = (hero.Position.ToUnity() - position).sqrMagnitude;
                if (hero.IsDown || distance >= best) continue;
                best = distance;
                nearest = hero.Position.ToUnity();
            }

            return nearest;
        }

        /// <summary>Claw marks where an enemy has struck in this step.</summary>
        private void AddSwipes(CombatSim sim)
        {
            bool isAnyoneHurt = false;
            // Counted, because a second foreach over this list would leave garbage in every step.
            for (int i = 0; i < sim.Events.Count && !isAnyoneHurt; i++) isAnyoneHurt = sim.Events[i].Type == SimEventType.HeroHurt;
            if (!isAnyoneHurt) return;
            int swipes = 0;
            foreach (Enemy enemy in sim.Enemies)
            {
                EnemyStats stats = sim.Config.StatsFor(enemy.Type);
                // Counts down from here in the next step.
                if (enemy.AttackCooldown != stats.AttackCooldown || stats.ShootRange > 0f || stats.Damage <= 0f || stats.IsRooted) continue;
                Vector2 position = enemy.Position.ToUnity(), way = NearestHero(sim, position) - position;
                // A dash can also end without hitting anybody.
                if (way.magnitude > enemy.Radius + sim.Config.HeroRadius + 0.2f) continue;
                Play(_art.Attacks.Swipe, position + way * 0.85f, 0.2f, tint: SwipeColor, angle: Degrees(way), order: FallingOrder, isMinor: true);
                if (++swipes == MostSwipes) return;
            }
        }

        /// <summary>Arrows show where a boar or a mimic will run, and dust flies behind it.</summary>
        private void DrawDash(CombatSim sim, in Enemy enemy, Vector2 position, ref int lanes)
        {
            EnemyStats stats = sim.Config.StatsFor(enemy.Type);
            if (stats.DashRange <= 0f || enemy.FreezeTime > 0f || enemy.StopTime > 0f) return;
            Vector2 direction = enemy.DashDirection.ToUnity();
            Vector2 feet = position + new Vector2(0f, -enemy.Radius * 0.7f);
            bool isRunning = enemy.Action == EnemyAction.Dash;
            if (UnityEngine.Random.value < _frameSeconds / (isRunning ? WakeSeconds : WakeSeconds * 3f))
                Play(Fx.Puff(Element.Dust), feet - direction * (enemy.Radius * 0.7f), 0.35f, velocity: direction * -1.5f, order: DustOrder, isMinor: true);
            if (isRunning) return;

            float length = sim.Config.DashSpeed * sim.Config.DashSeconds;
            float done = 1f - Mathf.Clamp01(enemy.ActionTime / sim.Config.WindUpSeconds);
            SpriteRenderer lane = Next(_dashLanes, ref lanes, "Dash lane", LaneOrder + 1);
            Sprite[] frames = _art.Attacks.DashLane;
            DrawLane(lane, frames, position + direction * (length * 0.5f), Quaternion.Euler(0f, 0f, Degrees(direction)), length, frames[0].rect.height / SpriteSheet.PixelsPerUnit);
            lane.color = Color.Lerp(EdgeColor(Danger), LaneArrows, done);
        }

        /// <summary>Dust behind a boss that charges.</summary>
        private void DrawBossWake(CombatSim sim, Vector2 position, float radius)
        {
            if (sim.BossAction != BossAction.Charge || _time < _nextWake) return;
            _nextWake = _time + WakeSeconds;
            Vector2 direction = _bossAttack.Direction.ToUnity();
            Vector2 side = Vector2.Perpendicular(direction) * (UnityEngine.Random.Range(-0.7f, 0.7f) * radius);
            Play(Fx.Burst(Element.Dust), position - direction * (radius * 0.7f) + side, 0.4f, order: DustOrder);
        }
    }
}

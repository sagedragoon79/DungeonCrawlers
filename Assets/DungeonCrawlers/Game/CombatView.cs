using System;
using System.Collections.Generic;
using DungeonCrawlers.Sim;
using UnityEngine;

namespace DungeonCrawlers.Game
{
    /// <summary>Draws the state of a <see cref="CombatSim"/>. It never changes the simulation.</summary>
    public sealed partial class CombatView : MonoBehaviour
    {
        /// <summary>Drawn size of each enemy, indexed by <see cref="EnemyType"/>.</summary>
        private static readonly float[] EnemyScales = { 1f, 0.85f, 1f, 1.1f, 0.65f, 1.6f, 2.8f };

        private const int FloorOrder = -30000;
        private const int GroundOrder = -20000;
        private const int EffectOrder = 20000;
        private const float HitFlashSeconds = 0.08f;

        private static readonly Color Undead = new Color(0.78f, 0.78f, 0.85f);
        private static readonly Color Frozen = new Color(0.45f, 0.8f, 1f);
        private static readonly Color Marked = new Color(0.75f, 1f, 0.4f);
        private static readonly Color Rooted = new Color(0.55f, 0.75f, 0.3f);
        private static readonly Color Cursed = new Color(1f, 0.6f, 0.9f);
        private static readonly Color Slowed = new Color(0.75f, 0.85f, 0.95f);
        private static readonly Color Danger = new Color(1f, 0.2f, 0.15f);
        private static readonly Color Fire = new Color(1f, 0.55f, 0.15f);

        private struct Effect
        {
            public SpriteRenderer Renderer;
            public Color Color;
            public float Age;
            public float Duration;
            public float StartScale;
            public float EndScale;

            /// <summary>Above zero, the effect is a beam this long and its scale is only its width.</summary>
            public float Length;
        }

        private sealed class HeroView
        {
            public SpriteRenderer Body;
            public SpriteRenderer Ring;
            public SpriteRenderer BarBack;
            public SpriteRenderer BarFill;
            public float HurtTime;
        }

        private readonly HeroView[] _heroes = new HeroView[CombatSim.PartySize];
        private readonly List<SpriteRenderer> _companions = new List<SpriteRenderer>();
        private readonly List<SpriteRenderer> _enemies = new List<SpriteRenderer>();
        private readonly List<SpriteRenderer> _projectiles = new List<SpriteRenderer>();
        private readonly List<SpriteRenderer> _enemyShots = new List<SpriteRenderer>();
        private readonly List<SpriteRenderer> _gems = new List<SpriteRenderer>();
        private readonly List<SpriteRenderer> _zones = new List<SpriteRenderer>();
        private readonly List<Effect> _effects = new List<Effect>();
        private readonly Stack<SpriteRenderer> _spareEffects = new Stack<SpriteRenderer>();
        private readonly Dictionary<int, float> _enemyFlashes = new Dictionary<int, float>();

        private PlaceholderArt _art;
        private Material _material;
        private Camera _camera;
        private SpriteRenderer _bossWarning;
        private SimEvent _bossAttack;

        public void Build(PlaceholderArt art, Material material, Camera viewCamera, SimConfig config)
        {
            _art = art;
            _material = material;
            _camera = viewCamera;
            BuildRoom(config);
            _bossWarning = NewRenderer(art.Square, "Boss warning", GroundOrder + 2);
            BuildTreasure();

            for (int i = 0; i < _heroes.Length; i++)
            {
                _heroes[i] = new HeroView
                {
                    Body = NewRenderer(null, "Hero"),
                    Ring = NewRenderer(art.Ring, "Hero ring", GroundOrder + 1),
                    BarBack = NewRenderer(art.Square, "Health back", EffectOrder + 10),
                    BarFill = NewRenderer(art.Square, "Health", EffectOrder + 11)
                };
                _heroes[i].BarBack.color = new Color(0f, 0f, 0f, 0.7f);
                _heroes[i].BarBack.transform.localScale = new Vector3(0.96f, 0.18f, 1f);
            }
        }

        /// <summary>Clears the screen for a new run and dresses the heroes for its party.</summary>
        public void Begin(CombatSim sim)
        {
            for (int i = 0; i < _heroes.Length; i++)
            {
                _heroes[i].Body.sprite = HeroSprite(sim.Heroes[i]);
                _heroes[i].HurtTime = 0f;
            }

            _enemyFlashes.Clear();
            foreach (Effect effect in _effects) Recycle(effect.Renderer);
            _effects.Clear();
        }

        /// <summary>Call after each simulation step, because events only last one step.</summary>
        public void ReadEvents(CombatSim sim)
        {
            foreach (SimEvent simEvent in sim.Events)
            {
                Vector2 position = simEvent.Position.ToUnity();
                switch (simEvent.Type)
                {
                    case SimEventType.Sweep:
                        if (sim.Heroes[simEvent.Subject].Stats.ArcDegrees >= 300f)
                        {
                            AddEffect(_art.Ring, position, 0f, HeroColor(sim, simEvent, 0.7f), 0.2f, simEvent.Radius * 0.6f, simEvent.Radius);
                            break;
                        }

                        float angle = Mathf.Atan2(simEvent.Direction.Y, simEvent.Direction.X) * Mathf.Rad2Deg;
                        AddEffect(_art.Sweep, position, angle, Color.Lerp(HeroColor(sim, simEvent, 0.65f), new Color(1f, 1f, 1f, 0.65f), 0.6f), 0.16f,
                            simEvent.Radius * 0.75f, simEvent.Radius);
                        break;
                    case SimEventType.Explosion:
                        Color blast = ShotColor(sim.Heroes[simEvent.Subject].Stats);
                        blast.a = 0.6f;
                        AddEffect(_art.Circle, position, 0f, blast, 0.28f,
                            simEvent.Radius * 0.4f, simEvent.Radius);
                        break;
                    case SimEventType.Pulse:
                        AddEffect(_art.Ring, position, 0f, new Color(1f, 0.92f, 0.55f, 0.6f), 0.35f, 0.4f, simEvent.Radius);
                        break;
                    case SimEventType.Taunt:
                        AddEffect(_art.Ring, position, 0f, HeroColor(sim, simEvent, 1f), 0.5f, simEvent.Radius, 0.6f);
                        break;
                    case SimEventType.Encore:
                        foreach (Hero ally in sim.Heroes)
                        {
                            if (ally.IsDown) continue;
                            AddEffect(_art.Note, ally.Position.ToUnity() + new Vector2(0f, 0.9f), 0f, HeroColor(sim, simEvent, 1f), 0.8f, 1f, 2f);
                        }

                        AddEffect(_art.Ring, position, 0f, HeroColor(sim, simEvent, 1f), 0.6f, 0.5f, simEvent.Radius);
                        break;
                    case SimEventType.LayOnHands:
                        AddBeam(position, simEvent.Direction.ToUnity(), new Color(1f, 0.9f, 0.5f, 0.9f), 0.35f, 0.18f);
                        AddEffect(_art.Ring, position + simEvent.Direction.ToUnity(), 0f, new Color(1f, 0.9f, 0.5f, 1f), 0.5f, 0.9f, 0.3f);
                        break;
                    case SimEventType.Rally:
                        AddEffect(_art.Ring, position, 0f, HeroColor(sim, simEvent, 1f), 0.6f, 0.5f, simEvent.Radius * 0.6f);
                        break;
                    case SimEventType.Lightning:
                        if (sim.Heroes[simEvent.Subject].Class == HeroClass.Bard)
                        {
                            AddBeam(position, simEvent.Direction.ToUnity(), HeroColor(sim, simEvent, 0.5f), 0.25f, 0.07f);
                            AddEffect(_art.Note, position + simEvent.Direction.ToUnity() + new Vector2(0f, 0.4f), 0f,
                                HeroColor(sim, simEvent, 1f), 0.4f, 1f, 1.5f);
                            break;
                        }

                        AddBeam(position, simEvent.Direction.ToUnity(), new Color(0.65f, 0.9f, 1f, 1f), 0.2f, 0.16f);
                        break;
                    case SimEventType.ShadowStrike:
                        AddBeam(position, simEvent.Direction.ToUnity(), HeroColor(sim, simEvent, 0.9f), 0.35f, 0.22f);
                        AddEffect(_art.Circle, position + simEvent.Direction.ToUnity(), 0f, HeroColor(sim, simEvent, 0.8f), 0.3f, 0.7f, 0.1f);
                        break;
                    case SimEventType.CriticalHit:
                        AddEffect(_art.Ring, position, 0f, new Color(1f, 0.95f, 0.6f, 0.9f), 0.18f, simEvent.Radius, simEvent.Radius + 0.35f);
                        break;
                    case SimEventType.CurseBurst:
                        AddEffect(_art.Circle, position, 0f, HeroColor(sim, simEvent, 0.55f), 0.3f, 0.3f, simEvent.Radius);
                        break;
                    case SimEventType.Entangle:
                    case SimEventType.SoulDrain:
                        AddEffect(_art.Ring, position, 0f, HeroColor(sim, simEvent, 1f), 0.5f, simEvent.Radius * 1.4f, simEvent.Radius);
                        break;
                    case SimEventType.LeapLanded:
                        AddEffect(_art.Circle, position, 0f, HeroColor(sim, simEvent, 0.6f), 0.35f, 0.4f, simEvent.Radius);
                        AddEffect(_art.Ring, position, 0f, HeroColor(sim, simEvent, 1f), 0.45f, 0.4f, simEvent.Radius * 1.15f);
                        break;
                    case SimEventType.VolleyHit:
                        for (int i = 0; i < 7; i++)
                            AddEffect(_art.Arrow, position + UnityEngine.Random.insideUnitCircle * simEvent.Radius, -75f, Color.white, 0.35f, 1.3f, 1f);
                        break;
                    case SimEventType.FrostNova:
                        AddEffect(_art.Circle, position, 0f, new Color(0.55f, 0.85f, 1f, 0.7f), 0.5f, 0.5f, simEvent.Radius);
                        break;
                    case SimEventType.Shatter:
                        AddEffect(_art.Circle, position, 0f, new Color(0.8f, 0.95f, 1f, 0.8f), 0.25f, 0.2f, simEvent.Radius);
                        break;
                    case SimEventType.LevelUp:
                        AddEffect(_art.Ring, position, 0f, new Color(1f, 0.85f, 0.4f, 1f), 0.7f, 0.5f, 4f);
                        break;
                    case SimEventType.BossArrived:
                        AddEffect(_art.Ring, position, 0f, Danger, 1.2f, 1f, 9f);
                        break;
                    case SimEventType.BossWarnBurst:
                    case SimEventType.BossWarnCharge:
                        _bossAttack = simEvent;
                        break;
                    case SimEventType.EnemyHit:
                        _enemyFlashes[simEvent.Subject] = Time.time + HitFlashSeconds;
                        break;
                    case SimEventType.EnemyDied:
                        _enemyFlashes.Remove(simEvent.Subject);
                        AddEffect(_art.Circle, position, 0f, new Color(0.85f, 0.82f, 0.75f, 0.55f), 0.22f,
                            simEvent.Radius, 0.05f);
                        break;
                    case SimEventType.HeroHurt:
                        _heroes[simEvent.Subject].HurtTime = Time.time;
                        break;
                    case SimEventType.HeroDowned:
                        AddEffect(_art.Ring, position, 0f, new Color(1f, 0.2f, 0.2f, 0.9f), 0.6f, 0.3f, 2.2f);
                        break;
                    case SimEventType.HeroRevived:
                        AddEffect(_art.Ring, position, 0f, new Color(0.5f, 1f, 0.6f, 0.9f), 0.6f, 0.3f, 2.2f);
                        break;
                    default:
                        ReadTreasureEvent(sim, simEvent);
                        break;
                }
            }
        }

        /// <param name="blend">How far this frame sits between the previous and latest step, 0 to 1.</param>
        public void Draw(CombatSim sim, float blend)
        {
            DrawZones(sim);
            DrawBossWarning(sim);
            DrawGems(sim, blend);
            DrawTreasure(sim, blend);
            DrawHeroes(sim, blend);
            DrawCompanions(sim, blend);
            DrawEnemies(sim, blend);
            DrawProjectiles(sim, blend);
            DrawEnemyShots(sim, blend);
            DrawEffects();
            MoveCamera(sim, blend);
        }

        private void DrawHeroes(CombatSim sim, float blend)
        {
            for (int i = 0; i < _heroes.Length; i++)
            {
                Hero hero = sim.Heroes[i];
                HeroView view = _heroes[i];
                Vector2 position = Vector2.Lerp(hero.PreviousPosition.ToUnity(), hero.Position.ToUnity(), blend);

                Transform body = view.Body.transform;
                float flight = hero.LeapTime / Mathf.Max(0.01f, hero.Stats.SignatureDuration);
                float height = hero.LeapTime > 0f ? Mathf.Sin(flight * Mathf.PI) * 1.4f : 0f;
                body.position = position + new Vector2(0f, height);
                body.rotation = Quaternion.Euler(0f, 0f, hero.IsDown ? 90f : 0f);
                view.Body.sortingOrder = OrderFor(position);
                bool hurt = Time.time - view.HurtTime < HitFlashSeconds && view.HurtTime > 0f;
                view.Body.color = hero.IsDown ? new Color(0.45f, 0.45f, 0.5f) : hurt ? new Color(1f, 0.4f, 0.4f) : Color.white;

                // While a hero is down their ring closes in as the revive completes.
                Color ring = hero.IsDown ? new Color(0.5f, 1f, 0.6f) : HeroInfo.For(hero.Class).Color;
                ring.a = hero.IsDown ? 0.9f : 0.75f;
                view.Ring.color = ring;
                view.Ring.transform.position = position + new Vector2(0f, hero.IsDown ? 0f : -0.3f);
                view.Ring.transform.localScale = hero.IsDown
                    ? Vector3.one * Mathf.Lerp(sim.Config.ReviveRadius, 0.4f, hero.ReviveProgress)
                    : new Vector3(0.5f, 0.28f, 1f) * (hero.TauntTime > 0f || hero.RallyTime > 0f ? 1.6f : 1f);

                float health = hero.Health / hero.Stats.MaxHealth;
                bool showBar = !hero.IsDown && health < 0.999f;
                view.BarBack.enabled = view.BarFill.enabled = showBar;
                if (!showBar) continue;
                view.BarBack.transform.position = position + new Vector2(0f, 0.72f);
                view.BarFill.transform.position = position + new Vector2(-0.45f * (1f - health), 0.72f);
                view.BarFill.transform.localScale = new Vector3(0.9f * health, 0.11f, 1f);
                view.BarFill.color = Color.Lerp(new Color(0.95f, 0.25f, 0.2f), new Color(0.35f, 0.9f, 0.4f), health);
            }
        }

        private void DrawCompanions(CombatSim sim, float blend)
        {
            ReadOnlySpan<Companion> companions = sim.Companions;
            Match(_companions, companions.Length, null, "Companion", 0);
            for (int i = 0; i < companions.Length; i++)
            {
                Companion companion = companions[i];
                Vector2 position = Vector2.Lerp(companion.PreviousPosition.ToUnity(), companion.Position.ToUnity(), blend);
                SpriteRenderer view = _companions[i];
                view.sprite = _art.Companions[(int)companion.Type];
                view.transform.position = position;
                view.transform.localScale = Vector3.one * 0.85f;
                view.sortingOrder = OrderFor(position);
                float step = companion.Position.X - companion.PreviousPosition.X;
                if (Mathf.Abs(step) > 0.001f) view.flipX = step < 0f;
            }
        }

        private Sprite HeroSprite(Hero hero) =>
            hero.Class == HeroClass.Druid && hero.Stats.Attack == AttackStyle.Sweep ? _art.Bear : _art.Heroes[(int)hero.Class];

        /// <summary>The colour of the hero an event belongs to.</summary>
        private static Color HeroColor(CombatSim sim, in SimEvent simEvent, float alpha)
        {
            Color color = HeroInfo.For(sim.Heroes[simEvent.Subject].Class).Color;
            color.a = alpha;
            return color;
        }

        private static Color ShotColor(HeroStats stats)
        {
            switch (stats.Shot)
            {
                case ShotStyle.Firebolt: return Fire;
                case ShotStyle.Frostbolt: return Frozen;
                case ShotStyle.ShadowBolt: return HeroInfo.For(HeroClass.Warlock).Color;
                default: return new Color(0.75f, 0.6f, 1f);
            }
        }

        private void DrawEnemies(CombatSim sim, float blend)
        {
            ReadOnlySpan<Enemy> enemies = sim.Enemies;
            Match(_enemies, enemies.Length, null, "Enemy", 0);
            for (int i = 0; i < enemies.Length; i++)
            {
                Enemy enemy = enemies[i];
                int type = (int)enemy.Type;
                Vector2 position = Vector2.Lerp(enemy.PreviousPosition.ToUnity(), enemy.Position.ToUnity(), blend);
                SpriteRenderer view = _enemies[i];
                view.sprite = _art.Enemies[type];
                view.transform.position = position;
                view.transform.localScale = Vector3.one * EnemyScales[type];
                view.sortingOrder = OrderFor(position);
                view.color = EnemyColor(enemy, sim.Config);
            }
        }

        private Color EnemyColor(in Enemy enemy, SimConfig config)
        {
            if (_enemyFlashes.TryGetValue(enemy.Id, out float until) && until > Time.time) return new Color(1f, 0.45f, 0.35f);
            if (enemy.FreezeTime > 0f) return Frozen;
            if (enemy.HoldTime > 0f) return Rooted;
            if (enemy.BurnTime > 0f) return Color.Lerp(Fire, Color.white, 0.35f);
            if (enemy.MarkTime > 0f) return Marked;
            if (enemy.CurseTime > 0f) return Cursed;
            if (enemy.SlowTime > 0f) return Slowed;
            // The boss keeps its full colours, so it stands out from its army.
            return enemy.Type != EnemyType.Boss && config.StatsFor(enemy.Type).IsUndead ? Undead : Color.white;
        }

        private void DrawEnemyShots(CombatSim sim, float blend)
        {
            ReadOnlySpan<EnemyShot> shots = sim.EnemyShots;
            Match(_enemyShots, shots.Length, _art.Circle, "Enemy shot", EffectOrder + 5);
            for (int i = 0; i < shots.Length; i++)
            {
                _enemyShots[i].color = new Color(1f, 0.35f, 0.45f);
                _enemyShots[i].transform.localScale = Vector3.one * 0.19f;
                _enemyShots[i].transform.position =
                    Vector2.Lerp(shots[i].PreviousPosition.ToUnity(), shots[i].Position.ToUnity(), blend);
            }
        }

        private void DrawGems(CombatSim sim, float blend)
        {
            ReadOnlySpan<Gem> gems = sim.Gems;
            Match(_gems, gems.Length, _art.Square, "Gem", GroundOrder + 3);
            for (int i = 0; i < gems.Length; i++)
            {
                _gems[i].color = gems[i].Value > 1 ? new Color(1f, 0.8f, 0.3f) : new Color(0.35f, 0.85f, 1f);
                _gems[i].transform.localScale = Vector3.one * (gems[i].Value > 1 ? 0.26f : 0.18f);
                _gems[i].transform.SetPositionAndRotation(
                    Vector2.Lerp(gems[i].PreviousPosition.ToUnity(), gems[i].Position.ToUnity(), blend),
                    Quaternion.Euler(0f, 0f, 45f));
            }
        }

        private void DrawZones(CombatSim sim)
        {
            ReadOnlySpan<Zone> zones = sim.Zones;
            Match(_zones, zones.Length, _art.Circle, "Zone", GroundOrder);
            for (int i = 0; i < zones.Length; i++)
            {
                Color color = HeroInfo.For(sim.Heroes[zones[i].HeroIndex].Class).Color;
                color.a = 0.22f * Mathf.Clamp01(zones[i].Life * 2f);
                _zones[i].color = color;
                _zones[i].transform.position = zones[i].Position.ToUnity();
                _zones[i].transform.localScale = Vector3.one * zones[i].Radius;
            }
        }

        /// <summary>A circle before the boss fires in all directions, a lane before it charges.</summary>
        private void DrawBossWarning(CombatSim sim)
        {
            bool burst = sim.BossAction == BossAction.WarnBurst;
            bool charge = sim.BossAction == BossAction.WarnCharge;
            _bossWarning.enabled = (burst || charge) && !sim.IsOver;
            if (!_bossWarning.enabled) return;

            Color color = Danger;
            color.a = 0.3f + 0.15f * Mathf.Sin(Time.time * 25f);
            _bossWarning.color = color;
            Vector2 position = _bossAttack.Position.ToUnity();
            if (burst)
            {
                _bossWarning.sprite = _art.Circle;
                _bossWarning.transform.SetPositionAndRotation(position, Quaternion.identity);
                _bossWarning.transform.localScale = Vector3.one * _bossAttack.Radius;
                return;
            }

            Vector2 direction = _bossAttack.Direction.ToUnity();
            _bossWarning.sprite = _art.Square;
            _bossWarning.transform.SetPositionAndRotation(position + direction * (_bossAttack.Radius * 0.5f),
                Quaternion.Euler(0f, 0f, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg));
            _bossWarning.transform.localScale = new Vector3(_bossAttack.Radius, sim.Config.Boss.Radius * 2f, 1f);
        }

        private void DrawProjectiles(CombatSim sim, float blend)
        {
            ReadOnlySpan<Projectile> projectiles = sim.Projectiles;
            Match(_projectiles, projectiles.Length, _art.Arrow, "Projectile", EffectOrder);
            for (int i = 0; i < projectiles.Length; i++)
            {
                Projectile projectile = projectiles[i];
                SpriteRenderer view = _projectiles[i];
                bool round = projectile.Style == ShotStyle.Firebolt || projectile.Style == ShotStyle.Frostbolt ||
                             projectile.Style == ShotStyle.ShadowBolt;
                view.sprite = round ? _art.Circle : _art.Arrow;
                view.color = round ? ShotColor(sim.Heroes[projectile.HeroIndex].Stats) : Color.white;
                view.transform.localScale = round ? Vector3.one * 0.24f
                    : projectile.Style == ShotStyle.Dagger ? new Vector3(0.7f, 1f, 1f)
                    : projectile.Style == ShotStyle.Spear ? new Vector3(1.7f, 1.2f, 1f) : Vector3.one;
                view.transform.SetPositionAndRotation(
                    Vector2.Lerp(projectile.PreviousPosition.ToUnity(), projectile.Position.ToUnity(), blend),
                    Quaternion.Euler(0f, 0f, Mathf.Atan2(projectile.Velocity.Y, projectile.Velocity.X) * Mathf.Rad2Deg));
            }
        }

        private void DrawEffects()
        {
            for (int i = _effects.Count - 1; i >= 0; i--)
            {
                Effect effect = _effects[i];
                effect.Age += Time.deltaTime;
                if (effect.Age >= effect.Duration)
                {
                    Recycle(effect.Renderer);
                    _effects[i] = _effects[_effects.Count - 1];
                    _effects.RemoveAt(_effects.Count - 1);
                    continue;
                }

                float progress = effect.Age / effect.Duration;
                Color color = effect.Color;
                color.a *= 1f - progress;
                effect.Renderer.color = color;
                float scale = Mathf.Lerp(effect.StartScale, effect.EndScale, progress);
                effect.Renderer.transform.localScale = effect.Length > 0f ? new Vector3(effect.Length, scale, 1f) : Vector3.one * scale;
                _effects[i] = effect;
            }
        }

        private void MoveCamera(CombatSim sim, float blend)
        {
            Vector2 target = Vector2.Lerp(sim.PreviousPartyPosition.ToUnity(), sim.PartyPosition.ToUnity(), blend);
            // Stop at the walls so the screen is not filled with empty space.
            Vector2 half = sim.Config.RoomHalfSize.ToUnity() + Vector2.one;
            float viewHalfHeight = _camera.orthographicSize;
            float viewHalfWidth = viewHalfHeight * _camera.aspect;
            float limitX = Mathf.Max(0f, half.x - viewHalfWidth);
            float limitY = Mathf.Max(0f, half.y - viewHalfHeight);
            _camera.transform.position = new Vector3(
                Mathf.Clamp(target.x, -limitX, limitX), Mathf.Clamp(target.y, -limitY, limitY), -10f);
        }

        private void BuildRoom(SimConfig config)
        {
            Vector2 half = config.RoomHalfSize.ToUnity();
            SpriteRenderer floor = NewRenderer(_art.Floor, "Floor", FloorOrder);
            floor.drawMode = SpriteDrawMode.Tiled;
            floor.size = half * 2f;

            var wall = new Color(0.32f, 0.29f, 0.38f);
            AddWall(new Vector2(0f, half.y + 0.5f), new Vector2(half.x * 2f + 2f, 1f), wall);
            AddWall(new Vector2(0f, -half.y - 0.5f), new Vector2(half.x * 2f + 2f, 1f), wall);
            AddWall(new Vector2(half.x + 0.5f, 0f), new Vector2(1f, half.y * 2f), wall);
            AddWall(new Vector2(-half.x - 0.5f, 0f), new Vector2(1f, half.y * 2f), wall);
        }

        private void AddWall(Vector2 position, Vector2 size, Color color)
        {
            SpriteRenderer wall = NewRenderer(_art.Square, "Wall", FloorOrder + 1);
            wall.color = color;
            wall.transform.position = position;
            wall.transform.localScale = size;
        }

        /// <summary>A line that thins out, from a point to where the direction leads.</summary>
        private void AddBeam(Vector2 from, Vector2 direction, Color color, float duration, float width)
        {
            float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
            AddEffect(_art.Square, from + direction * 0.5f, angle, color, duration, width, 0f, direction.magnitude);
        }

        private void AddEffect(Sprite sprite, Vector2 position, float angle, Color color, float duration, float startScale,
            float endScale, float length = 0f)
        {
            SpriteRenderer view = _spareEffects.Count > 0 ? _spareEffects.Pop() : NewRenderer(sprite, "Effect", EffectOrder);
            view.enabled = true;
            view.sprite = sprite;
            view.color = color;
            view.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, 0f, angle));
            view.transform.localScale = length > 0f ? new Vector3(length, startScale, 1f) : Vector3.one * startScale;
            _effects.Add(new Effect
            {
                Renderer = view, Color = color, Duration = duration, StartScale = startScale, EndScale = endScale,
                Length = length
            });
        }

        private void Recycle(SpriteRenderer view)
        {
            view.enabled = false;
            _spareEffects.Push(view);
        }

        /// <summary>Grows a pool to <paramref name="count"/> and hides whatever is left over.</summary>
        private void Match(List<SpriteRenderer> pool, int count, Sprite sprite, string label, int order)
        {
            while (pool.Count < count) pool.Add(NewRenderer(sprite, label, order));
            for (int i = 0; i < pool.Count; i++) pool[i].enabled = i < count;
        }

        private SpriteRenderer NewRenderer(Sprite sprite, string label, int order = 0)
        {
            var child = new GameObject(label);
            child.transform.SetParent(transform, false);
            var view = child.AddComponent<SpriteRenderer>();
            view.sharedMaterial = _material;
            view.sprite = sprite;
            view.sortingOrder = order;
            return view;
        }

        /// <summary>Characters lower on the screen stand in front.</summary>
        private static int OrderFor(Vector2 position) => -Mathf.RoundToInt(position.y * 100f);
    }
}

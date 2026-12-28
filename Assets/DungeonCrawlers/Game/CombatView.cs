using System;
using System.Collections.Generic;
using DungeonCrawlers.Sim;
using UnityEngine;

namespace DungeonCrawlers.Game
{
    /// <summary>Draws the state of a <see cref="CombatSim"/>. It never changes the simulation.</summary>
    public sealed partial class CombatView : MonoBehaviour
    {
        /// <summary>Walking frames per second of enemies and companions.</summary>
        private const float StepsPerSecond = 6f;

        /// <summary>How far away an enemy can be for a standing hero to turn towards it.</summary>
        private const float LookDistance = 8f;

        private const int FloorOrder = -30000;
        private const int GroundOrder = -20000;
        private const int EffectOrder = 20000;

        /// <summary>Above everything of the party that lies on the floor.</summary>
        private const int DangerEdgeOrder = GroundOrder + 7;

        /// <summary>On the floor, but above everything that lies there.</summary>
        private const int FlatOrder = GroundOrder + 1;

        /// <summary>Discs up to this radius are sparks in the air and not areas on the floor.</summary>
        private const float SmallDisc = 0.6f;

        /// <summary>World units covered by the ability buttons, the bars at the top and the Formation button.</summary>
        private const float ButtonsWidth = 5.5f;
        private const float BarsHeight = 2f;
        private const float FormationHeight = 1.7f;
        /// <summary>Just above the head, because the next hero may stand right behind.</summary>
        private const float HealthBarHeight = 0.56f;

        private const float HitFlashSeconds = 0.08f;
        /// <summary>In one step. A blast can hit fifty enemies at once, and they all flash anyway.</summary>
        private const int MostHitsShown = 3;
        private const float BossRadius = 1.1f;

        private const float CurseRingSeconds = 0.08f;
        private static readonly Color Frozen = new Color(0.45f, 0.8f, 1f);
        private static readonly Color Marked = new Color(0.75f, 1f, 0.4f);
        private static readonly Color Rooted = new Color(0.55f, 0.75f, 0.3f);
        private static readonly Color Cursed = new Color(1f, 0.6f, 0.9f);
        private static readonly Color Slowed = new Color(0.75f, 0.85f, 0.95f);
        private static readonly Color Danger = new Color(1f, 0.2f, 0.15f);
        private static readonly Color Poison = new Color(0.55f, 0.85f, 0.25f);

        /// <summary>Darker, because pools pile up, and many on one spot would outshine the characters in them.</summary>
        private static readonly Color PoolGreen = new Color(0.4f, 0.66f, 0.2f);

        /// <summary>Indexed by <see cref="ChampionTrait"/>.</summary>
        private static readonly Color[] ChampionColors =
        {
            Color.clear, new Color(1f, 0.8f, 0.3f, 0.9f), new Color(0.4f, 0.95f, 1f, 0.9f), new Color(1f, 0.4f, 0.15f, 0.9f)
        };

        private static readonly Color Fire = new Color(1f, 0.55f, 0.15f);

        /// <summary>Dark enough to stand out from monsters that are awake.</summary>
        private static readonly Color Asleep = new Color(0.55f, 0.58f, 0.82f);
        private static readonly Color Stopped = new Color(0.65f, 0.55f, 0.85f);
        private static readonly Color Arcane = new Color(0.75f, 0.6f, 1f);

        private struct Effect
        {
            public SpriteRenderer Renderer;
            public Sprite Shape;
            public Color Color;
            public float Age;
            public float Duration;
            public float StartScale;
            public float EndScale;
        }

        private sealed class HeroView
        {
            public SpriteRenderer Body;
            public SpriteRenderer Ring;
            public SpriteRenderer BarBack;
            public SpriteRenderer BarFill;
            public float HurtTime;
            public Sprite[] Frames;
            public HeroPose Pose = new HeroPose();
        }

        private readonly HeroView[] _heroes = new HeroView[CombatSim.PartySize];
        private readonly List<SpriteRenderer> _companions = new List<SpriteRenderer>();
        private readonly List<SpriteRenderer> _enemies = new List<SpriteRenderer>();
        private readonly List<SpriteRenderer> _projectiles = new List<SpriteRenderer>();
        private readonly List<SpriteRenderer> _enemyShots = new List<SpriteRenderer>();
        private readonly List<SpriteRenderer> _gems = new List<SpriteRenderer>();
        private readonly List<SpriteRenderer> _zones = new List<SpriteRenderer>();
        private readonly List<SpriteRenderer> _zoneEdges = new List<SpriteRenderer>();
        private readonly List<SpriteRenderer> _totems = new List<SpriteRenderer>();
        private readonly List<SpriteRenderer> _hazards = new List<SpriteRenderer>();
        private readonly List<SpriteRenderer> _hazardWarnings = new List<SpriteRenderer>();
        private readonly List<SpriteRenderer> _championRings = new List<SpriteRenderer>();
        private readonly List<SpriteRenderer> _pillars = new List<SpriteRenderer>();
        private readonly SpriteRenderer[] _walls = new SpriteRenderer[4];
        private readonly List<Effect> _effects = new List<Effect>();
        private readonly Stack<SpriteRenderer> _spareEffects = new Stack<SpriteRenderer>();
        private readonly Dictionary<int, float> _enemyFlashes = new Dictionary<int, float>();

        // Animations of a single picture.
        private Sprite[] _arrow;
        private Sprite[] _note;
        private Sprite[] _hammer;
        private Sprite[] _falcon;
        private Sprite[] _soul;

        private GameArt _art;
        private Material _material;
        private Camera _camera;
        private SpriteRenderer _floor;
        private SpriteRenderer _bossWarning;
        private SimEvent _bossAttack;
        private readonly SpriteRenderer[] _bossEdges = new SpriteRenderer[4];
        private readonly List<SpriteRenderer> _hazardEdges = new List<SpriteRenderer>();
        private float _time;
        private float _frameSeconds;
        private float _nextCurseRing;

        public void Build(GameArt art, Material material, Camera viewCamera)
        {
            _art = art;
            _arrow = new[] { art.Arrow };
            _note = new[] { art.Note };
            _hammer = new[] { art.Hammer };
            _falcon = new[] { art.Falcon };
            _soul = new[] { art.Soul };
            _material = material;
            _camera = viewCamera;
            _floor = NewRenderer(null, "Floor", FloorOrder);
            for (int i = 0; i < _walls.Length; i++) _walls[i] = NewRenderer(null, "Wall", FloorOrder + 1);
            _bossWarning = NewRenderer(art.Square, "Boss warning", GroundOrder + 4);
            for (int i = 0; i < _bossEdges.Length; i++) _bossEdges[i] = NewRenderer(art.Square, "Boss warning edge", DangerEdgeOrder);
            _bossShield = NewRenderer(art.Ring, "Boss shield", BacklightOrder);
            BuildPointers();
            BuildTreasure();
            BuildEndings();
            BuildSurprises();
            BuildMap();

            for (int i = 0; i < _heroes.Length; i++)
            {
                _heroes[i] = new HeroView
                {
                    Body = NewRenderer(null, "Hero"),
                    Ring = NewRenderer(art.Ring, "Hero ring", GroundOrder + 4),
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
                _heroes[i].Frames = _art.HeroFrames(sim.Heroes[i].Class, sim.Heroes[i].Race);
                _heroes[i].Pose = new HeroPose();
                _heroes[i].HurtTime = 0f;
            }

            EnterFloor(sim);
        }

        /// <summary>Shows a new room, at the start of a run or below a gate.</summary>
        public void EnterFloor(CombatSim sim)
        {
            ShowRoom(sim);
            _shakeUntil = 0f;
            _enemyFlashes.Clear();
            foreach (Effect effect in _effects) Recycle(effect.Renderer);
            _effects.Clear();
            ClearParticles();
            DungeonKind kind = sim.Config.Dungeon.Kind;
            _deathElement = DeathElementOf(kind);
            _deathShard = DeathShardOf(kind);
        }

        /// <summary>Call after each simulation step, because events only last one step.</summary>
        public void ReadEvents(CombatSim sim)
        {
            int hits = 0;
            foreach (SimEvent simEvent in sim.Events)
            {
                Vector2 position = simEvent.Position.ToUnity();
                switch (simEvent.Type)
                {
                    case SimEventType.Sweep:
                        AddSweep(sim, simEvent, position);
                        break;
                    case SimEventType.Explosion:
                        AddBlast(ElementOf(sim.Heroes[simEvent.Subject].Stats.Shot), position, simEvent.Radius);
                        break;
                    case SimEventType.Sanctuary:
                        Wave(position, HolyLight, 0.5f, 0.4f, simEvent.Radius);
                        Circle(Fx.HolyFlame, position, 12, simEvent.Radius * 0.9f, 0.7f, 0.1f);
                        break;
                    case SimEventType.Pulse:
                        Wave(position, new Color(1f, 0.92f, 0.55f, 0.8f), 0.35f, 0.4f, simEvent.Radius);
                        for (int i = 0; i < 5; i++)
                            Play(Fx.Spark(Element.Holy), position + OnCircle(i * 72f + simEvent.Radius * 90f + _time * 50f) * (simEvent.Radius * 0.8f), 0.35f, 0.15f, isMinor: true);
                        break;
                    case SimEventType.Taunt:
                        AddTaunt(sim, simEvent, position);
                        break;
                    case SimEventType.Encore:
                        Color tune = HeroColor(sim, simEvent, 1f);
                        foreach (Hero ally in sim.Heroes)
                        {
                            if (ally.IsDown) continue;
                            Rise(_note, ally.Position.ToUnity() + new Vector2(0f, 0.6f), 2, 0.8f, tune);
                            Rise(Fx.Chevron, ally.Position.ToUnity(), 2, 0.6f, tune);
                        }

                        Wave(position, tune, 0.6f, 0.5f, simEvent.Radius);
                        if (sim.Heroes[simEvent.Subject].EncoreHealed >= 1f) AddHealing(sim);
                        break;
                    case SimEventType.Bloom:
                        AddHealing(sim);
                        break;
                    case SimEventType.LayOnHands:
                        Vector2 patient = position + simEvent.Direction.ToUnity();
                        Streak(position, simEvent.Direction.ToUnity(), Element.Holy, 0.3f);
                        Wave(patient, HolyLight, 0.5f, 0.9f, 0.4f);
                        AddPillar(patient);
                        Rise(Fx.Plus, patient, 4, 0.7f);
                        break;
                    case SimEventType.Rally:
                        AddRally(sim, simEvent, position);
                        break;
                    case SimEventType.Lightning:
                        if (sim.Heroes[simEvent.Subject].Class == HeroClass.Bard)
                        {
                            Streak(position, simEvent.Direction.ToUnity(), Element.Light, 0.25f, HeroColor(sim, simEvent, 0.7f));
                            AddEffect(_art.Note, position + simEvent.Direction.ToUnity() + new Vector2(0f, 0.4f), 0f,
                                HeroColor(sim, simEvent, 1f), 0.4f, 1f, 1.5f);
                            break;
                        }

                        Bolt(position, simEvent.Direction.ToUnity());
                        break;
                    case SimEventType.ShadowStrike:
                        Vector2 victim = position + simEvent.Direction.ToUnity();
                        Streak(position, simEvent.Direction.ToUnity(), Element.Shadow, 0.35f);
                        Play(Fx.ShadowCut, victim, 0.25f, angle: UnityEngine.Random.Range(0f, 360f));
                        Play(Fx.Puff(Element.Shadow), position, 0.4f);
                        break;
                    case SimEventType.CriticalHit:
                        Play(Fx.Hit, position + new Vector2(0f, simEvent.Radius), 0.2f, isMinor: true);
                        Play(Fx.Spark(Element.Holy), position + new Vector2(simEvent.Radius, simEvent.Radius * 1.5f), 0.3f, 0.05f, isMinor: true);
                        break;
                    case SimEventType.CurseBurst:
                        // Whole crowds go off at once, and that many rings would cover everything.
                        if (Time.time >= _nextCurseRing)
                        {
                            _nextCurseRing = Time.time + CurseRingSeconds;
                            Wave(position, HeroColor(sim, simEvent, 0.45f), 0.25f, 0.3f, simEvent.Radius);
                        }

                        Play(Fx.Puff(Element.Shadow), position, 0.4f, isMinor: true);
                        break;
                    case SimEventType.Entangle:
                        Wave(position, HeroColor(sim, simEvent, 1f), 0.5f, simEvent.Radius * 1.4f, simEvent.Radius);
                        Fill(Fx.Vine, position, simEvent.Radius, PiecesFor(simEvent.Radius, 0.5f), 1.1f, 0.25f, isStanding: true);
                        break;
                    case SimEventType.SoulDrain:
                        Wave(position, HeroColor(sim, simEvent, 1f), 0.5f, simEvent.Radius * 1.4f, simEvent.Radius);
                        Fill(Fx.ShadowFlame, position, simEvent.Radius, PiecesFor(simEvent.Radius, 0.45f), 0.6f, 0.2f, isStanding: true);
                        break;
                    case SimEventType.LeapLanded:
                        AddSlam(position, simEvent.Radius, HeroColor(sim, simEvent, 1f));
                        if (sim.Heroes[simEvent.Subject].Stats.Auto == AutoAbility.BloodNova) Spray(Fx.BloodDrop, position, 10, simEvent.Radius * 2f, 0.6f);
                        if (sim.Heroes[simEvent.Subject].Class == HeroClass.Fighter) Fill(Fx.Flame, position, simEvent.Radius, 6, 0.45f, 0.1f, isStanding: true);
                        break;
                    case SimEventType.VolleyHit:
                        AddArrowRain(position, simEvent.Radius, 6, Element.Dust, null);
                        break;
                    case SimEventType.IceStorm:
                        AddHail(position, simEvent.Radius, 12);
                        Fill(Fx.IceSpike, position, simEvent.Radius, 7, 0.9f, 0.3f, isStanding: true);
                        break;
                    case SimEventType.Blizzard:
                        AddEffect(_art.Circle, position, 0f, Faded(Frozen, 0.5f), 0.9f, simEvent.Radius * 0.7f, simEvent.Radius);
                        Wave(position, Color.white, 0.5f, 0.5f, simEvent.Radius);
                        Fill(Fx.Burst(Element.Frost), position, simEvent.Radius, PiecesFor(simEvent.Radius, 0.2f), 0.5f, 0.2f);
                        AddHail(position, simEvent.Radius, 18);
                        break;
                    case SimEventType.Blastnova:
                        Wave(position, new Color(1f, 0.85f, 0.35f, 1f), 0.45f, 0.6f, simEvent.Radius);
                        Fill(Fx.Burst(Element.Fire), position, simEvent.Radius, PiecesFor(simEvent.Radius, 0.45f), 0.5f, 0.25f);
                        Spray(Fx.Spark(Element.Fire), position, 10, simEvent.Radius * 1.6f, 0.6f);
                        break;
                    case SimEventType.FlameWave:
                        AddFlameWave(position, simEvent.Direction.ToUnity(), simEvent.Radius, sim.Config.FlameWaveDegrees);
                        break;
                    case SimEventType.TimeStop:
                        AddClock(position, simEvent.Radius);
                        break;
                    case SimEventType.ArcaneNova:
                        AddArcaneNova(position, simEvent.Radius);
                        break;
                    case SimEventType.Shout:
                        // Two rings closing in, because the enemies come running.
                        Wave(position, HeroColor(sim, simEvent, 1f), 0.45f, simEvent.Radius, 0.6f);
                        Wave(position, HeroColor(sim, simEvent, 0.7f), 0.7f, simEvent.Radius, 0.6f);
                        break;
                    case SimEventType.SpiritTotem:
                        Wave(position, HeroColor(sim, simEvent, 1f), 0.5f, 0.4f, simEvent.Radius);
                        Play(Fx.Burst(Element.Dust), position, 0.4f);
                        Rise(Fx.Spark(Element.Frost), position, 6, 0.8f, width: 0.6f);
                        break;
                    case SimEventType.AutoAbility:
                        AddAutoAbility(sim, simEvent, position);
                        break;
                    case SimEventType.PrestigeAbility:
                        AddPrestigeAbility(sim, simEvent, position);
                        break;
                    case SimEventType.FieldHit:
                        AddFieldHit(sim, simEvent, position);
                        break;
                    case SimEventType.Spin:
                        Color blade = Color.Lerp(HeroColor(sim, simEvent, 1f), Color.white, 0.4f);
                        AddWhirl(position, simEvent.Radius, blade);
                        break;
                    case SimEventType.LightningHeal:
                        Streak(position, simEvent.Direction.ToUnity(), Element.Nature, 0.25f);
                        Rise(Fx.Plus, position + simEvent.Direction.ToUnity(), 3, 0.6f);
                        break;
                    case SimEventType.FrostNova:
                        AddFrostNova(position, simEvent.Radius);
                        break;
                    case SimEventType.Shatter:
                        Play(Fx.Burst(Element.Frost), position, 0.35f, isMinor: true);
                        Spray(Fx.IceShard, position, 5, 4f, isMinor: true);
                        break;
                    case SimEventType.RuneReleased:
                        Color sign = EquipmentInfo.ColorOf((RuneKind)simEvent.Subject);
                        Wave(position, sign, 0.4f, simEvent.Radius * 0.5f, simEvent.Radius);
                        Fill(Fx.Puff(Element.Light), position, simEvent.Radius, 4, 0.4f, 0.1f, tint: sign);
                        break;
                    case SimEventType.LevelUp:
                        Wave(position, UiKit.Gold, 0.7f, 0.5f, 4f);
                        foreach (Hero ally in sim.Heroes)
                        {
                            if (ally.IsDown) continue;
                            AddPillar(ally.Position.ToUnity());
                            Rise(Fx.Spark(Element.Holy), ally.Position.ToUnity(), 5, 0.8f);
                        }
                        break;
                    case SimEventType.BossArrived:
                        Wave(position, Danger, 1.2f, 1f, 9f);
                        AddSlam(position, 2.5f, Danger);
                        break;
                    case SimEventType.BossWarnBurst:
                    case SimEventType.BossWarnCharge:
                    case SimEventType.BossWarnFan:
                        _bossAttack = simEvent;
                        break;
                    case SimEventType.BossBlinked:
                        Vector2 arrival = position + simEvent.Direction.ToUnity();
                        Fill(Fx.Burst(Element.Shadow), position, simEvent.Radius, 4, 0.45f, 0.05f);
                        Fill(Fx.Burst(Element.Shadow), arrival, simEvent.Radius, 4, 0.45f, 0.05f);
                        Wave(arrival, HeroInfo.For(HeroClass.Warlock).Color, 0.5f, simEvent.Radius * 3f, simEvent.Radius);
                        break;
                    case SimEventType.BossEnraged:
                        Wave(position, Danger, 0.9f, simEvent.Radius, 6f);
                        Fill(Fx.Flame, position, simEvent.Radius * 1.5f, 9, 0.7f, 0.2f, isStanding: true);
                        break;
                    case SimEventType.Eruption:
                        AddEruption(sim, position, simEvent.Radius);
                        break;
                    case SimEventType.EnemiesHealed:
                        Wave(position, Poison, 0.6f, 0.5f, simEvent.Radius);
                        Fill(Fx.Plus, position, simEvent.Radius, 8, 0.6f, 0.3f);
                        break;
                    case SimEventType.EnemyHit:
                        _enemyFlashes[simEvent.Subject] = Time.time + HitFlashSeconds;
                        if (hits++ < MostHitsShown)
                            Play(Fx.Hit, position + UnityEngine.Random.insideUnitCircle * 0.2f, 0.16f, isMinor: true);
                        break;
                    case SimEventType.EnemyDied:
                        _enemyFlashes.Remove(simEvent.Subject);
                        AddDeath(position, simEvent.Radius);
                        break;
                    case SimEventType.HeroHurt:
                        _heroes[simEvent.Subject].HurtTime = Time.time;
                        Spray(Fx.BloodDrop, position, 2, 2.2f, 0.35f, isMinor: true);
                        break;
                    case SimEventType.HeroDowned:
                        Wave(position, new Color(1f, 0.2f, 0.2f, 0.9f), 0.6f, 0.3f, 2.2f);
                        Play(Fx.Skull, position + new Vector2(0f, 0.6f), 1.1f, velocity: new Vector2(0f, 0.6f));
                        Play(Fx.Burst(Element.Smoke), position, 0.5f);
                        break;
                    case SimEventType.HeroRevived:
                        Wave(position, new Color(0.5f, 1f, 0.6f, 0.9f), 0.6f, 0.3f, 2.2f);
                        AddPillar(position);
                        Rise(Fx.Plus, position, 5, 0.8f);
                        break;
                    case SimEventType.PhoenixRose:
                        Wave(position, Fire, 0.9f, 0.5f, simEvent.Radius);
                        Fill(Fx.Burst(Element.Fire), position, simEvent.Radius, 12, 0.55f, 0.35f);
                        Fill(Fx.HolyFlame, position, simEvent.Radius * 0.7f, 8, 0.9f, 0.3f, isStanding: true);
                        break;
                    default:
                        if (!ReadBossEvent(sim, simEvent) && !ReadTechniqueEvent(sim, simEvent) && !ReadEndingEvent(simEvent) && !ReadRuleEvent(sim, simEvent) && !ReadMapEvent(sim, simEvent) && !ReadPuzzleEvent(sim, simEvent)) ReadTreasureEvent(sim, simEvent);
                        break;
                }
            }
        }

        /// <param name="blend">How far this frame sits between the previous and latest step, 0 to 1.</param>
        /// <param name="covered">The parts of the screen behind bars, messages and buttons, in pixels.</param>
        public void Draw(CombatSim sim, float blend, List<Rect> covered)
        {
            PixelCamera.Fit(_camera);
            // First, because the pointers have to know what is on screen.
            MoveCamera(sim, blend);
            FindFreeView(sim, blend, covered);
            DrawMap(sim);
            // Measured in the fight's own time, so nobody walks on the spot while it is paused.
            float time = sim.Time + blend * CombatSim.StepSeconds;
            _frameSeconds = Mathf.Clamp(time - _time, 0f, 0.1f);
            _time = time;
            DrawZones(sim);
            DrawHazards(sim);
            DrawStars(sim);
            DrawBossWarning(sim);
            DrawGems(sim, blend);
            _mainSpot = null;
            DrawTreasure(sim, blend);
            DrawEnding(sim);
            DrawHeroes(sim, blend);
            FindHeroes();
            DrawCompanions(sim, blend);
            DrawEnemies(sim, blend);
            DrawBossState(sim, blend);
            DrawSurprises(sim, blend);
            DrawBossPointer(sim);
            DrawLockPointer(sim);
            DrawProjectiles(sim, blend);
            DrawEnemyShots(sim, blend);
            DrawEffects();
            DrawParticles();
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
                if (!hero.IsDown)
                {
                    Vector2 velocity = (hero.Position - hero.PreviousPosition).ToUnity() / CombatSim.StepSeconds;
                    view.Pose.Update(velocity, ToNearestEnemy(sim, hero), _frameSeconds);
                }

                bool isBear = hero.Class == HeroClass.Druid && hero.Stats.Attack == AttackStyle.Sweep;
                view.Body.sprite = isBear ? _art.Bear[view.Pose.Step] : view.Frames[view.Pose.Frame];
                view.Body.flipX = isBear && view.Pose.FacesLeft;
                bool hurt = Time.time - view.HurtTime < HitFlashSeconds && view.HurtTime > 0f;
                view.Body.color = hero.IsDown ? new Color(0.45f, 0.45f, 0.5f) : hurt ? new Color(1f, 0.4f, 0.4f)
                    : sim.WebTime > 0f ? Slowed : Color.white;

                // While a hero is down their ring closes in as the revive completes.
                Color ring = hero.IsDown ? new Color(0.5f, 1f, 0.6f) : HeroInfo.For(hero.Class).Color;
                ring.a = hero.IsDown ? 0.9f : 0.75f;
                view.Ring.color = ring;
                view.Ring.transform.position = position + new Vector2(0f, hero.IsDown ? 0f : -0.3f);
                float revive = Mathf.Lerp(sim.Config.ReviveRadius, 0.4f, hero.ReviveProgress);
                view.Ring.sprite = _art.Fit(_art.Ring, hero.IsDown ? revive : 1f);
                view.Ring.transform.localScale = hero.IsDown
                    ? Vector3.one * revive
                    : new Vector3(0.5f, 0.28f, 1f) * (hero.TauntTime > 0f || hero.RallyTime > 0f || hero.GuardTime > 0f || hero.FrenzyTime > 0f ? 1.6f : 1f);

                float health = hero.Health / hero.Stats.MaxHealth;
                bool showBar = !hero.IsDown && health < 0.999f;
                view.BarBack.enabled = view.BarFill.enabled = showBar;
                if (!showBar) continue;
                view.BarBack.transform.position = position + new Vector2(0f, HealthBarHeight);
                view.BarFill.transform.position = position + new Vector2(-0.45f * (1f - health), HealthBarHeight);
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
                view.sprite = Animate(_art.Companions[(int)companion.Type], i);
                view.transform.position = position;
                view.sortingOrder = OrderFor(position);
                float step = companion.Position.X - companion.PreviousPosition.X;
                if (Mathf.Abs(step) > 0.001f) view.flipX = step < 0f;
            }
        }

        /// <returns>Zero when none is close.</returns>
        private static Vector2 ToNearestEnemy(CombatSim sim, Hero hero)
        {
            Vector2 nearest = Vector2.zero;
            float best = LookDistance * LookDistance;
            foreach (Enemy enemy in sim.Enemies)
            {
                Vector2 way = (enemy.Position - hero.Position).ToUnity();
                if (way.sqrMagnitude >= best) continue;
                best = way.sqrMagnitude;
                nearest = way;
            }

            return nearest;
        }

        /// <param name="offset">Keeps a crowd from marching in step.</param>
        private Sprite Animate(Sprite[] frames, int offset) => frames[((int)(_time * StepsPerSecond) + offset) % frames.Length];

        /// <summary>The face of a clock whose hands stand still.</summary>
        private void AddClock(Vector2 position, float radius)
        {
            AddEffect(_art.Circle, position, 0f, new Color(Arcane.r, Arcane.g, Arcane.b, 0.3f), 0.9f, radius, radius);
            Wave(position, Color.white, 0.9f, radius, radius);
            Wave(position, Arcane, 0.4f, 0.4f, radius);
            Fill(Fx.Spark(Element.Arcane), position, radius, 14, 0.5f, 0.4f);
            for (int hour = 0; hour < 12; hour++)
                Play(Fx.Puff(Element.Arcane), position + OnCircle(hour * 30f) * (radius * 0.85f), 0.9f, order: FlatOrder + 1);

            Play(Fx.LongHand, position, 0.9f, angle: 90f, order: BacklightOrder);
            Play(Fx.ShortHand, position, 0.9f, angle: 30f, order: BacklightOrder);
        }

        /// <summary>The colour of the hero an event belongs to.</summary>
        private static Color HeroColor(CombatSim sim, in SimEvent simEvent, float alpha)
        {
            Color color = HeroInfo.For(sim.Heroes[simEvent.Subject].Class).Color;
            color.a = alpha;
            return color;
        }

        private void DrawEnemies(CombatSim sim, float blend)
        {
            ReadOnlySpan<Enemy> enemies = sim.Enemies;
            Match(_enemies, enemies.Length, null, "Enemy", 0);
            int champions = 0;
            for (int i = 0; i < enemies.Length; i++)
            {
                Enemy enemy = enemies[i];
                int type = (int)enemy.Type;
                Vector2 position = Vector2.Lerp(enemy.PreviousPosition.ToUnity(), enemy.Position.ToUnity(), blend);
                SpriteRenderer view = _enemies[i];
                bool isBoss = enemy.Type == EnemyType.Boss;
                Sprite[] frames = isBoss ? _art.Bosses[(int)sim.Config.Dungeon.Kind]
                    : enemy.Type == EnemyType.Goblin && sim.Loot != null ? _art.GoblinLoot : _art.Enemies[type];
                view.sprite = enemy.IsAsleep ? _art.SleepingEnemies[type] ?? frames[0] : enemy.FreezeTime > 0f || enemy.StopTime > 0f ? frames[0] : Animate(frames, enemy.Id);
                // Ordinary enemies carry their weapons on the side of the party. A boss is too big to keep turning around.
                view.flipX = !isBoss && position.x > sim.PartyPosition.X;
                view.transform.position = position;
                // Giants and big bosses are drawn as large as they are.
                view.transform.localScale = Vector3.one * (enemy.Radius / DrawnRadius(enemy, sim.Config));
                int order = OrderFor(position);
                view.sortingOrder = sim.Config.StatsFor(enemy.Type).IsRooted ? BehindHeroes(position, order) : order;
                view.color = isBoss && IsUnderground(sim) ? Color.clear : EnemyColor(enemy);
                if (enemy.Trait != ChampionTrait.None) DrawChampionRing(champions++, enemy, position);
            }

            Match(_championRings, champions, _art.Ring, "Champion ring", GroundOrder + 4);
        }

        /// <summary>The radius that the picture of this enemy was drawn for.</summary>
        private static float DrawnRadius(in Enemy enemy, SimConfig config) =>
            enemy.Type == EnemyType.Boss ? BossRadius : config.StatsFor(enemy.Type).Radius;

        private void DrawChampionRing(int index, in Enemy enemy, Vector2 position)
        {
            if (index == _championRings.Count) _championRings.Add(NewRenderer(_art.Ring, "Champion ring", GroundOrder + 4));
            SpriteRenderer ring = _championRings[index];
            ring.sprite = _art.Fit(_art.Ring, enemy.Radius * 1.7f);
            ring.color = ChampionColors[(int)enemy.Trait];
            ring.transform.position = position + new Vector2(0f, -enemy.Radius * 0.8f);
            ring.transform.localScale = new Vector3(1.7f, 0.95f, 1f) * enemy.Radius;
        }

        private Color EnemyColor(in Enemy enemy)
        {
            if (_enemyFlashes.TryGetValue(enemy.Id, out float until) && until > Time.time) return new Color(1f, 0.45f, 0.35f);
            if (enemy.FreezeTime > 0f) return Frozen;
            if (enemy.StopTime > 0f) return Stopped;
            if (enemy.IsAsleep) return Asleep;
            if (enemy.Action == EnemyAction.WindUp) return Color.Lerp(Color.white, Danger, 0.5f + 0.5f * Mathf.Sin(Time.time * 30f));
            if (enemy.Type == EnemyType.Egg && enemy.ActionTime < HatchingSeconds)
                return Color.Lerp(Color.white, Danger, 0.35f + 0.35f * Mathf.Sin(Time.time * 20f));
            if (enemy.HoldTime > 0f) return Rooted;
            if (enemy.BurnTime > 0f) return Color.Lerp(Fire, Color.white, 0.35f);
            if (enemy.MarkTime > 0f) return Marked;
            if (enemy.CurseTime > 0f) return Cursed;
            if (enemy.SlowTime > 0f || enemy.ChillTime > 0f) return Slowed;
            return enemy.IsRisen ? Risen : Color.white;
        }

        private void DrawEnemyShots(CombatSim sim, float blend)
        {
            ReadOnlySpan<EnemyShot> shots = sim.EnemyShots;
            Match(_enemyShots, shots.Length, null, "Enemy shot", EffectOrder + 5);
            for (int i = 0; i < shots.Length; i++)
            {
                _enemyShots[i].sprite = shots[i].Slow > 0f ? _art.WebShot : _art.EnemyShot;
                _enemyShots[i].transform.position =
                    Vector2.Lerp(shots[i].PreviousPosition.ToUnity(), shots[i].Position.ToUnity(), blend);
            }
        }

        private void DrawGems(CombatSim sim, float blend)
        {
            ReadOnlySpan<Gem> gems = sim.Gems;
            Match(_gems, gems.Length, null, "Gem", GroundOrder + 5);
            for (int i = 0; i < gems.Length; i++)
            {
                _gems[i].sprite = gems[i].Value > 1 ? _art.BigGem : _art.Gem;
                _gems[i].transform.position = Vector2.Lerp(gems[i].PreviousPosition.ToUnity(), gems[i].Position.ToUnity(), blend);
            }
        }

        private void DrawZones(CombatSim sim)
        {
            ReadOnlySpan<Zone> zones = sim.Zones;
            Match(_zones, zones.Length, _art.Circle, "Zone", GroundOrder);
            Match(_zoneEdges, zones.Length, null, "Zone edge", GroundOrder + 1);
            int totems = 0;
            foreach (Zone zone in zones)
                if (zone.Type == ZoneType.SpiritTotem || zone.Type == ZoneType.Decoy) totems++;
            Match(_totems, totems, _art.Totem, "Totem", 0);
            for (int i = 0; i < zones.Length; i++)
            {
                Hero owner = sim.Heroes[zones[i].HeroIndex];
                Color color = zones[i].Type == ZoneType.Field ? ColorOf(owner.Stats.Signature) :
                    zones[i].Type == ZoneType.IceStorm ? Frozen : HeroInfo.For(owner.Class).Color;
                color.a = 0.22f * Mathf.Clamp01(zones[i].Life * 2f);
                _zones[i].color = color;
                _zones[i].transform.position = zones[i].Position.ToUnity();
                // The ring comes in steps, and the disc has to end where it does.
                _zoneEdges[i].sprite = Fx.Wave(zones[i].Radius, out float stretch, out float radius);
                _zoneEdges[i].transform.localScale = Vector3.one * stretch;
                _zoneEdges[i].transform.position = zones[i].Position.ToUnity();
                color.a *= 3f;
                _zoneEdges[i].color = color;
                _zones[i].sprite = _art.Fit(_art.Circle, radius);
                _zones[i].transform.localScale = Vector3.one * radius;
                StirZone(zones[i], owner.Stats);
                bool isDecoy = zones[i].Type == ZoneType.Decoy;
                if (!isDecoy && zones[i].Type != ZoneType.SpiritTotem) continue;
                SpriteRenderer totem = _totems[--totems];
                totem.sprite = isDecoy ? _heroes[zones[i].HeroIndex].Frames[0] : _art.Totem;
                totem.color = isDecoy ? new Color(1f, 0.9f, 0.6f, 0.85f) : Color.white;
                totem.transform.position = zones[i].Position.ToUnity();
                totem.sortingOrder = OrderFor(zones[i].Position.ToUnity());
            }
        }

        /// <summary>A pale circle shows the size of what is coming, and a second one fills it as time runs out.</summary>
        private void DrawHazards(CombatSim sim)
        {
            ReadOnlySpan<Hazard> hazards = sim.Hazards;
            Match(_hazards, hazards.Length, _art.Circle, "Hazard", GroundOrder + 3);
            Match(_hazardWarnings, hazards.Length, _art.Circle, "Hazard warning", GroundOrder + 4);
            Match(_hazardEdges, hazards.Length, _art.Ring, "Hazard edge", DangerEdgeOrder);
            for (int i = 0; i < hazards.Length; i++)
            {
                Hazard hazard = hazards[i];
                bool warns = hazard.Warning > 0f;
                Color color = hazard.IsStar ? UiKit.Gold : hazard.Type == HazardType.Pool ? PoolGreen : Danger;
                color.a = warns ? 0.25f : 0.38f * Mathf.Clamp01(hazard.Life * 2f);
                _hazards[i].color = color;
                _hazards[i].transform.position = _hazardWarnings[i].transform.position = hazard.Position.ToUnity();
                _hazards[i].sprite = _hazardWarnings[i].sprite = _art.Fit(_art.Circle, hazard.Radius);
                _hazards[i].transform.localScale = Vector3.one * hazard.Radius;

                if (!warns && hazard.Type == HazardType.Pool) StirPool(hazard);

                color.a = 0.35f;
                _hazardEdges[i].enabled = _hazardWarnings[i].enabled = warns;
                if (warns) DrawEdge(_hazardEdges[i], _art.Ring, hazard.Position.ToUnity(), Quaternion.identity, hazard.Radius, color);
                _hazardWarnings[i].color = color;
                _hazardWarnings[i].transform.localScale = Vector3.one * (hazard.Radius * (1f - hazard.Warning / hazard.WarningSeconds));
            }
        }

        /// <summary>A solid bright line around a warning, which shows on top of any color the party puts on the floor.</summary>
        private void DrawEdge(SpriteRenderer edge, Sprite outline, Vector2 position, Quaternion rotation, float radius, Color color)
        {
            edge.enabled = true;
            edge.sprite = _art.Fit(outline, radius);
            edge.color = EdgeColor(color);
            edge.transform.SetPositionAndRotation(position, rotation);
            edge.transform.localScale = Vector3.one * radius;
        }

        private static Color EdgeColor(Color color)
        {
            Color bright = Color.Lerp(color, Color.white, 0.15f);
            bright.a = 1f;
            return bright;
        }

        /// <summary>A circle before the boss fires in all directions, a lane before it charges, a cone before a fan.</summary>
        private void DrawBossWarning(CombatSim sim)
        {
            // The mark for a spiral stays on, because the shots keep coming from there.
            bool burst = sim.BossAction == BossAction.WarnBurst || sim.BossAction == BossAction.Spiral;
            bool fan = sim.BossAction == BossAction.WarnFan;
            bool charge = sim.BossAction == BossAction.WarnCharge;
            _bossWarning.enabled = (burst || charge || fan) && !sim.IsOver;
            foreach (SpriteRenderer edge in _bossEdges) edge.enabled = false;
            if (!_bossWarning.enabled) return;

            Color color = Danger;
            color.a = 0.5f + 0.12f * Mathf.Sin(Time.time * 25f);
            _bossWarning.color = color;
            Vector2 position = _bossAttack.Position.ToUnity();
            if (burst)
            {
                _bossWarning.sprite = _art.Fit(_art.Circle, _bossAttack.Radius);
                _bossWarning.transform.SetPositionAndRotation(position, Quaternion.identity);
                _bossWarning.transform.localScale = Vector3.one * _bossAttack.Radius;
                DrawEdge(_bossEdges[0], _art.Ring, position, Quaternion.identity, _bossAttack.Radius, color);
                return;
            }

            Vector2 direction = _bossAttack.Direction.ToUnity();
            Quaternion rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);
            if (fan)
            {
                _bossWarning.sprite = _art.Fit(_art.Cone, _bossAttack.Radius);
                _bossWarning.transform.SetPositionAndRotation(position, rotation);
                _bossWarning.transform.localScale = Vector3.one * _bossAttack.Radius;
                DrawEdge(_bossEdges[0], _art.ConeEdge, position, rotation, _bossAttack.Radius, color);
                return;
            }

            const float line = 3f / SpriteSheet.PixelsPerUnit;
            float width = sim.Config.Boss.Radius * 2f;
            Vector2 middle = position + direction * (_bossAttack.Radius * 0.5f);
            _bossWarning.sprite = _art.Square;
            _bossWarning.transform.SetPositionAndRotation(middle, rotation);
            _bossWarning.transform.localScale = new Vector3(_bossAttack.Radius, width, 1f);
            for (int i = 0; i < _bossEdges.Length; i++)
            {
                // Two long sides, then the two ends.
                bool isSide = i < 2;
                float end = i % 2 == 0 ? 0.5f : -0.5f;
                Vector2 offset = isSide ? Vector2.Perpendicular(direction) * (end * (width - line)) : direction * (end * (_bossAttack.Radius - line));
                SpriteRenderer edge = _bossEdges[i];
                edge.enabled = true;
                edge.sprite = _art.Square;
                edge.color = EdgeColor(color);
                edge.transform.SetPositionAndRotation(middle + offset, rotation);
                edge.transform.localScale = isSide ? new Vector3(_bossAttack.Radius, line, 1f) : new Vector3(line, width, 1f);
            }
        }

        private void DrawProjectiles(CombatSim sim, float blend)
        {
            ReadOnlySpan<Projectile> projectiles = sim.Projectiles;
            Match(_projectiles, projectiles.Length, null, "Projectile", EffectOrder);
            bool leavesTrail = Time.time >= _nextTrail;
            if (leavesTrail) _nextTrail = Time.time + TrailSeconds;
            for (int i = 0; i < projectiles.Length; i++)
            {
                Projectile projectile = projectiles[i];
                SpriteRenderer view = _projectiles[i];
                view.sprite = _art.Shot(projectile.Style);
                if (leavesTrail) AddTrail(projectile.Style, projectile.Position.ToUnity());
                Vector2 position = Vector2.Lerp(projectile.PreviousPosition.ToUnity(), projectile.Position.ToUnity(), blend);
                view.sortingOrder = BehindHeroes(position, EffectOrder);
                view.transform.SetPositionAndRotation(position,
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
                Shape(effect.Renderer, effect.Shape, scale);
                _effects[i] = effect;
            }
        }

        /// <summary>Points from the party to a boss that is off screen, so its attacks never come from nowhere.</summary>
        private void DrawBossPointer(CombatSim sim)
        {
            ReadOnlySpan<Enemy> enemies = sim.Enemies;
            int boss = -1;
            for (int i = 0; i < enemies.Length && boss < 0; i++)
                if (enemies[i].Type == EnemyType.Boss) boss = i;

            bool show = boss >= 0 && !sim.IsOver && !IsInClearView(enemies[boss].Position.ToUnity());
            if (!show)
            {
                _bossPointer.Hide();
                return;
            }

            PointToMain(_bossPointer, enemies[boss].Position.ToUnity(), _enemies[boss].sprite);
        }

        /// <summary>On screen and not behind the timer and boss health bar at the top.</summary>
        private bool IsInClearView(Vector2 position)
        {
            Vector3 point = _camera.WorldToViewportPoint(position);
            bool behindBars = point.y > 0.83f && point.x > 0.3f && point.x < 0.7f;
            return IsOnScreen(position) && !behindBars;
        }

        private void MoveCamera(CombatSim sim, float blend)
        {
            Vector2 target = Vector2.Lerp(sim.PreviousPartyPosition.ToUnity(), sim.PartyPosition.ToUnity(), blend);
            if (sim.Map != null)
            {
                // Hallways lead everywhere, and in the middle of the screen no bar or button covers the party.
                PlaceCamera(target);
                return;
            }

            // Stop at the walls so the screen is not filled with empty space, but go on far enough above, below
            // and to the right that heroes and chests in a corner stay clear of the bars and buttons there.
            Vector2 half = sim.Config.RoomHalfSize.ToUnity() + Vector2.one;
            float viewHalfHeight = _camera.orthographicSize;
            float viewHalfWidth = viewHalfHeight * _camera.aspect;
            float limitX = Mathf.Max(0f, half.x - viewHalfWidth);
            float limitY = Mathf.Max(0f, half.y - viewHalfHeight);
            PlaceCamera(new Vector2(
                Mathf.Clamp(target.x, -limitX - VaultWidth(sim, -1f), Mathf.Max(limitX, half.x - viewHalfWidth + ButtonsWidth) + VaultWidth(sim, 1f)),
                Mathf.Clamp(target.y, -Mathf.Max(limitY, half.y - viewHalfHeight + FormationHeight),
                    Mathf.Max(limitY, half.y - viewHalfHeight + BarsHeight))));
        }

        private void PlaceCamera(Vector2 middle)
        {
            Vector3 position = PixelCamera.Snap(middle + Shake());
            position.z = -10f;
            _camera.transform.position = position;
        }

        /// <summary>Every dungeon has its own size and stone, and pillars move from run to run.</summary>
        private void ShowRoom(CombatSim sim)
        {
            Vector2 half = sim.Config.RoomHalfSize.ToUnity();
            int kind = (int)sim.Config.Dungeon.Kind;
            _floor.sprite = _art.Floors[kind];
            _floor.drawMode = SpriteDrawMode.Tiled;
            _floor.size = half * 2f;

            Sprite wall = _art.Walls[kind];
            PlaceWall(0, wall, new Vector2(0f, half.y + 0.5f), new Vector2(half.x * 2f + 2f, 1f));
            PlaceWall(1, wall, new Vector2(0f, -half.y - 0.5f), new Vector2(half.x * 2f + 2f, 1f));
            PlaceWall(2, wall, new Vector2(half.x + 0.5f, 0f), new Vector2(1f, half.y * 2f));
            PlaceWall(3, wall, new Vector2(-half.x - 0.5f, 0f), new Vector2(1f, half.y * 2f));

            // Always under the characters, so nobody hides behind one.
            Match(_pillars, sim.Pillars.Count, null, "Pillar", GroundOrder + 5);
            for (int i = 0; i < sim.Pillars.Count; i++)
            {
                _pillars[i].sprite = _art.Pillar(sim.Config.Dungeon.Kind, sim.Pillars[i].Radius);
                _pillars[i].transform.position = sim.Pillars[i].Position.ToUnity();
            }
        }

        private void PlaceWall(int index, Sprite sprite, Vector2 position, Vector2 size)
        {
            _walls[index].sprite = sprite;
            _walls[index].drawMode = SpriteDrawMode.Tiled;
            _walls[index].size = size;
            _walls[index].transform.position = position;
        }

        /// <summary>A line that thins out, from a point to where the direction leads.</summary>
        /// <param name="isOnTop">For what must not disappear behind other effects.</param>
        private void AddEffect(Sprite sprite, Vector2 position, float angle, Color color, float duration, float startScale,
            float endScale, bool isOnTop = false)
        {
            SpriteRenderer view = _spareEffects.Count > 0 ? _spareEffects.Pop() : NewRenderer(sprite, "Effect", EffectOrder);
            // Rings and discs lie on the floor, so that nobody disappears behind them.
            bool isFlat = sprite == _art.Ring || sprite == _art.Circle && Mathf.Max(startScale, endScale) > SmallDisc;
            view.enabled = true;
            view.drawMode = SpriteDrawMode.Simple;
            view.sortingOrder = isOnTop ? EffectOrder + 3 : !isFlat ? EffectOrder : sprite == _art.Ring ? FlatOrder + 1 : FlatOrder;
            view.flipX = false;
            view.color = color;
            view.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, 0f, angle));
            Shape(view, sprite, startScale);
            _effects.Add(new Effect
            {
                Renderer = view, Shape = sprite, Color = color, Duration = duration, StartScale = startScale, EndScale = endScale
            });
        }

        private void Shape(SpriteRenderer view, Sprite sprite, float scale)
        {
            if (sprite == _art.Ring)
            {
                view.sprite = Fx.Wave(scale, out float stretch, out _);
                view.transform.localScale = Vector3.one * stretch;
                return;
            }

            view.sprite = _art.Fit(sprite, scale);
            view.transform.localScale = Vector3.one * scale;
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

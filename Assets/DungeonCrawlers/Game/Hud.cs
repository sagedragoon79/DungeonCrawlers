using System;
using System.Linq;
using DungeonCrawlers.Sim;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace DungeonCrawlers.Game
{
    /// <summary>Everything drawn over the fight: health, experience, boss bar, ability buttons and the touch stick.</summary>
    public sealed partial class Hud : MonoBehaviour
    {
        private const float AbilitySize = 112f;
        private const float AbilitySpread = 104f;
        private const float CalloutSeconds = 1.6f;
        private const float CaptiveSeconds = 4f;
        private const float BossBarWidth = 460f;
        /// <summary>As many as four different classes can learn.</summary>
        private const int TechniqueRows = 6;
        private const float HealthBar = 162f;

        /// <summary>Leaves room for a trinket.</summary>
        private const float ShortHealthBar = 126f;

        /// <summary>Letters that fit side by side in a round ability button.</summary>
        private const int LongestLine = 10;

        /// <summary>How far below the top edge callouts stay, to keep clear of the timer, boss bar, boosts and captive banner.</summary>
        private const float TechniqueCalloutTop = 230f;
        private const float CalloutTop = 266f;

        // Placed like the face buttons of a gamepad, in the order PlayerInput reads them.
        private static readonly Vector2[] AbilityOffsets = { Vector2.down, Vector2.right, Vector2.left, Vector2.up };

        private static readonly PickupType[] LastingBoosts = { PickupType.Might, PickupType.Haste, PickupType.Shield };

        // The free corners around the ability buttons, measured from the middle of all four.
        private static readonly Vector2[] AutoOffsets =
            { new Vector2(112f, -104f), new Vector2(112f, 104f), new Vector2(-112f, -104f), new Vector2(-112f, 104f) };

        /// <summary>Hides pointers and fights behind the banner, which would make its text hard to read.</summary>
        private static readonly Color BannerBack = new Color(UiKit.Panel.r, UiKit.Panel.g, UiKit.Panel.b, 0.95f);

        private static readonly Color PhoenixOrange = new Color(1f, 0.6f, 0.25f);

        /// <summary>Still easy to recognise. The light behind a working trinket shows the difference.</summary>
        private static readonly Color TrinketAsleep = new Color(1f, 1f, 1f, 0.8f);

        private sealed class AbilityButton
        {
            public Image Ring;
            public Image Portrait;
            public Image Shade;
            public Text Name;
            public Image AutoPortrait;
            public Text Auto;
        }

        /// <summary>Floats up from where something happened, saying what it was.</summary>
        private sealed class Callout
        {
            public Text Label;
            public Vector2 Position;
            public float ShownAt = float.NegativeInfinity;
        }

        private readonly Image[] _portraits = new Image[CombatSim.PartySize];
        private readonly Image[] _heroBars = new Image[CombatSim.PartySize];
        private readonly RectTransform[] _healthBacks = new RectTransform[CombatSim.PartySize];

        /// <summary>At the end of the health bar, lit up while the trinket works where the hero stands now.</summary>
        private readonly Image[] _trinkets = new Image[CombatSim.PartySize];
        private readonly Image[] _trinketLights = new Image[CombatSim.PartySize];
        private readonly Text[] _heroLevels = new Text[CombatSim.PartySize];
        private readonly AbilityButton[] _abilities = new AbilityButton[CombatSim.PartySize];

        /// <summary>Beside each hero's health, saying what their ability did. Above the hero it would cover the fight.</summary>
        private readonly Text[] _heroNews = new Text[CombatSim.PartySize];
        private readonly float[] _heroNewsUntil = new float[CombatSim.PartySize];
        private readonly Image[] _techniqueBars = new Image[TechniqueRows];
        private readonly Text[] _techniqueNames = new Text[TechniqueRows];

        /// <summary>Names a team technique as it starts, and then says what it did.</summary>
        private readonly Callout _techniqueCallout = new Callout();

        /// <summary>Says what the party just picked up.</summary>
        private readonly Callout _pickupCallout = new Callout();

        // A banner for a captive who calls for help, and later joins, and for shrines. The portrait shows who or what it is.
        private Image _captiveBanner;
        private PixelImage _captivePortrait;
        private Text _captiveNews;
        private float _captiveUntil;
        private readonly FrameStats _frames = new FrameStats();
        private UiKit _kit;
        private Camera _camera;
        private RectTransform _safeArea;
        private Rect _appliedSafeArea;
        private GameObject _fight;
        private Text _status;
        private Text _boosts;
        private Image _boostsBack;
        private Text _performance;
        private Text _formation;
        private Text _autoCast;
        private Text _fillRoom;
        private RectTransform _experience;
        private GameObject _bossBar;
        private Text _bossName;
        private RectTransform _bossFill;
        private Image _bossFillImage;
        private RectTransform _stickBase;
        private RectTransform _stickKnob;
        private float _nextTextUpdate;

        public event Action FormationClicked;
        public event Action AutoCastClicked;
        public event Action<int> HeroAutoCastClicked;
        public event Action FillRoomClicked;
        public event Action PauseClicked;
        public event Action<int> AbilityClicked;

        public Menus Menus { get; private set; }

        public void Build(GameArt art, Camera viewCamera)
        {
            _camera = viewCamera;
            _kit = new UiKit(art);
            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.matchWidthOrHeight = 1f;
            gameObject.AddComponent<GraphicRaycaster>();

            var events = new GameObject("Event system", typeof(EventSystem));
            events.transform.SetParent(transform.parent, false);
            events.AddComponent<InputSystemUIInputModule>().AssignDefaultActions();

            // The stick uses raw screen positions, so it sits outside the safe area.
            _stickBase = _kit.Box(transform, "Stick base", new Color(1f, 1f, 1f, 0.14f), art.Circle).rectTransform;
            _stickKnob = _kit.Box(transform, "Stick knob", new Color(1f, 1f, 1f, 0.35f), art.Circle).rectTransform;
            _stickBase.anchorMin = _stickBase.anchorMax = _stickKnob.anchorMin = _stickKnob.anchorMax = Vector2.zero;

            _safeArea = NewLayer(transform, "Safe area");
            _fight = NewLayer(_safeArea, "Fight").gameObject;
            BuildCallouts();
            BuildHeroBars();
            BuildTopBars();
            BuildButtons();
            BuildMiniMap();

            Menus = NewLayer(_safeArea, "Menus").gameObject.AddComponent<Menus>();
            Menus.Build(_kit);
        }

        /// <summary>Call when a run starts, because the party may have changed.</summary>
        public void Begin(CombatSim sim)
        {
            for (int i = 0; i < _heroBars.Length; i++)
            {
                HeroClass heroClass = sim.Heroes[i].Class;
                HeroInfo info = HeroInfo.For(heroClass);
                _portraits[i].sprite = _abilities[i].Portrait.sprite = _abilities[i].AutoPortrait.sprite = _kit.Art.Hero(heroClass, sim.Heroes[i].Race);
                _heroBars[i].color = info.Color;
                Trinket trinket = sim.Heroes[i].Trinket;
                _trinkets[i].enabled = trinket != null;
                if (trinket != null) _trinkets[i].sprite = _kit.Art.Trinkets[(int)trinket.Kind];
                _healthBacks[i].sizeDelta = _heroBars[i].rectTransform.sizeDelta = new Vector2(trinket != null ? ShortHealthBar : HealthBar, 24f);
                string signature = HeroInfo.NameOfButton(sim.Heroes[i].Stats);
                bool isLong = signature.Length > LongestLine;
                _abilities[i].Name.text = isLong ? InTwoLines(signature) : signature;
                // A long name that is a single word cannot be broken, so it is written smaller.
                _abilities[i].Name.fontSize = isLong && !signature.Contains(" ") ? 13 : 16;
                _abilities[i].Name.rectTransform.anchoredPosition = new Vector2(0f, isLong ? -27f : -21f);
                _heroNews[i].color = info.Color;
                _heroNewsUntil[i] = 0f;
            }

            _pickupCallout.ShownAt = _techniqueCallout.ShownAt = float.NegativeInfinity;
            _captiveUntil = 0f;
            _nextTextUpdate = 0f;
            if (sim.Rules.Count > 0) ShowBanner(_kit.Art.Of(sim.Rules[0]), RuleInfo.ColorOf(sim.Rules[0]), RuleInfo.Announce(sim));
        }

        /// <summary>Breaks a name at the space closest to its middle.</summary>
        private static string InTwoLines(string name)
        {
            int middle = name.Length / 2, best = -1;
            for (int i = 0; i < name.Length; i++)
                if (name[i] == ' ' && (best < 0 || Mathf.Abs(i - middle) < Mathf.Abs(best - middle))) best = i;
            return best < 0 ? name : name.Substring(0, best) + "\n" + name.Substring(best + 1);
        }

        /// <summary>Call after each simulation step, because events only last one step.</summary>
        public void ReadEvents(CombatSim sim)
        {
            foreach (SimEvent simEvent in sim.Events)
            {
                if (simEvent.Type == SimEventType.PickupTaken)
                {
                    var type = (PickupType)simEvent.Subject;
                    // Several piles of coins arrive together and must not hide what a boost does.
                    if (type == PickupType.Coins && Time.time - _pickupCallout.ShownAt < CalloutSeconds) continue;
                    _pickupCallout.Label.color = TreasureInfo.ColorOf(type);
                    Show(_pickupCallout, TreasureInfo.Describe(type, sim.Config), simEvent.Position.ToUnity() + Vector2.up);
                    continue;
                }

                if (simEvent.Type == SimEventType.CageAppeared || simEvent.Type == SimEventType.CageOpened)
                {
                    bool isFree = simEvent.Type == SimEventType.CageOpened;
                    Captive captive = sim.Cage.Captive;
                    ShowBanner(_kit.Art.Hero(captive.Class, captive.Race), HeroInfo.For(captive.Class).Color,
                        isFree ? $"{HeroInfo.Introduce(captive)} joins you!" : $"A captive {captive.Race.Name} {captive.Class} calls for help!");
                    continue;
                }

                if (simEvent.Type == SimEventType.ShrineAppeared)
                {
                    ShrineKind kind = sim.Shrines[simEvent.Subject].Kind;
                    ShowBanner(kind == ShrineKind.Altar ? _kit.Art.Altar : _kit.Art.Idol, ShrineInfo.ColorOf(kind), ShrineInfo.Announce(kind));
                    continue;
                }

                if (simEvent.Type == SimEventType.ShrineHelped)
                {
                    ShowNews(simEvent.Subject, "Praying");
                    continue;
                }

                bool starts = simEvent.Type == SimEventType.TechniqueStarted;
                if (starts || simEvent.Type == SimEventType.TechniqueEnded)
                {
                    TeamTechnique team = sim.Techniques[simEvent.Subject];
                    if (!starts && team.Total < 1f) continue;
                    // Lighter than the effect it often sits on.
                    _techniqueCallout.Label.color = Color.Lerp(TechniqueInfo.ColorOf(team.Technique.Kind), Color.white, 0.45f);
                    // Higher than the callout of a pickup, which it would otherwise cover.
                    Show(_techniqueCallout, starts ? $"{team.Technique.Name}!" : TechniqueInfo.Result(team),
                        sim.PartyPosition.ToUnity() + new Vector2(0f, 1.4f));
                    continue;
                }

                if (simEvent.Type == SimEventType.ChestHelped)
                {
                    Hero helper = sim.Heroes[simEvent.Subject];
                    ShowNews(simEvent.Subject, TreasureInfo.Describe(helper.Stats.ChestHelp));
                    continue;
                }

                if (ReadItemEvent(sim, simEvent) || ReadChestEvent(sim, simEvent) || ReadEndingEvent(sim, simEvent) || ReadSurpriseEvent(sim, simEvent) || ReadMapEvent(sim, simEvent) || ReadPuzzleEvent(sim, simEvent)) continue;

                if (simEvent.Type == SimEventType.DeathCheated)
                {
                    ShowNews(simEvent.Subject, "Not yet!");
                    continue;
                }

                if (simEvent.Type == SimEventType.PhoenixRose)
                {
                    ShowBanner(_kit.Art.Torch, PhoenixOrange, "The phoenix raises the party!");
                    continue;
                }

                bool isLevel = simEvent.Type == SimEventType.HeroLevelUp;
                if (!isLevel && simEvent.Type != SimEventType.SignatureEnded) continue;
                Hero hero = sim.Heroes[simEvent.Subject];
                if (!isLevel && hero.SignatureTotal < 1f && hero.EncoreHealed < 1f) continue;
                ShowNews(simEvent.Subject, isLevel ? $"Level {hero.Level}!" : HeroInfo.SignatureResult(hero));
            }
        }

        /// <param name="focus">The part of a picture too big for the banner that shows: 0 is its bottom, 1 its top.</param>
        private void ShowBanner(Sprite portrait, Color color, string text, float focus = 0.5f)
        {
            _captivePortrait.sprite = portrait;
            _captivePortrait.CropFocus = focus;
            _captiveNews.color = color;
            _captiveNews.text = text;
            _captiveUntil = Time.time + CaptiveSeconds;
        }

        private void ShowNews(int hero, string text)
        {
            _heroNews[hero].text = text;
            _heroNewsUntil[hero] = Time.time + CalloutSeconds;
        }

        private static void Show(Callout callout, string text, Vector2 position)
        {
            callout.Label.text = text;
            callout.Position = position;
            callout.ShownAt = Time.time;
        }

        private static string BoostText(CombatSim sim)
        {
            string text = "";
            foreach (PickupType boost in LastingBoosts)
                if (sim.BoostTime(boost) > 0f) text += $"{boost} {Mathf.CeilToInt(sim.BoostTime(boost))}s   ";
            return text.TrimEnd();
        }

        public void Refresh(CombatSim sim, PlayerInput input, bool inFight)
        {
            ApplySafeArea();
            // Menus cover the fight controls, so showing both would only be clutter.
            bool visible = inFight && !Menus.IsOpen;
            _fight.SetActive(visible);
            DrawStick(input, visible);
            _frames.Add(Time.unscaledDeltaTime);
            if (!visible) return;

            bool isSilent = sim.Rules.Contains(RunRule.Silence);
            for (int i = 0; i < _heroBars.Length; i++)
            {
                Hero hero = sim.Heroes[i];
                _heroBars[i].rectTransform.localScale = new Vector3(hero.Health / hero.Stats.MaxHealth, 1f, 1f);
                DrawAbility(_abilities[i], hero, isSilent);
                bool works = sim.TrinketWorks(i);
                _trinkets[i].color = works ? Color.white : TrinketAsleep;
                _trinketLights[i].enabled = works;
                _heroNews[i].enabled = Time.time < _heroNewsUntil[i];
            }

            DrawTechniques(sim);
            DrawCallout(_techniqueCallout);
            DrawCallout(_pickupCallout);
            _captiveBanner.gameObject.SetActive(Time.time < _captiveUntil);
            _experience.localScale = new Vector3(Mathf.Clamp01((float)sim.Experience / sim.ExperienceForNextLevel), 1f, 1f);
            DrawBossBar(sim);
            DrawMiniMap(sim);
            AskForTune(sim);

            // Building strings every frame would create garbage for no visible gain.
            if (Time.unscaledTime < _nextTextUpdate) return;
            _nextTextUpdate = Time.unscaledTime + 0.25f;
            _frames.Refresh();
            _status.text = $"{UiKit.Clock(sim.Time)}   {sim.Kills} kills   {(int)sim.Gold:N0} gold";
            _boosts.text = (SackText(sim) + KeyText(sim) + BoostText(sim)).TrimEnd();
            _boostsBack.gameObject.SetActive(_boosts.text.Length > 0);
            _boostsBack.rectTransform.sizeDelta = new Vector2(_boosts.preferredWidth + 24f, 34f);
            for (int i = 0; i < _heroLevels.Length; i++) _heroLevels[i].text = $"Level {sim.Heroes[i].Level}";
            _performance.text = $"{1000f / Mathf.Max(0.01f, _frames.AverageMilliseconds):0} fps, slow frames {_frames.SlowMilliseconds:0.0} ms\n" +
                                $"{sim.EnemyCount} enemies";
            _fillRoom.text = sim.FillRoom ? "Stress test: on" : "Stress test: off";
            _formation.text = $"Formation\n{sim.Formation}";
            _autoCast.text = isSilent ? "Silenced"
                : sim.AutoCast ? "Auto-cast: all"
                : Array.Exists(sim.Heroes, h => h.AutoCast) ? "Auto-cast: some" : "Auto-cast: off";
        }

        private static void DrawAbility(AbilityButton button, Hero hero, bool isSilent)
        {
            bool ready = hero.SignatureReady;
            Color ring = HeroInfo.For(hero.Class).Color;
            ring.a = ready ? 1f : 0.35f;
            // A pulsing white ring means this is a good moment to press it.
            if (hero.SignatureUseful) ring = Color.Lerp(ring, Color.white, 0.5f + 0.5f * Mathf.Sin(Time.time * 12f));
            button.Ring.color = ring;
            button.Ring.transform.localScale = Vector3.one * (hero.SignatureUseful ? 1.08f : 1f);
            button.Shade.fillAmount = hero.IsDown ? 1f : Mathf.Clamp01(hero.SignatureWait / hero.Stats.SignatureCooldown);
            button.Name.color = ready ? Color.white : UiKit.Muted;
            bool isAuto = hero.AutoCast && !isSilent;
            button.Auto.text = isSilent ? "Silent" : isAuto ? "Auto\non" : "Auto\noff";
            button.Auto.color = isAuto ? UiKit.Gold : UiKit.Muted;
            button.AutoPortrait.color = isAuto ? Color.white : new Color(1f, 1f, 1f, 0.45f);
        }

        /// <summary>One bar for each technique learned. It fills up until the technique is ready again.</summary>
        private void DrawTechniques(CombatSim sim)
        {
            for (int i = 0; i < _techniqueBars.Length; i++)
            {
                bool known = i < sim.Techniques.Count;
                _techniqueNames[i].transform.parent.gameObject.SetActive(known);
                if (!known) continue;
                TeamTechnique team = sim.Techniques[i];
                bool standing = !sim.Heroes[team.First].IsDown && !sim.Heroes[team.Second].IsDown;
                // Darkened, because some techniques are nearly as white as their names.
                Color color = Color.Lerp(TechniqueInfo.ColorOf(team.Technique.Kind), Color.black, 0.5f);
                color.a = !standing ? 0.15f : team.IsActive ? 0.95f : 0.5f;
                _techniqueBars[i].color = color;
                float filled = team.IsActive ? 1f : 1f - Mathf.Clamp01(team.Wait / team.Technique.Cooldown);
                _techniqueBars[i].rectTransform.localScale = new Vector3(filled, 1f, 1f);
                _techniqueNames[i].text = team.Technique.Name;
                _techniqueNames[i].color = standing ? Color.white : UiKit.Muted;
            }
        }

        private void DrawCallout(Callout callout)
        {
            float progress = (Time.time - callout.ShownAt) / CalloutSeconds;
            callout.Label.enabled = progress < 1f;
            if (progress >= 1f) return;
            Vector3 screen = _camera.WorldToScreenPoint(callout.Position + new Vector2(0f, 1.1f + progress * 0.9f));
            // The technique has its own height, so it never covers what a pickup just did.
            float top = (callout == _techniqueCallout ? TechniqueCalloutTop : CalloutTop) * transform.localScale.x;
            float y = Mathf.Min(screen.y, Screen.safeArea.yMax - top);
            callout.Label.rectTransform.position = new Vector3(screen.x, y, 0f);
        }

        private void DrawStick(PlayerInput input, bool allowed)
        {
            bool visible = allowed && input.StickVisible;
            _stickBase.gameObject.SetActive(visible);
            _stickKnob.gameObject.SetActive(visible);
            if (!visible) return;

            float scale = 1f / transform.localScale.x;
            _stickBase.anchoredPosition = input.StickCentre * scale;
            _stickBase.sizeDelta = Vector2.one * (PlayerInput.StickRadius * 2f * scale);
            _stickKnob.anchoredPosition = input.StickKnob * scale;
            _stickKnob.sizeDelta = _stickBase.sizeDelta * 0.45f;
        }

        /// <summary>Keeps controls away from notches and rounded corners.</summary>
        private void ApplySafeArea()
        {
            Rect area = Screen.safeArea;
            if (area == _appliedSafeArea || Screen.width == 0 || Screen.height == 0) return;
            _appliedSafeArea = area;
            _safeArea.anchorMin = new Vector2(area.xMin / Screen.width, area.yMin / Screen.height);
            _safeArea.anchorMax = new Vector2(area.xMax / Screen.width, area.yMax / Screen.height);
        }

        private void BuildCallouts()
        {
            _pickupCallout.Label = NewCalloutLabel();
            _techniqueCallout.Label = NewCalloutLabel();
            _techniqueCallout.Label.fontSize = 30;
        }

        private Text NewCalloutLabel()
        {
            Text label = _kit.Label(_fight.transform, 24, TextAnchor.MiddleCenter);
            UiKit.Place(label.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(320f, 32f));
            Outline outline = label.gameObject.AddComponent<Outline>();
            outline.effectColor = Color.black;
            // Thick, because effects of the same color can be right behind the words.
            outline.effectDistance = new Vector2(2f, -2f);
            label.enabled = false;
            return label;
        }

        private void BuildHeroBars()
        {
            var middleLeft = new Vector2(0f, 0.5f);
            for (int i = 0; i < _heroBars.Length; i++)
            {
                Image row = _kit.Box(_fight.transform, "Hero row", UiKit.Panel);
                UiKit.Place(row.rectTransform, new Vector2(0f, 1f), new Vector2(16f, -24f - i * 46f), new Vector2(220f, 42f));
                _portraits[i] = _kit.Portrait(row.transform, "Portrait");
                UiKit.Place(_portraits[i].rectTransform, middleLeft, new Vector2(4f, 0f), new Vector2(36f, 36f));

                Image back = _kit.Box(row.transform, "Health back", new Color(0f, 0f, 0f, 0.6f));
                UiKit.Place(back.rectTransform, middleLeft, new Vector2(48f, 0f), new Vector2(HealthBar, 24f));
                _healthBacks[i] = back.rectTransform;
                _trinketLights[i] = _kit.Box(row.transform, "Trinket light", new Color(1f, 0.85f, 0.4f, 0.4f));
                UiKit.Place(_trinketLights[i].rectTransform, new Vector2(1f, 0.5f), new Vector2(-3f, 0f), new Vector2(38f, 38f));
                _trinkets[i] = _kit.Portrait(row.transform, "Trinket");
                UiKit.Place(_trinkets[i].rectTransform, new Vector2(1f, 0.5f), new Vector2(-4f, 0f), new Vector2(36f, 36f));
                _heroBars[i] = _kit.Box(back.transform, "Health", Color.white);
                UiKit.Place(_heroBars[i].rectTransform, middleLeft, Vector2.zero, new Vector2(HealthBar, 24f));
                _heroLevels[i] = _kit.Label(back.transform, 18, TextAnchor.MiddleCenter);
                _heroLevels[i].gameObject.AddComponent<Outline>().effectColor = Color.black;
                UiKit.Fill(_heroLevels[i].rectTransform);

                _heroNews[i] = _kit.Label(row.transform, 22, TextAnchor.MiddleLeft);
                _heroNews[i].gameObject.AddComponent<Outline>().effectColor = Color.black;
                UiKit.Place(_heroNews[i].rectTransform, middleLeft, new Vector2(230f, 0f), new Vector2(180f, 32f));
                _covers.Add(row);
                _covers.Add(_heroNews[i]);
            }

            for (int i = 0; i < TechniqueRows; i++)
            {
                Image row = _kit.Box(_fight.transform, "Technique row", UiKit.Panel);
                UiKit.Place(row.rectTransform, new Vector2(0f, 1f), new Vector2(16f, -214f - i * 36f), new Vector2(220f, 32f));
                _covers.Add(row);
                _techniqueBars[i] = _kit.Box(row.transform, "Ready", Color.white);
                UiKit.Place(_techniqueBars[i].rectTransform, middleLeft, new Vector2(4f, 0f), new Vector2(212f, 24f));
                _techniqueNames[i] = _kit.Label(row.transform, 19, TextAnchor.MiddleCenter);
                _techniqueNames[i].gameObject.AddComponent<Outline>().effectColor = Color.black;
                UiKit.Fill(_techniqueNames[i].rectTransform);
            }
        }

        private void BuildTopBars()
        {
            var top = new Vector2(0.5f, 1f);

            // The experience bar runs along the whole top edge.
            Image experienceBack = _kit.Box(_fight.transform, "Experience back", new Color(0f, 0f, 0f, 0.6f));
            experienceBack.rectTransform.anchorMin = new Vector2(0f, 1f);
            experienceBack.rectTransform.anchorMax = experienceBack.rectTransform.pivot = Vector2.one;
            experienceBack.rectTransform.offsetMin = new Vector2(0f, -12f);
            experienceBack.rectTransform.offsetMax = Vector2.zero;
            _experience = _kit.Box(experienceBack.transform, "Experience", new Color(0.35f, 0.85f, 1f)).rectTransform;
            UiKit.Fill(_experience);
            _experience.pivot = new Vector2(0f, 0.5f);

            Image statusBack = _kit.Box(_fight.transform, "Status back", UiKit.Panel);
            UiKit.Place(statusBack.rectTransform, top, new Vector2(0f, -18f), new Vector2(520f, 46f));
            _covers.Add(statusBack);
            _status = _kit.Label(_fight.transform, 32, TextAnchor.UpperCenter);
            _status.gameObject.AddComponent<Outline>().effectColor = Color.black;
            UiKit.Place(_status.rectTransform, top, new Vector2(0f, -22f), new Vector2(500f, 44f));

            Image bossBack = _kit.Box(_fight.transform, "Boss bar", UiKit.Panel);
            UiKit.Place(bossBack.rectTransform, top, new Vector2(0f, -68f), new Vector2(BossBarWidth + 12f, 54f));
            _bossBar = bossBack.gameObject;
            _covers.Add(bossBack);
            _bossName = _kit.Label(bossBack.transform, 22, TextAnchor.UpperCenter);
            UiKit.Place(_bossName.rectTransform, top, new Vector2(0f, -2f), new Vector2(BossBarWidth, 28f));
            _bossFillImage = _kit.Box(bossBack.transform, "Boss health", BossRed);
            _bossFill = _bossFillImage.rectTransform;
            UiKit.Place(_bossFill, Vector2.zero, new Vector2(6f, 6f), new Vector2(BossBarWidth, 16f));

            // Just below the boss bar.
            _boostsBack = _kit.Box(_fight.transform, "Boosts back", UiKit.Panel);
            UiKit.Place(_boostsBack.rectTransform, top, new Vector2(0f, -124f), new Vector2(500f, 34f));
            _boostsBack.gameObject.SetActive(false);
            _covers.Add(_boostsBack);
            _boosts = _kit.Label(_fight.transform, 24, TextAnchor.UpperCenter);
            _boosts.color = UiKit.Gold;
            _boosts.gameObject.AddComponent<Outline>().effectColor = Color.black;
            UiKit.Place(_boosts.rectTransform, top, new Vector2(0f, -126f), new Vector2(500f, 34f));

            // High enough for a shrine, and wide enough for the longest dungeon and boss.
            _captiveBanner = _kit.Box(_fight.transform, "Captive banner", BannerBack);
            UiKit.Place(_captiveBanner.rectTransform, top, new Vector2(0f, -164f), new Vector2(580f, 52f));
            _covers.Add(_captiveBanner);
            _captivePortrait = _kit.Portrait(_captiveBanner.transform, "Portrait");
            UiKit.Place(_captivePortrait.rectTransform, new Vector2(0f, 0.5f), new Vector2(4f, 0f), Vector2.one * 48f);
            _captiveNews = _kit.Label(_captiveBanner.transform, 22, TextAnchor.MiddleCenter);
            _captiveNews.gameObject.AddComponent<Outline>().effectColor = Color.black;
            UiKit.Place(_captiveNews.rectTransform, new Vector2(1f, 0.5f), new Vector2(-6f, 0f), new Vector2(516f, 34f));

            _performance = _kit.Label(_fight.transform, 18, TextAnchor.UpperRight);
            _performance.gameObject.AddComponent<Outline>().effectColor = Color.black;
            UiKit.Place(_performance.rectTransform, Vector2.one, new Vector2(-20f, -144f), new Vector2(260f, 44f));
            _covers.Add(_performance);
            CoverButton(_kit.FightButton(_fight.transform, Vector2.one, new Vector2(-20f, -24f), new Vector2(120f, 60f), 24,
                () => PauseClicked?.Invoke())).text = "Pause";
            _fillRoom = CoverButton(_kit.FightButton(_fight.transform, Vector2.one, new Vector2(-20f, -92f), new Vector2(180f, 46f), 18,
                () => FillRoomClicked?.Invoke()));
        }

        private void BuildButtons()
        {
            var bottomRight = new Vector2(1f, 0f);
            var middle = new Vector2(0.5f, 0.5f);
            float edge = 20f + AbilitySpread;
            Sprite circle = _kit.Art.Fit(_kit.Art.Circle, AbilitySize / SpriteSheet.PixelsPerUnit);
            for (int i = 0; i < _abilities.Length; i++)
            {
                int index = i;
                Image ring = _kit.Box(_fight.transform, "Ability", Color.white, circle);
                ring.raycastTarget = true;
                _covers.Add(ring);
                ring.gameObject.AddComponent<PressButton>().Pressed += () => AbilityClicked?.Invoke(index);
                UiKit.Place(ring.rectTransform, bottomRight, new Vector2(-edge, edge) + AbilityOffsets[i] * AbilitySpread,
                    Vector2.one * AbilitySize);

                Image face = _kit.Box(ring.transform, "Face", new Color(0.14f, 0.12f, 0.2f), circle);
                UiKit.Place(face.rectTransform, middle, Vector2.zero, Vector2.one * (AbilitySize - 10f));
                Image portrait = _kit.Portrait(ring.transform, "Portrait");
                UiKit.Place(portrait.rectTransform, middle, new Vector2(0f, 16f), Vector2.one * 56f);
                Image shade = _kit.Box(ring.transform, "Cooldown", new Color(0f, 0f, 0f, 0.65f), circle);
                UiKit.Place(shade.rectTransform, middle, Vector2.zero, Vector2.one * (AbilitySize - 10f));
                shade.type = Image.Type.Filled;
                shade.fillMethod = Image.FillMethod.Radial360;
                shade.fillOrigin = (int)Image.Origin360.Top;
                shade.fillClockwise = false;
                Text label = _kit.Label(ring.transform, 16, TextAnchor.MiddleCenter);
                label.lineSpacing = 0.85f;
                UiKit.Place(label.rectTransform, middle, new Vector2(0f, -21f), new Vector2(AbilitySize, 24f));

                var autoSize = new Vector2(88f, 52f);
                Vector2 centre = new Vector2(-edge - AbilitySize * 0.5f, edge + AbilitySize * 0.5f) + AutoOffsets[i];
                Text auto = CoverButton(_kit.FightButton(_fight.transform, bottomRight, centre + new Vector2(autoSize.x, -autoSize.y) * 0.5f,
                    autoSize, 18, () => HeroAutoCastClicked?.Invoke(index)));
                auto.rectTransform.offsetMin = new Vector2(36f, 0f);
                Image autoPortrait = _kit.Portrait(auto.transform.parent, "Portrait");
                UiKit.Place(autoPortrait.rectTransform, new Vector2(0f, 0.5f), new Vector2(1f, 0f), Vector2.one * 36f);

                _abilities[i] = new AbilityButton
                {
                    Ring = ring, Portrait = portrait, Shade = shade, Name = label, AutoPortrait = autoPortrait, Auto = auto
                };
            }

            _formation = CoverButton(_kit.FightButton(_fight.transform, bottomRight, new Vector2(-360f, 20f), new Vector2(170f, 84f), 24,
                () => FormationClicked?.Invoke()));
            _autoCast = CoverButton(_kit.FightButton(_fight.transform, bottomRight, new Vector2(-20f, 356f), new Vector2(170f, 56f), 20,
                () => AutoCastClicked?.Invoke()));
        }

        private static RectTransform NewLayer(Transform parent, string label)
        {
            var layer = new GameObject(label, typeof(RectTransform)).GetComponent<RectTransform>();
            layer.SetParent(parent, false);
            UiKit.Fill(layer);
            return layer;
        }
    }
}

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
        private const float HealthBar = 168f;

        /// <summary>Leaves room for a trinket.</summary>
        private const float ShortHealthBar = 124f;

        /// <summary>Letters that fit side by side in a round ability button.</summary>
        private const int LongestLine = 10;

        /// <summary>How far below the top edge callouts stay, to keep clear of the timer, boss bar, boosts and captive banner.</summary>
        private const float TechniqueCalloutTop = 230f;
        private const float CalloutTop = 266f;

        /// <summary>Where the banner is when the boss bar and the boosts are both above it.</summary>
        private const float BannerTop = 163f;

        // Placed like the face buttons of a gamepad, in the order PlayerInput reads them.
        private static readonly Vector2[] AbilityOffsets = { Vector2.down, Vector2.right, Vector2.left, Vector2.up };

        private static readonly PickupType[] LastingBoosts = { PickupType.Might, PickupType.Haste, PickupType.Shield };

        // The free corners around the ability buttons, measured from the middle of all four.
        private static readonly Vector2[] AutoOffsets =
            { new Vector2(112f, -104f), new Vector2(112f, 104f), new Vector2(-112f, -104f), new Vector2(-112f, 104f) };

        /// <summary>Lets a little of the fight through what is always there.</summary>
        private static readonly Color PlateBack = new Color(1f, 1f, 1f, 0.85f);

        private static readonly Color PhoenixOrange = new Color(1f, 0.6f, 0.25f);

        /// <summary>Still easy to recognise. The golden frame of a working trinket shows the difference.</summary>
        private static readonly Color TrinketAsleep = new Color(1f, 1f, 1f, 0.8f);
        private static readonly Color SlotAsleep = new Color(0.45f, 0.45f, 0.6f);
        private static readonly Color Fallen = new Color(0.35f, 0.35f, 0.45f);

        private sealed class AbilityButton
        {
            public Image Ring;
            public Image Portrait;
            /// <summary>Lies over the face like the hand of a clock, until the ability is ready again.</summary>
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
        private readonly PixelFrame[] _heroBars = new PixelFrame[CombatSim.PartySize];
        private readonly RectTransform[] _healthBacks = new RectTransform[CombatSim.PartySize];

        /// <summary>At the end of the health bar, in gold while the trinket works where the hero stands now.</summary>
        private readonly Image[] _trinkets = new Image[CombatSim.PartySize];
        private readonly Image[] _trinketSlots = new Image[CombatSim.PartySize];
        private readonly Text[] _heroLevels = new Text[CombatSim.PartySize];
        private readonly AbilityButton[] _abilities = new AbilityButton[CombatSim.PartySize];

        /// <summary>Beside each hero's health, saying what their ability did. Above the hero it would cover the fight.</summary>
        private readonly Text[] _heroNews = new Text[CombatSim.PartySize];
        private readonly float[] _heroNewsUntil = new float[CombatSim.PartySize];
        private readonly PixelFrame[] _techniqueBars = new PixelFrame[TechniqueRows];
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
        private Text _clock;
        private Text _kills;
        private Text _gold;
        private Text _boosts;
        private Image _boostsBack;
        private Text _performance;
        private Text _formation;
        private Image _formationIcon;
        private Text _autoCast;
        private PixelFrame _experience;
        private GameObject _bossBar;
        private Text _bossName;
        private PixelFrame _bossFill;
        private RectTransform _stickBase;
        private RectTransform _stickKnob;
        private float _nextTextUpdate;

        public event Action FormationClicked;
        public event Action AutoCastClicked;
        public event Action<int> HeroAutoCastClicked;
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
            // At least 1280 by 720 units on every screen, so nothing is cut off on a squarer one like a Steam Deck.
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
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
                _trinketSlots[i].enabled = trinket != null;
                _healthBacks[i].sizeDelta = new Vector2(trinket != null ? ShortHealthBar : HealthBar, 28f);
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

                if (ReadItemEvent(sim, simEvent) || ReadChestEvent(sim, simEvent) || ReadEndingEvent(sim, simEvent) || ReadHaulEvent(sim, simEvent) || ReadSurpriseEvent(sim, simEvent) || ReadMapEvent(sim, simEvent) || ReadPuzzleEvent(sim, simEvent)) continue;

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
                _heroBars[i].Filled = hero.Health / hero.Stats.MaxHealth;
                _portraits[i].color = hero.IsDown ? Fallen : Color.white;
                DrawAbility(_abilities[i], hero, isSilent);
                bool works = sim.TrinketWorks(i);
                _trinkets[i].color = works ? Color.white : TrinketAsleep;
                _trinketSlots[i].color = works ? UiKit.Gold : SlotAsleep;
                _heroNews[i].enabled = Time.time < _heroNewsUntil[i];
            }

            DrawScoot(sim);
            DrawTechniques(sim);
            DrawCallout(_techniqueCallout);
            DrawCallout(_pickupCallout);
            DrawBanner();
            _experience.Filled = (float)sim.Experience / sim.ExperienceForNextLevel;
            DrawBossBar(sim);
            DrawMiniMap(sim);
            AskForTune(sim);

            // Building strings every frame would create garbage for no visible gain.
            if (Time.unscaledTime < _nextTextUpdate) return;
            _nextTextUpdate = Time.unscaledTime + 0.25f;
            _frames.Refresh();
            _clock.text = UiKit.Clock(sim.Time);
            _kills.text = $"{sim.Kills:N0}";
            _gold.text = $"{(int)sim.Gold:N0}";
            DrawCrowd(sim);
            _boosts.text = (SackText(sim) + KeyText(sim) + BoostText(sim)).TrimEnd();
            _boostsBack.gameObject.SetActive(_boosts.text.Length > 0);
            _boostsBack.rectTransform.sizeDelta = new Vector2(_boosts.preferredWidth + 24f, 34f);
            for (int i = 0; i < _heroLevels.Length; i++) _heroLevels[i].text = $"Level {sim.Heroes[i].Level}";
            _performance.text = $"{1000f / Mathf.Max(0.01f, _frames.AverageMilliseconds):0} fps, slow frames {_frames.SlowMilliseconds:0.0} ms\n" +
                                $"{sim.EnemyCount} enemies";
            _formation.text = $"Formation\n{sim.Formation}";
            _formationIcon.sprite = _kit.Ui.Icon(sim.Formation.ToString());
            _autoCast.text = isSilent ? "Silenced"
                : sim.AutoCast ? "Auto: all"
                : Array.Exists(sim.Heroes, h => h.AutoCast) ? "Auto: some" : "Auto: off";
        }

        private void DrawAbility(AbilityButton button, Hero hero, bool isSilent)
        {
            bool ready = hero.SignatureReady;
            Color ring = HeroInfo.For(hero.Class).Color;
            if (!ready) ring = Color.Lerp(ring, UiKit.Ink, 0.6f);
            // A pulsing white ring means this is a good moment to press it.
            float pulse = hero.SignatureUseful ? Mathf.Sin(Time.time * 12f) : -1f;
            ring = Color.Lerp(ring, Color.white, 0.5f + 0.5f * pulse);
            button.Ring.color = ring;
            // The hero hops along. Growing would make the pixels of the ring uneven.
            button.Portrait.rectTransform.anchoredPosition = new Vector2(0f, pulse > 0f ? 20f : 16f);
            SizeShade(button.Shade);
            button.Shade.fillAmount = hero.IsDown ? 1f : Mathf.Clamp01(hero.SignatureWait / hero.Stats.SignatureCooldown);
            button.Name.color = ready ? Color.white : UiKit.Muted;
            bool isAuto = hero.AutoCast && !isSilent;
            button.Auto.text = isSilent ? "Silent" : isAuto ? "Auto\non" : "Auto\noff";
            button.Auto.fontSize = isSilent ? 15 : 18;
            button.Auto.color = isAuto ? UiKit.Gold : UiKit.Muted;
            button.AutoPortrait.color = isAuto ? Color.white : new Color(1f, 1f, 1f, 0.45f);
        }

        /// <summary>Makes it as large as the face, which is drawn in whole pixels.</summary>
        private void SizeShade(Image shade)
        {
            float scale = transform.localScale.x;
            shade.rectTransform.sizeDelta = shade.sprite.rect.size * (PixelFrame.ZoomAt(scale) / scale);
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
                Color color = Color.Lerp(TechniqueInfo.ColorOf(team.Technique.Kind), Color.black, 0.45f);
                color.a = !standing ? 0.2f : team.IsActive ? 1f : 0.7f;
                _techniqueBars[i].color = color;
                float filled = team.IsActive ? 1f : 1f - Mathf.Clamp01(team.Wait / team.Technique.Cooldown);
                _techniqueBars[i].Filled = filled;
                _techniqueNames[i].text = team.Technique.Name;
                _techniqueNames[i].color = standing ? Color.white : UiKit.Muted;
            }
        }

        /// <summary>As high as the bars above allow, because it covers whatever the party walks towards.</summary>
        private void DrawBanner()
        {
            bool isShown = Time.time < _captiveUntil;
            _captiveBanner.gameObject.SetActive(isShown);
            if (!isShown) return;
            float top = _boostsBack.gameObject.activeSelf ? BannerTop : _bossBar.activeSelf ? BannerTop - 37f : BannerTop - 96f;
            _captiveBanner.rectTransform.anchoredPosition = new Vector2(0f, -top);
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
                Image row = _kit.Frame(_fight.transform, "Hero row", _kit.Ui.Plate, PlateBack);
                UiKit.Place(row.rectTransform, new Vector2(0f, 1f), new Vector2(16f, -22f - i * 47f), new Vector2(224f, 45f));
                _portraits[i] = _kit.Face(row.transform, "Portrait");
                UiKit.Place(_portraits[i].rectTransform, middleLeft, new Vector2(4f, 0f), new Vector2(38f, 37f));

                _heroBars[i] = _kit.Bar(row.transform, "Health", Color.white);
                _healthBacks[i] = (RectTransform)_heroBars[i].transform.parent;
                UiKit.Place(_healthBacks[i], middleLeft, new Vector2(48f, 0f), new Vector2(HealthBar, 28f));
                _trinketSlots[i] = _kit.Frame(row.transform, "Trinket slot", _kit.Ui.Slot);
                UiKit.Place(_trinketSlots[i].rectTransform, new Vector2(1f, 0.5f), new Vector2(-4f, 0f), new Vector2(40f, 37f));
                _trinkets[i] = _kit.Portrait(row.transform, "Trinket");
                UiKit.Place(_trinkets[i].rectTransform, new Vector2(1f, 0.5f), new Vector2(-8f, 0f), new Vector2(32f, 32f));
                _heroLevels[i] = _kit.Label(_healthBacks[i], 18, TextAnchor.MiddleCenter);
                _heroLevels[i].gameObject.AddComponent<Outline>().effectColor = Color.black;
                UiKit.Fill(_heroLevels[i].rectTransform);

                _heroNews[i] = _kit.Label(row.transform, 22, TextAnchor.MiddleLeft);
                _heroNews[i].gameObject.AddComponent<Outline>().effectColor = Color.black;
                UiKit.Place(_heroNews[i].rectTransform, middleLeft, new Vector2(234f, 0f), new Vector2(180f, 32f));
                _covers.Add(row);
                _covers.Add(_heroNews[i]);
            }

            for (int i = 0; i < TechniqueRows; i++)
            {
                _techniqueBars[i] = _kit.Bar(_fight.transform, "Technique", Color.white);
                var row = (RectTransform)_techniqueBars[i].transform.parent;
                UiKit.Place(row, new Vector2(0f, 1f), new Vector2(16f, -216f - i * 34f), new Vector2(224f, 30f));
                _covers.Add(row.GetComponent<Image>());
                _techniqueNames[i] = _kit.Label(row, 19, TextAnchor.MiddleCenter);
                _techniqueNames[i].gameObject.AddComponent<Outline>().effectColor = Color.black;
                UiKit.Fill(_techniqueNames[i].rectTransform);
            }
        }

        private void BuildTopBars()
        {
            var top = new Vector2(0.5f, 1f);

            // The experience bar runs along the whole top edge.
            _experience = _kit.Bar(_fight.transform, "Experience", new Color(0.35f, 0.85f, 1f));
            var experienceBack = (RectTransform)_experience.transform.parent;
            experienceBack.anchorMin = new Vector2(0f, 1f);
            experienceBack.anchorMax = experienceBack.pivot = Vector2.one;
            experienceBack.offsetMin = new Vector2(0f, -14f);
            experienceBack.offsetMax = Vector2.zero;

            Image status = _kit.Frame(_fight.transform, "Status", _kit.Ui.Plate, PlateBack);
            UiKit.Place(status.rectTransform, top, new Vector2(0f, -20f), new Vector2(432f, 44f));
            _covers.Add(status);
            _clock = AddNumber(status.transform, "Clock", 12f);
            _kills = AddNumber(status.transform, "Skull", 142f);
            _gold = AddNumber(status.transform, "Coin", 274f);
            _gold.color = UiKit.Gold;
            BuildCrowd();

            Image bossBack = _kit.Frame(_fight.transform, "Boss bar", _kit.Ui.Plate, PlateBack);
            UiKit.Place(bossBack.rectTransform, top, new Vector2(0f, -67f), new Vector2(BossBarWidth + 16f, 56f));
            _bossBar = bossBack.gameObject;
            _covers.Add(bossBack);
            _bossName = _kit.Label(bossBack.transform, 22, TextAnchor.UpperCenter);
            UiKit.Place(_bossName.rectTransform, top, new Vector2(0f, -3f), new Vector2(BossBarWidth, 28f));
            _bossFill = _kit.Bar(bossBack.transform, "Boss health", BossRed);
            UiKit.Place((RectTransform)_bossFill.transform.parent, new Vector2(0.5f, 0f), new Vector2(0f, 7f), new Vector2(BossBarWidth, 20f));

            // Just below the boss bar.
            _boostsBack = _kit.Frame(_fight.transform, "Boosts back", _kit.Ui.Plate, PlateBack);
            UiKit.Place(_boostsBack.rectTransform, top, new Vector2(0f, -126f), new Vector2(500f, 34f));
            _boostsBack.gameObject.SetActive(false);
            _covers.Add(_boostsBack);
            _boosts = _kit.Label(_fight.transform, 24, TextAnchor.UpperCenter);
            _boosts.color = UiKit.Gold;
            _boosts.gameObject.AddComponent<Outline>().effectColor = Color.black;
            UiKit.Place(_boosts.rectTransform, top, new Vector2(0f, -129f), new Vector2(500f, 34f));

            // High enough for a shrine, and wide enough for the longest dungeon and boss.
            _captiveBanner = _kit.Frame(_fight.transform, "Captive banner", _kit.Ui.Panel);
            UiKit.Place(_captiveBanner.rectTransform, top, new Vector2(0f, -BannerTop), new Vector2(604f, 56f));
            _covers.Add(_captiveBanner);
            _captivePortrait = _kit.Portrait(_captiveBanner.transform, "Portrait");
            UiKit.Place(_captivePortrait.rectTransform, new Vector2(0f, 0.5f), new Vector2(14f, 0f), Vector2.one * 48f);
            _captiveNews = _kit.Label(_captiveBanner.transform, 22, TextAnchor.MiddleCenter);
            _captiveNews.gameObject.AddComponent<Outline>().effectColor = Color.black;
            UiKit.Place(_captiveNews.rectTransform, new Vector2(1f, 0.5f), new Vector2(-16f, 0f), new Vector2(516f, 34f));

            _performance = _kit.Label(_fight.transform, 18, TextAnchor.UpperRight);
            _performance.gameObject.AddComponent<Outline>().effectColor = Color.black;
            UiKit.Place(_performance.rectTransform, Vector2.one, new Vector2(-20f, -92f), new Vector2(260f, 44f));
            _covers.Add(_performance);
            Text pause = CoverButton(_kit.FightButton(_fight.transform, Vector2.one, new Vector2(-20f, -24f), new Vector2(76f, 60f), 24,
                () => PauseClicked?.Invoke()));
            _kit.Icon(pause.transform.parent, "Pause", Vector2.one * 0.5f, new Vector2(0f, 1f));
        }

        /// <summary>An icon and the number that belongs to it.</summary>
        private Text AddNumber(Transform plate, string icon, float x)
        {
            var middleLeft = new Vector2(0f, 0.5f);
            _kit.Icon(plate, icon, middleLeft, new Vector2(x, 0f));
            Text number = UiKit.Lift(_kit.Label(plate, 28, TextAnchor.MiddleLeft));
            UiKit.Place(number.rectTransform, middleLeft, new Vector2(x + 40f, 1f), new Vector2(112f, 36f));
            return number;
        }

        private void BuildButtons()
        {
            var bottomRight = new Vector2(1f, 0f);
            var middle = new Vector2(0.5f, 0.5f);
            float edge = 20f + AbilitySpread;
            for (int i = 0; i < _abilities.Length; i++)
            {
                int index = i;
                PixelImage face = RoundButton("Ability", new Vector2(-edge, edge) + AbilityOffsets[i] * AbilitySpread,
                    () => AbilityClicked?.Invoke(index), out Image shade, out Image ring, out Text label);
                Image portrait = _kit.Portrait(face.transform, "Portrait");
                UiKit.Place(portrait.rectTransform, middle, new Vector2(0f, 16f), Vector2.one * 56f);
                // Under the shade.
                portrait.transform.SetSiblingIndex(0);

                var autoSize = new Vector2(88f, 52f);
                Vector2 centre = new Vector2(-edge - AbilitySize * 0.5f, edge + AbilitySize * 0.5f) + AutoOffsets[i];
                Text auto = CoverButton(_kit.FightButton(_fight.transform, bottomRight, centre + new Vector2(autoSize.x, -autoSize.y) * 0.5f,
                    autoSize, 18, () => HeroAutoCastClicked?.Invoke(index)));
                auto.rectTransform.offsetMin = new Vector2(42f, 4f);
                Image autoPortrait = _kit.Face(auto.transform.parent, "Portrait");
                UiKit.Place(autoPortrait.rectTransform, new Vector2(0f, 0.5f), new Vector2(6f, 1f), Vector2.one * 36f);

                _abilities[i] = new AbilityButton
                {
                    Ring = ring, Portrait = portrait, Shade = shade, Name = label, AutoPortrait = autoPortrait, Auto = auto
                };
            }

            BuildScoot();
            _formation = CoverButton(_kit.FightButton(_fight.transform, bottomRight, new Vector2(-350f, 20f), new Vector2(184f, 84f), 24,
                () => FormationClicked?.Invoke()));
            _formationIcon = AddFightIcon(_formation, "Diamond");
            _autoCast = CoverButton(_kit.FightButton(_fight.transform, bottomRight, new Vector2(-20f, 356f), new Vector2(170f, 56f), 20,
                () => AutoCastClicked?.Invoke()));
            AddFightIcon(_autoCast, "Gear");
        }

        /// <summary>A round button that works the moment it is touched. Its picture belongs behind the shade.</summary>
        private PixelImage RoundButton(string label, Vector2 place, Action press, out Image shade, out Image ring, out Text name)
        {
            var middle = new Vector2(0.5f, 0.5f);
            PixelImage face = _kit.Portrait(_fight.transform, label);
            face.sprite = _kit.Ui.Face;
            face.IsCloseUp = true;
            face.raycastTarget = true;
            _covers.Add(face);
            face.gameObject.AddComponent<PressButton>().Pressed += press;
            UiKit.Place(face.rectTransform, new Vector2(1f, 0f), place, Vector2.one * AbilitySize);

            shade = _kit.Box(face.transform, "Cooldown", new Color(0f, 0f, 0f, 0.65f), _kit.Ui.Face);
            UiKit.Place(shade.rectTransform, middle, Vector2.zero, Vector2.one * 96f);
            shade.type = Image.Type.Filled;
            shade.fillMethod = Image.FillMethod.Radial360;
            shade.fillOrigin = (int)Image.Origin360.Top;
            shade.fillClockwise = false;
            PixelImage edge = _kit.Portrait(face.transform, "Ring");
            edge.sprite = _kit.Ui.Ring;
            edge.IsCloseUp = true;
            UiKit.Place(edge.rectTransform, middle, Vector2.zero, Vector2.one * AbilitySize);
            ring = edge;
            name = UiKit.Lift(_kit.Label(face.transform, 16, TextAnchor.MiddleCenter));
            name.lineSpacing = 0.85f;
            UiKit.Place(name.rectTransform, middle, new Vector2(0f, -21f), new Vector2(AbilitySize, 24f));
            return face;
        }

        private Image AddFightIcon(Text label, string icon)
        {
            label.rectTransform.offsetMin = new Vector2(46f, 2f);
            label.rectTransform.offsetMax = new Vector2(-6f, 0f);
            return _kit.Icon(label.transform.parent, icon, new Vector2(0f, 0.5f), new Vector2(14f, 1f));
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

using System;
using DungeonCrawlers.Sim;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace DungeonCrawlers.Game
{
    /// <summary>Health, wave, buttons, the touch stick and the end screen. Built in code, like the rest of the prototype.</summary>
    public sealed class Hud : MonoBehaviour
    {
        private static readonly Color Panel = new Color(0.08f, 0.07f, 0.12f, 0.75f);

        private readonly Image[] _heroBars = new Image[4];
        private readonly FrameStats _frames = new FrameStats();
        private PlaceholderArt _art;
        private Font _font;
        private RectTransform _safeArea;
        private Rect _appliedSafeArea;
        private Text _status;
        private Text _performance;
        private Text _formation;
        private Text _fillRoom;
        private Text _result;
        private GameObject _endScreen;
        private RectTransform _stickBase;
        private RectTransform _stickKnob;
        private float _nextTextUpdate;

        public event Action FormationClicked;
        public event Action FillRoomClicked;
        public event Action RestartClicked;

        public void Build(PlaceholderArt art)
        {
            _art = art;
            _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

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
            _stickBase = Box(transform, "Stick base", new Color(1f, 1f, 1f, 0.14f), _art.Circle).rectTransform;
            _stickKnob = Box(transform, "Stick knob", new Color(1f, 1f, 1f, 0.35f), _art.Circle).rectTransform;
            _stickBase.anchorMin = _stickBase.anchorMax = _stickKnob.anchorMin = _stickKnob.anchorMax = Vector2.zero;

            _safeArea = new GameObject("Safe area", typeof(RectTransform)).GetComponent<RectTransform>();
            _safeArea.SetParent(transform, false);
            _safeArea.offsetMin = _safeArea.offsetMax = Vector2.zero;

            BuildHeroBars();
            _status = Label(_safeArea, 34, TextAnchor.UpperCenter);
            Place(_status.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -16f), new Vector2(500f, 48f));
            _performance = Label(_safeArea, 20, TextAnchor.UpperRight);
            Place(_performance.rectTransform, Vector2.one, new Vector2(-20f, -84f), new Vector2(420f, 60f));

            _formation = AddButton(_safeArea, new Vector2(1f, 0f), new Vector2(-24f, 24f), new Vector2(250f, 100f), 28,
                () => FormationClicked?.Invoke());
            _fillRoom = AddButton(_safeArea, Vector2.one, new Vector2(-20f, -16f), new Vector2(190f, 60f), 20,
                () => FillRoomClicked?.Invoke());

            BuildEndScreen();
        }

        public void Refresh(CombatSim sim, PlayerInput input)
        {
            ApplySafeArea();
            DrawStick(input);
            for (int i = 0; i < _heroBars.Length; i++)
            {
                Hero hero = sim.Heroes[i];
                _heroBars[i].rectTransform.localScale = new Vector3(hero.Health / hero.Stats.MaxHealth, 1f, 1f);
            }

            _frames.Add(Time.unscaledDeltaTime);
            if (_endScreen.activeSelf != sim.IsOver) ShowEndScreen(sim);

            // Building strings every frame would create garbage for no visible gain.
            if (Time.unscaledTime < _nextTextUpdate) return;
            _nextTextUpdate = Time.unscaledTime + 0.25f;
            _frames.Refresh();
            _status.text = $"{Clock(sim.Time)}   Wave {sim.Wave}   {sim.Kills} kills";
            _performance.text = $"{1000f / Mathf.Max(0.01f, _frames.AverageMilliseconds):0} fps, slow frames {_frames.SlowMilliseconds:0.0} ms\n" +
                                $"{sim.EnemyCount} enemies";
            _fillRoom.text = sim.FillRoom ? "Stress test: on" : "Stress test: off";
            _formation.text = $"Formation\n{sim.Formation}";
        }

        private void ShowEndScreen(CombatSim sim)
        {
            _endScreen.SetActive(sim.IsOver);
            if (sim.IsOver)
                _result.text = $"The party has fallen\n\n{Clock(sim.Time)} survived, wave {sim.Wave}, {sim.Kills} kills";
        }

        private void DrawStick(PlayerInput input)
        {
            _stickBase.gameObject.SetActive(input.StickVisible);
            _stickKnob.gameObject.SetActive(input.StickVisible);
            if (!input.StickVisible) return;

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

        private void BuildHeroBars()
        {
            for (int i = 0; i < _heroBars.Length; i++)
            {
                Image row = Box(_safeArea, "Hero row", Panel, _art.Square);
                Place(row.rectTransform, new Vector2(0f, 1f), new Vector2(16f, -16f - i * 46f), new Vector2(220f, 42f));

                Image portrait = Box(row.transform, "Portrait", Color.white, _art.Heroes[i]);
                Place(portrait.rectTransform, new Vector2(0f, 0.5f), new Vector2(4f, 0f), new Vector2(36f, 36f));

                Image back = Box(row.transform, "Health back", new Color(0f, 0f, 0f, 0.6f), _art.Square);
                Place(back.rectTransform, new Vector2(0f, 0.5f), new Vector2(48f, 0f), new Vector2(162f, 18f));
                Image fill = Box(back.transform, "Health", CombatView.HeroColors[i], _art.Square);
                Place(fill.rectTransform, new Vector2(0f, 0.5f), Vector2.zero, new Vector2(162f, 18f));
                _heroBars[i] = fill;
            }
        }

        private void BuildEndScreen()
        {
            Image shade = Box(_safeArea, "End screen", new Color(0.04f, 0.03f, 0.07f, 0.85f), _art.Square);
            Place(shade.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(680f, 340f));
            _endScreen = shade.gameObject;
            _result = Label(shade.transform, 32, TextAnchor.UpperCenter);
            Place(_result.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -36f), new Vector2(640f, 160f));
            AddButton(shade.transform, new Vector2(0.5f, 0f), new Vector2(0f, 32f), new Vector2(280f, 90f), 32,
                () => RestartClicked?.Invoke()).text = "Play again";
            _endScreen.SetActive(false);
        }

        private Text AddButton(Transform parent, Vector2 corner, Vector2 offset, Vector2 size, int fontSize, Action onClick)
        {
            Image image = Box(parent, "Button", new Color(0.25f, 0.22f, 0.36f, 0.9f), _art.Square);
            image.raycastTarget = true;
            Place(image.rectTransform, corner, offset, size);
            var button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            // Without this a gamepad or keyboard confirm would also press the last touched button.
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            button.onClick.AddListener(() =>
            {
                EventSystem.current.SetSelectedGameObject(null);
                onClick();
            });

            Text label = Label(image.transform, fontSize, TextAnchor.MiddleCenter);
            label.rectTransform.anchorMin = Vector2.zero;
            label.rectTransform.anchorMax = Vector2.one;
            label.rectTransform.offsetMin = label.rectTransform.offsetMax = Vector2.zero;
            return label;
        }

        private Text Label(Transform parent, int size, TextAnchor alignment)
        {
            var child = new GameObject("Label", typeof(RectTransform));
            child.transform.SetParent(parent, false);
            var label = child.AddComponent<Text>();
            label.font = _font;
            label.fontSize = size;
            label.alignment = alignment;
            label.color = Color.white;
            label.raycastTarget = false;
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
            label.verticalOverflow = VerticalWrapMode.Overflow;
            return label;
        }

        private static Image Box(Transform parent, string label, Color color, Sprite sprite)
        {
            var child = new GameObject(label, typeof(RectTransform));
            child.transform.SetParent(parent, false);
            var image = child.AddComponent<Image>();
            image.sprite = sprite;
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        /// <summary>Pins a rectangle to a corner, edge or centre of its parent.</summary>
        private static void Place(RectTransform rect, Vector2 corner, Vector2 offset, Vector2 size)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = corner;
            rect.anchoredPosition = offset;
            rect.sizeDelta = size;
        }

        private static string Clock(float seconds) => $"{(int)seconds / 60}:{(int)seconds % 60:00}";
    }
}

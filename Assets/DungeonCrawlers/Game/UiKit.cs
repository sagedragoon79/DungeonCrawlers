using System;
using UnityEngine;
using UnityEngine.UI;

namespace DungeonCrawlers.Game
{
    /// <summary>Small helpers for building the prototype's interface in code.</summary>
    public sealed class UiKit
    {
        public static readonly Color Panel = new Color(0.08f, 0.07f, 0.12f, 0.75f);
        /// <summary>Readable on plain and on highlighted buttons.</summary>
        public static readonly Color Muted = new Color(0.8f, 0.78f, 0.88f);
        public static readonly Color Gold = new Color(1f, 0.85f, 0.4f);

        private readonly Font _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        public UiKit(GameArt art) => Art = art;

        public GameArt Art { get; }

        /// <summary>Any button was used. Comes after whatever the button does.</summary>
        public event Action Pressed;

        public Image Box(Transform parent, string label, Color color, Sprite sprite = null)
        {
            var child = new GameObject(label, typeof(RectTransform));
            child.transform.SetParent(parent, false);
            var image = child.AddComponent<Image>();
            image.sprite = sprite != null ? sprite : Art.Square;
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        /// <summary>"Diamond", "Diamond and Square", or "Diamond, Square and Snake".</summary>
        public static string ListOf(string[] names) => names.Length < 2 ? string.Concat(names)
            : string.Join(", ", names, 0, names.Length - 1) + " and " + names[names.Length - 1];

        /// <summary>A picture from the sprite sheet, which keeps its pixels square and even.</summary>
        public PixelImage Portrait(Transform parent, string label)
        {
            var child = new GameObject(label, typeof(RectTransform));
            child.transform.SetParent(parent, false);
            var image = child.AddComponent<PixelImage>();
            image.raycastTarget = false;
            return image;
        }

        public Text Label(Transform parent, int size, TextAnchor alignment, bool wrap = false)
        {
            var child = new GameObject("Label", typeof(RectTransform));
            child.transform.SetParent(parent, false);
            var label = child.AddComponent<Text>();
            label.font = _font;
            label.fontSize = size;
            label.alignment = alignment;
            label.color = Color.white;
            label.raycastTarget = false;
            label.horizontalOverflow = wrap ? HorizontalWrapMode.Wrap : HorizontalWrapMode.Overflow;
            label.verticalOverflow = VerticalWrapMode.Overflow;
            return label;
        }

        /// <summary>A button used during a fight. It never takes gamepad focus.</summary>
        public Text FightButton(Transform parent, Vector2 corner, Vector2 offset, Vector2 size, int fontSize, Action onPress)
        {
            Image image = Box(parent, "Button", new Color(0.25f, 0.22f, 0.36f, 0.85f));
            image.raycastTarget = true;
            Place(image.rectTransform, corner, offset, size);
            image.gameObject.AddComponent<PressButton>().Pressed += () =>
            {
                onPress();
                Pressed?.Invoke();
            };
            Text label = Label(image.transform, fontSize, TextAnchor.MiddleCenter);
            Fill(label.rectTransform);
            return label;
        }

        /// <summary>A button in a menu, which a gamepad can move to. The highlight shows where it is.</summary>
        public Button MenuButton(Transform parent, Vector2 corner, Vector2 offset, Vector2 size, Action onClick)
        {
            Image image = Box(parent, "Menu button", Color.white);
            image.raycastTarget = true;
            Place(image.rectTransform, corner, offset, size);
            var button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            ColorBlock colors = button.colors;
            colors.normalColor = colors.disabledColor = new Color(0.2f, 0.18f, 0.3f);
            colors.highlightedColor = colors.selectedColor = new Color(0.35f, 0.28f, 0.6f);
            colors.pressedColor = new Color(0.55f, 0.46f, 0.85f);
            button.colors = colors;
            button.onClick.AddListener(() =>
            {
                onClick();
                Pressed?.Invoke();
            });
            return button;
        }

        /// <summary>Pins a rectangle to a corner, edge or centre of its parent.</summary>
        public static void Place(RectTransform rect, Vector2 corner, Vector2 offset, Vector2 size)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = corner;
            rect.anchoredPosition = offset;
            rect.sizeDelta = size;
        }

        public static void Fill(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }

        public static string Clock(float seconds) => $"{(int)seconds / 60}:{(int)seconds % 60:00}";
    }
}

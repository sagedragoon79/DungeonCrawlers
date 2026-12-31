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

        /// <summary>For letters on a golden button.</summary>
        public static readonly Color Ink = new Color32(0x3e, 0x27, 0x31, 0xff);
        private static readonly Color Night = new Color32(0x18, 0x14, 0x25, 0xff);

        /// <summary>From this size on, words are written in the chunkier font.</summary>
        private const int TitleSize = 28;

        /// <summary>Where the face of a hero is: 0 is the bottom of the picture, 1 its top.</summary>
        private const float FaceHeight = 0.8f;

        private readonly Font _body = Resources.Load<Font>("Fonts/Body");
        private readonly Font _title = Resources.Load<Font>("Fonts/Title");

        /// <summary>Smooth, to go with the painted main menu.</summary>
        public readonly Font Painted = Resources.Load<Font>("Fonts/Painted");

        public UiKit(GameArt art) => Art = art;

        public GameArt Art { get; }
        public UiArt Ui { get; } = new UiArt();

        /// <summary>Whether the press that just ended was only there to read an explanation.</summary>
        public Func<bool> IsHeld { get; set; }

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

        /// <summary>Only the head of a hero, as large as fits.</summary>
        public PixelImage Face(Transform parent, string label)
        {
            PixelImage image = Portrait(parent, label);
            image.IsCloseUp = true;
            image.CropFocus = FaceHeight;
            return image;
        }

        public PixelFrame Frame(Transform parent, string label, UiSkin skin) => Frame(parent, label, skin, Color.white);

        public PixelFrame Frame(Transform parent, string label, UiSkin skin, Color color)
        {
            var frame = Child<PixelFrame>(parent, label);
            frame.Wear(skin);
            frame.color = color;
            return frame;
        }

        /// <summary>A bar in a dark frame. Set <see cref="PixelFrame.Filled"/> of the result, and place its parent.</summary>
        public PixelFrame Bar(Transform parent, string label, Color color)
        {
            PixelFrame back = Frame(parent, label + " back", Ui.Bar);
            PixelFrame fill = Frame(back.transform, label, Ui.Fill, color);
            Fill(fill.rectTransform);
            fill.rectTransform.offsetMin = new Vector2(2f, 2f);
            fill.rectTransform.offsetMax = new Vector2(-2f, -2f);
            return fill;
        }

        public PixelTile Tiles(Transform parent, string label, Sprite tile, Color color)
        {
            var tiles = Child<PixelTile>(parent, label);
            tiles.sprite = tile;
            tiles.color = color;
            return tiles;
        }

        public CoverImage Cover(Transform parent, Texture2D picture)
        {
            var cover = Child<CoverImage>(parent, "Picture");
            cover.texture = picture;
            Fill(cover.rectTransform);
            return cover;
        }

        public PixelImage Icon(Transform parent, string icon, Vector2 corner, Vector2 offset, float size = 32f)
        {
            PixelImage image = Portrait(parent, icon);
            image.sprite = Ui.Icon(icon);
            image.IsCloseUp = true;
            Place(image.rectTransform, corner, offset, Vector2.one * size);
            return image;
        }

        /// <summary>A mark for something new. Its middle is on this point of the parent.</summary>
        public Image Badge(Transform parent, Vector2 corner, Vector2 offset)
        {
            PixelImage badge = Icon(parent, "Badge", corner, offset, 18f);
            badge.rectTransform.pivot = Vector2.one * 0.5f;
            return badge;
        }

        /// <summary>Puts an icon to the left of the words of a button, or in its middle if there are none.</summary>
        public Button WithIcon(Button button, string icon)
        {
            Text label = button.GetComponentInChildren<Text>();
            bool isAlone = label == null || label.text == "";
            Icon(button.transform, icon, new Vector2(isAlone ? 0.5f : 0f, 0.5f), new Vector2(isAlone ? 0f : 14f, 1f));
            if (!isAlone) label.rectTransform.offsetMin = new Vector2(42f, 0f);
            return button;
        }

        /// <summary>A shade below the letters, for words on a busy background.</summary>
        public static Text Lift(Text label, float depth = 2f)
        {
            Shadow shadow = label.gameObject.AddComponent<Shadow>();
            shadow.effectColor = Night;
            shadow.effectDistance = new Vector2(0f, -depth);
            return label;
        }

        private static T Child<T>(Transform parent, string label) where T : Graphic
        {
            var child = new GameObject(label, typeof(RectTransform));
            child.transform.SetParent(parent, false);
            var graphic = child.AddComponent<T>();
            graphic.raycastTarget = false;
            return graphic;
        }

        public Text Label(Transform parent, int size, TextAnchor alignment, bool wrap = false)
        {
            var child = new GameObject("Label", typeof(RectTransform));
            child.transform.SetParent(parent, false);
            var label = child.AddComponent<Text>();
            label.font = size >= TitleSize ? _title : _body;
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
            // Lets a little of the fight through.
            Image image = Frame(parent, "Button", Ui.Button, new Color(1f, 1f, 1f, 0.9f));
            image.raycastTarget = true;
            Place(image.rectTransform, corner, offset, size);
            image.gameObject.AddComponent<PressButton>().Pressed += () =>
            {
                onPress();
                Pressed?.Invoke();
            };
            Text label = Lift(Label(image.transform, fontSize, TextAnchor.MiddleCenter));
            Fill(label.rectTransform);
            return label;
        }

        /// <summary>A button in a menu, which a gamepad can move to. The highlight shows where it is.</summary>
        public Button MenuButton(Transform parent, Vector2 corner, Vector2 offset, Vector2 size, Action onClick, UiSkin skin = null)
        {
            PixelFrame image = Frame(parent, "Menu button", Ui.Button);
            Place(image.rectTransform, corner, offset, size);
            Button button = Clickable(image, onClick);
            Dress(button, skin ?? Ui.Button);
            return button;
        }

        /// <summary>A button of the main menu, which is one whole painting. Its looks are usual, focused and pressed.</summary>
        /// <param name="shine">How far the painting reaches past the button, which is not part of what can be touched.</param>
        public Button PaintedButton(Transform parent, string label, Sprite[] looks, Vector2 corner, Vector2 offset, Vector2 size, float shine, Action onClick)
        {
            Image image = Box(parent, label, Color.white, looks[0]);
            Place(image.rectTransform, corner, offset - Vector2.one * shine, size + Vector2.one * (2f * shine));
            image.raycastPadding = Vector4.one * shine;
            Button button = Clickable(image, onClick);
            button.spriteState = new SpriteState { highlightedSprite = looks[1], selectedSprite = looks[1], pressedSprite = looks[2] };
            return button;
        }

        private Button Clickable(Image image, Action onClick)
        {
            image.raycastTarget = true;
            var button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.transition = Selectable.Transition.SpriteSwap;
            button.onClick.AddListener(() =>
            {
                if (IsHeld?.Invoke() == true) return;
                onClick();
                Pressed?.Invoke();
            });
            return button;
        }

        /// <summary>Changes the look of a menu button.</summary>
        public static void Dress(Button button, UiSkin skin)
        {
            ((PixelFrame)button.targetGraphic).Wear(skin);
            // A button that ignores presses for a moment looks as usual, so there is no picture for that.
            button.spriteState = new SpriteState
            {
                highlightedSprite = skin.Focus, selectedSprite = skin.Focus, pressedSprite = skin.Pressed
            };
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

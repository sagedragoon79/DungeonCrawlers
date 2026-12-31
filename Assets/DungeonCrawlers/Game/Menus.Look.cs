using System;
using UnityEngine;
using UnityEngine.UI;

namespace DungeonCrawlers.Game
{
    // What the screens share: the walls of the town, the beam with the name of the place, and the buttons.
    public sealed partial class Menus
    {
        /// <summary>Reaches past the safe area, so the picture goes on behind a notch.</summary>
        private const float Overhang = 400f;

        private static readonly Color Night = new Color(0.04f, 0.03f, 0.07f);
        private static readonly Color Wall = new Color(1f, 1f, 1f, 0.55f);
        private static readonly Color TorchGlow = new Color(1f, 1f, 1f, 0.16f);
        private static readonly Vector2 TopLeft = new Vector2(0f, 1f);
        private static readonly Vector2 TopRight = Vector2.one;

        /// <summary>A screen over the fight, which stays visible.</summary>
        private GameObject Screen(string label, float darkness)
        {
            Image screen = _kit.Box(transform, label, Color.clear);
            // Blocks the fight buttons underneath.
            screen.raycastTarget = true;
            UiKit.Fill(screen.rectTransform);
            screen.gameObject.SetActive(false);
            Image shade = _kit.Box(screen.transform, "Shade", new Color(Night.r, Night.g, Night.b, darkness));
            Overfill(shade.rectTransform);
            return screen.gameObject;
        }

        /// <summary>As high as a wide screen, so everything around a panel stays with it on a squarer one.</summary>
        private static GameObject Middle(GameObject screen)
        {
            var middle = new GameObject("Middle", typeof(RectTransform));
            middle.transform.SetParent(screen.transform, false);
            UiKit.Place((RectTransform)middle.transform, Centre, Vector2.zero, new Vector2(1280f, 720f));
            return middle;
        }

        /// <summary>A room with brick walls and its name on a ribbon.</summary>
        /// <param name="torches">Off where buttons reach the edges of the screen.</param>
        private GameObject Room(string label, string title, bool torches = true)
        {
            GameObject room = Screen(label, 1f);
            Overfill(_kit.Tiles(room.transform, "Wall", _kit.Ui.Bricks, Wall).rectTransform);
            if (torches)
            {
                AddTorch(room.transform, TopLeft, 56f);
                AddTorch(room.transform, TopRight, -56f);
            }

            PixelTile beam = _kit.Tiles(room.transform, "Beam", _kit.Ui.Beam, Color.white);
            beam.rectTransform.anchorMin = TopLeft;
            beam.rectTransform.anchorMax = beam.rectTransform.pivot = TopRight;
            beam.rectTransform.offsetMin = new Vector2(-Overhang, -88f);
            beam.rectTransform.offsetMax = new Vector2(Overhang, 0f);
            Ribbon(room, title, -14f);
            return room;
        }

        private static void Overfill(RectTransform rect)
        {
            UiKit.Fill(rect);
            rect.offsetMin = Vector2.one * -Overhang;
            rect.offsetMax = Vector2.one * Overhang;
        }

        private void AddTorch(Transform room, Vector2 corner, float x)
        {
            PixelImage glow = _kit.Portrait(room, "Glow");
            glow.sprite = _kit.Ui.Glow;
            glow.color = TorchGlow;
            glow.IsCloseUp = true;
            PixelImage torch = _kit.Portrait(room, "Torch");
            torch.sprite = _kit.Art.Torch;
            torch.IsCloseUp = true;
            foreach (PixelImage image in new[] { glow, torch })
            {
                UiKit.Place(image.rectTransform, corner, new Vector2(x, -168f), Vector2.one * 64f);
                image.rectTransform.pivot = Centre;
            }
        }

        /// <summary>A title on a red ribbon that is just wide enough.</summary>
        private Text Ribbon(GameObject screen, string title, float y)
        {
            PixelFrame cloth = _kit.Frame(screen.transform, "Ribbon", _kit.Ui.Ribbon);
            Text label = UiKit.Lift(_kit.Label(cloth.transform, 34, TextAnchor.MiddleCenter));
            UiKit.Place(cloth.rectTransform, Top, new Vector2(0f, y), new Vector2(200f, 54f));
            UiKit.Fill(label.rectTransform);
            // The cloth hangs lower at its ends, so its middle is above the middle of the picture.
            label.rectTransform.offsetMin = new Vector2(0f, 8f);
            SetRibbon(label, title);
            return label;
        }

        private static void SetRibbon(Text label, string title)
        {
            label.text = title;
            var cloth = (RectTransform)label.transform.parent;
            cloth.sizeDelta = new Vector2(Mathf.Max(200f, Mathf.Ceil(label.preferredWidth / 4f) * 4f + 92f), cloth.sizeDelta.y);
        }

        /// <summary>The name of the place, the way back to town and the gold.</summary>
        private Text AddHeader(GameObject room)
        {
            BackButton(room, () => Show(_townScreen, _places[0].Button));
            AddTipHint(room);
            return AddPurse(room);
        }

        private Button BackButton(GameObject room, Action onClick) =>
            _kit.WithIcon(SmallButton(room.transform, TopLeft, "Back", new Vector2(24f, -12f), new Vector2(150f, 60f), onClick), "Back");

        /// <summary>How much gold there is, beside a coin.</summary>
        private Text AddPurse(GameObject room)
        {
            PixelFrame purse = _kit.Frame(room.transform, "Purse", _kit.Ui.Panel);
            UiKit.Place(purse.rectTransform, TopRight, new Vector2(-24f, -14f), new Vector2(206f, 56f));
            _kit.Icon(purse.transform, "Coin", new Vector2(0f, 0.5f), new Vector2(16f, 0f));
            Text gold = _kit.Label(purse.transform, 28, TextAnchor.MiddleRight);
            gold.color = UiKit.Gold;
            UiKit.Fill(gold.rectTransform);
            gold.rectTransform.offsetMax = new Vector2(-18f, 0f);
            return gold;
        }

        private Text Heading(GameObject screen, int size, float y)
        {
            Text label = UiKit.Lift(_kit.Label(screen.transform, size, TextAnchor.UpperCenter));
            UiKit.Place(label.rectTransform, Top, new Vector2(0f, y), new Vector2(1100f, 60f));
            return label;
        }

        private Card AddCard(Transform parent, float x, Vector2 size, int bodySize, Action onClick)
        {
            Button button = _kit.MenuButton(parent, Centre, new Vector2(x, 0f), size, onClick, _kit.Ui.Card);
            PixelImage niche = _kit.Portrait(button.transform, "Niche");
            niche.sprite = _kit.Ui.Niche;
            niche.IsCloseUp = true;
            UiKit.Place(niche.rectTransform, Top, new Vector2(0f, -14f), new Vector2(100f, 92f));
            var card = new Card
            {
                Button = button,
                Portrait = _kit.Portrait(button.transform, "Portrait"),
                Title = UiKit.Lift(_kit.Label(button.transform, 32, TextAnchor.UpperCenter)),
                Subtitle = _kit.Label(button.transform, 22, TextAnchor.UpperCenter),
                Body = _kit.Label(button.transform, bodySize, TextAnchor.UpperCenter, true)
            };
            card.Subtitle.color = UiKit.Muted;
            float width = size.x - 36f;
            UiKit.Place(card.Portrait.rectTransform, Top, new Vector2(0f, -16f), new Vector2(84f, 84f));
            UiKit.Place(card.Title.rectTransform, Top, new Vector2(0f, -108f), new Vector2(width, 40f));
            UiKit.Place(card.Subtitle.rectTransform, Top, new Vector2(0f, -146f), new Vector2(width, 30f));
            UiKit.Place(card.Body.rectTransform, Top, new Vector2(0f, -182f), new Vector2(width, size.y - 194f));
            return card;
        }

        private Row AddRow(Transform parent, Vector2 offset, Vector2 size, int titleSize, int bodySize, Action onClick)
        {
            Button button = _kit.MenuButton(parent, TopLeft, offset, size, onClick, _kit.Ui.Row);
            var row = new Row
            {
                Button = button,
                Title = _kit.Label(button.transform, titleSize, TextAnchor.UpperLeft),
                Body = _kit.Label(button.transform, bodySize, TextAnchor.UpperLeft, true),
                Cost = _kit.Label(button.transform, titleSize - 4, TextAnchor.UpperRight)
            };
            float margin = Mathf.Min(size.y * 0.14f, 10f), width = size.x - 32f, titleHeight = titleSize * 1.2f;
            row.Body.lineSpacing = 0.92f;
            UiKit.Place(row.Title.rectTransform, TopLeft, new Vector2(16f, -margin), new Vector2(width, titleHeight));
            UiKit.Place(row.Body.rectTransform, TopLeft, new Vector2(16f, -margin - titleHeight - 2f),
                new Vector2(width, size.y - margin - titleHeight - 6f));
            UiKit.Place(row.Cost.rectTransform, TopRight, new Vector2(-16f, -margin), new Vector2(width * 0.4f, titleHeight));
            return row;
        }

        /// <summary>A gold ring around a button, to be shown while it is chosen.</summary>
        private PixelFrame ChosenFrame(Transform parent, string label) => _kit.Frame(parent, label, _kit.Ui.Chosen);

        /// <summary>A large button at the bottom of the screen.</summary>
        private Button TextButton(Transform parent, string text, Vector2 offset, float width, Action onClick, UiSkin skin = null, string icon = null)
        {
            Button button = _kit.MenuButton(parent, Bottom, offset, new Vector2(width, 84f), onClick, skin);
            AddWords(button, 32, text);
            return icon == null ? button : _kit.WithIcon(button, icon);
        }

        private Button SmallButton(Transform parent, Vector2 corner, string text, Vector2 offset, Vector2 size, Action onClick, UiSkin skin = null)
        {
            Button button = _kit.MenuButton(parent, corner, offset, size, onClick, skin);
            AddWords(button, 24, text);
            return button;
        }

        private void AddWords(Button button, int size, string text)
        {
            Text label = _kit.Label(button.transform, size, TextAnchor.MiddleCenter);
            UiKit.Fill(label.rectTransform);
            // The edge below makes the face of a button end higher than its picture.
            label.rectTransform.offsetMin = new Vector2(0f, 4f);
            label.text = text;
            // Dark letters need no shade.
            if (((PixelFrame)button.targetGraphic).sprite == _kit.Ui.Primary.Normal) label.color = UiKit.Ink;
            else UiKit.Lift(label);
        }

        /// <summary>A button with only an icon, for turning pages and changing numbers.</summary>
        private Button IconButton(Transform parent, Vector2 corner, string icon, Vector2 offset, Vector2 size, Action onClick) =>
            _kit.WithIcon(_kit.MenuButton(parent, corner, offset, size, onClick), icon);

        /// <summary>The page that is open looks like a button, and the others lie in its shadow.</summary>
        private void ShowTab(Text label, bool isOpen)
        {
            label.color = isOpen ? UiKit.Gold : UiKit.Muted;
            UiKit.Dress(label.GetComponentInParent<Button>(), isOpen ? _kit.Ui.Button : _kit.Ui.Tab);
        }
    }
}

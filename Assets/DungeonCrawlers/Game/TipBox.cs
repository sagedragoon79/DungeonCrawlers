using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace DungeonCrawlers.Game
{
    /// <summary>The box with the explanation of a button, above everything else in the menus.</summary>
    public sealed class TipBox : MonoBehaviour
    {
        public const float HoverSeconds = 0.45f;
        public const float HoldSeconds = 0.4f;

        private const float RefreshSeconds = 0.25f;
        private const float MostWidth = 470f;
        private const float Padding = 18f;

        /// <summary>Between the box and the button, and between the box and the edge of the screen.</summary>
        private const float Gap = 8f;

        private readonly Vector3[] _corners = new Vector3[4];
        private PixelFrame _panel;
        private Text _label;
        private Tip _shown;
        private Tip _awaited;
        private float _dueAt;

        /// <summary>Shown for the button a gamepad is on, so it moves along.</summary>
        private bool _followsFocus;
        private int _heldUntilFrame = -1;

        /// <summary>A finger that has read an explanation does not press the button as it lifts.</summary>
        public bool WasHeld => _heldUntilFrame == Time.frameCount;

        public bool IsShown => _shown != null;

        public void Build(UiKit kit)
        {
            _panel = kit.Frame(transform, "Tip", kit.Ui.Panel);
            _label = kit.Label(_panel.transform, 20, TextAnchor.UpperLeft, true);
            UiKit.Fill(_label.rectTransform);
            _label.rectTransform.offsetMin = new Vector2(Padding, Padding);
            _label.rectTransform.offsetMax = new Vector2(-Padding, -Padding + 4f);
            _panel.gameObject.SetActive(false);
        }

        public void Await(Tip tip, float seconds)
        {
            _awaited = tip;
            _dueAt = Time.unscaledTime + seconds;
        }

        public void Leave(Tip tip, bool isTouch)
        {
            if (_awaited == tip) _awaited = null;
            // Under a finger it stays, to be read without the finger in the way.
            if (_shown == tip && !isTouch && !_followsFocus) Hide();
        }

        public void Release(Tip tip)
        {
            if (_awaited == tip) _awaited = null;
            if (_shown == tip) _heldUntilFrame = Time.frameCount;
        }

        /// <summary>Until the next one is asked for.</summary>
        public void Hide()
        {
            _awaited = _shown = null;
            _followsFocus = false;
            _panel.gameObject.SetActive(false);
        }

        /// <summary>Explains the button a gamepad or the keyboard is on, or stops doing so.</summary>
        public void Toggle()
        {
            bool wasOpen = _shown != null || _followsFocus;
            Hide();
            if (wasOpen) return;
            _followsFocus = true;
            Follow();
        }

        private void Update()
        {
            if (_followsFocus) Follow();
            else if (_awaited != null && Time.unscaledTime >= _dueAt)
            {
                Tip due = _awaited;
                _awaited = null;
                Show(due);
            }

            // Its screen was closed, or the button went away.
            if (_shown != null && !_shown.isActiveAndEnabled) Hide();
        }

        private void Follow()
        {
            GameObject focused = EventSystem.current.currentSelectedGameObject;
            Tip tip = focused == null ? null : focused.GetComponent<Tip>();
            if (tip == null)
            {
                _shown = null;
                _panel.gameObject.SetActive(false);
            }
            // Again now and then, because pressing the button can change what there is to say.
            else if (tip != _shown || Time.unscaledTime >= _dueAt)
            {
                _dueAt = Time.unscaledTime + RefreshSeconds;
                Show(tip);
            }
        }

        private void Show(Tip tip)
        {
            string words = tip.Words();
            _shown = tip;
            _panel.gameObject.SetActive(!string.IsNullOrEmpty(words));
            if (string.IsNullOrEmpty(words)) return;
            _label.text = words;
            float width = Mathf.Min(MostWidth, Mathf.Ceil(_label.preferredWidth) + 2f * Padding + 2f);
            RectTransform box = _panel.rectTransform;
            UiKit.Place(box, Vector2.one * 0.5f, Vector2.zero, new Vector2(width, 100f));
            box.sizeDelta = new Vector2(width, Mathf.Ceil(_label.preferredHeight) + 2f * Padding);
            box.anchoredPosition = PlaceBeside((RectTransform)tip.transform, box.sizeDelta);
        }

        /// <summary>Above the button, where no finger covers it, or else below it or at its side.</summary>
        /// <returns>The middle of the box, from the middle of the screen.</returns>
        private Vector2 PlaceBeside(RectTransform button, Vector2 size)
        {
            Rect room = ((RectTransform)transform).rect;
            button.GetWorldCorners(_corners);
            Vector2 low = transform.InverseTransformPoint(_corners[0]), high = transform.InverseTransformPoint(_corners[2]);
            Vector2 middle = (low + high) * 0.5f, half = size * 0.5f, at = middle;
            if (high.y + Gap + size.y + Gap <= room.yMax) at.y = high.y + Gap + half.y;
            else if (low.y - Gap - size.y - Gap >= room.yMin) at.y = low.y - Gap - half.y;
            else at.x = middle.x < room.center.x ? high.x + Gap + half.x : low.x - Gap - half.x;
            at.x = Mathf.Clamp(at.x, room.xMin + Gap + half.x, room.xMax - Gap - half.x);
            at.y = Mathf.Clamp(at.y, room.yMin + Gap + half.y, room.yMax - Gap - half.y);
            return at - room.center;
        }
    }
}

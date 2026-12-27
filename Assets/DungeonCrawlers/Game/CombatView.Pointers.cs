using UnityEngine;

namespace DungeonCrawlers.Game
{
    // Shows the way to what is off screen: a boss, the gate, or the nearest chest, cage or shrine.
    public sealed partial class CombatView
    {
        /// <summary>From the party to the middle of a badge.</summary>
        private const float LockPointerDistance = 2.4f;

        /// <summary>Further out than the other, so both can be read at once. A boss and the gate are never there together.</summary>
        private const float MainPointerDistance = 3.6f;

        /// <summary>With less than this between them, the badges and arrows of two pointers would touch.</summary>
        private const float DegreesApart = 40f;

        private const float ArrowGap = 0.35f;

        private PointerBadge _lockPointer;
        private PointerBadge _bossPointer;
        private PointerBadge _gatePointer;

        /// <summary>Where the boss or gate pointer shows, or null when neither does.</summary>
        private Vector2? _mainDirection;

        private void BuildPointers()
        {
            _lockPointer = new PointerBadge(this, "Lock pointer", 0.75f, UiKit.Gold, 1f);
            // Bosses are big, even at half their size.
            _bossPointer = new PointerBadge(this, "Boss pointer", 0.95f, Danger, 1.6f);
            _gatePointer = new PointerBadge(this, "Gate pointer", 0.75f, UiKit.Gold, 1.6f);
        }

        private void PointToMain(PointerBadge pointer, Vector2 party, Vector2 target, Sprite icon)
        {
            Vector2 direction = (target - party).normalized;
            _mainDirection = direction;
            pointer.Show(party + direction * MainPointerDistance, direction, icon);
        }

        /// <summary>Call after the other pointers. The badge steps aside for them, but its arrow still shows the true way.</summary>
        private void PointToLock(Vector2 party, Vector2 target, Sprite icon)
        {
            Vector2 direction = (target - party).normalized;
            Vector2 side = direction;
            if (_mainDirection is Vector2 main)
            {
                float angle = Vector2.SignedAngle(main, direction);
                if (Mathf.Abs(angle) < DegreesApart) side = Quaternion.Euler(0f, 0f, angle < 0f ? -DegreesApart : DegreesApart) * main;
            }

            _lockPointer.Show(party + side * LockPointerDistance, direction, icon);
        }

        /// <summary>
        /// A picture in a dark round frame with an arrow beside it. Without the frame, the picture would look like the
        /// thing itself standing next to the party.
        /// </summary>
        private sealed class PointerBadge
        {
            private readonly SpriteRenderer _back;
            private readonly SpriteRenderer _edge;
            private readonly SpriteRenderer _icon;
            private readonly SpriteRenderer _arrow;
            private readonly float _radius;

            public PointerBadge(CombatView view, string label, float radius, Color color, float arrowScale)
            {
                _radius = radius;
                _back = view.NewRenderer(view._art.Fit(view._art.Circle, radius), label + " back", EffectOrder + 11);
                _back.color = new Color(0.08f, 0.07f, 0.12f, 0.92f);
                _edge = view.NewRenderer(view._art.Fit(view._art.Ring, radius), label + " edge", EffectOrder + 12);
                _edge.color = color;
                _back.transform.localScale = _edge.transform.localScale = Vector3.one * radius;
                _icon = view.NewRenderer(null, label + " icon", EffectOrder + 13);
                _arrow = view.NewRenderer(view._art.Pointer, label, EffectOrder + 13);
                _arrow.color = color;
                _arrow.transform.localScale = Vector3.one * arrowScale;
                Hide();
            }

            public void Hide() => SetVisible(false);

            public void Show(Vector2 position, Vector2 direction, Sprite icon)
            {
                SetVisible(true);
                _back.transform.position = _edge.transform.position = _icon.transform.position = position;
                _icon.sprite = icon;
                // Only by half, which keeps the pixels even.
                _icon.transform.localScale = Vector3.one * (icon.rect.width > SpriteSheet.PixelsPerUnit ? 0.5f : 1f);
                _arrow.transform.SetPositionAndRotation(position + direction * (_radius + ArrowGap),
                    Quaternion.Euler(0f, 0f, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg));
            }

            private void SetVisible(bool visible) => _back.enabled = _edge.enabled = _icon.enabled = _arrow.enabled = visible;
        }
    }
}

using System.Collections.Generic;
using DungeonCrawlers.Sim;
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

        private const float ArrowGap = 0.35f;
        private const float HeroReach = 0.4f;

        /// <summary>From the middle of an arrow to its tip, at its normal size.</summary>
        private const float ArrowRadius = 0.25f;

        /// <summary>How fast a badge glides to a new spot. Higher is faster.</summary>
        private const float GlideSpeed = 12f;

        private PointerBadge _lockPointer;
        private PointerBadge _bossPointer;
        private PointerBadge _gatePointer;

        /// <summary>The boss or gate pointer and where it goes, or null when neither shows.</summary>
        private (Vector2 Position, PointerPlacement.Shape Shape)? _mainSpot;

        private Vector2 _party;
        private CombatSim _sim;

        /// <summary>What the camera shows, and the parts of it behind bars and buttons, both measured from the party.</summary>
        private Rect _view;
        private readonly List<Rect> _covered = new List<Rect>();
        private readonly List<Rect> _nothing = new List<Rect>();

        private void BuildPointers()
        {
            _lockPointer = new PointerBadge(this, "Lock pointer", 0.75f, UiKit.Gold, 1f);
            // Bosses are big, even at half their size.
            _bossPointer = new PointerBadge(this, "Boss pointer", 0.95f, Danger, 1.6f);
            _gatePointer = new PointerBadge(this, "Gate pointer", 0.75f, UiKit.Gold, 1.6f);
        }

        /// <summary>Call once the camera is in place, and before any pointer is drawn.</summary>
        /// <param name="covered">In screen pixels.</param>
        private void FindFreeView(CombatSim sim, float blend, List<Rect> covered)
        {
            _party = Vector2.Lerp(sim.PreviousPartyPosition.ToUnity(), sim.PartyPosition.ToUnity(), blend);
            _sim = sim;
            _view = FromParty(new Rect(0f, 0f, Screen.width, Screen.height));
            _covered.Clear();
            foreach (Rect area in covered) _covered.Add(FromParty(area));
            // In a Snake, the last heroes walk where a badge would go.
            foreach (Hero hero in sim.Heroes)
            {
                Vector2 place = Vector2.Lerp(hero.PreviousPosition.ToUnity(), hero.Position.ToUnity(), blend) - _party;
                _covered.Add(new Rect(place - Vector2.one * HeroReach, Vector2.one * (HeroReach * 2f)));
            }

            // Bosses, the gate and surprises are pointed at even from inside a puzzle.
            if (StandsInPuzzle(sim))
                for (int i = 0; i < _puzzlePartCount; i++)
                {
                    Bounds part = _puzzleParts[i].bounds;
                    _covered.Add(new Rect((Vector2)part.min - _party, part.size));
                }

            // What a boss is about to do must stay visible.
            foreach (Enemy enemy in sim.Enemies)
            {
                if (enemy.Type != EnemyType.Boss && enemy.Type != EnemyType.Gravewarden) continue;
                Vector2 boss = Vector2.Lerp(enemy.PreviousPosition.ToUnity(), enemy.Position.ToUnity(), blend) - _party;
                float reach = enemy.Radius * 1.3f;
                _covered.Add(new Rect(boss - Vector2.one * reach, Vector2.one * (reach * 2f)));
            }
        }

        private Rect FromParty(Rect pixels)
        {
            Vector2 min = (Vector2)_camera.ScreenToWorldPoint(pixels.min) - _party;
            Vector2 max = (Vector2)_camera.ScreenToWorldPoint(pixels.max) - _party;
            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }

        private void PointToMain(PointerBadge pointer, Vector2 target, Sprite icon)
        {
            Point(pointer, MainPointerDistance, target, icon);
            // Where it is now, which on its way to a new spot is not where it is going.
            _mainSpot = (pointer.Offset.Value, pointer.Shape);
        }

        /// <summary>Call after the other pointers, because this one steps aside for them.</summary>
        private void PointToLock(Vector2 target, Sprite icon) => Point(_lockPointer, LockPointerDistance, target, icon);

        /// <summary>The badge keeps clear of whatever covers the screen, but its arrow always shows the way to walk.</summary>
        private void Point(PointerBadge pointer, float distance, Vector2 target, Sprite icon)
        {
            // Around the next corner first, if there is one.
            Vector2 direction = (_sim.WayTo(target.ToSim()).ToUnity() - _party).normalized;
            Vector2 wanted = direction * distance;
            // On a crowded screen a badge may cover a hero or a bar, but never the other badge.
            Vector2 spot = PointerPlacement.Find(wanted, direction, pointer.Shape, pointer.Offset, _view, _covered, _mainSpot)
                ?? PointerPlacement.Find(wanted, direction, pointer.Shape, pointer.Offset, _view, _nothing, _mainSpot) ?? wanted;
            float glide = 1f - Mathf.Exp(-GlideSpeed * _frameSeconds);
            bool wouldCross = _mainSpot.HasValue && PointerPlacement.Overlap(Vector2.Lerp(pointer.Offset ?? spot, spot, glide), pointer.Shape, _mainSpot.Value);
            pointer.Show(_party, spot, direction, icon, wouldCross ? 1f : glide);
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

            public readonly PointerPlacement.Shape Shape;

            /// <summary>From the party to the badge, or null while it is hidden.</summary>
            public Vector2? Offset { get; private set; }

            public PointerBadge(CombatView view, string label, float radius, Color color, float arrowScale)
            {
                Shape = new PointerPlacement.Shape(radius, radius + ArrowGap, ArrowRadius * arrowScale);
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

            public void Hide()
            {
                SetVisible(false);
                Offset = null;
            }

            /// <param name="glide">How much of the way to the spot the badge moves now, 0 to 1. One that was hidden starts there.</param>
            public void Show(Vector2 party, Vector2 spot, Vector2 direction, Sprite icon, float glide)
            {
                SetVisible(true);
                Offset = Vector2.Lerp(Offset ?? spot, spot, glide);
                Vector2 position = party + Offset.Value;
                _back.transform.position = _edge.transform.position = _icon.transform.position = position;
                _icon.sprite = icon;
                // Only by half, which keeps the pixels even.
                _icon.transform.localScale = Vector3.one * (icon.rect.width > SpriteSheet.PixelsPerUnit ? 0.5f : 1f);
                _arrow.transform.SetPositionAndRotation(position + direction * Shape.ArrowDistance,
                    Quaternion.Euler(0f, 0f, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg));
            }

            private void SetVisible(bool visible) => _back.enabled = _edge.enabled = _icon.enabled = _arrow.enabled = visible;
        }
    }
}

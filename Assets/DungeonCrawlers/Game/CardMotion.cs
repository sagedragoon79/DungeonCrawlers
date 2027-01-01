using UnityEngine;
using UnityEngine.EventSystems;

namespace DungeonCrawlers.Game
{
    /// <summary>Slides a card in from the right, and lets the focused one stand out.</summary>
    public sealed class CardMotion : MonoBehaviour
    {
        /// <summary>From one card setting off to the next.</summary>
        public const float SecondsApart = 0.25f;

        private const float SlideSeconds = 0.3f;
        private const float GrowSeconds = 0.1f;

        /// <summary>A little less than what would make neighbours touch.</summary>
        private const float Growth = 0.07f;

        private RectTransform _rect;
        private RectTransform _edge;
        private float _restX;
        private float _startX;
        private float _startsAt;

        /// <summary>From 0, like the other cards, to 1, as large as it gets.</summary>
        private float _grown;

        /// <summary>Unity may skip the very last step to its place, which is far less than a pixel.</summary>
        public bool HasArrived => Mathf.Abs(_rect.anchoredPosition.x - _restX) < 0.1f;

        /// <summary>From 0, out of sight, to 1, at its place.</summary>
        public float Travelled => Mathf.InverseLerp(_startX, _restX, _rect.anchoredPosition.x);

        public bool IsEnlarged => _rect.localScale.x >= 1f + Growth - 0.001f && _edge.gameObject.activeSelf;
        public bool IsUsual => _rect.localScale == Vector3.one && !_edge.gameObject.activeSelf;

        /// <summary>In pixels of the screen.</summary>
        public Vector2 Middle => _rect.TransformPoint(_rect.rect.center);

        /// <summary>When the last of this many cards has arrived.</summary>
        public static float SecondsFor(int cards) => (cards - 1) * SecondsApart + SlideSeconds;

        /// <param name="edge">Lies behind the card, and shows only while it stands out.</param>
        public void Build(RectTransform edge)
        {
            _edge = edge;
            _rect = (RectTransform)transform;
            _restX = _rect.anchoredPosition.x;
        }

        /// <param name="index">How many cards come before this one.</param>
        /// <param name="startX">Out of sight.</param>
        public void Deal(int index, float startX)
        {
            _startX = startX;
            _startsAt = Time.unscaledTime + index * SecondsApart;
            _grown = 0f;
            Move();
        }

        /// <summary>For a card that is not on offer.</summary>
        public void Hide() => _edge.gameObject.SetActive(false);

        private void Update()
        {
            _grown = Mathf.MoveTowards(_grown, EventSystem.current.currentSelectedGameObject == gameObject ? 1f : 0f, Time.unscaledDeltaTime / GrowSeconds);
            Move();
        }

        private void Move()
        {
            float left = 1f - Mathf.Clamp01((Time.unscaledTime - _startsAt) / SlideSeconds);
            // Fast at first, and gentle as it arrives.
            _rect.anchoredPosition = new Vector2(Mathf.Lerp(_restX, _startX, left * left * left), _rect.anchoredPosition.y);
            _rect.localScale = Vector3.one * (1f + Growth * Mathf.SmoothStep(0f, 1f, _grown));
            _edge.anchoredPosition = _rect.anchoredPosition;
            _edge.localScale = _rect.localScale;
            _edge.gameObject.SetActive(_grown > 0f);
        }
    }
}

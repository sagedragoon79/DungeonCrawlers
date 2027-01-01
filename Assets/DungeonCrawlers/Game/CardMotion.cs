using UnityEngine;
using UnityEngine.EventSystems;

namespace DungeonCrawlers.Game
{
    /// <summary>Slides a card in from the right, and lets the focused one stand out. Pointing at a card focuses it.</summary>
    public sealed class CardMotion : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        /// <summary>From one card setting off to the next.</summary>
        public const float SecondsApart = 0.25f;

        private const float SlideSeconds = 0.3f;
        private const float GrowSeconds = 0.1f;

        /// <summary>A little less than what would make neighbours touch.</summary>
        private const float Growth = 0.07f;

        private RectTransform _rect;
        private Menus _menus;
        private RectTransform _edge;
        private float _restX;
        private float _startX;
        private float _startsAt;

        /// <summary>From 0, like the other cards, to 1, as large as it gets.</summary>
        private float _grown;
        private bool _isPointedAt;

        /// <summary>From 0, out of sight, to 1, at its place.</summary>
        public float Travelled => Mathf.InverseLerp(_startX, _restX, _rect.anchoredPosition.x);

        public bool IsEnlarged => _rect.localScale.x >= 1f + Growth - 0.001f && _edge.gameObject.activeSelf;
        public bool IsUsual => _rect.localScale == Vector3.one && !_edge.gameObject.activeSelf;

        /// <summary>In pixels of the screen.</summary>
        public Vector2 Middle => _rect.TransformPoint(_rect.rect.center);

        /// <summary>When the last of this many cards has arrived.</summary>
        public static float SecondsFor(int cards) => (cards - 1) * SecondsApart + SlideSeconds;

        private static GameObject Focused
        {
            get => EventSystem.current.currentSelectedGameObject;
            set => EventSystem.current.SetSelectedGameObject(value);
        }

        /// <param name="edge">Lies behind the card, and shows only while it stands out.</param>
        public void Build(Menus menus, RectTransform edge)
        {
            _menus = menus;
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

        public void OnPointerEnter(PointerEventData eventData) => _isPointedAt = true;

        public void OnPointerExit(PointerEventData eventData)
        {
            _isPointedAt = false;
            // A gamepad always needs a card to start from.
            if (!_menus.HasGamepad && Focused == gameObject) Focused = null;
        }

        /// <summary>Nobody tells a hidden card that the pointer has left.</summary>
        private void OnDisable() => _isPointedAt = false;

        private void Update()
        {
            // Only once, so that a resting mouse doesn't hold on to the focus when a gamepad moves it.
            if (_isPointedAt && _menus.TakesPresses)
            {
                _isPointedAt = false;
                Focused = gameObject;
            }

            _grown = Mathf.MoveTowards(_grown, Focused == gameObject ? 1f : 0f, Time.unscaledDeltaTime / GrowSeconds);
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

using UnityEngine;
using UnityEngine.Sprites;
using UnityEngine.UI;

namespace DungeonCrawlers.Game
{
    /// <summary>
    /// Shows a sprite in the middle of its rectangle, with every pixel of the art covering a whole number of screen
    /// pixels. The picture can end up a little bigger than its rectangle.
    /// </summary>
    public sealed class PixelImage : Image
    {
        /// <summary>How far a picture may reach past its rectangle before the next smaller size is used.</summary>
        private const float MaxOverhang = 1.2f;

        private float _drawnScale;
        private float? _cropFocus;

        /// <summary>
        /// Which part is left when a picture too big for the rectangle is cut to fit: 0 keeps the bottom, 1 the top.
        /// Null never cuts anything.
        /// </summary>
        public float? CropFocus
        {
            get => _cropFocus;
            set
            {
                _cropFocus = value;
                SetVerticesDirty();
            }
        }

        /// <summary>
        /// Draws the pixels as large as those of the frames around, which only leaves the head of a hero in a small box.
        /// </summary>
        public bool IsCloseUp { get; set; }

        private float ScreenScale => canvas != null ? canvas.rootCanvas.scaleFactor : 1f;

        private void Update()
        {
            // The interface is scaled again when the window changes size, and Unity doesn't redraw images for that.
            if (!Mathf.Approximately(_drawnScale, ScreenScale)) SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            _drawnScale = ScreenScale;
            Sprite picture = overrideSprite;
            if (picture == null || _drawnScale <= 0f) return;

            Rect box = rectTransform.rect;
            Vector2 pixels = picture.rect.size;
            float fit = Mathf.Min(box.width / pixels.x, box.height / pixels.y) * _drawnScale;
            int zoom = Mathf.Max(1, Mathf.RoundToInt(fit));
            if (zoom > 1 && zoom > fit * MaxOverhang) zoom--;
            if (IsCloseUp) zoom = PixelFrame.ZoomAt(_drawnScale);

            Vector2 shown = pixels;
            if (_cropFocus.HasValue)
            {
                // Whole pixels of the art only.
                shown.x = Mathf.Min(shown.x, Mathf.Floor(box.width * _drawnScale / zoom));
                shown.y = Mathf.Min(shown.y, Mathf.Floor(box.height * _drawnScale / zoom));
            }

            Vector2 half = shown * (zoom * 0.5f / _drawnScale);
            Vector2 low = box.center - half;
            Vector2 high = box.center + half;
            Vector4 whole = DataUtility.GetOuterUV(picture);
            float left = Mathf.Floor((pixels.x - shown.x) * 0.5f);
            float bottom = Mathf.Round((pixels.y - shown.y) * (_cropFocus ?? 0f));
            var uv = new Vector4(Mathf.Lerp(whole.x, whole.z, left / pixels.x), Mathf.Lerp(whole.y, whole.w, bottom / pixels.y),
                Mathf.Lerp(whole.x, whole.z, (left + shown.x) / pixels.x), Mathf.Lerp(whole.y, whole.w, (bottom + shown.y) / pixels.y));
            mesh.AddVert(new Vector3(low.x, low.y), color, new Vector2(uv.x, uv.y));
            mesh.AddVert(new Vector3(low.x, high.y), color, new Vector2(uv.x, uv.w));
            mesh.AddVert(new Vector3(high.x, high.y), color, new Vector2(uv.z, uv.w));
            mesh.AddVert(new Vector3(high.x, low.y), color, new Vector2(uv.z, uv.y));
            mesh.AddTriangle(0, 1, 2);
            mesh.AddTriangle(2, 3, 0);
        }
    }
}

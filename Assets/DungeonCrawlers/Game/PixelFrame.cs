using UnityEngine;
using UnityEngine.Sprites;
using UnityEngine.UI;

namespace DungeonCrawlers.Game
{
    /// <summary>
    /// Stretches a frame to its rectangle but leaves the corners alone, with every pixel of the art covering a whole
    /// number of screen pixels. Can also show only its left part, as a bar.
    /// </summary>
    public sealed class PixelFrame : Image
    {
        /// <summary>One pixel of the interface art, in units of the canvas. About as large as those in the dungeon.</summary>
        private const float UnitsPerPixel = 2f;

        private readonly float[] _x = new float[4];
        private readonly float[] _y = new float[4];
        private readonly float[] _u = new float[4];
        private readonly float[] _v = new float[4];
        private Vector2Int _corner;
        private float _filled = 1f;
        private float _drawnScale;

        /// <summary>How much of the width shows, from 0 to 1.</summary>
        public float Filled
        {
            get => _filled;
            set
            {
                value = Mathf.Clamp01(value);
                if (Mathf.Approximately(_filled, value)) return;
                _filled = value;
                SetVerticesDirty();
            }
        }

        private float ScreenScale => canvas != null ? canvas.rootCanvas.scaleFactor : 1f;

        public void Wear(UiSkin skin)
        {
            sprite = skin.Normal;
            _corner = skin.Corner;
            SetVerticesDirty();
        }

        /// <summary>Screen pixels for each pixel of the interface art.</summary>
        public static int ZoomAt(float screenScale) => Mathf.Max(1, Mathf.RoundToInt(screenScale * UnitsPerPixel));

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
            if (picture == null || _drawnScale <= 0f || _filled <= 0f) return;

            Rect box = rectTransform.rect;
            float pixel = ZoomAt(_drawnScale) / _drawnScale;
            Vector2 size = picture.rect.size;
            Vector4 whole = DataUtility.GetOuterUV(picture);
            Cut(_x, _u, box.xMin, Mathf.Round(box.width * _drawnScale) / _drawnScale, _corner.x * pixel, whole.x, whole.z, _corner.x / size.x);
            Cut(_y, _v, box.yMin, Mathf.Round(box.height * _drawnScale) / _drawnScale, _corner.y * pixel, whole.y, whole.w, _corner.y / size.y);
            float end = Mathf.Lerp(_x[0], _x[3], _filled);

            for (int column = 0; column < 3; column++)
            {
                float left = _x[column], right = _x[column + 1];
                if (right <= left || left >= end) continue;
                float shown = right <= end ? _u[column + 1] : Mathf.Lerp(_u[column], _u[column + 1], (end - left) / (right - left));
                right = Mathf.Min(right, end);
                for (int row = 0; row < 3; row++)
                {
                    if (_y[row + 1] <= _y[row]) continue;
                    int first = mesh.currentVertCount;
                    mesh.AddVert(new Vector3(left, _y[row]), color, new Vector2(_u[column], _v[row]));
                    mesh.AddVert(new Vector3(left, _y[row + 1]), color, new Vector2(_u[column], _v[row + 1]));
                    mesh.AddVert(new Vector3(right, _y[row + 1]), color, new Vector2(shown, _v[row + 1]));
                    mesh.AddVert(new Vector3(right, _y[row]), color, new Vector2(shown, _v[row]));
                    mesh.AddTriangle(first, first + 1, first + 2);
                    mesh.AddTriangle(first + 2, first + 3, first);
                }
            }
        }

        /// <summary>Splits one side into corner, middle and corner. Corners that don't both fit are squeezed.</summary>
        private static void Cut(float[] at, float[] uv, float start, float length, float corner, float uvStart, float uvEnd, float uvCorner)
        {
            corner = Mathf.Min(corner, length * 0.5f);
            at[0] = start;
            at[1] = start + corner;
            at[2] = start + length - corner;
            at[3] = start + length;
            uv[0] = uvStart;
            uv[1] = Mathf.Lerp(uvStart, uvEnd, uvCorner);
            uv[2] = Mathf.Lerp(uvStart, uvEnd, 1f - uvCorner);
            uv[3] = uvEnd;
        }
    }
}

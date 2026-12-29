using UnityEngine;
using UnityEngine.Sprites;
using UnityEngine.UI;

namespace DungeonCrawlers.Game
{
    /// <summary>Repeats a sprite over its rectangle, from the middle of the upper edge, with even pixels.</summary>
    public sealed class PixelTile : Image
    {
        private float _drawnScale;

        private float ScreenScale => canvas != null ? canvas.rootCanvas.scaleFactor : 1f;

        private void Update()
        {
            if (!Mathf.Approximately(_drawnScale, ScreenScale)) SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            _drawnScale = ScreenScale;
            Sprite picture = overrideSprite;
            if (picture == null || _drawnScale <= 0f) return;

            Rect box = rectTransform.rect;
            float pixel = PixelFrame.ZoomAt(_drawnScale) / _drawnScale;
            Vector2 tile = picture.rect.size * pixel;
            Vector4 whole = DataUtility.GetOuterUV(picture);
            float middle = box.center.x;
            int first = Mathf.FloorToInt((box.xMin - middle) / tile.x), last = Mathf.CeilToInt((box.xMax - middle) / tile.x);
            int rows = Mathf.CeilToInt(box.height / tile.y);
            for (int row = 0; row < rows; row++)
            for (int column = first; column < last; column++)
            {
                float left = middle + column * tile.x, top = box.yMax - row * tile.y;
                // The last row ends where the rectangle does.
                float bottom = Mathf.Max(top - tile.y, box.yMin), shown = Mathf.Lerp(whole.w, whole.y, (top - bottom) / tile.y);
                int start = mesh.currentVertCount;
                mesh.AddVert(new Vector3(left, bottom), color, new Vector2(whole.x, shown));
                mesh.AddVert(new Vector3(left, top), color, new Vector2(whole.x, whole.w));
                mesh.AddVert(new Vector3(left + tile.x, top), color, new Vector2(whole.z, whole.w));
                mesh.AddVert(new Vector3(left + tile.x, bottom), color, new Vector2(whole.z, shown));
                mesh.AddTriangle(start, start + 1, start + 2);
                mesh.AddTriangle(start + 2, start + 3, start);
            }
        }
    }
}

using UnityEngine;
using UnityEngine.UI;

namespace DungeonCrawlers.Game
{
    /// <summary>Fills the whole screen with a picture, also behind notches, and cuts off what doesn't fit.</summary>
    public sealed class CoverImage : RawImage
    {
        private Vector2 _drawnFor;

        private static Vector2 ScreenSize => new Vector2(Screen.width, Screen.height);

        private void Update()
        {
            if (_drawnFor != ScreenSize) SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            _drawnFor = ScreenSize;
            if (texture == null || canvas == null) return;

            // On an overlay canvas, positions are screen pixels.
            Vector2 low = rectTransform.InverseTransformPoint(Vector3.zero), high = rectTransform.InverseTransformPoint(_drawnFor);
            float picture = (float)texture.width / texture.height, screen = _drawnFor.x / _drawnFor.y;
            float width = Mathf.Min(1f, screen / picture), height = Mathf.Min(1f, picture / screen);
            float left = (1f - width) * 0.5f, bottom = (1f - height) * 0.5f;
            mesh.AddVert(new Vector3(low.x, low.y), color, new Vector2(left, bottom));
            mesh.AddVert(new Vector3(low.x, high.y), color, new Vector2(left, bottom + height));
            mesh.AddVert(new Vector3(high.x, high.y), color, new Vector2(left + width, bottom + height));
            mesh.AddVert(new Vector3(high.x, low.y), color, new Vector2(left + width, bottom));
            mesh.AddTriangle(0, 1, 2);
            mesh.AddTriangle(2, 3, 0);
        }
    }
}

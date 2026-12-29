using UnityEngine;
using UnityEngine.UI;

namespace DungeonCrawlers.Game
{
    /// <summary>Fills the whole screen with a picture, also behind notches, and cuts off what doesn't fit.</summary>
    public sealed class CoverImage : RawImage
    {
        private Vector2 _drawnFor;

        private static Vector2 ScreenSize => new Vector2(Screen.width, Screen.height);

        /// <summary>The part of the picture that fits, where the whole picture is 1 wide and 1 high.</summary>
        private Rect Shown
        {
            get
            {
                float picture = (float)texture.width / texture.height, screen = ScreenSize.x / ScreenSize.y;
                var size = new Vector2(Mathf.Min(1f, screen / picture), Mathf.Min(1f, picture / screen));
                // The middle, but on a squarish screen a little to the right of it, where the main menu's boss is.
                float cut = 1f - size.x, left = cut * (0.5f + 0.75f * Mathf.Max(0f, cut - 0.25f));
                return new Rect(new Vector2(left, (1f - size.y) * 0.5f), size);
            }
        }

        /// <summary>Screen pixels for each pixel of the picture.</summary>
        public float Zoom => ScreenSize.y / (texture.height * Shown.height);

        /// <summary>Where a pixel of the picture is on the screen, both counted from the bottom left.</summary>
        public Vector2 OnScreen(Vector2 pixel)
        {
            Rect shown = Shown;
            return new Vector2((pixel.x / texture.width - shown.x) / shown.width * ScreenSize.x,
                (pixel.y / texture.height - shown.y) / shown.height * ScreenSize.y);
        }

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
            Rect shown = Shown;
            mesh.AddVert(new Vector3(low.x, low.y), color, new Vector2(shown.xMin, shown.yMin));
            mesh.AddVert(new Vector3(low.x, high.y), color, new Vector2(shown.xMin, shown.yMax));
            mesh.AddVert(new Vector3(high.x, high.y), color, new Vector2(shown.xMax, shown.yMax));
            mesh.AddVert(new Vector3(high.x, low.y), color, new Vector2(shown.xMax, shown.yMin));
            mesh.AddTriangle(0, 1, 2);
            mesh.AddTriangle(2, 3, 0);
        }
    }
}

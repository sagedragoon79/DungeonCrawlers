using UnityEngine;

namespace DungeonCrawlers.Game
{
    /// <summary>
    /// A strip as high as the screen that starts at a certain place of a picture, so what is in it lies where the painter
    /// wanted it. It never starts closer to the edge than its margin.
    /// </summary>
    public sealed class PictureColumn : MonoBehaviour
    {
        private CoverImage _picture;
        private float _pixel;
        private float _margin;

        /// <param name="pixel">Counted from the left of the picture.</param>
        public void Begin(CoverImage picture, float pixel, float margin)
        {
            _picture = picture;
            _pixel = pixel;
            _margin = margin;
            var rect = (RectTransform)transform;
            rect.anchorMin = rect.pivot = Vector2.zero;
            rect.anchorMax = Vector2.up;
            rect.sizeDelta = new Vector2(400f, 0f);
            rect.anchoredPosition = new Vector2(margin, 0f);
        }

        private void LateUpdate()
        {
            var rect = (RectTransform)transform;
            var parent = (RectTransform)rect.parent;
            float left = parent.InverseTransformPoint(_picture.OnScreen(new Vector2(_pixel, 0f))).x - parent.rect.xMin;
            var place = new Vector2(Mathf.Max(_margin, left), 0f);
            if (rect.anchoredPosition != place) rect.anchoredPosition = place;
        }
    }
}

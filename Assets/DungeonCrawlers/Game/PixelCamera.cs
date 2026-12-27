using UnityEngine;

namespace DungeonCrawlers.Game
{
    /// <summary>
    /// Zooms so that every pixel of the art covers a whole number of screen pixels. Anything between would draw some
    /// pixels wider than others, which shows as shimmer when the camera moves.
    /// </summary>
    public static class PixelCamera
    {
        /// <summary>
        /// Art pixels that must fit along the short side of the screen: ten units. Phones, handhelds and monitors
        /// then all show between 10 and 13 units from top to bottom.
        /// </summary>
        private const int MinArtPixels = 10 * SpriteSheet.PixelsPerUnit;

        /// <summary>Screen pixels for each pixel of the art.</summary>
        private static int Zoom => Mathf.Max(1, Mathf.Min(Screen.width, Screen.height) / MinArtPixels);

        private static float ScreenPixelsPerUnit => Zoom * SpriteSheet.PixelsPerUnit;

        public static void Fit(Camera camera) => camera.orthographicSize = Screen.height * 0.5f / ScreenPixelsPerUnit;

        /// <summary>The nearest point where the art lines up with the screen's own pixels.</summary>
        public static Vector2 Snap(Vector2 position) => new Vector2(Snap(position.x, Screen.width), Snap(position.y, Screen.height));

        private static float Snap(float value, int screenSize)
        {
            // With an odd number of pixels the middle of the screen is the middle of a pixel.
            float offset = screenSize % 2 * 0.5f;
            return (Mathf.Round(value * ScreenPixelsPerUnit - offset) + offset) / ScreenPixelsPerUnit;
        }
    }
}

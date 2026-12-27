using System.Numerics;

namespace DungeonCrawlers.Game
{
    /// <summary>
    /// The on-screen stick: a base that appears under the thumb and follows it. All positions are in screen pixels.
    /// Has no Unity code, so the tests can run it.
    /// </summary>
    public struct ThumbStick
    {
        /// <summary>
        /// How close the middle of the base may come to a screen edge, in stick radii. It is more than 1 because
        /// a thumb is wide, so its reported position stops a little short of the edge.
        /// </summary>
        public const float EdgeMargin = 1.5f;

        public Vector2 Centre { get; private set; }

        /// <summary>Where the thumb is, kept inside the base.</summary>
        public Vector2 Knob { get; private set; }

        public void Press(Vector2 thumb, float radius, Vector2 screen)
        {
            Centre = KeepOffEdges(thumb, radius, screen);
            Knob = Centre + Limit(thumb - Centre, radius);
        }

        public void Drag(Vector2 thumb, float radius, Vector2 screen)
        {
            // The base follows a thumb that slides too far, so reversing direction is always quick.
            Vector2 follow = thumb - Limit(thumb - Centre, radius);
            Vector2 held = KeepOffEdges(follow, radius, screen);

            // Beside an edge the thumb stays out of reach. Following it at an angle would then slowly pull the
            // base level with a resting thumb and turn the party, so the other axis follows on its own.
            Vector2 reach = new Vector2(radius);
            Vector2 alone = Vector2.Clamp(Centre, thumb - reach, thumb + reach);
            if (held.X != follow.X) held.Y = alone.Y;
            else if (held.Y != follow.Y) held.X = alone.X;
            Centre = KeepOffEdges(held, radius, screen);
            Knob = Centre + Limit(thumb - Centre, radius);
        }

        private static Vector2 KeepOffEdges(Vector2 centre, float radius, Vector2 screen)
        {
            Vector2 margin = Vector2.Min(new Vector2(radius * EdgeMargin), screen / 2f);
            return Vector2.Clamp(centre, margin, screen - margin);
        }

        private static Vector2 Limit(Vector2 offset, float length) =>
            offset.Length() > length ? Vector2.Normalize(offset) * length : offset;
    }
}

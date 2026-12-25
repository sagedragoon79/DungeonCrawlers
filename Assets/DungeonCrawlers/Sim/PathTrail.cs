using System.Numerics;

namespace DungeonCrawlers.Sim
{
    /// <summary>Remembers where the party has walked so followers can retrace the path.</summary>
    internal sealed class PathTrail
    {
        private const float PointSpacing = 0.1f;

        private readonly Vector2[] _points;
        private int _newest;

        /// <param name="length">How far back along the path followers can be.</param>
        public PathTrail(Vector2 start, Vector2 behind, float length)
        {
            _points = new Vector2[(int)(length / PointSpacing) + 2];
            // Start with a straight path so followers have somewhere to stand before the first move.
            for (int i = 0; i < _points.Length; i++)
                _points[(_points.Length - i) % _points.Length] = start + behind * (i * PointSpacing);
        }

        public void Record(Vector2 position)
        {
            Vector2 last = _points[_newest];
            Vector2 offset = position - last;
            float distance = offset.Length();
            if (distance < PointSpacing) return;

            Vector2 direction = offset / distance;
            for (float along = PointSpacing; along <= distance; along += PointSpacing)
            {
                _newest = (_newest + 1) % _points.Length;
                _points[_newest] = last + direction * along;
            }
        }

        /// <summary>The point <paramref name="distance"/> back along the path from the leader.</summary>
        public Vector2 Sample(Vector2 leader, float distance)
        {
            float remaining = distance;
            Vector2 from = leader;
            for (int i = 0; i < _points.Length; i++)
            {
                Vector2 to = _points[(_newest - i + _points.Length) % _points.Length];
                float length = Vector2.Distance(from, to);
                if (length >= remaining && length > 0f) return Vector2.Lerp(from, to, remaining / length);
                remaining -= length;
                from = to;
            }

            return from;
        }
    }
}

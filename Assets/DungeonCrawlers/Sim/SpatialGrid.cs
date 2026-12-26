using System;
using System.Collections.Generic;
using System.Numerics;

namespace DungeonCrawlers.Sim
{
    /// <summary>Buckets enemies by position so nearby lookups do not scan the whole horde.</summary>
    internal sealed class SpatialGrid
    {
        private readonly float _cellSize;
        private readonly Vector2 _origin;
        private readonly int _columns;
        private readonly int _rows;
        private readonly int[] _heads;
        private int[] _next = new int[256];

        public SpatialGrid(Vector2 halfSize, float cellSize)
        {
            _cellSize = cellSize;
            _origin = -halfSize;
            _columns = (int)MathF.Ceiling(halfSize.X * 2f / cellSize) + 1;
            _rows = (int)MathF.Ceiling(halfSize.Y * 2f / cellSize) + 1;
            _heads = new int[_columns * _rows];
        }

        public void Rebuild(Enemy[] enemies, int count)
        {
            Array.Fill(_heads, -1);
            if (_next.Length < count) _next = new int[enemies.Length];

            for (int i = 0; i < count; i++)
            {
                int cell = Row(enemies[i].Position.Y) * _columns + Column(enemies[i].Position.X);
                _next[i] = _heads[cell];
                _heads[cell] = i;
            }
        }

        /// <summary>
        /// Fills <paramref name="results"/> with the index of every enemy whose cell touches the circle.
        /// Callers still check the exact distance.
        /// </summary>
        public void Query(Vector2 centre, float radius, List<int> results)
        {
            results.Clear();
            int minColumn = Column(centre.X - radius), maxColumn = Column(centre.X + radius);
            int minRow = Row(centre.Y - radius), maxRow = Row(centre.Y + radius);

            for (int row = minRow; row <= maxRow; row++)
            for (int column = minColumn; column <= maxColumn; column++)
            for (int i = _heads[row * _columns + column]; i >= 0; i = _next[i])
                results.Add(i);
        }

        private int Column(float x) => Math.Clamp((int)((x - _origin.X) / _cellSize), 0, _columns - 1);

        private int Row(float y) => Math.Clamp((int)((y - _origin.Y) / _cellSize), 0, _rows - 1);
    }
}

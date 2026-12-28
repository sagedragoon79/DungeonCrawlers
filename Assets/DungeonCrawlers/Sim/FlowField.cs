using System;
using System.Collections.Generic;
using System.Numerics;

namespace DungeonCrawlers.Sim
{
    /// <summary>The shortest ways from everywhere on a map to one place.</summary>
    internal sealed class FlowField
    {
        private const int Straight = 10;
        private const int Slanted = 14;

        /// <summary>Extra cost beside a wall, so that crowds and big bosses do not scrape along corners.</summary>
        private const int WallCost = 6;

        /// <summary>More than the dearest step, so a ring of lists is enough to walk outwards in order.</summary>
        private const int Buckets = 128;

        /// <summary>Walking around is worth it if that is shorter than waiting for a gate to rise.</summary>
        private const int GateCost = 90;

        /// <summary>How many cells ahead a walker looks for a straight line.</summary>
        private const int LookAhead = 5;

        private readonly DungeonMap _map;
        private readonly int[] _cost;
        private readonly int[] _next;
        private readonly List<int>[] _ring = new List<int>[Buckets];

        /// <summary>Every cell that can be reached, nearest first.</summary>
        private readonly List<int> _reached = new List<int>();
        private int _goalCell = -1;
        private int _version;

        public FlowField(DungeonMap map)
        {
            _map = map;
            _cost = new int[map.Width * map.Height];
            _next = new int[map.Width * map.Height];
            for (int i = 0; i < Buckets; i++) _ring[i] = new List<int>();
        }

        /// <summary>Cheap when neither the goal nor the map has changed.</summary>
        public void Lead(Vector2 goal)
        {
            int cell = _map.CellAt(goal);
            if (!_map.IsOpen(cell) || cell == _goalCell && _version == _map.Version) return;
            _goalCell = cell;
            _version = _map.Version;
            Array.Fill(_cost, int.MaxValue);
            _reached.Clear();
            _cost[cell] = 0;
            _next[cell] = cell;
            _ring[0].Add(cell);
            int waiting = 1;
            for (int cost = 0; waiting > 0; cost++)
            {
                List<int> bucket = _ring[cost % Buckets];
                for (int i = 0; i < bucket.Count; i++)
                {
                    int from = bucket[i];
                    waiting--;
                    // It may have been reached more cheaply since.
                    if (_cost[from] != cost) continue;
                    _reached.Add(from);
                    waiting += Spread(from, cost);
                }

                bucket.Clear();
            }
        }

        private int Spread(int from, int cost)
        {
            int added = 0, x = from % _map.Width, y = from / _map.Width;
            for (int dy = -1; dy <= 1; dy++)
            for (int dx = -1; dx <= 1; dx++)
            {
                if (dx == 0 && dy == 0 || !_map.IsFloor(x + dx, y + dy)) continue;
                bool slanted = dx != 0 && dy != 0;
                // Nobody squeezes past a corner.
                if (slanted && (!_map.IsFloor(x + dx, y) || !_map.IsFloor(x, y + dy))) continue;
                int to = from + dy * _map.Width + dx;
                int total = cost + (slanted ? Slanted : Straight) + (_map.Clearance(to) == 1 ? WallCost : 0) + (_map.IsBarred(to) ? GateCost : 0);
                if (total >= _cost[to]) continue;
                _cost[to] = total;
                _next[to] = from;
                _ring[total % Buckets].Add(to);
                added++;
            }

            return added;
        }

        /// <summary>Walking distance to the goal, or infinity where there is no way. A little too long beside walls.</summary>
        public float DistanceFrom(Vector2 position)
        {
            int cell = _map.CellAt(position);
            return cell < 0 || _cost[cell] == int.MaxValue ? float.PositiveInfinity : (float)_cost[cell] / Straight;
        }

        /// <summary>Which way to walk from here to get closer.</summary>
        /// <returns>Zero where there is no way, and at the goal.</returns>
        public Vector2 Toward(Vector2 position, float radius)
        {
            int cell = _map.CellAt(position);
            if (cell < 0 || _cost[cell] == int.MaxValue || cell == _goalCell) return Vector2.Zero;
            int step = _next[cell];
            Vector2 best = RoomFor(step, radius);
            for (int i = 1; i < LookAhead && step != _goalCell; i++)
            {
                step = _next[step];
                Vector2 further = RoomFor(step, radius);
                if (!_map.Fits(position, further, radius)) break;
                best = further;
            }

            Vector2 way = best - position;
            float length = way.Length();
            return length < 0.001f ? Vector2.Zero : way / length;
        }

        /// <summary>The middle of a cell, or as close to it as someone this big can stand.</summary>
        private Vector2 RoomFor(int cell, float radius) => _map.PushOutOfWalls(_map.CentreOf(cell), radius);

        /// <summary>
        /// The furthest place on the way from the goal to a target that can be seen from the goal. This is where someone
        /// at the goal has to walk first.
        /// </summary>
        public Vector2 FirstStop(Vector2 from, Vector2 target)
        {
            int cell = _map.CellAt(target);
            if (cell < 0 || _cost[cell] == int.MaxValue || _map.Fits(from, target, 0.9f)) return target;
            // Right behind a corner nothing further ahead can be seen. Then a few steps along the way have to do.
            Vector2 close = target;
            if (_map.Sees(from, target) && Vector2.DistanceSquared(from, target) < 4f) return target;
            while (cell != _goalCell)
            {
                cell = _next[cell];
                Vector2 stop = RoomFor(cell, 1f);
                if (Vector2.DistanceSquared(stop, from) < 1f) break;
                if (_map.Fits(from, stop, 0.9f)) return stop;
                close = stop;
            }

            return close;
        }

        /// <summary>A random cell between two walking distances, or -1 if there is none.</summary>
        public int Pick(float nearest, float furthest, SimRandom random)
        {
            int first = FirstBeyond(nearest * Straight), end = FirstBeyond(furthest * Straight);
            return end <= first ? -1 : _reached[first + (int)(random.Next() * (end - first))];
        }

        private int FirstBeyond(float cost)
        {
            int low = 0, high = _reached.Count;
            while (low < high)
            {
                int middle = (low + high) / 2;
                if (_cost[_reached[middle]] < cost) low = middle + 1;
                else high = middle;
            }

            return low;
        }
    }
}

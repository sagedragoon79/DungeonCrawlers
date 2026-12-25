using System;

namespace DungeonCrawlers.Game
{
    /// <summary>Frame times over the last couple of seconds.</summary>
    public sealed class FrameStats
    {
        private readonly float[] _samples = new float[120];
        private readonly float[] _sorted = new float[120];
        private int _count;
        private int _next;

        public float AverageMilliseconds { get; private set; }

        /// <summary>Only 1 frame in 20 is slower than this. Shows stutter that an average hides.</summary>
        public float SlowMilliseconds { get; private set; }

        public void Add(float seconds)
        {
            _samples[_next] = seconds * 1000f;
            _next = (_next + 1) % _samples.Length;
            if (_count < _samples.Length) _count++;
        }

        public void Refresh()
        {
            if (_count == 0) return;
            Array.Copy(_samples, _sorted, _count);
            Array.Sort(_sorted, 0, _count);
            float total = 0f;
            for (int i = 0; i < _count; i++) total += _sorted[i];
            AverageMilliseconds = total / _count;
            SlowMilliseconds = _sorted[(int)(_count * 0.95f)];
        }
    }
}

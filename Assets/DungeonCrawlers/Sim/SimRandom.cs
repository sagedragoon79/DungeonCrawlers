using System;

namespace DungeonCrawlers.Sim
{
    /// <summary>
    /// Small seeded generator (xorshift32). System.Random is avoided because its sequence is not
    /// guaranteed to match between .NET runtimes, and runs must replay identically from a seed.
    /// </summary>
    public sealed class SimRandom
    {
        private uint _state;

        public SimRandom(int seed)
        {
            // Spread nearby seeds apart; xorshift must never hold zero.
            uint mixed = unchecked((uint)seed * 2654435769u) ^ 0x9E3779B9u;
            _state = mixed == 0 ? 1u : mixed;
        }

        /// <summary>Returns a value in [0, 1).</summary>
        public float Next()
        {
            _state ^= _state << 13;
            _state ^= _state >> 17;
            _state ^= _state << 5;
            return (_state >> 8) * (1f / 16777216f);
        }

        public float Range(float min, float max) => min + (max - min) * Next();

        public float Angle() => Next() * MathF.PI * 2f;
    }
}

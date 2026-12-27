using System.Numerics;

namespace DungeonCrawlers.Sim
{
    /// <summary>
    /// A plate in the floor of a hallway. It goes off a moment after a hero steps on it, and does not care who stands
    /// there by then.
    /// </summary>
    public sealed class Trap
    {
        public readonly TrapKind Kind;
        public readonly Vector2 Position;

        /// <summary>The party knows about it.</summary>
        public bool IsFound { get; internal set; }

        /// <summary>It no longer goes off under heroes.</summary>
        public bool IsDisarmed { get; internal set; }

        /// <summary>Times it still goes off under a crowd of enemies, once a scout has rebuilt it.</summary>
        public int Charges { get; internal set; }

        /// <summary>From 0 to 1, when it is disarmed.</summary>
        public float Progress { get; internal set; }

        /// <summary>Seconds until it goes off, or 0.</summary>
        public float Warning { get; internal set; }

        /// <summary>Seconds until it can be set off again.</summary>
        internal float Rest;

        public Trap(TrapKind kind, Vector2 position)
        {
            Kind = kind;
            Position = position;
        }
    }
}

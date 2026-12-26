using System;
using System.Collections.Generic;
using System.Numerics;

namespace DungeonCrawlers.Sim
{
    /// <summary>How a hero makes a chest open sooner than waiting for the lock.</summary>
    public enum ChestHelp
    {
        None,

        /// <summary>Works on the lock all the time.</summary>
        Lockpick,

        /// <summary>One spell per chest that undoes much of the lock at once.</summary>
        Knock,

        /// <summary>A heavy blow every second.</summary>
        Smash,

        // These work like lockpicking, only slower.
        Pry,
        Roots,
        Imp
    }

    /// <summary>What lies on the floor for the party to pick up.</summary>
    public enum PickupType
    {
        Coins,

        /// <summary>Restores health to every standing hero.</summary>
        Potion,

        /// <summary>Everyone hits harder.</summary>
        Might,

        /// <summary>Everyone attacks and walks faster.</summary>
        Haste,

        /// <summary>Everyone takes less damage.</summary>
        Shield,

        /// <summary>Pulls in every experience gem in the room.</summary>
        Magnet,

        /// <summary>Signature abilities are ready again.</summary>
        Hourglass
    }

    public sealed class ChestStats
    {
        /// <summary>When it appears, in seconds since the start of the run.</summary>
        public float AppearsAt;

        /// <summary>Seconds to open with nobody who can help.</summary>
        public float LockSeconds;

        public int Coins;
        public int Boosts;
        public bool IsGolden;
    }

    public sealed class Chest
    {
        public readonly ChestStats Stats;
        public readonly Vector2 Position;

        /// <summary>Heroes who have started to help with this chest.</summary>
        internal readonly HashSet<int> Helpers = new HashSet<int>();

        /// <summary>Seconds of work done on the lock. It stays when the party walks away.</summary>
        internal float Work;

        internal float NextBlow;

        public Chest(ChestStats stats, Vector2 position)
        {
            Stats = stats;
            Position = position;
        }

        /// <summary>From 0 to 1, when it opens.</summary>
        public float Progress => MathF.Min(1f, Work / Stats.LockSeconds);

        public bool IsOpen { get; internal set; }
    }

    public struct Pickup
    {
        public PickupType Type;
        public Vector2 Position;
        public Vector2 PreviousPosition;

        /// <summary>Seconds until it disappears.</summary>
        public float Life;

        /// <summary>Once a pickup starts flying to the party it never lets go.</summary>
        public bool IsPulled;
    }
}

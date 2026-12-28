using System;
using System.Collections.Generic;
using System.Numerics;

namespace DungeonCrawlers.Sim
{
    /// <summary>How a hero makes a chest or cage open sooner than waiting for the lock.</summary>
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
        Imp,
        Spirits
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

    /// <summary>Opens after the party has stayed beside it for long enough.</summary>
    public abstract class Locked
    {
        public readonly Vector2 Position;
        private readonly float _lockSeconds;

        /// <summary>Heroes who have started to help with this lock.</summary>
        internal readonly HashSet<int> Helpers = new HashSet<int>();

        /// <summary>Seconds of work done on the lock. It stays when the party walks away.</summary>
        internal float Work;

        internal float NextBlow;

        protected Locked(Vector2 position, float lockSeconds)
        {
            Position = position;
            _lockSeconds = lockSeconds;
        }

        /// <summary>From 0 to 1, when it opens.</summary>
        public float Progress => MathF.Min(1f, Work / _lockSeconds);

        public bool IsOpen { get; internal set; }
    }

    /// <summary>What a chest hides besides its treasure.</summary>
    public enum ChestSecret
    {
        None,

        /// <summary>Goes off when the lock opens, unless the party notices and disarms it first.</summary>
        Trap,

        /// <summary>Not a chest at all. It bites when the lock is half open.</summary>
        Mimic
    }

    public sealed class Chest : Locked
    {
        public readonly ChestStats Stats;

        /// <summary>The player must not see this before the party finds out.</summary>
        public readonly ChestSecret Secret;

        /// <summary>The party knows about the trap, which has to be disarmed before anyone goes on with the lock.</summary>
        public bool TrapIsFound { get; internal set; }
        public bool TrapIsDisarmed { get; internal set; }

        /// <summary>From 0 to 1, when the trap is disarmed.</summary>
        public float DisarmProgress { get; internal set; }

        /// <summary>The trap is in the way of the lock.</summary>
        public bool HasKnownTrap => TrapIsFound && !TrapIsDisarmed;

        /// <summary>Seconds the party has had this chest in sight.</summary>
        internal float SeenFor;

        /// <summary>The enemy this turned into, or -1.</summary>
        internal int MimicId = -1;

        /// <summary>It showed its teeth and left its place.</summary>
        public bool IsAwake => MimicId >= 0;

        /// <summary>On the back of a goblin, or gone with it. Nobody can work on it any more.</summary>
        public bool IsStolen { get; internal set; }

        public Chest(ChestStats stats, Vector2 position, ChestSecret secret = ChestSecret.None) : base(position, stats.LockSeconds)
        {
            Stats = stats;
            Secret = secret;
        }
    }

    /// <summary>A hero waiting in a dungeon to be set free.</summary>
    public sealed class Captive
    {
        public readonly HeroClass Class;
        public readonly Race Race;

        public Captive(HeroClass heroClass, Race race)
        {
            Class = heroClass;
            Race = race;
        }

        public string Name => Race.NameFor(Class);
    }

    public sealed class Cage : Locked
    {
        public readonly Captive Captive;

        public Cage(Captive captive, Vector2 position, float lockSeconds) : base(position, lockSeconds) => Captive = captive;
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

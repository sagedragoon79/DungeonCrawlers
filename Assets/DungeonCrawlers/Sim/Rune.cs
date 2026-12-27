using System;
using System.Collections.Generic;
using System.Linq;

namespace DungeonCrawlers.Sim
{
    public enum RuneKind
    {
        Bone,
        Webs,
        Embers,
        Leeches,
        Echoes,
        Reaping
    }

    /// <summary>
    /// Changes what a weapon does every few seconds. Bosses drop the stones and the blacksmith carves them into one
    /// hero's weapon. Because it goes by time, a rune does as much for a slow weapon as for a fast one.
    /// </summary>
    public sealed class Rune
    {
        public const int MaxRank = 3;

        /// <summary>A weapon holds one rune, and one more from each of these ranks on.</summary>
        private static readonly int[] SocketRanks = { 4, 8 };

        private static readonly int[] Costs = { 400, 1600, 6400 };

        public readonly RuneKind Kind;

        /// <summary>Written to save files, so it must never change.</summary>
        public readonly string Id;
        public readonly string Name;

        /// <summary>What an attack does, such as "sets the crowd on fire".</summary>
        private readonly string _effect;
        private readonly float[] _seconds;

        private Rune(RuneKind kind, string id, string name, string effect, params float[] seconds)
        {
            Kind = kind;
            Id = id;
            Name = name;
            _effect = effect;
            _seconds = seconds;
        }

        /// <summary>Gold to carve the next rank.</summary>
        public static int CostAfter(int rank) => Costs[Math.Min(rank, MaxRank - 1)];

        /// <summary>Stones of this rune to carve the next rank.</summary>
        public static int StonesAfter(int rank) => rank + 1;

        public static int SocketsFor(int weaponRank) => 1 + SocketRanks.Count(r => weaponRank >= r);

        /// <returns>The weapon rank that brings another socket, or 0 when there are no more.</returns>
        public static int NextSocketAt(int weaponRank) => SocketRanks.FirstOrDefault(r => weaponRank < r);

        /// <summary>Time from one use to the next.</summary>
        public float SecondsAt(int rank) => _seconds[Math.Clamp(rank, 1, MaxRank) - 1];

        public string Describe(int rank) =>
            $"Every {Number(SecondsAt(rank))}s an attack {_effect}" + (rank < 1 || rank >= MaxRank ? "" : $", next {Number(SecondsAt(rank + 1))}s");

        private static string Number(float seconds) => seconds.ToString("0.#", System.Globalization.CultureInfo.InvariantCulture);

        /// <summary>
        /// In the order of <see cref="RuneKind"/>. The first five belong to the bosses in the order of
        /// <see cref="DungeonKind"/>, and the last to the Gravewarden.
        /// </summary>
        public static readonly IReadOnlyList<Rune> All = new[]
        {
            new Rune(RuneKind.Bone, "bone", "Rune of Bone", "bursts into bone shards", 6f, 4.5f, 3f),
            new Rune(RuneKind.Webs, "webs", "Rune of Webs", "traps the crowd in webs", 8f, 6f, 4f),
            new Rune(RuneKind.Embers, "embers", "Rune of Embers", "sets the crowd on fire", 6f, 4.5f, 3f),
            new Rune(RuneKind.Leeches, "leeches", "Rune of Leeches", "heals the most hurt hero", 8f, 6f, 4f),
            new Rune(RuneKind.Echoes, "echoes", "Rune of Echoes", "strikes a second time", 7f, 5.5f, 4f),
            new Rune(RuneKind.Reaping, "reaping", "Rune of Reaping", "cuts deep into the weak", 6f, 4.5f, 3f)
        };

        public static Rune OfBoss(Dungeon dungeon) => All[(int)dungeon.Kind];
        public static Rune OfGravewarden => All[(int)RuneKind.Reaping];

        /// <returns>Null for an unknown id.</returns>
        public static Rune Find(string id) => All.FirstOrDefault(r => r.Id == id);
    }

    /// <summary>A rune in the weapon of a hero during a run.</summary>
    public sealed class WeaponRune
    {
        public readonly Rune Rune;
        public readonly int Rank;

        /// <summary>Seconds until the next attack sets it off.</summary>
        public float Wait { get; internal set; }

        public WeaponRune(Rune rune, int rank)
        {
            Rune = rune;
            Rank = rank;
        }
    }
}

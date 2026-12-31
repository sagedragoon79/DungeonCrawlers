using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace DungeonCrawlers.Sim
{
    /// <summary>Something out of the ordinary that happens in a run. The first depth has one, the others one or two.</summary>
    public enum SurpriseKind
    {
        /// <summary>A goblin runs off with a chest.</summary>
        TreasureGoblin,

        /// <summary>The dead leave souls that rise as Wraiths, unless the party lays them to rest first.</summary>
        RestlessSouls,

        /// <summary>A weak spot in the wall hides a vault.</summary>
        CrackedWall,

        /// <summary>One hero carries a torch through the dark, where enemies are stronger but carry more.</summary>
        LightsOut,

        /// <summary>A party that fights well wakes the dungeon, which sends champions with treasure.</summary>
        WakingDungeon
    }

    public static class Surprise
    {
        public static readonly IReadOnlyList<SurpriseKind> All = (SurpriseKind[])Enum.GetValues(typeof(SurpriseKind));

        /// <summary>One for the first depth, where everything is new. One or two for the others.</summary>
        /// <param name="hasChests">False leaves out the vault, which has nothing else to offer.</param>
        public static SurpriseKind[] Draw(int depth, SimRandom random, bool hasChests = true)
        {
            int count = depth > 1 && random.Next() < 0.6f ? 2 : 1;
            List<SurpriseKind> left = All.Where(k => hasChests || k != SurpriseKind.CrackedWall).ToList();
            var drawn = new SurpriseKind[count];
            for (int i = 0; i < count; i++)
            {
                int pick = (int)(random.Next() * left.Count);
                drawn[i] = left[pick];
                left.RemoveAt(pick);
            }

            return drawn;
        }
    }

    /// <summary>What an enemy left behind. It rises as a Wraith when its time is up.</summary>
    public struct Soul
    {
        public Vector2 Position;
        public float Life;
    }

    /// <summary>A weak spot in the left or right wall. Behind it lies a vault.</summary>
    public sealed class CrackedWall : Locked
    {
        /// <summary>-1 for the left wall, 1 for the right one.</summary>
        public readonly float Side;

        /// <summary>The party has heard that nobody there can break it, and has not left since.</summary>
        internal bool HasRefused;

        public CrackedWall(Vector2 position, float side, float seconds) : base(position, seconds) => Side = side;
    }
}

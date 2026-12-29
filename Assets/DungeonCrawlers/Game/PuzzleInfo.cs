using DungeonCrawlers.Sim;
using UnityEngine;

namespace DungeonCrawlers.Game
{
    /// <summary>How puzzles are announced and coloured on screen.</summary>
    public static class PuzzleInfo
    {
        public static readonly Color Main = new Color(0.78f, 0.55f, 1f);
        public static readonly Color Light = new Color(1f, 0.92f, 0.45f);

        /// <summary>Those of the signs on the singing stones.</summary>
        public static readonly Color[] Stones =
        {
            new Color(1f, 0.4f, 0.42f), new Color(1f, 0.65f, 0.2f), new Color(0.5f, 0.95f, 0.4f), new Color(0.35f, 0.75f, 1f), new Color(0.95f, 0.55f, 0.85f)
        };

        /// <summary>For the banner, which has room for about 46 letters.</summary>
        public static string Introduce(PuzzleKind kind)
        {
            switch (kind)
            {
                case PuzzleKind.Plates: return "Four plates! Which formation fits on them?";
                case PuzzleKind.Stones: return "Singing stones! Step on the slab and listen.";
                case PuzzleKind.Mirrors: return "Follow the light! Mirrors lead to a crystal.";
                default: return "A stone face! It has a riddle for you.";
            }
        }

        /// <summary>What the hero says who makes it easier.</summary>
        public static string Offer(PuzzleKind kind)
        {
            switch (kind)
            {
                case PuzzleKind.Plates: return "Breathe. Stand still.";
                case PuzzleKind.Stones: return "That one is next!";
                default: return "Let me push!";
            }
        }

        public static string Mistake(PuzzleKind kind, int left)
        {
            if (kind == PuzzleKind.Riddle) return "Wrong! The face falls silent";
            return left == 0 ? "Wrong! The stones fall silent" : left == 1 ? "Wrong! One more and it is over" : "Wrong! Listen again";
        }
    }
}

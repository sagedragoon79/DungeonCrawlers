using System.Collections.Generic;
using System.Linq;
using DungeonCrawlers.Sim;
using UnityEngine;

namespace DungeonCrawlers.Game
{
    /// <summary>How omens, patron gods and oaths are named and coloured on screen.</summary>
    public static class RuleInfo
    {
        private static readonly Color Fate = new Color(0.85f, 0.65f, 1f);
        private static readonly Color Wax = new Color(1f, 0.55f, 0.5f);

        public static Color ColorOf(RunRule rule)
        {
            if (rule == RunRule.War) return new Color(1f, 0.5f, 0.4f);
            if (rule == RunRule.Trickster) return new Color(0.4f, 0.85f, 1f);
            if (rule == RunRule.Grave) return new Color(0.55f, 0.92f, 0.5f);
            return rule.Kind == RunRuleKind.Omen ? Fate : Wax;
        }

        /// <summary>What the oaths pay, such as "+110% gold, +1 rune stone from every boss".</summary>
        public static string DescribeReward(int reward)
        {
            int stones = reward / SimConfig.RewardPerRuneStone;
            string gold = $"+{reward}% gold";
            return stones == 0 ? gold : $"{gold}, +{stones} rune {(stones == 1 ? "stone" : "stones")} from every boss";
        }

        /// <summary>A short line for the start of a run.</summary>
        public static string Announce(CombatSim sim)
        {
            List<string> parts = sim.Rules.Where(r => r.Kind != RunRuleKind.Oath).Select(r => r.Name).ToList();
            int oaths = sim.Rules.Count(r => r.Kind == RunRuleKind.Oath);
            if (oaths > 0) parts.Add($"{CountOaths(oaths)}, +{sim.Config.OathReward}% gold");
            return string.Join("   ", parts);
        }

        /// <summary>One line for the pause menu. Empty for a run without rules.</summary>
        public static string Summary(CombatSim sim)
        {
            var parts = new List<string>();
            foreach (RunRule rule in sim.Rules)
                if (rule.Kind == RunRuleKind.Omen) parts.Add(rule.Name);
            if (sim.Patron != null)
            {
                string[] cards = PatronCard.Of(sim.Patron).Where(c => sim.LevelOf(c) > 0).Select(c => $"{c.Name} {sim.LevelOf(c)}").ToArray();
                parts.Add(cards.Length == 0 ? sim.Patron.Name : $"{sim.Patron.Name}: {string.Join(", ", cards)}");
            }

            int oaths = sim.Rules.Count(r => r.Kind == RunRuleKind.Oath);
            if (oaths > 0) parts.Add(CountOaths(oaths));
            return string.Join("     ", parts);
        }

        public static string CountOaths(int oaths) => oaths == 1 ? "1 oath" : $"{oaths} oaths";
    }
}

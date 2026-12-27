using System.Collections.Generic;
using System.Linq;
using DungeonCrawlers.Sim;
using UnityEngine;

namespace DungeonCrawlers.Game
{
    /// <summary>How shrines, blessings and curses are named and coloured on screen.</summary>
    public static class ShrineInfo
    {
        private static readonly Color Holy = new Color(0.65f, 0.95f, 1f);
        private static readonly Color Cursed = new Color(0.8f, 0.5f, 1f);

        public static Color ColorOf(ShrineKind kind) => kind == ShrineKind.Altar ? Holy : Cursed;

        public static Color ColorOf(BlessingKind kind)
        {
            switch (kind)
            {
                case BlessingKind.War: return TreasureInfo.ColorOf(PickupType.Might);
                case BlessingKind.Swiftness: return TreasureInfo.ColorOf(PickupType.Haste);
                case BlessingKind.Stone: return TreasureInfo.ColorOf(PickupType.Shield);
                case BlessingKind.Life: return TreasureInfo.ColorOf(PickupType.Magnet);
                case BlessingKind.Renewal: return TreasureInfo.ColorOf(PickupType.Potion);
                case BlessingKind.Insight: return TreasureInfo.ColorOf(PickupType.Hourglass);
                default: return Holy;
            }
        }

        public static string Announce(ShrineKind kind) =>
            kind == ShrineKind.Altar ? "An altar offers a blessing!" : "A cursed idol offers its gold!";

        public static string Describe(int gold, int curses, SimConfig config)
        {
            string pay = $"+{Mathf.RoundToInt(gold * config.GoldScale):N0} gold.";
            return curses == 0 ? $"{pay} Your enemies stay as they are."
                : $"{pay} Until the run ends, enemies have {Percent(config.CurseEnemyHealth * curses)} more health and deal {Percent(config.CurseEnemyDamage * curses)} more damage.";
        }

        public static string CountCurses(int curses) => curses == 0 ? "No curse" : curses == 1 ? "1 curse" : $"{curses} curses";

        /// <summary>One line about what the party carries from shrines. Empty if that is nothing.</summary>
        public static string Summary(CombatSim sim)
        {
            var parts = new List<string>();
            if (sim.Blessings.Count > 0) parts.Add("Blessing of " + UiKit.ListOf(sim.Blessings.Select(b => b.Name).ToArray()));
            if (sim.Curses > 0) parts.Add(CountCurses(sim.Curses));
            return string.Join("     ", parts);
        }

        private static string Percent(float share) => $"{Mathf.RoundToInt(share * 100f)}%";
    }
}

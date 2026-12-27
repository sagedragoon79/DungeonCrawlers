using DungeonCrawlers.Sim;
using UnityEngine;

namespace DungeonCrawlers.Game
{
    /// <summary>How chests and pickups are named and coloured on screen.</summary>
    public static class TreasureInfo
    {
        public static Color ColorOf(PickupType type)
        {
            switch (type)
            {
                case PickupType.Potion: return new Color(0.45f, 1f, 0.5f);
                case PickupType.Might: return new Color(1f, 0.4f, 0.3f);
                case PickupType.Haste: return new Color(1f, 0.95f, 0.4f);
                case PickupType.Shield: return new Color(0.4f, 0.7f, 1f);
                case PickupType.Magnet: return new Color(1f, 0.45f, 0.75f);
                case PickupType.Hourglass: return new Color(0.75f, 0.6f, 1f);
                default: return UiKit.Gold;
            }
        }

        /// <summary>Tells the player what a pickup just did.</summary>
        public static string Describe(PickupType type, SimConfig config)
        {
            switch (type)
            {
                case PickupType.Potion: return "Potion: party healed";
                case PickupType.Might: return $"Might: {Percent(config.MightDamage - 1f)} more damage";
                case PickupType.Haste: return "Haste: faster attacks and steps";
                case PickupType.Shield: return $"Shield: {Percent(1f - config.ShieldDamageTaken)} less damage taken";
                case PickupType.Magnet: return "Magnet: all gems";
                case PickupType.Hourglass: return "Hourglass: abilities ready";
                default: return $"+{Mathf.RoundToInt(config.CoinGold * config.GoldScale)} gold";
            }
        }

        /// <summary>What a hero says when they start on a chest.</summary>
        public static string Describe(ChestHelp help)
        {
            switch (help)
            {
                case ChestHelp.Lockpick: return "Picking the lock";
                case ChestHelp.Knock: return "Knock!";
                case ChestHelp.Smash: return "Smash!";
                case ChestHelp.Pry: return "Prying it open";
                case ChestHelp.Roots: return "Roots, open it!";
                case ChestHelp.Imp: return "Imp, open it!";
                case ChestHelp.Spirits: return "Spirits, open it!";
                default: return "";
            }
        }

        private static string Percent(float share) => $"{Mathf.RoundToInt(share * 100f)}%";
    }
}

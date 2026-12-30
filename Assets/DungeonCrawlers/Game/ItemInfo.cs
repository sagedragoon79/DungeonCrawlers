using System;
using System.Collections.Generic;
using System.Linq;
using DungeonCrawlers.Sim;
using UnityEngine;

namespace DungeonCrawlers.Game
{
    /// <summary>How items are coloured and explained on screen.</summary>
    public static class ItemInfo
    {
        public static Color ColorOf(Rarity rarity)
        {
            switch (rarity)
            {
                case Rarity.Common: return Color.white;
                case Rarity.Magic: return new Color(0.5f, 0.72f, 1f);
                case Rarity.Rare: return new Color(1f, 0.92f, 0.35f);
                case Rarity.Set: return new Color(0.76f, 0.5f, 1f);
                default: return new Color(1f, 0.58f, 0.2f);
            }
        }

        /// <summary>Such as "Rare bow, level 12".</summary>
        public static string Describe(Item item) => $"{item.Quality} {(item.Kind.IsTwoHanded ? "two-handed " : "")}{item.Kind.Name.ToLowerInvariant()}, level {item.Level}";

        /// <summary>A place on a hero, in short.</summary>
        public static string NameOf(ItemSlot place)
        {
            switch (place)
            {
                case ItemSlot.Back: return "Cloak";
                case ItemSlot.SecondCharm: return "Charm";
                default: return place.ToString();
            }
        }

        /// <summary>What goes there.</summary>
        public static string PluralOf(ItemSlot place)
        {
            switch (place)
            {
                case ItemSlot.Chest: return "Chest pieces";
                case ItemSlot.Legs: return "Leg pieces";
                case ItemSlot.Gloves:
                case ItemSlot.Boots: return place.ToString();
                case ItemSlot.Charm:
                case ItemSlot.SecondCharm: return "Rings and charms";
                default: return NameOf(place) + "s";
            }
        }

        /// <summary>What a Loaded Die does on this floor.</summary>
        public static string Describe(DieFace face, float size, SimConfig config)
        {
            switch (face)
            {
                case DieFace.Damage: return $"damage +{size * 100f:0}%";
                case DieFace.Speed: return $"attack speed +{size * 100f:0}%";
                case DieFace.Crits: return $"critical hit chance +{size * config.DieCritShare * 100f:0}%";
                default: return $"damage taken -{size * config.DieGuardShare * 100f:0}%";
            }
        }

        /// <summary>One line with the loot of a run. Empty if there is none.</summary>
        public static string Summary(IReadOnlyList<Item> items)
        {
            if (items.Count == 0) return "";
            string[] counts = items.GroupBy(i => i.Quality).OrderByDescending(g => g.Key).Select(g => $"{g.Count()} {g.Key.ToString().ToLowerInvariant()}").ToArray();
            string[] legends = items.Where(i => i.Quality >= Rarity.Legendary).Select(i => i.Name).Distinct().ToArray();
            return $"Loot: {UiKit.ListOf(counts)}" + (legends.Length == 0 || legends.Length > 3 ? "" : $" ({string.Join(", ", legends)})");
        }

        /// <summary>How much better an item is than the one in its place, for a hero.</summary>
        public static string Compare(float gain) => Math.Abs(gain) < 0.5f ? "same" : gain > 0f ? $"+{gain:0}" : $"-{-gain:0}";
    }
}

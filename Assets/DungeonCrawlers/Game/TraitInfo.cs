using System.Linq;
using DungeonCrawlers.Sim;
using UnityEngine;

namespace DungeonCrawlers.Game
{
    /// <summary>How party traits are coloured and explained on screen.</summary>
    public static class TraitInfo
    {
        /// <summary>What a Human brings while there is nothing to adapt to.</summary>
        public const string Adapts = "Any";

        public static Color ColorOf(PartyTraitKind kind)
        {
            switch (kind)
            {
                case PartyTraitKind.Martial: return new Color(1f, 0.6f, 0.45f);
                case PartyTraitKind.Holy: return new Color(1f, 0.93f, 0.6f);
                case PartyTraitKind.Arcane: return new Color(0.5f, 0.85f, 1f);
                case PartyTraitKind.Wild: return new Color(0.6f, 0.95f, 0.5f);
                case PartyTraitKind.Shadow: return new Color(0.88f, 0.68f, 1f);
                case PartyTraitKind.MotleyCrew: return new Color(1f, 0.75f, 0.9f);
                case PartyTraitKind.PartnersInCrime: return new Color(1f, 0.85f, 0.4f);
                default: return new Color(0.75f, 0.82f, 0.95f);
            }
        }

        /// <summary>Who switches a trait on.</summary>
        public static string Needs(PartyTrait trait)
        {
            if (trait.IsPairing) return $"{trait.Classes[0]} and {trait.Classes[1]}";
            if (!trait.IsShared) return "Four different classes and four different races";
            return string.Join(", ", trait.Classes.Select(c => c.ToString()).Concat(trait.Races.Select(r => r.Name)));
        }

        /// <summary>One line that names every trait of a party.</summary>
        public static string List(PartyTraits traits) => traits.Active.Count == 0
            ? "Party traits: none yet. Any two heroes who share a trait switch it on."
            : "Party traits: " + string.Join(", ", traits.Active.Select(Coloured));

        private static string Coloured(PartyTrait trait) =>
            $"<color=#{ColorUtility.ToHtmlStringRGB(ColorOf(trait.Kind))}>{trait.Name}</color>";
    }
}

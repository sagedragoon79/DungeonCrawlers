using DungeonCrawlers.Sim;
using UnityEngine;

namespace DungeonCrawlers.Game
{
    /// <summary>How each class is named, coloured and explained on screen.</summary>
    public readonly struct HeroInfo
    {
        public readonly Color Color;
        public readonly string Signature;
        public readonly string Summary;

        private HeroInfo(Color color, string signature, string summary)
        {
            Color = color;
            Signature = signature;
            Summary = summary;
        }

        private static readonly HeroInfo Knight = new HeroInfo(new Color(0.35f, 0.6f, 1f), "Taunt",
            "Sweeps a sword up close.\n\nTaunt makes enemies rush the Knight and blocks most damage. Hits shatter frozen enemies.");

        private static readonly HeroInfo Ranger = new HeroInfo(new Color(0.4f, 0.9f, 0.45f), "Volley",
            "Shoots piercing arrows from afar.\n\nVolley rains arrows and marks enemies to take more damage.");

        private static readonly HeroInfo Wizard = new HeroInfo(new Color(0.8f, 0.5f, 1f), "Frost Nova",
            "Throws firebolts that explode and burn.\n\nFrost Nova freezes the biggest group in range.");

        private static readonly HeroInfo Cleric = new HeroInfo(new Color(1f, 0.85f, 0.4f), "Sanctuary",
            "Heals the party and burns the undead.\n\nSanctuary heals inside it. Burning enemies that die there heal more.");

        /// <summary>Tells the player what a signature ability just achieved.</summary>
        public static string SignatureResult(Hero hero)
        {
            int total = (int)System.Math.Round(hero.SignatureTotal);
            switch (hero.Class)
            {
                case HeroClass.Knight: return $"Taunt blocked {total}";
                case HeroClass.Ranger: return $"Volley dealt {total}";
                case HeroClass.Wizard: return $"Frost Nova froze {total}";
                default: return $"Sanctuary healed {total}";
            }
        }

        public static HeroInfo For(HeroClass heroClass)
        {
            switch (heroClass)
            {
                case HeroClass.Knight: return Knight;
                case HeroClass.Ranger: return Ranger;
                case HeroClass.Wizard: return Wizard;
                default: return Cleric;
            }
        }
    }
}

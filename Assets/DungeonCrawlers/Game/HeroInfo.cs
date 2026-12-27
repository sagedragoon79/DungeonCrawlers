using DungeonCrawlers.Sim;
using UnityEngine;

namespace DungeonCrawlers.Game
{
    /// <summary>How each class is named, coloured and explained on screen.</summary>
    public readonly struct HeroInfo
    {
        public readonly Color Color;
        public readonly string Summary;

        private HeroInfo(Color color, string summary)
        {
            Color = color;
            Summary = summary;
        }

        /// <summary>Indexed by <see cref="HeroClass"/>.</summary>
        private static readonly HeroInfo[] All =
        {
            new HeroInfo(new Color(0.35f, 0.6f, 1f),
                "Holy sword sweeps. Lays on hands to heal badly hurt heroes, and revives 25% faster.\n\nTaunt makes enemies rush in and blocks most damage. Hits shatter frozen enemies."),
            new HeroInfo(new Color(0.4f, 0.9f, 0.45f),
                "Shoots piercing arrows from afar.\n\nVolley rains arrows and marks enemies to take more damage."),
            new HeroInfo(new Color(0.3f, 0.85f, 0.95f),
                "Throws burning firebolts. An Arcane Nova strikes enemies that come too close.\n\nIce Storm hurts and slows the biggest group in range."),
            new HeroInfo(new Color(1f, 0.85f, 0.4f),
                "Heals the party, burns the undead and revives 50% faster.\n\nSanctuary heals inside it. Burning enemies that die there heal more."),
            new HeroInfo(new Color(0.75f, 0.78f, 0.88f),
                "Throws fast daggers that often hit critically.\n\nShadow Strike chains six heavy hits through a tight group or a single boss."),
            new HeroInfo(new Color(0.7f, 0.8f, 0.25f),
                "Thorn patches slow and hurt. Healing blooms mend the whole party when it is hurt.\n\nEntangle roots a whole crowd to the spot."),
            new HeroInfo(new Color(0.95f, 0.35f, 0.75f),
                "Curses enemies, who burst when they die. Strong against brutes and bosses.\n\nSoul Drain turns a crowd's life into healing."),
            new HeroInfo(new Color(1f, 0.42f, 0.3f),
                "Spins a great axe and hits harder when wounded.\n\nLeap crashes into the biggest crowd and heals for each hit."),
            new HeroInfo(new Color(1f, 0.65f, 0.3f),
                "Fights with a spear up close and throws more at the rest.\n\nRally makes the whole party attack faster."),
            new HeroInfo(new Color(0.8f, 0.5f, 1f),
                "Music that jumps between enemies. The party attacks 10% faster.\n\nEncore heals the whole party and brings everyone else's abilities back 5 seconds sooner."),
            new HeroInfo(new Color(0.25f, 0.8f, 0.7f),
                "Calls lightning that jumps between enemies, and revives 25% faster.\n\nSpirit Totem heals the whole party and strikes enemies around it.")
        };

        /// <summary>A prestige class can bring another ability than the one its class starts with.</summary>
        public static string NameOf(Signature signature)
        {
            switch (signature)
            {
                case Signature.ShadowStrike: return "Shadow Strike";
                case Signature.SoulDrain: return "Soul Drain";
                case Signature.IceStorm: return "Ice Storm";
                case Signature.TimeStop: return "Time Stop";
                case Signature.ShieldWall: return "Shield Wall";
                case Signature.SpiritTotem: return "Spirit Totem";
                default: return signature.ToString();
            }
        }

        private static string NameOf(NovaStyle nova) =>
            nova == NovaStyle.Flame ? "Flame Wave" : nova == NovaStyle.Frost ? "Frost Nova" : "Arcane Nova";

        private static string NameOf(ShotStyle shot) => shot == ShotStyle.Missile ? "Magic Missile" : shot.ToString();

        /// <summary>What a card does, with the names of the spells this hero really has.</summary>
        public static string Describe(Upgrade upgrade, HeroStats stats)
        {
            HeroStats plain = BaseStats.StatsFor(upgrade.Class);
            return upgrade.DescriptionFor(stats).Replace(NameOf(plain.Signature), NameOf(stats.Signature))
                .Replace(NameOf(plain.Shot), NameOf(stats.Shot)).Replace(NameOf(plain.Nova), NameOf(stats.Nova));
        }

        private static readonly SimConfig BaseStats = new SimConfig();

        /// <summary>Tells the player what a signature ability just achieved.</summary>
        public static string SignatureResult(Hero hero)
        {
            int total = (int)System.Math.Round(hero.SignatureTotal);
            switch (hero.Stats.Signature)
            {
                case Signature.Taunt:
                case Signature.Roar:
                case Signature.ShieldWall: return $"Blocked {total}";
                case Signature.TimeStop: return $"Stopped {total}";
                case Signature.Blizzard: return $"Froze {total}";
                case Signature.Sanctuary:
                case Signature.SpiritTotem: return $"Healed {total}";
                case Signature.Rally: return $"+{total} damage";
                case Signature.Encore: return hero.EncoreHealed >= 1f ? $"Healed {System.Math.Round(hero.EncoreHealed)}" : $"Saved {total}s";
                default: return $"Dealt {total}";
            }
        }

        /// <summary>Such as "Pip the Halfling Rogue".</summary>
        public static string Introduce(Captive captive) => $"{captive.Name} the {captive.Race.Name} {captive.Class}";

        public static HeroInfo For(HeroClass heroClass) => All[(int)heroClass];
    }
}

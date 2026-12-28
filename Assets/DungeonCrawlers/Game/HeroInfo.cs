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
                "Holy sword sweeps, and Lay on Hands for badly hurt heroes. Revives 25% faster.\n\nTaunt makes enemies rush in and blocks most damage. Hits shatter frozen enemies."),
            new HeroInfo(new Color(0.4f, 0.9f, 0.45f),
                "Shoots piercing arrows from afar. Caltrops slow enemies that come close. Spots traps and secrets.\n\nVolley rains arrows and marks enemies to take more damage."),
            new HeroInfo(new Color(0.3f, 0.85f, 0.95f),
                "Throws burning firebolts. An Arcane Nova strikes enemies that come too close.\n\nIce Storm hurts and slows the biggest group in range."),
            new HeroInfo(new Color(1f, 0.85f, 0.4f),
                "Pulses heal heroes and burn the undead. A Prayer mends the badly hurt. Revives 50% faster.\n\nSanctuary heals inside it. Burning enemies that die there heal more."),
            new HeroInfo(new Color(0.75f, 0.78f, 0.88f),
                "Throws fast daggers that often hit critically. A Smoke Bomb blinds enemies that come close. Spots traps and secrets.\n\nShadow Strike chains six heavy hits through a tight group or a single boss."),
            new HeroInfo(new Color(0.7f, 0.8f, 0.25f),
                "Thorn patches slow and hurt. A Healing Bloom mends the whole party when it is hurt.\n\nEntangle roots a whole crowd to the spot."),
            new HeroInfo(new Color(0.95f, 0.35f, 0.75f),
                "Curses enemies, who burst when they die. Dread weakens those who come close.\n\nSoul Drain turns a crowd's life into healing."),
            new HeroInfo(new Color(1f, 0.42f, 0.3f),
                "Spins a great axe and hits harder when wounded. A Ground Stomp slows enemies around.\n\nLeap crashes into the biggest crowd and heals for each hit."),
            new HeroInfo(new Color(1f, 0.65f, 0.3f),
                "Fights with a spear up close and throws more at the rest. Parry pushes a crowd back.\n\nRally makes the whole party attack faster."),
            new HeroInfo(new Color(0.8f, 0.5f, 1f),
                "Music that jumps between enemies. A Soothing Song heals the whole party when it is hurt. Spots traps and secrets.\n\nEncore brings everyone else's abilities back 5 seconds sooner. The party attacks 10% faster."),
            new HeroInfo(new Color(0.25f, 0.8f, 0.7f),
                "Calls lightning that jumps between enemies. A Thunder Ward shocks those who come close.\n\nSpirit Totem heals the whole party and strikes enemies around it.")
        };

        /// <summary>A prestige class can bring another ability than the one its class starts with.</summary>
        public static string NameOfButton(HeroStats stats) => stats.SignatureName ?? Spell(stats.Signature.ToString());

        public static string NameOfAuto(HeroStats stats) => stats.AutoName ?? Spell(stats.Auto.ToString());

        private static string NameOf(ShotStyle shot) => shot == ShotStyle.Missile ? "Magic Missile" : Spell(shot.ToString());

        /// <summary>The name in the code as people write it: "CallOfThePack" becomes "Call of the Pack".</summary>
        private static string Spell(string name)
        {
            var text = new System.Text.StringBuilder();
            foreach (char letter in name)
            {
                if (char.IsUpper(letter) && text.Length > 0) text.Append(' ');
                text.Append(letter);
            }

            return text.ToString().Replace(" Of ", " of ").Replace(" The ", " the ").Replace(" On ", " on ").Replace("Sirens ", "Siren's ");
        }

        /// <summary>What a card does, with the names of the abilities this hero really has.</summary>
        public static string Describe(Upgrade upgrade, HeroStats stats)
        {
            HeroStats plain = BaseStats.StatsFor(upgrade.Class);
            string description = upgrade.DescriptionFor(stats);
            // A card with its own text for this ability has the right name already.
            if (description != upgrade.Description) return description;
            return description.Replace(NameOfButton(plain), NameOfButton(stats)).Replace(NameOf(plain.Shot), NameOf(stats.Shot))
                .Replace(NameOfAuto(plain), NameOfAuto(stats));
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
                case Signature.DivineShield:
                case Signature.ShieldWall: return $"Blocked {total}";
                case Signature.TimeStop: return $"Stopped {total}";
                case Signature.Blizzard: return $"Froze {total}";
                case Signature.Frenzy: return "Frenzy over";
                case Signature.DayOfWrath: return $"Blocked {total}";
                case Signature.Miracle:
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

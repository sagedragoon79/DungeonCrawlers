using System;
using System.Collections.Generic;
using System.Linq;

namespace DungeonCrawlers.Sim
{
    public enum PatronCardKind
    {
        Bloodlust,
        FirstBlood,
        LastStand,
        BattleDrill,
        LoadedDice,
        SmokeAndMirrors,
        DoubleOrNothing,
        StickyFingers,
        GraveChill,
        CorpseBurst,
        SoulHarvest,
        NotYet
    }

    /// <summary>
    /// A gift of a patron god to the whole party, taken on a level-up instead of a hero's upgrade.
    /// What each one does is in the Rules part of <see cref="CombatSim"/>, which uses the numbers here.
    /// </summary>
    public sealed class PatronCard
    {
        public const int MaxLevel = 3;

        public readonly PatronCardKind Kind;
        public readonly RunRule Patron;
        public readonly string Name;
        private readonly Func<int, string> _describe;

        private PatronCard(PatronCardKind kind, RunRule patron, string name, Func<int, string> describe)
        {
            Kind = kind;
            Patron = patron;
            Name = name;
            _describe = describe;
        }

        /// <summary>What the card does at a level, from 1 to <see cref="MaxLevel"/>.</summary>
        public string Describe(int level) => _describe(level);

        /// <summary>Kills in a row that a Bloodlust can count. Each is 1% of attack speed.</summary>
        internal static int BloodlustKills(int level) => 6 * level;
        internal const float BloodlustSeconds = 4f;

        /// <summary>An enemy with more than this share of its health counts as unhurt.</summary>
        internal const float Unhurt = 0.9f;
        internal static float FirstBloodDamage(int level) => 0.15f * level;

        internal const float LastStandBelow = 0.5f;
        internal static float LastStandShare(int level) => 0.08f * level;

        internal static float DrillDamage(int level) => 30f * level;
        internal const float DrillRadius = 4f;
        internal const float DrillPush = 1.5f;
        internal const float DrillSeconds = 8f;

        internal static float DiceChance(int level) => 0.11f * level;
        internal static float SmokeChance(int level) => 0.07f * level;
        internal static float DoubleChance(int level) => 0.16f * level;
        internal static float StickyShare(int level) => level;
        internal static float StickyGold(int level) => 0.15f * level;

        internal const float ChillRadius = 1.4f;
        internal static float ChillSeconds(int level) => level;

        internal static int BurstEvery(int level) => 10 - 2 * level;
        internal const float BurstRadius = 1.8f;
        internal const float BurstDamage = 28f;

        internal const int HarvestEvery = 15;
        internal static float HarvestShare(int level) => 0.015f * level;

        internal static float NotYetSeconds(int level) => 80f - 20f * level;
        internal const float NotYetHealth = 0.35f;

        /// <summary>In the order of <see cref="PatronCardKind"/>.</summary>
        public static readonly IReadOnlyList<PatronCard> All = new[]
        {
            new PatronCard(PatronCardKind.Bloodlust, RunRule.War, "Bloodlust",
                l => $"Each kill makes everyone attack 1% faster, up to {BloodlustKills(l)}%, until {BloodlustSeconds:0} seconds pass without one"),
            new PatronCard(PatronCardKind.FirstBlood, RunRule.War, "First Blood",
                l => $"Everyone deals {Percent(FirstBloodDamage(l))} more damage to enemies who are not hurt yet"),
            new PatronCard(PatronCardKind.LastStand, RunRule.War, "Last Stand",
                l => $"Heroes below half health deal {Percent(LastStandShare(l))} more damage and take {Percent(LastStandShare(l))} less"),
            new PatronCard(PatronCardKind.BattleDrill, RunRule.War, "Battle Drill",
                l => $"Changing formation throws back and hurts enemies all around{(l == 1 ? "" : l == 2 ? ", twice as hard" : ", three times as hard")}. Works every {DrillSeconds:0} seconds"),

            new PatronCard(PatronCardKind.LoadedDice, RunRule.Trickster, "Loaded Dice",
                l => $"Everyone has {Percent(DiceChance(l))} more chance of a critical hit"),
            new PatronCard(PatronCardKind.SmokeAndMirrors, RunRule.Trickster, "Smoke and Mirrors",
                l => $"{Percent(SmokeChance(l))} of all blows against heroes miss"),
            new PatronCard(PatronCardKind.DoubleOrNothing, RunRule.Trickster, "Double or Nothing",
                l => $"A signature ability has a {Percent(DoubleChance(l))} chance to be ready again at once"),
            new PatronCard(PatronCardKind.StickyFingers, RunRule.Trickster, "Sticky Fingers",
                l => $"All gold is worth {Percent(StickyGold(l))} more, and enemies drop boosts {(l == 1 ? "twice" : l == 2 ? "three times" : "four times")} as often"),

            new PatronCard(PatronCardKind.GraveChill, RunRule.Grave, "Grave Chill",
                l => $"Enemies who die slow everyone around them for {(l == 1 ? "a second" : $"{l} seconds")}"),
            new PatronCard(PatronCardKind.CorpseBurst, RunRule.Grave, "Corpse Burst",
                l => $"Every {BurstEvery(l)}th enemy who dies bursts and hurts those around"),
            new PatronCard(PatronCardKind.SoulHarvest, RunRule.Grave, "Soul Harvest",
                l => $"Every {HarvestEvery} kills, everyone regains {HarvestShare(l) * 100f:0.#}% of their health"),
            new PatronCard(PatronCardKind.NotYet, RunRule.Grave, "Not Yet",
                l => $"A blow that would fell a hero leaves them with {Percent(NotYetHealth)} health. Works every {NotYetSeconds(l):0} seconds")
        };

        public static IEnumerable<PatronCard> Of(RunRule patron) => All.Where(c => c.Patron == patron);

        /// <summary>False when an oath leaves the card with nothing to do.</summary>
        public bool WorksUnder(IReadOnlyList<RunRule> rules) =>
            !(Kind == PatronCardKind.DoubleOrNothing && rules.Contains(RunRule.Silence)) &&
            !(Kind == PatronCardKind.BattleDrill && rules.Contains(RunRule.LongRoad));

        private static string Percent(float share) => $"{MathF.Round(share * 100f):0}%";
    }
}

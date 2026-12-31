using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace DungeonCrawlers.Sim
{
    /// <summary>Where a hero stands in a formation.</summary>
    public enum PartyPlace
    {
        Front,

        /// <summary>Either side of a Diamond, or between the first and the last of a Snake.</summary>
        Middle,
        Back
    }

    public enum TrinketKind
    {
        VanguardBanner,
        DuelistGauntlet,
        FlankerSpurs,
        FieldSatchel,
        SageLantern,
        RearguardCloak,
        FirewalkerAnklet
    }

    /// <summary>Gear that only works while its hero stands in the right place. A hero can own many and wears one.</summary>
    public sealed class Trinket
    {
        public const int MaxRank = 5;
        private const float FirstCost = 500f;
        private const float CostGrowth = 1.9f;

        public readonly TrinketKind Kind;

        /// <summary>Written to save files, so it must never change.</summary>
        public readonly string Id;
        public readonly string Name;
        public readonly PartyPlace Place;

        /// <summary>The only formation it works in, or null for all of them.</summary>
        public readonly Formation? Only;

        /// <summary>Such as "{0}% less damage taken".</summary>
        private readonly string _effect;
        private readonly float _firstPercent;
        private readonly float _percentPerRank;

        private Trinket(TrinketKind kind, string id, string name, PartyPlace place, string effect, float firstPercent,
            float percentPerRank, Formation? only = null)
        {
            Kind = kind;
            Id = id;
            Name = name;
            Place = place;
            Only = only;
            _effect = effect;
            _firstPercent = firstPercent;
            _percentPerRank = percentPerRank;
        }

        public static int CostAfter(int rank) => Prices.RoundDown(FirstCost * System.MathF.Pow(CostGrowth, rank));

        /// <summary>The size of the bonus as a share: 0.1 is 10%.</summary>
        public float ShareAt(int rank) => rank <= 0 ? 0f : PercentAt(rank) / 100f;

        private float PercentAt(int rank) => _firstPercent + _percentPerRank * (rank - 1);

        /// <summary>Where a hero has to stand, such as "In front".</summary>
        public string PlaceName =>
            Only == Formation.Snake ? "Last in a Snake" : Place == PartyPlace.Front ? "In front" : Place == PartyPlace.Back ? "At the back" : "In the middle";

        public string Describe(int rank)
        {
            string now = string.Format(_effect, Number(PercentAt(rank < 1 ? 1 : rank)));
            return $"{PlaceName}: {now}" + (rank < 1 || rank >= MaxRank ? "" : $", next {Number(PercentAt(rank + 1))}%");
        }

        private static string Number(float percent) => percent.ToString("0.#", System.Globalization.CultureInfo.InvariantCulture);

        /// <summary>In the order of <see cref="TrinketKind"/>.</summary>
        public static readonly IReadOnlyList<Trinket> All = new[]
        {
            new Trinket(TrinketKind.VanguardBanner, "vanguard-banner", "Vanguard Banner", PartyPlace.Front, "{0}% less damage taken", 10f, 4f),
            new Trinket(TrinketKind.DuelistGauntlet, "duelist-gauntlet", "Duelist's Gauntlet", PartyPlace.Front, "{0}% more damage", 15f, 5f),
            new Trinket(TrinketKind.FlankerSpurs, "flanker-spurs", "Flanker's Spurs", PartyPlace.Middle, "{0}% faster attacks", 8f, 3f),
            new Trinket(TrinketKind.FieldSatchel, "field-satchel", "Field Satchel", PartyPlace.Middle, "regains {0}% health a second", 0.4f, 0.2f),
            new Trinket(TrinketKind.SageLantern, "sage-lantern", "Sage's Lantern", PartyPlace.Back, "{0}% faster ability recharge", 15f, 5f),
            new Trinket(TrinketKind.RearguardCloak, "rearguard-cloak", "Rearguard Cloak", PartyPlace.Back, "{0}% more critical hits", 15f, 5f, Formation.Snake),
            new Trinket(TrinketKind.FirewalkerAnklet, "firewalker-anklet", "Firewalker's Anklet", PartyPlace.Back, "sprints off dangerous ground, which hurts {0}% less", 25f, 7.5f)
        };

        /// <returns>Null for an empty or unknown id.</returns>
        public static Trinket Find(string id) => All.FirstOrDefault(t => t.Id == id);

        /// <summary>Whether it works for the hero in one of the four slots while everyone stands.</summary>
        public bool WorksIn(SimConfig config, Formation formation, int slot) =>
            (Only == null || Only == formation) && Place == PlaceOf(config, formation, slot, CombatSim.PartySize);

        /// <summary>Where one of the four slots is while everyone stands.</summary>
        public static PartyPlace PlaceOf(SimConfig config, Formation formation, int slot) => PlaceOf(config, formation, slot, CombatSim.PartySize);

        /// <param name="slot">The hero's slot, or for a Snake the place in line.</param>
        /// <param name="inLine">How many heroes walk in a Snake.</param>
        internal static PartyPlace PlaceOf(SimConfig config, Formation formation, int slot, int inLine)
        {
            if (formation == Formation.Snake)
                return slot == 0 ? PartyPlace.Front : slot == inLine - 1 ? PartyPlace.Back : PartyPlace.Middle;
            Vector2 offset = (formation == Formation.Square ? config.SquareSlots : config.DiamondSlots)[slot];
            const float edge = 0.3f;
            return offset.X > edge ? PartyPlace.Front : offset.X < -edge ? PartyPlace.Back : PartyPlace.Middle;
        }
    }
}

using System;
using System.Collections.Generic;
using System.Linq;

namespace DungeonCrawlers.Sim
{
    public enum PartyTraitKind
    {
        Martial,
        Holy,
        Arcane,
        Wild,
        Shadow,
        MotleyCrew,
        PartnersInCrime,
        UneasyTruce
    }

    /// <summary>A bonus for the whole run that comes from who is in the party. It stays when heroes fall.</summary>
    public sealed class PartyTrait
    {
        /// <summary>How many heroes have to share a trait. More than this add nothing, so mixing beats stacking.</summary>
        public const int Needed = 2;

        public readonly PartyTraitKind Kind;
        public readonly string Name;
        public readonly string Description;

        /// <summary>
        /// For a shared trait, the classes that bring it. For a pairing, the two classes that both have to be
        /// there. Empty for the Motley Crew.
        /// </summary>
        public readonly IReadOnlyList<HeroClass> Classes;

        /// <summary>The races that bring a shared trait.</summary>
        public readonly IReadOnlyList<Race> Races;

        /// <summary>Null for traits that change something other than the heroes' own numbers.</summary>
        private readonly Action<HeroStats> _apply;

        private PartyTrait(PartyTraitKind kind, string name, string description, HeroClass[] classes, Race[] races,
            Action<HeroStats> apply = null)
        {
            Kind = kind;
            Name = name;
            Description = description;
            Classes = classes;
            Races = races;
            _apply = apply;
        }

        /// <summary>Switched on by any two heroes who have it, instead of by a rule of its own.</summary>
        public bool IsShared => Races.Count > 0;

        public bool IsPairing => !IsShared && Classes.Count > 0;

        /// <summary>A pairing only changes the two heroes it is about.</summary>
        public void ApplyTo(HeroClass heroClass, HeroStats stats)
        {
            if (!IsPairing || Classes.Contains(heroClass)) _apply?.Invoke(stats);
        }

        public static readonly PartyTrait Martial = new PartyTrait(PartyTraitKind.Martial, "Martial",
            "Everyone takes 8% less damage.",
            new[] { HeroClass.Fighter, HeroClass.Barbarian }, new[] { Race.Dwarf, Race.Orc },
            s => s.DamageTaken *= 0.92f);

        public static readonly PartyTrait Holy = new PartyTrait(PartyTraitKind.Holy, "Holy",
            "Healing by heroes is 10% stronger, and everyone slowly regains health.",
            new[] { HeroClass.Paladin, HeroClass.Cleric }, new[] { Race.Dragonkin }, s =>
            {
                s.Heal *= 1.1f;
                s.LayOnHands *= 1.1f;
                s.LightningHeal *= 1.1f;
                s.Bloom *= 1.1f;
                s.SignatureHeal *= 1.1f;
                s.DrainShare *= 1.1f;
                s.LifeSteal *= 1.1f;
                s.PartyRegeneration = s.PartyRegeneration * 1.1f + 0.2f;
            });

        public static readonly PartyTrait Arcane = new PartyTrait(PartyTraitKind.Arcane, "Arcane",
            "All signature abilities return 12% sooner.",
            new[] { HeroClass.Wizard, HeroClass.Bard }, new[] { Race.Gnome },
            s => s.SignatureCooldown *= 0.88f);

        /// <summary>See <see cref="SimConfig.WildSpeed"/>.</summary>
        public static readonly PartyTrait Wild = new PartyTrait(PartyTraitKind.Wild, "Wild",
            "The party walks 8% faster.",
            new[] { HeroClass.Ranger, HeroClass.Druid, HeroClass.Shaman }, new[] { Race.Elf });

        public static readonly PartyTrait Shadow = new PartyTrait(PartyTraitKind.Shadow, "Shadow",
            "Everyone has 6% more chance of a critical hit.",
            new[] { HeroClass.Rogue, HeroClass.Warlock }, new[] { Race.Halfling, Race.Fiendkin },
            s => s.CritChance += 0.06f);

        public static readonly PartyTrait MotleyCrew = new PartyTrait(PartyTraitKind.MotleyCrew, "Motley Crew",
            "Everyone's damage and healing are 4% stronger.",
            new HeroClass[0], new Race[0], s => s.ScalePower(1.04f));

        /// <summary>See <see cref="SimConfig.PartnersCoinValue"/>.</summary>
        public static readonly PartyTrait PartnersInCrime = new PartyTrait(PartyTraitKind.PartnersInCrime, "Partners in Crime",
            "Coins from chests and enemies are worth 50% more gold.",
            new[] { HeroClass.Rogue, HeroClass.Bard }, new Race[0]);

        /// <summary>The healing is refused in <see cref="CombatSim"/>.</summary>
        public static readonly PartyTrait UneasyTruce = new PartyTrait(PartyTraitKind.UneasyTruce, "Uneasy Truce",
            "The two compete and deal 15% more damage, but refuse each other's healing.",
            new[] { HeroClass.Paladin, HeroClass.Warlock }, new Race[0], s =>
            {
                s.Damage *= 1.15f;
                s.SignatureDamage *= 1.15f;
                s.CurseDamage *= 1.15f;
                s.BurnPower *= 1.15f;
            });

        public static readonly IReadOnlyList<PartyTrait> All = new[]
        {
            Martial, Holy, Arcane, Wild, Shadow, MotleyCrew, PartnersInCrime, UneasyTruce
        };

        /// <summary>The one every hero of a class brings.</summary>
        public static PartyTrait Of(HeroClass heroClass) => All.First(t => t.IsShared && t.Classes.Contains(heroClass));

        /// <returns>Null for Humans, who adapt instead, and for a hero without a race.</returns>
        public static PartyTrait Of(Race race) => All.FirstOrDefault(t => t.Races.Contains(race));
    }

    /// <summary>Which traits a party has.</summary>
    public sealed class PartyTraits
    {
        private readonly (HeroClass Class, Race Race)[] _party;

        /// <summary>For each hero, the trait they adapt to, or null.</summary>
        private readonly PartyTrait[] _adapted;

        private readonly List<PartyTrait> _active = new List<PartyTrait>();

        public PartyTraits(IEnumerable<(HeroClass Class, Race Race)> party)
        {
            _party = party.ToArray();
            _adapted = new PartyTrait[_party.Length];
            foreach (PartyTrait trait in PartyTrait.All)
                if (trait.IsShared && CountOf(trait) == PartyTrait.Needed - 1) FindHuman(trait, new HashSet<int>());
            foreach (PartyTrait trait in PartyTrait.All)
                if (IsOn(trait)) _active.Add(trait);
        }

        /// <summary>In the order of <see cref="PartyTrait.All"/>.</summary>
        public IReadOnlyList<PartyTrait> Active => _active;

        public bool Has(PartyTrait trait) => _active.Contains(trait);

        /// <summary>The trait a Human fills in for, or null when there is none to complete.</summary>
        public PartyTrait AdaptedBy(int hero) => _adapted[hero];

        /// <summary>How many heroes bring a shared trait. A hero whose class and race both bring it counts once.</summary>
        public int CountOf(PartyTrait trait)
        {
            int count = 0;
            for (int i = 0; i < _party.Length; i++)
                if (Brings(i, trait) || _adapted[i] == trait) count++;
            return count;
        }

        private bool Brings(int hero, PartyTrait trait) =>
            trait.Classes.Contains(_party[hero].Class) || trait.Races.Contains(_party[hero].Race);

        private bool IsOn(PartyTrait trait)
        {
            if (trait.IsShared) return CountOf(trait) >= PartyTrait.Needed;
            if (trait.IsPairing) return trait.Classes.All(c => _party.Any(h => h.Class == c));
            return _party.Select(h => h.Class).Distinct().Count() == _party.Length &&
                   _party.Where(h => h.Race != null).Select(h => h.Race).Distinct().Count() == _party.Length;
        }

        /// <summary>
        /// Gives a trait that is one hero short to a Human who does not bring it already. If they are all busy,
        /// one moves to another trait when that keeps both, so the party always gets as many as it can.
        /// </summary>
        private bool FindHuman(PartyTrait trait, HashSet<int> asked)
        {
            for (int i = 0; i < _party.Length; i++)
            {
                if (_party[i].Race != Race.Human || Brings(i, trait) || !asked.Add(i)) continue;
                if (_adapted[i] != null && !FindHuman(_adapted[i], asked)) continue;
                _adapted[i] = trait;
                return true;
            }

            return false;
        }
    }
}

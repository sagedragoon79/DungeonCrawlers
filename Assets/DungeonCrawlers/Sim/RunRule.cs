using System;
using System.Collections.Generic;
using System.Linq;

namespace DungeonCrawlers.Sim
{
    public enum RunRuleKind
    {
        /// <summary>One run long. The fortune teller draws three and the player takes at most one.</summary>
        Omen,

        /// <summary>A god who adds their own cards to the level-ups. At most one per run.</summary>
        Patron,

        /// <summary>Makes a run harder for better loot. The party can swear as many as it dares.</summary>
        Oath
    }

    /// <summary>
    /// Something the player chooses before a run that changes how the whole run works. Omens, patron gods and oaths
    /// are all of this kind. What cannot be done by changing numbers here is in the Rules part of <see cref="CombatSim"/>.
    /// </summary>
    public sealed class RunRule
    {
        /// <summary>Written to save files, so it must never change.</summary>
        public readonly string Id;

        public readonly RunRuleKind Kind;
        public readonly string Name;
        public readonly string Description;

        /// <summary>How much more gold an oath brings, in percent. 0 for everything else.</summary>
        public int Reward { get; private set; }

        private readonly Action<SimConfig> _change;
        private readonly Action<HeroStats> _apply;

        private RunRule(RunRuleKind kind, string id, string name, string description, Action<SimConfig> change = null, Action<HeroStats> apply = null)
        {
            Kind = kind;
            Id = id;
            Name = name;
            Description = description;
            _change = change;
            _apply = apply;
        }

        /// <summary>Call <see cref="SimConfig.Follow"/> instead, which also remembers the rule.</summary>
        internal void ApplyTo(SimConfig config) => _change?.Invoke(config);

        public void ApplyTo(HeroStats stats) => _apply?.Invoke(stats);

        // Omens. Every one of them has a price, so taking one changes a run more than it eases it.

        public static readonly RunRule BloodMoon = Omen("blood-moon", "Blood Moon",
            "Healing also burns enemies close by, the undead most of all. Enemies deal 15% more damage.",
            c => c.EnemyDamageScale *= 1.15f);

        public static readonly RunRule FallingStars = Omen("falling-stars", "Falling Stars",
            "Stars crash down on the horde every few seconds. They hurt heroes who stay in the circle too.");

        public static readonly RunRule Swarm = Omen("swarm", "Year of the Swarm",
            "A third more enemies come, but each has 20% less health.", c =>
            {
                c.FirstWaveSpawnsPerSecond *= 4f / 3f;
                c.SpawnsPerSecondPerWave *= 4f / 3f;
                c.EnemyHealthScale *= 0.8f;
                // Bosses are not part of the swarm.
                c.BossHealthScale /= 0.8f;
            });

        public static readonly RunRule Giants = Omen("giants", "Rise of Giants",
            "Champions roam every depth, and each one drops a pile of coins.", c => c.ChampionChance += 0.04f);

        public static readonly RunRule Eclipse = Omen("eclipse", "Eclipse",
            "Abilities return 40% sooner. All other attacks are 10% slower.", null, s =>
            {
                s.ScaleRecharge(0.6f);
                s.Cooldown /= 0.9f;
            });

        public static readonly RunRule Comet = Omen("comet", "Burning Comet",
            "Heroes deal and heal 20% more, but have 25% less health.", null, s =>
            {
                s.ScalePower(1.2f);
                s.ScaleHealth(0.75f);
            });

        public static readonly RunRule LongNight = Omen("long-night", "The Long Night",
            "The first boss comes 30 seconds later. More levels and more gold, but the horde keeps growing.",
            c => c.BossSeconds += 30f);

        public static readonly RunRule OpenGraves = Omen("open-graves", "Open Graves",
            "Fallen heroes stand up again without help. Enemies deal 20% more damage.", c => c.EnemyDamageScale *= 1.2f);

        // Patron gods. Their cards are in PatronCard.

        public static readonly RunRule War = new RunRule(RunRuleKind.Patron, "war", "Korrag",
            "The god of war loves kills, fury and heroes who charge.");

        public static readonly RunRule Trickster = new RunRule(RunRuleKind.Patron, "trickster", "Nim",
            "The trickster loves luck, loot and blows that miss.");

        public static readonly RunRule Grave = new RunRule(RunRuleKind.Patron, "grave", "Morwen",
            "The keeper of graves makes every fallen enemy count.");

        // Oaths. Rewards follow how many runs each one costs, measured by RuleReport in the tests.

        public static readonly RunRule Silence = Oath("silence", "Oath of Silence", 50, "The abilities on the buttons do nothing.");

        public static readonly RunRule Poverty = Oath("poverty", "Oath of Poverty", 25, "No chests appear, and no vault is found.",
            c => c.Chests = Array.Empty<ChestStats>());

        public static readonly RunRule LongRoad = Oath("long-road", "Oath of the Long Road", 25, "The party walks in Snake and nothing else.");

        public static readonly RunRule Fasting = Oath("fasting", "Oath of Fasting", 50, "All healing is half as strong.");

        public static readonly RunRule Valor = Oath("valor", "Oath of Valor", 60, "Enemies have 30% more health and deal 15% more damage.", c =>
        {
            c.EnemyHealthScale *= 1.3f;
            c.EnemyDamageScale *= 1.15f;
        });

        public static readonly RunRule Sacrifice = Oath("sacrifice", "Oath of Sacrifice", 40, "Fallen heroes stay down until the next floor.");

        public static readonly IReadOnlyList<RunRule> Omens = new[] { BloodMoon, FallingStars, Swarm, Giants, Eclipse, Comet, LongNight, OpenGraves };
        public static readonly IReadOnlyList<RunRule> Patrons = new[] { War, Trickster, Grave };
        public static readonly IReadOnlyList<RunRule> Oaths = new[] { Silence, Poverty, LongRoad, Fasting, Valor, Sacrifice };
        public static readonly IReadOnlyList<RunRule> All = Omens.Concat(Patrons).Concat(Oaths).ToArray();

        /// <returns>Null for an unknown or empty id.</returns>
        public static RunRule Find(string id) => All.FirstOrDefault(r => r.Id == id);

        private static RunRule Omen(string id, string name, string description, Action<SimConfig> change = null, Action<HeroStats> apply = null) =>
            new RunRule(RunRuleKind.Omen, id, name, description, change, apply);

        private static RunRule Oath(string id, string name, int reward, string description, Action<SimConfig> change = null) =>
            new RunRule(RunRuleKind.Oath, id, name, description, change) { Reward = reward };
    }
}

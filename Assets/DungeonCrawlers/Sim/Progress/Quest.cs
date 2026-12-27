using System;
using System.Collections.Generic;
using System.Linq;

namespace DungeonCrawlers.Sim
{
    /// <summary>
    /// A goal on the quest board. All of them are open from the start and count by themselves, so nobody has to
    /// pick one first. The reward waits at the board, except for a title, which the party gets at once.
    /// </summary>
    public sealed class Quest
    {
        /// <summary>Written to save files, so it must never change.</summary>
        public readonly string Id;

        public readonly string Name;
        public readonly string Goal;

        /// <summary>How much of what the goal counts is needed.</summary>
        public readonly int Target;
        public readonly int Gold;

        /// <summary>Follows the name of the heroes who were in the party, such as "the Unbroken". Empty for none.</summary>
        public string Title { get; private set; } = "";

        /// <summary>The upgrade this puts among the level-up cards for good, or null.</summary>
        public Upgrade Card { get; private set; }

        private readonly Func<CombatSim, int> _inRun;
        private readonly Func<Profile, int> _inTown;
        private readonly Func<CombatSim, bool> _isLost;

        private Quest(string id, string name, string goal, int target, int gold, Func<CombatSim, int> inRun, Func<CombatSim, bool> isLost = null)
        {
            Id = id;
            Name = name;
            Goal = goal;
            Target = target;
            Gold = gold;
            _inRun = inRun;
            _isLost = isLost;
        }

        private Quest(string id, string name, string goal, int target, int gold, Func<Profile, int> inTown)
            : this(id, name, goal, target, gold, null, null) => _inTown = inTown;

        /// <summary>It looks at what the player owns, not at what happens in a run.</summary>
        public bool IsInTown => _inTown != null;

        /// <summary>What a run has added so far. This never goes down during a run.</summary>
        public int CountIn(CombatSim run) => _inRun?.Invoke(run) ?? 0;

        public int CountIn(Profile profile) => _inTown?.Invoke(profile) ?? 0;

        /// <summary>This run can no longer add anything, because of its party or something that has happened.</summary>
        public bool IsLostIn(CombatSim run) => _isLost?.Invoke(run) ?? false;

        public static readonly IReadOnlyList<Quest> All = new[]
        {
            Win("first-steps", "First Steps", "Win a run", 300, run => true),
            new Quest("locksmiths", "Locksmiths", "Open 15 chests", 15, 800, run => run.ChestsOpened),
            new Quest("prison-break", "Prison Break", "Free 3 captives from their cages", 3, 800, run => run.Cage?.IsOpen == true ? 1 : 0)
                { Title = "the Liberator" },
            new Quest("pilgrims", "Pilgrims", "Receive 5 blessings at altars", 5, 1000, run => run.Blessings.Count),
            new Quest("inspired", "Better Together", "Learn 10 team techniques", 10, 1500, run => run.Techniques.Count)
                { Title = "the Inspired" },
            new Quest("bane-of-the-dead", "Rest in Pieces", "Defeat 1,000 undead", 1000, 1500, run => run.UndeadSlain)
                { Title = "the Gravedigger" },

            Boss("bone-king", "Dethroned", DungeonKind.Crypt, 1000, "the Kingbreaker"),
            Boss("broodmother", "Spring Cleaning", DungeonKind.Caverns, 1200, "the Webcutter"),
            Boss("cinder-golem", "Put Out", DungeonKind.Forge, 1500, "the Fireproof"),
            Boss("mire-queen", "Drained", DungeonKind.Marsh, 1800, "the Bogwalker"),
            Boss("pale-lich", "Final Rest", DungeonKind.Sanctum, 2200, "the Lichbane"),

            Master(HeroClass.Paladin),
            Master(HeroClass.Ranger),
            Master(HeroClass.Wizard),
            Master(HeroClass.Cleric),
            Master(HeroClass.Rogue),
            Master(HeroClass.Druid),
            Master(HeroClass.Warlock),
            Master(HeroClass.Barbarian),
            Master(HeroClass.Fighter),
            Master(HeroClass.Bard),
            Master(HeroClass.Shaman),

            Win("motley-crew", "All Sorts", "Win with four different classes and four different races", 1000,
                run => run.Traits.Has(PartyTrait.MotleyCrew)),
            Win("no-healer", "Walk It Off", "Win without a Cleric or a Paladin in the party", 1000,
                run => !Has(run, HeroClass.Cleric) && !Has(run, HeroClass.Paladin), "the Tough"),
            new Quest("snake-dance", "Snake Dance", "Beat a boss in Snake, from its arrival until it falls", 1, 1000,
                run => run.BossesBeatenInSnake, run => run.LeftSnake) { Title = "the Serpent" },
            Win("nobody-falls", "Nobody Falls", "Win a run in which no hero falls", 1500, run => run.HeroesFallen == 0, "the Unbroken"),
            new Quest("not-a-coin-left", "Not a Coin Left", "Take every pile of a boss's hoard, then climb out", 1, 1500,
                run => run.Outcome == RunOutcome.Won && run.Hoard.Count == 0 ? 1 : 0) { Title = "the Greedy" },
            // The whole hoard of an idol costs three, and a Warlock carries one of them.
            new Quest("cursed-gold", "Cursed Gold", "Win while carrying at least two curses", 1, 1500,
                run => run.Outcome == RunOutcome.Won && run.Curses >= 2 ? 1 : 0) { Title = "the Cursed" },
            Win("family-outing", "Family Outing", "Win with four heroes of the same race", 2000,
                run => run.Heroes[0].Race != null && run.Heroes.All(h => h.Race == run.Heroes[0].Race)),
            Win("all-alike", "Four of a Kind", "Win with four heroes of the same class", 2500,
                run => run.Heroes.All(h => h.Class == run.Heroes[0].Class), "the Stubborn"),

            new Quest("down-we-go", "Down We Go", "Climb out from the second floor of a run, or deeper", 1, 1500,
                run => run.Outcome == RunOutcome.Won && run.Floor >= 2 ? 1 : 0),
            new Quest("warden", "Grave Business", "Beat the Gravewarden, who comes if you linger", 1, 3000,
                run => run.WardensBeaten) { Title = "the Deathless" },
            new Quest("rock-bottom", "Rock Bottom", "Climb out from the fourth floor of a run", 1, 5000,
                run => run.Outcome == RunOutcome.Won && run.Floor >= 4 ? 1 : 0) { Title = "the Returned" },
            new Quest("champions", "Big Game", "Defeat 50 champions. They appear from depth 6", 50, 3000, run => run.ChampionsSlain)
                { Title = "the Hunter" },
            Win("depth-10", "Halfway Down", "Win at depth 10 or deeper", 4000, run => run.Config.Depth >= 10, "the Bold"),
            Win("depth-20", "The Last Door", "Win at depth 20 or deeper", 10000, run => run.Config.Depth >= 20, "the Legend"),
            Win("depth-30", "Behind the Last Door", $"Win at depth {Depths.Max}", 250000, run => run.Config.Depth >= Depths.Max, "the Endless"),

            Win("fated", "Written in the Stars", "Win 5 runs under an omen", 1500,
                run => run.Rules.Any(r => r.Kind == RunRuleKind.Omen), "the Fated", 5),
            Win("silence", "Not a Word", "Win under the Oath of Silence", 2000, run => run.Rules.Contains(RunRule.Silence), "the Silent"),
            Win("sworn", "True to Your Word", "Win with three oaths sworn", 4000,
                run => run.Rules.Count(r => r.Kind == RunRuleKind.Oath) >= 3, "the Sworn"),

            new Quest("every-class", "Every Trade", "Have a hero of every class", Enum.GetValues(typeof(HeroClass)).Length, 1000,
                profile => profile.Roster.Select(h => h.Type).Distinct().Count()),
            new Quest("every-race", "Every Folk", "Have a hero of every race", Race.All.Count, 1500,
                profile => profile.Roster.Select(h => h.People).Distinct().Count()),
            new Quest("grand-master", "Nothing Left to Learn", $"Have a hero at level {HeroLevels.Max}", HeroLevels.Max, 100000,
                profile => profile.Roster.Max(h => h.Level)),
            new Quest("full-house", "A Full House", "Have 20 heroes", 20, 3000, profile => profile.HeroCount)
        };

        /// <returns>Null for an unknown id.</returns>
        public static Quest Find(string id) => All.FirstOrDefault(q => q.Id == id);

        /// <param name="holds">What must be true of the run. Once it is false it has to stay false.</param>
        private static Quest Win(string id, string name, string goal, int gold, Func<CombatSim, bool> holds, string title = "", int wins = 1) =>
            new Quest(id, name, goal, wins, gold, run => run.Outcome == RunOutcome.Won && holds(run) ? 1 : 0, run => !holds(run)) { Title = title };

        private static Quest Boss(string id, string name, DungeonKind dungeon, int gold, string title)
        {
            string boss = Dungeon.All.First(d => d.Kind == dungeon).BossName;
            return new Quest(id, name, $"Beat {boss} 3 times", 3, gold, run => run.BossesBeatenOf(dungeon)) { Title = title };
        }

        /// <summary>Teaches a class its quest card.</summary>
        private static Quest Master(HeroClass heroClass) =>
            new Quest("master-" + heroClass.ToString().ToLowerInvariant(), $"Way of the {heroClass}", $"Win 3 runs with a {heroClass}", 3, 0,
                run => run.Outcome == RunOutcome.Won && Has(run, heroClass) ? 1 : 0, run => !Has(run, heroClass))
            {
                Card = Upgrade.All.First(u => u.Class == heroClass && u.IsQuestCard)
            };

        private static bool Has(CombatSim run, HeroClass heroClass) => Array.Exists(run.Heroes, h => h.Class == heroClass);
    }
}

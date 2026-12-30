using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using DungeonCrawlers.Sim;
using NUnit.Framework;

namespace DungeonCrawlers.Tests
{
    public class QuestTests
    {
        private static readonly HeroClass[] AllClasses = (HeroClass[])Enum.GetValues(typeof(HeroClass));

        private static Quest Find(string id) => Quest.Find(id) ?? throw new ArgumentException(id);

        /// <summary>A run without danger, whose boss arrives early and falls to the first blow.</summary>
        private static SimConfig Easy() => new SimConfig
        {
            BossSeconds = 1f, FirstWaveSpawnsPerSecond = 0f, SpawnsPerSecondPerWave = 0f, EnemyDamageScale = 0f, EnemyHealthScale = 0.001f,
            CaptiveAppearsAt = 1000f, Shrines = new ShrineStats[0], Chests = new ChestStats[0]
        };

        private static CombatSim Play(CombatSim run, int floors = 1, Func<CombatSim, Vector2> move = null)
        {
            while (!run.IsOver)
            {
                if (run.IsChoosing) run.Choose(0);
                Bots.DecideAtGate(run, floors);
                run.Step(move?.Invoke(run) ?? (run.IsEscaping ? Bots.ToHoardOrGate(run) : Vector2.Zero));
                Assert.That(run.Time, Is.LessThan(400f));
            }

            return run;
        }

        private static CombatSim Win(Profile profile, int floors = 1, Formation formation = Formation.Diamond)
        {
            CombatSim run = profile.StartRun(Easy(), 1);
            run.Formation = formation;
            Play(run, floors);
            Assert.That(run.Outcome, Is.EqualTo(RunOutcome.Won));
            profile.Keep(run);
            return run;
        }

        private static Profile WithParty(params (HeroClass Class, Race Race)[] party)
        {
            var data = new SaveData();
            foreach (HeroClass heroClass in AllClasses)
                data.Heroes.AddRange(party.Where(p => p.Class == heroClass)
                    .Select((p, i) => new HeroProgress { Class = p.Class.ToString(), Race = p.Race.Id, Number = i + 1 }));
            var counts = new Dictionary<HeroClass, int>();
            foreach (var hero in party)
            {
                counts[hero.Class] = counts.GetValueOrDefault(hero.Class) + 1;
                data.Party.Add($"{hero.Class} {counts[hero.Class]}");
            }

            return new Profile(data);
        }

        [Test]
        public void EveryQuestIsWellFormed()
        {
            Assert.That(Quest.All.Select(q => q.Id), Is.Unique);
            Assert.That(Quest.All.Select(q => q.Name), Is.Unique);
            Assert.That(Quest.All.Where(q => q.Title.Length > 0).Select(q => q.Title), Is.Unique);
            foreach (Quest quest in Quest.All)
            {
                Assert.That(quest.Target, Is.Positive);
                Assert.That(quest.Gold > 0 || quest.Card != null, quest.Id);
                // Has to fit on one line of the board.
                Assert.That(quest.Goal.Length, Is.LessThanOrEqualTo(58), quest.Id);
            }

            Assert.That(Quest.All.Select(q => q.Card).Where(c => c != null), Is.EquivalentTo(Upgrade.All.Where(u => u.IsQuestCard)));
        }

        [Test]
        public void ARunCountsOnceHoweverOftenItIsKept()
        {
            var profile = new Profile();
            CombatSim run = Win(profile);
            profile.Keep(run);
            Assert.That(profile.ProgressOf(Find("master-paladin")), Is.EqualTo(1));
            Assert.That(profile.ProgressOf(Find("master-bard")), Is.Zero);
            Assert.That(profile.ProgressOf(Find("bone-king")), Is.EqualTo(1));
            Assert.That(profile.IsDone(Find("first-steps")));
            Assert.That(profile.QuestsDoneInRun, Has.Member(Find("first-steps")));
            Win(profile);
            Assert.That(profile.ProgressOf(Find("master-paladin")), Is.EqualTo(2));
            Assert.That(profile.QuestsDoneInRun, Has.No.Member(Find("first-steps")));
        }

        [Test]
        public void ARewardIsPaidOnce()
        {
            var profile = new Profile();
            Quest quest = Find("first-steps");
            Assert.That(profile.Claim(quest), Is.False);
            Win(profile);
            int gold = profile.Gold;
            Assert.That(profile.Claim(quest));
            Assert.That(profile.Claim(quest), Is.False);
            Assert.That(profile.Gold, Is.EqualTo(gold + quest.Gold));
        }

        [Test]
        public void ACardIsOnlyOfferedOnceItsQuestIsClaimed()
        {
            var profile = new Profile();
            Quest quest = Find("master-ranger");
            for (int i = 0; i < quest.Target; i++) Win(profile);
            Assert.That(Offered(profile), Has.No.Member(quest.Card));
            Assert.That(profile.Claim(quest));
            Assert.That(Offered(profile), Has.Member(quest.Card));
            Assert.That(Offered(profile).Where(u => u.IsQuestCard), Is.All.EqualTo(quest.Card));
            Assert.That(AllClasses.SelectMany(Profile.Talents).Any(u => u.IsQuestCard), Is.False);
        }

        /// <summary>Every card seen in a few long runs of level-ups.</summary>
        private static HashSet<Upgrade> Offered(Profile profile)
        {
            var seen = new HashSet<Upgrade>();
            for (int seed = 1; seed <= 6; seed++)
            {
                CombatSim run = profile.StartRun(new SimConfig { EnemyDamageScale = 0f, FirstLevelExperience = 1, ExtraExperiencePerLevel = 0 }, seed);
                while (run.Time < 60f)
                {
                    foreach (UpgradeChoice choice in run.Choices) seen.Add(choice.Upgrade);
                    if (run.IsChoosing) run.Choose(0);
                    run.Step(Vector2.Zero);
                }
            }

            return seen;
        }

        [Test]
        public void TheHeroesWhoDidItEarnTheTitle()
        {
            var profile = new Profile();
            Win(profile);
            // Nobody can fall in a run without damage.
            HeroProgress hero = profile.Party[1];
            Assert.That(profile.Party.All(h => h.Titles.Contains("nobody-falls")));
            Assert.That(hero.Titles.Count, Is.GreaterThanOrEqualTo(1));
            Assert.That(Profile.FullNameOf(hero), Is.EqualTo($"{Profile.NameOf(hero)} {Profile.EpithetOf(hero)}"));

            var worn = new List<string>();
            for (int i = 0; i <= hero.Titles.Count; i++)
            {
                worn.Add(hero.Title);
                Assert.That(profile.NextTitle(hero));
            }

            Assert.That(worn, Is.EquivalentTo(hero.Titles.Append("")));
            Assert.That(hero.Title, Is.EqualTo(worn[0]));
            Assert.That(profile.NextTitle(new HeroProgress()), Is.False);
        }

        [Test]
        public void SnakeHasToLastTheWholeBossFight()
        {
            var profile = new Profile();
            Quest quest = Find("snake-dance");
            Win(profile);
            Assert.That(profile.IsDone(quest), Is.False);

            SimConfig config = Easy();
            config.EnemyHealthScale = 1f;
            CombatSim run = profile.StartRun(config, 1);
            run.Formation = Formation.Snake;
            while (run.BossHealth < 0f) run.Step(Vector2.Zero);
            run.Formation = Formation.Diamond;
            run.Step(Vector2.Zero);
            run.Formation = Formation.Snake;
            Assert.That(quest.IsLostIn(run));
            Play(run);
            Assert.That(run.BossesBeaten, Is.EqualTo(1));
            Assert.That(run.BossesBeatenInSnake, Is.Zero);

            Win(profile, formation: Formation.Snake);
            Assert.That(profile.IsDone(quest));
        }

        [Test]
        public void PartyQuestsLookAtWhoIsThere()
        {
            Profile mixed = WithParty((HeroClass.Fighter, Race.Elf), (HeroClass.Bard, Race.Orc), (HeroClass.Rogue, Race.Dwarf), (HeroClass.Druid, Race.Gnome));
            CombatSim run = Win(mixed);
            Assert.That(mixed.IsDone(Find("no-healer")));
            Assert.That(mixed.IsDone(Find("motley-crew")));
            Assert.That(mixed.IsDone(Find("family-outing")), Is.False);
            Assert.That(Find("all-alike").IsLostIn(run));

            Profile family = WithParty((HeroClass.Fighter, Race.Elf), (HeroClass.Cleric, Race.Elf), (HeroClass.Rogue, Race.Elf), (HeroClass.Druid, Race.Elf));
            Win(family);
            Assert.That(family.IsDone(Find("family-outing")));
            Assert.That(family.IsDone(Find("no-healer")), Is.False);

            Profile alike = WithParty((HeroClass.Bard, Race.Elf), (HeroClass.Bard, Race.Orc), (HeroClass.Bard, Race.Dwarf), (HeroClass.Bard, Race.Gnome));
            Win(alike);
            Assert.That(alike.IsDone(Find("all-alike")));
            Assert.That(alike.IsDone(Find("motley-crew")), Is.False);
        }

        [Test]
        public void AFallenHeroCostsNobodyFalls()
        {
            CombatSim run = new Profile().StartRun(new SimConfig { EnemyDamageScale = 50f }, 1);
            Assert.That(Find("nobody-falls").IsLostIn(run), Is.False);
            Play(run);
            Assert.That(run.HeroesFallen, Is.GreaterThanOrEqualTo(4));
            Assert.That(Find("nobody-falls").IsLostIn(run));
        }

        [Test]
        public void EveryFloorCountsItsOwnBoss()
        {
            var profile = new Profile();
            CombatSim run = Win(profile, 4);
            Assert.That(run.Floor, Is.EqualTo(4));
            // The two bosses of a dungeon take turns.
            Assert.That(profile.ProgressOf(Find("bone-king")), Is.EqualTo(2));
            Assert.That(profile.ProgressOf(Find("broodmother")), Is.Zero);
            Assert.That(profile.IsDone(Find("down-we-go")));
            Assert.That(profile.IsDone(Find("rock-bottom")));
            Assert.That(profile.IsDone(Find("depth-10")), Is.False);
        }

        [Test]
        public void UndeadChampionsAndHoardsAreCounted()
        {
            var profile = new Profile();
            SimConfig config = Easy();
            config.FirstWaveSpawnsPerSecond = 5f;
            config.ChampionChance = 1f;
            config.BossSeconds = 20f;
            CombatSim run = profile.StartRun(config, 1);
            // Depths decide this when a run starts.
            config.ChampionChance = 1f;
            Play(run);
            profile.Keep(run);
            Assert.That(profile.ProgressOf(Find("champions")), Is.Positive);
            Assert.That(profile.ProgressOf(Find("bane-of-the-dead")), Is.Positive);
            Assert.That(profile.IsDone(Find("not-a-coin-left")), Is.EqualTo(run.Hoard.Count == 0));

            CombatSim hasty = profile.StartRun(Easy(), 1);
            Play(hasty, 1, r => r.IsEscaping ? Bots.Toward(r, r.GatePosition) : Vector2.Zero);
            Assert.That(hasty.Hoard, Is.Not.Empty);
            Assert.That(Find("not-a-coin-left").CountIn(hasty), Is.Zero);
        }

        [Test]
        public void APausedRunShowsWhatItHasAddedSoFar()
        {
            var profile = new Profile();
            Win(profile);
            Quest quest = Find("bone-king");
            CombatSim run = profile.StartRun(Easy(), 2);
            while (run.BossesBeaten == 0)
            {
                if (run.IsChoosing) run.Choose(0);
                run.Step(Vector2.Zero);
            }

            Assert.That(profile.ProgressOf(quest), Is.EqualTo(1));
            Assert.That(profile.ProgressOf(quest, run), Is.EqualTo(2));
            // The phone puts the game in the background, which saves the run while it goes on.
            profile.Keep(run);
            Assert.That(profile.ProgressOf(quest, run), Is.EqualTo(2));
            Assert.That(profile.ProgressOf(quest), Is.EqualTo(2));
        }

        [Test]
        public void AStressTestCountsForNothing()
        {
            var profile = new Profile();
            CombatSim run = profile.StartRun(Easy(), 1);
            run.FillRoom = true;
            run.FillRoom = false;
            Play(run);
            profile.Keep(run);
            Assert.That(profile.Data.QuestProgress, Is.Empty);
            Assert.That(Quest.All.Where(q => !q.IsInTown).All(q => profile.ProgressOf(q, run) == 0));
        }

        [Test]
        public void ASaveFromBeforeQuestsKeepsEverything()
        {
            // Unity leaves fields that are missing in the file at their starting value.
            var data = new SaveData { Gold = 1234, DeepestDepth = 20, ChosenDepth = 20 };
            foreach (HeroClass heroClass in AllClasses)
                data.Heroes.Add(new HeroProgress { Class = heroClass.ToString(), Race = "elf", Level = 30 });
            var profile = new Profile(data);
            Assert.That(profile.Gold, Is.EqualTo(1234));
            Assert.That(profile.HeroCount, Is.EqualTo(AllClasses.Length));
            // What the player already owns counts at once.
            Assert.That(profile.CanClaim(Find("every-class")));
            Assert.That(profile.ProgressOf(Find("every-race")), Is.EqualTo(1));
            Assert.That(Profile.EpithetOf(profile.Party[0]), Is.Null);
        }

        [Test]
        public void ProgressSurvivesSavingAndUnknownQuests()
        {
            var profile = new Profile();
            Win(profile);
            profile.Claim(Find("first-steps"));
            profile.Data.QuestsClaimed.Add("from-the-future");
            profile.Data.QuestProgress.Add(new Rank { Id = "from-the-future", Value = 3 });
            profile.Party[0].Titles.Add("from-the-future");
            profile.Party[0].Title = "from-the-future";
            var options = new System.Text.Json.JsonSerializerOptions { IncludeFields = true, TypeInfoResolver = new SavedFields() };
            string json = System.Text.Json.JsonSerializer.Serialize(profile.Data, options);
            var loaded = new Profile(System.Text.Json.JsonSerializer.Deserialize<SaveData>(json, options));
            foreach (Quest quest in Quest.All)
            {
                Assert.That(loaded.ProgressOf(quest), Is.EqualTo(profile.ProgressOf(quest)), quest.Id);
                Assert.That(loaded.IsClaimed(quest), Is.EqualTo(profile.IsClaimed(quest)), quest.Id);
            }

            Assert.That(Profile.EpithetOf(loaded.Party[0]), Is.Null);
            Assert.That(loaded.NextTitle(loaded.Party[0]));
            Assert.That(Profile.EpithetOf(loaded.Party[0]), Is.Not.Null);
        }

        /// <summary>Leaves out what Unity's writer leaves out.</summary>
        private sealed class SavedFields : System.Text.Json.Serialization.Metadata.DefaultJsonTypeInfoResolver
        {
            public override System.Text.Json.Serialization.Metadata.JsonTypeInfo GetTypeInfo(Type type, System.Text.Json.JsonSerializerOptions options)
            {
                var info = base.GetTypeInfo(type, options);
                for (int i = info.Properties.Count - 1; i >= 0; i--)
                    if (info.Properties[i].AttributeProvider?.IsDefined(typeof(NonSerializedAttribute), false) == true) info.Properties.RemoveAt(i);
                return info;
            }
        }

        [Test, Explicit("Compares each quest card with the class's other cards, all taken to the highest level.")]
        public void CardReport([Values] HeroClass heroClass)
        {
            const int runs = 60;
            foreach (Upgrade card in Upgrade.All.Where(u => u.Class == heroClass).Prepend(null))
            {
                int won = 0;
                float time = 0f, damage = 0f;
                System.Threading.Tasks.Parallel.For(1, runs + 1, seed =>
                {
                    var config = new SimConfig { EnemyHealthScale = 1.6f, EnemyDamageScale = 1.6f };
                    var classes = new[] { heroClass }.Concat(new[] { HeroClass.Paladin, HeroClass.Ranger, HeroClass.Wizard, HeroClass.Cleric }
                        .Where(c => c != heroClass)).Take(4);
                    var run = new CombatSim(config, seed, classes.Select((c, i) =>
                    {
                        HeroStats stats = config.StatsFor(c).Clone();
                        for (int level = 0; i == 0 && card != null && level < Upgrade.MaxLevel; level++) card.ApplyTo(stats);
                        return new HeroSetup(c, stats) { AutoCast = true };
                    }).ToArray());
                    while (!run.IsOver && run.Time < 600f)
                    {
                        if (run.IsChoosing) run.Choose(0);
                        Bots.DecideAtGate(run);
                        run.Step(Bots.Kite(run));
                    }

                    lock (Quest.All)
                    {
                        if (run.Outcome == RunOutcome.Won) won++;
                        time += run.Time / runs;
                        damage += run.Heroes[0].DamageDealt / runs;
                    }
                });
                TestContext.WriteLine($"{heroClass} {card?.Name ?? "nothing",-22}{(card?.IsQuestCard == true ? "*" : " ")} won {won * 100 / runs}%, {time:0}s, own damage {damage:0}");
            }
        }
    }
}

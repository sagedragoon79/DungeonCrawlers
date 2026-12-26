using System.Linq;
using System.Numerics;
using System.Text.Json;
using DungeonCrawlers.Sim;
using NUnit.Framework;

namespace DungeonCrawlers.Tests
{
    public class ProfileTests
    {
        private const HeroClass Someone = HeroClass.Ranger;

        private static Profile ProfileWith(int level = 1, int gold = 0)
        {
            var profile = new Profile();
            profile.ProgressOf(Someone).Level = level;
            profile.Data.Gold = gold;
            return profile;
        }

        private static HeroStats StatsOf(Profile profile) => profile.Prepare(Someone, new SimConfig()).Stats;

        /// <summary>A run that ends in victory almost at once.</summary>
        private static CombatSim Win(Profile profile)
        {
            var config = new SimConfig { BossSeconds = 1f };
            config.Boss.Health = 1f;
            CombatSim run = profile.StartRun(config, 1);
            while (!run.IsOver && run.Time < 60f)
            {
                if (run.IsChoosing) run.Choose(0);
                run.Step(Vector2.Zero);
            }

            Assert.That(run.Outcome, Is.EqualTo(RunOutcome.Won));
            return run;
        }

        [Test]
        public void ANewProfilePlaysLikeAFreshParty()
        {
            var profile = new Profile();
            var config = new SimConfig();
            foreach (HeroClass heroClass in System.Enum.GetValues(typeof(HeroClass)))
            {
                HeroStats fresh = config.StatsFor(heroClass);
                HeroStats prepared = profile.Prepare(heroClass, config).Stats;
                Assert.That(prepared, Is.Not.SameAs(fresh));
                foreach (var field in typeof(HeroStats).GetFields())
                    Assert.That(field.GetValue(prepared), Is.EqualTo(field.GetValue(fresh)), $"{heroClass} {field.Name}");
            }
        }

        [Test]
        public void HeroesLevelUpDuringARunAndGrowStronger()
        {
            var sim = new CombatSim(new SimConfig { HeroExperienceScale = 100f }, 1);
            float health = sim.Heroes[0].Stats.MaxHealth;
            float damage = sim.Heroes[0].Stats.Damage;
            bool announced = false;
            while (sim.Heroes[0].Level == 1 && sim.Time < 60f)
            {
                sim.Step(Bots.Kite(sim));
                announced |= sim.Events.Any(e => e.Type == SimEventType.HeroLevelUp && e.Subject == 0);
            }

            Assert.That(announced);
            Assert.That(sim.Heroes.All(h => h.Level > 1 && h.StartingLevel == 1));
            Assert.That(sim.Heroes[0].Stats.MaxHealth, Is.GreaterThan(health));
            Assert.That(sim.Heroes[0].Stats.Damage, Is.GreaterThan(damage));
        }

        [Test]
        public void LevelsGainedDuringARunAreWorthTheSameAsLevelsBroughtIn()
        {
            HeroStats grown = StatsOf(ProfileWith());
            for (int level = 1; level < 12; level++) HeroLevels.Grow(grown, level, level + 1);
            HeroStats brought = StatsOf(ProfileWith(level: 12));
            Assert.That(grown.MaxHealth, Is.EqualTo(brought.MaxHealth).Within(0.01f));
            Assert.That(grown.Damage, Is.EqualTo(brought.Damage).Within(0.01f));
        }

        [Test]
        public void HeroesStopAtTheHighestLevel()
        {
            var profile = new Profile();
            foreach (HeroClass member in profile.Party) profile.ProgressOf(member).Level = HeroLevels.Max;
            CombatSim run = Win(profile);
            profile.Keep(run);
            Assert.That(profile.ProgressOf(profile.Party[0]).Level, Is.EqualTo(HeroLevels.Max));
            Assert.That(profile.ProgressOf(profile.Party[0]).Experience, Is.Zero);
        }

        [Test]
        public void KeepingARunTwiceCountsItOnce()
        {
            var profile = new Profile();
            CombatSim run = Win(profile);
            profile.Keep(run);
            Assert.That(profile.Gold, Is.EqualTo((int)run.Gold).And.GreaterThanOrEqualTo(run.Config.BossGold));
            Assert.That(profile.ProgressOf(profile.Party[0]).Level, Is.EqualTo(run.Heroes[0].Level).And.GreaterThan(1));

            profile.Data.Gold -= 50;
            profile.Keep(run);
            Assert.That(profile.Gold, Is.EqualTo((int)run.Gold - 50));
        }

        [Test]
        public void ARunKeptHalfwayStillAddsUpToItsTotal()
        {
            var profile = new Profile();
            CombatSim run = profile.StartRun(new SimConfig(), 3);
            for (int i = 0; i < 60 * 60 && !run.IsOver; i++)
            {
                if (run.IsChoosing) run.Choose(0);
                run.Step(Bots.Kite(run));
                if (i % 100 == 0) profile.Keep(run);
            }

            profile.Keep(run);
            Assert.That(run.Gold, Is.GreaterThan(5f));
            Assert.That(profile.Gold, Is.EqualTo((int)run.Gold));
        }

        [Test]
        public void AStressTestEarnsNothing()
        {
            var profile = new Profile();
            CombatSim run = profile.StartRun(new SimConfig(), 1);
            run.FillRoom = true;
            run.FillRoom = false;
            for (int i = 0; i < 1200; i++)
            {
                if (run.IsChoosing) run.Choose(0);
                run.Step(Bots.Kite(run));
            }

            Assert.That(run.Gold, Is.GreaterThan(0f));
            profile.Keep(run);
            Assert.That(profile.Gold, Is.Zero);
        }

        [Test]
        public void WinningOpensTheNextDepthOnly()
        {
            var profile = new Profile();
            profile.ChangeDepth(1);
            Assert.That(profile.Data.ChosenDepth, Is.EqualTo(1));
            profile.Keep(Win(profile));
            Assert.That(profile.Data.DeepestDepth, Is.EqualTo(2));
            profile.Keep(Win(profile));
            Assert.That(profile.Data.DeepestDepth, Is.EqualTo(2), "winning at depth 1 again opens nothing new");
            profile.ChangeDepth(5);
            Assert.That(profile.Data.ChosenDepth, Is.EqualTo(2));

            CombatSim deeper = profile.StartRun(new SimConfig(), 1);
            Assert.That(deeper.Config.EnemyHealthScale, Is.GreaterThan(1f));
            Assert.That(deeper.Config.GoldScale, Is.GreaterThan(1f));
        }

        [Test]
        public void SkillsCostPointsAndCanBeForgotten()
        {
            Profile profile = ProfileWith(level: 3);
            Skill might = Skill.All[0];
            float before = StatsOf(profile).Damage;
            Assert.That(profile.Learn(Someone, might));
            Assert.That(profile.Learn(Someone, might));
            Assert.That(profile.Learn(Someone, might), Is.False, "level 3 gives two points");
            Assert.That(StatsOf(profile).Damage, Is.GreaterThan(before));

            profile.ForgetSkills(Someone);
            Assert.That(profile.SkillPoints(Someone), Is.EqualTo(2));
            Assert.That(StatsOf(profile).Damage, Is.EqualTo(before));
        }

        [Test]
        public void AHeroAtTheHighestLevelCanLearnEverything([Values] HeroClass heroClass)
        {
            var profile = new Profile();
            profile.ProgressOf(heroClass).Level = HeroLevels.Max;
            foreach (Skill skill in Skill.All)
                for (int rank = 0; rank < skill.MaxRank; rank++) Assert.That(profile.Learn(heroClass, skill));
            foreach (Upgrade talent in Profile.Talents(heroClass)) Assert.That(profile.LearnTalent(talent), talent.Name);
            Assert.That(profile.SkillPoints(heroClass), Is.GreaterThanOrEqualTo(0));
            Assert.That(profile.Learn(heroClass, Skill.All[0]), Is.False);
        }

        [Test]
        public void ATalentStartsTheRunWithItsUpgrade()
        {
            Upgrade talent = Profile.Talents(Someone).First();
            Assert.That(ProfileWith(level: Skill.TalentLevel - 1).LearnTalent(talent), Is.False);

            Profile profile = ProfileWith(level: Skill.TalentLevel);
            HeroStats expected = StatsOf(profile).Clone();
            talent.ApplyTo(expected);
            Assert.That(profile.LearnTalent(talent));
            Assert.That(profile.LearnTalent(talent), Is.False);

            profile.SetPartyMember(0, Someone);
            Hero hero = profile.StartRun(new SimConfig(), 1).Heroes[0];
            Assert.That(hero.Upgrades[talent], Is.EqualTo(1));
            Assert.That(hero.Stats.Damage, Is.EqualTo(expected.Damage));
        }

        [Test]
        public void GearCostsMoreEachTimeAndMakesItsClassStronger()
        {
            Profile profile = ProfileWith(gold: Gear.CostAfter(0) + Gear.CostAfter(1) - 1);
            Gear weapon = Gear.All[0];
            float before = StatsOf(profile).Damage;
            Assert.That(Gear.CostAfter(1), Is.GreaterThan(Gear.CostAfter(0)));
            Assert.That(profile.Forge(Someone, weapon));
            Assert.That(profile.Forge(Someone, weapon), Is.False, "one gold short");
            Assert.That(profile.Gold, Is.EqualTo(Gear.CostAfter(1) - 1));
            Assert.That(StatsOf(profile).Damage, Is.GreaterThan(before));
            Assert.That(profile.GearRank(HeroClass.Wizard, weapon), Is.Zero);
        }

        [Test]
        public void NothingGoesPastItsHighestRank()
        {
            Profile profile = ProfileWith(gold: 1000000);
            foreach (Gear gear in Gear.All)
            {
                while (profile.Forge(Someone, gear)) { }
                Assert.That(profile.GearRank(Someone, gear), Is.EqualTo(gear.MaxRank));
            }

            foreach (GuildUpgrade upgrade in GuildUpgrade.All)
            {
                while (profile.Buy(upgrade)) { }
                Assert.That(profile.GuildRank(upgrade), Is.EqualTo(upgrade.MaxRank));
            }

            SimConfig plain = new SimConfig(), helped = profile.StartRun(new SimConfig(), 1).Config;
            Assert.That(helped.GoldScale, Is.GreaterThan(plain.GoldScale));
            Assert.That(helped.HeroExperienceScale, Is.GreaterThan(plain.HeroExperienceScale));
            Assert.That(helped.PickupRadius, Is.GreaterThan(plain.PickupRadius));
            Assert.That(helped.ReviveSeconds, Is.LessThan(plain.ReviveSeconds));
        }

        [Test]
        public void PrestigeIsChosenOnceAndOnlyWhenReady()
        {
            foreach (PrestigeClass prestige in PrestigeClass.All)
            {
                var profile = new Profile();
                HeroProgress hero = profile.ProgressOf(prestige.Class);
                hero.Level = HeroLevels.PrestigeLevel - 1;
                Assert.That(profile.ChoosePrestige(prestige), Is.False);
                hero.Level++;
                Assert.That(profile.ChoosePrestige(prestige), prestige.Id);
                Assert.That(profile.ChoosePrestige(prestige), Is.False);
                Assert.That(profile.Prepare(prestige.Class, new SimConfig()).Prestige, Is.SameAs(prestige));
            }
        }

        [Test]
        public void ASavedProfileComesBackTheSame()
        {
            Profile profile = ProfileWith(level: 9, gold: 5000);
            profile.Learn(Someone, Skill.All[1]);
            profile.LearnTalent(Profile.Talents(Someone).First());
            profile.Forge(Someone, Gear.All[0]);
            profile.Buy(GuildUpgrade.All[0]);
            profile.SetPartyMember(0, HeroClass.Cleric);

            var options = new JsonSerializerOptions { IncludeFields = true };
            string json = JsonSerializer.Serialize(profile.Data, options);
            var loaded = new Profile(JsonSerializer.Deserialize<SaveData>(json, options));
            Assert.That(loaded.Party, Is.EqualTo(profile.Party));
            Assert.That(JsonSerializer.Serialize(loaded.Data, options), Is.EqualTo(json));
            Assert.That(StatsOf(loaded).MaxHealth, Is.EqualTo(StatsOf(profile).MaxHealth));
        }

        [Test]
        public void ASaveWithUnknownNamesStillLoads()
        {
            var data = new SaveData { DeepestDepth = 999, ChosenDepth = -4 };
            data.Party.AddRange(new[] { "Plumber", "Cleric", "77" });
            data.Heroes.Add(new HeroProgress { Class = "Plumber" });
            HeroProgress hero = new HeroProgress { Class = Someone.ToString(), Level = 6, Prestige = "gone" };
            hero.Talents.Add("Gone");
            hero.Skills.Add(new Rank { Id = "gone", Value = 3 });
            data.Heroes.Add(hero);

            var profile = new Profile(data);
            Assert.That(profile.Party[1], Is.EqualTo(HeroClass.Cleric));
            Assert.That(profile.SkillPoints(Someone), Is.EqualTo(5), "points in removed skills come back");
            Assert.That(profile.PrestigeOf(Someone), Is.Null);
            Assert.That(profile.Data.ChosenDepth, Is.EqualTo(1));
            Assert.DoesNotThrow(() => profile.StartRun(new SimConfig(), 1));
        }

        [Test, Explicit("Prints how a casual player's first evenings go. Used to tune prices and depths.")]
        public void Campaign()
        {
            for (int player = 1; player <= 3; player++)
            {
                var profile = new Profile();
                TestContext.WriteLine($"Player {player}");
                for (int i = 1; i <= 25; i++)
                {
                    int level = profile.ProgressOf(profile.Party[0]).Level;
                    CombatSim run = Bots.PlayCasually(profile.StartRun(new SimConfig(), player * 100 + i), i);
                    profile.Keep(run);
                    TestContext.WriteLine($"  run {i}: depth {run.Config.Depth} {run.Outcome} at {run.Time:0}s, " +
                                          $"gold {run.Gold:0}, hero level {level} to {run.Heroes[0].Level}, run level {run.Level}");
                    if (run.Outcome == RunOutcome.Won) profile.ChangeDepth(1);
                    SpendEverything(profile);
                }
            }
        }

        private static void SpendEverything(Profile profile)
        {
            foreach (HeroClass member in profile.Party)
            {
                while (Skill.All.OrderBy(s => profile.SkillRank(member, s)).Any(s => profile.Learn(member, s))) { }
                foreach (Upgrade talent in Profile.Talents(member)) profile.LearnTalent(talent);
            }

            while (profile.Party.SelectMany(member => Gear.All, (member, gear) => (member, gear))
                   .OrderBy(x => profile.GearRank(x.member, x.gear)).Any(x => profile.Forge(x.member, x.gear))) { }
        }
    }
}

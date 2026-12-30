using System.Linq;
using System.Numerics;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using DungeonCrawlers.Sim;
using NUnit.Framework;

namespace DungeonCrawlers.Tests
{
    public class ProfileTests
    {
        private const HeroClass Someone = HeroClass.Ranger;

        private static Profile ProfileWith(int level = 1, int gold = 0)
        {
            Profile profile = Veteran();
            Hero(profile, Someone).Level = level;
            profile.Data.Gold = gold;
            return profile;
        }

        /// <summary>A save from before heroes had races, when the first hero of every class was free.</summary>
        private static Profile Veteran(SaveData data = null)
        {
            data ??= new SaveData();
            data.Version = 1;
            return new Profile(data);
        }

        /// <summary>Hires until the player has this many heroes of a class.</summary>
        private static void Gather(Profile profile, HeroClass heroClass, int count)
        {
            int gold = profile.Gold;
            for (int i = 0; i < 10000 && profile.CountOf(heroClass) < count; i++)
            {
                profile.Data.Gold = 1000000;
                // The tavern offers classes the player does not have until all are found.
                HeroProgress offer = profile.Data.Offers.Find(o => o.Type == heroClass || profile.CountOf(o.Type) == 0);
                if (offer == null) profile.BuyNewOffers();
                else Assert.That(profile.Hire(offer));
            }

            Assert.That(profile.CountOf(heroClass), Is.EqualTo(count));
            profile.Data.Gold = gold;
        }

        /// <summary>The first hero of a class.</summary>
        private static HeroProgress Hero(Profile profile, HeroClass heroClass) =>
            profile.Roster.First(h => h.Type == heroClass && h.Number == 1);

        private static HeroStats StatsOf(Profile profile) => profile.Prepare(Hero(profile, Someone), new SimConfig()).Stats;

        /// <summary>A run that ends in victory almost at once.</summary>
        private static CombatSim Win(Profile profile)
        {
            var config = new SimConfig { BossSeconds = 1f };
            config.Boss.Health = 1f;
            CombatSim run = profile.StartRun(config, 1);
            while (!run.IsOver && run.Time < 60f)
            {
                if (run.IsChoosing) run.Choose(0);
                Bots.DecideAtGate(run);
                run.Step(run.IsEscaping ? Bots.ToHoardOrGate(run) : Vector2.Zero);
            }

            Assert.That(run.Outcome, Is.EqualTo(RunOutcome.Won));
            return run;
        }

        [Test]
        public void ARunIsRecordedWithItsPartyDepthAndResult()
        {
            var profile = new Profile(new SaveData { DeepestDepth = 3, ChosenDepth = 2 });
            CombatSim run = Win(profile);
            RunRecord record = RunRecord.Of(run, profile, new System.DateTime(2026, 12, 26, 13, 5, 0));

            Assert.That(record.EndedAt, Is.EqualTo("2026-12-26T13:05:00"));
            Assert.That(record.Result, Is.EqualTo("Won"));
            Assert.That(record.Depth, Is.EqualTo(2));
            Assert.That(record.BossHealth, Is.Zero);
            Assert.That(record.Heroes.Select(h => h.Class), Is.EqualTo(run.Heroes.Select(h => h.Class.ToString())));
            Assert.That(record.Heroes.Select(h => h.Damage), Is.EqualTo(run.Heroes.Select(h => h.DamageDealt)));
        }

        [Test]
        public void ARecordSaysWhatHurtTheHeroesAndBroughtThemDown()
        {
            var profile = new Profile(new SaveData { DeepestDepth = 8, ChosenDepth = 8 });
            CombatSim run = profile.StartRun(new SimConfig(), 3);
            Bots.PlayCasually(run, 3);
            Assert.That(run.Outcome, Is.EqualTo(RunOutcome.Lost));

            // Written and read again, as the file is.
            var options = new System.Text.Json.JsonSerializerOptions { IncludeFields = true };
            string line = System.Text.Json.JsonSerializer.Serialize(RunRecord.Of(run, profile, System.DateTime.Now), options);
            RunRecord record = System.Text.Json.JsonSerializer.Deserialize<RunRecord>(line, options);
            Assert.That(record.Heroes.Sum(h => h.Falls.Count), Is.EqualTo(run.HeroesFallen));
            foreach (HeroRecord hero in record.Heroes)
            {
                Assert.That(hero.Falls, Is.Not.Empty);
                Assert.That(hero.HurtBy, Is.Not.Empty.And.Ordered.Descending.By(nameof(HurtRecord.HealthLost)));
                Assert.That(hero.Falls.Select(f => f.Source).Distinct(), Is.SubsetOf(hero.HurtBy.Select(h => h.Source)));
                Assert.That(hero.Falls.All(f => f.At > 0f && f.At <= run.Time));
            }
        }

        [Test]
        public void ARunRecordedBeforeThatStillReads()
        {
            const string line = "{\"EndedAt\":\"2026-12-27T14:05:00\",\"Result\":\"Lost\",\"Depth\":17,\"Seconds\":1235.0,\"TrapsDisarmed\":2," +
                                "\"Heroes\":[{\"Name\":\"Pip\",\"Class\":\"Rogue\",\"Damage\":10.5,\"DownAtEnd\":true}]}";
            var record = System.Text.Json.JsonSerializer.Deserialize<RunRecord>(line, new System.Text.Json.JsonSerializerOptions { IncludeFields = true });
            Assert.That((record.Depth, record.TrapsDisarmed, record.ChestTrapsDisarmed, record.MimicsMet), Is.EqualTo((17, 2, 0, 0)));
            Assert.That((record.Heroes[0].Damage, record.Heroes[0].HurtBy.Count, record.Heroes[0].Falls.Count), Is.EqualTo((10.5f, 0, 0)));
        }

        [Test]
        public void LeavingInTheMiddleIsRecordedAsQuit()
        {
            var profile = new Profile();
            CombatSim run = profile.StartRun(new SimConfig(), 1);
            Assert.That(RunRecord.Of(run, profile, System.DateTime.Now).Result, Is.EqualTo("Quit"));
        }

        [Test]
        public void EachHeroRemembersTheirOwnAutoCast()
        {
            var profile = new Profile();
            CombatSim first = profile.StartRun(new SimConfig(), 1);
            Assert.That(first.AutoCast, "auto-cast starts on for everyone");

            profile.SetAutoCast(first, 0, false);
            Assert.That(first.Heroes[0].AutoCast, Is.False);
            CombatSim next = profile.StartRun(new SimConfig(), 2);
            Assert.That(next.Heroes.Select(h => h.AutoCast), Is.EqualTo(new[] { false, true, true, true }));
        }

        [Test]
        public void ANewProfilePlaysLikeAFreshParty()
        {
            Profile profile = Veteran();
            var config = new SimConfig();
            foreach (HeroClass heroClass in System.Enum.GetValues(typeof(HeroClass)))
            {
                HeroStats fresh = config.StatsFor(heroClass).Clone();
                Hero(profile, heroClass).People.ApplyTo(fresh);
                HeroStats prepared = profile.Prepare(Hero(profile, heroClass), config).Stats;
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
        public void AFallenHeroEarnsNoExperienceUntilRevived()
        {
            var sim = new CombatSim(new SimConfig { EnemyDamageScale = 0f }, 1);
            Hero fallen = sim.Heroes[0], standing = sim.Heroes[1];
            for (int i = 0; i < 60 * 30; i++)
            {
                if (sim.IsChoosing) sim.Choose(0);
                fallen.IsDown = true;
                fallen.ReviveProgress = 0f;
                sim.Step(Bots.Kite(sim));
            }

            Assert.That(standing.Level > 1 || standing.Experience > 0f);
            Assert.That(fallen.Level, Is.EqualTo(1));
            Assert.That(fallen.Experience, Is.Zero);

            fallen.IsDown = false;
            for (int i = 0; i < 60 * 15; i++)
            {
                if (sim.IsChoosing) sim.Choose(0);
                sim.Step(Bots.Kite(sim));
            }

            Assert.That(fallen.Level > 1 || fallen.Experience > 0f);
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
            foreach (HeroProgress member in profile.Party) member.Level = HeroLevels.Max;
            CombatSim run = Win(profile);
            profile.Keep(run);
            Assert.That(profile.Party[0].Level, Is.EqualTo(HeroLevels.Max));
            Assert.That(profile.Party[0].Experience, Is.Zero);
        }

        [Test]
        public void KeepingARunTwiceCountsItOnce()
        {
            var profile = new Profile();
            CombatSim run = Win(profile);
            profile.Keep(run);
            Assert.That(profile.Gold, Is.EqualTo((int)run.Gold).And.GreaterThanOrEqualTo(run.Config.BossGold));
            Assert.That(profile.Party[0].Level, Is.EqualTo(run.Heroes[0].Level).And.GreaterThan(1));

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
            Assert.That(profile.Learn(Hero(profile, Someone), might));
            Assert.That(profile.Learn(Hero(profile, Someone), might));
            Assert.That(profile.Learn(Hero(profile, Someone), might), Is.False, "level 3 gives two points");
            Assert.That(StatsOf(profile).Damage, Is.GreaterThan(before));

            profile.ForgetSkills(Hero(profile, Someone));
            Assert.That(profile.SkillPoints(Hero(profile, Someone)), Is.EqualTo(2));
            Assert.That(StatsOf(profile).Damage, Is.EqualTo(before));
        }

        [Test]
        public void AHeroAtTheHighestLevelCanLearnEverything([Values] HeroClass heroClass)
        {
            Profile profile = Veteran();
            Hero(profile, heroClass).Level = HeroLevels.Max;
            foreach (Skill skill in Skill.All)
                for (int rank = 0; rank < skill.MaxRank; rank++) Assert.That(profile.Learn(Hero(profile, heroClass), skill));
            foreach (Upgrade talent in Profile.Talents(heroClass))
            {
                Assert.That(profile.LearnTalent(Hero(profile, heroClass), talent), talent.Name);
                Assert.That(profile.LearnTalent(Hero(profile, heroClass), talent), talent.Name);
                Assert.That(profile.LearnTalent(Hero(profile, heroClass), talent), Is.False, "two levels are the most");
            }

            Assert.That(profile.SkillPoints(Hero(profile, heroClass)), Is.GreaterThanOrEqualTo(0));
            Assert.That(profile.Learn(Hero(profile, heroClass), Skill.All[0]), Is.False);
        }

        [Test]
        public void ATalentStartsTheRunWithItsUpgrade()
        {
            Upgrade talent = Profile.Talents(Someone).First();
            Profile profile = ProfileWith(level: Skill.TalentLevel - 1);
            HeroProgress learner = Hero(profile, Someone);
            Assert.That(profile.LearnTalent(learner, talent), Is.False);
            learner.Level++;

            HeroStats expected = StatsOf(profile).Clone();
            talent.ApplyTo(expected);
            Assert.That(profile.LearnTalent(learner, talent));
            Assert.That(profile.LearnTalent(learner, talent), Is.False);

            int place = System.Array.IndexOf(profile.Party, learner);
            CombatSim run = profile.StartRun(new SimConfig(), 1);
            Hero hero = run.Heroes[place];
            foreach (PartyTrait trait in run.Traits.Active) trait.ApplyTo(learner.Type, expected);
            Assert.That(hero.Upgrades[talent], Is.EqualTo(1));
            Assert.That(hero.Stats.Damage, Is.EqualTo(expected.Damage).Within(0.001f));
        }

        [Test]
        public void FourOfTheSameClassAreFourHeroes()
        {
            var profile = new Profile();
            Gather(profile, Someone, 4);
            foreach (HeroProgress hero in profile.Roster) hero.Level = 1;
            for (int i = 0; i < 4; i++) profile.SetPartyMember(i, Someone);
            Assert.That(profile.Party.Select(h => h.Type), Is.All.EqualTo(Someone));
            Assert.That(profile.Party.Select(h => h.Number), Is.EquivalentTo(new[] { 1, 2, 3, 4 }));

            HeroProgress first = profile.Party[0];
            first.Level = 5;
            Assert.That(profile.Learn(first, Skill.All[0]));
            Item weapon = GiveWeapon(profile, first);
            foreach (HeroProgress other in profile.Party.Skip(1))
            {
                Assert.That(profile.WornBy(other, ItemSlot.Weapon), Is.Null);
                Assert.That(profile.SkillPoints(other), Is.Zero);
                Assert.That(profile.Wear(other, weapon), Is.False, "one item is only for one hero");
            }

            CombatSim run = Win(profile);
            profile.Keep(run);
            Assert.That(first.Level, Is.EqualTo(run.Heroes[0].Level).And.GreaterThan(profile.Party[1].Level));
        }

        [Test]
        public void HeroesWaitInTownWithTheirGearUntilTheyArePickedAgain()
        {
            var profile = new Profile { Data = { Gold = 1000 } };
            int other = System.Array.FindIndex(profile.Party, h => h.Type != Someone);
            HeroClass before = profile.Party[other].Type;
            Gather(profile, Someone, 2);
            profile.SetPartyMember(other, Someone);
            HeroProgress second = profile.Party[other];
            Item weapon = GiveWeapon(profile, second);

            profile.SetPartyMember(other, before);
            Assert.That(profile.Roster, Has.Member(second));
            profile.SetPartyMember(other, Someone);
            Assert.That(profile.Party[other], Is.SameAs(second));
            Assert.That(profile.WornBy(second, ItemSlot.Weapon), Is.SameAs(weapon));
        }

        [Test]
        public void PickingTheSameClassAgainMovesToItsNextHero()
        {
            var profile = new Profile { Data = { Gold = 1000 } };
            int place = System.Array.FindIndex(profile.Party, h => h.Type == Someone);
            int other = (place + 1) % 4;
            HeroClass before = profile.Party[other].Type;
            Gather(profile, Someone, 2);
            HeroProgress first = profile.Party[place];
            profile.SetPartyMember(other, Someone);
            HeroProgress second = profile.Party[other];
            profile.SetPartyMember(other, before);

            profile.SetPartyMember(place, Someone);
            Assert.That(profile.Party[place], Is.SameAs(second));
            profile.SetPartyMember(place, Someone);
            Assert.That(profile.Party[place], Is.SameAs(first));
        }

        [Test]
        public void NothingGoesPastItsHighestRank()
        {
            Profile profile = ProfileWith(gold: 100000000);
            foreach (GreatWork work in GreatWork.All)
            {
                int before = profile.Gold;
                Assert.That(profile.Build(work), work.Name);
                Assert.That(before - profile.Gold, Is.EqualTo(work.CostAfter(0)));
                if (work == GreatWork.HallOfHeroes) continue;
                while (profile.Build(work)) { }
                Assert.That(profile.WorkRank(work), Is.EqualTo(work.MaxRank));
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
                Profile profile = Veteran();
                HeroProgress hero = Hero(profile, prestige.Class);
                hero.Level = HeroLevels.PrestigeLevel - 1;
                Assert.That(profile.ChoosePrestige(hero, prestige), Is.False);
                hero.Level++;
                Assert.That(profile.ChoosePrestige(hero, prestige), prestige.Id);
                Assert.That(profile.ChoosePrestige(hero, prestige), Is.False);
                Assert.That(profile.Prepare(hero, new SimConfig()).Prestige, Is.SameAs(prestige));
            }
        }

        /// <summary>Writes the same fields as Unity's JSON writer.</summary>
        private static readonly JsonSerializerOptions LikeUnity = new JsonSerializerOptions
        {
            IncludeFields = true,
            TypeInfoResolver = new DefaultJsonTypeInfoResolver
            {
                Modifiers =
                {
                    type =>
                    {
                        for (int i = type.Properties.Count - 1; i >= 0; i--)
                            if (type.Properties[i].AttributeProvider is FieldInfo field && field.IsDefined(typeof(System.NonSerializedAttribute))) type.Properties.RemoveAt(i);
                    }
                }
            }
        };

        [Test]
        public void ASavedProfileComesBackTheSame()
        {
            Profile profile = ProfileWith(level: 9, gold: 5000);
            profile.Learn(Hero(profile, Someone), Skill.All[1]);
            profile.LearnTalent(Hero(profile, Someone), Profile.Talents(Someone).First());
            GiveWeapon(profile, Hero(profile, Someone));
            Assert.That(profile.BuyMystery(Hero(profile, Someone), ItemSlot.Charm), Is.Not.Null);
            profile.Buy(GuildUpgrade.All[0]);
            profile.SetPartyMember(0, HeroClass.Cleric);
            profile.Party[0].Level = 4;
            profile.Party[0].PrestigeChanges = 3;

            string json = JsonSerializer.Serialize(profile.Data, LikeUnity);
            var loaded = new Profile(JsonSerializer.Deserialize<SaveData>(json, LikeUnity));
            Assert.That(loaded.Party.Select(loaded.TitleOf), Is.EqualTo(profile.Party.Select(profile.TitleOf)));
            Assert.That(JsonSerializer.Serialize(loaded.Data, LikeUnity), Is.EqualTo(json));
            Assert.That(StatsOf(loaded).MaxHealth, Is.EqualTo(StatsOf(profile).MaxHealth));
        }

        [Test]
        public void ASaveWithUnknownNamesStillLoads()
        {
            var data = new SaveData { DeepestDepth = 999, ChosenDepth = -4 };
            data.Party.AddRange(new[] { "Plumber 1", "Cleric 1", "Cleric 1", "77 1" });
            data.Heroes.Add(new HeroProgress { Class = "Plumber" });
            HeroProgress hero = new HeroProgress { Class = Someone.ToString(), Level = 6, Prestige = "gone" };
            hero.Talents.Add("Gone");
            hero.Skills.Add(new Rank { Id = "gone", Value = 3 });
            data.Heroes.Add(hero);
            data.Heroes.Add(new HeroProgress { Class = "Wizard", Race = "merfolk" });
            data.Offers.Add(new HeroProgress { Class = "Plumber", Race = "elf" });
            data.Offers.Add(new HeroProgress { Class = "Bard", Race = "merfolk" });

            var profile = new Profile(data);
            Assert.That(profile.Party[1].Type, Is.EqualTo(HeroClass.Cleric));
            Assert.That(profile.Party, Is.Unique);
            Assert.That(profile.Roster.Select(h => h.Class), Has.None.EqualTo("Plumber"));
            Assert.That(profile.Data.Heroes.Select(h => h.Class), Has.Some.EqualTo("Plumber"), "kept for a version that knows them");
            Assert.That(profile.SkillPoints(Hero(profile, Someone)), Is.EqualTo(5), "points in removed skills come back");
            Assert.That(profile.PrestigeOf(Hero(profile, Someone)), Is.Null);
            Assert.That(profile.Data.ChosenDepth, Is.EqualTo(1));
            Assert.That(Hero(profile, HeroClass.Wizard).Race, Is.EqualTo("merfolk"), "kept for a version that knows it");
            Assert.That(profile.Data.Offers, Is.Empty);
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
                    int level = profile.Party[0].Level;
                    CombatSim run = Bots.PlayCasually(profile.StartRun(new SimConfig(), player * 100 + i), i);
                    profile.Keep(run);
                    TestContext.WriteLine($"  run {i}: depth {run.Config.Depth} {run.Outcome} at {run.Time:0}s, " +
                                          $"gold {run.Gold:0}, hero level {level} to {run.Heroes[0].Level}, run level {run.Level}");
                    if (run.Outcome == RunOutcome.Won) profile.ChangeDepth(1);
                    SpendEverything(profile);
                }
            }
        }

        internal static void SpendEverything(Profile profile)
        {
            foreach (Quest quest in Quest.All) profile.Claim(quest);
            foreach (HeroProgress member in profile.Party)
            {
                while (Skill.All.OrderBy(s => profile.SkillRank(member, s)).Any(s => profile.Learn(member, s))) { }
                foreach (Upgrade talent in Profile.Talents(member.Type)) profile.LearnTalent(member, talent);
            }

            profile.WearBest();
            profile.DisenchantLeftovers();
            // Half goes into new items for the weakest slot, the rest into the bonuses of what they wear.
            int budget = profile.Gold / 2;
            while (profile.MysteryPrice(ItemSlot.Weapon) <= profile.Gold - budget)
            {
                (HeroProgress member, ItemSlot slot) = profile.Party.SelectMany(m => ItemRoller.PlacesAt(profile.SmithLevel), (m, s) => (m, s))
                    .Where(x => x.s != ItemSlot.Offhand || profile.WornBy(x.m, ItemSlot.Weapon)?.Kind.IsTwoHanded != true)
                    .OrderBy(x => profile.WornBy(x.m, x.s) is Item worn ? worn.Level + 3 * (int)worn.Quality : 0).First();
                profile.BuyMystery(member, slot);
                profile.WearBest();
            }

            foreach (HeroProgress member in profile.Party)
            foreach (Item item in Profile.WornItems(member).Where(i => i.Quality >= Rarity.Rare).ToArray())
            {
                if (item.Level <= profile.SmithLevel - 3) profile.Reforge(item);
                int worst = item.Affixes.IndexOf(item.Affixes.OrderBy(a => Affix.Find(a.Id).WorthOf(a.Value)).First());
                if (item.Rerolls < 3) profile.Reroll(item, worst, member);
            }

            profile.SellLeftovers();
        }

        /// <summary>Makes a rare weapon for a hero and puts it into their hands.</summary>
        private static Item GiveWeapon(Profile profile, HeroProgress hero)
        {
            Item weapon = ItemRoller.Make(new SimRandom(5), 1, hero.Type, ItemSlot.Weapon, Rarity.Rare);
            profile.Data.Bag.Add(weapon);
            Assert.That(profile.Wear(hero, weapon));
            return weapon;
        }
    }
}

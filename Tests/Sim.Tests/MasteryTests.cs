using System;
using System.Linq;
using System.Numerics;
using DungeonCrawlers.Sim;
using NUnit.Framework;

namespace DungeonCrawlers.Tests
{
    /// <summary>What waits above level 30 and below depth 20, and the great works that cost a fortune.</summary>
    public class MasteryTests
    {
        /// <summary>A player from before there was anything above level 30.</summary>
        private static Profile Rich(int level = 30, int gold = 1080000, int gear = 0)
        {
            var profile = new Profile(new SaveData { Version = 1, Gold = gold, DeepestDepth = 19, ChosenDepth = 18 });
            foreach (HeroProgress hero in profile.Roster)
            {
                hero.Level = level;
                if (gear > 0) Wardrobe.Dress(profile, hero, Rarity.Rare, gear);
                foreach (Skill skill in Skill.All) hero.Skills.Add(new Rank { Id = skill.Id, Value = Skill.BasicRanks });
                foreach (Upgrade talent in Profile.Talents(hero.Type)) hero.Talents.Add(talent.Name);
                hero.Prestige = PrestigeClass.For(hero.Type)[0].Id;
            }

            return new Profile(profile.Data);
        }

        [Test]
        public void ThePaceUpToLevelThirtyIsTheSameAsBefore()
        {
            for (int level = 1; level < 30; level++)
                Assert.That(HeroLevels.ExperienceForNext(level), Is.EqualTo((int)(60f * MathF.Pow(level, 1.4f))));
            for (int level = 30; level < HeroLevels.Max; level++)
                Assert.That(HeroLevels.ExperienceForNext(level + 1), Is.GreaterThan(HeroLevels.ExperienceForNext(level)));
        }

        [Test]
        public void AVeteranGoesOnFromLevelThirtyWithoutLosingAnything()
        {
            Profile profile = Rich();
            Assert.That(profile.Gold, Is.EqualTo(1080000));
            HeroProgress hero = profile.Party[0];
            Assert.That(profile.SkillPoints(hero), Is.EqualTo(1));
            Assert.That(Profile.WornItems(hero).Count(), Is.InRange(11, 12));
            Assert.That(profile.Learn(hero, Skill.All[0]), "mastery begins at level 30");
            Assert.That(profile.CanPrestige(hero), Is.False);

            CombatSim run = profile.StartRun(new SimConfig { HeroExperienceScale = 1000f }, 1);
            while (run.Heroes[0].Level == 30 && run.Time < 60f)
            {
                if (run.IsChoosing) run.Choose(0);
                foreach (Hero standing in run.Heroes) standing.Health = standing.Stats.MaxHealth;
                run.Step(Bots.Kite(run));
            }

            profile.Keep(run);
            Assert.That(hero.Level, Is.GreaterThan(30));
        }

        [Test]
        public void SkillsCanOnlyBeMasteredFromLevelThirty()
        {
            Profile profile = Rich(level: 29);
            HeroProgress hero = profile.Party[0];
            hero.Talents.Clear();
            Assert.That(profile.SkillPoints(hero), Is.GreaterThan(0));
            Assert.That(profile.CanLearn(hero, Skill.All[0]), Is.False);
            hero.Level = 30;
            Assert.That(profile.CanLearn(hero, Skill.All[0]));
        }

        [Test]
        public void EachChangeOfPrestigeClassCostsTheSameHeroTwiceAsMuch()
        {
            Profile profile = Rich(gold: 35000);
            HeroProgress hero = profile.Party[0], other = profile.Party[1];
            PrestigeClass[] classes = PrestigeClass.For(hero.Type).ToArray();
            Assert.That(profile.ChangePrestige(hero, classes[0]), Is.False, "nothing would change");
            Assert.That(profile.ChangePrestige(hero, PrestigeClass.For(other.Type)[0]), Is.False);

            Assert.That(profile.ChangePrestige(hero, classes[1]));
            Assert.That(profile.PrestigeOf(hero), Is.SameAs(classes[1]));
            Assert.That(profile.Gold, Is.EqualTo(25000));
            Assert.That(profile.ChangePrestige(hero, classes[2]));
            Assert.That(profile.Gold, Is.EqualTo(5000));
            Assert.That(profile.ChangePrestige(hero, classes[0]), Is.False, "too expensive");
            Assert.That(profile.PrestigeOf(hero), Is.SameAs(classes[2]));

            Assert.That(Profile.PrestigeChangeCost(hero), Is.EqualTo(40000));
            Assert.That(Profile.PrestigeChangeCost(other), Is.EqualTo(10000), "every hero has their own price");
            Assert.That(hero.Level, Is.EqualTo(30));
            Assert.That(Profile.WornItems(hero).Count(), Is.InRange(11, 12));
        }

        [Test]
        public void AChangeOfPrestigeClassNeverCostsMoreThanAHundredThousand()
        {
            Assert.That(Enumerable.Range(0, 7).Select(Profile.PrestigeChangeCostAfter),
                Is.EqualTo(new[] { 10000, 20000, 40000, 80000, 100000, 100000, 100000 }));

            Profile profile = Rich(gold: 100000);
            HeroProgress hero = profile.Party[0];
            // Someone who changed often before there was a limit.
            hero.PrestigeChanges = 9;
            Assert.That(profile.ChangePrestige(hero, PrestigeClass.For(hero.Type)[1]));
            Assert.That(profile.Gold, Is.Zero);
            hero.PrestigeChanges = int.MaxValue;
            Assert.That(Profile.PrestigeChangeCost(hero), Is.EqualTo(100000));
        }

        [Test]
        public void TheFirstPrestigeClassIsFreeAndNeverAChange()
        {
            Profile profile = Rich();
            HeroProgress hero = profile.Party[0];
            hero.Prestige = "";
            PrestigeClass choice = PrestigeClass.For(hero.Type)[0];
            Assert.That(profile.ChangePrestige(hero, choice), Is.False);
            Assert.That(profile.ChoosePrestige(hero, choice));
            Assert.That(profile.Gold, Is.EqualTo(1080000));
            Assert.That(hero.PrestigeChanges, Is.Zero);
        }

        [Test]
        public void AChangeGivesUpTheSecondPrestigeClassAndLetsItBeChosenAgain()
        {
            Profile profile = Rich(level: HeroLevels.SecondPrestigeLevel);
            HeroProgress hero = profile.Roster.First(h => h.Type == HeroClass.Druid);
            PrestigeClass bear = PrestigeClass.Find("shapeshifter"), storm = PrestigeClass.Find("stormcaller");
            PrestigeClass third = PrestigeClass.For(HeroClass.Druid).Single(p => p != bear && p != storm);
            hero.Prestige = bear.Id;
            Assert.That(profile.ChoosePrestige(hero, third));

            Assert.That(profile.ChangePrestige(hero, storm), "even one that clashes with the class before");
            Assert.That(profile.PrestigeOf(hero), Is.SameAs(storm));
            Assert.That(profile.SecondPrestigeOf(hero), Is.Null);
            int gold = profile.Gold;
            Assert.That(profile.ChoosePrestige(hero, third));
            Assert.That(profile.Gold, Is.EqualTo(gold));

            Assert.That(profile.ChangePrestige(hero, storm), "keeps the first and gives up the second");
            Assert.That(profile.PrestigeOf(hero), Is.SameAs(storm));
            Assert.That(profile.CanChoose(hero, third));
            Assert.That(profile.Prepare(hero, new SimConfig()).Prestige, Is.SameAs(storm));
        }

        [Test]
        public void ASecondPrestigeClassComesOnTopOfTheFirst()
        {
            foreach (HeroClass heroClass in Enum.GetValues<HeroClass>())
            foreach (PrestigeClass first in PrestigeClass.For(heroClass))
            foreach (PrestigeClass second in PrestigeClass.For(heroClass))
            {
                Profile profile = Rich(level: HeroLevels.SecondPrestigeLevel - 1);
                HeroProgress hero = profile.Roster.First(h => h.Type == heroClass);
                hero.Prestige = first.Id;
                Assert.That(profile.CanPrestige(hero), Is.False);
                hero.Level++;
                Assert.That(profile.CanPrestige(hero));
                Assert.That(profile.ChoosePrestige(hero, second), Is.EqualTo(first.GoesWith(second)), $"{first.Id} and {second.Id}");
                if (!first.GoesWith(second)) continue;
                Assert.That(profile.PrestigeOf(hero), Is.SameAs(first));
                Assert.That(profile.SecondPrestigeOf(hero), Is.SameAs(second));
                Assert.That(profile.CanPrestige(hero), Is.False);

                HeroStats one = profile.Prepare(hero, new SimConfig()).Stats;
                // Apart from the ability, it does not matter which one came first.
                if (first.BringsAbility && second.BringsAbility) continue;
                (hero.Prestige, hero.SecondPrestige) = (hero.SecondPrestige, hero.Prestige);
                HeroStats other = profile.Prepare(hero, new SimConfig()).Stats;
                foreach (var field in typeof(HeroStats).GetFields().Where(f => !f.IsStatic))
                    Assert.That(field.GetValue(one), Is.EqualTo(field.GetValue(other)), $"{first.Id} and {second.Id}: {field.Name}");
            }
        }

        [Test]
        public void AHeroCannotAttackInTwoNewWays()
        {
            PrestigeClass bear = PrestigeClass.Find("shapeshifter"), storm = PrestigeClass.Find("stormcaller");
            Assert.That(bear.GoesWith(storm), Is.False);
            Assert.That(bear.GoesWith(bear), Is.False);
            Assert.That(PrestigeClass.All.All(p => PrestigeClass.For(p.Class).Any(p.GoesWith)), "everyone has a second one to take");
        }

        [TestCase("pyromancer", "archmage", Signature.Blastnova, ShotStyle.Fireball)]
        [TestCase("archmage", "pyromancer", Signature.TimeStop, ShotStyle.Missile)]
        [TestCase("cryomancer", "pyromancer", Signature.Blizzard, ShotStyle.Frostbolt)]
        public void TheFirstPrestigeClassDecidesTheAbility(string first, string second, Signature signature, ShotStyle shot)
        {
            HeroStats stats = new SimConfig().Wizard.Clone();
            PrestigeClass.ApplyTo(stats, PrestigeClass.Find(first), PrestigeClass.Find(second));
            Assert.That(stats.Signature, Is.EqualTo(signature));
            Assert.That(stats.Shot, Is.EqualTo(shot));
            Assert.That(stats.BurnPower, Is.EqualTo(3f), "the second one still helps");
        }

        [Test]
        public void ACryomancerWhoIsAPyromancerTooStillBurns()
        {
            Profile profile = Rich(level: HeroLevels.SecondPrestigeLevel);
            HeroProgress wizard = profile.Roster.First(h => h.Type == HeroClass.Wizard);
            wizard.Prestige = "pyromancer";
            Assert.That(profile.ChoosePrestige(wizard, PrestigeClass.Find("cryomancer")));
            Assert.That(profile.Prepare(wizard, new SimConfig()).Stats.OnHit, Is.EqualTo(Ailments.Burn | Ailments.Slow));
        }

        [Test]
        public void ATalentCanStartAtItsSecondLevelFromLevelFifty()
        {
            Profile profile = Rich(level: HeroLevels.DeepTalentLevel - 1);
            HeroProgress hero = profile.Party[0];
            Upgrade talent = Profile.Talents(hero.Type).First();
            Assert.That(profile.LearnTalent(hero, talent), Is.False);
            hero.Level++;
            int points = profile.SkillPoints(hero);
            Assert.That(profile.LearnTalent(hero, talent));
            Assert.That(profile.SkillPoints(hero), Is.EqualTo(points - Skill.TalentPoints));
            Assert.That(profile.StartRun(new SimConfig(), 1).Heroes[0].Upgrades[talent], Is.EqualTo(2));
        }

        [Test]
        public void GoldGrowsMoreSlowlyThanExperienceFarDown()
        {
            for (int depth = 1; depth < Depths.Max; depth++)
            {
                Assert.That(Depths.GoldAt(depth + 1), Is.GreaterThan(Depths.GoldAt(depth)));
                Assert.That(Depths.HealthAt(depth + 1), Is.GreaterThan(Depths.HealthAt(depth)));
                Assert.That(Depths.DamageAt(depth + 1), Is.GreaterThan(Depths.DamageAt(depth)));
                if (depth < 10) Assert.That(Depths.GoldAt(depth + 1), Is.EqualTo(Depths.ExperienceAt(depth + 1)).Within(0.01f));
            }

            Assert.That(Depths.GoldAt(18), Is.EqualTo(Depths.ExperienceAt(18) / 2f).Within(3f));
        }

        [Test]
        public void TheWarRoomGivesCardsBeforeAnyoneLevelsUp()
        {
            Profile profile = Rich();
            Assert.That(profile.Build(GreatWork.WarRoom));
            Assert.That(profile.Build(GreatWork.WarRoom));
            CombatSim run = profile.StartRun(new SimConfig(), 1);
            int cards = 0;
            for (int i = 0; i < 5; i++)
            {
                run.Step(Vector2.Zero);
                if (!run.IsChoosing) continue;
                run.Choose(0);
                cards++;
                if (!run.IsChoosing) continue;
                run.Choose(0);
                cards++;
            }

            Assert.That(cards, Is.EqualTo(2));
            Assert.That(run.Level, Is.EqualTo(1));
        }

        [Test]
        public void TheRunicAnvilAddsASocket()
        {
            Profile profile = Rich();
            int before = profile.Sockets(profile.Party[0]);
            Assert.That(profile.Build(GreatWork.RunicAnvil));
            Assert.That(profile.Sockets(profile.Party[0]), Is.EqualTo(before + 1));
            profile.TakeOff(profile.Party[0], ItemSlot.Weapon);
            Assert.That(profile.Sockets(profile.Party[0]), Is.Zero, "a rune needs a weapon");
        }

        [Test]
        public void TheHallMakesEveryHeroStronger()
        {
            Profile profile = Rich();
            HeroStats before = profile.Prepare(profile.Party[0], new SimConfig()).Stats;
            Assert.That(profile.Build(GreatWork.HallOfHeroes));
            HeroStats after = profile.Prepare(profile.Party[0], new SimConfig()).Stats;
            Assert.That(after.Damage, Is.EqualTo(before.Damage * 1.02f).Within(0.01f));
            Assert.That(after.MaxHealth, Is.EqualTo(before.MaxHealth * 1.02f).Within(0.01f));
        }

        /// <summary>Waits in the middle of the room until everyone has fallen or time is up.</summary>
        private static CombatSim Fall(Profile profile, Func<CombatSim, bool> until)
        {
            CombatSim run = profile.StartRun(new SimConfig(), 3);
            while (!run.IsOver && !until(run) && run.Time < 300f)
            {
                if (run.IsChoosing) run.Choose(0);
                foreach (Hero hero in run.Heroes) hero.Health = MathF.Min(hero.Health, 1f);
                run.Step(Vector2.Zero);
            }

            return run;
        }

        [Test]
        public void ThePhoenixRaisesAFallenPartyOnce()
        {
            Profile profile = Rich();
            Assert.That(profile.Build(GreatWork.PhoenixStatue));
            CombatSim run = Fall(profile, r => r.Events.Any(e => e.Type == SimEventType.PhoenixRose));
            Assert.That(run.IsOver, Is.False);
            Assert.That(run.Heroes.All(h => !h.IsDown && h.Health > 1f));
            Assert.That(run.SecondChances, Is.Zero);
            // Whoever struck the last blow may have done so from afar.
            run.AddEnemy(EnemyType.Brute, run.PartyPosition + new Vector2(2f, 0f));
            int brute = run.Enemies[run.EnemyCount - 1].Id;
            run.Step(Vector2.Zero);
            bool burned = true;
            foreach (Enemy enemy in run.Enemies) burned &= enemy.Id != brute || enemy.Health < enemy.MaxHealth * 0.5f;
            Assert.That(burned, "the flames burn those around");

            while (!run.IsOver)
            {
                if (run.IsChoosing) run.Choose(0);
                foreach (Hero hero in run.Heroes) hero.Health = MathF.Min(hero.Health, 1f);
                run.Step(Vector2.Zero);
            }

            Assert.That(run.Outcome, Is.EqualTo(RunOutcome.Lost));
            Assert.That(RunRecord.Of(run, profile, DateTime.Now).PhoenixRose);
        }

        [Test]
        public void ThePhoenixRespectsTheOathOfSacrifice()
        {
            Profile profile = Rich();
            profile.Build(GreatWork.PhoenixStatue);
            Assert.That(profile.SwitchOath(RunRule.Sacrifice));
            Assert.That(Fall(profile, r => false).Outcome, Is.EqualTo(RunOutcome.Lost));
        }

        [Test, Explicit("Compares every pair of prestige classes a hero can have. Used to find pairs that are too strong.")]
        public void PairReport([Values] HeroClass heroClass)
        {
            const int runs = 24;
            foreach (PrestigeClass first in PrestigeClass.For(heroClass))
            foreach (PrestigeClass second in PrestigeClass.For(heroClass))
            {
                bool isPair = first != second;
                if (isPair && (!first.GoesWith(second) || string.CompareOrdinal(first.Id, second.Id) > 0)) continue;
                int won = Enumerable.Range(1, runs).AsParallel().Count(seed =>
                {
                    Profile profile = Rich(level: 45, gear: 16);
                    profile.Data.ChosenDepth = 16;
                    int slot = Array.FindIndex(profile.Party, h => h.Type == heroClass);
                    if (slot < 0) profile.SetPartyMember(slot = heroClass == HeroClass.Druid || heroClass == HeroClass.Bard || heroClass == HeroClass.Shaman ? 3
                        : heroClass == HeroClass.Fighter || heroClass == HeroClass.Barbarian ? 0 : 1, heroClass);
                    profile.Party[slot].Prestige = first.Id;
                    if (isPair) profile.Party[slot].SecondPrestige = second.Id;
                    return Bots.PlayCasually(profile.StartRun(new SimConfig(), seed), seed).Outcome == RunOutcome.Won;
                });
                TestContext.WriteLine($"{heroClass} {first.Name}{(isPair ? " and " + second.Name : "")}: {100 * won / runs}%");
            }
        }
    }
}

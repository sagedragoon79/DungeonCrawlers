using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using DungeonCrawlers.Sim;
using NUnit.Framework;

namespace DungeonCrawlers.Tests
{
    /// <summary>Omens, patron gods and oaths, in town and in a run.</summary>
    public class RuleTests
    {
        private static readonly HeroClass[] Party = { HeroClass.Paladin, HeroClass.Ranger, HeroClass.Wizard, HeroClass.Cleric };

        private static PatronCard Get(PatronCardKind kind) => PatronCard.All[(int)kind];

        /// <summary>A hall where nothing happens by itself.</summary>
        private static SimConfig Quiet(params RunRule[] rules)
        {
            var config = new SimConfig
            {
                FirstWaveSpawnsPerSecond = 0f, SpawnsPerSecondPerWave = 0f, BossSeconds = 9999f, CaptiveAppearsAt = 9999f,
                Chests = Array.Empty<ChestStats>(), Shrines = Array.Empty<ShrineStats>()
            };
            foreach (RunRule rule in rules) config.Follow(rule);
            return config;
        }

        /// <summary>The normal game, with some rules.</summary>
        private static SimConfig Normal(params RunRule[] rules)
        {
            var config = new SimConfig();
            foreach (RunRule rule in rules) config.Follow(rule);
            return config;
        }

        private static void Wait(CombatSim sim, float seconds, Action<CombatSim> each = null)
        {
            for (float end = sim.Time + seconds; sim.Time < end;)
            {
                if (sim.IsChoosing) sim.Choose(0);
                sim.Step(Vector2.Zero);
                each?.Invoke(sim);
            }
        }

        private static int Count(CombatSim sim, SimEventType type, int subject)
        {
            int count = 0;
            foreach (SimEvent e in sim.Events)
                if (e.Type == type && e.Subject == subject) count++;
            return count;
        }

        private static Profile Veteran(int gold = 0) => new Profile(new SaveData { DeepestDepth = 3, Gold = gold });

        [Test]
        public void ListsAreWellFormed()
        {
            Assert.That(PatronCard.All.Select(c => c.Kind), Is.EqualTo(Enum.GetValues(typeof(PatronCardKind))));
            Assert.That(RunRule.All.Select(r => r.Id), Is.Unique);
            Assert.That(RunRule.All.Select(r => r.Name), Is.Unique);
            foreach (RunRule patron in RunRule.Patrons) Assert.That(PatronCard.Of(patron).Count(), Is.EqualTo(4));
            Assert.That(RunRule.All.Where(r => r.Reward > 0), Is.EqualTo(RunRule.Oaths));
            foreach (PatronCard card in PatronCard.All)
                for (int level = 1; level <= PatronCard.MaxLevel; level++) Assert.That(card.Describe(level), Is.Not.Empty);
            Assert.That(Get(PatronCardKind.SoulHarvest).Describe(2), Is.EqualTo("Every 15 kills, everyone regains 3% of their health"));
            Assert.That(Get(PatronCardKind.CorpseBurst).Describe(1), Is.EqualTo("Every 8th enemy who dies bursts and hurts those around"));
        }

        // In a run

        [Test]
        public void ARunWithoutRulesIsUnchangedByTheGods()
        {
            CombatSim plain = Bots.Play(Bots.Kite, 3), other = Bots.Play(Bots.Kite, 3, config: Normal());
            Assert.That((other.Time, other.Kills), Is.EqualTo((plain.Time, plain.Kills)));
            Assert.That(plain.Rules, Is.Empty);
            Assert.That(plain.Patron, Is.Null);
        }

        [Test]
        public void EveryRuleLastsAWholeRun([Range(0, 16)] int number)
        {
            RunRule rule = RunRule.All[number];
            CombatSim sim = Bots.Play(Bots.Kite, 5, config: Normal(rule), floors: 2);
            Assert.That(sim.IsOver);
            Assert.That(sim.Kills, Is.GreaterThan(50));
            Assert.That(RunRule.All.Count, Is.EqualTo(17));
        }

        [Test]
        public void OathsAddUpToMoreGoldAndRuneStones()
        {
            SimConfig config = Normal(RunRule.Silence, RunRule.Valor);
            Assert.That(config.OathReward, Is.EqualTo(110));
            Assert.That(config.GoldScale, Is.EqualTo(new SimConfig().GoldScale * 2.1f).Within(0.001f));
            Assert.That(config.RuneStones, Is.EqualTo(new SimConfig().RuneStones + 1));
            config.Follow(RunRule.Valor);
            Assert.That(config.OathReward, Is.EqualTo(110), "an oath counts once");
        }

        [Test]
        public void SilenceStopsEveryAbility()
        {
            var sim = new CombatSim(Quiet(RunRule.Silence), 1, Party) { AutoCast = true };
            sim.AddEnemy(EnemyType.Brute, new Vector2(2f, 0f));
            Wait(sim, 30f, s =>
            {
                for (int i = 0; i < 4; i++) s.RequestCast(i);
                Assert.That(s.Heroes.Any(h => h.SignatureReady || h.SignatureTime > 0f || h.TauntTime > 0f), Is.False);
                Assert.That(s.Zones.Length, Is.Zero);
            });
        }

        [Test]
        public void TheLongRoadIsWalkedInASnake()
        {
            var sim = new CombatSim(Quiet(RunRule.LongRoad), 1, Party) { Formation = Formation.Diamond };
            Assert.That(sim.Formation, Is.EqualTo(Formation.Snake));
        }

        [Test]
        public void FastingHalvesHealingButNotGrowth()
        {
            float Healed(params RunRule[] rules)
            {
                var sim = new CombatSim(Quiet(rules), 1, Party);
                Hero ranger = sim.Heroes[1];
                ranger.Health = 10f;
                ranger.Stats.Renewal = 0.02f;
                Wait(sim, 2f);
                return ranger.Health - 10f;
            }

            float full = Healed();
            Assert.That(full, Is.GreaterThan(0f));
            Assert.That(Healed(RunRule.Fasting), Is.EqualTo(full * 0.5f).Within(0.05f));
        }

        private static CombatSim WithFallen(params RunRule[] rules)
        {
            var sim = new CombatSim(Quiet(rules), 1, Party);
            sim.Heroes[1].Health = 0f;
            sim.Heroes[1].IsDown = true;
            return sim;
        }

        [Test]
        public void SacrificeLeavesTheFallenBehind()
        {
            CombatSim plain = WithFallen(), sworn = WithFallen(RunRule.Sacrifice, RunRule.OpenGraves);
            Wait(plain, 20f);
            Wait(sworn, 60f);
            Assert.That(plain.Heroes[1].IsDown, Is.False);
            Assert.That(sworn.Heroes[1].IsDown, Is.True);
        }

        [Test]
        public void OpenGravesNeedNoHelp()
        {
            bool Rises(params RunRule[] rules)
            {
                CombatSim sim = WithFallen(rules);
                sim.Heroes[1].Position = new Vector2(12f, 0f);
                Wait(sim, 20f);
                return !sim.Heroes[1].IsDown;
            }

            Assert.That(Rises(), Is.False);
            Assert.That(Rises(RunRule.OpenGraves), Is.True);
        }

        [Test]
        public void AFallingStarHurtsEnemies()
        {
            var sim = new CombatSim(Quiet(RunRule.FallingStars), 1, Party);
            foreach (Hero hero in sim.Heroes) hero.Stats.Damage = 0f;
            sim.AddEnemy(EnemyType.Brute, new Vector2(3f, 0f));
            int stars = 0;
            Wait(sim, 10f, s => stars += Count(s, SimEventType.RuleStruck, RunRule.All.ToList().IndexOf(RunRule.FallingStars)));
            Assert.That(stars, Is.GreaterThan(0));
            Assert.That(sim.Kills == 1 || sim.Enemies[0].Health < sim.Enemies[0].MaxHealth);
        }

        [Test]
        public void ABloodMoonBurnsTheUndeadMore()
        {
            float Lost(EnemyType type)
            {
                SimConfig config = Quiet(RunRule.BloodMoon);
                config.EnemyDamageScale = 0f;
                var sim = new CombatSim(config, 1, Enumerable.Repeat(HeroClass.Ranger, 4).ToArray());
                foreach (Hero hero in sim.Heroes)
                {
                    hero.Stats.Damage = 0f;
                    hero.Stats.Renewal = 0.02f;
                    hero.Health = 1f;
                }

                config.StatsFor(type).Health = 100000f;
                sim.AddEnemy(type, new Vector2(1f, 0f));
                Wait(sim, 5f);
                return sim.Enemies[0].MaxHealth - sim.Enemies[0].Health;
            }

            EnemyType living = ((EnemyType[])Enum.GetValues(typeof(EnemyType))).First(t => t != EnemyType.Boss && !new SimConfig().StatsFor(t).IsUndead);
            Assert.That(Lost(living), Is.GreaterThan(0f));
            Assert.That(Lost(EnemyType.Skeleton), Is.GreaterThan(Lost(living) * 1.3f));
        }

        [Test]
        public void TheSwarmLeavesTheBossAsStrongAsEver()
        {
            float Health(EnemyType type, params RunRule[] rules)
            {
                var sim = new CombatSim(Quiet(rules), 1, Party);
                sim.AddEnemy(type, new Vector2(5f, 0f));
                return sim.Enemies[0].MaxHealth;
            }

            Assert.That(Health(EnemyType.Boss, RunRule.Swarm), Is.EqualTo(Health(EnemyType.Boss)).Within(0.1f));
            Assert.That(Health(EnemyType.Brute, RunRule.Swarm), Is.EqualTo(Health(EnemyType.Brute) * 0.8f).Within(0.1f));
        }

        // Patrons

        [Test]
        public void AGodOffersACardOnEverySecondLevel()
        {
            var sim = new CombatSim(Normal(RunRule.Trickster), 4, Party) { AutoCast = true };
            int seen = 0;
            while (!sim.IsOver && sim.Level < 14)
            {
                if (sim.IsChoosing)
                {
                    if (sim.Offer == null)
                    {
                        List<UpgradeChoice> gifts = sim.Choices.Where(c => c.PatronCard != null).ToList();
                        Assert.That(gifts.Count, Is.EqualTo(sim.Level % 2 == 0 ? 1 : 0), $"level {sim.Level}");
                        Assert.That(gifts.All(c => c.PatronCard.Patron == RunRule.Trickster));
                        seen += gifts.Count;
                        int gift = sim.Choices.ToList().FindIndex(c => c.PatronCard != null);
                        if (gift >= 0)
                        {
                            PatronCard card = sim.Choices[gift].PatronCard;
                            int next = sim.Choices[gift].NextLevel;
                            sim.Choose(gift);
                            Assert.That(sim.LevelOf(card), Is.EqualTo(next));
                            continue;
                        }
                    }

                    sim.Choose(0);
                }

                sim.Step(Bots.Kite(sim));
            }

            Assert.That(seen, Is.GreaterThan(3));
        }

        [Test]
        public void AnOathRemovesCardsThatCouldDoNothing()
        {
            Assert.That(Get(PatronCardKind.DoubleOrNothing).WorksUnder(new[] { RunRule.Silence }), Is.False);
            Assert.That(Get(PatronCardKind.BattleDrill).WorksUnder(new[] { RunRule.LongRoad }), Is.False);
            Assert.That(PatronCard.All.All(c => c.WorksUnder(new[] { RunRule.Fasting, RunRule.Valor })));
        }

        [Test]
        public void BattleDrillStrikesOnAChangeOfFormation()
        {
            var sim = new CombatSim(Quiet(RunRule.War), 1, Party);
            foreach (Hero hero in sim.Heroes) hero.Stats.Damage = 0f;
            sim.Receive(Get(PatronCardKind.BattleDrill));
            sim.AddEnemy(EnemyType.Brute, new Vector2(3f, 0f));
            int strikes = 0;
            void Change(Formation formation)
            {
                sim.Formation = formation;
                sim.Step(Vector2.Zero);
                strikes += Count(sim, SimEventType.PatronHelped, (int)PatronCardKind.BattleDrill);
            }

            sim.Step(Vector2.Zero);
            Change(Formation.Diamond);
            Assert.That(strikes, Is.Zero);
            Change(Formation.Snake);
            Assert.That(strikes, Is.EqualTo(1));
            Assert.That(sim.Enemies[0].Health, Is.LessThan(sim.Enemies[0].MaxHealth));
            Change(Formation.Square);
            Assert.That(strikes, Is.EqualTo(1), "it has to recover first");
            Wait(sim, 9f);
            Change(Formation.Diamond);
            Assert.That(strikes, Is.EqualTo(2));
        }

        [Test]
        public void NotYetSavesOneHeroAtATime()
        {
            var config = Quiet(RunRule.Grave);
            config.EnemyDamageScale = 1000f;
            var sim = new CombatSim(config, 1, Party);
            sim.Receive(Get(PatronCardKind.NotYet));
            foreach (Hero hero in sim.Heroes) hero.Stats.Damage = 0f;
            sim.AddEnemy(EnemyType.Brute, new Vector2(1.5f, 0f));
            int saved = 0;
            while (!sim.Heroes.Any(h => h.IsDown) && sim.Time < 30f)
            {
                sim.Step(Vector2.Zero);
                foreach (SimEvent e in sim.Events)
                    if (e.Type == SimEventType.DeathCheated) saved++;
            }

            Assert.That(saved, Is.EqualTo(1));
            Assert.That(sim.Heroes.Any(h => h.IsDown));
        }

        [Test]
        public void TheDeadChillAndBurst()
        {
            SimConfig config = Quiet(RunRule.Grave);
            config.StatsFor(EnemyType.Brute).Health = 100000f;
            var sim = new CombatSim(config, 1, Party);
            sim.AddEnemy(EnemyType.Brute, new Vector2(4f, 0f));
            for (int i = 0; i < 3; i++) sim.Receive(Get(PatronCardKind.CorpseBurst));
            sim.Receive(Get(PatronCardKind.GraveChill));
            for (int i = 0; i < 12; i++) sim.AddEnemy(EnemyType.Skeleton, new Vector2(3f + 0.1f * i, 0f));
            int bursts = 0;
            bool chilled = false;
            Wait(sim, 15f, s =>
            {
                bursts += Count(s, SimEventType.PatronHelped, (int)PatronCardKind.CorpseBurst);
                foreach (Enemy enemy in s.Enemies) chilled |= enemy.SlowTime > 0f;
            });
            Assert.That(sim.Kills, Is.EqualTo(12));
            Assert.That(bursts, Is.EqualTo(3));
            Assert.That(chilled);
        }

        [Test]
        public void SmokeMakesBlowsMiss()
        {
            float Lost(int level)
            {
                SimConfig config = Quiet(RunRule.Trickster);
                var sim = new CombatSim(config, 1, Party);
                for (int i = 0; i < level; i++) sim.Receive(Get(PatronCardKind.SmokeAndMirrors));
                foreach (Hero hero in sim.Heroes)
                {
                    hero.Stats.Damage = hero.Stats.NovaDamage = hero.Stats.BurnPower = 0f;
                    hero.Stats.MaxHealth = hero.Health = 1e6f;
                }

                for (int i = 0; i < 6; i++) sim.AddEnemy(EnemyType.Brute, new Vector2(2f, i * 0.5f));
                Wait(sim, 60f);
                return sim.Heroes.Sum(h => h.Stats.MaxHealth - h.Health);
            }

            Assert.That(Lost(3) / Lost(0), Is.EqualTo(0.82f).Within(0.1f));
        }

        // In town

        [Test]
        public void RulesWaitForTheFirstVictory()
        {
            var profile = new Profile(new SaveData { Gold = 1000 });
            Assert.That(profile.RulesAreOpen, Is.False);
            Assert.That(profile.SwitchOath(RunRule.Valor) || profile.SwitchPatron(RunRule.War) || profile.SwitchOmen(profile.Omens.First()) || profile.BuyNewOmens(), Is.False);
            Assert.That(profile.StartRun(new SimConfig(), 1).Rules, Is.Empty);
        }

        [Test]
        public void ChoicesReachTheRunAndCanBeTakenBack()
        {
            Profile profile = Veteran();
            RunRule omen = profile.Omens.First();
            Assert.That(profile.SwitchOmen(omen) && profile.SwitchPatron(RunRule.Grave) && profile.SwitchOath(RunRule.Valor) && profile.SwitchOath(RunRule.Silence));
            CombatSim run = profile.StartRun(new SimConfig(), 1);
            Assert.That(run.Rules, Is.EquivalentTo(new[] { omen, RunRule.Grave, RunRule.Valor, RunRule.Silence }));
            Assert.That(run.Patron, Is.EqualTo(RunRule.Grave));
            Assert.That(run.Config.OathReward, Is.EqualTo(profile.OathReward));

            profile.SwitchOmen(omen);
            profile.SwitchPatron(RunRule.Grave);
            profile.SwitchOath(RunRule.Valor);
            profile.SwitchOath(RunRule.Silence);
            Assert.That(profile.StartRun(new SimConfig(), 1).Rules, Is.Empty);
        }

        [Test]
        public void AnOmenThatWasNotDrawnCannotBeTaken()
        {
            Profile profile = Veteran();
            Assert.That(profile.Omens.Distinct().Count(), Is.EqualTo(3));
            Assert.That(profile.SwitchOmen(RunRule.Omens.Except(profile.Omens).First()), Is.False);
            Assert.That(profile.SwitchOmen(RunRule.Valor), Is.False);
        }

        [Test]
        public void AnOmenLastsOneRunAndOathsStay()
        {
            Profile profile = Veteran();
            RunRule[] before = profile.Omens.ToArray();
            profile.SwitchOmen(before[0]);
            profile.SwitchOath(RunRule.Poverty);
            profile.SwitchPatron(RunRule.War);

            CombatSim run = profile.StartRun(new SimConfig(), 1);
            profile.Keep(run);
            Assert.That(profile.Omen, Is.EqualTo(before[0]), "nothing has happened yet");
            run.Step(Vector2.Zero);
            profile.Keep(run);
            RunRule[] after = profile.Omens.ToArray();
            Assert.That(profile.Omen, Is.Null);
            Assert.That(after.Intersect(before), Is.Empty);
            profile.Keep(run);
            Assert.That(profile.Omens, Is.EqualTo(after), "one run draws once");
            Assert.That(profile.Oaths, Is.EqualTo(new[] { RunRule.Poverty }));
            Assert.That(profile.Patron, Is.EqualTo(RunRule.War));
        }

        [Test]
        public void PovertyLeavesNoVaultBehindTheWall()
        {
            Profile profile = Veteran();
            bool FindsVaults() => Enumerable.Range(1, 60).Any(seed => profile.StartRun(new SimConfig(), seed).Config.Surprises.Contains(SurpriseKind.CrackedWall));
            Assert.That(FindsVaults(), Is.True);
            profile.SwitchOath(RunRule.Poverty);
            Assert.That(FindsVaults(), Is.False);
        }

        [Test]
        public void NewOmensCostGold()
        {
            Profile profile = Veteran(Profile.NewOmensPrice);
            RunRule[] before = profile.Omens.ToArray();
            Assert.That(profile.BuyNewOmens());
            Assert.That(profile.Gold, Is.Zero);
            Assert.That(profile.Omens.Intersect(before), Is.Empty);
            Assert.That(profile.BuyNewOmens(), Is.False);
        }

        [Test]
        public void ASaveWithUnknownRulesStillLoads()
        {
            var data = new SaveData { DeepestDepth = 3, Omen = "gone", Patron = "valor", Omens = { "gone", "eclipse", "eclipse" }, Oaths = { "gone", "valor" } };
            var profile = new Profile(data);
            Assert.That(profile.Omens.Count(o => o?.Kind == RunRuleKind.Omen), Is.EqualTo(3));
            Assert.That(profile.Omen, Is.Null);
            Assert.That(profile.Patron, Is.Null);
            Assert.That(profile.Oaths, Is.EqualTo(new[] { RunRule.Valor }));
            Assert.That(profile.StartRun(new SimConfig(), 1).Rules, Is.EqualTo(new[] { RunRule.Valor }));
        }

        [Test]
        public void TheRecordNamesTheRules()
        {
            Profile profile = Veteran();
            profile.SwitchPatron(RunRule.War);
            profile.SwitchOath(RunRule.Valor);
            CombatSim run = profile.StartRun(new SimConfig(), 1);
            run.Receive(Get(PatronCardKind.Bloodlust));
            RunRecord record = RunRecord.Of(run, profile, DateTime.UtcNow);
            Assert.That(record.Patron, Is.EqualTo(RunRule.War.Name));
            Assert.That(record.Omen, Is.Empty);
            Assert.That(record.Oaths, Is.EqualTo(new[] { RunRule.Valor.Name }));
            Assert.That(record.PatronCards, Is.EqualTo(new[] { "Bloodlust 1" }));
        }

        // Balance

        /// <summary>How often a casual and a sharp player win under each rule, to tune it by.</summary>
        [Test, Explicit("a report, not a check")]
        public void RuleReport([Range(0, 30)] int number)
        {
            const int runs = 100;
            RunRule[] rules = number == 0 ? Array.Empty<RunRule>() : number == 18 ? RunRule.Oaths.ToArray() :
                number > 18 ? Array.Empty<RunRule>() : new[] { RunRule.All[number - 1] };
            PatronCard owned = number > 18 ? PatronCard.All[number - 19] : null;
            CombatSim Start(float scale, int seed)
            {
                var config = new SimConfig { EnemyHealthScale = scale, EnemyDamageScale = scale };
                foreach (RunRule rule in rules) config.Follow(rule);
                var sim = new CombatSim(config, seed, Party);
                for (int i = 0; i < PatronCard.MaxLevel && owned != null; i++) sim.Receive(owned);
                return sim;
            }

            // The first card is a patron's as often as not, so gods are measured by what their cards do.
            CombatSim[] casual = Enumerable.Range(1, runs).AsParallel().Select(seed => Bots.PlayCasually(Start(1.15f, seed), seed)).ToArray();
            CombatSim[] sharp = Enumerable.Range(1, runs).AsParallel().Select(seed =>
            {
                CombatSim sim = Start(1.8f, seed);
                sim.AutoCast = true;
                while (!sim.IsOver && sim.Time < 600f)
                {
                    Bots.DecideAtGate(sim);
                    if (sim.IsChoosing) sim.Choose(sim.Offer != null ? 0 : Math.Max(0, sim.Choices.ToList().FindIndex(c => c.PatronCard != null)));
                    sim.Step(Bots.Kite(sim));
                }

                return sim;
            }).ToArray();

            string name = number == 0 ? "No rule" : number == 18 ? "All oaths" : owned?.Name ?? rules[0].Name;
            TestContext.Progress.WriteLine($"{name,-24} casual {casual.Count(s => s.Outcome == RunOutcome.Won),3}  sharp {sharp.Count(s => s.Outcome == RunOutcome.Won),3}" +
                                           $"  gold {casual.Average(s => s.Gold),5:0}  level {casual.Average(s => s.Level),5:0.0}  kills {casual.Average(s => s.Kills),5:0}");
        }
    }
}

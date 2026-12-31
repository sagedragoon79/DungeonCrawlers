using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using DungeonCrawlers.Sim;
using NUnit.Framework;

namespace DungeonCrawlers.Tests
{
    /// <summary>Everyone has an attack, a button and an ability that goes off by itself.</summary>
    public class ThreeAbilitiesTests
    {
        private static IEnumerable<TestCaseData> Everyone()
        {
            foreach (HeroClass heroClass in Enum.GetValues<HeroClass>())
            {
                yield return new TestCaseData(heroClass, null);
                foreach (PrestigeClass prestige in PrestigeClass.For(heroClass)) yield return new TestCaseData(heroClass, prestige.Id);
            }
        }

        private static CombatSim Crowd(HeroClass first, string prestige, float enemyHealth = 50f, float enemyDamage = 0f)
        {
            var config = new SimConfig
            {
                EnemyHealthScale = enemyHealth, EnemyDamageScale = enemyDamage, FirstLevelExperience = int.MaxValue, MaxEnemies = 60,
                HeroExperienceScale = 0f, Spawns = new[] { new SpawnRule(EnemyType.Skeleton, 1, 1f) }
            };
            PrestigeClass.Find(prestige)?.ApplyTo(config.StatsFor(first));
            // Three who only stand there, of another class than the first.
            HeroClass idle = first == HeroClass.Ranger ? HeroClass.Rogue : HeroClass.Ranger;
            config.StatsFor(idle).Range = -10f;
            config.StatsFor(idle).Auto = AutoAbility.None;
            return new CombatSim(config, 4, new[] { first, idle, idle, idle }) { FillRoom = true, AutoCast = false };
        }

        private static void Run(CombatSim sim, float seconds, Action afterStep = null)
        {
            for (int i = 0; i < seconds / CombatSim.StepSeconds; i++)
            {
                sim.Step(Vector2.Zero);
                afterStep?.Invoke();
            }
        }

        [TestCase(1f, true)]
        [TestCase(50f, false)]
        public void AssassinateGoesOnAfterAKill(float enemyHealth, bool goesOn)
        {
            CombatSim sim = Crowd(HeroClass.Rogue, "assassin", enemyHealth);
            sim.Heroes[0].Stats.Range = -10f;
            sim.Heroes[0].Stats.Auto = AutoAbility.None;
            int most = 0;
            Run(sim, 8f, () =>
            {
                sim.RequestCast(0);
                if (sim.Events.Any(e => e.Type == SimEventType.PrestigeAbility))
                    most = Math.Max(most, sim.Events.Count(e => e.Type == SimEventType.EnemyDied));
            });
            Assert.That(most > 1, Is.EqualTo(goesOn), $"{most} killed at once");
            Assert.That(most, Is.LessThanOrEqualTo(sim.Config.ExecutionBlows));
        }

        [Test]
        public void NobodyLeapsOffTheScreen()
        {
            int leaps = 0;
            foreach (int seed in Enumerable.Range(1, 4))
            foreach (string id in new[] { "juggernaut", "blood-reaver", "dragoon" })
            {
                PrestigeClass prestige = PrestigeClass.Find(id);
                var config = new SimConfig();
                prestige.ApplyTo(config.StatsFor(prestige.Class));
                var sim = new CombatSim(config, seed, new[] { prestige.Class, HeroClass.Ranger, HeroClass.Wizard, HeroClass.Cleric }) { AutoCast = true };
                while (!sim.IsOver && sim.Time < 60f)
                {
                    if (sim.IsChoosing) sim.Choose(0);
                    foreach (Hero hero in sim.Heroes) hero.Health = hero.Stats.MaxHealth;
                    bool wasLeaping = sim.Heroes[0].LeapTime > 0f;
                    sim.Step(Bots.Kite(sim));
                    if (wasLeaping || sim.Heroes[0].LeapTime <= 0f) continue;
                    leaps++;
                    Assert.That(sim.Heroes[0].LeapTo.Y, Is.EqualTo(sim.PartyPosition.Y).Within(config.SightHeight + 0.1f), id);
                }
            }

            Assert.That(leaps, Is.GreaterThan(2));
        }

        [Test]
        public void ConsecrationHealsHeroesInside()
        {
            // The party trait heals a little as well, so this is about the difference.
            Assert.That(HealthAfterConsecration(6f), Is.GreaterThan(HealthAfterConsecration(0f) + 10f));
        }

        private static float HealthAfterConsecration(float heal)
        {
            var config = new SimConfig { EnemyDamageScale = 0f };
            PrestigeClass.Find("crusader").ApplyTo(config.Paladin);
            config.Paladin.SignatureHeal = heal;
            config.Cleric.Heal = 0f;
            config.Cleric.Auto = AutoAbility.None;
            var sim = new CombatSim(config, 1);
            for (int i = 0; i < 60 * 8; i++)
            {
                sim.RequestCast(0);
                if (i == 0) sim.Heroes[0].Health = 50f;
                sim.Step(System.Numerics.Vector2.Zero);
            }

            return sim.Heroes[0].Health;
        }

        [Test]
        public void RechargeBringsBothAbilitiesBackSooner()
        {
            HeroStats plain = new SimConfig().Bard, trained = plain.Clone();
            foreach (Skill skill in Skill.All) skill.ApplyTo(trained, skill.MaxRank);
            float saved = trained.SignatureCooldown / plain.SignatureCooldown;
            Assert.That(saved, Is.LessThan(1f));
            Assert.That(trained.AutoCooldown / plain.AutoCooldown, Is.EqualTo(saved).Within(0.001f));
        }

        [TestCaseSource(nameof(Everyone))]
        public void TheAutomaticAbilityGoesOffByItself(HeroClass heroClass, string prestige)
        {
            CombatSim sim = Crowd(heroClass, prestige);
            Hero hero = sim.Heroes[0];
            Assert.That(hero.Stats.Auto, Is.Not.EqualTo(AutoAbility.None));
            Run(sim, 6f);
            foreach (Hero ally in sim.Heroes) ally.Health = ally.Stats.MaxHealth * 0.2f;
            bool used = false;
            Run(sim, hero.Stats.AutoCooldown + 1f, () => used |= hero.AutoWait > hero.Stats.AutoCooldown - 0.1f);
            Assert.That(used);
        }

        [TestCaseSource(nameof(Everyone))]
        public void TheButtonAchievesSomething(HeroClass heroClass, string prestige)
        {
            CombatSim sim = Crowd(heroClass, prestige, enemyDamage: 0.02f);
            Hero hero = sim.Heroes[0];
            Run(sim, 6f);
            foreach (Hero ally in sim.Heroes) ally.Health = ally.Stats.MaxHealth * 0.5f;
            sim.Heroes[1].SignatureWait = 10f;
            sim.RequestCast(0);
            Run(sim, 5f);
            Assert.That(hero.SignatureWait, Is.GreaterThan(0f), "it was cast");
            if (hero.Stats.Signature != Signature.Frenzy) Assert.That(hero.SignatureTotal, Is.GreaterThan(0f));
        }

        [Test]
        public void EveryPrestigeClassHasAnAbilityOfItsOwn()
        {
            foreach (HeroClass heroClass in Enum.GetValues<HeroClass>())
            {
                Assert.That(PrestigeClass.For(heroClass), Has.Count.EqualTo(3), heroClass.ToString());
                var kits = new HashSet<string>();
                foreach (PrestigeClass prestige in PrestigeClass.For(heroClass))
                {
                    Assert.That(prestige.BringsAbility, prestige.Name);
                    HeroStats stats = new SimConfig().StatsFor(heroClass);
                    prestige.ApplyTo(stats);
                    kits.Add($"{stats.Signature} {stats.SignatureName} {stats.Auto} {stats.AutoName}");
                }

                Assert.That(kits, Has.Count.EqualTo(3), heroClass.ToString());
            }
        }

        [Test]
        public void NothingHurtsAGuardianBehindTheirShield()
        {
            CombatSim sim = Crowd(HeroClass.Paladin, "guardian", enemyDamage: 0.3f);
            Run(sim, 5f);
            Hero guardian = sim.Heroes[0];
            guardian.Stats.Auto = AutoAbility.None;
            sim.RequestCast(0);
            sim.Step(Vector2.Zero);
            float health = guardian.Health;
            Run(sim, 2f);
            Assert.That(guardian.TauntTime, Is.GreaterThan(0f));
            Assert.That(guardian.Health, Is.EqualTo(health));
        }

        [Test]
        public void AMiracleRaisesTheFallen()
        {
            CombatSim sim = Crowd(HeroClass.Cleric, "high-priest");
            sim.Heroes[2].IsDown = true;
            sim.Heroes[2].Health = 0f;
            sim.RequestCast(0);
            sim.Step(Vector2.Zero);
            Assert.That(sim.Heroes[2].IsDown, Is.False);
            Assert.That(sim.Heroes[2].Health, Is.GreaterThan(sim.Heroes[0].Stats.SignatureHeal));
        }

        [Test]
        public void EnemiesRunAfterADecoyInsteadOfHittingHeroes()
        {
            float Lost(bool decoy)
            {
                CombatSim sim = Crowd(HeroClass.Rogue, "trickster", enemyDamage: 0.02f);
                Run(sim, 6f);
                foreach (Hero hero in sim.Heroes) hero.Health = hero.Stats.MaxHealth;
                if (decoy) sim.RequestCast(0);
                Run(sim, 2.5f);
                return sim.Heroes.Sum(h => h.Stats.MaxHealth - h.Health);
            }

            Assert.That(Lost(true), Is.LessThan(Lost(false) * 0.5f));
        }

        [Test]
        public void RaisedSkeletonsCrumbleInTheEnd()
        {
            CombatSim sim = Crowd(HeroClass.Warlock, "necromancer");
            sim.RequestCast(0);
            sim.Step(Vector2.Zero);
            Hero necromancer = sim.Heroes[0];
            Assert.That(sim.Companions.Length, Is.EqualTo(2 + necromancer.Stats.Raised));
            Run(sim, necromancer.Stats.SignatureDuration + 0.1f);
            Assert.That(sim.Companions.Length, Is.EqualTo(2));
        }

        [Test]
        public void ADragoonSpinsAfterLanding()
        {
            CombatSim sim = Crowd(HeroClass.Fighter, "dragoon");
            Run(sim, 5f);
            sim.Heroes[0].Stats.Auto = AutoAbility.None;
            sim.RequestCast(0);
            int spins = 0;
            Run(sim, 2f, () => spins += sim.Events.Count(e => e.Type == SimEventType.Spin));
            Assert.That(spins, Is.EqualTo(sim.Heroes[0].Stats.SignatureSpins).And.GreaterThan(0));
        }

        [TestCase("warlord", "", "blademaster", "")]
        [TestCase("warlord", "dragoon", "blademaster", "dragoon")]
        [TestCase("knight", "warlord", "knight", "blademaster")]
        [TestCase("warlord", "blademaster", "blademaster", "")]
        [TestCase("blademaster", "warlord", "blademaster", "")]
        public void SavedWarlordsBecomeBlademasters(string first, string second, string firstNow, string secondNow)
        {
            var data = new SaveData();
            data.Heroes.Add(new HeroProgress { Class = "Fighter", Level = 40, Prestige = first, SecondPrestige = second });
            HeroProgress fighter = new Profile(data).Data.Heroes.First(h => h.Type == HeroClass.Fighter);
            Assert.That((fighter.Prestige, fighter.SecondPrestige), Is.EqualTo((firstNow, secondNow)));
        }
    }
}

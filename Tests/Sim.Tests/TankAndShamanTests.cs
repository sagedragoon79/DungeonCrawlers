using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using DungeonCrawlers.Sim;
using NUnit.Framework;

namespace DungeonCrawlers.Tests
{
    /// <summary>Tanks besides the Paladin, the spells of the Wizard's prestige classes, and the Shaman.</summary>
    [Parallelizable(ParallelScope.All)]
    public class TankAndShamanTests
    {
        /// <summary>The first hero with three others who do nothing, in a room full of sturdy skeletons.</summary>
        private static CombatSim Crowd(HeroClass first, string prestige = null, float enemyDamage = 0f, float seconds = 7f)
        {
            var config = new SimConfig
            {
                EnemyHealthScale = 50f, EnemyDamageScale = enemyDamage, FirstLevelExperience = int.MaxValue, MaxEnemies = 60,
                HeroExperienceScale = 0f, Spawns = new[] { new SpawnRule(EnemyType.Skeleton, 1, 1f) }
            };
            HeroStats stats = config.StatsFor(first).Clone();
            PrestigeClass chosen = PrestigeClass.Find(prestige);
            chosen?.ApplyTo(stats);
            var party = new List<HeroSetup> { new HeroSetup(first, stats, chosen) };
            foreach (HeroClass other in new[] { HeroClass.Ranger, HeroClass.Rogue, HeroClass.Warlock })
            {
                HeroStats idle = config.StatsFor(other).Clone();
                idle.Range = -10f;
                party.Add(new HeroSetup(other, idle));
            }

            var sim = new CombatSim(config, 4, party) { FillRoom = true };
            Run(sim, seconds);
            return sim;
        }

        private static HashSet<SimEventType> Run(CombatSim sim, float seconds)
        {
            var seen = new HashSet<SimEventType>();
            for (int i = 0; i < seconds / CombatSim.StepSeconds; i++)
            {
                sim.Step(Vector2.Zero);
                foreach (SimEvent simEvent in sim.Events) seen.Add(simEvent.Type);
            }

            return seen;
        }

        private static int Count(CombatSim sim, Predicate<Enemy> matches) => sim.Enemies.ToArray().Count(e => matches(e));

        [TestCase(HeroClass.Paladin, "guardian")]
        [TestCase(HeroClass.Fighter, "knight")]
        [TestCase(HeroClass.Barbarian, "juggernaut")]
        [TestCase(HeroClass.Druid, "shapeshifter")]
        public void EveryTankDrawsEnemiesAndBlocksDamage(HeroClass heroClass, string prestige)
        {
            CombatSim sim = Crowd(heroClass, prestige, 0.05f);
            foreach (Hero hero in sim.Heroes) hero.Health = hero.Stats.MaxHealth;
            sim.RequestCast(0);
            Run(sim, 0.8f);
            Hero tank = sim.Heroes[0];
            Assert.That(tank.TauntTime, Is.GreaterThan(0f));
            float before = tank.DamageBlocked;
            Run(sim, 1.5f);
            Assert.That(tank.DamageBlocked, Is.GreaterThan(before));
        }

        [Test]
        public void AJuggernautsShoutWeakensThoseWhoHearIt()
        {
            CombatSim sim = Crowd(HeroClass.Barbarian, "juggernaut");
            Assert.That(Count(sim, e => e.WeakenTime > 0f), Is.Zero);
            sim.RequestCast(0);
            Assert.That(Run(sim, 1f), Does.Contain(SimEventType.Shout));
            Assert.That(Count(sim, e => e.WeakenTime > 0f), Is.GreaterThan(4));
        }

        [Test]
        public void ABarbarianWhoIsNoJuggernautDoesNotDrawEnemies()
        {
            CombatSim sim = Crowd(HeroClass.Barbarian);
            sim.RequestCast(0);
            Assert.That(Run(sim, 1f), Does.Not.Contain(SimEventType.Shout));
            Assert.That(sim.Heroes[0].TauntTime, Is.Zero);
        }

        [Test]
        public void EnemiesTooCloseToAWizardAreFrozen()
        {
            CombatSim sim = Crowd(HeroClass.Wizard, seconds: 0f);
            Assert.That(Run(sim, 10f), Does.Contain(SimEventType.FrostNova));
            Assert.That(sim.Heroes[0].EnemiesFrozen, Is.GreaterThanOrEqualTo(sim.Config.NovaCrowd));
        }

        [TestCase("pyromancer")]
        [TestCase("archmage")]
        public void OnlyFrostWizardsHaveFrostNovas(string prestige) =>
            Assert.That(Run(Crowd(HeroClass.Wizard, prestige, seconds: 0f), 10f), Does.Not.Contain(SimEventType.FrostNova));

        [Test]
        public void ABlastWaveBurnsAndThrowsEnemiesBack()
        {
            CombatSim sim = Crowd(HeroClass.Wizard, "pyromancer");
            Vector2 centre = sim.Heroes[0].Position;
            float Nearest() => sim.Enemies.ToArray().Min(e => Vector2.Distance(e.Position, centre));
            float before = Nearest();
            sim.RequestCast(0);
            sim.Step(Vector2.Zero);
            Assert.That(Nearest(), Is.GreaterThan(before + 0.5f));
            Assert.That(Count(sim, e => e.BurnTime > 0f), Is.GreaterThan(4));
        }

        [Test]
        public void ASpiritTotemHealsHeroesAnywhereAndHurtsEnemiesAroundIt()
        {
            CombatSim sim = Crowd(HeroClass.Shaman);
            foreach (Hero hero in sim.Heroes) hero.Health = 40f;
            sim.RequestCast(0);
            // Everybody walks away from the totem.
            for (int i = 0; i < 60 * 5; i++) sim.Step(new Vector2(1f, 0f));
            foreach (Hero hero in sim.Heroes) Assert.That(hero.Health, Is.GreaterThan(60f), hero.Class.ToString());
            Assert.That(sim.Heroes[0].SignatureTotal, Is.GreaterThan(80f));
        }

        [Test]
        public void TwoTotemsHealNoMoreThanOne()
        {
            float HealthWith(int totems)
            {
                var config = new SimConfig { FirstWaveSpawnsPerSecond = 0f };
                HeroSetup[] party = Enumerable.Range(0, 4).Select(_ => new HeroSetup(HeroClass.Shaman, config.Shaman.Clone())).ToArray();
                var sim = new CombatSim(config, 4, party);
                foreach (Hero hero in sim.Heroes)
                {
                    hero.Health = 20f;
                    hero.Stats.PartyRegeneration = 0f;
                }

                for (int i = 0; i < totems; i++) sim.RequestCast(i);
                Run(sim, 3f);
                return sim.Heroes[0].Health;
            }

            Assert.That(HealthWith(1), Is.GreaterThan(30f));
            Assert.That(HealthWith(2), Is.EqualTo(HealthWith(1)).Within(0.2f));
        }

        [Test]
        public void ASpiritwalkersLightningMendsTheMostHurtHero()
        {
            CombatSim sim = Crowd(HeroClass.Shaman, "spiritwalker");
            sim.Heroes[2].Health = 20f;
            Assert.That(Run(sim, 3f), Does.Contain(SimEventType.LightningHeal));
            Assert.That(sim.Heroes[2].Health, Is.GreaterThan(24f));
        }

        [Test]
        public void AnEarthbindersTotemHoldsEnemies()
        {
            CombatSim sim = Crowd(HeroClass.Shaman, "earthbinder");
            sim.RequestCast(0);
            Run(sim, 0.1f);
            Assert.That(Count(sim, e => e.HoldTime > 0f), Is.GreaterThan(4));
        }

        [Test]
        public void MissilesTurnTowardsEnemies()
        {
            CombatSim sim = Crowd(HeroClass.Wizard, "archmage", seconds: 0f);
            bool turned = false;
            Vector2 last = Vector2.Zero;
            for (int i = 0; i < 600; i++)
            {
                sim.Step(Vector2.Zero);
                if (sim.Projectiles.Length == 0) continue;
                Vector2 way = Vector2.Normalize(sim.Projectiles[0].Velocity);
                float turn = Vector2.Dot(way, last);
                turned |= turn > 0.9f && turn < 0.9999f;
                last = way;
            }

            Assert.That(turned);
        }
    }
}

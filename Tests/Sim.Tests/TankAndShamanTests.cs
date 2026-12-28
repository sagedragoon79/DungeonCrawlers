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
                idle.Auto = AutoAbility.None;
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
            CombatSim sim = Crowd(HeroClass.Barbarian, "juggernaut", seconds: 0f);
            // The axe weakens as well.
            sim.Heroes[0].Stats.OnHit = Ailments.None;
            Run(sim, 7f);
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

        [TestCase(null, SimEventType.ArcaneNova)]
        [TestCase("pyromancer", SimEventType.FlameWave)]
        [TestCase("cryomancer", SimEventType.FrostNova)]
        [TestCase("archmage", SimEventType.ArcaneNova)]
        public void EveryWizardHasASpellForEnemiesWhoComeTooClose(string prestige, SimEventType spell)
        {
            var spells = new[] { SimEventType.ArcaneNova, SimEventType.FlameWave, SimEventType.FrostNova };
            CombatSim sim = Crowd(HeroClass.Wizard, prestige, seconds: 0f);
            Assert.That(Run(sim, 10f).Intersect(spells), Is.EqualTo(new[] { spell }));
            Assert.That(sim.Heroes[0].EnemiesFrozen, spell == SimEventType.FrostNova ? (NUnit.Framework.Constraints.IResolveConstraint)Is.GreaterThanOrEqualTo(sim.Config.AutoCrowd) : Is.Zero);
        }

        [Test]
        public void AFlameWaveBurnsOnlyOneSide()
        {
            CombatSim sim = Crowd(HeroClass.Wizard, "pyromancer", seconds: 0f);
            // Without shots, only the wave can set anyone on fire.
            sim.Heroes[0].Stats.Range = -10f;
            for (int i = 0; i < 1200; i++)
            {
                sim.Step(Vector2.Zero);
                foreach (SimEvent wave in sim.Events)
                {
                    if (wave.Type != SimEventType.FlameWave) continue;
                    Enemy[] burning = sim.Enemies.ToArray().Where(e => e.BurnTime > 0f).ToArray();
                    Assert.That(burning, Is.Not.Empty);
                    Assert.That(burning, Has.All.Matches<Enemy>(e => Vector2.Dot(e.Position - wave.Position, wave.Direction) > 0f));
                    return;
                }
            }

            Assert.Fail("No Flame Wave");
        }

        [TestCase(null, false)]
        [TestCase("pyromancer", true)]
        [TestCase("cryomancer", false)]
        [TestCase("archmage", false)]
        public void OnlyFireballsExplode(string prestige, bool explodes) =>
            Assert.That(Run(Crowd(HeroClass.Wizard, prestige, seconds: 0f), 5f).Contains(SimEventType.Explosion), Is.EqualTo(explodes));

        [Test]
        public void AnIceStormSlowsALittleAndKeepsHurting()
        {
            CombatSim sim = Crowd(HeroClass.Wizard);
            sim.RequestCast(0);
            Run(sim, 0.2f);
            Assert.That(Count(sim, e => e.ChillTime > 0f), Is.GreaterThan(2));
            Assert.That(sim.Config.ChilledSpeed, Is.InRange(sim.Config.SlowedSpeed + 0.1f, 0.95f));
            float early = sim.Heroes[0].SignatureTotal;
            Run(sim, 1.5f);
            Assert.That(sim.Heroes[0].SignatureTotal, Is.GreaterThan(early));
        }

        [Test]
        public void ATimeStopStopsEveryoneButOnlySlowsBosses()
        {
            CombatSim sim = Crowd(HeroClass.Wizard, "archmage");
            sim.RequestCast(0);
            sim.Step(Vector2.Zero);
            Dictionary<int, Vector2> before = sim.Enemies.ToArray().Where(e => e.StopTime > 0f && !e.IsBoss).ToDictionary(e => e.Id, e => e.Position);
            Assert.That(before, Has.Count.GreaterThan(4));
            Assert.That(sim.Heroes[0].SignatureTotal, Is.EqualTo(before.Count));
            Run(sim, 1f);
            foreach (Enemy enemy in sim.Enemies)
                if (before.TryGetValue(enemy.Id, out Vector2 position)) Assert.That(enemy.Position, Is.EqualTo(position));

            var config = new SimConfig { BossSeconds = 1f, FirstWaveSpawnsPerSecond = 0f };
            PrestigeClass.Find("archmage").ApplyTo(config.Wizard);
            var fight = new CombatSim(config, 4);
            int boss = -1;
            for (int i = 0; i < 1800 && boss < 0; i++)
            {
                fight.RequestCast(2);
                fight.Step(Vector2.Zero);
                boss = Array.FindIndex(fight.Enemies.ToArray(), e => e.IsBoss && e.SlowTime > 0f);
            }

            Assert.That(boss, Is.GreaterThanOrEqualTo(0));
            Assert.That(fight.Enemies[boss].StopTime, Is.Zero);
        }

        [Test]
        public void CardsImproveTheSpellAWizardReallyHas()
        {
            Upgrade Card(string name) => Upgrade.All.First(u => u.Name == name);
            HeroStats With(string prestige, string card)
            {
                HeroStats stats = new SimConfig().Wizard;
                PrestigeClass.Find(prestige)?.ApplyTo(stats);
                Card(card).ApplyTo(stats);
                return stats;
            }

            HeroStats archmage = With("archmage", "Quick Casting");
            Assert.That(archmage.Shots, Is.EqualTo(4));
            Assert.That(Card("Quick Casting").DescriptionFor(archmage), Does.Contain("One more"));
            Assert.That(With(null, "Quick Casting").Shots, Is.EqualTo(1));
            Assert.That(With("pyromancer", "Big Blast").BlastRadius, Is.GreaterThan(1.8f));
            Assert.That(With(null, "Big Blast").AutoDamage, Is.GreaterThan(new SimConfig().Wizard.AutoDamage));
        }

        [Test]
        public void ABlastnovaBurnsAndThrowsEnemiesBack()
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

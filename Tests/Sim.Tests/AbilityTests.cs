using System;
using System.Linq;
using System.Numerics;
using DungeonCrawlers.Sim;
using NUnit.Framework;

namespace DungeonCrawlers.Tests
{
    [Parallelizable(ParallelScope.All)]
    public class AbilityTests
    {
        private const int Paladin = 0, Ranger = 1, Wizard = 2, Cleric = 3;

        /// <summary>A crowd of sturdy, harmless skeletons pressed against a party that does not attack.</summary>
        private static CombatSim Crowd(Action<SimConfig> change = null)
        {
            var config = new SimConfig
            {
                EnemyHealthScale = 50f, EnemyDamageScale = 0f, FirstLevelExperience = int.MaxValue, MaxEnemies = 60,
                Spawns = new[] { new SpawnRule(EnemyType.Skeleton, 1, 1f) }
            };
            config.Paladin.Damage = config.Ranger.Damage = config.Wizard.Damage = config.Cleric.Damage = 0f;
            change?.Invoke(config);
            var sim = new CombatSim(config, 4) { FillRoom = true };
            Run(sim, 8f);
            return sim;
        }

        private static void Run(CombatSim sim, float seconds)
        {
            for (int i = 0; i < seconds / CombatSim.StepSeconds; i++) sim.Step(Vector2.Zero);
        }

        private static bool Saw(CombatSim sim, SimEventType type) => sim.Events.Any(e => e.Type == type);

        [Test]
        public void SignatureGoesOnCooldownAndComesBack()
        {
            CombatSim sim = Crowd();
            sim.RequestCast(Wizard);
            sim.Step(Vector2.Zero);
            Assert.That(Saw(sim, SimEventType.IceStorm));

            sim.RequestCast(Wizard);
            sim.Step(Vector2.Zero);
            Assert.That(Saw(sim, SimEventType.IceStorm), Is.False);

            Run(sim, sim.Config.Wizard.SignatureCooldown);
            sim.RequestCast(Wizard);
            sim.Step(Vector2.Zero);
            Assert.That(Saw(sim, SimEventType.IceStorm));
        }

        [Test]
        public void VolleyIsNotWastedOnAnEmptyRoom()
        {
            var sim = new CombatSim(new SimConfig { FirstWaveSpawnsPerSecond = 0f }, 1);
            sim.RequestCast(Ranger);
            sim.Step(Vector2.Zero);
            Assert.That(sim.Heroes[Ranger].SignatureReady);
        }

        [Test]
        public void TauntDrawsEnemiesToThePaladinAndProtectsThem()
        {
            CombatSim sim = Crowd(c =>
            {
                c.EnemyDamageScale = 0.01f;
                c.Cleric.Heal = 0f;
                c.Paladin.Auto = c.Cleric.Auto = AutoAbility.None;
            });
            // The Holy trait would heal a little all the time.
            foreach (Hero hero in sim.Heroes) hero.Stats.PartyRegeneration = 0f;
            sim.RequestCast(Paladin);
            sim.Step(Vector2.Zero);
            float[] before = sim.Heroes.Select(h => h.Health).ToArray();
            Run(sim, 3f);

            Assert.That(sim.Heroes[Paladin].Health, Is.LessThan(before[Paladin]));
            for (int i = 1; i < 4; i++) Assert.That(sim.Heroes[i].Health, Is.EqualTo(before[i]));
        }

        [Test]
        public void TauntBunchesEnemiesAroundThePaladin()
        {
            // Compare the same moment with and without the Taunt.
            int near(bool taunt)
            {
                var sim = new CombatSim(new SimConfig { EnemyHealthScale = 100f, EnemyDamageScale = 0f }, 6);
                Run(sim, 5f);
                if (taunt) sim.RequestCast(Paladin);
                Run(sim, 2f);
                return sim.Enemies.ToArray().Count(e => Vector2.Distance(e.Position, sim.Heroes[Paladin].Position) < 2f);
            }

            Assert.That(near(true), Is.GreaterThan(near(false)));
        }

        [Test]
        public void FrozenEnemiesDoNotMove()
        {
            CombatSim sim = Crowd(c =>
            {
                c.Paladin.Range = -10f;
                PrestigeClass.Find("cryomancer").ApplyTo(c.Wizard);
            });
            sim.RequestCast(Wizard);
            sim.Step(Vector2.Zero);
            var frozen = sim.Enemies.ToArray().Where(e => e.FreezeTime > 0f).ToDictionary(e => e.Id, e => e.Position);
            Assert.That(frozen, Is.Not.Empty);

            Run(sim, 1f);
            foreach (Enemy enemy in sim.Enemies)
                if (frozen.TryGetValue(enemy.Id, out Vector2 position)) Assert.That(enemy.Position, Is.EqualTo(position));
        }

        [Test]
        public void PaladinShattersFrozenEnemies()
        {
            CombatSim sim = Crowd(c => PrestigeClass.Find("cryomancer").ApplyTo(c.Wizard));
            sim.RequestCast(Wizard);
            bool shattered = false;
            for (int i = 0; i < 120; i++)
            {
                sim.Step(Vector2.Zero);
                shattered |= Saw(sim, SimEventType.Shatter);
            }

            Assert.That(shattered);
        }

        [Test]
        public void VolleyMarksWhatItHits()
        {
            CombatSim sim = Crowd();
            sim.RequestCast(Ranger);
            Run(sim, 0.5f);
            Assert.That(sim.Enemies.ToArray().Count(e => e.MarkTime > 0f), Is.GreaterThan(3));
        }

        [Test]
        public void SanctuaryHealsHeroesInside()
        {
            var sim = new CombatSim(new SimConfig { FirstWaveSpawnsPerSecond = 0f, HeroHurtBelow = 0f }, 1);
            // The Holy trait would heal a little all the time.
            foreach (Hero hero in sim.Heroes) hero.Stats.PartyRegeneration = 0f;
            sim.Heroes[Paladin].Health = 50f;
            sim.RequestCast(Cleric);
            Run(sim, 2f);
            Assert.That(sim.Heroes[Paladin].Health, Is.EqualTo(50f + 2f * sim.Heroes[Cleric].Stats.SignatureHeal).Within(0.5f));
        }

        [Test]
        public void HolyFireHealsWhenBurningEnemiesDieInASanctuary()
        {
            // Sanctuary itself heals nothing here, so any health gained comes from Holy Fire.
            CombatSim sim = Crowd(c =>
            {
                c.EnemyHealthScale = 0.5f;
                c.Cleric.Heal = c.Cleric.SignatureHeal = 0f;
                c.BurnDamagePerSecond = 50f;
            });
            foreach (Hero hero in sim.Heroes) hero.Health = 10f;
            sim.RequestCast(Cleric);
            Run(sim, 4f);
            Assert.That(sim.Heroes[Paladin].Health, Is.GreaterThan(10f));
        }

        [Test]
        public void AbilitiesReportWhatTheyAchieved()
        {
            CombatSim sim = Crowd(c =>
            {
                c.EnemyDamageScale = 0.2f;
                // Armour blocks damage as well.
                c.Paladin.DamageTaken = 1f;
                PrestigeClass.Find("cryomancer").ApplyTo(c.Wizard);
                // Frost Novas freeze enemies too, outside of any ability.
                c.Cleric.Heal = c.Wizard.AutoCooldown = c.Cleric.AutoCooldown = 0f;
            });
            foreach (Hero hero in sim.Heroes) hero.Health *= 0.8f;
            for (int i = 0; i < 4; i++) sim.RequestCast(i);

            var ended = new System.Collections.Generic.HashSet<int>();
            for (int i = 0; i < 60 * 6; i++)
            {
                sim.Step(Vector2.Zero);
                foreach (SimEvent simEvent in sim.Events)
                    if (simEvent.Type == SimEventType.SignatureEnded) ended.Add(simEvent.Subject);
            }

            Assert.That(ended, Is.EquivalentTo(new[] { Paladin, Ranger, Wizard, Cleric }));
            foreach (Hero hero in sim.Heroes) Assert.That(hero.SignatureTotal, Is.GreaterThan(1f), hero.Class.ToString());
            Assert.That(sim.Heroes[Paladin].DamageBlocked, Is.EqualTo(sim.Heroes[Paladin].SignatureTotal));
            Assert.That(sim.Heroes[Wizard].EnemiesFrozen, Is.EqualTo((int)sim.Heroes[Wizard].SignatureTotal));
            Assert.That(sim.Heroes[Cleric].HealthRestored, Is.EqualTo(sim.Heroes[Cleric].SignatureTotal).Within(0.1f));
        }

        [Test]
        public void SlimesSplitInTwo()
        {
            var config = new SimConfig { FirstLevelExperience = int.MaxValue, MaxEnemies = 20, EnemyDamageScale = 0f };
            config.Spawns = new[] { new SpawnRule(EnemyType.Slime, 1, 1f) };
            var sim = new CombatSim(config, 2);
            for (int i = 0; i < 60 * 60 && sim.Kills == 0; i++) sim.Step(Vector2.Zero);
            Assert.That(sim.Enemies.ToArray().Count(e => e.Type == EnemyType.Slimelet), Is.EqualTo(2));
        }

        [Test]
        public void ArchersShootFromADistance()
        {
            var config = new SimConfig { FirstLevelExperience = int.MaxValue, EnemyHealthScale = 100f };
            config.Ranger.Range = config.Wizard.Range = -10f;
            config.Spawns = new[] { new SpawnRule(EnemyType.Archer, 1, 1f) };
            var sim = new CombatSim(config, 2);
            float health = sim.Heroes.Sum(h => h.Health);
            Run(sim, 10f);
            Assert.That(sim.Heroes.Sum(h => h.Health), Is.LessThan(health));
            Assert.That(sim.Enemies.ToArray().Min(e => Vector2.Distance(e.Position, sim.PartyPosition)), Is.GreaterThan(3.5f));
        }

        [Test]
        public void TheRunWaitsForAnUpgradeChoiceAndAppliesIt()
        {
            var sim = new CombatSim(new SimConfig { FirstLevelExperience = 1 }, 7);
            for (int i = 0; i < 60 * 120 && !sim.IsChoosing; i++) sim.Step(Vector2.Zero);
            Assert.That(sim.Choices.Count, Is.EqualTo(3));
            Assert.That(sim.Choices.Select(c => (c.HeroIndex, c.Upgrade)), Is.Unique);

            float time = sim.Time;
            sim.Step(Vector2.UnitX);
            Assert.That(sim.Time, Is.EqualTo(time));

            UpgradeChoice choice = sim.Choices[0];
            sim.Choose(0);
            Assert.That(sim.Heroes[choice.HeroIndex].Upgrades[choice.Upgrade], Is.EqualTo(1));
        }

        [Test]
        public void UpgradingOnePaladinLeavesTheOtherAlone()
        {
            var sim = new CombatSim(new SimConfig(), 1, new[] { HeroClass.Paladin, HeroClass.Paladin, HeroClass.Cleric, HeroClass.Cleric });
            Upgrade ironSkin = Upgrade.All.First(u => u.Name == "Iron Skin");
            ironSkin.ApplyTo(sim.Heroes[0].Stats);
            Assert.That(sim.Heroes[0].Stats.MaxHealth, Is.GreaterThan(sim.Heroes[1].Stats.MaxHealth));
            Assert.That(sim.Heroes[1].Stats.MaxHealth, Is.EqualTo(sim.Config.Paladin.MaxHealth));
        }

        [Test]
        public void EveryUpgradeChangesSomething()
        {
            foreach (HeroClass heroClass in Enum.GetValues<HeroClass>())
            {
                Upgrade[] upgrades = Upgrade.All.Where(u => u.Class == heroClass).ToArray();
                foreach (Upgrade upgrade in upgrades)
                {
                    HeroStats before = new SimConfig().StatsFor(heroClass), after = before.Clone();
                    upgrade.ApplyTo(after);
                    Assert.That(typeof(HeroStats).GetFields().Any(f => !Equals(f.GetValue(before), f.GetValue(after))), upgrade.Name);
                }
            }
        }

        [Test]
        public void LeavingAfterTheBossWinsTheRun()
        {
            var config = new SimConfig { BossSeconds = 1f, FirstWaveSpawnsPerSecond = 0f, EnemyDamageScale = 0f };
            config.Boss.Health = 300f;
            var sim = new CombatSim(config, 3);
            bool arrived = false;
            for (int i = 0; i < 60 * 60 && !sim.IsOver; i++)
            {
                Assert.That(sim.IsEscaping, Is.EqualTo(sim.BossesBeaten > 0));
                Bots.DecideAtGate(sim);
                sim.Step(sim.IsEscaping ? Bots.ToHoardOrGate(sim) : Vector2.Zero);
                arrived |= Saw(sim, SimEventType.BossArrived);
            }

            Assert.That(arrived);
            Assert.That(sim.Outcome, Is.EqualTo(RunOutcome.Won));
            Assert.That(sim.BossHealth, Is.Zero);
        }

        [Test]
        public void BossWarnsBeforeEveryChargeAndBurst()
        {
            var config = new SimConfig { BossSeconds = 1f, EnemyDamageScale = 0f, EnemyHealthScale = 100f, FirstLevelExperience = int.MaxValue };
            var sim = new CombatSim(config, 3);
            float warnedAt = float.NaN;
            BossAction last = BossAction.Chase;
            int charges = 0, bursts = 0;
            for (int i = 0; i < 60 * 40; i++)
            {
                sim.Step(Vector2.Zero);
                if (sim.BossAction == last) continue;
                if (sim.BossAction == BossAction.WarnBurst || sim.BossAction == BossAction.WarnCharge) warnedAt = sim.Time;
                bool attacked = sim.BossAction == BossAction.Charge || last == BossAction.WarnBurst;
                if (attacked) Assert.That(sim.Time - warnedAt, Is.GreaterThanOrEqualTo(config.BossWarningSeconds - 0.05f));
                if (sim.BossAction == BossAction.Charge) charges++;
                else if (last == BossAction.WarnBurst) bursts++;
                last = sim.BossAction;
            }

            Assert.That(charges, Is.GreaterThan(1));
            Assert.That(bursts, Is.GreaterThan(1));
        }
    }
}

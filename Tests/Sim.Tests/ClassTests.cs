using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using DungeonCrawlers.Sim;
using NUnit.Framework;

namespace DungeonCrawlers.Tests
{
    [Parallelizable(ParallelScope.All)]
    public class ClassTests
    {
        private static CombatSim Party(SimConfig config, HeroClass first, string prestige = null)
        {
            HeroStats stats = config.StatsFor(first).Clone();
            PrestigeClass chosen = PrestigeClass.Find(prestige);
            chosen?.ApplyTo(stats);
            var party = new List<HeroSetup> { new HeroSetup(first, stats, chosen) };
            foreach (HeroClass other in new[] { HeroClass.Ranger, HeroClass.Wizard, HeroClass.Cleric })
                party.Add(new HeroSetup(other, config.StatsFor(other).Clone()));
            return new CombatSim(config, 4, party);
        }

        /// <summary>Only the first hero can hurt anything, and the room is full of sturdy, harmless skeletons.</summary>
        private static CombatSim Crowd(HeroClass first, string prestige = null, float enemyHealth = 50f, Action<SimConfig> change = null)
        {
            var config = new SimConfig
            {
                EnemyHealthScale = enemyHealth, EnemyDamageScale = 0f, FirstLevelExperience = int.MaxValue, MaxEnemies = 60,
                HeroExperienceScale = 0f, Spawns = new[] { new SpawnRule(EnemyType.Skeleton, 1, 1f) }
            };
            config.Ranger.Range = config.Wizard.Range = config.Cleric.Range = -10f;
            config.Paladin.Auto = config.Ranger.Auto = config.Wizard.Auto = config.Cleric.Auto = AutoAbility.None;
            change?.Invoke(config);
            CombatSim sim = Party(config, first, prestige);
            sim.FillRoom = true;
            Run(sim, 7f);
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

        [TestCase(HeroClass.Rogue, SimEventType.ShadowStrike)]
        [TestCase(HeroClass.Druid, SimEventType.Entangle)]
        [TestCase(HeroClass.Warlock, SimEventType.SoulDrain)]
        [TestCase(HeroClass.Barbarian, SimEventType.LeapLanded)]
        [TestCase(HeroClass.Fighter, SimEventType.Rally)]
        [TestCase(HeroClass.Wizard, SimEventType.IceStorm)]
        [TestCase(HeroClass.Wizard, SimEventType.Blizzard, "cryomancer")]
        [TestCase(HeroClass.Wizard, SimEventType.Blastnova, "pyromancer")]
        [TestCase(HeroClass.Wizard, SimEventType.TimeStop, "archmage")]
        public void EverySignatureAchievesSomethingAndEnds(HeroClass heroClass, SimEventType shows, string prestige = null)
        {
            CombatSim sim = Crowd(heroClass, prestige);
            sim.RequestCast(0);
            HashSet<SimEventType> seen = Run(sim, 6f);
            Assert.That(seen, Does.Contain(shows));
            Assert.That(seen, Does.Contain(SimEventType.SignatureEnded));
            Assert.That(sim.Heroes[0].SignatureTotal, Is.GreaterThan(10f));
        }

        [Test]
        public void EntangledEnemiesStayWhereTheyAre()
        {
            // The Druid's own attack is off, so only the roots can hold anyone.
            CombatSim sim = Crowd(HeroClass.Druid, change: c => c.Druid.Range = -10f);
            sim.RequestCast(0);
            Run(sim, 0.1f);
            Dictionary<int, Vector2> held = sim.Enemies.ToArray().Where(e => e.HoldTime > 0f).ToDictionary(e => e.Id, e => e.Position);
            Assert.That(held, Is.Not.Empty);
            Run(sim, 2f);
            foreach (Enemy enemy in sim.Enemies)
                if (held.TryGetValue(enemy.Id, out Vector2 position)) Assert.That(enemy.Position, Is.EqualTo(position));
        }

        [Test]
        public void ShadowStrikePutsEveryHitOnALoneEnemy()
        {
            var config = new SimConfig { FirstWaveSpawnsPerSecond = 0f, BossSeconds = 0f, SpawnShareDuringBoss = 0f, BossSummons = 0 };
            foreach (HeroClass heroClass in Enum.GetValues(typeof(HeroClass))) config.StatsFor(heroClass).Range = -10f;
            config.Rogue.CritChance = 0f;
            CombatSim sim = Party(config, HeroClass.Rogue);
            for (int i = 0; i < 60 * 20 && sim.Heroes[0].SignatureReady; i++)
            {
                sim.RequestCast(0);
                sim.Step(Vector2.Zero);
            }

            Assert.That(sim.Heroes[0].SignatureTotal, Is.EqualTo(config.Rogue.Strikes * config.Rogue.SignatureDamage).Within(0.5f));
        }

        [Test]
        public void ShadowStrikeOnlyMovesBetweenEnemiesThatStandClose()
        {
            CombatSim sim = Crowd(HeroClass.Rogue);
            Hero rogue = sim.Heroes[0];
            sim.RequestCast(0);
            sim.Step(Vector2.Zero);
            SimEvent[] strikes = sim.Events.Where(e => e.Type == SimEventType.ShadowStrike).ToArray();
            Assert.That(strikes.Length, Is.EqualTo(rogue.Stats.Strikes));
            // The first strike crosses the gap to the crowd. Both ends can be an enemy's width further apart.
            Assert.That(strikes.Skip(1).Max(e => e.Direction.Length()), Is.LessThan(rogue.Stats.SignatureRadius + 0.6f));
            Assert.That(strikes.Max(e => Vector2.Distance(e.Position + e.Direction, rogue.Position)), Is.LessThan(rogue.Stats.SignatureReach + 0.6f));
        }

        [Test]
        public void OnlyHeroesWithAutoCastUseTheirAbilityUnasked()
        {
            CombatSim sim = Crowd(HeroClass.Paladin, change: c => c.Wizard.SignatureReach = c.Ranger.SignatureReach = 9f);
            sim.Heroes[2].AutoCast = true;
            Assert.That(sim.AutoCast, Is.False);
            HashSet<SimEventType> seen = Run(sim, 2f);
            Assert.That(seen, Does.Contain(SimEventType.IceStorm));
            Assert.That(seen, Does.Not.Contain(SimEventType.Taunt));
            Assert.That(seen, Does.Not.Contain(SimEventType.VolleyHit));
        }

        [Test]
        public void APaladinLaysOnHandsOnlyWhenSomeoneIsBadlyHurt()
        {
            CombatSim sim = EmptyRoom(Fresh(HeroClass.Paladin), Fresh(HeroClass.Ranger), Fresh(HeroClass.Wizard), Fresh(HeroClass.Rogue));
            HeroStats paladin = sim.Heroes[0].Stats;
            sim.Heroes[2].Health *= 0.8f;
            Assert.That(Run(sim, 1f), Does.Not.Contain(SimEventType.LayOnHands));

            sim.Heroes[2].Health = 20f;
            Run(sim, 1f);
            Assert.That(sim.Heroes[2].Health, Is.EqualTo(20f + paladin.AutoHeal).Within(0.01f));
            Run(sim, paladin.AutoCooldown);
            Assert.That(sim.Heroes[2].Health, Is.EqualTo(20f + 2f * paladin.AutoHeal).Within(0.01f));
        }

        [Test]
        public void EncoreBringsBackEveryoneElsesAbilities()
        {
            CombatSim sim = EmptyRoom(Fresh(HeroClass.Bard), Fresh(HeroClass.Bard), Fresh(HeroClass.Wizard), Fresh(HeroClass.Rogue));
            sim.RequestCast(0);
            sim.Step(Vector2.Zero);
            Assert.That(sim.Heroes[0].SignatureReady, "an Encore with nothing to bring back is not wasted");

            sim.Heroes[1].SignatureWait = sim.Heroes[2].SignatureWait = 10f;
            sim.Heroes[3].SignatureWait = 2f;
            sim.RequestCast(0);
            sim.Step(Vector2.Zero);
            float saved = sim.Heroes[0].Stats.EncoreSeconds;
            Assert.That(sim.Heroes[1].SignatureWait, Is.EqualTo(10f).Within(0.05f), "Bards do not bring back each other's");
            Assert.That(sim.Heroes[2].SignatureWait, Is.EqualTo(10f - saved).Within(0.05f));
            Assert.That(sim.Heroes[3].SignatureReady);
            Assert.That(sim.Heroes[0].SignatureTotal, Is.EqualTo(saved + 2f).Within(0.05f));
        }

        [Test]
        public void EncoreHealsThePartyEvenWithNoAbilitiesToBringBack()
        {
            CombatSim sim = EmptyRoom(Fresh(HeroClass.Bard), Fresh(HeroClass.Ranger), Fresh(HeroClass.Wizard), Fresh(HeroClass.Rogue));
            sim.Heroes[0].Stats.Auto = AutoAbility.None;
            foreach (Hero hero in sim.Heroes) hero.Health = 30f;
            sim.Heroes[3].IsDown = true;
            sim.Heroes[3].Health = 0f;
            sim.Heroes[0].AutoCast = true;
            Run(sim, 0.1f);

            float heal = sim.Heroes[0].Stats.SignatureHeal;
            Assert.That(sim.Heroes.Select(h => h.Health), Is.EqualTo(new[] { 30f + heal, 30f + heal, 30f + heal, 0f }).Within(0.01f));
            Assert.That(sim.Heroes[0].EncoreHealed, Is.EqualTo(3f * heal).Within(0.01f));
            Assert.That(sim.Heroes[0].HealthRestored, Is.EqualTo(3f * heal).Within(0.01f));
            Assert.That(sim.Heroes[0].SignatureReady, Is.False);
        }

        [Test]
        public void ADruidHealsEveryoneOnceThePartyIsHurt()
        {
            CombatSim sim = EmptyRoom(Fresh(HeroClass.Druid), Fresh(HeroClass.Ranger), Fresh(HeroClass.Wizard), Fresh(HeroClass.Rogue));
            HeroStats druid = sim.Heroes[0].Stats;
            sim.Heroes[1].Health *= 0.7f;
            Assert.That(Run(sim, 1f), Does.Not.Contain(SimEventType.Bloom), "one scratch is not worth a bloom");

            foreach (Hero hero in sim.Heroes) hero.Health = 20f;
            Run(sim, druid.AutoCooldown - 1f);
            foreach (Hero hero in sim.Heroes) Assert.That(hero.Health, Is.EqualTo(20f + druid.AutoHeal).Within(0.01f));
            Run(sim, 1.1f);
            foreach (Hero hero in sim.Heroes) Assert.That(hero.Health, Is.EqualTo(20f + 2f * druid.AutoHeal).Within(0.01f));
        }

        [Test]
        public void TheBloomsOfSeveralDruidsDoNotAddUp()
        {
            CombatSim sim = EmptyRoom(Fresh(HeroClass.Druid), Fresh(HeroClass.Druid), Fresh(HeroClass.Druid), Fresh(HeroClass.Rogue));
            HeroStats druid = sim.Heroes[0].Stats;
            foreach (Hero hero in sim.Heroes) hero.Health = 20f;
            Run(sim, druid.AutoCooldown - 1f);
            foreach (Hero hero in sim.Heroes) Assert.That(hero.Health, Is.EqualTo(20f + druid.AutoHeal).Within(0.01f));
        }

        [Test]
        public void ABardMakesTheWholePartyAttackFaster()
        {
            float cooldownAfterOneSecond(HeroClass fourth)
            {
                CombatSim sim = EmptyRoom(Fresh(HeroClass.Paladin), Fresh(HeroClass.Ranger), Fresh(HeroClass.Wizard), Fresh(fourth));
                sim.Heroes[2].Cooldown = 5f;
                Run(sim, 1f);
                return sim.Heroes[2].Cooldown;
            }

            float haste = new SimConfig().Bard.PartyHaste;
            Assert.That(cooldownAfterOneSecond(HeroClass.Rogue), Is.EqualTo(4f).Within(0.03f));
            Assert.That(cooldownAfterOneSecond(HeroClass.Bard), Is.EqualTo(4f - haste).Within(0.03f));
        }

        [Test]
        public void ALeapLandsInTheCrowdAndTheBarbarianWalksBack()
        {
            CombatSim sim = Crowd(HeroClass.Barbarian);
            Hero barbarian = sim.Heroes[0];
            sim.RequestCast(0);
            sim.Step(Vector2.Zero);
            Assert.That(barbarian.LeapTime, Is.GreaterThan(0f));
            Vector2 target = barbarian.LeapTo;
            while (barbarian.LeapTime > 0f) sim.Step(Vector2.Zero);
            Assert.That(Vector2.Distance(barbarian.Position, target), Is.LessThan(0.01f));
            Run(sim, 2f);
            Assert.That(Vector2.Distance(barbarian.Position, sim.PartyPosition), Is.LessThan(1.5f));
        }

        [Test]
        public void RageMakesAWoundedBarbarianHitHarder()
        {
            float damage(float health)
            {
                CombatSim sim = Crowd(HeroClass.Barbarian);
                sim.Heroes[0].Health = health;
                float before = sim.Heroes[0].DamageDealt;
                Run(sim, 1.2f);
                return sim.Heroes[0].DamageDealt - before;
            }

            Assert.That(damage(1f), Is.GreaterThan(damage(new SimConfig().Barbarian.MaxHealth) * 1.3f));
        }

        [Test]
        public void CursedEnemiesBurstWhenTheyDie() =>
            Assert.That(Run(Crowd(HeroClass.Warlock, enemyHealth: 0.5f), 3f), Does.Contain(SimEventType.CurseBurst));

        [Test]
        public void AFighterThrowsSpearsAtWhatTheSwordCannotReach()
        {
            CombatSim sim = Crowd(HeroClass.Fighter, change: c => c.Fighter.Range = -10f);
            Assert.That(sim.Heroes[0].DamageDealt, Is.GreaterThan(0f));
        }

        [Test]
        public void EveryClassHasFourUpgradesAQuestCardAndAtLeastThreePrestigeClasses([Values] HeroClass heroClass)
        {
            Assert.That(Upgrade.All.Count(u => u.Class == heroClass && !u.IsQuestCard), Is.EqualTo(4));
            Assert.That(Upgrade.All.Count(u => u.Class == heroClass && u.IsQuestCard), Is.EqualTo(1));
            Assert.That(PrestigeClass.For(heroClass).Count, Is.EqualTo(3));
            Assert.That(PrestigeClass.For(heroClass).All(p => p.Description.Length <= 90));
        }

        [Test]
        public void PrestigeIdsAreUnique() => Assert.That(PrestigeClass.All.Select(p => p.Id), Is.Unique);

        private static IEnumerable<string> PrestigeIds => PrestigeClass.All.Select(p => p.Id);

        [TestCaseSource(nameof(PrestigeIds))]
        public void EveryPrestigeClassCanPlayAWholeRun(string id)
        {
            PrestigeClass prestige = PrestigeClass.Find(id);
            CombatSim sim = Party(new SimConfig(), prestige.Class, id);
            sim.AutoCast = true;
            while (!sim.IsOver && sim.Time < 400f)
            {
                if (sim.IsChoosing) sim.Choose(0);
                Bots.DecideAtGate(sim);
                sim.Step(Bots.Kite(sim));
            }

            Assert.That(sim.Heroes[0].DamageDealt, Is.GreaterThan(500f));
            Assert.That(sim.Heroes.All(h => float.IsFinite(h.Health) && float.IsFinite(h.Position.X)));
        }

        [Test]
        public void MonsterHuntersMarkTheirPrey() =>
            Assert.That(Count(Crowd(HeroClass.Ranger, "monster-hunter", change: c => c.Ranger.Range = 8f), e => e.MarkTime > 0f), Is.GreaterThan(0));

        [Test]
        public void WolvesBiteForTheBeastmaster()
        {
            // The hero never shoots, so all damage comes from the wolves.
            CombatSim sim = Crowd(HeroClass.Ranger, "beastmaster");
            Assert.That(sim.Companions.Length, Is.EqualTo(2));
            Assert.That(sim.Heroes[0].DamageDealt, Is.GreaterThan(50f));
        }

        [Test]
        public void ArcaneArrowsExplode() =>
            Assert.That(Run(Crowd(HeroClass.Ranger, "arcane-archer", change: c => c.Ranger.Range = 8f), 1f), Does.Contain(SimEventType.Explosion));

        [Test]
        public void ACryomancerSlowsInsteadOfBurning()
        {
            CombatSim sim = Crowd(HeroClass.Wizard, "cryomancer", change: c => c.Wizard.Range = 7f);
            sim.Heroes[2].Stats.OnHit = Ailments.None;
            Run(sim, 4f);
            Assert.That(Count(sim, e => e.SlowTime > 0f), Is.GreaterThan(0));
            Assert.That(Count(sim, e => e.BurnTime > 0f), Is.EqualTo(0));
        }

        [Test]
        public void AnAvengerStrikesBack()
        {
            CombatSim sim = Crowd(HeroClass.Paladin, "avenger", change: c => c.Paladin.Range = -10f);
            Assert.That(sim.Heroes[0].DamageDealt, Is.GreaterThan(0f));
        }

        [Test]
        public void StormcallersUseLightning() =>
            Assert.That(Run(Crowd(HeroClass.Druid, "stormcaller"), 2f), Does.Contain(SimEventType.Lightning));

        [Test]
        public void AShapeshifterGrowsThornsAtWhatTheClawsCannotReach()
        {
            CombatSim sim = Crowd(HeroClass.Druid, "shapeshifter");
            sim.Heroes[0].Stats.Range = -10f;
            Run(sim, 4f);
            Assert.That(sim.Zones.ToArray().Any(z => z.Type == ZoneType.Thorns));
        }

        [Test]
        public void AGuardianProtectsTheParty()
        {
            float share = 1f;
            float Lost(string prestige)
            {
                CombatSim sim = Crowd(HeroClass.Paladin, prestige, change: c =>
                {
                    c.EnemyDamageScale = 0.05f;
                    // Weakened enemies would hide the difference.
                    c.WeakenedDamage = 1f;
                    c.HeroHurtBelow = 0f;
                });
                if (prestige != null) share = sim.Heroes[0].Stats.PartyDamageTaken;
                return sim.Heroes.Skip(1).Sum(h => h.Stats.MaxHealth - h.Health);
            }

            float guarded = Lost("guardian");
            Assert.That(share, Is.LessThan(1f));
            Assert.That(guarded, Is.LessThan(Lost(null)));
        }

        private static CombatSim EmptyRoom(params HeroSetup[] party) =>
            new CombatSim(new SimConfig { FirstWaveSpawnsPerSecond = 0f, SpawnsPerSecondPerWave = 0f }, 4, party);

        private static HeroSetup Fresh(HeroClass heroClass, string prestige = null)
        {
            HeroStats stats = new SimConfig().StatsFor(heroClass).Clone();
            PrestigeClass chosen = PrestigeClass.Find(prestige);
            chosen?.ApplyTo(stats);
            return new HeroSetup(heroClass, stats, chosen);
        }

        [TestCase(HeroClass.Ranger, null, 1f)]
        [TestCase(HeroClass.Paladin, null, 1.25f)]
        [TestCase(HeroClass.Druid, "grove-keeper", 1.25f)]
        [TestCase(HeroClass.Cleric, null, 1.5f)]
        [TestCase(HeroClass.Cleric, "high-priest", 2.5f)]
        public void AStandingHealerSpeedsUpRevives(HeroClass heroClass, string prestige, float speed)
        {
            CombatSim sim = EmptyRoom(Fresh(heroClass, prestige), Fresh(HeroClass.Ranger), Fresh(HeroClass.Ranger), Fresh(HeroClass.Ranger));
            sim.Heroes[1].IsDown = true;
            while (sim.Heroes[1].IsDown) sim.Step(Vector2.Zero);
            Assert.That(sim.Time, Is.EqualTo(sim.Config.ReviveSeconds / speed).Within(0.05f));
        }

        [Test]
        public void AFallenHealerDoesNotHelpAndTwoDoNotAddUp()
        {
            CombatSim sim = EmptyRoom(Fresh(HeroClass.Cleric), Fresh(HeroClass.Cleric), Fresh(HeroClass.Ranger), Fresh(HeroClass.Ranger));
            sim.Heroes[2].IsDown = true;
            sim.Step(Vector2.Zero);
            float both = sim.Heroes[2].ReviveProgress;
            Assert.That(both, Is.EqualTo(1.5f * CombatSim.StepSeconds / sim.Config.ReviveSeconds).Within(0.0001f));

            sim.Heroes[0].IsDown = sim.Heroes[1].IsDown = true;
            sim.Step(Vector2.Zero);
            Assert.That(sim.Heroes[2].ReviveProgress - both, Is.EqualTo(both / 1.5f).Within(0.0001f));
        }

        [Test]
        public void AHealerDoesNotMakeReviveProgressDrainFaster()
        {
            CombatSim sim = EmptyRoom(Fresh(HeroClass.Cleric), Fresh(HeroClass.Ranger), Fresh(HeroClass.Ranger), Fresh(HeroClass.Ranger));
            Hero fallen = sim.Heroes[1];
            fallen.IsDown = true;
            fallen.ReviveProgress = 0.9f;
            fallen.Position = new Vector2(15f, 0f);
            Run(sim, 1f);
            Assert.That(fallen.ReviveProgress, Is.EqualTo(0.9f - 1f / sim.Config.ReviveSeconds).Within(0.02f));
        }
    }
}

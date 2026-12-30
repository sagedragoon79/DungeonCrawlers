using System;
using System.Linq;
using System.Numerics;
using DungeonCrawlers.Sim;
using NUnit.Framework;

namespace DungeonCrawlers.Tests
{
    /// <summary>The powers of legendary offhands, helms, legs, gloves, boots, cloaks, belts and necks.</summary>
    public class PowerTests
    {
        private static readonly HeroClass[] Party = { HeroClass.Paladin, HeroClass.Ranger, HeroClass.Wizard, HeroClass.Cleric };

        /// <summary>Enemies that hardly die against heroes who never do, so nothing but the power makes a difference.</summary>
        private static CombatSim Play(PowerKind? power, float seconds, bool walks = false, float health = 0.6f, Action<HeroSetup> wear = null,
            Action<CombatSim> each = null, float damage = 0.3f, int wearer = 0)
        {
            var config = new SimConfig { IsOneRoom = true, Surprises = Array.Empty<SurpriseKind>(), EnemyHealthScale = 60f, EnemyDamageScale = damage, BossSeconds = 1000f };
            HeroSetup[] party = Party.Select(c => new HeroSetup(c, config.StatsFor(c)) { AutoCast = true }).ToArray();
            foreach (HeroSetup hero in party) wear?.Invoke(hero);
            if (power != null) party[wearer].Powers.Add(LegendaryPower.All[(int)power]);
            var run = new CombatSim(config, 1, party);
            for (float t = 0f; t < seconds && !run.IsOver; t += CombatSim.StepSeconds)
            {
                if (run.IsChoosing) run.Choose(0);
                foreach (Hero hero in run.Heroes) hero.Health = hero.Stats.MaxHealth * health;
                run.Step(walks ? new Vector2(MathF.Cos(t * 0.6f), MathF.Sin(t * 0.6f)) : Vector2.Zero);
                each?.Invoke(run);
            }

            return run;
        }

        [TestCase(PowerKind.EchoingCrown)]
        [TestCase(PowerKind.MercysVisor)]
        [TestCase(PowerKind.BrawlersFists)]
        [TestCase(PowerKind.ReapersGrip)]
        [TestCase(PowerKind.ChannelersTouch)]
        [TestCase(PowerKind.CinderPath)]
        [TestCase(PowerKind.RunningStart)]
        [TestCase(PowerKind.ColdFeet)]
        [TestCase(PowerKind.Dawnstone)]
        [TestCase(PowerKind.WarHorn)]
        [TestCase(PowerKind.HeartOfTheCompany)]
        public void ThePowerShowsWhenItGoesOff(PowerKind kind)
        {
            int Count(PowerKind? worn)
            {
                int seen = 0;
                Play(worn, 60f, true, 0.25f, null, r => seen += r.Events.Count(e => e.Type == SimEventType.PowerReleased && e.Subject == (int)kind));
                return seen;
            }

            Assert.That(Count(null), Is.Zero);
            Assert.That(Count(kind), Is.GreaterThan(0));
        }

        [TestCase(PowerKind.AnsweringWall, false)]
        [TestCase(PowerKind.GrudgeStone, false)]
        [TestCase(PowerKind.UnfinishedTale, false)]
        [TestCase(PowerKind.BrawlersFists, false)]
        [TestCase(PowerKind.ReapersGrip, false)]
        [TestCase(PowerKind.ChannelersTouch, false)]
        [TestCase(PowerKind.CinderPath, true)]
        [TestCase(PowerKind.RunningStart, true)]
        [TestCase(PowerKind.AnyWayBuckle, false)]
        [TestCase(PowerKind.WarHorn, false)]
        public void TheWearerHitsHarder(PowerKind kind, bool walks)
        {
            Trinket spurs = Trinket.All.First(t => t.Kind == TrinketKind.FlankerSpurs);
            // An attack every few seconds only shows for someone who attacks while walking.
            int wearer = walks ? 1 : 0;
            float Dealt(PowerKind? worn) => Play(worn, 60f, walks, wear: h =>
            {
                h.Stats.BlockChance = 0.35f;
                h.Stats.ElementDamage.Poison = 0.2f;
                // In the wrong place, so only a buckle makes it work.
                (h.Trinket, h.TrinketRank) = (spurs, 3);
            }, wearer: wearer).Heroes[wearer].DamageDealt;

            Assert.That(Dealt(kind), Is.GreaterThan(Dealt(null) * 1.03f));
        }

        [TestCase(PowerKind.LongRoad, 0)]
        [TestCase(PowerKind.StandFast, 0)]
        [TestCase(PowerKind.ChameleonCloak, 0)]
        [TestCase(PowerKind.Dawnstone, 0)]
        public void TheWearerTakesLess(PowerKind kind, int wearer)
        {
            float Lost(PowerKind? worn) => Enum.GetValues(typeof(HurtBy)).Cast<HurtBy>().Sum(Play(worn, 120f, wearer: wearer).Heroes[wearer].HealthLostTo);
            Assert.That(Lost(kind), Is.LessThan(Lost(null) * 0.99f));
        }

        [Test]
        public void AnUntouchedMantleTakesTheFirstBlow()
        {
            int covered = 0;
            float taken = 0f, before = 0f;
            Play(PowerKind.UntouchedMantle, 60f, each: r =>
            {
                float lost = Enum.GetValues(typeof(HurtBy)).Cast<HurtBy>().Sum(r.Heroes[2].HealthLostTo);
                if (r.Events.Any(e => e.Type == SimEventType.HitBlocked))
                {
                    covered++;
                    taken += lost - before;
                }

                before = lost;
            }, wearer: 2);
            Assert.That(covered, Is.GreaterThan(0));
            Assert.That(taken, Is.Zero);
        }

        [Test]
        public void ASharedShelterCoversTheOthers()
        {
            float Lost(PowerKind? worn) => Play(worn, 90f, wear: h =>
            {
                if (h.Stats.MaxHealth > 100f) h.Stats.Resistance.Physical = 0.5f;
            }).Heroes.Skip(1).Sum(h => Enum.GetValues(typeof(HurtBy)).Cast<HurtBy>().Sum(h.HealthLostTo));

            Assert.That(Lost(PowerKind.SharedShelter), Is.LessThan(Lost(null)));
        }

        [Test]
        public void LastLegsRecoverOnlyWhenItIsBad()
        {
            float Gained(PowerKind? worn, float health)
            {
                float gained = 0f;
                Play(worn, 3f, false, health, null, r => gained += r.Heroes[0].Health - r.Heroes[0].Stats.MaxHealth * health, 0f);
                return gained;
            }

            Assert.That(Gained(PowerKind.LastLegs, 0.2f), Is.GreaterThan(Gained(null, 0.2f) + 3f));
            Assert.That(Gained(PowerKind.LastLegs, 0.6f), Is.EqualTo(Gained(null, 0.6f)).Within(0.01f));
        }

        [Test]
        public void HelmsLeaveTheNumbersOfTheAbilityAlone([Values(PowerKind.CrowdedMind, PowerKind.EchoingCrown)] PowerKind kind, [Values] HeroClass heroClass)
        {
            var config = new SimConfig { IsOneRoom = true, Surprises = Array.Empty<SurpriseKind>() };
            HeroSetup[] party = new[] { heroClass, HeroClass.Ranger, HeroClass.Wizard, HeroClass.Cleric }.Distinct()
                .Concat(new[] { HeroClass.Fighter, HeroClass.Rogue }).Distinct().Take(4).Select(c => new HeroSetup(c, config.StatsFor(c)) { AutoCast = true }).ToArray();
            party[0].Powers.Add(LegendaryPower.All[(int)kind]);
            var run = new CombatSim(config, 1, party);
            HeroStats stats = run.Heroes[0].Stats;
            float before = stats.SignatureDamage + stats.SignatureHeal + stats.SignatureDuration;
            // Until the first choice nothing else can change them.
            for (float t = 0f; t < 60f && !run.IsChoosing; t += CombatSim.StepSeconds)
            {
                foreach (Hero hero in run.Heroes) hero.Health = hero.Stats.MaxHealth * 0.5f;
                run.RequestCast(0);
                run.Step(Vector2.Zero);
            }

            Assert.That(stats.SignatureDamage + stats.SignatureHeal + stats.SignatureDuration, Is.EqualTo(before));
        }

        [Test]
        public void ADoubleBuckleHoldsTwoTrinkets()
        {
            var profile = new Profile();
            HeroProgress hero = profile.Party[0];
            foreach (Trinket trinket in Trinket.All) hero.Trinkets.Add(new Rank { Id = trinket.Id, Value = 1 });
            profile.SwitchTrinket(hero, Trinket.All[0]);
            profile.SwitchTrinket(hero, Trinket.All[1]);
            Assert.That((profile.WornTrinket(hero), profile.SecondTrinket(hero)), Is.EqualTo((Trinket.All[1], (Trinket)null)));

            Item belt = Wardrobe.Make(hero.Type, ItemSlot.Belt, Rarity.Legendary);
            belt.Power = "double-buckle";
            profile.Data.Bag.Add(belt);
            Assert.That(profile.Wear(hero, belt));
            profile.SwitchTrinket(hero, Trinket.All[2]);
            Assert.That((profile.WornTrinket(hero), profile.SecondTrinket(hero)), Is.EqualTo((Trinket.All[1], Trinket.All[2])));
            Hero fighter = profile.StartRun(new SimConfig(), 1).Heroes[0];
            Assert.That((fighter.Trinket, fighter.SecondTrinket, fighter.SecondTrinketRank), Is.EqualTo((Trinket.All[1], Trinket.All[2], 1)));

            profile.SwitchTrinket(hero, Trinket.All[1]);
            Assert.That((profile.WornTrinket(hero), profile.SecondTrinket(hero)), Is.EqualTo((Trinket.All[2], (Trinket)null)), "the other one moves up");
            profile.SwitchTrinket(hero, Trinket.All[3]);
            profile.TakeOff(hero, ItemSlot.Belt);
            Assert.That(profile.SecondTrinket(hero), Is.Null);
        }

        [Test]
        public void EveryKindOfItemHasItsPowers()
        {
            foreach (ItemBase kind in ItemBase.All) Assert.That(LegendaryPower.All.Any(p => p.IsFor(kind)), kind.Name);
            foreach (ItemSlot slot in Wardrobe.AllPlaces.Where(s => s != ItemSlot.SecondCharm))
                Assert.That(LegendaryPower.All.Count(p => p.Slot == slot), Is.GreaterThanOrEqualTo(3), slot.ToString());
        }
    }
}

using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using DungeonCrawlers.Sim;
using NUnit.Framework;

namespace DungeonCrawlers.Tests
{
    public class BossTests
    {
        /// <summary>A boss in one open room, right away and without helpers. Heroes neither attack nor get hurt.</summary>
        private static SimConfig Duel(BossType boss, Action<SimConfig> change = null)
        {
            Dungeon dungeon = Dungeon.All.First(d => d.Bosses.Any(b => b.Type == boss));
            var config = new SimConfig { IsOneRoom = true, BossIndex = dungeon.Bosses.TakeWhile(b => b.Type != boss).Count() };
            dungeon.ApplyTo(config);
            config.IsOneRoom = true;
            config.BossSeconds = 0.5f;
            config.SpawnShareDuringBoss = config.FirstWaveSpawnsPerSecond = 0f;
            config.EnemyDamageScale = 0f;
            config.EruptionSeconds = 0f;
            config.FirstLevelExperience = int.MaxValue;
            config.Boss.Health = 1e6f;
            foreach (HeroClass heroClass in (HeroClass[])Enum.GetValues(typeof(HeroClass)))
            {
                config.StatsFor(heroClass).Range = -10f;
                config.StatsFor(heroClass).Auto = AutoAbility.None;
            }

            change?.Invoke(config);
            return config;
        }

        /// <summary>The boss is half beaten from its first step, so it starts with its last moves.</summary>
        private static CombatSim LastMove(BossType boss, BossMove move, Action<SimConfig> change = null) => new CombatSim(Duel(boss, c =>
        {
            c.BossChangesBelow = 2f;
            c.BossLastMoves = new[] { move };
            c.BossSummons = 0;
            change?.Invoke(c);
        }), 5);

        private static List<SimEvent> Watch(CombatSim sim, float seconds, Func<CombatSim, bool> until = null, Func<CombatSim, Vector2> move = null)
        {
            var events = new List<SimEvent>();
            for (int i = 0; i < seconds * 60f && !sim.IsOver; i++)
            {
                if (sim.IsChoosing) sim.Choose(0);
                sim.Step(move?.Invoke(sim) ?? Vector2.Zero);
                events.AddRange(sim.Events);
                if (until != null && until(sim)) break;
            }

            return events;
        }

        private static int Count(CombatSim sim, EnemyType type) => sim.Enemies.ToArray().Count(e => e.Type == type);
        private static Enemy Boss(CombatSim sim) => sim.Enemies.ToArray().First(e => e.Type == EnemyType.Boss);

        private static Vector2 ToBoss(CombatSim sim) => sim.BossHealth > 0f ? Bots.Toward(sim, Boss(sim).Position) : Vector2.Zero;

        [Test]
        public void EveryBossHasOneHomeAndTheIndexPicksIt()
        {
            Assert.That(DungeonBoss.All.Select(b => (int)b.Type), Is.EqualTo(Enumerable.Range(0, Enum.GetValues(typeof(BossType)).Length)));
            Assert.That(Dungeon.All.SelectMany(d => d.Bosses), Is.EquivalentTo(DungeonBoss.All));
            Assert.That(Dungeon.All.Select(d => (int)d.Bosses[0].Type), Is.EqualTo(Dungeon.All.Select(d => (int)d.Kind)));
            foreach (Dungeon dungeon in Dungeon.All)
            {
                for (int i = 0; i < dungeon.Bosses.Count; i++)
                {
                    var config = new SimConfig { BossIndex = i };
                    dungeon.ApplyTo(config);
                    Assert.That(config.BossHere, Is.SameAs(dungeon.Bosses[i]));
                    // The stairs lead to the same fight.
                    var run = new SimConfig { BossIndex = i };
                    dungeon.ReplaceIn(run);
                    Assert.That((run.BossMoves, run.BossLastMoves, run.BossDeepMove, run.BossSummon, run.BossKind), Is.EqualTo((config.BossMoves, config.BossLastMoves, config.BossDeepMove, config.BossSummon, config.BossKind)));
                }
            }
        }

        [Test]
        public void EveryBossKeepsAMoveOfItsOwnForTheSecondHalf([Values] BossType kind)
        {
            var others = DungeonBoss.All.Where(b => b.Type != kind).SelectMany(b => Duel(b.Type).BossLastMoves.Concat(Duel(b.Type).BossMoves));
            SimConfig config = Duel(kind);
            BossMove own = config.BossLastMoves[0];
            Assert.That(others.Concat(config.BossMoves), Does.Not.Contain(own));

            var calm = new CombatSim(Duel(kind), 5);
            Watch(calm, 20f);
            Assert.That(calm.BossHasChanged, Is.False);

            var sim = new CombatSim(Duel(kind, c => c.BossChangesBelow = 2f), 5);
            List<SimEvent> events = Watch(sim, 20f);
            Assert.That(events.Count(e => e.Type == SimEventType.BossChanged), Is.EqualTo(1));
            Assert.That(sim.BossHasChanged);
        }

        [Test]
        public void ABossThatChargesIntoAWallIsDazedAndCanBeHurtMore()
        {
            CombatSim sim = LastMove(BossType.BoneKing, BossMove.Charge, c => c.PillarCount = 0);
            // The party waits in a corner, so every charge ends at a wall.
            List<SimEvent> events = Watch(sim, 60f, s => s.BossAction == BossAction.Dazed, _ => new Vector2(1f, 1f));
            Assert.That(events.Any(e => e.Type == SimEventType.BossDazed));
            Vector2 where = Boss(sim).Position;
            Watch(sim, sim.Config.BossDazedSeconds * 0.8f);
            Assert.That(Boss(sim).Position, Is.EqualTo(where));
            Watch(sim, 1f);
            Assert.That(sim.BossAction, Is.Not.EqualTo(BossAction.Dazed));
        }

        [Test]
        public void HeroesHurtADazedBossMore()
        {
            float LostWhileDazed(float factor)
            {
                CombatSim sim = LastMove(BossType.CinderGolem, BossMove.FireLines, c =>
                {
                    c.BossDazedDamage = factor;
                    c.Ranger = new SimConfig().Ranger;
                });
                Watch(sim, 60f, s => s.BossAction == BossAction.Dazed, ToBoss);
                float before = sim.BossHealth;
                Watch(sim, 1.5f);
                Assert.That(sim.BossAction, Is.EqualTo(BossAction.Dazed));
                return before - sim.BossHealth;
            }

            float usual = LostWhileDazed(1f);
            Assert.That(usual, Is.GreaterThan(0f));
            Assert.That(LostWhileDazed(1.5f), Is.EqualTo(usual * 1.5f).Within(usual * 0.1f));
        }

        [Test]
        public void EggsHatchUnlessTheyAreSmashed()
        {
            CombatSim sim = LastMove(BossType.Broodmother, BossMove.Eggs, c => c.BossActionSeconds = 30f);
            Watch(sim, 60f, s => Count(s, EnemyType.Egg) > 0);
            Assert.That(Count(sim, EnemyType.Egg), Is.EqualTo(sim.Config.BossEggs));
            Watch(sim, sim.Config.EggSeconds - 0.2f);
            Assert.That(Count(sim, EnemyType.Spiderling), Is.Zero);
            Watch(sim, 0.5f);
            Assert.That(Count(sim, EnemyType.Egg), Is.Zero);
            Assert.That(Count(sim, EnemyType.Spiderling), Is.EqualTo(sim.Config.BossEggs * sim.Config.EggPack));

            // Heroes who can reach them have time to smash them.
            sim = LastMove(BossType.Broodmother, BossMove.Eggs, c =>
            {
                c.BossActionSeconds = 30f;
                c.Egg.Health = 1f;
                c.Ranger = new SimConfig().Ranger;
            });
            List<SimEvent> events = Watch(sim, 25f, null, ToBoss);
            Assert.That(events.Count(e => e.Type == SimEventType.EggLaid), Is.GreaterThan(0));
            Assert.That(events.Count(e => e.Type == SimEventType.EggHatched), Is.LessThan(events.Count(e => e.Type == SimEventType.EggLaid)));
        }

        [Test]
        public void EggsStayClearOfHeroes()
        {
            int laid = 0, covered = 0;
            for (int seed = 1; seed <= 20; seed++)
            {
                var sim = new CombatSim(Duel(BossType.Broodmother, c =>
                {
                    c.BossChangesBelow = 2f;
                    c.BossLastMoves = new[] { BossMove.Eggs };
                    c.PillarCount = 0;
                }), seed);
                for (int i = 0; i < 60 * 20; i++)
                {
                    // The party stands where eggs would land.
                    bool isFar = sim.BossHealth > 0f && Vector2.Distance(Boss(sim).Position, sim.PartyPosition) > 2.4f;
                    sim.Step(isFar ? ToBoss(sim) : Vector2.Zero);
                    foreach (SimEvent e in sim.Events.Where(e => e.Type == SimEventType.EggLaid))
                    {
                        laid++;
                        if (sim.Heroes.Any(h => Vector2.Distance(h.Position, e.Position) < 1.1f)) covered++;
                    }
                }
            }

            TestContext.WriteLine($"{covered} of {laid} eggs were laid on a hero");
            Assert.That(laid, Is.GreaterThan(100));
            // Walls can leave no better spot.
            Assert.That(covered, Is.LessThan(laid * 0.03f));
        }

        [Test]
        public void LanternsProtectTheLichUntilTheyAreGone()
        {
            CombatSim sim = LastMove(BossType.PaleLich, BossMove.Lanterns, c => c.BossActionSeconds = 30f);
            Watch(sim, 60f, s => s.LanternCount > 0);
            Assert.That(sim.LanternCount, Is.EqualTo(sim.Config.BossLanterns));
            Assert.That(sim.BossOpenness(Boss(sim)), Is.EqualTo(sim.Config.BossLanternDamage));
            Assert.That(sim.BossOpenness(sim.Enemies.ToArray().First(e => e.Type == EnemyType.SoulLantern)), Is.EqualTo(1f));
            List<SimEvent> events = Watch(sim, sim.Config.LanternSeconds + 0.1f);
            Assert.That(events.Count(e => e.Type == SimEventType.LanternsBroken), Is.EqualTo(1));
            Assert.That(sim.BossOpenness(Boss(sim)), Is.EqualTo(1f));
        }

        [Test]
        public void TheLichOnlyReplacesMissingLanterns()
        {
            CombatSim sim = LastMove(BossType.PaleLich, BossMove.Lanterns, c =>
            {
                c.BossActionSeconds = 2f;
                c.LanternSeconds = 15f;
            });
            int most = 0, lit = 0;
            for (int i = 0; i < 60 * 60; i++)
            {
                lit += Watch(sim, CombatSim.StepSeconds).Count(e => e.Type == SimEventType.LanternRaised);
                most = Math.Max(most, sim.LanternCount);
            }

            Assert.That(most, Is.EqualTo(sim.Config.BossLanterns));
            Assert.That(lit, Is.GreaterThan(sim.Config.BossLanterns));
        }

        [Test]
        public void TheMireQueenDivesToThePartyAndWarnsBeforeSheSurfaces()
        {
            CombatSim sim = LastMove(BossType.MireQueen, BossMove.Dive, c =>
            {
                c.EnemyDamageScale = 0.1f;
                c.BossDiveSeconds = 20f;
            });
            Watch(sim, 60f, s => s.BossAction == BossAction.Dive);
            Assert.That(sim.BossOpenness(Boss(sim)), Is.EqualTo(sim.Config.BossDiveDamage));
            Watch(sim, 20f, s => s.BossAction == BossAction.Surface);
            Assert.That(Vector2.Distance(Boss(sim).Position, sim.PartyPosition), Is.LessThan(1.5f));
            // Nobody is hurt before the floor breaks, and everybody close is hurt when it does.
            Assert.That(Watch(sim, sim.Config.BossWarningSeconds - 0.1f).Any(e => e.Type == SimEventType.HeroHurt), Is.False);
            Assert.That(Watch(sim, 0.2f).Count(e => e.Type == SimEventType.HeroHurt), Is.GreaterThan(0));
        }

        [Test]
        public void ThereIsAlwaysASafeSpotBetweenRingsAndFireLines([Values(BossType.BoneKing, BossType.CinderGolem)] BossType kind)
        {
            CombatSim sim = LastMove(kind, kind == BossType.BoneKing ? BossMove.Rings : BossMove.FireLines, c =>
            {
                c.BossActionSeconds = 30f;
                c.PillarCount = 0;
            });
            Watch(sim, 60f, s => s.Hazards.Length > 0);
            Hazard[] hazards = sim.Hazards.ToArray();
            Assert.That(hazards.Length, Is.GreaterThan(15));
            Assert.That(hazards.Min(h => h.Warning), Is.GreaterThan(sim.Config.BossWarningSeconds * 0.9f));
            // Wherever someone stands, a short walk leads out of everything that breaks out within the next moment.
            foreach (Hazard hit in hazards)
            {
                bool escapes = Enumerable.Range(0, 24).SelectMany(a => new[] { 1f, 1.5f, 2f, 2.5f }, (a, d) =>
                        hit.Position + new Vector2(MathF.Cos(a * MathF.PI / 12f), MathF.Sin(a * MathF.PI / 12f)) * d)
                    .Any(p => hazards.All(h => MathF.Abs(h.Warning - hit.Warning) > 0.3f || Vector2.Distance(h.Position, p) > h.Radius + sim.Config.HeroRadius));
                Assert.That(escapes);
            }
        }

        /// <summary>In one room without pillars, with nothing around but the boss, which repeats this move.</summary>
        private static CombatSim Repeats(BossType boss, BossMove move, Action<SimConfig> change = null) => LastMove(boss, move, c =>
        {
            c.PillarCount = 0;
            c.BossActionSeconds = 30f;
            c.EnemyDamageScale = 0.001f;
            change?.Invoke(c);
        });

        [Test]
        public void TheRiderChargesThreeTimesAndLeavesFire()
        {
            CombatSim sim = Repeats(BossType.HeadlessRider, BossMove.Gallop);
            List<SimEvent> events = Watch(sim, 30f, s => s.BossAction == BossAction.Dazed, s => new Vector2(MathF.Cos(s.Time), MathF.Sin(s.Time)));
            Assert.That(events.Count(e => e.Type == SimEventType.BossCharged), Is.EqualTo(sim.Config.GallopRides));
            Assert.That(events.Count(e => e.Type == SimEventType.Eruption), Is.GreaterThan(3));
            Assert.That(sim.BossAction, Is.EqualTo(BossAction.Dazed));
            Watch(sim, 3f);
            Assert.That((sim.BossAction, sim.BossGallops), Is.EqualTo((BossAction.Chase, false)));
        }

        [Test]
        public void WhoeverKeepsToTheGapIsNotHitByTheShriek()
        {
            int Hits(Func<CombatSim, Vector2, Vector2> place)
            {
                CombatSim sim = Repeats(BossType.NightShrieker, BossMove.Shriek);
                Watch(sim, 20f, s => s.BossAction == BossAction.Shriek);
                Vector2 boss = Boss(sim).Position;
                int hits = 0;
                for (int i = 0; i < 60 * 6; i++)
                {
                    // The heroes, who stand close together here, are carried to the place.
                    if (sim.BossAction == BossAction.Shriek)
                        foreach (Hero hero in sim.Heroes) hero.Position = place(sim, boss);
                    sim.Step(Vector2.Zero);
                    hits += sim.Events.Count(e => e.Type == SimEventType.HeroHurt);
                }

                Assert.That(sim.BossAction, Is.EqualTo(BossAction.Chase));
                return hits;
            }

            // The second and third gap are a short walk from the one before.
            Assert.That(Hits((s, boss) => boss - s.BossAim * 4f), Is.GreaterThan(4));
            SimConfig numbers = new SimConfig();
            Assert.That(numbers.ShriekTurnDegrees * MathF.PI / 180f * 5f, Is.LessThan(numbers.PartySpeed * numbers.ShriekWaveSeconds));
            Assert.That(numbers.ShriekTurnDegrees, Is.LessThanOrEqualTo(numbers.ShriekGapDegrees * 0.5f), "one step has to be enough to be in both");
        }

        [Test]
        public void FireBreathLeavesTheDrakesBackSafe()
        {
            CombatSim sim = Repeats(BossType.EmberDrake, BossMove.Breath);
            Watch(sim, 20f, s => s.Hazards.Length > 0);
            Hazard[] fire = sim.Hazards.ToArray();
            Assert.That(fire.Length, Is.GreaterThan(20));
            Vector2 boss = Boss(sim).Position, way = Vector2.Normalize(sim.PartyPosition - boss);
            Assert.That(fire.All(h => Vector2.Dot(h.Position - boss, way) > -1.2f));
            // It takes its time from one side to the other.
            Assert.That(fire.Max(h => h.Warning) - fire.Min(h => h.Warning), Is.GreaterThan(1f));
            Watch(sim, 5f, s => s.BossAction == BossAction.Dazed);
            Assert.That(sim.BossAction, Is.EqualTo(BossAction.Dazed));
        }

        [Test]
        public void TheBloomPullsThePartyInUnlessItWalksAway()
        {
            float Bitten(bool walks)
            {
                CombatSim sim = Repeats(BossType.HungryBloom, BossMove.Gulp);
                Watch(sim, 20f, s => s.BossAction == BossAction.Gulp);
                float from = Vector2.Distance(sim.PartyPosition, Boss(sim).Position);
                List<SimEvent> events = Watch(sim, sim.Config.GulpSeconds + 0.1f, null, s => walks ? Vector2.Normalize(s.PartyPosition - Boss(s).Position) : Vector2.Zero);
                float to = Vector2.Distance(sim.PartyPosition, Boss(sim).Position);
                Assert.That(to, walks ? Is.GreaterThan(from) : Is.LessThan(from));
                Assert.That(events.Count(e => e.Type == SimEventType.BossGulped), Is.EqualTo(1));
                return events.Count(e => e.Type == SimEventType.HeroHurt);
            }

            Assert.That(Bitten(false), Is.GreaterThan(1));
            Assert.That(Bitten(true), Is.Zero);
        }

        [Test]
        public void JudgementAlwaysLeavesTheNextSquareSafe()
        {
            CombatSim sim = Repeats(BossType.FallenSeraph, BossMove.Judgement);
            var waves = new List<Hazard[]>();
            Watch(sim, 20f, s =>
            {
                if (s.Hazards.Length > 0 && s.Hazards[0].Warning > s.Config.JudgementSeconds - 0.02f) waves.Add(s.Hazards.ToArray());
                return s.BossAction == BossAction.Chase && waves.Count > 0;
            });
            Assert.That(waves.Count, Is.EqualTo(sim.Config.JudgementWaves));
            Assert.That(waves[0].Any(h => Vector2.Distance(h.Position, sim.PartyPosition) < 1.5f), "it falls on the party or right beside it");
            for (int i = 0; i < waves.Count; i++)
            {
                Assert.That(waves[i].All(h => h.Kind == DamageKind.Holy));
                if (i == 0) continue;
                // What was hit in the last wave is free in this one.
                foreach (Hazard now in waves[i])
                    Assert.That(waves[i - 1].Min(h => Vector2.Distance(h.Position, now.Position)), Is.GreaterThan(now.Radius * 1.9f));
            }
        }

        [Test]
        public void EggsAndLanternsGoWithTheirBoss([Values(BossType.Broodmother, BossType.PaleLich)] BossType kind)
        {
            CombatSim sim = LastMove(kind, kind == BossType.Broodmother ? BossMove.Eggs : BossMove.Lanterns, c =>
            {
                c.Boss.Health = 60f;
                c.Egg.Health = c.SoulLantern.Health = 1e6f;
                c.Ranger = new SimConfig().Ranger;
                c.Ranger.Damage = 0.5f;
            });
            Watch(sim, 60f, s => Count(s, EnemyType.Egg) + Count(s, EnemyType.SoulLantern) > 0);
            sim.Config.Ranger.Damage = 1000f;
            foreach (Hero hero in sim.Heroes) hero.Stats.Damage = 1000f;
            Watch(sim, 60f, s => s.IsEscaping, ToBoss);
            Assert.That(sim.IsEscaping);
            Watch(sim, 0.1f);
            Assert.That(Count(sim, EnemyType.Egg) + Count(sim, EnemyType.SoulLantern), Is.Zero);
        }

        [Test]
        public void BossesInDeepDungeonsKnowOneMoreMove()
        {
            SimConfig At(int depth)
            {
                var config = new SimConfig();
                Depths.ApplyTo(config, Dungeon.All[(depth - 1) % Dungeon.All.Count], depth);
                return config;
            }

            Assert.That(At(10).BossKnowsDeepMove, Is.False);
            Assert.That(At(11).BossKnowsDeepMove);
            foreach (DungeonBoss boss in DungeonBoss.All)
            {
                SimConfig config = Duel(boss.Type);
                Assert.That(config.BossMoves.Concat(config.BossLastMoves), Does.Not.Contain(config.BossDeepMove), boss.Name);
            }

            var sim = new CombatSim(Duel(BossType.BoneKing, c => c.BossKnowsDeepMove = true), 5);
            var seen = new HashSet<BossAction>();
            Watch(sim, 40f, s => !seen.Add(s.BossAction) && false);
            Assert.That(seen, Does.Contain(BossAction.Spiral));
        }

        [Test, Explicit("Counts what happens in boss fights. Used to tune them.")]
        public void BossReport()
        {
            foreach (Dungeon dungeon in Dungeon.All)
            for (int boss = 0; boss < dungeon.Bosses.Count; boss++)
            {
                int index = boss;
                var runs = Enumerable.Range(1, 40).AsParallel().Select(seed =>
                {
                    var config = new SimConfig { BossIndex = index };
                    dungeon.ApplyTo(config);
                    var random = new Random(seed);
                    var sim = new CombatSim(config, seed);
                    var counts = new Dictionary<string, float>();
                    void Add(string name, float value) => counts[name] = counts.GetValueOrDefault(name) + value;
                    Vector2 move = Vector2.Zero;
                    while (!sim.IsOver && sim.Time < 400f)
                    {
                        if (sim.IsChoosing) sim.Choose(random.Next(sim.Offer != null ? sim.Offer.Blessings.Count : sim.Choices.Count));
                        Bots.DecideAtGate(sim);
                        if ((int)(sim.Time * 60f) % 12 == 0) move = Bots.Kite(sim);
                        if (random.Next(600) == 0) sim.RequestCast(random.Next(CombatSim.PartySize));
                        float before = sim.Heroes.Sum(h => h.Health);
                        sim.Step(move);
                        if (sim.BossHealth <= 0f) continue;
                        string half = sim.BossHasChanged ? "2nd" : "1st";
                        Add(half + " s", CombatSim.StepSeconds);
                        Add(half + " hurt", MathF.Max(0f, before - sim.Heroes.Sum(h => h.Health)));
                        if (sim.LanternCount > 0) Add("shielded s", CombatSim.StepSeconds);
                        foreach (SimEvent e in sim.Events)
                            if (e.Type is SimEventType.BossDazed or SimEventType.EggLaid or SimEventType.EggHatched or SimEventType.BossSurfaced or SimEventType.LanternRaised) Add(e.Type.ToString(), 1f);
                    }

                    return counts;
                }).ToArray();
                TestContext.WriteLine(dungeon.Bosses[index].Name + ": " + string.Join(", ", runs.SelectMany(r => r.Keys).Distinct().OrderBy(k => k)
                    .Select(k => $"{k} {runs.Average(r => r.GetValueOrDefault(k)):0.0}")));
            }
        }
    }
}

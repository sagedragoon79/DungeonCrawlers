using System;
using System.Linq;
using System.Numerics;
using DungeonCrawlers.Sim;
using NUnit.Framework;

namespace DungeonCrawlers.Tests
{
    /// <summary>Runes and trinkets, in town and in a run.</summary>
    public class EquipmentTests
    {
        private static readonly HeroClass[] Party = { HeroClass.Paladin, HeroClass.Ranger, HeroClass.Wizard, HeroClass.Cleric };

        private static readonly SimConfig Numbers = new SimConfig();

        private static Trinket Get(TrinketKind kind) => Trinket.All[(int)kind];
        private static Rune Get(RuneKind kind) => Rune.All[(int)kind];

        private static HeroSetup[] Setups(SimConfig config, params HeroClass[] party) =>
            party.Select(c => new HeroSetup(c, config.StatsFor(c).Clone())).ToArray();

        /// <summary>A hall where nothing happens by itself.</summary>
        private static SimConfig Quiet() => new SimConfig
        {
            EnemyDamageScale = 0f, Spawns = new[] { new SpawnRule(EnemyType.Brute, 1, 1f) }, FirstWaveSpawnsPerSecond = 0f, SpawnsPerSecondPerWave = 0f,
            Chests = Array.Empty<ChestStats>(), Shrines = Array.Empty<ShrineStats>()
        };

        private static Profile Rich() => new Profile(new SaveData { Gold = 1000000 });

        [Test]
        public void ListsAreInTheOrderOfTheirKinds()
        {
            Assert.That(Trinket.All.Select(t => t.Kind), Is.EqualTo(Enum.GetValues(typeof(TrinketKind))));
            Assert.That(Rune.All.Select(r => r.Kind), Is.EqualTo(Enum.GetValues(typeof(RuneKind))));
            Assert.That(Trinket.All.Select(t => t.Id).Concat(Rune.All.Select(r => r.Id)), Is.Unique);
            Assert.That(Dungeon.All.Select(Rune.OfBoss), Is.Unique.And.No.Member(Rune.OfGravewarden));
        }

        [Test]
        public void DescriptionsAreReadable()
        {
            Assert.That(Get(TrinketKind.VanguardBanner).Describe(0), Is.EqualTo("In front: 10% less damage taken"));
            Assert.That(Get(TrinketKind.RearguardCloak).Describe(1), Is.EqualTo("Last in a Snake: 15% more critical hits, next 20%"));
            Assert.That(Get(TrinketKind.FieldSatchel).Describe(5), Is.EqualTo("In the middle: regains 1.2% health a second"));
            Assert.That(Get(RuneKind.Bone).Describe(0), Is.EqualTo("Every 6s an attack bursts into bone shards"));
            Assert.That(Get(RuneKind.Bone).Describe(1), Is.EqualTo("Every 6s an attack bursts into bone shards, next 4.5s"));
        }

        [TestCase(Formation.Diamond, new[] { PartyPlace.Front, PartyPlace.Middle, PartyPlace.Middle, PartyPlace.Back })]
        [TestCase(Formation.Square, new[] { PartyPlace.Front, PartyPlace.Back, PartyPlace.Back, PartyPlace.Front })]
        [TestCase(Formation.Snake, new[] { PartyPlace.Front, PartyPlace.Middle, PartyPlace.Middle, PartyPlace.Back })]
        public void EveryFormationHasItsPlaces(Formation formation, PartyPlace[] places)
        {
            var sim = new CombatSim(Quiet(), 1, Party) { Formation = formation };
            Assert.That(Enumerable.Range(0, 4).Select(sim.PlaceOf), Is.EqualTo(places));
        }

        [Test]
        public void ASnakeClosesUpWhenSomeoneFalls()
        {
            var sim = new CombatSim(Quiet(), 1, Party) { Formation = Formation.Snake };
            sim.Heroes[0].IsDown = sim.Heroes[3].IsDown = true;
            Assert.That(sim.PlaceOf(1), Is.EqualTo(PartyPlace.Front));
            Assert.That(sim.PlaceOf(2), Is.EqualTo(PartyPlace.Back));
        }

        [Test]
        public void TheCloakOnlyWorksForTheLastInASnake()
        {
            SimConfig config = Quiet();
            HeroSetup[] party = Setups(config, Party);
            foreach (HeroSetup hero in party)
            {
                hero.Trinket = Get(TrinketKind.RearguardCloak);
                hero.TrinketRank = 1;
            }

            var sim = new CombatSim(config, 1, party);
            Assert.That(Enumerable.Range(0, 4).Any(sim.TrinketWorks), Is.False);
            sim.Formation = Formation.Snake;
            Assert.That(Enumerable.Range(0, 4).Select(sim.TrinketWorks), Is.EqualTo(new[] { false, false, false, true }));
            Assert.That(Get(TrinketKind.RearguardCloak).WorksIn(config, Formation.Snake, 3));
            Assert.That(Get(TrinketKind.RearguardCloak).WorksIn(config, Formation.Diamond, 3), Is.False);
        }

        /// <summary>Health regained in a second by a Wizard on the side of a Diamond, and at the back of a Square.</summary>
        [Test]
        public void ASatchelHealsOnlyInTheMiddle()
        {
            float Regained(Formation formation)
            {
                SimConfig config = Quiet();
                HeroSetup[] party = Setups(config, HeroClass.Ranger, HeroClass.Ranger, HeroClass.Wizard, HeroClass.Rogue);
                party[2].Trinket = Get(TrinketKind.FieldSatchel);
                party[2].TrinketRank = 5;
                var sim = new CombatSim(config, 1, party) { Formation = formation };
                sim.Heroes[2].Health = 10f;
                for (int i = 0; i < 60; i++) sim.Step(Vector2.Zero);
                return sim.Heroes[2].Health - 10f;
            }

            Assert.That(Regained(Formation.Diamond), Is.EqualTo(Numbers.Wizard.MaxHealth * 0.012f).Within(0.01f));
            Assert.That(Regained(Formation.Square), Is.Zero);
        }

        [Test]
        public void ALanternBringsAbilitiesBackSooner()
        {
            SimConfig config = Quiet();
            HeroSetup[] party = Setups(config, Party);
            party[3].Trinket = Get(TrinketKind.SageLantern);
            party[3].TrinketRank = 1;
            var sim = new CombatSim(config, 1, party);
            sim.Heroes[2].SignatureWait = sim.Heroes[3].SignatureWait = 10f;
            for (int i = 0; i < 60; i++) sim.Step(Vector2.Zero);
            Assert.That(10f - sim.Heroes[3].SignatureWait, Is.EqualTo((10f - sim.Heroes[2].SignatureWait) * 1.15f).Within(0.01f));
        }

        [Test]
        public void ABannerBlocksDamageForTheFrontHero()
        {
            float Blocked(Formation formation, int slot)
            {
                var config = new SimConfig();
                HeroSetup[] party = Setups(config, HeroClass.Ranger, HeroClass.Ranger, HeroClass.Wizard, HeroClass.Rogue);
                if (slot >= 0)
                {
                    party[slot].Trinket = Get(TrinketKind.VanguardBanner);
                    party[slot].TrinketRank = 5;
                }

                CombatSim sim = new CombatSim(config, 3, party) { Formation = formation };
                for (int i = 0; i < 4800 && !sim.IsOver; i++)
                {
                    if (sim.IsChoosing) sim.Choose(0);
                    sim.Step(Vector2.Zero);
                }

                return sim.Heroes.Sum(h => h.DamageBlocked);
            }

            Assert.That(Blocked(Formation.Diamond, -1), Is.Zero);
            Assert.That(Blocked(Formation.Diamond, 0), Is.Positive);
            Assert.That(Blocked(Formation.Diamond, 2), Is.Zero);
        }

        /// <summary>
        /// Health the last hero of a Diamond loses to eruptions right under the party. The first hero always gets out in time.
        /// </summary>
        private static float LostToEruptions(bool wears, Vector2 move)
        {
            SimConfig config = Quiet();
            config.EnemyDamageScale = 1f;
            config.EruptionSeconds = 3f;
            config.EruptionSpread = 0f;
            config.EruptionRadius = 1.5f;
            config.EruptionWarningSeconds = 0.5f;
            config.IsOneRoom = true;
            HeroSetup[] party = Setups(config, HeroClass.Ranger, HeroClass.Ranger, HeroClass.Wizard, HeroClass.Rogue);
            if (wears) (party[3].Trinket, party[3].TrinketRank) = (Get(TrinketKind.FirewalkerAnklet), 1);
            var sim = new CombatSim(config, 1, party);
            float lost = 0f;
            for (int i = 0; i < 390; i++)
            {
                float before = sim.Heroes[3].Health;
                // Back and forth, so the walls don't matter.
                sim.Step(i / 60 % 2 == 0 ? move : -move);
                lost += MathF.Max(0f, before - sim.Heroes[3].Health);
            }

            Assert.That(sim.Heroes[0].Health, move == Vector2.Zero ? Is.LessThan(sim.Heroes[0].Stats.MaxHealth) : Is.EqualTo(sim.Heroes[0].Stats.MaxHealth));
            return lost;
        }

        [Test]
        public void AnAnkletGetsTheLastHeroOffDangerousGround()
        {
            Assert.That(LostToEruptions(false, Vector2.UnitX), Is.Positive);
            Assert.That(LostToEruptions(true, Vector2.UnitX), Is.Zero);
        }

        [Test]
        public void AnAnkletSoftensDangerousGroundForAHeroWhoStays()
        {
            float plain = LostToEruptions(false, Vector2.Zero), softened = LostToEruptions(true, Vector2.Zero);
            Assert.That(softened, Is.EqualTo(plain * 0.75f).Within(0.01f));
        }

        [Test]
        public void TheLastHeroStandsOppositeTheFirst()
        {
            var sim = new CombatSim(Quiet(), 1, Party) { Formation = Formation.Diamond };
            for (int i = 0; i < 60; i++) sim.Step(Vector2.Zero);
            Vector2 middle = (sim.Heroes[0].Position + sim.Heroes[3].Position) / 2f;
            Assert.That(Vector2.Distance(middle, sim.PartyPosition), Is.LessThan(0.01f));
            foreach (Trinket trinket in Trinket.All.Where(t => t.Place == PartyPlace.Back && t.Only == null))
                Assert.That(trinket.WorksIn(Numbers, Formation.Diamond, 3), trinket.Name);
        }

        /// <summary>Plays until a rune of one hero goes off, and returns the run just after.</summary>
        private static CombatSim PlayUntilReleased(RuneKind kind, out int steps, Action<CombatSim> prepare = null)
        {
            var config = new SimConfig { EnemyDamageScale = 0.01f };
            HeroSetup[] party = Setups(config, HeroClass.Ranger, HeroClass.Rogue, HeroClass.Bard, HeroClass.Druid);
            party[0].Runes.Add((Get(kind), 1));
            var sim = new CombatSim(config, 1, party);
            prepare?.Invoke(sim);
            for (steps = 1; steps < 3600; steps++)
            {
                if (sim.IsChoosing) sim.Choose(0);
                sim.Step(Vector2.Zero);
                if (sim.Events.Any(e => e.Type == SimEventType.RuneReleased && e.Subject == (int)kind)) return sim;
            }

            Assert.Fail($"{kind} never went off");
            return null;
        }

        [Test]
        public void EveryRuneGoesOffAndThenRecharges([Values] RuneKind kind)
        {
            CombatSim sim = PlayUntilReleased(kind, out _, s => s.Heroes[3].Health = 20f);
            Assert.That(sim.Heroes[0].Runes[0].Wait, Is.EqualTo(Get(kind).SecondsAt(1)));
        }

        [Test]
        public void WebsHoldAndEmbersBurn()
        {
            Assert.That(PlayUntilReleased(RuneKind.Webs, out _).Enemies.ToArray().Any(e => e.HoldTime > 1f));
            Assert.That(PlayUntilReleased(RuneKind.Embers, out _).Enemies.ToArray().Any(e => e.BurnTime > 1f));
        }

        [Test]
        public void AnEchoBringsTheNextAttackForward() =>
            Assert.That(PlayUntilReleased(RuneKind.Echoes, out _).Heroes[0].Cooldown, Is.LessThan(0.2f));

        [Test]
        public void LeechesWaitUntilSomeoneIsHurt()
        {
            CombatSim sim = PlayUntilReleased(RuneKind.Leeches, out _, s => s.Heroes[3].Health = 20f);
            Assert.That(sim.Heroes[3].Health, Is.GreaterThan(20f));
            Assert.That(sim.Heroes[0].HealthRestored, Is.Positive);
        }

        [Test]
        public void BossesLeaveTheirOwnRuneAndDeeperOnesLeaveMore([Values(1, 2, 7, 20)] int depth)
        {
            var config = new SimConfig();
            Depths.ApplyTo(config, Dungeon.All[(depth - 1) % Dungeon.All.Count], depth);
            config.BossSeconds = 0f;
            config.Boss.Health = 0.001f;
            config.EnemyDamageScale = 0f;
            var sim = new CombatSim(config, 1, Party);
            while (sim.BossesBeaten == 0)
            {
                Assert.That(sim.Time, Is.LessThan(60f));
                if (sim.IsChoosing) sim.Choose(0);
                sim.Step(Vector2.Zero);
            }

            Assert.That(sim.RuneStones[0], Is.EqualTo(Rune.OfBoss(Dungeon.All[(depth - 1) % Dungeon.All.Count])));
            Assert.That(sim.RuneStones.Count, Is.EqualTo(1 + (depth - 1) / 5));
            Assert.That(sim.RuneStones, Has.No.Member(Rune.OfGravewarden));
        }

        [Test]
        public void StonesAreKeptOnceHoweverOftenTheRunIsSaved()
        {
            var profile = new Profile();
            var config = new SimConfig { BossSeconds = 0f, EnemyDamageScale = 0f };
            config.Boss.Health = 0.001f;
            CombatSim run = profile.StartRun(config, 1);
            while (run.BossesBeaten == 0)
            {
                if (run.IsChoosing) run.Choose(0);
                run.Step(Vector2.Zero);
            }

            profile.Keep(run);
            profile.Keep(run);
            Assert.That(profile.RuneStones(Get(RuneKind.Bone)), Is.EqualTo(1));
        }

        [Test]
        public void CarvingTakesStonesAndGoldAndSetsTheRune()
        {
            Profile profile = Rich();
            HeroProgress hero = profile.Party[0];
            Wardrobe.Dress(profile, hero, Rarity.Magic, 1);
            Rune bone = Get(RuneKind.Bone);
            Assert.That(profile.Carve(hero, bone), Is.False, "without a stone");
            profile.Data.RuneStones.Add(new Rank { Id = bone.Id, Value = 4 });
            Assert.That(profile.Carve(hero, bone));
            Assert.That(profile.SetRunes(hero), Is.EqualTo(new[] { bone }));
            Assert.That(profile.Carve(hero, bone));
            Assert.That(profile.Carve(hero, bone), Is.False, "the third rank takes three stones");
            Assert.That(profile.RuneStones(bone), Is.EqualTo(1));
            Assert.That(profile.Gold, Is.EqualTo(1000000 - 400 - 1600));

            HeroSetup setup = profile.Prepare(hero, new SimConfig());
            Assert.That(setup.Runes, Is.EqualTo(new[] { (bone, 2) }));
            Assert.That(profile.Prepare(profile.Party[1], new SimConfig()).Runes, Is.Empty, "runes belong to one hero");
        }

        [Test]
        public void ABetterWeaponHoldsMoreRunes()
        {
            Profile profile = Rich();
            HeroProgress hero = profile.Party[0];
            Assert.That(profile.Wear(hero, Weapon(Rarity.Common)));
            Assert.That(profile.Sockets(hero), Is.Zero);
            Assert.That(profile.SwitchRune(hero, Rune.All[0]), Is.False);
            Assert.That(profile.Wear(hero, Weapon(Rarity.Magic)));
            foreach (Rune rune in Rune.All)
            {
                profile.Data.RuneStones.Add(new Rank { Id = rune.Id, Value = 1 });
                Assert.That(profile.Carve(hero, rune));
            }

            Assert.That(profile.SetRunes(hero), Is.EqualTo(new[] { Rune.All[0] }));
            Assert.That(profile.SwitchRune(hero, Rune.All[1]), "replaces the only one");
            Assert.That(profile.SetRunes(hero), Is.EqualTo(new[] { Rune.All[1] }));
            Assert.That(profile.Wear(hero, Weapon(Rarity.Legendary)));
            Assert.That(profile.Sockets(hero), Is.EqualTo(3));
            profile.SwitchRune(hero, Rune.All[2]);
            profile.SwitchRune(hero, Rune.All[3]);
            profile.SwitchRune(hero, Rune.All[2]);
            Assert.That(profile.SetRunes(hero), Is.EqualTo(new[] { Rune.All[1], Rune.All[3] }));

            Item Weapon(Rarity rarity)
            {
                Item weapon = Wardrobe.Make(hero.Type, ItemSlot.Weapon, rarity, 5);
                profile.Data.Bag.Add(weapon);
                return weapon;
            }
        }

        [Test]
        public void AHeroWearsOneTrinketOfTheirOwn()
        {
            Profile profile = Rich();
            HeroProgress hero = profile.Party[0];
            Trinket banner = Get(TrinketKind.VanguardBanner), spurs = Get(TrinketKind.FlankerSpurs);
            Assert.That(profile.SwitchTrinket(hero, banner), Is.False, "not bought yet");
            Assert.That(profile.BuyTrinket(hero, banner));
            Assert.That(profile.BuyTrinket(hero, spurs));
            Assert.That(profile.WornTrinket(hero), Is.EqualTo(banner));
            Assert.That(profile.SwitchTrinket(hero, spurs));
            Assert.That(profile.Prepare(hero, new SimConfig()).Trinket, Is.EqualTo(spurs));
            Assert.That(profile.SwitchTrinket(hero, spurs));
            Assert.That(profile.WornTrinket(hero), Is.Null);
            Assert.That(profile.WornTrinket(profile.Party[1]), Is.Null);

            while (profile.BuyTrinket(hero, banner)) { }
            Assert.That(profile.TrinketRank(hero, banner), Is.EqualTo(Trinket.MaxRank));
        }

        [Test]
        public void ASaveFromBeforeRunesStillWorks()
        {
            // What the previous build wrote: the same version, without any of the new fields.
            const string json = "{\"Version\":2,\"Gold\":900,\"DeepestDepth\":17,\"ChosenDepth\":17,\"Party\":[\"Ranger 1\"],\"Heroes\":[" +
                                "{\"Class\":\"Ranger\",\"Number\":1,\"Race\":\"elf\",\"Level\":30,\"Gear\":[{\"Id\":\"weapon\",\"Value\":10}]}]}";
            var data = System.Text.Json.JsonSerializer.Deserialize<SaveData>(json, new System.Text.Json.JsonSerializerOptions { IncludeFields = true });
            var profile = new Profile(data);
            HeroProgress ranger = profile.Party[0];
            Assert.That(ranger.Level, Is.EqualTo(30));
            Assert.That(profile.Gold, Is.EqualTo(900));
            Assert.That(profile.HeroCount, Is.EqualTo(4), "nobody is given away");
            Assert.That(profile.Sockets(ranger), Is.Zero, "plain weapons hold none");
            Assert.That(profile.SetRunes(ranger), Is.Empty);
            Assert.That(profile.BuyTrinket(ranger, Get(TrinketKind.SageLantern)));
            Assert.DoesNotThrow(() => profile.StartRun(new SimConfig(), 1).Step(Vector2.Zero));
        }

        [Test, Explicit("Prints how much runes and trinkets change a run, to keep them equally useful.")]
        public void EquipmentReport([Range(0, 16)] int number)
        {
            const int runs = 100;
            string name = "None";
            var trinkets = new Trinket[4];
            var runes = Array.Empty<(Rune, int)>();
            int rank = 1;
            if (number >= 1 && number <= 6 || number == 16)
            {
                // At its highest rank for everyone who can use it.
                Trinket trinket = Trinket.All[number == 16 ? 6 : number - 1];
                rank = Trinket.MaxRank;
                name = trinket.Name;
                Formation best = trinket.Only ?? Formation.Diamond;
                for (int i = 0; i < 4; i++)
                    if (trinket.WorksIn(Numbers, best, i)) trinkets[i] = trinket;
            }
            else if (number >= 7 && number <= 12)
            {
                runes = new[] { (Rune.All[number - 7], 1) };
                name = Rune.All[number - 7].Name;
            }
            else if (number == 13 || number == 14)
            {
                bool full = number == 14;
                rank = full ? Trinket.MaxRank : 1;
                name = full ? "Everything" : "First trinkets and one rune each";
                trinkets = new[] { TrinketKind.VanguardBanner, TrinketKind.FlankerSpurs, TrinketKind.FieldSatchel, TrinketKind.SageLantern }.Select(Get).ToArray();
                runes = full ? new[] { (Get(RuneKind.Bone), 3), (Get(RuneKind.Embers), 3), (Get(RuneKind.Leeches), 3) } : new[] { (Get(RuneKind.Bone), 1) };
            }

            // The Snake is a harder way to play, so the cloak has to be compared with a Snake without one.
            if (number == 15) name = "None, in a Snake";
            Formation formation = number == 6 || number == 15 ? Formation.Snake : Formation.Diamond;
            CombatSim Start(float scale, int seed)
            {
                var config = new SimConfig { EnemyHealthScale = scale, EnemyDamageScale = scale };
                HeroSetup[] party = Setups(config, Party);
                for (int i = 0; i < 4; i++)
                {
                    party[i].Trinket = trinkets[i];
                    party[i].TrinketRank = rank;
                    party[i].Runes.AddRange(runes);
                }

                return new CombatSim(config, seed, party) { Formation = formation };
            }

            int casual = Enumerable.Range(1, runs).AsParallel().Count(seed => Bots.PlayCasually(Start(1.3f, seed), seed).Outcome == RunOutcome.Won);
            int hard = Enumerable.Range(1, runs).AsParallel().Count(seed =>
            {
                CombatSim sim = Start(1.8f, seed);
                sim.AutoCast = true;
                while (!sim.IsOver && sim.Time < 600f)
                {
                    Bots.DecideAtGate(sim);
                    if (sim.IsChoosing) sim.Choose(0);
                    sim.Step(Bots.Kite(sim));
                }

                return sim.Outcome == RunOutcome.Won;
            });
            TestContext.WriteLine($"REPORT {name}: casual x1.3 {casual}%, sharp x1.8 {hard}%");
        }
    }
}

using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using DungeonCrawlers.Sim;
using NUnit.Framework;

namespace DungeonCrawlers.Tests
{
    public class SetTests
    {
        private static readonly HeroClass[] AllClasses = (HeroClass[])Enum.GetValues(typeof(HeroClass));
        private static readonly IReadOnlyList<ItemSlot> AllSlots = ItemSet.Suit;

        private static Item Piece(HeroClass heroClass, ItemSlot slot, int level = 10) =>
            ItemRoller.Make(new SimRandom(3), level, heroClass, slot, Rarity.Set);

        private static Item InBag(Profile profile, Item item)
        {
            profile.Data.Bag.Add(item);
            return item;
        }

        private static void Dress(Profile profile, HeroProgress hero, int pieces = 3)
        {
            foreach (ItemSlot slot in AllSlots.Take(pieces)) Assert.That(profile.Wear(hero, InBag(profile, Piece(hero.Type, slot))));
        }

        [Test]
        public void EveryClassHasASetItCanWear()
        {
            Assert.That(ItemSet.All.Where(s => s.Group == SetGroup.Class).Select(s => s.Class), Is.EqualTo(AllClasses));
            Assert.That(ItemSet.All.Select(s => s.Id), Is.Unique);
            Assert.That(ItemSet.All.SelectMany(s => s.Places.Select(s.PieceName)), Is.Unique);
            foreach (HeroClass heroClass in AllClasses)
            foreach (ItemSlot slot in AllSlots)
            {
                Item piece = Piece(heroClass, slot);
                Assert.That(piece.Slot, Is.EqualTo(slot));
                Assert.That(piece.Quality, Is.EqualTo(Rarity.Set));
                Assert.That(piece.ItemSet, Is.SameAs(ItemSet.For(heroClass)));
                Assert.That(AllClasses.Where(piece.IsFor), Is.EqualTo(new[] { heroClass }), "nobody else can use it");
                Assert.That(piece.Affixes.Count, Is.EqualTo(2));
                Assert.That(piece.KnownAffixes.All(a => a.Affix.IsFor(heroClass)));
            }
        }

        [Test]
        public void TwoPiecesHelpAndThreeChangeTheHero()
        {
            var profile = new Profile();
            HeroProgress paladin = profile.Party.First(h => h.Type == HeroClass.Paladin);
            Item[] pieces = AllSlots.Select(s => Piece(paladin.Type, s)).ToArray();
            foreach (Item piece in pieces)
            {
                // Only the bonus of the set is left to see.
                piece.Affixes.Clear();
                piece.Main = piece.Implicit = piece.Armor = 0;
                InBag(profile, piece);
            }

            float bare = profile.Prepare(paladin, new SimConfig()).Stats.MaxHealth;
            profile.Wear(paladin, pieces[0]);
            Assert.That(profile.Prepare(paladin, new SimConfig()).Stats.MaxHealth, Is.EqualTo(bare).Within(0.01f));
            profile.Wear(paladin, pieces[1]);
            HeroSetup two = profile.Prepare(paladin, new SimConfig());
            Assert.That(two.Stats.MaxHealth, Is.EqualTo(bare * 1.12f).Within(0.01f));
            Assert.That(two.Set, Is.Null);
            profile.Wear(paladin, pieces[2]);
            Assert.That(profile.Prepare(paladin, new SimConfig()).Set, Is.SameAs(ItemSet.For(HeroClass.Paladin)));
            Assert.That(profile.StartRun(new SimConfig(), 1).Heroes[Array.IndexOf(profile.Party, paladin)].Set, Is.Not.Null);
        }

        [Test]
        public void TheBestOutfitCountsWhatASetDoesTogether()
        {
            var profile = new Profile();
            HeroProgress wizard = profile.Party.First(h => h.Type == HeroClass.Wizard);
            Item[] legends = AllSlots.Select(s => InBag(profile, ItemRoller.Make(new SimRandom(4), 10, wizard.Type, s, Rarity.Legendary))).ToArray();
            foreach (Item legend in legends) Assert.That(profile.Wear(wizard, legend));

            Item[] pieces = AllSlots.Select(s => Piece(wizard.Type, s)).ToArray();
            InBag(profile, pieces[1]);
            Assert.That(profile.HasUpgrade(wizard), Is.False, "one piece alone is worse than a legendary item");
            InBag(profile, pieces[0]);
            InBag(profile, pieces[2]);
            Assert.That(profile.HasUpgrade(wizard));
            Assert.That(profile.WearBest(), Is.EqualTo(3));
            Assert.That(Profile.WornItems(wizard), Is.EquivalentTo(pieces));
            Assert.That(profile.WearBest(), Is.Zero);
            Assert.That(legends.All(i => profile.OwnerOf(i) == wizard));
        }

        [Test]
        public void SparePiecesTurnIntoMissingOnes()
        {
            var profile = new Profile(new SaveData { DeepestDepth = 14, HasTwelveSlots = true });
            HeroProgress cleric = profile.Party.First(h => h.Type == HeroClass.Cleric);
            Item worn = InBag(profile, Piece(cleric.Type, ItemSlot.Helm));
            Assert.That(profile.Wear(cleric, worn));
            for (int i = 0; i < Profile.ShardsForPiece; i++) InBag(profile, Piece(cleric.Type, ItemSlot.Helm));
            Assert.That(profile.Leftovers, Is.Empty, "set pieces are never cleared out");
            Assert.That(profile.MakePiece(cleric, ItemSet.For(cleric.Type), ItemSlot.Legs), Is.Null);
            foreach (Item spare in profile.Bag.ToArray()) Assert.That(profile.Disenchant(spare));
            Assert.That(profile.RelicShards, Is.EqualTo(Profile.ShardsForPiece));
            Assert.That(profile.MakePiece(cleric, ItemSet.For(cleric.Type), ItemSlot.Helm), Is.Null, "that one is not missing");

            Item made = profile.MakePiece(cleric, ItemSet.For(cleric.Type), ItemSlot.Legs);
            Assert.That(made.ItemSet, Is.SameAs(ItemSet.For(HeroClass.Cleric)));
            Assert.That(made.Level, Is.EqualTo(14));
            Assert.That(profile.RelicShards, Is.Zero);
            Assert.That(profile.PieceFor(cleric, ItemSet.For(cleric.Type), ItemSlot.Legs), Is.SameAs(made));
            Assert.That(new Profile(profile.Data).PieceFor(cleric, ItemSet.For(cleric.Type), ItemSlot.Helm), Is.SameAs(worn));
        }

        [Test]
        public void BossesDropPiecesForThePartyFromDepthTen()
        {
            var config = new SimConfig();
            Assert.That(config.SetPieceChanceAt(9), Is.Zero);
            Assert.That(config.SetPieceChanceAt(10), Is.InRange(0.3f, 0.6f));
            Assert.That(config.SetPieceChanceAt(20), Is.GreaterThan(config.SetPieceChanceAt(12)));
            Assert.That(config.SetPieceChanceAt(99), Is.LessThan(1f));

            // At depth 1 the bots always win, so there the first level for pieces moves instead of the party.
            int Pieces(int firstLevel) => Enumerable.Range(1, 4).AsParallel().Sum(seed =>
            {
                var rules = new SimConfig { SetPieceLevel = firstLevel, SetPieceChance = 1f, MostSetPieceChance = 1f };
                CombatSim run = Bots.PlayCasually(new Profile().StartRun(rules, seed), seed);
                Item[] pieces = run.FoundItems.Where(i => i.ItemSet != null).ToArray();
                Assert.That(pieces.All(i => run.Heroes.Any(h => i.IsFor(h.Class))));
                if (firstLevel == 1) Assert.That(pieces.Length, Is.EqualTo(run.BossesBeaten + run.WardensBeaten));
                return pieces.Length;
            });
            Assert.That(ItemRoller.RollRarity(new SimRandom(1), Rarity.Common, 1000f), Is.EqualTo(Rarity.Legendary), "luck never makes a set piece");
            Assert.That(Pieces(10), Is.Zero);
            Assert.That(Pieces(1), Is.GreaterThanOrEqualTo(4));
        }

        [Test]
        public void DescriptionsTellTheRealNumbers()
        {
            var config = new SimConfig();
            string[] words = { "", "", "", "third", "fourth", "fifth", "sixth" };
            string Text(HeroClass heroClass) => ItemSet.For(heroClass).Description;
            Assert.That(Text(HeroClass.Paladin), Does.Contain($"{100 * (1f - config.DawnDamageTaken):0}% less damage for {config.DawnSeconds:0} seconds"));
            Assert.That(Text(HeroClass.Ranger), Does.Contain($"Every {words[config.QuillAttacks]} attack"));
            Assert.That(Text(HeroClass.Wizard), Does.Contain($"Every {words[config.ThreefoldAttacks]} attack").And.Contain("twice"));
            Assert.That(config.ThreefoldDamage, Is.EqualTo(2f));
            Assert.That(Text(HeroClass.Rogue), Does.Contain(FormattableString.Invariant($"{config.NightSeconds:0.0} seconds")));
            Assert.That(Text(HeroClass.Druid), Does.Contain($"Every {words[config.WildheartAttacks]} attack").And.Contain($"{100 * config.WildheartHeal:0}%"));
            Assert.That(Text(HeroClass.Warlock), Does.Contain($"Every {words[config.SoulsForServant]} cursed").And.Contain($"{config.ServantSeconds:0} seconds"));
            Assert.That(Text(HeroClass.Barbarian), Does.Contain($"{100 * config.HarvestDamage:0}% harder, up to {100 * config.HarvestDamage * config.HarvestKills:0}%").And.Contain($"{config.HarvestSeconds:0} seconds"));
            Assert.That(Text(HeroClass.Fighter), Does.Contain($"Every {words[config.LineAttacks]} attack"));
            Assert.That(Text(HeroClass.Bard), Does.Contain($"{100 * config.FinaleHaste:0}% faster for {config.FinaleSeconds:0} seconds"));
            Assert.That(Text(HeroClass.Shaman), Does.Contain($"Every {words[config.StormAttacks]} attack"));
            Assert.That(config.StormBolts, Is.EqualTo(5));
        }

        // In a fight

        private static CombatSim Start(HeroClass wearer, bool hasSet, float scale = 1f, int seed = 1, params PowerKind[] powers)
        {
            var config = new SimConfig { EnemyHealthScale = scale, EnemyDamageScale = scale };
            HeroClass[] party = PartyWith(wearer);
            HeroSetup[] setups = party.Select(c => new HeroSetup(c, config.StatsFor(c)) { AutoCast = true }).ToArray();
            HeroSetup hero = setups[Array.IndexOf(party, wearer)];
            if (hasSet) hero.Set = ItemSet.For(wearer);
            foreach (PowerKind power in powers) hero.Powers.Add(LegendaryPower.All[(int)power]);
            return new CombatSim(config, seed, setups);
        }

        /// <summary>The class takes the place of someone who fights in a similar way.</summary>
        private static HeroClass[] PartyWith(HeroClass wearer)
        {
            var party = new[] { HeroClass.Paladin, HeroClass.Ranger, HeroClass.Wizard, HeroClass.Cleric };
            if (party.Contains(wearer)) return party;
            party[wearer == HeroClass.Barbarian || wearer == HeroClass.Fighter ? 0
                : wearer == HeroClass.Rogue || wearer == HeroClass.Druid ? 1 : wearer == HeroClass.Warlock ? 2 : 3] = wearer;
            return party;
        }

        [Test]
        public void EveryFullSetDoesSomething([ValueSource(nameof(AllClasses))] HeroClass wearer)
        {
            CombatSim with = Start(wearer, true);
            int hero = Array.FindIndex(with.Heroes, h => h.Class == wearer), shown = 0, harvest = 0;
            bool servant = false;
            for (float t = 0f; t < 150f && !with.IsOver; t += CombatSim.StepSeconds)
            {
                if (with.IsChoosing) with.Choose(0);
                foreach (Hero h in with.Heroes) h.Health = h.Stats.MaxHealth;
                with.Step(Bots.Kite(with));
                shown += with.Events.Count(e => (e.Type == SimEventType.SetReleased || e.Type == SimEventType.Spin) && e.Subject == hero);
                harvest = Math.Max(harvest, with.Heroes[hero].Harvest);
                foreach (Companion companion in with.Companions) servant |= companion.IsBound && companion.HeroIndex == hero;
            }

            if (wearer == HeroClass.Barbarian) Assert.That(harvest, Is.GreaterThan(5));
            else if (wearer == HeroClass.Warlock) Assert.That(servant);
            else if (wearer != HeroClass.Rogue) Assert.That(shown, Is.GreaterThan(3));
        }

        [Test]
        public void ACriticalHitBringsTheRoguesButtonBackSooner()
        {
            float Waited(bool hasSet)
            {
                CombatSim run = Start(HeroClass.Rogue, hasSet);
                Hero rogue = run.Heroes.First(h => h.Class == HeroClass.Rogue);
                rogue.AutoCast = false;
                rogue.Stats.CritChance = 1f;
                rogue.Stats.MaxHealth = rogue.Health = 100000f;
                while (run.EnemyCount < 10) run.Step(Vector2.Zero);
                rogue.SignatureWait = 10f;
                float start = run.Time;
                while (rogue.SignatureWait > 0f && !run.IsOver)
                {
                    if (run.IsChoosing) run.Choose(0);
                    foreach (Hero hero in run.Heroes) hero.Health = hero.Stats.MaxHealth;
                    run.Step(Vector2.Zero);
                }

                return run.Time - start;
            }

            Assert.That(Waited(false), Is.EqualTo(10f).Within(0.1f));
            Assert.That(Waited(true), Is.LessThan(8f));
        }

        [Test, Explicit("Prints how much each full set changes a run, next to three legendary powers unless QUICK is set. SCALE makes enemies stronger.")]
        public void SetReport([ValueSource(nameof(AllClasses))] HeroClass wearer)
        {
            int runs = int.TryParse(Environment.GetEnvironmentVariable("RUNS"), out int asked) ? asked : 100;
            bool isQuick = Environment.GetEnvironmentVariable("QUICK") != null;
            float scale = float.TryParse(Environment.GetEnvironmentVariable("SCALE"), out float wanted) ? wanted : 1.5f;
            string Wins(bool hasSet, params PowerKind[] powers)
            {
                var all = Enumerable.Range(1, runs).AsParallel().Select(seed =>
                {
                    CombatSim run = Bots.PlayCasually(Start(wearer, hasSet, scale, seed, powers), seed);
                    float damage = run.Heroes.Sum(h => h.DamageDealt);
                    return (Won: run.Outcome == RunOutcome.Won, Share: run.Heroes.First(h => h.Class == wearer).DamageDealt / damage);
                }).ToArray();
                return $"{100 * all.Count(r => r.Won) / runs,3}% ({all.Average(r => r.Share) * 100f:0}% of damage)";
            }

            TestContext.WriteLine($"REPORT {wearer,-10} none {Wins(false)}, set {Wins(true)}" +
                                  (isQuick ? "" : $", three powers {Wins(false, PowerKind.Skybreaker, PowerKind.StubbornHeart, PowerKind.SecondWish)}"));
        }
    }
}

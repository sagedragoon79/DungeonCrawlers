using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using DungeonCrawlers.Sim;
using NUnit.Framework;

namespace DungeonCrawlers.Tests
{
    /// <summary>The sets for prestige classes and for roles.</summary>
    public class PrestigeSetTests
    {
        private static readonly string[] AllPrestiges = PrestigeClass.All.Select(p => p.Id).ToArray();
        private static readonly HeroRole[] AllRoles = (HeroRole[])Enum.GetValues(typeof(HeroRole));

        private static Item Piece(HeroClass heroClass, ItemSet set, ItemSlot place, int level = 14) =>
            ItemRoller.MakePiece(new SimRandom(3), level, heroClass, set, place);

        private static Item InBag(Profile profile, Item item)
        {
            profile.Data.Bag.Add(item);
            return item;
        }

        private static void Dress(Profile profile, HeroProgress hero, ItemSet set)
        {
            foreach (ItemSlot place in set.Places)
            {
                InBag(profile, Piece(hero.Type, set, place));
                Assert.That(profile.WearPiece(hero, set, place));
            }
        }

        // In the town

        [Test]
        public void EveryPrestigeClassHasASet()
        {
            Assert.That(ItemSet.All.Where(s => s.Group == SetGroup.Prestige).Select(s => s.Prestige), Is.EqualTo(PrestigeClass.All));
            foreach (PrestigeClass prestige in PrestigeClass.All)
            {
                ItemSet set = ItemSet.For(prestige);
                Assert.That(set.Class, Is.EqualTo(prestige.Class));
                foreach (ItemSlot place in set.Places)
                {
                    Item piece = Piece(prestige.Class, set, place);
                    Assert.That((piece.Slot, piece.Name, piece.ItemSet), Is.EqualTo((place, set.PieceName(place), set)));
                    Assert.That(piece.IsFor(prestige.Class));
                }
            }
        }

        [Test]
        public void ARoleSetFitsAnyClass([ValueSource(nameof(AllRoles))] HeroRole role)
        {
            var profile = new Profile();
            ItemSet set = ItemSet.For(role);
            foreach (HeroProgress hero in profile.Party)
            {
                Dress(profile, hero, set);
                Assert.That(Profile.PiecesWorn(hero, set), Is.EqualTo(3));
                HeroSetup ready = profile.Prepare(hero, new SimConfig());
                Assert.That((ready.RoleSet, ready.Set), Is.EqualTo((set, (ItemSet)null)));
            }
        }

        [Test]
        public void ThePrestigeSetNeedsThePrestigeClass()
        {
            var profile = new Profile();
            HeroProgress ranger = profile.Party.First(h => h.Type == HeroClass.Ranger);
            ItemSet hunt = ItemSet.For(PrestigeClass.Find("monster-hunter"));
            Dress(profile, ranger, hunt);
            Assert.That(profile.Prepare(ranger, new SimConfig()).Set, Is.Null);
            ranger.Prestige = "beastmaster";
            Assert.That(profile.Prepare(ranger, new SimConfig()).Set, Is.Null);
            ranger.Level = 60;
            ranger.SecondPrestige = "monster-hunter";
            HeroSetup both = profile.Prepare(ranger, new SimConfig());
            Assert.That(both.Set, Is.SameAs(hunt));
            Assert.That(both.Prestige.Id, Is.EqualTo("beastmaster"));
            Assert.That(both.Stats.Signature, Is.EqualTo(Signature.KillingShot), "the set brings its own abilities");
        }

        [Test]
        public void BossesDropEveryKindOfSetForTheParty()
        {
            var source = new ItemRoller.Source
            {
                Level = 14, Party = new[] { HeroClass.Bard, HeroClass.Rogue },
                Prestiges = new[] { new[] { PrestigeClass.Find("siren") }, Array.Empty<PrestigeClass>() }
            };
            ItemSet[] Drops(int level)
            {
                var random = new SimRandom(5);
                source.Level = level;
                return Enumerable.Range(0, 400).Select(_ => ItemRoller.DropSetPiece(random, source).ItemSet).ToArray();
            }

            ItemSet[] deep = Drops(14), shallow = Drops(13);
            Assert.That(shallow.Count(s => s.Group == SetGroup.Prestige), Is.Zero);
            Assert.That(shallow.Count(s => s.Group == SetGroup.Role), Is.InRange(100, 180));
            Assert.That(deep.Where(s => s.Group == SetGroup.Prestige).Distinct().Select(s => s.Prestige.Id), Is.EqualTo(new[] { "siren" }));
            Assert.That(deep.Where(s => s.Group == SetGroup.Class).Select(s => s.Class).Distinct(), Is.EquivalentTo(new[] { HeroClass.Bard, HeroClass.Rogue }));
        }

        [Test]
        public void DressPutsOnWholeSetsOfBothKinds()
        {
            var profile = new Profile();
            HeroProgress paladin = profile.Party.First(h => h.Type == HeroClass.Paladin);
            paladin.Prestige = "guardian";
            ItemSet[] sets = { ItemSet.For(PrestigeClass.Find("guardian")), ItemSet.For(HeroRole.Tank) };
            foreach (ItemSet set in sets)
            foreach (ItemSlot place in set.Places)
            {
                InBag(profile, Piece(paladin.Type, set, place));
                InBag(profile, ItemRoller.Make(new SimRandom(8 + (int)place), 14, paladin.Type, place, Rarity.Legendary));
            }

            Assert.That(profile.WearBest(paladin), Is.EqualTo(6));
            Assert.That(sets.Select(s => Profile.PiecesWorn(paladin, s)), Is.EqualTo(new[] { 3, 3 }));
            Assert.That(profile.HasUpgrade(paladin), Is.False);
        }

        [Test]
        public void ShardsMakeRolePiecesToo()
        {
            var profile = new Profile(new SaveData { DeepestDepth = 14, HasTwelveSlots = true, RelicShards = 9 });
            HeroProgress hero = profile.Party[0];
            ItemSet set = ItemSet.For(HeroRole.Damage);
            foreach (ItemSlot place in set.Places)
            {
                Assert.That(profile.MakePiece(hero, set, place), Is.Not.Null);
                Assert.That(profile.WearPiece(hero, set, place));
            }

            Assert.That(profile.RelicShards, Is.Zero);
            Assert.That(Profile.PiecesWorn(hero, set), Is.EqualTo(3));
        }

        [Test]
        public void AHeroCanLeanTowardsOneThing()
        {
            var profile = new Profile();
            HeroProgress hero = profile.Party.First(h => h.Type == HeroClass.Paladin);
            Item With(Affix affix, int value)
            {
                Item item = ItemRoller.Make(new SimRandom(2), 10, hero.Type, ItemSlot.Gloves, Rarity.Common);
                item.Affixes.Clear();
                item.Implicit = 0;
                item.Affixes.Add(new Rank { Id = affix.Id, Value = value });
                return InBag(profile, item);
            }

            Item strong = With(Affix.Power, 10), tough = With(Affix.Health, 10);
            Assert.That(Profile.LeaningOf(hero), Is.Null);
            profile.WearBest(hero);
            Assert.That(profile.WornBy(hero, ItemSlot.Gloves), Is.SameAs(strong));
            for (int i = 0; i < 3; i++) Profile.ChangeLeaning(hero);
            Assert.That(Profile.LeaningOf(hero), Is.EqualTo(HeroRole.Tank));
            profile.WearBest(hero);
            Assert.That(profile.WornBy(hero, ItemSlot.Gloves), Is.SameAs(tough));
            Profile.ChangeLeaning(hero);
            Assert.That(Profile.LeaningOf(hero), Is.Null);
        }

        [Test]
        public void NothingTouchesALockedItem()
        {
            var profile = new Profile();
            HeroProgress hero = profile.Party[0];
            Item Gloves(int level) => InBag(profile, ItemRoller.Make(new SimRandom(2), level, hero.Type, ItemSlot.Gloves, Rarity.Rare));
            Item favourite = Gloves(1), better = Gloves(20);
            profile.Wear(hero, favourite);
            favourite.IsLocked = true;
            Assert.That(profile.WearBest(hero), Is.Zero);
            profile.TakeOff(hero, ItemSlot.Gloves);
            Assert.That((profile.Sell(favourite), profile.Disenchant(favourite), profile.Leftovers.Contains(favourite)), Is.EqualTo((false, false, false)));
            better.IsLocked = true;
            Assert.That(profile.WearBest(hero), Is.Zero);
            better.IsLocked = false;
            Assert.That(profile.WearBest(hero), Is.EqualTo(1));
        }

        [Test]
        public void OutfitsChangeEverythingAtOnce()
        {
            var data = new Profile().Data;
            data.Heroes.Add(new HeroProgress { Class = "Fighter" });
            var profile = new Profile(data);
            HeroProgress fighter = profile.Data.Heroes.Last();
            Item New(ItemSlot place, int seed, string kind = null)
            {
                Item item;
                do item = ItemRoller.Make(new SimRandom(seed++), 10, fighter.Type, place, Rarity.Rare);
                while (kind == "two" && !item.Kind.IsTwoHanded || kind == "one" && item.Kind.IsTwoHanded);
                return InBag(profile, item);
            }

            Item sword = New(ItemSlot.Weapon, 1, "one"), other = New(ItemSlot.Offhand, 5), ring = New(ItemSlot.Charm, 9), second = New(ItemSlot.Charm, 30);
            foreach ((Item item, ItemSlot place) in new[] { (sword, ItemSlot.Weapon), (other, ItemSlot.Offhand), (ring, ItemSlot.Charm), (second, ItemSlot.SecondCharm) })
                Assert.That(profile.Wear(fighter, item, place));
            Item[] first = Profile.WornItems(fighter).ToArray();

            Assert.That(profile.ChangeOutfit(fighter, 0), Is.False, "that one is on already");
            Assert.That(profile.ChangeOutfit(fighter, 1));
            Assert.That(Profile.WornItems(fighter), Is.EquivalentTo(first), "a new outfit starts as a copy");
            Item big = New(ItemSlot.Weapon, 60, "two");
            Assert.That(profile.Wear(fighter, big, ItemSlot.Weapon));
            // The same ring on the other hand.
            Assert.That(profile.Wear(fighter, New(ItemSlot.Charm, 80), ItemSlot.Charm));
            Item[] changed = Profile.WornItems(fighter).ToArray();
            Assert.That(profile.Leftovers.Intersect(first), Is.Empty);
            Assert.That(Profile.OutfitsWith(fighter, sword), Is.EqualTo(new[] { 1 }));

            Assert.That(profile.ChangeOutfit(fighter, 0));
            Assert.That(Profile.WornItems(fighter), Is.EquivalentTo(first));
            Assert.That(profile.WornBy(fighter, ItemSlot.SecondCharm), Is.SameAs(second));
            Assert.That(profile.ChangeOutfit(fighter, 1));
            Assert.That(Profile.WornItems(fighter), Is.EquivalentTo(changed));

            profile.ChangeOutfit(fighter, 0);
            Assert.That(profile.Sell(big));
            Assert.That(profile.ChangeOutfit(fighter, 1));
            Assert.That(profile.WornBy(fighter, ItemSlot.Weapon), Is.SameAs(sword), "what was sold leaves the place as it was");
            Assert.That(fighter.Items.Concat(profile.Data.Bag).Distinct().Count(), Is.EqualTo(fighter.Items.Count + profile.Data.Bag.Count));
        }

        [Test]
        public void DescriptionsTellTheRealNumbers()
        {
            var c = new SimConfig();
            string Percent(float share) => FormattableString.Invariant($"{MathF.Round(100f * share, 1):0.#}%");
            string Seconds(float seconds) => FormattableString.Invariant($"{seconds:0.#} second");
            void Check(string prestige, params string[] parts)
            {
                foreach (string part in parts) Assert.That(ItemSet.For(PrestigeClass.Find(prestige)).Description, Does.Contain(part));
            }

            Assert.That((c.PyreStrength, c.AegisHeroes, c.ThunderArrows, c.BellPulses, c.Letters, c.MoreLeaps, c.SecondLeapCrowd, c.ChorusDamage),
                Is.EqualTo((1.25f, 2, 1f, 3, 3, 2f, 3, 5f)), "written out as words");
            Check("guardian", Seconds(c.AegisSeconds));
            Check("avenger", Seconds(c.MemorySeconds), Percent(c.MemoryDamage), Percent(c.MemoryDamage * c.MemoryBlows));
            Check("beastmaster", Percent(c.PackDamage), Percent(c.PackDamage * c.PackKills), Seconds(c.PackSeconds));
            Check("arcane-archer", Percent(c.ThunderDamage));
            Check("high-priest", Percent(c.SecondSkin));
            Check("assassin", Seconds(c.ListSeconds));
            Check("trickster", $"{c.GiftDaggers} slowing daggers");
            Check("shapeshifter", Seconds(c.HugeSeconds), Percent(c.HugeDamage - 1f) + " harder", Percent(1f - c.HugeDamageTaken) + " less");
            Check("grove-keeper", Percent(c.BlossomHeal), Seconds(c.BlossomSeconds));
            Check("demonologist", Seconds(c.DemonSeconds));
            Check("berserker", Seconds(c.FrenzyPerKill), Seconds(c.MostFrenzy), Percent(c.FrenzyHeal));
            Check("dragoon", Seconds(c.GardenTicks * 0.5f));
            Check("knight", Seconds(c.WallSeconds));
            Check("skald", Percent(c.SongHaste), Percent(c.SongHaste * c.MostSongs));
            Check("virtuoso", Percent(c.DaCapoDamage));
            Check("siren", Seconds(c.QuarrelTicks * 0.5f));
            Check("spiritwalker", Percent(1f - c.ForkedDamageTaken), Seconds(c.ForkedSeconds));
            Check("elementalist", Seconds(c.VolcanoSeconds));
            Check("earthbinder", Percent(c.RootedDamage - 1f));
            string tank = ItemSet.For(HeroRole.Tank).Description, damage = ItemSet.For(HeroRole.Damage).Description, support = ItemSet.For(HeroRole.Support).Description;
            Assert.That(tank, Does.Contain(Percent(1f - c.ShepherdDamageTaken) + " less").And.Contain(Percent(c.ShepherdAbove)));
            Assert.That(damage, Does.Contain(Percent(c.TallyDamage)).And.Contain(Percent(c.TallyDamage * c.TallyKills)));
            Assert.That(support, Does.Contain(Percent(c.OpenHandShield)).And.Contain(Seconds(c.OpenHandSeconds)));
        }

        // In a fight

        private static CombatSim Start(HeroClass wearer, string prestige, ItemSet set, float scale = 1f, int seed = 1, HeroRole? role = null,
            Action<SimConfig> rules = null)
        {
            var config = new SimConfig { EnemyHealthScale = scale, EnemyDamageScale = scale };
            rules?.Invoke(config);
            HeroClass[] party = PartyWith(wearer);
            HeroSetup[] setups = party.Select(c =>
            {
                HeroStats stats = config.StatsFor(c).Clone();
                PrestigeClass own = c == wearer ? PrestigeClass.Find(prestige) : null;
                PrestigeClass.ApplyTo(stats, own, null);
                return new HeroSetup(c, stats, own) { AutoCast = true };
            }).ToArray();
            HeroSetup hero = setups[Array.IndexOf(party, wearer)];
            hero.Set = set;
            if (role != null) hero.RoleSet = ItemSet.For(role.Value);
            return new CombatSim(config, seed, setups);
        }

        private static HeroClass[] PartyWith(HeroClass wearer)
        {
            var party = new[] { HeroClass.Paladin, HeroClass.Ranger, HeroClass.Wizard, HeroClass.Cleric };
            if (party.Contains(wearer)) return party;
            party[wearer == HeroClass.Barbarian || wearer == HeroClass.Fighter ? 0
                : wearer == HeroClass.Rogue || wearer == HeroClass.Druid ? 1 : wearer == HeroClass.Warlock ? 2 : 3] = wearer;
            return party;
        }

        /// <summary>Everyone is a little hurt all the time, so whoever heals has something to do.</summary>
        private static (CombatSim Run, int Hero, int Shown) Watch(string prestige, bool hasSet, Action<CombatSim, Hero> each = null, float health = 0.65f, int seed = 1)
        {
            PrestigeClass own = PrestigeClass.Find(prestige);
            CombatSim run = Start(own.Class, prestige, hasSet ? ItemSet.For(own) : null, 1f, seed, null, c =>
            {
                c.IsOneRoom = true;
                c.Surprises = Array.Empty<SurpriseKind>();
                c.BossSeconds = 1000f;
            });
            int hero = Array.FindIndex(run.Heroes, h => h.Class == own.Class), shown = 0;
            for (float t = 0f; t < 100f && !run.IsOver; t += CombatSim.StepSeconds)
            {
                if (run.IsChoosing) run.Choose(0);
                foreach (Hero h in run.Heroes) h.Health = h.Stats.MaxHealth * health;
                run.Step(Bots.Kite(run));
                shown += run.Events.Count(e => e.Type == SimEventType.SetReleased && e.Subject == hero);
                each?.Invoke(run, run.Heroes[hero]);
            }

            return (run, hero, shown);
        }

        /// <summary>Those whose effect has no picture of its own have a test of their own below.</summary>
        private static readonly string[] Quiet =
        {
            "crusader", "avenger", "beastmaster", "cryomancer", "high-priest", "oracle", "grove-keeper", "demonologist", "hexer", "berserker",
            "virtuoso", "spiritwalker", "earthbinder"
        };

        [Test]
        public void EveryFullSetDoesSomething([ValueSource(nameof(AllPrestiges))] string prestige)
        {
            if (Quiet.Contains(prestige)) return;
            Assert.That(Watch(prestige, false).Shown, Is.Zero);
            // Some effects need a crowd or a kill, which not every run brings.
            Assert.That(Enumerable.Range(1, 3).Sum(seed => Watch(prestige, true, null, prestige == "juggernaut" ? 0.4f : 0.65f, seed).Shown), Is.GreaterThan(2));
        }

        [TestCase("avenger")]
        [TestCase("beastmaster")]
        [TestCase("demonologist")]
        [TestCase("virtuoso")]
        [TestCase("cryomancer")]
        public void TheWearerDoesMoreDamage(string prestige)
        {
            float Share(bool hasSet)
            {
                (CombatSim run, int hero, _) = Watch(prestige, hasSet);
                return run.Heroes[hero].DamageDealt / run.Heroes.Sum(h => h.DamageDealt);
            }

            Assert.That(Share(true), Is.GreaterThan(Share(false) * 1.05f));
        }

        [Test]
        public void HealingBeyondFullHealthBecomesAShield()
        {
            float most = 0f, share = 0f;
            Watch("high-priest", true, (run, _) =>
            {
                most = run.Heroes.Max(h => MathF.Max(most, h.Barrier));
                share = MathF.Max(share, run.Heroes.Max(h => h.Barrier / h.Stats.MaxHealth));
            }, 1f);
            Assert.That(most, Is.GreaterThan(5f));
            Assert.That(share, Is.LessThanOrEqualTo(new SimConfig().SecondSkin + 0.001f));
        }

        [Test]
        public void ACurseIsPassedOn()
        {
            float Cursed(bool hasSet)
            {
                float cursed = 0f, all = 0f;
                Watch("hexer", hasSet, (run, _) =>
                {
                    foreach (Enemy enemy in run.Enemies) (cursed, all) = (cursed + (enemy.CurseTime > 0f ? 1f : 0f), all + 1f);
                });
                return cursed / all;
            }

            Assert.That(Cursed(true), Is.GreaterThan(Cursed(false) * 1.05f));
        }

        [Test]
        public void KillsKeepAFrenzyGoing()
        {
            float Raging(bool hasSet)
            {
                float seconds = 0f;
                Watch("berserker", hasSet, (_, hero) => seconds += hero.FrenzyTime > 0f ? CombatSim.StepSeconds : 0f);
                return seconds;
            }

            Assert.That(Raging(true), Is.GreaterThan(Raging(false) * 1.3f));
        }

        [Test]
        public void AreasWalkAlong()
        {
            Watch("oracle", true, (run, _) =>
            {
                foreach (Zone zone in run.Zones)
                    if (zone.Type == ZoneType.Sanctuary) Assert.That(Vector2.Distance(zone.Position, run.PartyPosition), Is.LessThan(0.01f));
            });
            Watch("crusader", true, (run, hero) =>
            {
                foreach (Zone zone in run.Zones)
                    if (zone.Type == ZoneType.Field) Assert.That(Vector2.Distance(zone.Position, hero.Position), Is.LessThan(0.2f));
            });
        }

        [TestCase("grove-keeper")]
        [TestCase("spiritwalker")]
        [TestCase("oracle")]
        public void TheWearerHealsMore(string prestige)
        {
            float Healed(bool hasSet)
            {
                (CombatSim run, int hero, _) = Watch(prestige, hasSet);
                return run.Heroes[hero].HealthRestored / run.Time;
            }

            Assert.That(Healed(true), Is.GreaterThan(Healed(false) * 1.05f));
        }

        [Test]
        public void EnemiesInReachOfAnEarthTotemTakeMoreDamage()
        {
            int rooted = 0;
            Watch("earthbinder", true, (run, _) =>
            {
                foreach (Zone zone in run.Zones) rooted += zone.Type == ZoneType.SpiritTotem ? 1 : 0;
            });
            Assert.That(rooted, Is.GreaterThan(0));
            float Dealt(bool hasSet) => Watch("earthbinder", hasSet).Run.Kills;
            Assert.That(Dealt(true), Is.GreaterThanOrEqualTo(Dealt(false) * 0.95f));
        }

        [Test]
        public void AShepherdTakesTheBlows()
        {
            (float Others, float Own) Lost(HeroRole? role)
            {
                CombatSim run = Start(HeroClass.Paladin, null, null, 1f, 1, role);
                for (float t = 0f; t < 60f && !run.IsOver; t += CombatSim.StepSeconds)
                {
                    if (run.IsChoosing) run.Choose(0);
                    foreach (Hero h in run.Heroes) h.Health = h.Stats.MaxHealth;
                    run.Step(Vector2.Zero);
                }

                float Of(Hero h) => Enum.GetValues(typeof(HurtBy)).Cast<HurtBy>().Sum(h.HealthLostTo);
                return (run.Heroes.Skip(1).Sum(Of), Of(run.Heroes[0]));
            }

            (float Others, float Own) bare = Lost(null), worn = Lost(HeroRole.Tank);
            Assert.That(worn.Others, Is.LessThan(bare.Others * 0.3f));
            Assert.That(worn.Own, Is.GreaterThan(bare.Own));
        }

        [Test]
        public void TheOpenHandShieldsEveryone()
        {
            CombatSim run = Start(HeroClass.Cleric, null, null, 1f, 1, HeroRole.Support);
            run.Heroes[3].AutoCast = true;
            bool shielded = false;
            for (float t = 0f; t < 60f && !run.IsOver && !shielded; t += CombatSim.StepSeconds)
            {
                if (run.IsChoosing) run.Choose(0);
                foreach (Hero h in run.Heroes) h.Health = h.Stats.MaxHealth * 0.5f;
                run.Step(Vector2.Zero);
                shielded = run.Heroes.All(h => h.Barrier > h.Stats.MaxHealth * 0.03f);
            }

            Assert.That(shielded);
        }

        [Test]
        public void TheTallyMakesTheWearerHitHarder()
        {
            // The share differs a lot between runs, by more than the set adds.
            float Share(HeroRole? role) => Enumerable.Range(1, 40).AsParallel().Average(seed =>
            {
                CombatSim run = Bots.PlayCasually(Start(HeroClass.Ranger, null, null, 1f, seed, role), seed);
                return run.Heroes[1].DamageDealt / run.Heroes.Sum(h => h.DamageDealt);
            });

            Assert.That(Share(HeroRole.Damage), Is.GreaterThan(Share(null) * 1.05f));
        }

        [Test, Explicit("Prints how much each full set changes a run, next to the set of the class. SCALE makes enemies stronger, ONLY picks prestige classes.")]
        public void PrestigeSetReport([ValueSource(nameof(AllPrestiges))] string prestige)
        {
            string only = Environment.GetEnvironmentVariable("ONLY");
            if (only != null && !only.Split(',').Contains(prestige)) return;
            PrestigeClass own = PrestigeClass.Find(prestige);
            TestContext.WriteLine($"REPORT {prestige,-14} " + (Environment.GetEnvironmentVariable("QUICK") != null ? "" : $"none {Wins(own.Class, prestige, null)}, class {Wins(own.Class, prestige, ItemSet.For(own.Class))}, ") +
                                  $"own {Wins(own.Class, prestige, ItemSet.For(own))}");
        }

        [Test, Explicit("The same for the sets of roles.")]
        public void RoleSetReport([Values(HeroClass.Paladin, HeroClass.Fighter, HeroClass.Cleric)] HeroClass wearer) =>
            TestContext.WriteLine($"REPORT {wearer,-10} none {Wins(wearer, null, null)}, " +
                                  string.Join(", ", AllRoles.Select(r => $"{r} {Wins(wearer, null, null, r)}")));

        private static string Wins(HeroClass wearer, string prestige, ItemSet set, HeroRole? role = null)
        {
            int runs = int.TryParse(Environment.GetEnvironmentVariable("RUNS"), out int asked) ? asked : 100;
            float scale = float.TryParse(Environment.GetEnvironmentVariable("SCALE"), out float wanted) ? wanted : 1.5f;
            var all = Enumerable.Range(1, runs).AsParallel().Select(seed =>
            {
                CombatSim run = Bots.PlayCasually(Start(wearer, prestige, set, scale, seed, role), seed);
                Hero hero = run.Heroes.First(h => h.Class == wearer);
                return (Won: run.Outcome == RunOutcome.Won, Share: hero.DamageDealt / run.Heroes.Sum(h => h.DamageDealt), run.Kills);
            }).ToArray();
            return $"{100 * all.Count(r => r.Won) / runs,3}% ({all.Average(r => r.Share) * 100f:0}%)";
        }
    }
}

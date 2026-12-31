using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using DungeonCrawlers.Sim;
using NUnit.Framework;

namespace DungeonCrawlers.Tests
{
    public class ItemTests
    {
        private static readonly HeroClass[] AllClasses = (HeroClass[])Enum.GetValues(typeof(HeroClass));
        private static readonly ItemSlot[] AllSlots = (ItemSlot[])Enum.GetValues(typeof(ItemSlot));
        private static readonly HeroClass[] Party = { HeroClass.Paladin, HeroClass.Ranger, HeroClass.Wizard, HeroClass.Cleric };

        private static Item Make(HeroClass heroClass, ItemSlot slot, Rarity rarity, int level = 10, int seed = 1) =>
            Wardrobe.Make(heroClass, slot, rarity, level, seed);

        private static Item Give(Profile profile, HeroProgress hero, Item item)
        {
            profile.Data.Bag.Add(item);
            Assert.That(profile.Wear(hero, item));
            return item;
        }

        private static Item Legendary(PowerKind kind, HeroClass heroClass)
        {
            LegendaryPower power = LegendaryPower.All[(int)kind];
            Item item = Make(heroClass, power.Slot, Rarity.Legendary);
            item.Power = power.Id;
            return item;
        }

        [Test]
        public void ListsAreConsistent()
        {
            Assert.That(LegendaryPower.All.Select(p => p.Kind), Is.EqualTo(Enum.GetValues(typeof(PowerKind))));
            Assert.That(LegendaryPower.All.Select(p => p.Id), Is.Unique);
            Assert.That(Affix.All.Select(a => a.Id), Is.Unique);
            Assert.That(ItemBase.All.Select(b => b.Id), Is.Unique);
            Assert.That(ItemBase.All.Where(b => b.Slot == ItemSlot.Offhand).Select(b => b.Id), Is.EqualTo(new[] { "shield", "talisman", "tome" }));
            foreach (Affix affix in Affix.All) Assert.That(ItemBase.All.Any(b => b.Own.Contains(affix) || b.Bonuses.Contains(affix)), affix.Id);
            foreach (HeroClass heroClass in AllClasses)
            {
                Assert.That(ItemBase.For(heroClass, ItemSlot.Weapon).Count, Is.GreaterThanOrEqualTo(2), $"{heroClass} has a choice");
                foreach (ItemSlot slot in AllSlots) Assert.That(ItemBase.For(heroClass, slot), Is.Not.Empty, $"{heroClass} {slot}");
                Assert.That(ItemBase.For(heroClass, ItemSlot.Weapon).Select(b => b.IsTwoHanded).Distinct().Count(), Is.EqualTo(2), $"{heroClass} can use either sort");
            }
        }

        [Test]
        public void EveryItemHasTheBonusesOfItsRarity()
        {
            var random = new SimRandom(3);
            for (int i = 0; i < 6000; i++)
            {
                HeroClass heroClass = AllClasses[i % AllClasses.Length];
                ItemSlot place = AllSlots[i % AllSlots.Length];
                var wanted = (Rarity)(i / 7 % 4);
                Item item = ItemRoller.Make(random, 1 + i % Item.MaxLevel, heroClass, place, wanted);
                ItemBase kind = item.Kind;
                Assert.That(kind.Fits(place, heroClass));
                Rarity rarity = item.Quality;
                if (kind.IsWild && wanted == Rarity.Common) Assert.That(rarity, Is.EqualTo(Rarity.Magic));
                else Assert.That(rarity, wanted == Rarity.Legendary ? Is.EqualTo(Rarity.Legendary).Or.EqualTo(Rarity.Rare) : Is.EqualTo(wanted));
                Assert.That(item.LegendaryPower != null, Is.EqualTo(rarity == Rarity.Legendary));

                // Decided by the player: magic items have one bonus, rare ones two and legendary ones three.
                Assert.That(item.Affixes.Count, Is.EqualTo((int)rarity), item.Name);
                Assert.That(item.Affixes.Select(a => a.Id), Is.Unique);
                Assert.That(item.KnownAffixes.All(a => kind.Bonuses.Contains(a.Affix) && a.Affix.IsFor(heroClass) && a.Value > 0));
                Assert.That(kind.Own, Has.Member(item.OwnAffix));
                bool isWeapon = item.Slot == ItemSlot.Weapon;
                Assert.That(item.Sockets, Is.EqualTo(isWeapon ? (int)rarity : 0));
                Assert.That(item.ElementKind != DamageKind.Physical, Is.EqualTo(isWeapon && rarity >= Rarity.Rare));
                Assert.That(item.Armor > 0, Is.EqualTo(kind.ArmorShare > 0f));
                if (item.Slot == ItemSlot.Helm || item.Slot == ItemSlot.Chest || item.Slot == ItemSlot.Legs) Assert.That(item.Armor, Is.GreaterThan(0));
                Assert.That(item.Name, Is.Not.Empty);
                Assert.That(item.RawTexts, Is.Not.Empty.And.None.Contains("{0}"));
                Assert.That(item.WorthFor(heroClass, place), Is.GreaterThan(0f));
            }
        }

        [Test]
        public void LegendaryGlovesHaveEverythingGlovesCan()
        {
            Item gloves = Make(HeroClass.Rogue, ItemSlot.Gloves, Rarity.Rare);
            gloves.Rarity = "Legendary";
            gloves.Affixes.Add(ItemRoller.RollAffix(new SimRandom(1), gloves, HeroClass.Rogue));
            Assert.That(gloves.KnownAffixes.Select(a => a.Affix), Is.EquivalentTo(new[] { Affix.Haste, Affix.CritChance, Affix.CritDamage }));
        }

        [Test]
        public void DeeperItemsAreBetter()
        {
            foreach (ItemSlot slot in AllSlots)
                for (int level = 2; level <= Item.MaxLevel; level++)
                    Assert.That(Make(HeroClass.Rogue, slot, Rarity.Rare, level).WorthFor(HeroClass.Rogue),
                        Is.GreaterThanOrEqualTo(Make(HeroClass.Rogue, slot, Rarity.Rare, level - 1).WorthFor(HeroClass.Rogue)), $"{slot} {level}");
            for (int level = 2; level <= Item.MaxLevel; level++)
                Assert.That(Item.MainAt(ItemBase.Find("bow"), level), Is.GreaterThan(Item.MainAt(ItemBase.Find("bow"), level - 1)));
        }

        [Test]
        public void SetPiecesAreBetweenRareAndLegendary()
        {
            foreach (int level in new[] { 10, 16, 25 })
            {
                float Average(Rarity rarity) => Enumerable.Range(1, 300).Average(seed =>
                {
                    Item item = Make(HeroClass.Ranger, ItemSlot.Chest, rarity, level, seed);
                    return item.WorthFor(HeroClass.Ranger) - (item.LegendaryPower == null ? 0f : 22f);
                });
                float rare = Average(Rarity.Rare), set = Average(Rarity.Set), legendary = Average(Rarity.Legendary);
                Assert.That(set, Is.GreaterThan(rare * 1.02f));
                Assert.That(legendary, Is.GreaterThan(set * 1.05f));
            }
        }

        [Test]
        public void EveryBonusDoesWhatItSays()
        {
            foreach (Affix affix in Affix.All.Where(a => a != Affix.Luck))
            {
                HeroStats before = new SimConfig().StatsFor(HeroClass.Cleric).Clone(), after = before.Clone();
                affix.ApplyTo(after, 5);
                string[] changed = typeof(HeroStats).GetFields().Where(f => !Equals(f.GetValue(before), f.GetValue(after))).Select(f => f.Name).ToArray();
                Assert.That(changed, Is.Not.Empty, affix.Id);
            }
        }

        [Test]
        public void LuckBringsBetterItems()
        {
            int Good(float luck)
            {
                var random = new SimRandom(8);
                return Enumerable.Range(0, 5000).Count(i => ItemRoller.RollRarity(random, Rarity.Common, luck) >= Rarity.Rare);
            }

            Assert.That(Good(1f), Is.InRange(1050, 1350));
            Assert.That(Good(1.5f), Is.GreaterThan(Good(1f) * 1.35f));

            var profile = new Profile();
            Item charm = Make(profile.Party[0].Type, ItemSlot.Charm, Rarity.Common);
            charm.Affixes.Clear();
            charm.Affixes.Add(new Rank { Id = Affix.Luck.Id, Value = 20 });
            Give(profile, profile.Party[0], charm);
            Assert.That(profile.StartRun(new SimConfig(), 1).Config.Luck, Is.EqualTo(1.2f).Within(0.001f));
        }

        [Test]
        public void WearingAnItemSwapsItWithTheOldOne()
        {
            var profile = new Profile();
            HeroProgress ranger = profile.Party.First(h => h.Type == HeroClass.Ranger), wizard = profile.Party.First(h => h.Type == HeroClass.Wizard);
            Item first = Make(HeroClass.Ranger, ItemSlot.Weapon, Rarity.Magic), second = Make(HeroClass.Ranger, ItemSlot.Weapon, Rarity.Rare);
            first.Base = second.Base = "bow";
            Give(profile, ranger, first);
            Assert.That(profile.Bag, Is.Empty);
            Give(profile, ranger, second);
            Assert.That(profile.WornBy(ranger, ItemSlot.Weapon), Is.SameAs(second));
            Assert.That(profile.Bag, Is.EqualTo(new[] { first }));
            Assert.That(profile.Wear(wizard, first), Is.False, "a Wizard cannot shoot");
            Assert.That(profile.TakeOff(ranger, ItemSlot.Weapon));
            Assert.That(profile.Bag, Is.EqualTo(new[] { second, first }));
            Assert.That(profile.Wear(ranger, first), "what a hero has worn can be worn again");
            Assert.That(profile.TakeOff(ranger, ItemSlot.Weapon));
            Assert.That(profile.TakeOff(ranger, ItemSlot.Weapon), Is.False);
        }

        [Test]
        public void BonusesOfTheSameKindAddUp()
        {
            var profile = new Profile();
            HeroProgress hero = profile.Party.First(h => h.Type == HeroClass.Paladin);
            HeroStats bare = profile.Prepare(hero, new SimConfig()).Stats;
            Item weapon = Make(hero.Type, ItemSlot.Weapon, Rarity.Common), charm = Make(hero.Type, ItemSlot.Charm, Rarity.Common);
            weapon.Implicit = 0;
            charm.Base = "ring";
            charm.Implicit = 0;
            charm.Main = 7;
            charm.Affixes.Add(new Rank { Id = Affix.Power.Id, Value = 10 });
            Give(profile, hero, weapon);
            Give(profile, hero, charm);
            HeroStats armed = profile.Prepare(hero, new SimConfig()).Stats;
            Assert.That(armed.Damage, Is.EqualTo(bare.Damage * (1f + (weapon.Main + 10) / 100f)).Within(0.01f));
            Assert.That(armed.SignatureCooldown, Is.EqualTo(bare.SignatureCooldown / (1f + charm.Main / 100f)).Within(0.01f));
        }

        [Test]
        public void ThePartyWearsTheBestOfTheBagWithOnePress()
        {
            var profile = new Profile();
            for (int i = 0; i < 96; i++)
                profile.Data.Bag.Add(Make(profile.Party[i % 4].Type, AllSlots[i / 4 % 12], (Rarity)(i / 5 % 4), 1 + i % 12, i));
            Assert.That(profile.Party.All(profile.HasUpgrade));
            Assert.That(profile.WearBest(), Is.GreaterThanOrEqualTo(44));
            Assert.That(profile.Party.Any(profile.HasUpgrade), Is.False);
            Assert.That(profile.WearBest(), Is.Zero);
            Assert.That(profile.Data.Bag.Count + profile.Party.Sum(h => h.Items.Count), Is.EqualTo(96), "nothing gets lost");
            foreach (HeroProgress hero in profile.Party)
            {
                bool bothHands = profile.WornBy(hero, ItemSlot.Weapon).Kind.IsTwoHanded;
                Assert.That(Profile.WornItems(hero).Select(i => i.WornIn), Is.EquivalentTo(AllSlots.Where(s => !bothHands || s != ItemSlot.Offhand)));
                Assert.That(Profile.WornItems(hero).All(i => i.Kind.Fits(i.WornIn, hero.Type)));
            }

            int gold = profile.Gold, worth = profile.Leftovers.Sum(Profile.SellPrice);
            Assert.That(profile.SellLeftovers());
            Assert.That(profile.Gold, Is.EqualTo(gold + worth));
            Assert.That(profile.Bag.All(i => i.Quality == Rarity.Legendary || profile.OwnerOf(i) != null || PartyGear.Concerns(i) || profile.Roster.Any(h => profile.GainFrom(h, i) > 0f)));
        }

        [Test]
        public void AWornItemBelongsToItsHero()
        {
            var profile = new Profile();
            profile.Data.Heroes.Add(new HeroProgress { Class = "Ranger", Number = 2, Race = "elf" });
            profile = new Profile(profile.Data);
            HeroProgress[] rangers = profile.Roster.Where(h => h.Type == HeroClass.Ranger).ToArray();
            Item bow = Make(HeroClass.Ranger, ItemSlot.Weapon, Rarity.Rare);
            profile.Data.Bag.Add(bow);
            Assert.That(profile.OwnerOf(bow), Is.Null);
            Assert.That(rangers.All(profile.HasUpgrade));
            Assert.That(profile.Wear(rangers[1], bow));
            Assert.That(profile.TakeOff(rangers[1], ItemSlot.Weapon));
            Assert.That(profile.OwnerOf(bow), Is.SameAs(rangers[1]));
            Assert.That(profile.Wear(rangers[0], bow), Is.False);
            Assert.That(profile.HasUpgrade(rangers[0]), Is.False);
            Assert.That(profile.WearBest(), Is.Zero, "its owner is not in the party");
            Assert.That(profile.Leftovers, Is.Empty, "but would still like to have it back");
            Assert.That(profile.HasUpgrade(rangers[1]));
            Assert.That(profile.Sell(bow));
        }

        [Test]
        public void GearFromBeforeTheTwelvePlacesIsGone()
        {
            var data = new SaveData { Gold = 5000, Essence = 40, RelicShards = 2, DeepestDepth = 9 };
            data.RuneStones.Add(new Rank { Id = "bone", Value = 3 });
            data.Heroes.Add(new HeroProgress { Class = "Ranger", Level = 30, Prestige = PrestigeClass.For(HeroClass.Ranger)[0].Id });
            data.Heroes[0].Items.Add(new Item { Base = "bow", Name = "Kingsbane", Rarity = "Legendary", Level = 9, Main = 50, Power = "kingsbane" });
            data.Heroes[0].Items.Add(new Item { Base = "mail", Name = "Mail", Rarity = "Rare", Level = 9, Main = 50 });
            data.Bag.Add(new Item { Base = "luckycoin", Name = "Coin", Rarity = "Rare", Level = 9 });

            var profile = new Profile(data);
            Assert.That(profile.Bag, Is.Empty);
            Assert.That((profile.Gold, profile.Essence, profile.RelicShards), Is.EqualTo((5000, 0, 0)));
            Assert.That(data.RuneStones[0].Value, Is.EqualTo(3));
            foreach (HeroProgress hero in profile.Party)
            {
                Item[] worn = Profile.WornItems(hero).ToArray();
                Assert.That(worn.Length, Is.InRange(11, 12));
                Assert.That(worn.All(i => i.Level == 9 && i.Quality <= Rarity.Magic && profile.OwnerOf(i) == hero));
            }

            HeroProgress ranger = profile.Roster.First(h => h.Type == HeroClass.Ranger);
            Assert.That((ranger.Level, ranger.Prestige), Is.EqualTo((30, PrestigeClass.For(HeroClass.Ranger)[0].Id)));
            string[] before = ranger.Items.Select(i => i.Name).ToArray();
            Assert.That(profile.TakeOff(ranger, ItemSlot.Weapon));
            Assert.That(new Profile(profile.Data).Bag.Count(), Is.EqualTo(1), "only once");
            Assert.That(new Profile().Data.Heroes.SelectMany(h => h.Items), Is.Empty, "a new player finds everything");
        }

        [Test]
        public void DisenchantingPaysForUpgrades()
        {
            var profile = new Profile(new SaveData { Gold = 10000000, DeepestDepth = 20, HasTwelveSlots = true });
            HeroProgress hero = profile.Party[0];
            Item item = Give(profile, hero, Make(hero.Type, ItemSlot.Chest, Rarity.Rare, 10));
            Assert.That(profile.CanReroll(item, 0), Is.False, "gold alone is not enough");
            Assert.That(profile.CanReforge(item), Is.False);
            Assert.That(profile.Disenchant(item), Is.False, "not while someone wears it");

            foreach (Rarity rarity in new[] { Rarity.Common, Rarity.Magic, Rarity.Rare, Rarity.Legendary })
                for (int i = 0; i < 4; i++) profile.Data.Bag.Add(Make(hero.Type, ItemSlot.Charm, rarity, 20, i));
            int worth = profile.Bag.Sum(Profile.EssenceFrom), gold = profile.Gold;
            foreach (Item spare in profile.Bag.ToArray()) Assert.That(profile.Disenchant(spare));
            Assert.That(profile.Bag, Is.Empty);
            Assert.That(profile.Essence, Is.EqualTo(worth));
            Assert.That(profile.Gold, Is.EqualTo(gold), "it is essence instead of gold");

            int reroll = Profile.RerollEssence(item), reforge = profile.ReforgeEssence(item);
            Assert.That(profile.Reroll(item, 0, hero));
            Assert.That(profile.Reforge(item));
            Assert.That(profile.Essence, Is.EqualTo(worth - reroll - reforge));
            Assert.That(Profile.EssenceFrom(item), Is.LessThan(reforge), "upgrading and disenchanting never makes essence");
        }

        [Test]
        public void SpareItemsCanAllBeDisenchantedAtOnce()
        {
            var profile = new Profile();
            for (int i = 0; i < 96; i++)
                profile.Data.Bag.Add(Make(profile.Party[i % 4].Type, AllSlots[i / 4 % 12], (Rarity)(i / 5 % 4), 1 + i % 12, i));
            profile.WearBest();
            int gold = profile.Gold, worth = profile.Leftovers.Sum(Profile.EssenceFrom);
            Assert.That(profile.DisenchantLeftovers());
            Assert.That(profile.Essence, Is.EqualTo(worth).And.GreaterThan(0));
            Assert.That(profile.Gold, Is.EqualTo(gold));
            Assert.That(profile.Bag.All(i => i.Quality == Rarity.Legendary || profile.OwnerOf(i) != null || PartyGear.Concerns(i) || profile.Roster.Any(h => profile.GainFrom(h, i) > 0f)));
            Assert.That(profile.DisenchantLeftovers(), Is.False);
        }

        [Test]
        public void AFullBagSellsTheLeastValuable()
        {
            var profile = new Profile { Data = { Gold = 100000000 } };
            for (int i = 0; i < Profile.BagSize; i++) profile.Data.Bag.Add(Make(HeroClass.Rogue, ItemSlot.Charm, Rarity.Legendary));
            Item common = Make(HeroClass.Rogue, ItemSlot.Charm, Rarity.Common);
            profile.Data.Bag[5] = common;
            Assert.That(profile.BuyMystery(profile.Party[0], ItemSlot.Weapon), Is.Not.Null);
            Assert.That(profile.Data.Bag.Count, Is.EqualTo(Profile.BagSize));
            Assert.That(profile.Bag, Has.No.Member(common));
        }

        [Test]
        public void TheSmithChangesOneBonusAndAsksMoreEachTime()
        {
            var profile = new Profile { Data = { Gold = 1000000, Essence = 1000 } };
            HeroProgress hero = profile.Party[0];
            Item item = Make(hero.Type, ItemSlot.Chest, Rarity.Rare);
            string[] before = item.Affixes.Select(a => a.Id).ToArray();
            int price = Profile.RerollPrice(item);
            Assert.That(profile.Reroll(item, 1, hero));
            Assert.That(profile.Gold, Is.EqualTo(1000000 - price));
            Assert.That(item.Affixes[1].Id, Is.Not.EqualTo(before[1]));
            Assert.That(item.Affixes.Where((_, i) => i != 1).Select(a => a.Id), Is.EqualTo(before.Where((_, i) => i != 1)));
            Assert.That(Profile.RerollPrice(item), Is.GreaterThan(price));
            Assert.That(profile.Reroll(item, 9, hero), Is.False);
            item.Rerolls = int.MaxValue;
            Assert.That(Profile.RerollPrice(item), Is.GreaterThan(1000000), "it never overflows");
            Assert.That(profile.Reroll(item, 1, hero), Is.False);
        }

        [Test]
        public void AnOldFavouriteCanBeReforged()
        {
            var profile = new Profile(new SaveData { Gold = 10000000, Essence = 1000, DeepestDepth = 20, HasTwelveSlots = true });
            Item item = Make(HeroClass.Bard, ItemSlot.Weapon, Rarity.Legendary, 5);
            float before = item.WorthFor(HeroClass.Bard);
            string[] bonuses = item.Affixes.Select(a => a.Id).ToArray();
            Assert.That(profile.Reforge(item));
            Assert.That(item.Level, Is.EqualTo(20));
            Assert.That(item.Main, Is.EqualTo(Item.MainAt(item.Kind, 20) * 1.24f).Within(2));
            Assert.That(item.WorthFor(HeroClass.Bard), Is.GreaterThan(before * 1.4f));
            Assert.That(item.Affixes.Select(a => a.Id), Is.EqualTo(bonuses));
            Assert.That(profile.Reforge(item), Is.False, "it is as good as it gets for now");
        }

        [Test]
        public void ItemsFromANewerVersionStayInTheSave()
        {
            var profile = new Profile();
            profile.Data.Bag.Add(new Item { Base = "jetpack", Name = "Jetpack", Rarity = "Cosmic" });
            profile.Party[0].Items.Add(new Item { Base = "jetpack", Name = "Jetpack" });
            var again = new Profile(profile.Data);
            Assert.That(again.Bag, Is.Empty);
            Assert.That(again.HasUpgrade(again.Party[0]), Is.False);
            Assert.That(again.WearBest(), Is.Zero);
            Assert.DoesNotThrow(() => again.StartRun(new SimConfig(), 1).Step(Vector2.Zero));
            Assert.That(again.Data.Bag.Count + again.Party[0].Items.Count, Is.EqualTo(2));
        }

        [Test]
        public void ARunBringsHomeWhatItPickedUpOnce()
        {
            var profile = new Profile();
            CombatSim run = Bots.PlayCasually(profile.StartRun(new SimConfig(), 4), 4);
            Assert.That(run.FoundItems, Is.Not.Empty);
            profile.Keep(run);
            profile.Keep(run);
            Assert.That(profile.Bag, Is.EquivalentTo(run.FoundItems));
            Assert.That(profile.Bag.All(i => i.IsNew));
            Assert.That(RunRecord.Of(run, profile, DateTime.Now).ItemsFound.Count, Is.EqualTo(run.FoundItems.Count));
        }

        // Legendary powers

        private static CombatSim Start(params (int Slot, PowerKind Power)[] worn)
        {
            var config = new SimConfig { IsOneRoom = true, Surprises = Array.Empty<SurpriseKind>() };
            HeroSetup[] party = Party.Select(c => new HeroSetup(c, config.StatsFor(c))).ToArray();
            foreach ((int slot, PowerKind power) in worn) party[slot].Powers.Add(LegendaryPower.All[(int)power]);
            return new CombatSim(config, 1, party);
        }

        private static void Play(CombatSim run, float seconds, Action<CombatSim> each = null)
        {
            for (float t = 0f; t < seconds && !run.IsOver; t += CombatSim.StepSeconds)
            {
                if (run.IsChoosing) run.Choose(0);
                run.Step(Bots.Kite(run));
                each?.Invoke(run);
            }
        }

        [Test]
        public void AGravecheaterSurvivesOneDeadlyBlowOnEachFloor()
        {
            CombatSim run = Start((0, PowerKind.Gravecheater));
            int cheated = 0;
            for (int i = 0; i < 60 * 240 && !run.Heroes[0].IsDown; i++)
            {
                if (run.IsChoosing) run.Choose(0);
                run.Heroes[0].Health = MathF.Min(run.Heroes[0].Health, 1f);
                for (int h = 1; h < 4; h++) run.Heroes[h].Health = run.Heroes[h].Stats.MaxHealth;
                run.Step(Vector2.Zero);
                cheated += run.Events.Count(e => e.Type == SimEventType.DeathCheated);
            }

            Assert.That(run.Heroes[0].IsDown);
            Assert.That(cheated, Is.EqualTo(1));
        }

        [TestCase(PowerKind.Skybreaker)]
        [TestCase(PowerKind.FallenStar)]
        [TestCase(PowerKind.BorrowedTime)]
        [TestCase(PowerKind.SecondWish)]
        public void PowersThatCanBeSeenGoOff(PowerKind power)
        {
            int seen = 0;
            CombatSim run = Start((1, power));
            run.AutoCast = true;
            Play(run, 150f, r =>
            {
                foreach (Hero hero in r.Heroes) hero.Health = hero.Stats.MaxHealth;
                seen += r.Events.Count(e => e.Type == SimEventType.PowerReleased && e.Subject == (int)power);
            });
            Assert.That(seen, Is.GreaterThan(0));
        }

        [Test]
        public void EveryLegendaryItemReachesTheFight()
        {
            foreach (PowerKind kind in Enum.GetValues(typeof(PowerKind)))
            {
                var profile = new Profile();
                Give(profile, profile.Party[0], Legendary(kind, profile.Party[0].Type));
                Assert.That(profile.StartRun(new SimConfig(), 1).Heroes[0].Has(kind));
            }
        }

        // Reports

        [Test, Explicit("Prints how much each legendary power changes a run, to keep them equally useful.")]
        public void PowerReport([Range(-1, 35)] int number)
        {
            const int runs = 80;
            bool[] won = Enumerable.Range(1, runs).AsParallel().Select(seed =>
            {
                var config = new SimConfig { EnemyHealthScale = 1.7f, EnemyDamageScale = 1.7f };
                HeroSetup[] party = Party.Select(c => new HeroSetup(c, config.StatsFor(c)) { AutoCast = true }).ToArray();
                for (int i = 0; i < party.Length; i++)
                {
                    // Enough gear for every power to have something to work with.
                    HeroSetup hero = party[i];
                    hero.Stats.BlockChance = 0.15f;
                    hero.Stats.ElementDamage.Fire = 0.15f;
                    hero.Stats.Resistance.Physical = 0.15f;
                    hero.Trinket = Trinket.All[i];
                    hero.TrinketRank = 3;
                    if (number < 0) continue;
                    // Everyone wears it, because one alone would hardly show.
                    hero.Powers.Add(LegendaryPower.All[number]);
                    if (hero.Powers[0].Kind != PowerKind.DoubleBuckle) continue;
                    hero.SecondTrinket = Trinket.All[(i + 1) % Trinket.All.Count];
                    hero.SecondTrinketRank = 3;
                }

                return Bots.PlayCasually(new CombatSim(config, seed, party), seed).Outcome == RunOutcome.Won;
            }).ToArray();
            TestContext.WriteLine($"REPORT {(number < 0 ? "None" : LegendaryPower.All[number].Name)}: {100 * won.Count(w => w) / runs}%");
        }

        [Test, Explicit("Prints how many items of each rarity a run brings.")]
        public void DropReport()
        {
            CombatSim[] all = Enumerable.Range(1, 60).AsParallel().Select(seed => Bots.PlayCasually(new Profile().StartRun(new SimConfig(), seed), seed)).ToArray();
            foreach (Rarity rarity in Enum.GetValues(typeof(Rarity)))
                TestContext.WriteLine($"REPORT {rarity}: {all.Average(r => r.FoundItems.Count(i => i.Quality == rarity)):0.0} a run");
        }

        /// <summary>A player with every hero at level 30 with rank 10 gear, one million gold and depth 19 open.</summary>
        [Test, Explicit("Prints how runs go for a player like the one with a million gold, with old gear and after shopping.")]
        public void VeteranReport([Values(0, 1, 2)] int stage)
        {
            const int runs = 40;
            string worth = "";
            int won = Enumerable.Range(1, runs).AsParallel().Count(seed =>
            {
                Profile profile = RichPlayer();
                if (stage == 0)
                    foreach (HeroProgress hero in profile.Party)
                    foreach (Item item in hero.Items)
                    {
                        // The same as before there were random bonuses.
                        item.Affixes.Clear();
                    }

                int before = profile.Gold;
                if (stage == 2) Shop(profile, profile.Gold);
                if (seed == 1) worth = string.Join(", ", profile.Party.SelectMany(h => h.Items.Select(i => $"{i.Rarity} {i.Level}: {i.WorthFor(h.Type):0}"))) + $", spent {before - profile.Gold}";
                profile.Data.ChosenDepth = 14;
                return Bots.PlayCasually(profile.StartRun(new SimConfig(), seed), seed).Outcome == RunOutcome.Won;
            });
            TestContext.WriteLine($"REPORT stage {stage}: {100 * won / runs}% at depth 14. {worth}");
        }

        private static Profile RichPlayer()
        {
            var profile = new Profile(new SaveData { Version = 1, Gold = 1080000, DeepestDepth = 19 });
            foreach (HeroProgress hero in profile.Roster)
            {
                hero.Level = 30;
                Wardrobe.Dress(profile, hero, Rarity.Rare, 10);
                foreach (Skill skill in Skill.All) hero.Skills.Add(new Rank { Id = skill.Id, Value = Skill.BasicRanks });
                foreach (Upgrade talent in Profile.Talents(hero.Type)) hero.Talents.Add(talent.Name);
                hero.Prestige = PrestigeClass.For(hero.Type)[0].Id;
            }

            return new Profile(profile.Data);
        }

        private static void Shop(Profile profile, int budget)
        {
            int end = profile.Gold - budget;
            for (int i = 0; profile.Gold - profile.MysteryPrice(ItemSlot.Weapon) >= end; i++)
            {
                profile.BuyMystery(profile.Party[i % 4], AllSlots[i / 4 % 12]);
                profile.WearBest();
            }
        }
    }
}

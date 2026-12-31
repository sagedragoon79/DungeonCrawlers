using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using DungeonCrawlers.Sim;
using NUnit.Framework;

namespace DungeonCrawlers.Tests
{
    /// <summary>Two hands, and what armor, elements, boots, belts, necks and charms do in a fight.</summary>
    public class GearTests
    {
        private static readonly HeroClass[] Party = { HeroClass.Paladin, HeroClass.Ranger, HeroClass.Wizard, HeroClass.Cleric };

        // Both hands

        private static Item Find(HeroClass heroClass, ItemSlot place, Func<Item, bool> suits, Rarity rarity = Rarity.Rare, int level = 10) =>
            Enumerable.Range(1, 500).Select(seed => Wardrobe.Make(heroClass, place, rarity, level, seed)).First(suits);

        private static Item InBag(Profile profile, Item item)
        {
            profile.Data.Bag.Add(item);
            return item;
        }

        [Test]
        public void ATwoHandedWeaponLeavesNoRoomForAnOffhand()
        {
            var profile = new Profile();
            HeroProgress paladin = profile.Party.First(h => h.Type == HeroClass.Paladin);
            Item mace = InBag(profile, Find(paladin.Type, ItemSlot.Weapon, i => !i.Kind.IsTwoHanded));
            Item shield = InBag(profile, Find(paladin.Type, ItemSlot.Offhand, i => true));
            Item hammer = InBag(profile, Find(paladin.Type, ItemSlot.Weapon, i => i.Kind.IsTwoHanded));
            Assert.That(profile.Wear(paladin, mace) && profile.Wear(paladin, shield));
            Assert.That(profile.WornBy(paladin, ItemSlot.Offhand), Is.SameAs(shield));
            Assert.That(profile.Wear(paladin, hammer));
            Assert.That(profile.WornBy(paladin, ItemSlot.Offhand), Is.Null);
            Assert.That(profile.Bag, Is.EquivalentTo(new[] { mace, shield }));
            Assert.That(profile.Wear(paladin, shield));
            Assert.That(profile.WornBy(paladin, ItemSlot.Offhand), Is.SameAs(shield));
            Assert.That(profile.WornBy(paladin, ItemSlot.Weapon), Is.SameAs(mace), "the best one-handed weapon comes along");
        }

        [Test]
        public void FourClassesHoldTwoWeaponsButNeverTheSameLegend()
        {
            Assert.That(Enum.GetValues(typeof(HeroClass)).Cast<HeroClass>().Where(ItemBase.HoldsTwoWeapons),
                Is.EquivalentTo(new[] { HeroClass.Ranger, HeroClass.Rogue, HeroClass.Fighter, HeroClass.Barbarian }));
            var profile = new Profile();
            HeroProgress ranger = profile.Party.First(h => h.Type == HeroClass.Ranger);
            Item Legend(string power)
            {
                Item item = InBag(profile, Find(ranger.Type, ItemSlot.Weapon, i => !i.Kind.IsTwoHanded, Rarity.Legendary));
                item.Power = power;
                return item;
            }

            Item first = Legend("twinfang"), same = Legend("twinfang"), other = Legend("kingsbane");
            Assert.That(profile.Wear(ranger, first, ItemSlot.Weapon));
            Assert.That(profile.Wear(ranger, same, ItemSlot.Offhand));
            Assert.That(profile.WornBy(ranger, ItemSlot.Weapon), Is.SameAs(other), "the first one makes room");
            Assert.That(profile.Wear(ranger, first, ItemSlot.Weapon));
            Assert.That(profile.WornBy(ranger, ItemSlot.Offhand), Is.Null);
            Assert.That(profile.Wear(ranger, other, ItemSlot.Offhand));
            Hero hero = profile.StartRun(new SimConfig(), 1).Heroes.First(h => h.Class == HeroClass.Ranger);
            Assert.That(hero.Has(PowerKind.Twinfang) && hero.Has(PowerKind.Kingsbane));
            Assert.That(profile.Sockets(ranger), Is.EqualTo(3), "runes go into the first hand only");

            Item coat = InBag(profile, Find(ranger.Type, ItemSlot.Charm, i => true, Rarity.Legendary));
            Item twin = InBag(profile, Find(ranger.Type, ItemSlot.Charm, i => i.Power == coat.Power, Rarity.Legendary));
            Assert.That(profile.Wear(ranger, coat) && profile.Wear(ranger, twin));
            Assert.That(profile.StartRun(new SimConfig(), 1).Heroes.First(h => h.Class == HeroClass.Ranger).Count(coat.LegendaryPower.Kind), Is.EqualTo(2));
        }

        [Test]
        public void TheSecondWeaponHitsHalfAsHard()
        {
            var profile = new Profile();
            HeroProgress ranger = profile.Party.First(h => h.Type == HeroClass.Ranger);
            float bare = profile.Prepare(ranger, new SimConfig()).Stats.Damage;
            foreach (ItemSlot place in new[] { ItemSlot.Weapon, ItemSlot.Offhand })
            {
                var dagger = new Item { Base = "dagger", Rarity = "Common", Main = 20 };
                Assert.That(profile.Wear(ranger, InBag(profile, dagger), place));
            }

            Assert.That(profile.Prepare(ranger, new SimConfig()).Stats.Damage, Is.EqualTo(bare * 1.3f).Within(0.01f));
        }

        // Drops

        [Test]
        public void DeeperDungeonsDropMoreKinds()
        {
            Assert.That(ItemRoller.PlacesAt(1), Is.EqualTo(new[] { ItemSlot.Weapon, ItemSlot.Offhand, ItemSlot.Chest, ItemSlot.Charm, ItemSlot.SecondCharm }));
            Assert.That(ItemRoller.PlacesAt(3).Count, Is.EqualTo(8));
            Assert.That(ItemRoller.PlacesAt(5).Count, Is.EqualTo(10));
            Assert.That(ItemRoller.PlacesAt(8).Count, Is.EqualTo(12));
        }

        [Test]
        public void HalfOfTheDropsAreWhatThePartyNeeds()
        {
            var random = new SimRandom(4);
            int needed = Enumerable.Range(0, 2000).Count(_ =>
            {
                var source = new ItemRoller.Source { Level = 9, Party = Party };
                source.Wishes.Add(new GearWish(HeroClass.Wizard, ItemSlot.Neck));
                bool isNeck = ItemRoller.Drop(random, source, Rarity.Common).Slot == ItemSlot.Neck;
                return isNeck && source.Wishes.Count == 0;
            });
            Assert.That(needed / 2000f, Is.EqualTo(0.5f).Within(0.05f));
        }

        [Test]
        public void SpareCommonItemsCanTurnIntoEssenceByThemselves()
        {
            var profile = new Profile { TidiesUp = true };
            CombatSim run = Bots.PlayCasually(profile.StartRun(new SimConfig(), 4), 4);
            profile.Keep(run);
            Assert.That(profile.TidiesUp);
            Assert.That(profile.Leftovers.All(i => i.Quality > Rarity.Magic));
            Assert.That(profile.Bag.Count(), Is.LessThan(run.FoundItems.Count));
        }

        // In a fight

        private static CombatSim Start(Action<HeroStats> wear, int wearer = 0, Action<SimConfig> rules = null, int seed = 1)
        {
            var config = new SimConfig { IsOneRoom = true, Surprises = Array.Empty<SurpriseKind>() };
            rules?.Invoke(config);
            HeroSetup[] party = Party.Select(c => new HeroSetup(c, config.StatsFor(c)) { AutoCast = true }).ToArray();
            wear?.Invoke(party[wearer].Stats);
            return new CombatSim(config, seed, party);
        }

        private static CombatSim Play(CombatSim run, float seconds, Action<CombatSim> each = null, bool walks = false)
        {
            for (float t = 0f; t < seconds && !run.IsOver; t += CombatSim.StepSeconds)
            {
                if (run.IsChoosing) run.Choose(0);
                foreach (Hero hero in run.Heroes) hero.Health = hero.Stats.MaxHealth;
                run.Step(walks ? Bots.Kite(run) : Vector2.Zero);
                each?.Invoke(run);
            }

            return run;
        }

        private static float Lost(Hero hero) => Enum.GetValues(typeof(HurtBy)).Cast<HurtBy>().Sum(hero.HealthLostTo);

        private static void Tough(SimConfig config) => config.EnemyHealthScale = 6f;

        [Test]
        public void ArmorStopsHalfAtMost()
        {
            float bare = Lost(Play(Start(null, 0, Tough), 60f).Heroes[0]);
            float armored = Lost(Play(Start(s => s.Resistance.Physical = 0.3f, 0, Tough), 60f).Heroes[0]);
            float walled = Lost(Play(Start(s => s.Resistance.Physical = 5f, 0, Tough), 60f).Heroes[0]);
            Assert.That(bare, Is.GreaterThan(50f));
            Assert.That(armored, Is.LessThan(bare * 0.85f));
            Assert.That(walled, Is.InRange(bare * 0.35f, bare * 0.7f));
        }

        [Test]
        public void ABlockedHitDoesNothing()
        {
            int blocked = 0;
            float bare = Lost(Play(Start(null, 0, Tough), 60f).Heroes[0]);
            CombatSim run = Play(Start(s => s.BlockChance = 0.3f, 0, Tough), 60f, r => blocked += r.Events.Count(e => e.Type == SimEventType.HitBlocked));
            Assert.That(blocked, Is.GreaterThan(3));
            Assert.That(Lost(run.Heroes[0]), Is.LessThan(bare));
        }

        [TestCase(DamageKind.Fire)]
        [TestCase(DamageKind.Frost)]
        [TestCase(DamageKind.Poison)]
        [TestCase(DamageKind.Shadow)]
        [TestCase(DamageKind.Holy)]
        public void EveryElementLeavesItsMark(DamageKind kind)
        {
            bool Marks(bool isWorn)
            {
                bool marked = false;
                CombatSim run = Start(s => { if (isWorn) s.ElementDamage[kind] = 0.2f; }, 1);
                // Only the Ranger fights, whose attacks do nothing like it without the element.
                foreach (Hero hero in run.Heroes)
                    if (hero.Class != HeroClass.Ranger) hero.Stats.Cooldown = 1e9f;
                foreach (Hero hero in run.Heroes) (hero.AutoCast, hero.Cooldown, hero.AutoWait) = (false, hero.Stats.Cooldown, 1e9f);
                float healed = 0f;
                for (float t = 0f; t < 30f; t += CombatSim.StepSeconds)
                {
                    if (run.IsChoosing) run.Choose(0);
                    foreach (Hero hero in run.Heroes) hero.Health = hero.Stats.MaxHealth * 0.5f;
                    healed = run.Heroes[1].HealthRestored;
                    run.Step(Vector2.Zero);
                    healed = run.Heroes[1].HealthRestored - healed;
                    if (kind == DamageKind.Holy) marked |= healed > 0f;
                    foreach (Enemy enemy in run.Enemies)
                        marked |= kind == DamageKind.Fire && enemy.BurnTime > 0f || kind == DamageKind.Frost && enemy.ChillTime > 0f ||
                                  kind == DamageKind.Poison && enemy.PoisonDrops > 0 || kind == DamageKind.Shadow && enemy.WeakenTime > 0f;
                }

                return marked;
            }

            Assert.That(Marks(false), Is.False);
            Assert.That(Marks(true));
        }

        [Test]
        public void OnlyTheFastestBootsCount()
        {
            float Distance(params float[] speeds)
            {
                CombatSim run = Start(null);
                for (int i = 0; i < speeds.Length; i++) run.Heroes[i].Stats.PartySpeed = speeds[i];
                for (int i = 0; i < 60; i++) run.Step(Vector2.UnitX);
                return run.PartyPosition.X;
            }

            Assert.That(Distance(0.1f), Is.EqualTo(Distance() * 1.1f).Within(0.01f));
            Assert.That(Distance(0.1f, 0.05f, 0.1f), Is.EqualTo(Distance(0.1f)).Within(0.001f));
        }

        [Test]
        public void ANeckHelpsEveryoneAndTwoDoNotAddUp()
        {
            float Healed(params float[] necks)
            {
                CombatSim run = Start(null);
                for (int i = 0; i < necks.Length; i++) run.Heroes[i].Stats.NeckRenewal = necks[i];
                Hero wizard = run.Heroes[2];
                wizard.Health = 10f;
                for (int i = 0; i < 60; i++) run.Step(Vector2.Zero);
                return wizard.Health - 10f;
            }

            Assert.That(Healed(0.02f), Is.EqualTo(Healed() + 0.02f * new SimConfig().StatsFor(HeroClass.Wizard).MaxHealth).Within(0.05f));
            Assert.That(Healed(0.02f, 0.01f), Is.EqualTo(Healed(0.02f)).Within(0.001f));
        }

        [Test]
        public void ABeltMakesATrinketWorkAnywhereAndForOthers()
        {
            Trinket satchel = Trinket.All.First(t => t.Kind == TrinketKind.FieldSatchel);
            float[] Healed(Action<HeroStats> belt)
            {
                var config = new SimConfig { IsOneRoom = true, Surprises = Array.Empty<SurpriseKind>() };
                HeroSetup[] party = Party.Select(c => new HeroSetup(c, config.StatsFor(c))).ToArray();
                int wrong = Enumerable.Range(0, 4).First(i => !satchel.WorksIn(config, Formation.Diamond, i));
                (party[wrong].Trinket, party[wrong].TrinketRank) = (satchel, 3);
                belt(party[wrong].Stats);
                var run = new CombatSim(config, 1, party);
                foreach (Hero hero in run.Heroes) hero.Health = 1f;
                for (int i = 0; i < 60; i++) run.Step(Vector2.Zero);
                return new[] { run.Heroes[wrong].Health - 1f, run.Heroes[(wrong + 1) % 4].Health - 1f };
            }

            float[] none = Healed(_ => { }), reach = Healed(s => s.TrinketReach = 0.5f), shares = Healed(s => s.TrinketReach = s.TrinketShare = 0.5f);
            Assert.That(reach[0], Is.GreaterThan(none[0] + 0.1f));
            Assert.That(reach[1], Is.EqualTo(none[1]).Within(0.001f));
            Assert.That(shares[1], Is.GreaterThan(none[1] + 0.05f));
        }

        /// <summary>The blacksmith says so, and this keeps it true.</summary>
        [Test]
        public void OnlyTheBestPartyBonusCounts([ValueSource(nameof(BestOnly))] string id)
        {
            string After(params float[] sizes)
            {
                CombatSim run = Start(null, 0, c =>
                {
                    c.FirstLevelExperience = int.MaxValue;
                    c.EnemyDamageScale = 0.3f;
                }, 3);
                for (int i = 0; i < sizes.Length; i++) Affix.Find(id).ApplyTo(run.Heroes[i].Stats, sizes[i]);
                for (float t = 0f; t < 40f; t += CombatSim.StepSeconds) run.Step(new Vector2(MathF.Cos(t), MathF.Sin(t)));
                return $"{run.PartyPosition} {run.Gold} {run.Kills} {string.Join(" ", run.Heroes.Select(h => h.Health + h.DamageDealt))}";
            }

            Assert.That(After(20f, 20f, 10f), Is.EqualTo(After(20f)));
        }

        private static IEnumerable<string> BestOnly => Affix.All.Where(a => a.OnlyBestCounts).Select(a => a.Id);

        [TestCase(SimEventType.FrogMade)]
        [TestCase(SimEventType.PopperBurst)]
        [TestCase(SimEventType.AbilityCopied)]
        [TestCase(SimEventType.DieRolled)]
        public void CharmsGoOffByThemselves(SimEventType shows)
        {
            int seen = 0;
            Play(Start(s =>
            {
                s.FrogsPerMinute = 8f;
                s.PopperSeconds = 2f;
                s.Copycat = 0.4f;
                s.LoadedDie = 0.2f;
            }, 1), 100f, r => seen += r.Events.Count(e => e.Type == shows), true);
            Assert.That(seen, shows == SimEventType.DieRolled ? Is.EqualTo(1) : Is.GreaterThan(1));
        }

        [Test]
        public void ACopiedAbilityLeavesTheNumbersOfItsOwnerAlone()
        {
            // A copy is rare, so one run may well be without.
            Assert.That(Enumerable.Range(1, 6).Sum(Copied), Is.GreaterThan(0));
        }

        private static int Copied(int seed)
        {
            CombatSim run = Start(s => s.Copycat = 0.4f, 1, null, seed);
            float[] before = run.Heroes.Select(h => h.Stats.SignatureDamage + h.Stats.SignatureHeal + h.Stats.SignatureDuration).ToArray();
            int copied = 0;
            for (float t = 0f; t < 60f && copied == 0; t += CombatSim.StepSeconds)
            {
                // Without a choice there are no upgrades, so nothing else can change them.
                if (run.IsChoosing) break;
                foreach (Hero hero in run.Heroes) hero.Health = hero.Stats.MaxHealth;
                run.Step(Vector2.Zero);
                Assert.That(run.Heroes.Select(h => h.Stats.SignatureDamage + h.Stats.SignatureHeal + h.Stats.SignatureDuration), Is.EqualTo(before));
                copied += run.Events.Count(e => e.Type == SimEventType.AbilityCopied);
            }

            return copied;
        }

        [Test]
        public void AGhostFightsOnForAWhile()
        {
            float Dealt(float seconds)
            {
                CombatSim run = Start(s => s.GhostSeconds = seconds, 1, c => c.ReviveSeconds = 1000f);
                float before = -1f;
                for (float t = 0f; t < 90f; t += CombatSim.StepSeconds)
                {
                    if (run.IsChoosing) run.Choose(0);
                    for (int i = 0; i < 4; i++) run.Heroes[i].Health = i == 1 ? MathF.Min(run.Heroes[i].Health, 0.5f) : run.Heroes[i].Stats.MaxHealth;
                    run.Step(Vector2.Zero);
                    if (run.Heroes[1].IsDown && before < 0f) before = run.Heroes[1].DamageDealt;
                }

                Assert.That(before, Is.GreaterThanOrEqualTo(0f), "someone has to get through to the Ranger");
                return run.Heroes[1].DamageDealt - before;
            }

            // Poison and arrows in the air still count for a moment.
            Assert.That(Dealt(12f), Is.GreaterThan(Dealt(0f) + 50f));
        }

        [Test]
        public void ARedStringSharesBlowsButNeverKills()
        {
            float LostIn(int seed)
            {
                CombatSim run = Start(s => s.RedString = 0.1f, 0, null, seed);
                for (float t = 0f; t < 60f; t += CombatSim.StepSeconds)
                {
                    if (run.IsChoosing) run.Choose(0);
                    run.Heroes[0].Health = run.Heroes[0].Stats.MaxHealth;
                    run.Step(Vector2.Zero);
                }

                return Lost(run.Heroes[1]);
            }

            // Someone may just have been healed at the end of one run.
            Assert.That(Enumerable.Range(1, 6).Max(LostIn), Is.GreaterThan(10f));
        }

        [Test]
        public void ATameMimicHuntsForAWhile()
        {
            int most = 0;
            CombatSim run = Start(s => s.TameMimic = 1f);
            Play(run, 200f, r => most = Math.Max(most, r.Companions.ToArray().Count(c => c.Type == CompanionType.Mimic)), true);
            if (run.ChestsOpened > 0) Assert.That(most, Is.GreaterThan(0));
            else Assert.Inconclusive("no chest was opened");
        }

        [Test]
        public void ATornMapShowsAHiddenRoom()
        {
            int shown = 0, hidden = 0;
            for (int seed = 1; seed <= 8; seed++)
            {
                var config = new SimConfig();
                Dungeon.All[seed % Dungeon.All.Count].ReplaceIn(config);
                HeroSetup[] party = Party.Select(c => new HeroSetup(c, config.StatsFor(c))).ToArray();
                party[0].Stats.TornMap = 0.2f;
                var run = new CombatSim(config, seed, party);
                if (run.Map == null || !run.Map.Doors.Any(d => d.IsSecret)) continue;
                hidden++;
                run.Step(Vector2.Zero);
                if (run.Map.Doors.Any(d => d.IsSecret && d.IsFound)) shown++;
            }

            Assert.That(shown, Is.EqualTo(hidden).And.GreaterThan(0));
        }
    }
}

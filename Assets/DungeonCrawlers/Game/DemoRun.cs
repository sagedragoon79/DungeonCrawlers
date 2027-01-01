using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using DungeonCrawlers.Sim;
using UnityEngine;
using UnityEngine.EventSystems;

namespace DungeonCrawlers.Game
{
    /// <summary>
    /// Plays the game without a person, so a build can be checked from a script. Start the game with
    /// "-demo folder" to get a screenshot of every screen and formation, then frame times for a full
    /// room in the player log. The game closes by itself.
    /// </summary>
    public sealed partial class DemoRun
    {
        private const float SecondsPerFormation = 12f;

        /// <summary>How long the demo looks at each dungeon before its boss comes.</summary>
        private const float TourSeconds = 14f;
        /// <summary>Enough to see a trap and a side room before the boss of a dungeon comes, and for the first one also its doors.</summary>
        private const float ExploreSeconds = 60f;
        private const float LongExploreSeconds = 155f;
        /// <summary>More than enough to walk to a shrine and charge it.</summary>
        private const float ShrineSeconds = 14f;
        private static readonly int PuzzleKinds = Enum.GetValues(typeof(PuzzleKind)).Length;
        private const float StressWarmupSeconds = 5f;
        private const float StressSeconds = 10f;

        /// <summary>
        /// A player who is some way in, so the town has something to show. The first save version brings a hero of
        /// every class, which the tour of the techniques needs.
        /// </summary>
        public readonly Profile Profile = new Profile(new SaveData { Version = 1, Gold = 2400, DeepestDepth = 10, ChosenDepth = 1 });

        private static readonly Trinket[] DemoTrinkets = { Trinket.All[0], Trinket.All[2], Trinket.All[4], Trinket.All[5] };

        private readonly string _folder;

        /// <summary>The demo has saves of its own, far from the player's.</summary>
        public string SaveFolder => Path.Combine(_folder, "Saves");
        private readonly FrameStats _frames = new FrameStats();
        private CombatGame _game;
        private bool _shownCards;
        private bool _shownReroll;
        private bool _touring;
        private float _leastHealth = 0.6f;
        private bool _takesCards = true;

        /// <summary>Walks this way until it reaches a corner, instead of in circles.</summary>
        private Vector2? _heading;
        private bool _meetsBoss;
        private bool _seesShrines;

        /// <summary>The surprise that the next run shows, or null for none.</summary>
        private SurpriseKind? _surprise;
        private bool _chasesGoblin;
        private ChestSecret _chestSecret;

        /// <summary>Gathers the hoard and then walks to the gate.</summary>
        private bool _escapes;

        /// <summary>Walks through the hallways of a real dungeon. Everything else is easier to see in one open room.</summary>
        private bool _explores;

        /// <summary>The place to walk to, or null.</summary>
        private System.Numerics.Vector2? _spot;

        /// <summary>The chest, cage or shrine to walk to, or null to walk in circles.</summary>
        private Locked _goal;

        private DemoRun(string folder)
        {
            _folder = folder;
            Directory.CreateDirectory(SaveFolder);
            for (int i = 0; i < Profile.Party.Length; i++) Profile.Party[i].Level = 12 - 3 * i;
            // The tavern then shows an empty seat, and the gate a class with two heroes.
            Profile.Hire(Profile.Data.Offers[0]);
            foreach (Rune rune in Rune.All) Profile.Data.RuneStones.Add(new Rank { Id = rune.Id, Value = 2 });
            Profile.Data.Essence = 40;
            Profile.Data.RelicShards = 3;
            var random = new SimRandom(7);
            for (int i = 0; i < Profile.Party.Length; i++)
            {
                HeroProgress hero = Profile.Party[i];
                foreach (ItemSlot slot in ItemRoller.PlacesAt(8)) Profile.Data.Bag.Add(ItemRoller.Make(random, 6, hero.Type, slot, (Rarity)(((int)slot + i) % 3)));
                Profile.WearBest(hero);
                foreach (ItemSlot slot in Enum.GetValues(typeof(ItemSlot)))
                for (int copy = 0; copy < 2; copy++) Profile.Data.Bag.Add(ItemRoller.Make(random, 4 + 3 * copy, hero.Type, slot, (Rarity)(copy + 1 - i % 2)));
                hero.Runes.Add(new Rank { Id = Rune.All[i].Id, Value = 1 });
                hero.Runes.Add(new Rank { Id = Rune.All[i + 2].Id, Value = 1 });
                hero.SetRunes.AddRange(new[] { Rune.All[i].Id, Rune.All[i + 2].Id });
                // One that works in front, two in the middle, and one that only wakes up in a Snake.
                hero.Trinkets.Add(new Rank { Id = DemoTrinkets[i].Id, Value = 1 });
                hero.Trinket = DemoTrinkets[i].Id;
            }

            // One piece to wear, one in the bag, and shards for the last one.
            HeroClass leader = Profile.Party[0].Type;
            Item piece = ItemRoller.Make(random, 10, leader, ItemSlot.Chest, Rarity.Set);
            Profile.Data.Bag.Add(piece);
            Profile.Wear(Profile.Party[0], piece);
            Profile.Data.Bag.Add(ItemRoller.Make(random, 10, leader, ItemSlot.Helm, Rarity.Set));

            // The quest board then has rewards to claim, one that was claimed, and titles.
            foreach ((string id, int value) in new[] { ("first-steps", 1), ("locksmiths", 9), ("master-wizard", 3), ("nobody-falls", 1), ("bone-king", 2) })
                Profile.Data.QuestProgress.Add(new Rank { Id = id, Value = value });
            Profile.Claim(Quest.Find("first-steps"));
            for (int i = 0; i < 3; i++)
            {
                Profile.Party[i].Titles.Add("nobody-falls");
                Profile.NextTitle(Profile.Party[i]);
            }

            // Otherwise the demo pauses as soon as another window takes focus.
            Application.runInBackground = true;
            // Uncapped, so the log shows how much headroom is left.
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = -1;
        }

        public Vector2 Move { get; private set; }

        /// <summary>The boss comes early and never dies, so the demo is short and always sees the same things.</summary>
        public SimConfig NewConfig()
        {
            var config = new SimConfig { BossSeconds = _touring ? TourSeconds : 3f * SecondsPerFormation + 2f, IsOneRoom = !_explores };
            config.Boss.Health = 1000000f;
            config.ChestTrapChance = _chestSecret == ChestSecret.Trap ? 1f : 0f;
            config.MimicChance = _chestSecret == ChestSecret.Mimic ? 1f : 0f;
            // One that is still locked when the boss has shown its attacks.
            config.Chests[1].AppearsAt = config.BossSeconds + 8f;
            config.CaptiveAppearsAt = config.BossSeconds + 16f;
            config.Shrines = _seesShrines ? config.Shrines : Array.Empty<ShrineStats>();
            for (int i = 0; i < config.Shrines.Length; i++) config.Shrines[i].AppearsAt = i * ShrineSeconds;
            // The idol falls asleep when the boss comes.
            if (_seesShrines) config.BossSeconds += 2f * ShrineSeconds;
            if (_seesDepths) (config.FirstSinking, config.PartySpeed, config.HeroSpeed) = (3f, config.PartySpeed * 2f, config.HeroSpeed * 2f);
            config.Surprises = _surprise.HasValue ? new[] { _surprise.Value } : Array.Empty<SurpriseKind>();
            if (!_surprise.HasValue) return config;
            config.SurprisesAt = new[] { 1f };
            config.BossSeconds = 90f;
            config.CaptiveAppearsAt = 100f;
            // Only the goblin needs one, and in the other pictures it would stand in the way.
            config.Chests = _surprise == SurpriseKind.TreasureGoblin || _chestSecret != ChestSecret.None ? new[] { config.Chests[0] } : Array.Empty<ChestStats>();
            foreach (ChestStats chest in config.Chests) chest.AppearsAt = 1f;
            config.KillsToWake = 8;
            return config;
        }

        /// <summary>Returns null in normal play.</summary>
        public static DemoRun FromCommandLine()
        {
            string[] arguments = Environment.GetCommandLineArgs();
            int index = Array.IndexOf(arguments, "-demo");
            return index >= 0 && index + 1 < arguments.Length ? new DemoRun(arguments[index + 1]) : null;
        }

        public IEnumerator Play(CombatGame game)
        {
            _game = game;
            yield return new WaitForSecondsRealtime(2f);
            yield return Capture("MainMenu");
            // The bone king looks somewhere else about every two seconds.
            for (int i = 2; i <= 5; i++)
            {
                yield return new WaitForSecondsRealtime(2.5f);
                yield return Capture("MainMenu" + i);
            }

            CheckSongs();
            CheckSounds();
            yield return TourSaves();
            game.Menus.ShowMusic();
            yield return new WaitForSecondsRealtime(0.5f);
            yield return Capture("Music");
            yield return TourSongSwitches();
            game.EnterTown();
            yield return new WaitForSecondsRealtime(0.5f);
            yield return Capture("Town");
            string[] places = { "Dungeons", "Blacksmith", "Training", "Guild", "Tavern", "Quests" };
            for (int i = 0; i < places.Length; i++)
            {
                game.Menus.OpenPlace(i);
                yield return new WaitForSecondsRealtime(0.5f);
                yield return Capture(places[i]);
                if (places[i] == "Dungeons") yield return CaptureTip("TipDungeon");
                if (places[i] != "Blacksmith") continue;
                game.Menus.ShowSmithPage(1);
                yield return new WaitForSecondsRealtime(0.5f);
                yield return Capture("Runes");
                game.Menus.ShowSmithPage(2);
                yield return new WaitForSecondsRealtime(0.5f);
                yield return Capture("Trinkets");
                yield return CheckTips();
                game.Menus.ShowSmithPage(3);
                yield return new WaitForSecondsRealtime(0.5f);
                yield return Capture("ClassSet");
                game.Menus.ShowSmithPage(4);
                yield return new WaitForSecondsRealtime(0.5f);
                yield return Capture("Bag");
                game.Menus.ShowSmithPage(0);
            }

            yield return CheckPadInTown();
            yield return TourMastery();
            yield return TourGear();
            yield return TourRules();
            yield return TourTechniques();
            yield return TourClasses();
            yield return TourDungeons();
            yield return TourDepths();
            yield return TourDesigns();
            yield return TourEnding();
            yield return TourHaul();
            yield return TourSurprises();
            yield return TourChests();
            yield return CapturePoorReroll();
            _seesShrines = true;
            game.StartRun();
            _seesShrines = false;
            CombatSim sim = game.Sim;
            sim.AutoCast = true;
            yield return CaptureShrine(0, "Altar");
            yield return CaptureShrine(1, "Idol");

            foreach (Formation formation in Enum.GetValues(typeof(Formation)))
            {
                sim.Formation = formation;
                float end = sim.Time + SecondsPerFormation - 1f;
                yield return PlayUntil(() => sim.Time >= end);
                yield return Capture(formation.ToString());
            }

            game.Pause();
            yield return new WaitForSecondsRealtime(0.5f);
            yield return Capture("Pause");
            game.Resume();

            sim.Formation = Formation.Diamond;
            yield return CaptureScoot(sim);
            yield return CaptureBoss(BossAction.WarnBurst);
            yield return CaptureBoss(BossAction.WarnCharge);
            yield return CaptureLastMove(BossMove.Rings, "BossRings");
            yield return CaptureLastMove(BossMove.Eggs, "BossEggs");
            yield return CaptureLastMove(BossMove.Lanterns, "BossLanterns");

            yield return CaptureChest();
            yield return CaptureCage();

            sim.FillRoom = true;
            Hero wizard = sim.Heroes[2];
            // Soon after the storm has passed, when its damage is shown. A trinket may make the button recharge faster.
            yield return PlayUntil(() => wizard.SignatureTotal >= 1f && wizard.SignatureTime <= 0f &&
                                         wizard.SignatureWait > wizard.Stats.SignatureCooldown - wizard.Stats.SignatureDuration - 1.5f);
            yield return Capture("Abilities");

            yield return MeasureFrames("");
            yield return Capture("Stress");

            Move = Vector2.zero;
            while (!sim.IsOver)
            {
                if (sim.IsChoosing) TakeFirstCard();
                foreach (Hero hero in sim.Heroes) hero.Health = Mathf.Min(hero.Health, 1f);
                yield return null;
            }

            yield return new WaitForSecondsRealtime(1.5f);
            yield return Capture("Defeat");
            yield return TourVictory();
            Application.Quit();
        }

        /// <summary>Writes how long a frame takes with a full room into the log. <see cref="CombatSim.FillRoom"/> must be on.</summary>
        private IEnumerator MeasureFrames(string place)
        {
            CombatSim sim = _game.Sim;
            float measureFrom = sim.Time + StressWarmupSeconds;
            yield return PlayUntil(() => sim.Time >= measureFrom);
            float measureUntil = sim.Time + StressSeconds;
            yield return PlayUntil(() =>
            {
                _frames.Add(Time.unscaledDeltaTime);
                return sim.Time >= measureUntil;
            });
            _frames.Refresh();
            Debug.Log($"DEMO {place}{sim.EnemyCount} enemies, average {_frames.AverageMilliseconds:0.00} ms, " +
                      $"slow frames {_frames.SlowMilliseconds:0.00} ms");
        }

        /// <summary>Fills two saves, deletes one of them, and checks that the other one is still whole.</summary>
        private IEnumerator TourSaves()
        {
            var store = new ProfileStore(SaveFolder);
            for (int slot = 1; slot <= ProfileStore.SlotCount; slot++) store.Delete(slot);
            // Twice, so there is a backup as well.
            for (int i = 0; i < 2; i++) store.Save(1, Profile);
            for (int i = 0; i < 2; i++) store.Save(2, new Profile());
            _game.ShowSaves();
            yield return new WaitForSecondsRealtime(0.5f);
            yield return Capture("Saves");
            _game.Menus.AskToDelete(1);
            yield return new WaitForSecondsRealtime(0.5f);
            yield return Capture("DeleteSave");
            _game.DeleteSave(2);
            SaveSlot[] slots = store.Look();
            Profile kept = slots[0].Profile;
            bool isWhole = kept != null && kept.Gold == Profile.Gold && kept.HeroCount == Profile.HeroCount && kept.Data.Bag.Count == Profile.Data.Bag.Count;
            if (!isWhole || !slots[1].IsEmpty || !slots[2].IsEmpty) Debug.LogError("DEMO the saves are not what they should be");
            else Debug.Log("DEMO saves work");
        }

        /// <summary>What there is to buy and learn for a party that has been deep down.</summary>
        private IEnumerator TourMastery()
        {
            HeroProgress veteran = Profile.Party[0];
            (int level, int gold, string prestige) before = (veteran.Level, Profile.Data.Gold, veteran.Prestige);
            veteran.Level = HeroLevels.SecondPrestigeLevel + 2;
            veteran.Prestige = PrestigeClass.For(veteran.Type)[0].Id;
            Profile.WearBest();
            Profile.Data.Gold = 1080000;
            _game.Menus.OpenPlace(1);
            // A legendary charm, so its power can be read.
            Item charm = ItemRoller.Make(new SimRandom(7), 10, veteran.Type, ItemSlot.Charm, Rarity.Legendary);
            Profile.Data.Bag.Add(charm);
            Profile.Wear(veteran, charm);
            _game.Menus.ChooseSlot(ItemSlot.Charm);
            yield return new WaitForSecondsRealtime(0.5f);
            yield return Capture("Legendary");
            _game.Menus.ChooseSlot(ItemSlot.Weapon);
            _game.Menus.OpenPlace(2);
            yield return new WaitForSecondsRealtime(0.5f);
            yield return Capture("Mastery");
            veteran.Level = HeroLevels.MasteryLevel;
            _game.Menus.ClickPrestige(PrestigeClass.For(veteran.Type)[1]);
            yield return new WaitForSecondsRealtime(0.5f);
            yield return Capture("PrestigeChange");
            _game.Menus.OpenPlace(3);
            _game.Menus.ShowGuildPage(1);
            yield return new WaitForSecondsRealtime(0.5f);
            yield return Capture("GreatWorks");
            _game.Menus.ShowGuildPage(0);
            (veteran.Level, Profile.Data.Gold, veteran.Prestige) = before;
        }

        /// <summary>Sets, outfits, a lock, something new to put on, and a shield in a fight. Afterwards everyone wears what they did before.</summary>
        private IEnumerator TourGear()
        {
            HeroProgress veteran = Profile.Party[0], healer = Array.Find(Profile.Party, h => h.Type == HeroClass.Cleric);
            (int Level, string Prestige, string Second) before = (veteran.Level, veteran.Prestige, veteran.SecondPrestige);
            var bag = Profile.Data.Bag.ConvertAll(i => (Item: i, i.Place, i.BoundTo));
            var worn = Array.ConvertAll(Profile.Party, h => h.Items.ConvertAll(i => (Item: i, i.Place, i.BoundTo)));
            PrestigeClass[] prestiges = PrestigeClass.For(veteran.Type).ToArray();
            (veteran.Level, veteran.Prestige, veteran.SecondPrestige) = (HeroLevels.SecondPrestigeLevel + 2, prestiges[0].Id, prestiges[2].Id);
            ItemSet own = ItemSet.For(prestiges[2]), tank = ItemSet.For(HeroRole.Tank), support = ItemSet.For(HeroRole.Support);
            var random = new SimRandom(3);
            WearSet(veteran, own, own.Places.Count, random);
            WearSet(veteran, tank, 2, random);
            if (healer != null) WearSet(healer, support, support.Places.Count, random);

            _game.Menus.OpenPlace(1);
            _game.Menus.ShowSet(own);
            yield return new WaitForSecondsRealtime(0.5f);
            yield return Capture("PrestigeSet");
            _game.Menus.ShowSet(tank);
            yield return new WaitForSecondsRealtime(0.5f);
            yield return Capture("RoleSet");

            _game.Menus.ShowSmithPage(0);
            Profile.ChangeOutfit(veteran, 1);
            Profile.ChangeLeaning(veteran);
            Item helm = Profile.WornBy(veteran, ItemSlot.Helm);
            if (helm != null) helm.IsLocked = true;
            Profile.SwitchSlotLock(veteran, ItemSlot.Helm);
            _game.Menus.ChooseSlot(ItemSlot.Helm);
            yield return CheckGearFocus();
            yield return new WaitForSecondsRealtime(0.5f);
            yield return Capture("GearOutfit");
            Profile.SwitchSlotLock(veteran, ItemSlot.Helm);
            Profile.SwitchSlotLock(veteran, ItemSlot.Chest);
            Profile.SwitchSlotLock(veteran, ItemSlot.Legs);
            _game.Menus.ChooseSlot(ItemSlot.Chest);
            _game.Menus.CloseBag();
            yield return new WaitForSecondsRealtime(0.5f);
            yield return Capture("GearLocked");
            veteran.LockedSlots.Clear();
            Item weapon = ItemRoller.Make(random, 10, veteran.Type, ItemSlot.Weapon, Rarity.Legendary);
            Profile.Data.Bag.Add(weapon);
            _game.Menus.ChooseSlot(ItemSlot.Weapon);
            _game.Menus.ShowItem(weapon);
            yield return new WaitForSecondsRealtime(0.5f);
            yield return Capture("GearToWear");
            Item loop = ItemRoller.MakeUnoLoop(9);
            Profile.Data.Bag.Add(loop);
            _game.Menus.ChooseSlot(ItemSlot.Charm);
            _game.Menus.ShowItem(loop);
            yield return new WaitForSecondsRealtime(0.5f);
            yield return Capture("UnoLoop");
            _game.Menus.ChooseSlot(ItemSlot.Weapon);

            if (healer != null)
            {
                _touring = true;
                _game.StartRun();
                CombatSim sim = _game.Sim;
                sim.AutoCast = true;
                yield return PlayUntil(() =>
                {
                    // Nobody is healed who isn't hurt.
                    foreach (Hero hero in sim.Heroes) hero.Health = Mathf.Min(hero.Health, hero.Stats.MaxHealth * 0.65f);
                    return !sim.IsChoosing && Array.Exists(sim.Heroes, h => h.Barrier > h.Stats.MaxHealth * 0.05f);
                });
                yield return Capture("Shielded");
                _touring = false;
            }

            _game.EnterTown();
            Profile.Data.Bag.Clear();
            foreach ((Item item, string place, string boundTo) in bag) PutBack(Profile.Data.Bag, item, place, boundTo);
            for (int i = 0; i < worn.Length; i++)
            {
                Profile.Party[i].Items.Clear();
                foreach ((Item item, string place, string boundTo) in worn[i]) PutBack(Profile.Party[i].Items, item, place, boundTo);
            }

            (veteran.Level, veteran.Prestige, veteran.SecondPrestige) = before;
            (veteran.Leaning, veteran.Outfit) = ("", 0);
            veteran.Outfits.Clear();
        }

        /// <summary>Presses Back, the place it leads to, and Back again, the way a gamepad does. Ends with the hero on the page.</summary>
        private IEnumerator CheckGearFocus()
        {
            for (int press = 0; press <= 3; press++)
            {
                yield return new WaitForSecondsRealtime(0.2f);
                bool showsBag = press % 2 == 0;
                GameObject focused = EventSystem.current.currentSelectedGameObject;
                if (!_game.Menus.IsGearFocused(showsBag))
                {
                    Debug.LogError($"DEMO gear focus is wrong after {press} presses: {(focused == null ? "nothing" : focused.name)}");
                    _game.Menus.CloseBag();
                    yield break;
                }

                if (press < 3) ExecuteEvents.Execute(focused, new BaseEventData(EventSystem.current), ExecuteEvents.submitHandler);
            }

            Debug.Log("DEMO gear focus works");
        }

        private void WearSet(HeroProgress hero, ItemSet set, int pieces, SimRandom random)
        {
            foreach (ItemSlot place in set.Places.Take(pieces))
            {
                Item piece = ItemRoller.MakePiece(random, 14, hero.Type, set, place);
                Profile.Data.Bag.Add(piece);
                if (!Profile.Wear(hero, piece, place)) Debug.LogError($"DEMO {hero.Type} can't wear {piece.Name}");
            }
        }

        private static void PutBack(List<Item> items, Item item, string place, string boundTo)
        {
            (item.Place, item.BoundTo) = (place, boundTo);
            items.Add(item);
        }

        /// <summary>The omens, gods and oaths to choose from, and the start of a run with one of each kind.</summary>
        private IEnumerator TourRules()
        {
            Profile.Data.Omens.Clear();
            Profile.Data.Omens.AddRange(new[] { RunRule.FallingStars.Id, RunRule.BloodMoon.Id, RunRule.Giants.Id });
            void Switch()
            {
                Profile.SwitchOmen(RunRule.FallingStars);
                Profile.SwitchPatron(RunRule.War);
                Profile.SwitchOath(RunRule.Silence);
                Profile.SwitchOath(RunRule.Valor);
            }

            // A god tells about the four gifts only before anyone prays to them.
            _game.Menus.OpenPlace(6);
            yield return CaptureTip("TipOmen");
            _game.Menus.OpenPlace(7);
            yield return CaptureTip("TipGod");
            Switch();
            _game.Menus.OpenPlace(6);
            yield return new WaitForSecondsRealtime(0.5f);
            yield return Capture("Omens");
            _game.Menus.OpenPlace(7);
            yield return new WaitForSecondsRealtime(0.5f);
            yield return Capture("Temple");
            _game.Menus.OpenOaths();
            yield return new WaitForSecondsRealtime(0.5f);
            yield return Capture("Oaths");
            // Gold and experience only differ from the second depth on.
            Profile.ChangeDepth(1);
            _game.Menus.OpenGate();
            yield return new WaitForSecondsRealtime(0.5f);
            yield return Capture("PartySworn");
            Profile.ChangeDepth(-1);

            _touring = true;
            _game.StartRun();
            CombatSim sim = _game.Sim;
            yield return PlayUntil(() => sim.Time >= 1f);
            yield return Capture("RulesBegin");
            // The first level-up always brings a card of the god.
            _takesCards = false;
            yield return PlayUntil(() => sim.IsChoosing);
            yield return new WaitForSecondsRealtime(1f);
            yield return Capture("PatronCard");
            _takesCards = true;
            _game.ChooseUpgrade(sim.Choices.TakeWhile(c => c.PatronCard == null).Count());
            yield return PlayUntil(() => HasStar(sim));
            yield return Capture("FallingStar");
            _game.Pause();
            yield return new WaitForSecondsRealtime(0.5f);
            yield return Capture("PauseRules");
            _game.Resume();
            _touring = false;
            // The rest of the demo shows the plain game.
            Switch();
        }

        /// <summary>True while a falling star is about to land.</summary>
        private static bool HasStar(CombatSim sim)
        {
            foreach (Hazard hazard in sim.Hazards)
                if (hazard.IsStar && hazard.Warning < hazard.WarningSeconds * 0.5f) return true;
            return false;
        }

        /// <summary>The list of techniques, the way to learn one, and then every one of them in a full room.</summary>
        private IEnumerator TourTechniques()
        {
            var party = (HeroProgress[])Profile.Party.Clone();
            _game.Menus.OpenGate();
            _game.Menus.ShowTechniques(Array.ConvertAll(party, h => h.Type), null, () => { });
            yield return new WaitForSecondsRealtime(0.5f);
            yield return Capture("Techniques");
            _game.Menus.ShowTraits(new PartyTraits(Array.ConvertAll(party, h => (h.Type, h.People))), () => { });
            yield return new WaitForSecondsRealtime(0.5f);
            yield return Capture("Traits");

            foreach (Technique technique in Technique.All)
            {
                Invite(technique.First.Class, technique.Second.Class);
                Invite(technique.Second.Class, technique.First.Class);
                // With a Bard along, the Paladin's card for this one leads to two techniques.
                bool isShared = technique.Kind == TechniqueKind.RicochetShield;
                if (isShared) Invite(HeroClass.Bard, technique.First.Class, technique.Second.Class);
                _game.StartRun();
                CombatSim sim = _game.Sim;
                sim.FillRoom = true;
                // Signature abilities would cover the technique.
                sim.AutoCast = false;
                bool fromCards = technique == Technique.All[0] || isShared;
                if (fromCards) yield return LearnFromCards(technique, isShared ? "Shared" : "");
                NoMoreLevels(sim);
                if (!fromCards)
                {
                    yield return PlayUntil(() => sim.Time >= 3f);
                    sim.Learn(technique);
                }

                TeamTechnique team = sim.Techniques[0];
                yield return PlayUntil(() =>
                {
                    // A Dawn Aegis only helps a party that is hurt, and healers would mend it before it is ready.
                    if (!team.IsActive && team.RunTotal <= 0f)
                        foreach (Hero hero in sim.Heroes) hero.Health = Mathf.Min(hero.Health, hero.Stats.MaxHealth * 0.6f);
                    // A technique of one beat is over in the step it begins, so the damage shows that it happened.
                    return team.RunTotal > 0f && team.BeatsLeft <= technique.Beats / 2;
                });
                // Waves need a moment to spread.
                float spread = sim.Time + 0.15f;
                yield return PlayUntil(() => sim.Time >= spread);
                yield return Capture("Technique" + technique.Kind);
            }

            party.CopyTo(Profile.Party, 0);
        }

        /// <summary>Tanks, the Shaman, and the abilities that prestige classes bring.</summary>
        private IEnumerator TourClasses()
        {
            var party = (HeroProgress[])Profile.Party.Clone();
            yield return ShowPrestige(HeroClass.Fighter, "TrainingFighter");
            yield return ShowPrestige(HeroClass.Shaman, "TrainingShaman");
            foreach (PrestigeClass prestige in PrestigeClass.All)
            {
                if (prestige.Class == HeroClass.Wizard) continue;
                yield return CaptureAbility(prestige.Class, prestige.Id, "Button-" + prestige.Id);
                yield return WaitForAuto(prestige.Class, "Auto-" + prestige.Id);
            }

            yield return CaptureAbility(HeroClass.Wizard, null, "IceStorm");
            yield return CaptureAuto(HeroClass.Wizard, null, "ArcaneNova");
            yield return CaptureAbility(HeroClass.Wizard, "pyromancer", "Blastnova");
            yield return CaptureAuto(HeroClass.Wizard, "pyromancer", "FlameWave");
            yield return CaptureShot("Fireball");
            yield return CaptureAbility(HeroClass.Wizard, "cryomancer", "Blizzard");
            yield return CaptureAuto(HeroClass.Wizard, "cryomancer", "FrostNova");
            yield return CaptureAbility(HeroClass.Wizard, "archmage", "TimeStop");
            yield return CaptureShot("MagicMissile");
            party.CopyTo(Profile.Party, 0);
            _game.EnterTown();
        }

        /// <summary>The training hall of someone who can take a prestige class.</summary>
        private IEnumerator ShowPrestige(HeroClass heroClass, string label)
        {
            Profile.SetPartyMember(0, heroClass);
            int level = Profile.Party[0].Level;
            Profile.Party[0].Level = HeroLevels.PrestigeLevel + 2;
            // The town opens with the first hero of the party.
            _game.EnterTown();
            _game.Menus.OpenPlace(2);
            yield return new WaitForSecondsRealtime(0.5f);
            yield return Capture(label);
            Profile.Party[0].Level = level;
        }

        /// <param name="prestige">Null for none.</param>
        private IEnumerator CaptureAbility(HeroClass heroClass, string prestige, string label)
        {
            int index = StartAs(heroClass, prestige);
            CombatSim sim = _game.Sim;
            yield return PlayUntil(() => sim.Time >= 4f);
            Hero hero = sim.Heroes[index];
            yield return PlayUntil(() =>
            {
                sim.RequestCast(index);
                return hero.SignatureWait > 0f && hero.LeapTime <= 0f;
            });
            // Rings need a moment to spread.
            float spread = sim.Time + 0.15f;
            yield return PlayUntil(() => sim.Time >= spread);
            yield return Capture(label);
        }

        /// <summary>The ability a hero uses by themselves, soon after it goes off.</summary>
        private IEnumerator CaptureAuto(HeroClass heroClass, string prestige, string label)
        {
            StartAs(heroClass, prestige);
            yield return PlayUntil(() => _game.Sim.Time >= 4f);
            yield return WaitForAuto(heroClass, label);
        }

        /// <summary>The same, in the run that is already going on.</summary>
        private IEnumerator WaitForAuto(HeroClass heroClass, string label)
        {
            CombatSim sim = _game.Sim;
            Hero hero = Array.Find(sim.Heroes, h => h.Class == heroClass);
            bool helps = CombatSim.MomentOf(hero.Stats.Auto) != AutoMoment.EnemiesClose;
            // Some of them wait for someone to be hurt. PlayUntil keeps them just alive then.
            if (helps)
            {
                _leastHealth = 0.2f;
                foreach (Hero ally in sim.Heroes) ally.Health = ally.Stats.MaxHealth * 0.2f;
            }

            // The pictures go on without this one if its moment does not come.
            float patience = sim.Time + hero.Stats.AutoCooldown + 10f;
            yield return PlayUntil(() => sim.Time > patience ||
                                         hero.AutoWait < hero.Stats.AutoCooldown - 0.2f && hero.AutoWait > hero.Stats.AutoCooldown - 0.4f);
            _leastHealth = 0.6f;
            yield return Capture(label);
        }

        /// <summary>The Wizard's shots on their way, in the run that is already going on.</summary>
        private IEnumerator CaptureShot(string label)
        {
            CombatSim sim = _game.Sim;
            int index = Array.FindIndex(sim.Heroes, h => h.Class == HeroClass.Wizard);
            yield return PlayUntil(() =>
            {
                foreach (Projectile shot in sim.Projectiles)
                    if (shot.HeroIndex == index && System.Numerics.Vector2.Distance(shot.Position, sim.Heroes[index].Position) > 2f) return true;
                return false;
            });
            yield return Capture(label);
        }

        /// <summary>Starts a run in which one hero has this prestige class.</summary>
        /// <returns>Their place in the party.</returns>
        private int StartAs(HeroClass heroClass, string prestige)
        {
            Invite(heroClass);
            int index = Array.FindIndex(Profile.Party, h => h.Type == heroClass);
            string before = Profile.Party[index].Prestige;
            Profile.Party[index].Prestige = prestige;
            _game.StartRun();
            Profile.Party[index].Prestige = before;
            _game.Sim.FillRoom = true;
            _game.Sim.AutoCast = false;
            NoMoreLevels(_game.Sim);
            return index;
        }

        /// <summary>Without this, the cards could cover an ability just when its picture is taken.</summary>
        private static void NoMoreLevels(CombatSim sim)
        {
            // Half of what fits, because later levels add to it.
            sim.Config.FirstLevelExperience = int.MaxValue / 2;
        }

        /// <summary>Makes room for a class that is not in the party yet, without sending its partners home.</summary>
        private void Invite(HeroClass heroClass, params HeroClass[] partners)
        {
            if (Array.Exists(Profile.Party, h => h.Type == heroClass)) return;
            Profile.SetPartyMember(Array.FindIndex(Profile.Party, h => !partners.Contains(h.Type)), heroClass);
        }

        /// <summary>Both heroes are one card short, so the first cards on offer complete the technique.</summary>
        private IEnumerator LearnFromCards(Technique technique, string label)
        {
            CombatSim sim = _game.Sim;
            Array.Find(sim.Heroes, h => h.Class == technique.First.Class).Upgrades[technique.First] = Technique.Mastery;
            Array.Find(sim.Heroes, h => h.Class == technique.Second.Class).Upgrades[technique.Second] = Technique.Mastery - 1;
            _takesCards = false;
            yield return PlayUntil(() => sim.IsChoosing);
            yield return new WaitForSecondsRealtime(1f);
            yield return Capture("TechniqueCard" + label);
            for (int i = 0; i < sim.Choices.Count; i++)
            {
                if (sim.Choices[i].Upgrade != technique.Second) continue;
                _game.ChooseUpgrade(i);
                break;
            }

            _takesCards = true;
            yield return new WaitForSecondsRealtime(1f);
            yield return Capture("TechniqueLearned" + label);
            _game.StopCelebrating();
        }

        /// <summary>The hallways of every dungeon, a side room and the boss.</summary>
        private IEnumerator TourDungeons()
        {
            _touring = _explores = true;
            Dungeon first = Profile.ChosenDungeon;
            int start = Profile.Data.ChosenDepth;
            for (int i = 0; i < Dungeon.All.Count; i++)
            {
                Profile.ChooseDungeon(Dungeon.All[i]);
                Profile.ChangeDepth(Dungeon.All.Count + 1 + i - Profile.Data.ChosenDepth);
                yield return StartWithPuzzle((PuzzleKind)(i % PuzzleKinds));
                CombatSim sim = _game.Sim;
                sim.AutoCast = true;
                // Champions are rare in play, but the demo has to show them.
                sim.Config.ChampionChance = 0.4f;
                sim.Config.BossSeconds = i == 0 ? LongExploreSeconds : ExploreSeconds;
                yield return ExploreMap(sim, i == 0);
                float captureAt = sim.Config.BossSeconds + 8f;
                yield return PlayUntil(() => sim.Time >= captureAt && (HasWarning(sim) || sim.Time >= captureAt + 8f));
                yield return Capture("Dungeon" + sim.Config.Dungeon.Kind);
                yield return CaptureCharges(sim);
            }

            Profile.ChooseDungeon(first);
            Profile.ChangeDepth(start - Profile.Data.ChosenDepth);
            _touring = _explores = false;
        }

        /// <summary>The lane of a boss that is about to charge, and of a boar where there are any. Skips what doesn't come soon.</summary>
        private IEnumerator CaptureCharges(CombatSim sim)
        {
            bool BossAims() => sim.BossAction == BossAction.WarnCharge && ToBoss(sim).magnitude < 5f;
            _meetsBoss = true;
            float limit = sim.Time + 15f;
            yield return PlayUntil(() => sim.Time >= limit || BossAims());
            if (BossAims())
            {
                float middle = sim.Time + sim.Config.BossWarningSeconds * 0.5f;
                yield return PlayUntil(() => sim.Time >= middle);
                yield return Capture("Charge" + sim.Config.Dungeon.Kind);
            }

            _meetsBoss = false;
            bool IsAiming(Enemy enemy) => enemy.Type == EnemyType.Boar && enemy.Action == EnemyAction.WindUp && enemy.ActionTime < sim.Config.WindUpSeconds * 0.5f;
            bool BoarAims() => ToEnemy(sim, IsAiming).magnitude is > 0f and < 5f;
            if (ToEnemy(sim, e => e.Type == EnemyType.Boar) == Vector2.zero) yield break;
            limit = sim.Time + 15f;
            yield return PlayUntil(() => sim.Time >= limit || BoarAims());
            if (BoarAims()) yield return Capture("ChargeBoar");
        }

        /// <summary>Puzzles are random, so this starts over until the right one comes, and every kind is seen in every demo.</summary>
        private IEnumerator StartWithPuzzle(PuzzleKind kind)
        {
            // A map drawn by hand always has the same puzzle.
            if (Profile.Data.ChosenDepth % DesignedMap.Stage == 0) Profile.ChangeDepth(-1);
            for (int i = 0; i < 200; i++)
            {
                _game.StartRun();
                // A Torn Map would show a secret passage before anyone stands at its wall.
                foreach (Hero hero in _game.Sim.Heroes) hero.Stats.TornMap = 0f;
                if (_game.Sim.Puzzle?.Kind == kind) yield break;
                // The next one needs another seed, which is the time.
                yield return new WaitForSecondsRealtime(0.02f);
            }

            Debug.LogWarning($"DEMO found no dungeon with this puzzle: {kind}");
        }

        /// <param name="seesDoors">Also shows the key, the locked door and a secret passage, which look the same everywhere.</param>
        private IEnumerator ExploreMap(CombatSim sim, bool seesDoors)
        {
            string kind = sim.Config.Dungeon.Kind.ToString();
            // First, because a horde in tow would crowd the picture.
            if (seesDoors) yield return ShowSleepers(sim);
            Trap trap = sim.Traps[0];
            // Before anyone stands on it, so its plate can be seen.
            yield return WalkTo(trap.Position, () => trap.IsFound && DistanceTo(sim, trap.Position) < 3.2f || trap.Warning > 0f);
            yield return Capture("Trap" + kind);
            foreach (MapRoom room in sim.Map.Rooms)
            {
                if (room.Kind != RoomKind.Chamber) continue;
                System.Numerics.Vector2 middle = room.Middle;
                yield return WalkTo(middle, () => DistanceTo(sim, middle) < 2f);
                yield return Capture("Chamber" + kind);
                break;
            }

            yield return ShowPuzzle(sim, kind);
            if (sim.SpringPosition is System.Numerics.Vector2 spring)
            {
                yield return WalkTo(spring, () => DistanceTo(sim, spring) < 2.5f);
                yield return Capture("Spring" + kind);
            }

            if (!seesDoors) yield break;
            yield return ShowGate(sim);
            yield return WalkTo(sim.KeyPosition, () => DistanceTo(sim, sim.KeyPosition) < 3f || sim.HasKey);
            yield return Capture("Key");
            bool hasSecret = false;
            foreach (MapDoor door in sim.Map.Doors)
            {
                // The other end of a passage is found together with the first, and would show it open already.
                if (door.IsSecret && (hasSecret || door.IsFound)) continue;
                System.Numerics.Vector2 front = MapInfo.InFrontOf(door, sim);
                if (door.IsOpen || float.IsInfinity(sim.WalkTo(front))) continue;
                hasSecret |= door.IsSecret;
                if (door.IsSecret)
                {
                    // Nothing gives it away from here.
                    yield return WalkTo(front, () => DistanceTo(sim, door.Position) < 5f || door.IsFound);
                    if (!door.IsFound) yield return Capture("SecretWall");
                }

                // A crack shows only for a moment before the wall gives way.
                yield return WalkTo(front, () => door.IsFound && (door.IsSecret || DistanceTo(sim, door.Position) < 5f) || door.IsOpen);
                yield return Capture(door.IsSecret ? "SecretDoor" : "LockedDoor");
                yield return WalkTo(front, () => door.IsOpen);
                float shown = sim.Time + 0.5f;
                yield return PlayUntil(() => sim.Time >= shown);
                yield return Capture(door.IsSecret ? "SecretPassage" : "Treasury");
            }
        }

        /// <summary>The puzzle of the floor when it is found, and then a riddle with its answers on screen or a tune that plays.</summary>
        private IEnumerator ShowPuzzle(CombatSim sim, string kind)
        {
            Puzzle puzzle = sim.Puzzle;
            if (puzzle == null) yield break;
            if (puzzle is PlatePuzzle plates) sim.Formation = plates.Figure;
            _takesCards = false;
            float start = sim.Time;
            yield return WalkTo(puzzle.Position, () =>
            {
                // Upgrade cards may come on the way.
                if (sim.IsChoosing && sim.Question == null) TakeFirstCard();
                return sim.Question != null || puzzle.IsOver || sim.Time > start + 30f || DistanceTo(sim, puzzle.Position) < 1f;
            });
            _takesCards = true;
            // Otherwise the party would walk in circles again before the picture.
            _spot = puzzle.Position;
            float end = sim.Time + 1f;
            // A menu needs a moment to open, and the clock of the run stands still behind it.
            if (sim.Question != null) yield return new WaitForSecondsRealtime(1f);
            else yield return PlayUntil(() => sim.Time >= end);
            _spot = null;
            yield return Capture("Puzzle" + kind + puzzle.Kind);
            if (sim.Question == null) yield break;
            yield return ShowLongRiddles(sim);
            _game.ChooseUpgrade(sim.Question.Answers.Count);
        }

        /// <summary>
        /// The longest riddle in small and in large type, to see whether they fit. Play has no way to ask for one, so
        /// this reaches into the puzzle, and puts back what it found.
        /// </summary>
        private IEnumerator ShowLongRiddles(CombatSim sim)
        {
            const BindingFlags hidden = BindingFlags.Static | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            // The menu uses large type up to this many letters.
            const int largeType = 130;
            RiddlePuzzle puzzle = sim.Question;
            MethodInfo choose = typeof(Riddle).GetMethod("Choose", hidden);
            PropertyInfo asked = typeof(RiddlePuzzle).GetProperty(nameof(RiddlePuzzle.Riddle), hidden);
            if (choose == null || asked == null || !(puzzle.Answers is List<string> answers) || !(puzzle.RuledOut is List<(int Hero, string Answer)> ruledOut))
            {
                Debug.LogWarning("DEMO cannot show the longest riddles");
                yield break;
            }

            var random = new SimRandom(7);
            var heard = new List<string>();
            Riddle small = null, large = null;
            for (int i = 0; i < 1000; i++)
            {
                var riddle = (Riddle)choose.Invoke(null, new object[] { sim, heard, random });
                int length = riddle.Question.Length;
                if (length > largeType && length > (small?.Question.Length ?? 0)) small = riddle;
                if (length <= largeType && length > (large?.Question.Length ?? 0)) large = riddle;
            }

            (Riddle riddle, string[] answers, (int, string)[] ruledOut) before = (puzzle.Riddle, answers.ToArray(), ruledOut.ToArray());
            foreach ((Riddle riddle, string label) in new[] { (small, "RiddleLongest"), (large, "RiddleLargeType") })
            {
                if (riddle == null) continue;
                asked.SetValue(puzzle, riddle);
                answers.Clear();
                answers.AddRange(riddle.Wrong);
                answers.Add(riddle.Answer);
                ruledOut.Clear();
                if (label == "RiddleLongest")
                {
                    // With what two heroes know, there is the most to read.
                    ruledOut.Add((0, riddle.Wrong[0]));
                    ruledOut.Add((2, riddle.Wrong[1]));
                    answers.RemoveRange(0, 2);
                }

                // The game opens it again at once, with the new words.
                _game.Menus.Close();
                yield return new WaitForSecondsRealtime(1f);
                yield return Capture(label);
            }

            asked.SetValue(puzzle, before.riddle);
            answers.Clear();
            answers.AddRange(before.answers);
            ruledOut.Clear();
            ruledOut.AddRange(before.ruledOut);
        }

        /// <summary>The monsters around the key. They sleep deeper than in play, so the party can stand among them, away from the buttons.</summary>
        private IEnumerator ShowSleepers(CombatSim sim)
        {
            bool AnyAsleep()
            {
                foreach (Enemy enemy in sim.Enemies)
                    if (enemy.IsAsleep) return true;
                return false;
            }

            Action openFire = HoldFire(sim);
            float wakeDistance = sim.Config.WakeDistance;
            sim.Config.WakeDistance = 0f;
            yield return WalkTo(sim.KeyPosition, () => DistanceTo(sim, sim.KeyPosition) < 3f || sim.HasKey);
            if (AnyAsleep()) yield return Capture("Sleepers");
            else Debug.LogWarning("DEMO found no sleeping monsters");
            sim.Config.WakeDistance = wakeDistance;
            openFire();
        }

        /// <summary>Walks through the nearest gate with a horde in tow, back and forth until it falls.</summary>
        private IEnumerator ShowGate(CombatSim sim)
        {
            MapGate gate = null;
            float best = float.MaxValue;
            foreach (MapGate other in sim.Map.Gates)
            {
                float distance = sim.WalkTo(other.Position);
                if (other.IsBroken || distance >= best) continue;
                best = distance;
                gate = other;
            }

            if (gate == null) yield break;
            // Nobody would be left to follow.
            Action openFire = HoldFire(sim);
            System.Numerics.Vector2 axis = gate.IsSideways ? System.Numerics.Vector2.UnitX : System.Numerics.Vector2.UnitY;
            for (int i = 0; i < 8 && !gate.IsShut; i++)
            {
                System.Numerics.Vector2 side = gate.Position + axis * (i % 2 == 0 ? -4f : 4f);
                yield return WalkTo(side, () => gate.IsShut || DistanceTo(sim, side) < 1f);
            }

            // Until the horde stands at the bars.
            float shown = sim.Time + 0.6f;
            yield return PlayUntil(() => sim.Time >= shown);
            if (gate.IsShut) yield return Capture("GateFalls");
            else Debug.LogWarning("DEMO the gate did not fall");
            openFire();
        }

        /// <returns>Lets the party fight again.</returns>
        private static Action HoldFire(CombatSim sim)
        {
            var held = Array.ConvertAll(sim.Heroes, h => (h.Stats.Range, h.Stats.ThrowRange, h.Stats.Auto));
            bool autoCast = sim.AutoCast;
            sim.AutoCast = false;
            foreach (Hero hero in sim.Heroes) (hero.Stats.Range, hero.Stats.ThrowRange, hero.Stats.Auto) = (-10f, -10f, AutoAbility.None);
            return () =>
            {
                sim.AutoCast = autoCast;
                for (int i = 0; i < held.Length; i++)
                    (sim.Heroes[i].Stats.Range, sim.Heroes[i].Stats.ThrowRange, sim.Heroes[i].Stats.Auto) = held[i];
            };
        }

        /// <summary>Gives up after a while, because a boss or a crowd can stand in the way.</summary>
        private IEnumerator WalkTo(System.Numerics.Vector2 spot, Func<bool> done)
        {
            _spot = spot;
            float limit = _game.Sim.Time + 20f;
            // Upgrade cards would cover the picture that comes next.
            yield return PlayUntil(() => (_game.Sim.Time >= limit || done()) && !(_takesCards && _game.Sim.IsChoosing));
            _spot = null;
        }

        /// <summary>The largest crowd that loot can draw, before the boss and on the way out, and how long its frames take.</summary>
        private IEnumerator TourHaul()
        {
            _touring = true;
            CombatSim sim = StartWithWeakBoss();
            SimConfig config = sim.Config;
            // As if the party had carried this much since the start. It gets the crowd of the last wave, and survives it.
            config.SmallHaul = -config.HaulPerLevel * config.MaxHaulLevel;
            config.FirstWaveSpawnsPerSecond += config.SpawnsPerSecondPerWave * 8f;
            config.EnemyDamageScale = 0.05f;
            // This party would kill them as fast as they come. Its boss still falls to one hit.
            config.EnemyHealthScale *= 200f;
            config.BossHealthScale /= 200f;
            // Long enough on the run to measure it.
            config.EscapeSeconds = 60f;
            config.GateReach = 0f;
            NoMoreLevels(sim);
            yield return PlayUntil(() => sim.HaulLevel > 0);
            float told = sim.Time + 1f;
            yield return PlayUntil(() => sim.Time >= told);
            yield return Capture("CrowdNews");
            yield return PlayUntil(() => sim.Time >= config.BossSeconds - 0.5f);
            yield return Capture("Crowd");
            _escapes = true;
            yield return PlayUntil(() => sim.IsEscaping);
            yield return MeasureFrames($"loot draws {sim.Crowd:P0} more, ");
            yield return Capture("CrowdEscape");
            if (sim.EnemyCount < 100) Debug.LogWarning($"DEMO only {sim.EnemyCount} enemies in the largest crowd");
            _escapes = _touring = false;
        }

        /// <summary>The escape, the gate, the floor below it, and who comes for those who stay too long.</summary>
        private IEnumerator TourEnding()
        {
            _touring = true;
            CombatSim sim = StartWithWeakBoss();
            yield return PlayUntil(() => sim.Time >= sim.Config.BossSeconds - 2f);
            // One hit would end this boss before the picture, so the party holds its fire.
            float[] ranges = Array.ConvertAll(sim.Heroes, h => h.Stats.Range);
            sim.AutoCast = false;
            foreach (Hero hero in sim.Heroes) hero.Stats.Range = -10f;
            yield return PlayUntil(() => sim.BossHealth >= 0f);
            float arrived = sim.Time + 0.2f;
            yield return PlayUntil(() => sim.Time >= arrived);
            yield return Capture("BossArrives");
            for (int i = 0; i < ranges.Length; i++) sim.Heroes[i].Stats.Range = ranges[i];
            sim.AutoCast = true;
            yield return PlayUntil(() => sim.IsEscaping);
            float started = sim.Time + 0.4f;
            yield return PlayUntil(() => sim.Time >= started);
            yield return Capture("BossFalls");
            _escapes = true;
            yield return PlayUntil(() => sim.Hoard.Count <= sim.Config.HoardPiles / 2);
            yield return Capture("Escape");
            yield return PlayUntil(() => sim.AtGate || !sim.IsChoosing && DistanceTo(sim, sim.GatePosition) < 3f);
            yield return Capture("GateInSight");
            yield return PlayUntil(() => sim.AtGate);
            yield return new WaitForSecondsRealtime(1f);
            yield return Capture("Gate");
            _escapes = false;
            _game.GoDeeper();
            float below = sim.Time + 2.5f;
            yield return PlayUntil(() => sim.Time >= below);
            yield return Capture("FloorBelow");

            sim = StartWithWeakBoss();
            sim.Config.EscapeSeconds = 2f;
            // Walking into the gate by accident would stop the clock.
            sim.Config.GateReach = 0f;
            // Nothing may cover it: no falling stones and no spells. The party stands still until it is there.
            sim.Config.EscapeDangerSeconds = 60f;
            yield return PlayUntil(() => sim.WardenCame);
            sim.AutoCast = false;
            foreach (Hero hero in sim.Heroes) hero.Stats.Range = -10f;
            _heading = Vector2.zero;
            // Still far away, and the bar warns of its touch only while that kills.
            float seen = sim.Time + 0.5f;
            yield return PlayUntil(() => sim.Time >= seen && !sim.IsChoosing);
            yield return Capture("GravewardenComes");
            // Its touch would leave nobody to look at.
            sim.Config.WardenTouchKills = false;
            float limit = sim.Time + 15f;
            yield return PlayUntil(() => sim.Time >= limit || !sim.IsChoosing && WardenRaisesScythe(sim));
            yield return Capture("Gravewarden");
            _heading = null;
            _touring = false;
        }

        /// <summary>Every surprise at its most telling moment.</summary>
        private IEnumerator TourSurprises()
        {
            CombatSim sim = StartSurprise(SurpriseKind.TreasureGoblin);
            // The goblin has to live long enough for the picture.
            sim.Config.Goblin.Health = 100000f;
            yield return PlayUntil(() => sim.GoblinFlees);
            _chasesGoblin = true;
            float limit = sim.Time + 8f;
            yield return PlayUntil(() => sim.Time >= limit || sim.GoblinTime < 14f && ToEnemy(sim, IsGoblin).magnitude < 3.5f);
            yield return Capture("Goblin");
            _chasesGoblin = false;

            sim = StartSurprise(SurpriseKind.RestlessSouls);
            // The dead only leave souls for a while, so everyone has to, and the picture may not wait for more after that.
            sim.Config.SoulChance = 1f;
            yield return PlayUntil(() => sim.Souls.Count >= 7 || sim.Time >= sim.Config.SoulSeconds);
            yield return Capture("Souls");

            Invite(HeroClass.Paladin);
            sim = StartSurprise(SurpriseKind.CrackedWall);
            yield return PlayUntil(() => sim.CrackedWall != null);
            _goal = sim.CrackedWall;
            yield return PlayUntil(() => sim.CrackedWall.Progress >= 0.5f);
            yield return Capture("CrackedWall");
            yield return PlayUntil(() => sim.VaultIsOpen);
            _goal = sim.Chests[0];
            yield return PlayUntil(() => sim.Chests[0].Progress >= 0.5f);
            yield return Capture("Vault");
            yield return PlayUntil(() => sim.VaultIsFalling && sim.Hazards.Length > 0);
            yield return Capture("VaultFalling");
            _goal = null;

            // The same wall, with nobody who can break it.
            sim = StartWithoutStrength();
            yield return PlayUntil(() => sim.CrackedWall != null);
            _goal = sim.CrackedWall;
            yield return PlayUntil(() => sim.WallIsTooSolid);
            float refused = sim.Time + 0.8f;
            yield return PlayUntil(() => sim.Time >= refused);
            yield return Capture("CrackedWallTooSolid");
            _goal = null;

            sim = StartSurprise(SurpriseKind.LightsOut);
            yield return PlayUntil(() => sim.IsDark && sim.LightRadius < 5f);
            yield return Capture("Darkness");
            yield return PlayUntil(() => sim.LightRadius < 3f);
            yield return Capture("DarknessLow");

            sim = StartSurprise(SurpriseKind.WakingDungeon);
            // Champions come from far away, and must not die before they are on screen.
            sim.Config.ChampionHealth = 1000f;
            yield return PlayUntil(() => sim.TimesWoken > 0);
            limit = sim.Time + 15f;
            yield return PlayUntil(() => sim.Time >= limit || ToEnemy(sim, e => e.CarriesTreasure).magnitude is > 0f and < 4f);
            yield return Capture("WokenChampion");
        }

        /// <summary>A trapped chest while the party disarms it, and a mimic that has just woken up.</summary>
        private IEnumerator TourChests()
        {
            foreach (ChestSecret secret in new[] { ChestSecret.Trap, ChestSecret.Mimic })
            {
                _chestSecret = secret;
                // This one waits for enough kills, so it stays out of the picture.
                CombatSim sim = StartSurprise(SurpriseKind.WakingDungeon);
                _chestSecret = ChestSecret.None;
                sim.Config.KillsToWake = 10000;
                sim.Config.Mimic.Health = 100000f;
                yield return PlayUntil(() => sim.Chests.Count > 0);
                Chest chest = sim.Chests[0];
                _goal = chest;
                float limit = sim.Time + 30f;
                yield return PlayUntil(() => sim.Time >= limit || (secret == ChestSecret.Trap ? chest.DisarmProgress >= 0.5f : chest.IsAwake));
                // Every hit makes a monster flash red, and the mimic should be seen in its own colours.
                if (secret == ChestSecret.Mimic) HoldFire(sim);
                float shown = sim.Time + (secret == ChestSecret.Mimic ? sim.Config.WindUpSeconds + 0.35f : 0f);
                yield return PlayUntil(() => sim.Time >= shown);
                yield return Capture(secret == ChestSecret.Trap ? "TrappedChest" : "Mimic");
                _goal = null;
            }
        }

        private CombatSim StartSurprise(SurpriseKind kind)
        {
            _surprise = kind;
            _game.StartRun();
            _surprise = null;
            _game.Sim.AutoCast = true;
            return _game.Sim;
        }

        /// <summary>A cracked wall, and four heroes who can only look at it.</summary>
        private CombatSim StartWithoutStrength()
        {
            var party = (HeroProgress[])Profile.Party.Clone();
            HeroClass[] weak = { HeroClass.Ranger, HeroClass.Wizard, HeroClass.Cleric, HeroClass.Rogue };
            foreach (HeroClass heroClass in weak) Invite(heroClass, weak);
            Race[] races = Array.ConvertAll(Profile.Party, h => h.People);
            foreach (HeroProgress hero in Profile.Party)
                if (hero.People == Race.Dwarf) hero.People = Race.Human;
            CombatSim sim = StartSurprise(SurpriseKind.CrackedWall);
            for (int i = 0; i < party.Length; i++) (Profile.Party[i].People, Profile.Party[i]) = (races[i], party[i]);
            return sim;
        }

        private static bool IsGoblin(Enemy enemy) => enemy.Type == EnemyType.Goblin;

        /// <summary>From the party to the first enemy that fits, or zero.</summary>
        private static Vector2 ToEnemy(CombatSim sim, Predicate<Enemy> fits)
        {
            foreach (Enemy enemy in sim.Enemies)
                if (fits(enemy)) return enemy.Position.ToUnity() - sim.PartyPosition.ToUnity();
            return Vector2.zero;
        }

        /// <summary>The results of a run that has everything to report: six techniques, a blessing, curses and a hoard.</summary>
        private IEnumerator TourVictory()
        {
            _touring = true;
            CombatSim sim = StartWithWeakBoss();
            // Not before the picture below, or the party could charge them by accident.
            sim.Config.Shrines = new[]
            {
                new ShrineStats { Kind = ShrineKind.Altar, AppearsAt = 5f, ChargeSeconds = 0.5f },
                new ShrineStats { Kind = ShrineKind.Idol, AppearsAt = 6f, ChargeSeconds = 0.5f }
            };
            // Leaves time to walk to both before the boss sends the idol to sleep.
            sim.Config.BossSeconds = 40f;
            foreach (Technique technique in Technique.All)
                if (Array.Exists(sim.Heroes, h => h.Class == technique.First.Class) && Array.Exists(sim.Heroes, h => h.Class == technique.Second.Class))
                    sim.Learn(technique);
            yield return PlayUntil(() => sim.Time >= 4f && !sim.IsChoosing);
            yield return Capture("SixTechniques");

            for (int i = 0; i < sim.Config.Shrines.Length; i++)
            {
                yield return PlayUntil(() => sim.Shrines.Count > i);
                _goal = sim.Shrines.FirstOrDefault(s => !s.IsOpen) ?? sim.Shrines[i];
                yield return WaitForOffer(sim);
                // The first blessing, and the greediest bargain. The party may pass the idol on its way to the altar.
                if (sim.Offer != null) _game.ChooseUpgrade(sim.Offer.Kind == ShrineKind.Altar ? 0 : sim.Config.Bargains.Length);
                _takesCards = true;
                _goal = null;
            }

            yield return PlayUntil(() => sim.IsEscaping);
            _escapes = true;
            yield return PlayUntil(() => sim.AtGate);
            _escapes = false;
            sim.Leave();
            yield return new WaitForSecondsRealtime(1.5f);
            yield return Capture("Victory");
            _touring = false;
        }

        private static float DistanceTo(CombatSim sim, System.Numerics.Vector2 point) =>
            System.Numerics.Vector2.Distance(sim.PartyPosition, point);

        private static bool WardenRaisesScythe(CombatSim sim)
        {
            foreach (Enemy enemy in sim.Enemies)
                if (enemy.Type == EnemyType.Gravewarden) return enemy.Action == EnemyAction.WindUp && enemy.ActionTime < sim.Config.WardenCleaveWarning * 0.4f;
            return false;
        }

        private CombatSim StartWithWeakBoss()
        {
            _game.StartRun();
            _game.Sim.AutoCast = true;
            _game.Sim.Config.Boss.Health = 1f;
            // The call for help would replace the news about the next floor.
            _game.Sim.Config.Captive = null;
            return _game.Sim;
        }

        private static Vector2 ToHoardOrGate(CombatSim sim)
        {
            System.Numerics.Vector2 goal = sim.GatePosition;
            // Leaves some of it lying around, for the picture.
            if (sim.Hoard.Count > sim.Config.HoardPiles / 2)
                foreach (System.Numerics.Vector2 pile in sim.Hoard)
                    if (goal == sim.GatePosition || System.Numerics.Vector2.Distance(pile, sim.PartyPosition) <
                        System.Numerics.Vector2.Distance(goal, sim.PartyPosition)) goal = pile;
            return (goal - sim.PartyPosition).ToUnity().normalized;
        }

        /// <summary>True while a patch of floor is about halfway through its warning.</summary>
        private static bool HasWarning(CombatSim sim)
        {
            foreach (Hazard hazard in sim.Hazards)
                if (hazard.Warning > 0f && hazard.Warning < hazard.WarningSeconds * 0.6f) return true;
            return false;
        }

        private IEnumerator CaptureBoss(BossAction warning)
        {
            _meetsBoss = true;
            yield return PlayUntil(() => _game.Sim.BossAction == warning && ToBoss(_game.Sim).magnitude < 4.5f);
            float middle = _game.Sim.Time + _game.Sim.Config.BossWarningSeconds * 0.5f;
            yield return PlayUntil(() => _game.Sim.Time >= middle);
            yield return Capture(warning == BossAction.WarnBurst ? "BossBurst" : "BossCharge");
            _meetsBoss = false;
        }

        /// <summary>The party at full speed, and the button while it recharges. The log says whether they really were faster.</summary>
        private IEnumerator CaptureScoot(CombatSim sim)
        {
            sim.RequestScoot();
            float limit = sim.Time + 2f;
            yield return PlayUntil(() => sim.IsScooting || sim.Time >= limit);
            float start = sim.Time, middle = start + sim.Config.ScootSeconds * 0.5f, fastest = 0f;
            yield return PlayUntil(() =>
            {
                fastest = Mathf.Max(fastest, System.Numerics.Vector2.Distance(sim.PartyPosition, sim.PreviousPartyPosition) / CombatSim.StepSeconds);
                return sim.Time >= middle;
            });
            yield return Capture("Scoot");
            if (sim.Scoots == 1 && fastest > sim.Config.PartySpeed * 1.4f) Debug.Log($"DEMO scoot works, {fastest:0.0} instead of {sim.Config.PartySpeed:0.0} units a second");
            else Debug.LogError($"DEMO scoot does not work: {sim.Scoots} scoots, {fastest:0.0} units a second");
            float recharging = start + 5f;
            yield return PlayUntil(() => sim.Time >= recharging);
            yield return Capture("ScootWait");
        }

        /// <summary>The second part of a boss fight, with one move out of the five dungeons.</summary>
        private IEnumerator CaptureLastMove(BossMove move, string shot)
        {
            CombatSim sim = _game.Sim;
            sim.Config.BossChangesBelow = 2f;
            sim.Config.BossLastMoves = new[] { move };
            _meetsBoss = true;
            if (!sim.BossHasChanged)
            {
                yield return PlayUntil(() => sim.BossHasChanged);
                yield return Capture("BossChanges");
            }

            bool Shows() => move == BossMove.Rings ? sim.Hazards.Length > 20
                : ToEnemy(sim, e => e.Type == (move == BossMove.Eggs ? EnemyType.Egg : EnemyType.SoulLantern)) != Vector2.zero;
            float latest = sim.Time + 20f;
            yield return PlayUntil(() => Shows() || sim.Time > latest);
            float middle = sim.Time + sim.Config.BossWarningSeconds * 0.5f;
            yield return PlayUntil(() => sim.Time >= middle);
            yield return Capture(shot);
            _meetsBoss = false;
        }

        /// <summary>From the party to the boss, or zero before it arrives.</summary>
        private static Vector2 ToBoss(CombatSim sim) => ToEnemy(sim, e => e.Type == EnemyType.Boss);

        /// <summary>Walks to a chest that is still locked and shows it half unlocked, then what was inside.</summary>
        private IEnumerator CaptureChest()
        {
            CombatSim sim = _game.Sim;
            yield return PlayUntil(() => LockedChest(sim) != null);
            Chest chest = LockedChest(sim);
            _goal = chest;
            yield return PlayUntil(() => chest.Progress >= 0.5f);
            yield return Capture("Chest");
            yield return PlayUntil(() => chest.IsOpen);
            float shown = sim.Time + 0.5f;
            yield return PlayUntil(() => sim.Time >= shown);
            yield return Capture("ChestOpen");
            _goal = null;
        }

        /// <summary>Shows a captive behind bars, and then on the way out.</summary>
        private IEnumerator CaptureCage()
        {
            CombatSim sim = _game.Sim;
            yield return PlayUntil(() => sim.Cage != null);
            _goal = sim.Cage;
            // A Knock can work on it from afar, before it is well in the picture.
            yield return PlayUntil(() => sim.Cage.IsOpen || sim.Cage.Progress >= 0.5f && DistanceTo(sim, sim.Cage.Position) < 4f);
            yield return Capture("Cage");
            yield return PlayUntil(() => sim.Cage.IsOpen);
            float shown = sim.Time + 0.5f;
            yield return PlayUntil(() => sim.Time >= shown);
            yield return Capture("CageOpen");
            _goal = null;
        }

        /// <summary>Shows a shrine while it charges, and then the cards with its offer.</summary>
        private IEnumerator CaptureShrine(int index, string label)
        {
            CombatSim sim = _game.Sim;
            yield return PlayUntil(() => sim.Shrines.Count > index);
            float announced = sim.Time + 0.5f;
            yield return PlayUntil(() => sim.Time >= announced);
            yield return Capture(label + "Appears");
            Shrine shrine = sim.Shrines[index];
            _goal = shrine;
            yield return PlayUntil(() => shrine.Progress >= 0.5f);
            yield return Capture(label);
            yield return WaitForOffer(sim);
            yield return new WaitForSecondsRealtime(1f);
            yield return Capture(label + "Cards");
            if (sim.Offer != null) yield return CheckCards(label + "Cards", label + "CardPointedAt");
            _takesCards = true;
            _goal = null;
        }

        /// <summary>Plays on until the shrine the party walks to makes its offer, and leaves the cards on screen.</summary>
        private IEnumerator WaitForOffer(CombatSim sim)
        {
            _takesCards = false;
            // An upgrade may come first, and its cards have to go before the shrine can charge.
            while (!sim.IsOver && sim.Offer == null && !_goal.IsOpen)
            {
                yield return PlayUntil(() => sim.IsChoosing || _goal.IsOpen);
                if (sim.Offer == null && sim.IsChoosing) TakeFirstCard();
            }
        }

        private static Chest LockedChest(CombatSim sim)
        {
            foreach (Chest chest in sim.Chests)
                if (!chest.IsOpen) return chest;
            return null;
        }

        /// <summary>Walks in circles, keeps the party alive and takes the first card every time.</summary>
        private IEnumerator PlayUntil(Func<bool> done)
        {
            CombatSim sim = _game.Sim;
            // The clock stops when a run ends, so nothing that waits for it would ever come. This is checked first
            // because what a shot waits for, such as a chest, may never have appeared.
            while (!sim.IsOver && !done())
            {
                Move = new Vector2(Mathf.Cos(sim.Time * 0.8f), Mathf.Sin(sim.Time * 0.8f));
                if (_heading.HasValue) Move = _heading.Value;
                if (_meetsBoss)
                {
                    Vector2 toBoss = ToBoss(sim);
                    Move = toBoss.magnitude > 3f ? toBoss.normalized : Vector2.zero;
                }

                if (_chasesGoblin) Move = ToEnemy(sim, IsGoblin).normalized;
                if (_escapes && sim.IsEscaping) Move = ToHoardOrGate(sim);

                if (_spot.HasValue)
                    Move = DistanceTo(sim, _spot.Value) > 0.5f ? (sim.WayTo(_spot.Value) - sim.PartyPosition).ToUnity().normalized : Vector2.zero;

                if (_goal != null)
                {
                    Vector2 toGoal = _goal.Position.ToUnity() - sim.PartyPosition.ToUnity();
                    Move = toGoal.magnitude > 1.5f ? toGoal.normalized : Vector2.zero;
                }

                // Standing in a corner is deadly, so there the heroes stay at full health.
                float health = _heading.HasValue ? 1f : _leastHealth;
                foreach (Hero hero in sim.Heroes)
                    if (!hero.IsDown) hero.Health = Mathf.Max(hero.Health, hero.Stats.MaxHealth * health);

                if (sim.IsChoosing && _takesCards)
                {
                    if (!_shownCards && sim.Offer == null && sim.Question == null)
                    {
                        _shownCards = true;
                        yield return new WaitForSecondsRealtime(1f);
                        yield return Capture("Upgrades");
                        yield return CheckCards("Cards", "CardPointedAt");
                    }

                    if (!_shownReroll && sim.CanReroll && sim.RerollCost >= 10f)
                    {
                        _shownReroll = true;
                        yield return CheckReroll(sim);
                    }

                    TakeFirstCard();
                }

                yield return null;
            }

            if (sim.IsOver) Debug.LogWarning("DEMO the run ended early, so the next pictures show its end");
        }

        private void TakeFirstCard()
        {
            _game.ChooseUpgrade(0);
            // Nobody is here to read about a new technique.
            _game.StopCelebrating();
        }

        /// <summary>Switches a genre and a song off for a picture. The demo doesn't save it.</summary>
        private IEnumerator TourSongSwitches()
        {
            Playlist playlist = _game.Music.Playlist;
            Playlist.Song song = playlist.Songs[playlist.Songs.Count - 1];
            string genre = playlist.Current?.Genre ?? playlist.Genres[0];
            if (genre == song.Genre) genre = playlist.Genres[0];
            _game.Music.Switch(genre);
            _game.Music.Switch(song);
            yield return new WaitForSecondsRealtime(1.5f);
            yield return Capture("MusicSwitches");
            bool isRight = playlist.Current != null && playlist.IsOn(playlist.Current);
            Debug.Log($"Music switches: {genre} and {song.Title} are off, {playlist.Current?.Title} plays, {(isRight ? "right" : "WRONG")}.");
            _game.Music.SwitchAll();
        }

        /// <summary>The demo is silent, so the log has to say whether the build holds every song.</summary>
        private static void CheckSongs()
        {
            var playlist = new Playlist(Resources.Load<TextAsset>("Music/songs").text, 0);
            int found = playlist.Songs.Count(song => Resources.Load<AudioClip>(song.Path) != null);
            Debug.Log($"Songs: {found} of {playlist.Songs.Count} found.");
        }

        private static void CheckSounds()
        {
            string[] missing = Enum.GetNames(typeof(SoundKind)).Skip(1)
                .Except(Resources.LoadAll<AudioClip>(SoundPlayer.Folder).Select(clip => clip.name.Split(' ')[0])).ToArray();
            Debug.Log(missing.Length == 0 ? "Every sound was found." : $"Sounds without a file: {string.Join(", ", missing)}.");
        }

        /// <summary>The screenshot is taken at the end of the frame, so nothing may change until the next one.</summary>
        private IEnumerator Capture(string label)
        {
            ScreenCapture.CaptureScreenshot(Path.Combine(_folder, label + ".png"));
            yield return null;
        }
    }
}

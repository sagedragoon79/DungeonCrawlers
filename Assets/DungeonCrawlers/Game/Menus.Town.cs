using System;
using System.Collections.Generic;
using System.Linq;
using DungeonCrawlers.Sim;
using UnityEngine;
using UnityEngine.UI;

namespace DungeonCrawlers.Game
{
    // The town between runs: the dungeon gate and training hall. The other places have their own files.
    public sealed partial class Menus
    {
        private const int TalentRows = 4;
        /// <summary>The Fighter has the most prestige classes.</summary>
        private const int PrestigeCards = 4;
        private const float PrestigeWidth = 740f;
        private const float PrestigeGap = 7f;
        private const int HeroRows = 9;
        private static readonly Color CannotAfford = new Color(1f, 0.5f, 0.45f);
        private static readonly Color Done = new Color(0.55f, 0.9f, 0.55f);
        private static readonly HeroClass[] AllClasses = (HeroClass[])Enum.GetValues(typeof(HeroClass));

        /// <summary>One thing to buy or learn.</summary>
        private sealed class Row
        {
            public Button Button;
            public Text Title;
            public Text Body;
            public Text Cost;
        }

        /// <summary>A class or hero to pick, with a gold dot when something is waiting for it.</summary>
        private sealed class HeroButton
        {
            public Button Button;
            public Image Frame;
            public Image Portrait;
            public Text Name;
            public Text Level;
            public Image Dot;
        }

        /// <summary>The list of heroes and the chosen hero's name, shared by the blacksmith and the training hall.</summary>
        private sealed class HeroPanel
        {
            public GameObject Screen;

            /// <summary>Holds everything but the header, at a fixed width so it stays together on a wide phone.</summary>
            public RectTransform Body;
            public HeroButton[] Heroes;
            public Button First;
            public Text Gold;
            public Text Name;
            public Text Details;
            public PixelFrame Experience;
        }

        private readonly Card[] _places = new Card[8];
        private readonly Row[] _skills = new Row[Skill.All.Count];
        private readonly Row[] _talents = new Row[TalentRows];
        private readonly Row[] _prestiges = new Row[PrestigeCards];
        private readonly Card[] _slots = new Card[CombatSim.PartySize];
        private Text _gateOutfit;
        private readonly TraitNames[] _slotTraits = new TraitNames[CombatSim.PartySize];
        private readonly Image[] _slotFrames = new Image[CombatSim.PartySize];

        private Profile _profile;
        private GameObject _townScreen;
        private GameObject _gateScreen;
        private HeroPanel _training;
        private HeroButton[] _gateClasses;
        private Text _townGold;
        private Text _gateGold;
        private Text _prestigeTitle;
        private Text _gateSummary;
        private Text _techniqueCount;
        private Text _oathCount;
        private Text _depth;
        private Text _depthDetails;
        private Text _dungeon;
        private Button _shallower;
        private Button _deeper;
        private Button _start;
        private HeroProgress _chosen;
        private int _page;
        private int _slot;
        private PrestigeClass _confirming;

        /// <summary>What the player had when the screen was last filled in. Less means that something was bought.</summary>
        private int _goldShown;

        /// <summary>The town changed something that has to be saved.</summary>
        public event Action ProfileChanged;

        /// <summary>A different party or depth has to be shown behind the menu.</summary>
        public event Action PartyChanged;

        public void ShowTown(Profile profile)
        {
            _profile = profile;
            _chosen = profile.Party[0];
            Show(_townScreen, _places[0].Button);
        }

        /// <summary>Goes to one of the places in town as if its card was pressed.</summary>
        public void OpenPlace(int index)
        {
            Show(_townScreen, _places[0].Button);
            _places[index].Button.onClick.Invoke();
        }

        private void BuildTown()
        {
            BuildTownScreen();
            BuildDungeonScreen();
            BuildGateScreen();
            BuildSmithScreen();
            BuildTrainingScreen();
            BuildGuildScreen();
            BuildTavernScreen();
            BuildQuestScreen();
            BuildRuleScreens();
        }

        private void Show(GameObject screen, Button first)
        {
            _confirming = null;
            ForgetItem();
            _showsBag = false;
            _page = 0;
            Open(screen, first, 0f);
            RefreshTown();
        }

        /// <summary>Applies a purchase or choice, then shows what it changed.</summary>
        private void Try(bool worked)
        {
            if (!worked) return;
            _confirming = null;
            if (_profile.Data.Gold != _goldShown) PlaySound(_profile.Data.Gold < _goldShown ? SoundKind.Buy : SoundKind.Coins);
            ProfileChanged?.Invoke();
            RefreshTown();
        }

        private void RefreshTown()
        {
            RefreshTipHints();
            if (_profile != null) _goldShown = _profile.Data.Gold;
            if (_open == _townScreen) RefreshPlaces();
            else if (_open == _dungeonScreen) RefreshDungeons();
            else if (_open == _gateScreen) RefreshGate();
            else if (_open == _smith.Screen) RefreshSmith();
            else if (_open == _training.Screen) RefreshTraining();
            else if (_open == _guildScreen) RefreshGuild();
            else if (_open == _tavernScreen) RefreshTavern();
            else if (_open == _questScreen) RefreshQuests();
            else if (_open == _fortuneScreen) RefreshOmens();
            else if (_open == _templeScreen) RefreshPatrons();
            else if (_open == _oathScreen) RefreshOaths();
            else if (_open == _musicScreen) RefreshMusic();
        }

        // Town

        private void BuildTownScreen()
        {
            _townScreen = Room("Town screen", "Town");
            _kit.WithIcon(SmallButton(_townScreen.transform, TopLeft, "Menu", new Vector2(24f, -12f), new Vector2(150f, 60f),
                () => MainMenuClicked?.Invoke()), "Back");
            _townGold = AddPurse(_townScreen);
            AddPlace(0, _kit.Art.TownGate, "Dungeon gate", OpenDungeons);
            AddPlace(1, _kit.Art.Blacksmith, "Blacksmith", () => Show(_smith.Screen, _smith.First));
            AddPlace(2, _kit.Art.TrainingHall, "Training hall", () => Show(_training.Screen, _training.First));
            AddPlace(3, _kit.Art.GuildHall, "Guild hall", () => Show(_guildScreen, _guild[0].Button));
            AddPlace(4, _kit.Art.Tavern, "Tavern", () => Show(_tavernScreen, _offers[0].Button));
            AddPlace(5, _kit.Art.QuestBoard, "Quest board", OpenQuestBoard);
            AddPlace(6, _kit.Art.FortuneTeller, "Fortune teller", () => OpenRules(_fortuneScreen, _omens[0].Card.Button));
            AddPlace(7, _kit.Art.Temple, "Temple", () => OpenRules(_templeScreen, _patrons[0].Card.Button));
        }

        private void AddPlace(int index, Sprite picture, string title, Action onClick)
        {
            // Two rows of four.
            var size = new Vector2(280f, 288f);
            _places[index] = AddCard(_townScreen.transform, 0f, size, 20, onClick);
            UiKit.Place((RectTransform)_places[index].Button.transform, Top, new Vector2((index % 4 - 1.5f) * 290f, -108f - index / 4 * 300f), size);
            _places[index].Portrait.sprite = picture;
            _places[index].Title.text = title;
        }

        private void RefreshPlaces()
        {
            _townGold.text = GoldText;
            int deepest = _profile.Data.DeepestDepth;
            SetPlace(0, "Choose a dungeon and four heroes, and go in.",
                deepest == 1 ? "Beat the boss first" : $"Depth {deepest} is open", false);

            int forgeable = _profile.Roster.Count(HasSmithNews);
            SetPlace(1, "Wear your loot, and buy items, runes and trinkets.",
                forgeable == 0 ? "Earn more gold first" : "Something new", forgeable > 0);

            int waiting = _profile.Roster.Count(_profile.CanTrain);
            SetPlace(2, "Learn skills and, from level 10, take a prestige class.",
                waiting == 0 ? "Level up a hero first" : waiting == 1 ? "1 hero can train" : $"{waiting} heroes can train", waiting > 0);

            bool buyable = HasGuildNews;
            SetPlace(3, "Improvements for every party, and great works.",
                buyable ? "Something to buy" : "Earn more gold first", buyable);

            bool hireable = _profile.Data.Offers.Any(_profile.CanHire);
            SetPlace(4, "Hire new heroes. Others wait in dungeon cages.",
                hireable ? "Someone to hire" : $"{_profile.HeroCount} of {Profile.HeroesInTheWorld} heroes", hireable);

            int rewards = Quest.All.Count(_profile.CanClaim);
            SetPlace(5, "Goals that pay in gold, new cards and titles.",
                rewards == 0 ? $"{Quest.All.Count(_profile.IsClaimed)} of {Quest.All.Count} done"
                : rewards == 1 ? "1 reward to claim" : $"{rewards} rewards to claim", rewards > 0);
            RefreshRulePlaces();
        }

        private void SetPlace(int index, string body, string news, bool isGood)
        {
            _places[index].Body.text = body;
            _places[index].Subtitle.text = news;
            _places[index].Subtitle.color = isGood ? UiKit.Gold : UiKit.Muted;
        }

        // Dungeon gate

        private void BuildGateScreen()
        {
            _gateScreen = Room("Gate screen", "Choose your party");
            BackButton(_gateScreen, OpenDungeons);
            AddTipHint(_gateScreen);
            _gateGold = AddPurse(_gateScreen);
            for (int i = 0; i < _slots.Length; i++)
            {
                int index = i;
                float x = (i - 1.5f) * 272f;
                _slotFrames[i] = ChosenFrame(_gateScreen.transform, "Chosen slot");
                UiKit.Place(_slotFrames[i].rectTransform, Top, new Vector2(x, -94f), new Vector2(268f, 212f));
                _slots[i] = AddCard(_gateScreen.transform, 0f, new Vector2(256f, 200f), 19, () => ChooseSlot(index));
                WithTip(_slots[i].Button, () => $"Place {index + 1} of the party. Press it, then a class below, to put someone else here.\n{Where(index)}");
                UiKit.Place((RectTransform)_slots[i].Button.transform, Top, new Vector2(x, -100f), new Vector2(256f, 200f));
                _slotTraits[i] = AddTraitNames(_slots[i], 256f);
                // A race and a prestige class together need the full width in small letters.
                _slots[i].Subtitle.fontSize = 19;
                UiKit.Place(_slots[i].Body.rectTransform, Top, new Vector2(0f, -172f), new Vector2(228f, 26f));
            }

            _gateClasses = AddHeroButtons(_gateScreen.transform, AllClasses.Length, false, new Vector2(0f, -320f), new Vector2(108f, 120f),
                index => PickClass(AllClasses[index]));
            for (int i = 0; i < _gateClasses.Length; i++)
            {
                int index = i;
                WithTip(_gateClasses[i].Button, () => TellClass(index));
            }

            _gateSummary = _kit.Label(_gateScreen.transform, 21, TextAnchor.UpperCenter, true);
            UiKit.Place(_gateSummary.rectTransform, Top, new Vector2(0f, -446f), new Vector2(910f, 110f));
            _gateOutfit = WithTip(SmallButton(_gateScreen.transform, Top, "", new Vector2(542f, -448f), new Vector2(160f, 84f), () =>
            {
                HeroProgress hero = _profile.Party[_slot];
                Try(_profile.ChangeOutfit(hero, (Profile.OutfitNumber(hero) + 1) % Profile.OutfitCount));
            }), TellOutfit).GetComponentInChildren<Text>();

            _shallower = IconButton(_gateScreen.transform, Bottom, "Left", new Vector2(-548f, 32f), new Vector2(64f, 84f),
                () => ChangeDepth(-1));
            _deeper = IconButton(_gateScreen.transform, Bottom, "Right", new Vector2(-276f, 32f), new Vector2(64f, 84f),
                () => ChangeDepth(1));
            WithTip(_shallower, "One depth up, where enemies are weaker and leave less.");
            WithTip(_deeper, "One depth down. Enemies are stronger, and gold, experience and loot are better.");
            _depth = _kit.Label(_gateScreen.transform, 30, TextAnchor.MiddleCenter);
            UiKit.Place(_depth.rectTransform, Bottom, new Vector2(-412f, 82f), new Vector2(200f, 36f));
            _depthDetails = _kit.Label(_gateScreen.transform, 19, TextAnchor.UpperCenter);
            _depthDetails.color = UiKit.Muted;
            UiKit.Place(_depthDetails.rectTransform, Bottom, new Vector2(-412f, 34f), new Vector2(200f, 48f));
            _dungeon = _kit.Label(_gateScreen.transform, 22, TextAnchor.MiddleCenter);
            _dungeon.color = UiKit.Gold;
            UiKit.Place(_dungeon.rectTransform, Bottom, new Vector2(0f, 122f), new Vector2(1060f, 34f));
            _start = TextButton(_gateScreen.transform, "Enter the dungeon", new Vector2(-98f, 32f), 268f,
                () => StartClicked?.Invoke(), _kit.Ui.Primary);
            _start.GetComponentInChildren<Text>().fontSize = 28;
            WithTip(_start, "Starts a run with this party, at this depth.");
            _techniqueCount = WithTip(SmallButton(_gateScreen.transform, Bottom, "", new Vector2(126f, 32f), new Vector2(164f, 84f),
                    () => ShowTechniques(_profile.Party.Select(h => h.Type).ToArray(), null, () => Show(_gateScreen, _start))),
                    "Attacks that two heroes do together. They are learned in a run, once both have a maxed upgrade. Shows which ones this party can get.")
                .GetComponentInChildren<Text>();
            WithTip(SmallButton(_gateScreen.transform, Bottom, "Party\ntraits", new Vector2(298f, 32f), new Vector2(164f, 84f),
                () => ShowTraits(TraitsInTown, () => Show(_gateScreen, _start))),
                "Bonuses for bringing different classes and races together. Shows which ones this party has.");
            _oathCount = WithTip(SmallButton(_gateScreen.transform, Bottom, "", new Vector2(470f, 32f), new Vector2(164f, 84f),
                () => OpenRules(_oathScreen, _oaths[0].Row.Button)), () => _profile.RulesAreOpen
                ? "Promises that make runs harder and pay more gold." : "Promises that make runs harder and pay more gold. Beat the first boss to open them.").GetComponentInChildren<Text>();
        }

        private void ChooseSlot(int slot)
        {
            _slot = slot;
            RefreshTown();
        }

        /// <summary>Fills the chosen place and moves on, so four presses make a whole party.</summary>
        private void PickClass(HeroClass heroClass)
        {
            if (!_profile.SetPartyMember(_slot, heroClass))
            {
                _gateSummary.text = _profile.CountOf(heroClass) > 0
                    ? $"Your {heroClass} is already in the party. Find another in a dungeon cage or at the tavern."
                    : $"You have not met a {heroClass} yet. Free one from a dungeon cage, or hire one at the tavern.";
                return;
            }

            HeroProgress picked = _profile.Party[_slot];
            _slot = (_slot + 1) % _slots.Length;
            PartyChanged?.Invoke();
            Try(true);
            // Describes the hero just picked, not the one in the next place.
            Describe(picked);
        }

        private void ChangeDepth(int change)
        {
            _profile.ChangeDepth(change);
            PartyChanged?.Invoke();
            Try(true);
        }

        private void RefreshGate()
        {
            _gateGold.text = GoldText;
            PartyTraits traits = TraitsInTown;
            for (int i = 0; i < _slots.Length; i++)
            {
                HeroProgress hero = _profile.Party[i];
                _slotFrames[i].enabled = i == _slot;
                _slots[i].Portrait.sprite = PortraitOf(hero);
                DrawTraitNames(_slotTraits[i], hero, traits, i);
                _slots[i].Title.text = Profile.NameOf(hero);
                _slots[i].Title.color = HeroInfo.For(hero.Type).Color;
                _slots[i].Subtitle.text = _profile.TitleOf(hero);
                _slots[i].Body.text = $"{Places[i]}, level {hero.Level}";
            }

            HeroProgress current = _profile.Party[_slot];
            _gateOutfit.text = $"{Profile.NameOf(current)}\noutfit {Profile.OutfitNumber(current) + 1} of {Profile.OutfitCount}";
            for (int i = 0; i < _gateClasses.Length; i++)
            {
                // Shows who would join, so a second Ranger is clearly not the first one.
                bool isHere = AllClasses[i] == current.Type;
                DrawClass(_gateClasses[i], AllClasses[i], isHere ? current : _profile.Candidate(_slot, AllClasses[i]), isHere);
            }

            Describe(current);
            _techniqueCount.text = $"Team\ntechniques: {Technique.For(_profile.Party.Select(h => h.Type).ToArray()).Count}";

            _oathCount.text = OathsAtGate;

            int depth = _profile.Data.ChosenDepth, deepest = _profile.DeepestIn(_profile.ChosenDungeon);
            _depth.text = $"Depth {depth}";
            Dungeon dungeon = _profile.ChosenDungeon;
            _dungeon.text = $"{dungeon.Name}, {dungeon.Places[Depths.LookOf(depth)]}";
            _depthDetails.text = depth == 1
                ? deepest == 1 ? "Beat the boss to\nopen depth 2" : "The easiest depth"
                : $"Enemy health x{Depths.HealthAt(depth) * Depths.GearAt(depth):0.0}\nGold {Times(Depths.GoldAt(depth))}, XP {Times(Depths.ExperienceAt(depth))}";
            _shallower.gameObject.SetActive(depth > 1);
            _deeper.gameObject.SetActive(depth < deepest);
        }

        private static string Times(float factor) => factor < 10f ? $"x{factor:0.0}" : $"x{factor:0}";

        private void Describe(HeroProgress hero)
        {
            _gateSummary.text = $"{hero.People.Name}: {hero.People.Description}\n{hero.Class}: {HeroInfo.For(hero.Type).Summary.Replace("\n\n", "\n")}\n{TraitInfo.List(TraitsInTown)}";
        }

        /// <param name="hero">Who would join, or null when nobody of this class is free.</param>
        private void DrawClass(HeroButton button, HeroClass heroClass, HeroProgress hero, bool isChosen)
        {
            int count = _profile.CountOf(heroClass);
            button.Frame.color = isChosen ? Color.white : Color.clear;
            button.Portrait.sprite = _kit.Art.Hero(heroClass, hero?.People);
            button.Portrait.color = hero != null ? Color.white : count > 0 ? new Color(0.5f, 0.5f, 0.5f) : Color.black;
            button.Name.text = heroClass.ToString();
            button.Name.color = hero != null ? Color.white : UiKit.Muted;
            button.Level.text = hero == null ? count > 0 ? "In party" : "Not found" : count > 1 ? $"Lv {hero.Level} ({count})" : $"Lv {hero.Level}";
            button.Dot.enabled = false;
        }

        // Training hall

        private void BuildTrainingScreen()
        {
            _training = AddHeroPanel("Training hall", "This hero has something to learn.");
            Transform body = _training.Body;
            var size = new Vector2(364f, 82f);
            for (int i = 0; i < _skills.Length; i++)
            {
                Skill skill = Skill.All[i];
                _skills[i] = AddRow(body, new Vector2(320f, -192f - i * 86f), size, 20, 17, () => Try(_profile.Learn(_chosen, skill)));
                WithTip(_skills[i].Button, "Costs a skill point. A hero gets one with every level. More ranks open at level " + HeroLevels.MasteryLevel + ". \"Forget skills\" gives all points back.");
            }

            for (int i = 0; i < _talents.Length; i++)
            {
                int index = i;
                _talents[i] = AddRow(body, new Vector2(696f, -192f - i * 86f), size, 20, 17,
                    () => Try(_profile.LearnTalent(_chosen, Profile.Talents(_chosen.Type).ElementAt(index))));
                WithTip(_talents[i].Button, $"The hero starts every run with this upgrade instead of having to find it. Costs {Skill.TalentPoints} skill points, from level {Skill.TalentLevel} on.");
            }

            _prestigeTitle = _kit.Label(body, 20, TextAnchor.UpperLeft);
            _prestigeTitle.color = UiKit.Gold;
            UiKit.Place(_prestigeTitle.rectTransform, TopLeft, new Vector2(320f, -536f), new Vector2(740f, 26f));
            for (int i = 0; i < _prestiges.Length; i++)
            {
                int index = i;
                _prestiges[i] = AddRow(body, new Vector2(320f, -562f), new Vector2(PrestigeWidth, 142f), 20, 17,
                    () => ClickPrestige(PrestigeClass.For(_chosen.Type)[index]));
                WithTip(_prestiges[i].Button, () => TellPrestige(index));
            }

            WithTip(SmallButton(body, TopLeft, "Forget skills", new Vector2(890f, -108f), new Vector2(170f, 48f), () =>
            {
                _profile.ForgetSkills(_chosen);
                Try(true);
            }), "Gives all skill points of this hero back, to spend them differently. It is free. The prestige class stays.");
        }

        private void RefreshTraining()
        {
            RefreshHeroPanel(_training, _profile.CanTrain);
            int points = _profile.SkillPoints(_chosen);
            _training.Details.text = $"Level {_chosen.Level}     " + (points == 1 ? "1 skill point" : $"{points} skill points")
                + (_chosen.Level >= HeroLevels.Max ? "" : $"     {_chosen.Experience:N0} of {HeroLevels.ExperienceForNext(_chosen.Level):N0} experience");

            for (int i = 0; i < _skills.Length; i++)
            {
                Skill skill = Skill.All[i];
                int rank = _profile.SkillRank(_chosen, skill), most = Skill.RanksAt(_chosen.Level);
                _skills[i].Title.text = $"{skill.Name} {rank}/{most}";
                _skills[i].Body.text = skill.Describe(rank, most);
                if (rank == Skill.BasicRanks && most == rank) ShowLevelNeeded(_skills[i].Cost, HeroLevels.MasteryLevel);
                else ShowPointCost(_skills[i].Cost, rank >= most, 1, points);
            }

            Upgrade[] talents = Profile.Talents(_chosen.Type).ToArray();
            HeroStats stats = _profile.Prepare(_chosen, new SimConfig()).Stats;
            for (int i = 0; i < _talents.Length; i++)
            {
                _talents[i].Button.gameObject.SetActive(i < talents.Length);
                if (i >= talents.Length) continue;
                int rank = _profile.TalentRank(_chosen, talents[i]);
                // Once it is learnt, the level it starts at matters more.
                _talents[i].Title.text = rank == 0 ? $"Start with {talents[i].Name}" : $"{talents[i].Name} {rank}/{Skill.TalentRanksAt(HeroLevels.Max)}";
                _talents[i].Body.text = HeroInfo.Describe(talents[i], stats);
                bool isFinished = rank == Skill.TalentRanksAt(HeroLevels.Max);
                if (!isFinished && rank == Skill.TalentRanksAt(_chosen.Level))
                    ShowLevelNeeded(_talents[i].Cost, rank == 0 ? Skill.TalentLevel : HeroLevels.DeepTalentLevel);
                else ShowPointCost(_talents[i].Cost, isFinished, Skill.TalentPoints, points);
            }

            RefreshPrestige();
        }

        private void RefreshPrestige()
        {
            IReadOnlyList<PrestigeClass> choices = PrestigeClass.For(_chosen.Type);
            PrestigeClass taken = _profile.PrestigeOf(_chosen), second = _profile.SecondPrestigeOf(_chosen);
            string price = $"{Profile.PrestigeChangeCost(_chosen):N0} gold";
            _prestigeTitle.text = choices.Count == 0 ? ""
                : _confirming != null ? $"Press again to choose {_confirming.Name}."
                : second != null ? $"Press a class to start over with it for {price}."
                : _profile.CanPrestige(_chosen) ? $"Choose a {(taken == null ? "" : "second ")}prestige class for free."
                : taken != null ? $"Change to another class for {price}. A second one opens at level {HeroLevels.SecondPrestigeLevel}."
                : $"Prestige classes, from level {HeroLevels.PrestigeLevel}";
            float step = (PrestigeWidth + PrestigeGap) / choices.Count, width = step - PrestigeGap;
            for (int i = 0; i < _prestiges.Length; i++)
            {
                _prestiges[i].Button.gameObject.SetActive(i < choices.Count);
                if (i >= choices.Count) continue;
                var card = (RectTransform)_prestiges[i].Button.transform;
                Span(card, 320f + i * step, width);
                Span(_prestiges[i].Title.rectTransform, 9f, width - 18f);
                Span(_prestiges[i].Body.rectTransform, 9f, width - 18f);
                PrestigeClass choice = choices[i];
                _prestiges[i].Title.text = choice.Name;
                _prestiges[i].Title.color = choice == taken || choice == second ? Done
                    : choice == _confirming ? UiKit.Gold
                    : _profile.CanChoose(_chosen, choice) || _profile.CanChangePrestige(_chosen, choice) ? Color.white : UiKit.Muted;
                bool clashes = taken != null && choice != taken && !choice.GoesWith(taken);
                _prestiges[i].Body.text = clashes ? $"Fights in a different way than a {taken.Name}. No hero can be both." : choice.Description;
            }
        }

        private static void Span(RectTransform rect, float left, float width)
        {
            rect.anchoredPosition = new Vector2(left, rect.anchoredPosition.y);
            rect.sizeDelta = new Vector2(width, rect.sizeDelta.y);
        }

        public void ClickPrestige(PrestigeClass choice)
        {
            if (!_profile.CanChoose(_chosen, choice))
            {
                if (_profile.CanChangePrestige(_chosen, choice)) AskToChange(choice);
                return;
            }

            if (_confirming == choice)
            {
                Try(_profile.ChoosePrestige(_chosen, choice));
                return;
            }

            _confirming = choice;
            RefreshTown();
        }

        private void AskToChange(PrestigeClass choice)
        {
            HeroProgress hero = _chosen;
            PrestigeClass first = _profile.PrestigeOf(hero), second = _profile.SecondPrestigeOf(hero);
            int cost = Profile.PrestigeChangeCost(hero), next = Profile.PrestigeChangeCostAfter(hero.PrestigeChanges + 1);
            string name = Profile.NameOf(hero);
            string change = choice == first ? $"Gives up {second.Name} and stays {first.Name}."
                : second == null ? $"Gives up {first.Name}."
                : $"Gives up {first.Name} and {second.Name}.";
            string again = hero.Level >= HeroLevels.SecondPrestigeLevel ? " A second class is free again." : "";
            _confirming = null;
            void Return()
            {
                Open(_training.Screen, _training.First, 0f);
                RefreshTown();
            }

            Ask(choice == first ? $"Start {name} over as {choice.Name}?" : $"Change {name} to {choice.Name}?",
                $"{change}{again}\nThis costs {cost:N0} gold. The next change costs {next:N0}.", "Change",
                () =>
                {
                    _profile.ChangePrestige(hero, choice);
                    PlaySound(SoundKind.Buy);
                    ProfileChanged?.Invoke();
                    Return();
                }, Return);
        }

        // Shared pieces

        private string GoldText => _profile.Gold.ToString("N0");

        private void ShowGoldCost(Text label, bool isFinished, int cost) =>
            ShowCost(label, isFinished, $"{cost:N0} gold", _profile.Gold >= cost);

        private static void ShowPointCost(Text label, bool isFinished, int cost, int points) =>
            ShowCost(label, isFinished, cost == 1 ? "1 point" : $"{cost} points", points >= cost);

        private static void ShowCost(Text label, bool isFinished, string cost, bool canAfford)
        {
            label.text = isFinished ? "Done" : cost;
            label.color = isFinished ? Done : canAfford ? UiKit.Gold : CannotAfford;
        }

        private static void ShowLevelNeeded(Text label, int level)
        {
            label.text = $"Level {level}";
            label.color = UiKit.Muted;
        }

        /// <param name="news">What a golden dot beside a hero means here.</param>
        private HeroPanel AddHeroPanel(string title, string news)
        {
            GameObject screen = Room(title + " screen", title);
            Text gold = AddHeader(screen);
            RectTransform body = _kit.Box(screen.transform, "Body", Color.clear).rectTransform;
            UiKit.Place(body, Top, Vector2.zero, new Vector2(1080f, 720f));

            var panel = new HeroPanel { Screen = screen, Body = body, Gold = gold };
            panel.Heroes = AddHeroButtons(body, HeroRows, true, new Vector2(-390f, -96f), new Vector2(284f, 67f), ClickHero);
            for (int i = 0; i < panel.Heroes.Length; i++)
            {
                int row = i;
                WithTip(panel.Heroes[i].Button, () => TellHero(panel.Heroes, row, news));
            }

            panel.First = panel.Heroes[0].Button;

            panel.Name = _kit.Label(body, 32, TextAnchor.UpperLeft);
            UiKit.Place(panel.Name.rectTransform, TopLeft, new Vector2(320f, -100f), new Vector2(540f, 40f));
            panel.Details = _kit.Label(body, 22, TextAnchor.UpperLeft);
            panel.Details.color = UiKit.Muted;
            UiKit.Place(panel.Details.rectTransform, TopLeft, new Vector2(320f, -140f), new Vector2(560f, 30f));
            panel.Experience = _kit.Bar(body, "Experience", new Color(0.35f, 0.85f, 1f));
            UiKit.Place((RectTransform)panel.Experience.transform.parent, TopLeft, new Vector2(320f, -172f), new Vector2(740f, 16f));
            return panel;
        }

        private void RefreshHeroPanel(HeroPanel panel, Func<HeroProgress, bool> hasNews)
        {
            panel.Gold.text = GoldText;
            RefreshHeroes(panel.Heroes, hasNews);
            panel.Name.text = $"{Profile.NameOf(_chosen)}, {_profile.TitleOf(_chosen)}";
            panel.Name.color = HeroInfo.For(_chosen.Type).Color;
            float progress = _chosen.Level >= HeroLevels.Max ? 1f : (float)_chosen.Experience / HeroLevels.ExperienceForNext(_chosen.Level);
            panel.Experience.Filled = progress;
        }

        /// <summary>One page of the roster. When not everyone fits, the last row turns the page.</summary>
        private void RefreshHeroes(HeroButton[] buttons, Func<HeroProgress, bool> hasNews)
        {
            HeroProgress[] roster = _profile.Roster.ToArray();
            int perPage = HeroesPerPage(roster.Length), pages = (roster.Length + perPage - 1) / perPage;
            for (int i = 0; i < buttons.Length; i++)
            {
                int index = _page * perPage + i;
                bool turnsPage = i == perPage;
                buttons[i].Frame.gameObject.SetActive(turnsPage || index < roster.Length);
                buttons[i].Portrait.enabled = !turnsPage;
                // A hero's level stands beside the name, because race and class need the whole second line.
                buttons[i].Level.alignment = turnsPage ? TextAnchor.MiddleRight : TextAnchor.UpperRight;
                if (turnsPage)
                {
                    buttons[i].Frame.color = Color.clear;
                    buttons[i].Name.text = "More heroes";
                    buttons[i].Name.color = Color.white;
                    buttons[i].Level.text = $"{_page + 1}/{pages}";
                    buttons[i].Dot.enabled = roster.Where((_, h) => h / perPage != _page).Any(hasNews);
                }
                else if (index < roster.Length) DrawHero(buttons[i], roster[index], roster[index] == _chosen, hasNews(roster[index]));
            }
        }

        private static int HeroesPerPage(int heroes) => heroes <= HeroRows ? HeroRows : HeroRows - 1;

        private void ClickHero(int row)
        {
            HeroProgress[] roster = _profile.Roster.ToArray();
            int perPage = HeroesPerPage(roster.Length);
            if (row == perPage) _page = (_page + 1) * perPage < roster.Length ? _page + 1 : 0;
            else _chosen = roster[_page * perPage + row];
            _confirming = null;
            ForgetItem();
            RefreshTown();
        }

        private void DrawHero(HeroButton button, HeroProgress hero, bool isChosen, bool hasNews)
        {
            button.Frame.color = isChosen ? Color.white : Color.clear;
            button.Portrait.sprite = PortraitOf(hero);
            button.Name.text = $"{Profile.NameOf(hero)}\n<size=18>{hero.People.Name} {hero.Class}</size>";
            // White, because some class colours disappear on the highlight. The portrait shows the class.
            button.Name.color = Color.white;
            button.Level.text = $"Lv {hero.Level}";
            button.Dot.enabled = hasNews;
        }

        /// <summary>Buttons for heroes or classes, in one column or one row.</summary>
        private HeroButton[] AddHeroButtons(Transform parent, int count, bool isColumn, Vector2 offset, Vector2 cell, Action<int> onClick)
        {
            var buttons = new HeroButton[count];
            for (int i = 0; i < buttons.Length; i++)
            {
                int index = i;
                Vector2 position = offset + (isColumn ? new Vector2(0f, -i * cell.y) : new Vector2((i - (buttons.Length - 1) * 0.5f) * cell.x, 0f));
                Image frame = ChosenFrame(parent, "Class");
                UiKit.Place(frame.rectTransform, Top, position, cell - new Vector2(4f, 4f));
                Button button = _kit.MenuButton(frame.transform, Centre, Vector2.zero, cell - new Vector2(10f, 10f), () => onClick(index));

                var item = new HeroButton
                {
                    Button = button,
                    Frame = frame,
                    Portrait = isColumn ? _kit.Face(button.transform, "Portrait") : _kit.Portrait(button.transform, "Portrait"),
                    Name = _kit.Label(button.transform, isColumn ? 22 : 18, isColumn ? TextAnchor.MiddleLeft : TextAnchor.MiddleCenter),
                    Level = _kit.Label(button.transform, isColumn ? 20 : 18, isColumn ? TextAnchor.MiddleRight : TextAnchor.MiddleCenter),
                    Dot = _kit.Badge(button.transform, isColumn ? new Vector2(1f, 0.5f) : TopRight, isColumn ? new Vector2(-14f, 0f) : Vector2.one * -10f)
                };
                item.Level.color = UiKit.Muted;
                if (isColumn)
                {
                    var left = new Vector2(0f, 0.5f);
                    UiKit.Place(item.Portrait.rectTransform, left, new Vector2(6f, 0f), Vector2.one * 42f);
                    UiKit.Place(item.Name.rectTransform, left, new Vector2(56f, 2f), new Vector2(140f, 50f));
                    item.Name.lineSpacing = 0.9f;
                    UiKit.Place(item.Level.rectTransform, new Vector2(1f, 0.5f), new Vector2(-28f, 0f), new Vector2(80f, 44f));
                }
                else
                {
                    UiKit.Place(item.Portrait.rectTransform, Top, Vector2.zero, Vector2.one * 60f);
                    UiKit.Place(item.Name.rectTransform, Top, new Vector2(0f, -56f), new Vector2(cell.x - 10f, 24f));
                    UiKit.Place(item.Level.rectTransform, Top, new Vector2(0f, -76f), new Vector2(cell.x - 10f, 22f));
                }

                buttons[i] = item;
            }

            return buttons;
        }

    }
}

using System;
using System.Collections.Generic;
using System.Linq;
using DungeonCrawlers.Sim;
using UnityEngine;
using UnityEngine.UI;

namespace DungeonCrawlers.Game
{
    // The town between runs: the dungeon gate, blacksmith, training hall and guild hall.
    public sealed partial class Menus
    {
        private const int TalentRows = 4;
        private const int PrestigeCards = 3;
        private static readonly Vector2 TopLeft = new Vector2(0f, 1f);
        private static readonly Vector2 TopRight = Vector2.one;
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

        /// <summary>A class to pick, with a gold dot when something is waiting for it.</summary>
        private sealed class ClassButton
        {
            public Image Frame;
            public Image Portrait;
            public Text Name;
            public Text Level;
            public Image Dot;
        }

        /// <summary>The list of classes and the chosen hero's name, shared by the blacksmith and the training hall.</summary>
        private sealed class HeroPanel
        {
            public GameObject Screen;

            /// <summary>Holds everything but the header, at a fixed width so it stays together on a wide phone.</summary>
            public RectTransform Body;
            public ClassButton[] Classes;
            public Button First;
            public Text Gold;
            public Text Name;
            public Text Details;
            public RectTransform Experience;
        }

        private readonly Card[] _places = new Card[4];
        private readonly Row[] _gear = new Row[Gear.All.Count];
        private readonly Row[] _skills = new Row[Skill.All.Count];
        private readonly Row[] _talents = new Row[TalentRows];
        private readonly Row[] _prestiges = new Row[PrestigeCards];
        private readonly Row[] _guild = new Row[GuildUpgrade.All.Count];
        private readonly Card[] _slots = new Card[CombatSim.PartySize];
        private readonly Image[] _slotFrames = new Image[CombatSim.PartySize];

        private Profile _profile;
        private TownArt _townArt;
        private GameObject _townScreen;
        private GameObject _gateScreen;
        private GameObject _guildScreen;
        private HeroPanel _smith;
        private HeroPanel _training;
        private ClassButton[] _gateClasses;
        private Text _townGold;
        private Text _guildGold;
        private Text _prestigeTitle;
        private Text _gateSummary;
        private Text _depth;
        private Text _depthDetails;
        private Button _shallower;
        private Button _deeper;
        private Button _start;
        private HeroClass _chosen;
        private int _slot;
        private PrestigeClass _confirming;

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

        /// <summary>Goes to the gate, blacksmith, training hall or guild hall as if its card was pressed.</summary>
        public void OpenPlace(int index)
        {
            Show(_townScreen, _places[0].Button);
            _places[index].Button.onClick.Invoke();
        }

        private void BuildTown()
        {
            _townArt = new TownArt();
            BuildTownScreen();
            BuildGateScreen();
            BuildSmithScreen();
            BuildTrainingScreen();
            BuildGuildScreen();
        }

        private void Show(GameObject screen, Button first)
        {
            _confirming = null;
            Open(screen, first, 0f);
            RefreshTown();
        }

        /// <summary>Applies a purchase or choice, then shows what it changed.</summary>
        private void Try(bool worked)
        {
            if (!worked) return;
            _confirming = null;
            ProfileChanged?.Invoke();
            RefreshTown();
        }

        private void RefreshTown()
        {
            if (_open == _townScreen) RefreshPlaces();
            else if (_open == _gateScreen) RefreshGate();
            else if (_open == _smith.Screen) RefreshSmith();
            else if (_open == _training.Screen) RefreshTraining();
            else if (_open == _guildScreen) RefreshGuild();
        }

        // Town

        private void BuildTownScreen()
        {
            _townScreen = Screen("Town screen", 1f);
            Heading(_townScreen, 44, -40f).text = "Town";
            _townGold = Heading(_townScreen, 28, -100f);
            _townGold.color = UiKit.Gold;
            AddPlace(0, _townArt.Gate, "Dungeon gate", () => Show(_gateScreen, _start));
            AddPlace(1, _townArt.Blacksmith, "Blacksmith", () => Show(_smith.Screen, _smith.First));
            AddPlace(2, _townArt.TrainingHall, "Training hall", () => Show(_training.Screen, _training.First));
            AddPlace(3, _townArt.GuildHall, "Guild hall", () => Show(_guildScreen, _guild[0].Button));
        }

        private void AddPlace(int index, Sprite picture, string title, Action onClick)
        {
            _places[index] = AddCard(_townScreen.transform, (index - 1.5f) * 280f, new Vector2(264f, 360f), 22, onClick);
            _places[index].Portrait.sprite = picture;
            _places[index].Title.text = title;
        }

        private void RefreshPlaces()
        {
            _townGold.text = GoldText;
            int deepest = _profile.Data.DeepestDepth;
            SetPlace(0, "Choose four heroes and enter the dungeon.",
                deepest == 1 ? "Beat the boss first" : $"Depth {deepest} is open", false);

            int forgeable = AllClasses.Count(CanForge);
            SetPlace(1, "Forge better weapons, armour and charms for each class.",
                forgeable == 0 ? "Earn more gold first" : "Something to buy", forgeable > 0);

            int waiting = AllClasses.Count(_profile.CanTrain);
            SetPlace(2, "Spend skill points and, from level 10, take a prestige class.",
                waiting == 0 ? "Level up a hero first" : waiting == 1 ? "1 hero can train" : $"{waiting} heroes can train", waiting > 0);

            bool buyable = GuildUpgrade.All.Any(_profile.CanBuy);
            SetPlace(3, "Buy improvements that help every party.",
                buyable ? "Something to buy" : "Earn more gold first", buyable);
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
            _gateScreen = Screen("Gate screen", 1f);
            AddHeader(_gateScreen, "Choose your party");
            for (int i = 0; i < _slots.Length; i++)
            {
                int index = i;
                float x = (i - 1.5f) * 272f;
                _slotFrames[i] = _kit.Box(_gateScreen.transform, "Chosen slot", UiKit.Gold);
                UiKit.Place(_slotFrames[i].rectTransform, Top, new Vector2(x, -96f), new Vector2(264f, 208f));
                _slots[i] = AddCard(_gateScreen.transform, 0f, new Vector2(256f, 200f), 22, () => ChooseSlot(index));
                UiKit.Place((RectTransform)_slots[i].Button.transform, Top, new Vector2(x, -100f), new Vector2(256f, 200f));
            }

            _gateClasses = AddClasses(_gateScreen.transform, false, new Vector2(0f, -320f), new Vector2(116f, 112f), PickClass);
            _gateSummary = _kit.Label(_gateScreen.transform, 21, TextAnchor.UpperCenter, true);
            UiKit.Place(_gateSummary.rectTransform, Top, new Vector2(0f, -446f), new Vector2(1060f, 110f));

            _shallower = SmallButton(_gateScreen.transform, Bottom, "<", new Vector2(-500f, 32f), new Vector2(64f, 84f),
                () => ChangeDepth(-1));
            _deeper = SmallButton(_gateScreen.transform, Bottom, ">", new Vector2(-204f, 32f), new Vector2(64f, 84f),
                () => ChangeDepth(1));
            _depth = _kit.Label(_gateScreen.transform, 30, TextAnchor.MiddleCenter);
            UiKit.Place(_depth.rectTransform, Bottom, new Vector2(-352f, 74f), new Vector2(220f, 40f));
            _depthDetails = _kit.Label(_gateScreen.transform, 17, TextAnchor.UpperCenter);
            _depthDetails.color = UiKit.Muted;
            UiKit.Place(_depthDetails.rectTransform, Bottom, new Vector2(-352f, 24f), new Vector2(220f, 48f));
            _start = TextButton(_gateScreen.transform, "Enter the dungeon", new Vector2(190f, 32f), 480f,
                () => StartClicked?.Invoke());
        }

        private void ChooseSlot(int slot)
        {
            _slot = slot;
            RefreshTown();
        }

        /// <summary>Fills the chosen place and moves on, so four presses make a whole party.</summary>
        private void PickClass(HeroClass heroClass)
        {
            _profile.SetPartyMember(_slot, heroClass);
            _slot = (_slot + 1) % _slots.Length;
            PartyChanged?.Invoke();
            Try(true);
            // Describes the class just picked, not the one in the next place.
            Describe(heroClass);
        }

        private void ChangeDepth(int change)
        {
            _profile.ChangeDepth(change);
            PartyChanged?.Invoke();
            Try(true);
        }

        private void RefreshGate()
        {
            for (int i = 0; i < _slots.Length; i++)
            {
                HeroClass heroClass = _profile.Party[i];
                _slotFrames[i].enabled = i == _slot;
                _slots[i].Portrait.sprite = _kit.Art.Heroes[(int)heroClass];
                _slots[i].Title.text = NameOf(heroClass);
                _slots[i].Title.color = HeroInfo.For(heroClass).Color;
                _slots[i].Subtitle.text = $"{Places[i]}, level {_profile.ProgressOf(heroClass).Level}";
            }

            RefreshClasses(_gateClasses, _profile.Party[_slot], _ => false);
            Describe(_profile.Party[_slot]);

            int depth = _profile.Data.ChosenDepth, deepest = _profile.Data.DeepestDepth;
            _depth.text = $"Depth {depth}";
            _depthDetails.text = depth == 1
                ? deepest == 1 ? "Beat the boss to\nopen depth 2" : "The easiest dungeon"
                : $"Enemy health x{Depths.HealthAt(depth):0.0}\nRewards x{Depths.RewardAt(depth):0.0}";
            _shallower.gameObject.SetActive(depth > 1);
            _deeper.gameObject.SetActive(depth < deepest);
        }

        private void Describe(HeroClass heroClass)
        {
            _gateSummary.text = $"{NameOf(heroClass)}: {HeroInfo.For(heroClass).Summary.Replace("\n\n", "\n")}";
        }

        // Blacksmith

        private void BuildSmithScreen()
        {
            _smith = AddHeroPanel("Blacksmith");
            for (int i = 0; i < _gear.Length; i++)
            {
                Gear gear = Gear.All[i];
                _gear[i] = AddRow(_smith.Body, new Vector2(320f, -230f - i * 132f), new Vector2(740f, 118f), 30, 22,
                    () => Try(_profile.Forge(_chosen, gear)));
            }
        }

        private void RefreshSmith()
        {
            RefreshHeroPanel(_smith, CanForge);
            _smith.Details.text = $"Level {_profile.ProgressOf(_chosen).Level}. Gear works for every {_chosen} in the party.";
            for (int i = 0; i < _gear.Length; i++)
            {
                Gear gear = Gear.All[i];
                int rank = _profile.GearRank(_chosen, gear);
                _gear[i].Title.text = rank == 0 ? $"Plain {gear.Name.ToLowerInvariant()}" : $"{gear.Name} +{rank}";
                _gear[i].Body.text = gear.Describe(rank);
                ShowGoldCost(_gear[i].Cost, rank >= gear.MaxRank, Gear.CostAfter(rank));
            }
        }

        private bool CanForge(HeroClass heroClass) => Gear.All.Any(g => _profile.CanForge(heroClass, g));

        // Training hall

        private void BuildTrainingScreen()
        {
            _training = AddHeroPanel("Training hall");
            Transform body = _training.Body;
            var size = new Vector2(364f, 80f);
            for (int i = 0; i < _skills.Length; i++)
            {
                Skill skill = Skill.All[i];
                _skills[i] = AddRow(body, new Vector2(320f, -200f - i * 86f), size, 22, 16, () => Try(_profile.Learn(_chosen, skill)));
            }

            for (int i = 0; i < _talents.Length; i++)
            {
                int index = i;
                _talents[i] = AddRow(body, new Vector2(696f, -200f - i * 86f), size, 22, 16,
                    () => Try(_profile.LearnTalent(Profile.Talents(_chosen).ElementAt(index))));
            }

            _prestigeTitle = _kit.Label(body, 20, TextAnchor.UpperLeft);
            _prestigeTitle.color = UiKit.Gold;
            UiKit.Place(_prestigeTitle.rectTransform, TopLeft, new Vector2(320f, -548f), new Vector2(740f, 28f));
            for (int i = 0; i < _prestiges.Length; i++)
            {
                int index = i;
                _prestiges[i] = AddRow(body, new Vector2(320f + i * 249f, -578f), new Vector2(242f, 128f), 20, 15,
                    () => ClickPrestige(PrestigeClass.For(_chosen)[index]));
            }

            SmallButton(body, TopLeft, "Forget skills", new Vector2(890f, -108f), new Vector2(170f, 48f), () =>
            {
                _profile.ForgetSkills(_chosen);
                Try(true);
            });
        }

        private void RefreshTraining()
        {
            RefreshHeroPanel(_training, _profile.CanTrain);
            HeroProgress hero = _profile.ProgressOf(_chosen);
            int points = _profile.SkillPoints(_chosen);
            _training.Details.text = $"Level {hero.Level}     " + (points == 1 ? "1 skill point" : $"{points} skill points");

            for (int i = 0; i < _skills.Length; i++)
            {
                Skill skill = Skill.All[i];
                int rank = _profile.SkillRank(_chosen, skill);
                _skills[i].Title.text = $"{skill.Name} {rank}/{skill.MaxRank}";
                _skills[i].Body.text = skill.Describe(rank);
                ShowPointCost(_skills[i].Cost, rank >= skill.MaxRank, 1, points);
            }

            Upgrade[] talents = Profile.Talents(_chosen).ToArray();
            for (int i = 0; i < _talents.Length; i++)
            {
                _talents[i].Button.gameObject.SetActive(i < talents.Length);
                if (i >= talents.Length) continue;
                _talents[i].Title.text = $"Start with {talents[i].Name}";
                _talents[i].Body.text = talents[i].Description;
                if (hero.Level < Skill.TalentLevel)
                {
                    _talents[i].Cost.text = $"Level {Skill.TalentLevel}";
                    _talents[i].Cost.color = UiKit.Muted;
                }
                else ShowPointCost(_talents[i].Cost, _profile.KnowsTalent(talents[i]), Skill.TalentPoints, points);
            }

            RefreshPrestige(hero);
        }

        private void RefreshPrestige(HeroProgress hero)
        {
            IReadOnlyList<PrestigeClass> choices = PrestigeClass.For(_chosen);
            PrestigeClass taken = _profile.PrestigeOf(_chosen);
            _prestigeTitle.text = choices.Count == 0 ? ""
                : taken != null ? "Prestige class"
                : _confirming != null ? $"Press again to become a {_confirming.Name}. This is permanent."
                : hero.Level >= HeroLevels.PrestigeLevel ? "Choose a prestige class. This is permanent."
                : $"Prestige classes, from level {HeroLevels.PrestigeLevel}";
            for (int i = 0; i < _prestiges.Length; i++)
            {
                _prestiges[i].Button.gameObject.SetActive(i < choices.Count);
                if (i >= choices.Count) continue;
                PrestigeClass choice = choices[i];
                _prestiges[i].Title.text = choice.Name;
                _prestiges[i].Title.color = choice == taken ? Done
                    : choice == _confirming ? UiKit.Gold
                    : _profile.CanPrestige(_chosen) ? Color.white : UiKit.Muted;
                _prestiges[i].Body.text = choice.Description;
            }
        }

        private void ClickPrestige(PrestigeClass choice)
        {
            if (!_profile.CanPrestige(_chosen)) return;
            if (_confirming == choice)
            {
                Try(_profile.ChoosePrestige(choice));
                return;
            }

            _confirming = choice;
            RefreshTown();
        }

        // Guild hall

        private void BuildGuildScreen()
        {
            _guildScreen = Screen("Guild screen", 1f);
            _guildGold = AddHeader(_guildScreen, "Guild hall");
            for (int i = 0; i < _guild.Length; i++)
            {
                GuildUpgrade upgrade = GuildUpgrade.All[i];
                _guild[i] = AddRow(_guildScreen.transform, Vector2.zero, new Vector2(860f, 118f), 30, 22, () => Try(_profile.Buy(upgrade)));
                UiKit.Place((RectTransform)_guild[i].Button.transform, Top, new Vector2(0f, -130f - i * 134f), new Vector2(860f, 118f));
            }
        }

        private void RefreshGuild()
        {
            _guildGold.text = GoldText;
            for (int i = 0; i < _guild.Length; i++)
            {
                GuildUpgrade upgrade = GuildUpgrade.All[i];
                int rank = _profile.GuildRank(upgrade);
                _guild[i].Title.text = $"{upgrade.Name} {rank}/{upgrade.MaxRank}";
                _guild[i].Body.text = upgrade.Describe(rank);
                ShowGoldCost(_guild[i].Cost, rank >= upgrade.MaxRank, GuildUpgrade.CostAfter(rank));
            }
        }

        // Shared pieces

        private string GoldText => $"{_profile.Gold:N0} gold";

        private string NameOf(HeroClass heroClass) => _profile.PrestigeOf(heroClass)?.Name ?? heroClass.ToString();

        private void ShowGoldCost(Text label, bool isFinished, int cost) =>
            ShowCost(label, isFinished, $"{cost:N0} gold", _profile.Gold >= cost);

        private static void ShowPointCost(Text label, bool isFinished, int cost, int points) =>
            ShowCost(label, isFinished, cost == 1 ? "1 point" : $"{cost} points", points >= cost);

        private static void ShowCost(Text label, bool isFinished, string cost, bool canAfford)
        {
            label.text = isFinished ? "Done" : cost;
            label.color = isFinished ? Done : canAfford ? UiKit.Gold : CannotAfford;
        }

        /// <summary>The title, the way back to town and the gold.</summary>
        private Text AddHeader(GameObject screen, string title)
        {
            Heading(screen, 40, -28f).text = title;
            SmallButton(screen.transform, TopLeft, "Back", new Vector2(24f, -20f), new Vector2(150f, 60f),
                () => Show(_townScreen, _places[0].Button));
            Text gold = _kit.Label(screen.transform, 28, TextAnchor.MiddleRight);
            gold.color = UiKit.Gold;
            UiKit.Place(gold.rectTransform, TopRight, new Vector2(-24f, -20f), new Vector2(260f, 60f));
            return gold;
        }

        private HeroPanel AddHeroPanel(string title)
        {
            GameObject screen = Screen(title + " screen", 1f);
            Text gold = AddHeader(screen, title);
            RectTransform body = _kit.Box(screen.transform, "Body", Color.clear).rectTransform;
            UiKit.Place(body, Top, Vector2.zero, new Vector2(1080f, 720f));

            var panel = new HeroPanel { Screen = screen, Body = body, Gold = gold };
            panel.Classes = AddClasses(body, true, new Vector2(-390f, -100f), new Vector2(284f, 62f), heroClass =>
            {
                _chosen = heroClass;
                _confirming = null;
                RefreshTown();
            });
            panel.First = panel.Classes[0].Frame.GetComponentInChildren<Button>();

            panel.Name = _kit.Label(body, 32, TextAnchor.UpperLeft);
            UiKit.Place(panel.Name.rectTransform, TopLeft, new Vector2(320f, -100f), new Vector2(540f, 40f));
            panel.Details = _kit.Label(body, 22, TextAnchor.UpperLeft);
            panel.Details.color = UiKit.Muted;
            UiKit.Place(panel.Details.rectTransform, TopLeft, new Vector2(320f, -140f), new Vector2(560f, 30f));
            Image back = _kit.Box(body, "Experience back", UiKit.Panel);
            UiKit.Place(back.rectTransform, TopLeft, new Vector2(320f, -174f), new Vector2(740f, 10f));
            Image fill = _kit.Box(back.transform, "Experience", new Color(0.35f, 0.85f, 1f));
            UiKit.Fill(fill.rectTransform);
            fill.rectTransform.pivot = new Vector2(0f, 0.5f);
            panel.Experience = fill.rectTransform;
            return panel;
        }

        private void RefreshHeroPanel(HeroPanel panel, Func<HeroClass, bool> hasNews)
        {
            panel.Gold.text = GoldText;
            RefreshClasses(panel.Classes, _chosen, hasNews);
            HeroProgress hero = _profile.ProgressOf(_chosen);
            PrestigeClass prestige = _profile.PrestigeOf(_chosen);
            panel.Name.text = prestige == null ? _chosen.ToString() : $"{prestige.Name} ({_chosen})";
            panel.Name.color = HeroInfo.For(_chosen).Color;
            float progress = hero.Level >= HeroLevels.Max ? 1f : (float)hero.Experience / HeroLevels.ExperienceForNext(hero.Level);
            panel.Experience.localScale = new Vector3(progress, 1f, 1f);
        }

        /// <summary>Lists every class, in one column or one row.</summary>
        private ClassButton[] AddClasses(Transform parent, bool isColumn, Vector2 offset, Vector2 cell, Action<HeroClass> onClick)
        {
            var buttons = new ClassButton[AllClasses.Length];
            for (int i = 0; i < buttons.Length; i++)
            {
                HeroClass heroClass = AllClasses[i];
                Vector2 position = offset + (isColumn ? new Vector2(0f, -i * cell.y) : new Vector2((i - (buttons.Length - 1) * 0.5f) * cell.x, 0f));
                Image frame = _kit.Box(parent, "Class", UiKit.Gold);
                UiKit.Place(frame.rectTransform, Top, position, cell - new Vector2(4f, 4f));
                Button button = _kit.MenuButton(frame.transform, Centre, Vector2.zero, cell - new Vector2(10f, 10f), () => onClick(heroClass));

                var item = new ClassButton
                {
                    Frame = frame,
                    Portrait = _kit.Box(button.transform, "Portrait", Color.white, _kit.Art.Heroes[i]),
                    Name = _kit.Label(button.transform, isColumn ? 22 : 18, isColumn ? TextAnchor.MiddleLeft : TextAnchor.MiddleCenter),
                    Level = _kit.Label(button.transform, isColumn ? 18 : 15, isColumn ? TextAnchor.MiddleRight : TextAnchor.MiddleCenter),
                    Dot = _kit.Box(button.transform, "News", UiKit.Gold, _kit.Art.Circle)
                };
                item.Level.color = UiKit.Muted;
                if (isColumn)
                {
                    var left = new Vector2(0f, 0.5f);
                    UiKit.Place(item.Portrait.rectTransform, left, new Vector2(6f, 0f), Vector2.one * 42f);
                    UiKit.Place(item.Name.rectTransform, left, new Vector2(56f, 0f), new Vector2(140f, 30f));
                    UiKit.Place(item.Level.rectTransform, new Vector2(1f, 0.5f), new Vector2(-28f, 0f), new Vector2(80f, 30f));
                    UiKit.Place(item.Dot.rectTransform, new Vector2(1f, 0.5f), new Vector2(-8f, 0f), Vector2.one * 12f);
                }
                else
                {
                    UiKit.Place(item.Portrait.rectTransform, Top, new Vector2(0f, -4f), Vector2.one * 48f);
                    UiKit.Place(item.Name.rectTransform, Top, new Vector2(0f, -54f), new Vector2(cell.x - 10f, 24f));
                    UiKit.Place(item.Level.rectTransform, Top, new Vector2(0f, -76f), new Vector2(cell.x - 10f, 20f));
                    UiKit.Place(item.Dot.rectTransform, TopRight, new Vector2(-6f, -6f), Vector2.one * 12f);
                }

                buttons[i] = item;
            }

            return buttons;
        }

        private void RefreshClasses(ClassButton[] buttons, HeroClass chosen, Func<HeroClass, bool> hasNews)
        {
            for (int i = 0; i < buttons.Length; i++)
            {
                HeroClass heroClass = AllClasses[i];
                buttons[i].Frame.color = heroClass == chosen ? UiKit.Gold : Color.clear;
                buttons[i].Name.text = heroClass.ToString();
                buttons[i].Name.color = HeroInfo.For(heroClass).Color;
                buttons[i].Level.text = $"Lv {_profile.ProgressOf(heroClass).Level}";
                buttons[i].Dot.enabled = hasNews(heroClass);
            }
        }

        private Row AddRow(Transform parent, Vector2 offset, Vector2 size, int titleSize, int bodySize, Action onClick)
        {
            Button button = _kit.MenuButton(parent, TopLeft, offset, size, onClick);
            var row = new Row
            {
                Button = button,
                Title = _kit.Label(button.transform, titleSize, TextAnchor.UpperLeft),
                Body = _kit.Label(button.transform, bodySize, TextAnchor.UpperLeft, true),
                Cost = _kit.Label(button.transform, titleSize - 4, TextAnchor.UpperRight)
            };
            float margin = size.y * 0.13f, width = size.x - 28f, titleHeight = titleSize * 1.3f;
            UiKit.Place(row.Title.rectTransform, TopLeft, new Vector2(14f, -margin), new Vector2(width, titleHeight));
            UiKit.Place(row.Body.rectTransform, TopLeft, new Vector2(14f, -margin - titleHeight - 4f),
                new Vector2(width, size.y - margin - titleHeight - 6f));
            UiKit.Place(row.Cost.rectTransform, TopRight, new Vector2(-14f, -margin), new Vector2(width * 0.4f, titleHeight));
            return row;
        }

        private Button SmallButton(Transform parent, Vector2 corner, string text, Vector2 offset, Vector2 size, Action onClick)
        {
            Button button = _kit.MenuButton(parent, corner, offset, size, onClick);
            Text label = _kit.Label(button.transform, 24, TextAnchor.MiddleCenter);
            UiKit.Fill(label.rectTransform);
            label.text = text;
            return button;
        }
    }
}

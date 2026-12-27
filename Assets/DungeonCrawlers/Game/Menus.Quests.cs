using System;
using System.Collections.Generic;
using System.Linq;
using DungeonCrawlers.Sim;
using UnityEngine;
using UnityEngine.UI;

namespace DungeonCrawlers.Game
{
    // The quest board in town, where rewards are collected and titles chosen. The pause menu shows the same list.
    public sealed partial class Menus
    {
        private const int QuestRows = 6;

        private sealed class QuestRow
        {
            public Row Row;
            public Text Reward;
            public RectTransform Progress;
            public Image ProgressFill;
        }

        /// <summary>A hero of the party with the title they go by.</summary>
        private sealed class TitleButton
        {
            public Button Button;
            public Image Portrait;
            public Text Name;
        }

        private readonly QuestRow[] _questRows = new QuestRow[QuestRows];
        private readonly TitleButton[] _titles = new TitleButton[CombatSim.PartySize];
        private GameObject _questScreen;
        private GameObject _titlePanel;
        private Text _questGold;
        private Text _questPage;
        private Button _questNext;

        /// <summary>Stays the same while the board is open, so a claimed quest does not jump away.</summary>
        private Quest[] _questList;

        /// <summary>The paused run whose progress counts too, or null in town.</summary>
        private CombatSim _questRun;
        private Action _leaveQuests;

        /// <summary>Lists every quest, with rewards to collect first and collected ones last.</summary>
        /// <param name="run">The paused run, or null in town.</param>
        private void ShowQuests(CombatSim run, Action leave)
        {
            _questRun = run;
            _leaveQuests = leave;
            _questList = Quest.All.OrderBy(q => _profile.IsClaimed(q) ? 2 : _profile.CanClaim(q) ? 0 : 1).ToArray();
            Show(_questScreen, run == null ? _questRows[0].Row.Button : _questNext);
        }

        private void OpenQuestBoard() => ShowQuests(null, () => Show(_townScreen, _places[0].Button));

        private void BuildQuestScreen()
        {
            _questScreen = Screen("Quest screen", 1f);
            Heading(_questScreen, 40, -28f).text = "Quest board";
            SmallButton(_questScreen.transform, TopLeft, "Back", new Vector2(24f, -20f), new Vector2(150f, 60f), () => _leaveQuests());
            _questGold = _kit.Label(_questScreen.transform, 28, TextAnchor.MiddleRight);
            _questGold.color = UiKit.Gold;
            UiKit.Place(_questGold.rectTransform, TopRight, new Vector2(-24f, -20f), new Vector2(260f, 60f));

            for (int i = 0; i < _questRows.Length; i++) _questRows[i] = AddQuestRow(i);
            SmallButton(_questScreen.transform, Top, "<", new Vector2(-588f, -96f), new Vector2(72f, 440f), () => TurnQuestPage(-1));
            _questNext = SmallButton(_questScreen.transform, Top, ">", new Vector2(588f, -96f), new Vector2(72f, 440f), () => TurnQuestPage(1));
            _questPage = Heading(_questScreen, 22, -546f);
            _questPage.color = UiKit.Muted;

            _titlePanel = _kit.Box(_questScreen.transform, "Titles", Color.clear).gameObject;
            UiKit.Place((RectTransform)_titlePanel.transform, Bottom, new Vector2(0f, 20f), new Vector2(1100f, 116f));
            Text hint = _kit.Label(_titlePanel.transform, 20, TextAnchor.UpperCenter);
            UiKit.Place(hint.rectTransform, Top, Vector2.zero, new Vector2(1100f, 26f));
            hint.color = UiKit.Muted;
            hint.text = "Titles go to the heroes who earn them. Press a hero to change theirs.";
            for (int i = 0; i < _titles.Length; i++)
            {
                int index = i;
                Button button = _kit.MenuButton(_titlePanel.transform, Bottom, new Vector2((i - 1.5f) * 273f, 0f), new Vector2(265f, 82f),
                    () => Try(_profile.NextTitle(_profile.Party[index])));
                _titles[i] = new TitleButton
                {
                    Button = button,
                    Portrait = _kit.Portrait(button.transform, "Portrait"),
                    Name = _kit.Label(button.transform, 22, TextAnchor.MiddleLeft)
                };
                var left = new Vector2(0f, 0.5f);
                UiKit.Place(_titles[i].Portrait.rectTransform, left, new Vector2(8f, 0f), Vector2.one * 64f);
                UiKit.Place(_titles[i].Name.rectTransform, left, new Vector2(84f, 0f), new Vector2(176f, 70f));
            }
        }

        private QuestRow AddQuestRow(int index)
        {
            var size = new Vector2(534f, 142f);
            Row row = AddRow(_questScreen.transform, Vector2.zero, size, 26, 21, () => ClaimQuest(index));
            UiKit.Place((RectTransform)row.Button.transform, Top, new Vector2(index % 2 == 0 ? -272f : 272f, -96f - index / 2 * 149f), size);
            var left = new Vector2(14f, 0f);
            UiKit.Place(row.Title.rectTransform, TopLeft, left + new Vector2(0f, -8f), new Vector2(350f, 34f));
            UiKit.Place(row.Cost.rectTransform, TopRight, new Vector2(-14f, -10f), new Vector2(180f, 30f));
            UiKit.Place(row.Body.rectTransform, TopLeft, left + new Vector2(0f, -42f), new Vector2(506f, 28f));
            Text reward = _kit.Label(row.Button.transform, 20, TextAnchor.UpperLeft, true);
            UiKit.Place(reward.rectTransform, TopLeft, left + new Vector2(0f, -72f), new Vector2(506f, 50f));

            Image back = _kit.Box(row.Button.transform, "Progress back", new Color(0.12f, 0.1f, 0.18f));
            UiKit.Place(back.rectTransform, Bottom, new Vector2(0f, 6f), new Vector2(506f, 8f));
            Image fill = _kit.Box(back.transform, "Progress", UiKit.Gold);
            UiKit.Fill(fill.rectTransform);
            fill.rectTransform.pivot = new Vector2(0f, 0.5f);
            return new QuestRow { Row = row, Reward = reward, Progress = fill.rectTransform, ProgressFill = fill };
        }

        private int QuestPages => (_questList.Length + QuestRows - 1) / QuestRows;

        private void TurnQuestPage(int change)
        {
            _page = (_page + change + QuestPages) % QuestPages;
            RefreshTown();
        }

        private void ClaimQuest(int row)
        {
            int index = _page * QuestRows + row;
            // Rewards wait until the party is back in town.
            if (_questRun == null && index < _questList.Length) Try(_profile.Claim(_questList[index]));
        }

        private void RefreshQuests()
        {
            _questGold.text = _questRun == null ? GoldText : "";
            _questPage.text = $"Page {_page + 1} of {QuestPages}     {Quest.All.Count(_profile.IsClaimed)} of {Quest.All.Count} done";
            for (int i = 0; i < _questRows.Length; i++)
            {
                int index = _page * QuestRows + i;
                // An empty place stays on screen, so a gamepad always has somewhere to go.
                bool isUsed = index < _questList.Length;
                QuestRow row = _questRows[i];
                row.Progress.parent.gameObject.SetActive(isUsed);
                if (isUsed) DrawQuest(row, _questList[index]);
                else row.Row.Title.text = row.Row.Body.text = row.Row.Cost.text = row.Reward.text = "";
            }

            _titlePanel.SetActive(_questRun == null);
            for (int i = 0; i < _titles.Length; i++)
            {
                HeroProgress hero = _profile.Party[i];
                _titles[i].Portrait.sprite = PortraitOf(hero);
                string title = Profile.EpithetOf(hero);
                _titles[i].Name.text = $"{Profile.NameOf(hero)}\n<size=20><color=#ffd966>{title ?? (hero.Titles.Count > 0 ? "" : "No title yet")}</color></size>";
            }
        }

        private void DrawQuest(QuestRow row, Quest quest)
        {
            bool isClaimed = _profile.IsClaimed(quest);
            int progress = _profile.ProgressOf(quest, _questRun);
            bool isDone = progress >= quest.Target;
            row.Row.Title.text = quest.Name;
            row.Row.Title.color = isClaimed ? UiKit.Muted : Color.white;
            row.Row.Body.text = quest.Goal;
            row.Row.Body.color = isClaimed ? UiKit.Muted : Color.white;
            row.Reward.text = DescribeReward(quest);
            row.Reward.color = isClaimed ? UiKit.Muted : UiKit.Gold;
            row.Progress.localScale = new Vector3((float)progress / quest.Target, 1f, 1f);
            row.ProgressFill.color = isClaimed ? Done : UiKit.Gold;

            Text status = row.Row.Cost;
            bool isLost = _questRun != null && !isDone && quest.IsLostIn(_questRun);
            status.text = isClaimed ? "Done"
                : isDone ? _questRun == null ? "Claim!" : "Reward in town"
                : isLost ? "Not this run"
                : $"{progress:N0} of {quest.Target:N0}";
            status.color = isClaimed ? Done : isDone ? UiKit.Gold : isLost ? CannotAfford : UiKit.Muted;
        }

        private static string DescribeReward(Quest quest)
        {
            if (quest.Card != null) return $"New {quest.Card.Class} card, {quest.Card.Name}: {quest.Card.Description}";
            string gold = $"{quest.Gold:N0} gold";
            return quest.Title.Length == 0 ? gold : $"{gold}, and the party earns the title \"{quest.Title}\"";
        }

        /// <summary>One line for the end of a run. Empty if it finished no quest.</summary>
        private static string DescribeQuests(IReadOnlyList<Quest> quests)
        {
            if (quests.Count == 0) return "";
            string what = quests.Count > 3 ? $"{quests.Count} quests done!"
                : $"{(quests.Count == 1 ? "Quest" : "Quests")} done: {string.Join(", ", quests.Select(q => q.Name))}.";
            return $"{what} {(quests.Count == 1 ? "The reward waits" : "The rewards wait")} at the quest board.";
        }
    }
}

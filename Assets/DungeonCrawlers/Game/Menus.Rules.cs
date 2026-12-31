using System;
using System.Linq;
using DungeonCrawlers.Sim;
using UnityEngine;
using UnityEngine.UI;

namespace DungeonCrawlers.Game
{
    // What changes a whole run: omens at the fortune teller, patron gods at the temple and oaths at the dungeon gate.
    public sealed partial class Menus
    {
        private const int OmenCards = 3;

        /// <summary>A card in a golden frame while it is chosen.</summary>
        private sealed class RuleCard
        {
            public Image Frame;
            public Card Card;
        }

        private sealed class OathRow
        {
            public Image Frame;
            public Row Row;
        }

        private readonly RuleCard[] _omens = new RuleCard[OmenCards];
        private readonly RuleCard[] _patrons = new RuleCard[RunRule.Patrons.Count];
        private readonly OathRow[] _oaths = new OathRow[RunRule.Oaths.Count];
        private readonly Text[] _giftNames = new Text[4];
        private readonly Text[] _gifts = new Text[4];
        private Text _noGod;
        private GameObject _fortuneScreen;
        private GameObject _templeScreen;
        private GameObject _oathScreen;
        private Text _fortuneGold;
        private Text _templeGold;
        private Text _newOmens;
        private Text _oathReward;

        private string OathsAtGate
        {
            get
            {
                if (!_profile.RulesAreOpen) return "<color=#8b9bb4>Oaths after\nfirst boss</color>";
                int sworn = _profile.Oaths.Count();
                return sworn == 0 ? "Swear\noaths" : $"{RuleInfo.CountOaths(sworn)}\n<color=#ffd966>+{_profile.OathReward}% gold</color>";
            }
        }

        /// <summary>Goes to the oaths as if their button at the gate was pressed.</summary>
        public void OpenOaths() => OpenRules(_oathScreen, _oaths[0].Row.Button);

        /// <summary>Does nothing until the first boss is beaten, which the button says.</summary>
        private void OpenRules(GameObject screen, Button first)
        {
            if (_profile.RulesAreOpen) Show(screen, first);
        }

        private void BuildRuleScreens()
        {
            _fortuneScreen = Room("Fortune screen", "Fortune teller");
            _fortuneGold = AddHeader(_fortuneScreen);
            Explain(_fortuneScreen, "Take one omen for the next run, or none. Afterwards three new ones are drawn.");
            for (int i = 0; i < _omens.Length; i++)
            {
                int index = i;
                _omens[i] = AddRuleCard(_fortuneScreen, i, 370f, 23, () => Try(_profile.SwitchOmen(_profile.Omens.ElementAt(index))));
                WithTip(_omens[i].Card.Button, () => TellOmen(_profile.Omens.ElementAt(index)));
            }

            _newOmens = WithTip(TextButton(_fortuneScreen.transform, "", new Vector2(0f, 56f), 520f, () => Try(_profile.BuyNewOmens())), "Pays to replace all three omens, the one you have taken as well.")
                .GetComponentInChildren<Text>();

            _templeScreen = Room("Temple screen", "Temple");
            _templeGold = AddHeader(_templeScreen);
            Explain(_templeScreen, "Pray to one god, or none. On every second level, one of your cards is theirs and helps the whole party.");
            for (int i = 0; i < _patrons.Length; i++)
            {
                RunRule patron = RunRule.Patrons[i];
                _patrons[i] = AddRuleCard(_templeScreen, i, 260f, 23, () => Try(_profile.SwitchPatron(patron)));
                WithTip(_patrons[i].Card.Button, () => TellPatron(patron));
            }

            _noGod = Heading(_templeScreen, 26, -520f);
            _noGod.text = "Press a god to see their four gifts.";
            for (int i = 0; i < _gifts.Length; i++)
            {
                var place = new Vector2(i % 2 == 0 ? -309f : 309f, -432f - i / 2 * 136f);
                _giftNames[i] = _kit.Label(_templeScreen.transform, 28, TextAnchor.UpperLeft);
                UiKit.Place(_giftNames[i].rectTransform, Top, place, new Vector2(590f, 36f));
                _gifts[i] = _kit.Label(_templeScreen.transform, 24, TextAnchor.UpperLeft, true);
                UiKit.Place(_gifts[i].rectTransform, Top, place - new Vector2(0f, 38f), new Vector2(590f, 88f));
            }

            _oathScreen = Room("Oath screen", "Oaths");
            BackButton(_oathScreen, () => Show(_gateScreen, _start));
            Explain(_oathScreen, "Swear as many as you dare. They hold for every run until you take them back.");
            for (int i = 0; i < _oaths.Length; i++) _oaths[i] = AddOathRow(i);
            _oathReward = Heading(_oathScreen, 28, -620f);
            _oathReward.color = UiKit.Gold;
        }

        private void Explain(GameObject screen, string text)
        {
            Text label = Heading(screen, 22, -92f);
            label.color = UiKit.Muted;
            label.text = text;
        }

        private RuleCard AddRuleCard(GameObject screen, int index, float height, int bodySize, Action onClick)
        {
            var size = new Vector2(396f, height);
            var position = new Vector2((index - 1) * 412f, -140f);
            Image frame = ChosenFrame(screen.transform, "Chosen rule");
            UiKit.Place(frame.rectTransform, Top, position + new Vector2(0f, 5f), size + new Vector2(10f, 10f));
            Card card = AddCard(screen.transform, 0f, size, bodySize, onClick);
            UiKit.Place((RectTransform)card.Button.transform, Top, position, size);
            return new RuleCard { Frame = frame, Card = card };
        }

        private OathRow AddOathRow(int index)
        {
            var size = new Vector2(534f, 138f);
            var position = new Vector2(index % 2 == 0 ? -276f : 276f, -144f - index / 2 * 156f);
            Image frame = ChosenFrame(_oathScreen.transform, "Sworn oath");
            UiKit.Place(frame.rectTransform, Top, position + new Vector2(0f, 5f), size + new Vector2(10f, 10f));
            RunRule oath = RunRule.Oaths[index];
            Row row = AddRow(_oathScreen.transform, Vector2.zero, size, 25, 21, () => Try(_profile.SwitchOath(oath)));
            UiKit.Place((RectTransform)row.Button.transform, Top, position, size);
            Image seal = _kit.Portrait(row.Button.transform, "Seal");
            seal.sprite = _kit.Art.Of(oath);
            UiKit.Place(seal.rectTransform, TopLeft, new Vector2(12f, -26f), Vector2.one * 84f);
            UiKit.Place(row.Title.rectTransform, TopLeft, new Vector2(110f, -14f), new Vector2(300f, 34f));
            UiKit.Place(row.Cost.rectTransform, TopRight, new Vector2(-14f, -16f), new Vector2(120f, 30f));
            UiKit.Place(row.Body.rectTransform, TopLeft, new Vector2(110f, -52f), new Vector2(410f, 78f));
            row.Title.text = oath.Name;
            row.Body.text = oath.Description;
            row.Cost.text = $"+{oath.Reward}%";
            row.Cost.color = UiKit.Gold;
            return new OathRow { Frame = frame, Row = row };
        }

        private void RefreshRulePlaces()
        {
            bool isOpen = _profile.RulesAreOpen;
            const string closed = "Beat the first boss";
            SetPlace(6, "Take an omen that changes the next run.",
                !isOpen ? closed : _profile.Omen?.Name ?? "Three omens drawn", isOpen && _profile.Omen != null);
            SetPlace(7, "Pray to a god who adds cards to your runs.",
                !isOpen ? closed : _profile.Patron != null ? $"You follow {_profile.Patron.Name}" : "You follow no god", isOpen && _profile.Patron != null);
        }

        private void RefreshOmens()
        {
            _fortuneGold.text = GoldText;
            RunRule[] omens = _profile.Omens.ToArray();
            for (int i = 0; i < _omens.Length; i++)
                DrawRule(_omens[i], omens[i], omens[i] == _profile.Omen, "Taken for the next run", "Press to take", omens[i].Description);
            _newOmens.text = $"Draw three others: {Profile.NewOmensPrice} gold";
            _newOmens.color = _profile.CanBuyNewOmens ? Color.white : CannotAfford;
        }

        private void RefreshPatrons()
        {
            _templeGold.text = GoldText;
            for (int i = 0; i < _patrons.Length; i++)
            {
                RunRule patron = RunRule.Patrons[i];
                DrawRule(_patrons[i], patron, patron == _profile.Patron, "You follow this god", "Press to pray", patron.Description);
            }

            // Only one god at a time, in letters large enough for a phone.
            PatronCard[] cards = PatronCard.Of(_profile.Patron).ToArray();
            _noGod.enabled = cards.Length == 0;
            for (int i = 0; i < _gifts.Length; i++)
            {
                _giftNames[i].enabled = _gifts[i].enabled = i < cards.Length;
                if (i >= cards.Length) continue;
                _giftNames[i].text = cards[i].Name;
                _giftNames[i].color = RuleInfo.ColorOf(cards[i].Patron);
                _gifts[i].text = cards[i].Describe(1) + ".";
            }
        }

        private void DrawRule(RuleCard view, RunRule rule, bool isChosen, string chosen, string invitation, string body)
        {
            view.Frame.enabled = isChosen;
            ShowCard(view.Card, _kit.Art.Of(rule), rule.Name, RuleInfo.ColorOf(rule), isChosen ? chosen : invitation, body);
            view.Card.Subtitle.color = isChosen ? UiKit.Gold : UiKit.Muted;
        }

        private void RefreshOaths()
        {
            for (int i = 0; i < _oaths.Length; i++)
            {
                bool isSworn = _profile.HasSworn(RunRule.Oaths[i]);
                _oaths[i].Frame.enabled = isSworn;
                _oaths[i].Row.Title.color = isSworn ? UiKit.Gold : Color.white;
            }

            int reward = _profile.OathReward;
            _oathReward.text = reward == 0 ? $"Every {SimConfig.RewardPerRuneStone}% also brings one more rune stone from every boss."
                : $"Sworn: {RuleInfo.DescribeReward(reward)}";
        }

        private void ShowPatronCard(Card view, UpgradeChoice choice)
        {
            PatronCard card = choice.PatronCard;
            ShowCard(view, _kit.Art.Of(card.Patron), card.Name, RuleInfo.ColorOf(card.Patron),
                $"For everyone, level {choice.NextLevel} of {PatronCard.MaxLevel}", card.Describe(choice.NextLevel) + ".");
            view.Hint.color = RuleInfo.ColorOf(card.Patron);
            view.Hint.text = $"A gift from {card.Patron.Name}";
        }
    }
}

using System;
using DungeonCrawlers.Sim;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace DungeonCrawlers.Game
{
    /// <summary>The party picker, the upgrade cards and the end of a run. At most one is open.</summary>
    public sealed class Menus : MonoBehaviour
    {
        /// <summary>A menu that pops up mid-fight ignores input this long, so a stray press cannot choose.</summary>
        private const float GuardSeconds = 0.4f;

        private const int CardCount = 3;
        private static readonly string[] Places = { "Front", "Left", "Back", "Right" };
        private static readonly string[] TotalColumns = { "", "Damage", "Healed", "Blocked", "Frozen" };
        private static readonly Vector2 Centre = new Vector2(0.5f, 0.5f);
        private static readonly Vector2 Top = new Vector2(0.5f, 1f);
        private static readonly Vector2 Bottom = new Vector2(0.5f, 0f);

        private sealed class Card
        {
            public Button Button;
            public Image Portrait;
            public Text Title;
            public Text Subtitle;
            public Text Body;
        }

        private readonly Card[] _slots = new Card[CombatSim.PartySize];
        private readonly Card[] _upgrades = new Card[CardCount];
        private UiKit _kit;
        private GameObject _partyScreen;
        private GameObject _upgradeScreen;
        private GameObject _endScreen;
        private Text _upgradeTitle;
        private Text _endTitle;
        private Text _endDetails;
        private readonly Text[,] _totals = new Text[CombatSim.PartySize + 1, TotalColumns.Length];
        private Button _start;
        private Button _again;

        private CanvasGroup _group;
        private GameObject _open;
        private Button _firstButton;
        private float _guardUntil;
        private int _shownLevel;

        public event Action<int> SlotClicked;
        public event Action StartClicked;
        public event Action<int> UpgradeChosen;
        public event Action ChangePartyClicked;

        public bool IsOpen => _open != null;

        public void Build(UiKit kit)
        {
            _kit = kit;
            _group = gameObject.AddComponent<CanvasGroup>();
            BuildPartyScreen();
            BuildUpgradeScreen();
            BuildEndScreen();
        }

        public void ShowParty(HeroClass[] party)
        {
            for (int i = 0; i < _slots.Length; i++)
            {
                HeroInfo info = HeroInfo.For(party[i]);
                _slots[i].Portrait.sprite = _kit.Art.Heroes[(int)party[i]];
                _slots[i].Title.text = party[i].ToString();
                _slots[i].Title.color = info.Color;
                _slots[i].Body.text = info.Summary;
            }

            if (_open != _partyScreen) Open(_partyScreen, _start, 0f);
        }

        public void ShowUpgrades(CombatSim sim)
        {
            if (_open == _upgradeScreen && _shownLevel == sim.Level) return;
            _shownLevel = sim.Level;
            _upgradeTitle.text = $"Level {sim.Level}: choose an upgrade";
            for (int i = 0; i < _upgrades.Length; i++)
            {
                bool offered = i < sim.Choices.Count;
                _upgrades[i].Button.gameObject.SetActive(offered);
                if (!offered) continue;

                UpgradeChoice choice = sim.Choices[i];
                HeroClass heroClass = choice.Upgrade.Class;
                _upgrades[i].Portrait.sprite = _kit.Art.Heroes[(int)heroClass];
                _upgrades[i].Title.text = choice.Upgrade.Name;
                _upgrades[i].Title.color = HeroInfo.For(heroClass).Color;
                // The place tells two heroes of the same class apart.
                _upgrades[i].Subtitle.text = $"{Places[choice.HeroIndex]} {heroClass}, level {choice.NextLevel} of {Upgrade.MaxLevel}";
                _upgrades[i].Body.text = choice.Upgrade.Description;
            }

            Open(_upgradeScreen, _upgrades[0].Button, GuardSeconds);
        }

        public void ShowEnd(CombatSim sim)
        {
            if (_open == _endScreen) return;
            bool won = sim.Outcome == RunOutcome.Won;
            _endTitle.text = won ? "Victory!" : "The party has fallen";
            _endTitle.color = won ? UiKit.Gold : new Color(1f, 0.45f, 0.4f);
            string story = won ? "The Bone King is defeated."
                : sim.BossHealth >= 0f ? $"The Bone King had {Mathf.CeilToInt(sim.BossHealth * 100f)}% health left."
                : $"The Bone King arrives at {UiKit.Clock(sim.Config.BossSeconds)}.";
            _endDetails.text = $"{story}\nTime {UiKit.Clock(sim.Time)}     Level {sim.Level}     {sim.Kills} kills";
            for (int i = 0; i < sim.Heroes.Length; i++)
            {
                Hero hero = sim.Heroes[i];
                _totals[i + 1, 0].text = hero.Class.ToString();
                _totals[i + 1, 0].color = HeroInfo.For(hero.Class).Color;
                ShowTotal(_totals[i + 1, 1], hero.DamageDealt);
                ShowTotal(_totals[i + 1, 2], hero.HealthRestored);
                ShowTotal(_totals[i + 1, 3], hero.DamageBlocked);
                ShowTotal(_totals[i + 1, 4], hero.EnemiesFrozen);
            }

            Open(_endScreen, _again, GuardSeconds * 2f);
        }

        private static void ShowTotal(Text label, float value)
        {
            label.text = value < 1f ? "-" : value.ToString("N0");
            label.color = value < 1f ? UiKit.Muted : Color.white;
        }

        public void Close()
        {
            if (_open == null) return;
            _open.SetActive(false);
            _open = null;
            EventSystem.current.SetSelectedGameObject(null);
        }

        private void Open(GameObject screen, Button first, float guardSeconds)
        {
            if (_open != null) _open.SetActive(false);
            EventSystem.current.SetSelectedGameObject(null);
            _open = screen;
            _open.SetActive(true);
            _firstButton = first;
            _guardUntil = Time.unscaledTime + guardSeconds;
            _group.interactable = guardSeconds <= 0f;
        }

        private void Update()
        {
            if (_open == null || Time.unscaledTime < _guardUntil) return;
            _group.interactable = true;
            // Tapping the background clears the selection, which would leave a gamepad with nothing to move.
            if (EventSystem.current.currentSelectedGameObject == null) _firstButton.Select();
        }

        private void BuildPartyScreen()
        {
            _partyScreen = Screen("Party screen", 0.95f);
            Heading(_partyScreen, 44, -40f).text = "Choose your party";
            Text hint = Heading(_partyScreen, 24, -100f);
            hint.text = "Select a hero to swap their class. You can bring the same class more than once.";
            hint.color = UiKit.Muted;

            for (int i = 0; i < _slots.Length; i++)
            {
                int index = i;
                _slots[i] = AddCard(_partyScreen.transform, (i - 1.5f) * 292f, new Vector2(276f, 400f), 22,
                    () => SlotClicked?.Invoke(index));
                _slots[i].Subtitle.text = Places[i];
            }

            _start = TextButton(_partyScreen.transform, "Enter the dungeon", new Vector2(0f, 32f), 360f, () => StartClicked?.Invoke());
        }

        private void BuildUpgradeScreen()
        {
            _upgradeScreen = Screen("Upgrade screen", 0.6f);
            _upgradeTitle = Heading(_upgradeScreen, 40, -70f);
            _upgradeTitle.color = UiKit.Gold;
            for (int i = 0; i < _upgrades.Length; i++)
            {
                int index = i;
                _upgrades[i] = AddCard(_upgradeScreen.transform, (i - 1) * 372f, new Vector2(350f, 320f), 26,
                    () => UpgradeChosen?.Invoke(index));
            }
        }

        private void BuildEndScreen()
        {
            _endScreen = Screen("End screen", 0.9f);
            _endTitle = Heading(_endScreen, 56, -60f);
            _endDetails = Heading(_endScreen, 28, -140f);
            for (int row = 0; row < _totals.GetLength(0); row++)
            for (int column = 0; column < TotalColumns.Length; column++)
            {
                Text cell = _kit.Label(_endScreen.transform, 28, TextAnchor.UpperCenter);
                UiKit.Place(cell.rectTransform, Top, new Vector2((column - 2) * 170f, -250f - row * 46f), new Vector2(160f, 40f));
                cell.text = row == 0 ? TotalColumns[column] : "";
                cell.color = UiKit.Muted;
                _totals[row, column] = cell;
            }

            _again = TextButton(_endScreen.transform, "Play again", new Vector2(-170f, 60f), 300f, () => StartClicked?.Invoke());
            TextButton(_endScreen.transform, "Change party", new Vector2(170f, 60f), 300f, () => ChangePartyClicked?.Invoke());
        }

        private GameObject Screen(string label, float darkness)
        {
            Image shade = _kit.Box(transform, label, new Color(0.04f, 0.03f, 0.07f, darkness));
            // Blocks the fight buttons underneath.
            shade.raycastTarget = true;
            UiKit.Fill(shade.rectTransform);
            shade.gameObject.SetActive(false);
            return shade.gameObject;
        }

        private Text Heading(GameObject screen, int size, float y)
        {
            Text label = _kit.Label(screen.transform, size, TextAnchor.UpperCenter);
            UiKit.Place(label.rectTransform, Top, new Vector2(0f, y), new Vector2(1100f, 60f));
            return label;
        }

        private Card AddCard(Transform parent, float x, Vector2 size, int bodySize, Action onClick)
        {
            Button button = _kit.MenuButton(parent, Centre, new Vector2(x, 0f), size, onClick);
            var card = new Card
            {
                Button = button,
                Portrait = _kit.Box(button.transform, "Portrait", Color.white),
                Title = _kit.Label(button.transform, 32, TextAnchor.UpperCenter),
                Subtitle = _kit.Label(button.transform, 22, TextAnchor.UpperCenter),
                Body = _kit.Label(button.transform, bodySize, TextAnchor.UpperCenter, true)
            };
            card.Subtitle.color = UiKit.Muted;
            float width = size.x - 28f;
            UiKit.Place(card.Portrait.rectTransform, Top, new Vector2(0f, -16f), new Vector2(84f, 84f));
            UiKit.Place(card.Title.rectTransform, Top, new Vector2(0f, -106f), new Vector2(width, 40f));
            UiKit.Place(card.Subtitle.rectTransform, Top, new Vector2(0f, -146f), new Vector2(width, 30f));
            UiKit.Place(card.Body.rectTransform, Top, new Vector2(0f, -188f), new Vector2(width, size.y - 200f));
            return card;
        }

        private Button TextButton(Transform parent, string text, Vector2 offset, float width, Action onClick)
        {
            Button button = _kit.MenuButton(parent, Bottom, offset, new Vector2(width, 84f), onClick);
            Text label = _kit.Label(button.transform, 32, TextAnchor.MiddleCenter);
            UiKit.Fill(label.rectTransform);
            label.text = text;
            return button;
        }
    }
}

using System;
using System.Linq;
using DungeonCrawlers.Sim;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace DungeonCrawlers.Game
{
    /// <summary>The main menu, the town, the upgrade cards, the pause menu and the end of a run. At most one screen is open.</summary>
    public sealed partial class Menus : MonoBehaviour
    {
        /// <summary>A menu that pops up mid-fight ignores input this long, so a stray press cannot choose.</summary>
        private const float GuardSeconds = 0.4f;

        private const int CardCount = 3;
        private static readonly string[] Places = { "Front", "Left", "Back", "Right" };
        private static readonly string[] TotalColumns = { "", "Damage", "Healed", "Blocked", "Frozen", "Level" };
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

            /// <summary>Only used by the upgrade and shrine cards.</summary>
            public Text Hint;
        }

        private readonly Card[] _upgrades = new Card[CardCount];
        private UiKit _kit;
        private GameObject _upgradeScreen;
        private GameObject _endScreen;
        private Text _upgradeTitle;
        private Text _endTitle;
        private Text _endDetails;
        private Text _endTechniques;
        private Text _endQuests;
        private readonly Text[,] _totals = new Text[CombatSim.PartySize + 1, TotalColumns.Length];
        private Button _again;
        private Text _againLabel;

        private CanvasGroup _group;
        private GameObject _open;
        private Button _firstButton;

        /// <summary>No button is highlighted until a stick or key is used, because it would look like a hint.</summary>
        private bool _waitsForKeys;
        private float _guardUntil;
        private int _shownLevel;

        public event Action StartClicked;
        public event Action<int> UpgradeChosen;
        public event Action TownClicked;

        public bool IsOpen => _open != null;

        public void Build(UiKit kit)
        {
            _kit = kit;
            _group = gameObject.AddComponent<CanvasGroup>();
            BuildSystemScreens();
            BuildTown();
            BuildUpgradeScreen();
            BuildRiddleScreen();
            BuildExitScreen();
            BuildEndScreen();
            BuildTechniqueScreens();
            BuildTraitScreen();
            BuildMusicScreen();
        }

        public void ShowUpgrades(CombatSim sim)
        {
            if (_open == _upgradeScreen && _shownLevel == sim.Level && _shownShrine == null) return;
            _shownShrine = null;
            _shownLevel = sim.Level;
            _upgradeTitle.text = "Choose an upgrade for this run";
            for (int i = 0; i < _upgrades.Length; i++)
            {
                bool offered = i < sim.Choices.Count;
                _upgrades[i].Button.gameObject.SetActive(offered);
                if (!offered) continue;

                UpgradeChoice choice = sim.Choices[i];
                if (choice.PatronCard != null)
                {
                    ShowPatronCard(_upgrades[i], choice);
                    continue;
                }

                HeroClass heroClass = choice.Upgrade.Class;
                _upgrades[i].Portrait.sprite = _kit.Art.Hero(heroClass, sim.Heroes[choice.HeroIndex].Race);
                _upgrades[i].Title.text = choice.Upgrade.Name;
                _upgrades[i].Title.color = HeroInfo.For(heroClass).Color;
                // The place tells two heroes of the same class apart.
                _upgrades[i].Subtitle.text = $"{Places[choice.HeroIndex]} {heroClass}, level {choice.NextLevel} of {Upgrade.MaxLevel}";
                _upgrades[i].Body.text = HeroInfo.Describe(choice.Upgrade, sim.Heroes[choice.HeroIndex].Stats);
                DescribeTechnique(_upgrades[i], choice, sim);
            }

            Open(_upgradeScreen, _upgrades[0].Button, GuardSeconds);
        }

        public void ShowEnd(CombatSim sim, Profile profile, bool openedDepth)
        {
            if (_open == _endScreen) return;
            bool won = sim.Outcome == RunOutcome.Won;
            _endTitle.text = won ? "Victory!" : sim.IsEscaping ? "Lost on the way out" : "The party has fallen";
            PlaySound(won ? SoundKind.Victory : SoundKind.Defeat);
            _endTitle.color = won ? UiKit.Gold : new Color(1f, 0.45f, 0.4f);
            string boss = sim.Config.Dungeon.BossName;
            string opened = openedDepth ? $"{Depths.DungeonAt(profile.Data.DeepestDepth).Name} is open! " : "";
            string story = sim.BossesBeaten > 0 ? DescribeBosses(sim, opened)
                : sim.BossHealth >= 0f ? $"{boss} had {Mathf.CeilToInt(sim.BossHealth * 100f)}% health left."
                : $"{boss} arrives at {UiKit.Clock(sim.Config.BossSeconds)}.";
            _endDetails.text = $"{story}\nTime {UiKit.Clock(sim.Time)}     {sim.Kills} kills     {sim.ChestsOpened} of {sim.ChestsSeen} chests     " + (sim.IsPractice ? "Stress tests earn nothing" : $"{(int)sim.Gold:N0} gold" + (won && sim.Sack >= 1f ? $", {sim.Sack:N0} from hoards" : " earned"));
            if (sim.Cage?.IsOpen == true && !sim.IsPractice) _endDetails.text += $"\n{HeroInfo.Introduce(sim.Cage.Captive)} has joined your heroes.";
            _againLabel.text = $"Enter depth {profile.Data.ChosenDepth}";
            for (int i = 0; i < sim.Heroes.Length; i++)
            {
                Hero hero = sim.Heroes[i];
                _totals[i + 1, 0].text = hero.Class.ToString();
                _totals[i + 1, 0].color = HeroInfo.For(hero.Class).Color;
                ShowTotal(_totals[i + 1, 1], hero.DamageDealt);
                ShowTotal(_totals[i + 1, 2], hero.HealthRestored);
                ShowTotal(_totals[i + 1, 3], hero.DamageBlocked);
                ShowTotal(_totals[i + 1, 4], hero.EnemiesFrozen);
                bool grew = hero.Level > hero.StartingLevel && !sim.IsPractice;
                _totals[i + 1, 5].text = grew ? $"{hero.StartingLevel} to {hero.Level}" : hero.StartingLevel.ToString();
                _totals[i + 1, 5].color = grew ? UiKit.Gold : Color.white;
            }

            _endTechniques.text = $"{DescribeTechniques(sim)}\n{string.Join("     ", new[] { ShrineInfo.Summary(sim), sim.IsPractice ? "" : EquipmentInfo.Summary(sim.RuneStones) }.Where(t => t != ""))}".Trim();
            if (!sim.IsPractice) _endTechniques.text = $"{_endTechniques.text}\n{ItemInfo.Summary(sim.FoundItems)}".Trim();
            _endQuests.text = DescribeQuests(profile.QuestsDoneInRun);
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

        private void Open(GameObject screen, Button first, float guardSeconds, bool waitsForKeys = false)
        {
            if (_open != null) _open.SetActive(false);
            EventSystem.current.SetSelectedGameObject(null);
            _open = screen;
            _open.SetActive(true);
            _firstButton = first;
            _waitsForKeys = waitsForKeys;
            _guardUntil = Time.unscaledTime + guardSeconds;
            _group.interactable = guardSeconds <= 0f;
        }

        private void Update()
        {
            if (_open == null || Time.unscaledTime < _guardUntil) return;
            _group.interactable = true;
            // Tapping the background clears the selection, which would leave a gamepad with nothing to move.
            if (!_waitsForKeys && EventSystem.current.currentSelectedGameObject == null) _firstButton.Select();
        }

        /// <summary>After the event system has dealt with the same push of the stick, or it would skip the first button.</summary>
        private void LateUpdate()
        {
            if (_open == null || !_waitsForKeys || !_group.interactable || EventSystem.current.currentSelectedGameObject != null) return;
            if (EventSystem.current.currentInputModule is InputSystemUIInputModule module && module.move?.action != null
                && module.move.action.ReadValue<Vector2>().sqrMagnitude > 0.25f) _firstButton.Select();
        }

        private void BuildUpgradeScreen()
        {
            _upgradeScreen = Screen("Upgrade screen", 0.6f);
            _upgradeTitle = Heading(_upgradeScreen, 40, -70f);
            _upgradeTitle.color = UiKit.Gold;
            SmallButton(_upgradeScreen.transform, TopRight, "Pause", new Vector2(-20f, -24f), new Vector2(120f, 60f),
                () => PauseClicked?.Invoke());
            for (int i = 0; i < _upgrades.Length; i++)
            {
                int index = i;
                _upgrades[i] = AddCard(_upgradeScreen.transform, (i - 1) * 372f, new Vector2(350f, 400f), 26,
                    () =>
                    {
                        PlaySound(SoundKind.Choose);
                        UpgradeChosen?.Invoke(index);
                    });
                Text hint = _kit.Label(_upgrades[i].Button.transform, 22, TextAnchor.LowerCenter);
                UiKit.Place(hint.rectTransform, Bottom, new Vector2(0f, 16f), new Vector2(322f, 60f));
                _upgrades[i].Hint = hint;
            }
        }

        private void BuildEndScreen()
        {
            _endScreen = Screen("End screen", 0.9f);
            // The fight stays visible around the results, but not behind the numbers.
            Image panel = _kit.Box(_endScreen.transform, "Results", new Color(0.08f, 0.07f, 0.12f, 0.92f));
            UiKit.Place(panel.rectTransform, Top, new Vector2(0f, -36f), new Vector2(1080f, 540f));
            _endTitle = Heading(_endScreen, 56, -60f);
            _endDetails = Heading(_endScreen, 28, -140f);
            _endTechniques = Heading(_endScreen, 24, -454f);
            _endTechniques.horizontalOverflow = HorizontalWrapMode.Wrap;
            _endTechniques.rectTransform.sizeDelta = new Vector2(1040f, 110f);
            _endTechniques.color = UiKit.Gold;
            for (int row = 0; row < _totals.GetLength(0); row++)
            for (int column = 0; column < TotalColumns.Length; column++)
            {
                Text cell = _kit.Label(_endScreen.transform, 28, TextAnchor.UpperCenter);
                UiKit.Place(cell.rectTransform, Top, new Vector2((column - 2.5f) * 170f, -244f - row * 42f), new Vector2(160f, 40f));
                cell.text = row == 0 ? TotalColumns[column] : "";
                cell.color = UiKit.Muted;
                _totals[row, column] = cell;
            }

            _again = TextButton(_endScreen.transform, "", new Vector2(-170f, 60f), 300f, () => StartClicked?.Invoke());
            TextButton(_endScreen.transform, "Back to town", new Vector2(170f, 60f), 300f, () => TownClicked?.Invoke());
            _againLabel = _again.GetComponentInChildren<Text>();
            _endQuests = _kit.Label(_endScreen.transform, 24, TextAnchor.MiddleCenter);
            _endQuests.color = UiKit.Gold;
            UiKit.Place(_endQuests.rectTransform, Bottom, new Vector2(0f, 14f), new Vector2(1200f, 36f));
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
                Portrait = _kit.Portrait(button.transform, "Portrait"),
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

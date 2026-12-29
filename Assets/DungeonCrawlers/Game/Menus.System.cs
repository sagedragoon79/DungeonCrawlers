using System;
using DungeonCrawlers.Sim;
using UnityEngine;
using UnityEngine.UI;

namespace DungeonCrawlers.Game
{
    // The main menu, the pause menu and the question asked before a run is given up.
    public sealed partial class Menus
    {
        private GameObject _mainScreen;
        private GameObject _pauseScreen;
        private GameObject _confirmScreen;
        private Button _play;
        private Button _resume;
        private Button _stay;
        private Text _pauseDetails;
        private Text _confirmTitle;
        private Text _confirmDetails;
        private Text _confirmLabel;
        private Action _confirmed;
        private Action _declined;
        private string _keptText;

        private const float MainMargin = 96f;
        private static readonly Color TitleGold = new Color32(0xfe, 0xae, 0x34, 0xff);

        public event Action MainMenuClicked;
        public event Action PauseClicked;
        public event Action ResumeClicked;
        public event Action LeaveClicked;
        public event Action QuitClicked;

        /// <summary>Apple does not want apps to close themselves, so an iPhone or iPad gets no quit button.</summary>
        private static bool CanQuit => Application.platform != RuntimePlatform.IPhonePlayer;

        public void ShowMain() => Open(_mainScreen, _play, 0f);

        public void ShowPause(CombatSim sim)
        {
            _pausedRun = sim;
            _pauseDetails.text = $"Time {UiKit.Clock(sim.Time)}     {sim.Kills} kills     {(int)sim.Gold:N0} gold\n<size=22>{RuleInfo.Summary(sim)}\n{ShrineInfo.Summary(sim)}</size>";
            _keptText = sim.IsPractice ? "Stress tests earn nothing." : "You keep the gold and experience earned so far.";
            if (sim.Sack >= 1f && !sim.IsPractice) _keptText = $"You keep what you earned, but not the {sim.Sack:N0} gold in the sack.";
            OpenPause();
        }

        /// <summary>What the back button of a phone, Escape or B does on the open screen.</summary>
        public void GoBack()
        {
            if (_open == null || Time.unscaledTime < _guardUntil) return;
            if (_open == _confirmScreen) _declined();
            else if (_open == _pauseScreen) ResumeClicked?.Invoke();
            else if (_open == _endScreen) TownClicked?.Invoke();
            else if (_open == _townScreen) MainMenuClicked?.Invoke();
            else if (_open == _mainScreen) AskToQuit();
            else if (_open == _techniqueScreen) _leaveTechniques();
            else if (_open == _traitScreen) _leaveTraits();
            else if (_open == _questScreen) _leaveQuests();
            else if (_open == _musicScreen) _leaveMusic();
            else if (_open == _oathScreen) Show(_gateScreen, _start);
            else if (_open == _learnedScreen) TechniqueSeen?.Invoke();
            // An upgrade has to be chosen, so there is no way back from the cards. The same goes for the gate.
            else if (_open != _upgradeScreen && _open != _exitScreen) Show(_townScreen, _places[0].Button);
        }

        /// <summary>
        /// What players know the game by. The product and company names in the project settings stay as they are,
        /// because they decide where saves are kept.
        /// </summary>
        private const string GameName = "Scoot. Loot. Boogie.";

        private void BuildSystemScreens()
        {
            BuildMainScreen();
            _pauseScreen = Screen("Pause screen", 0.8f);
            Ribbon(_pauseScreen, "Paused", -64f);
            _pauseDetails = Heading(_pauseScreen, 28, -132f);
            _resume = TextButton(_pauseScreen.transform, "Resume", new Vector2(0f, 396f), 400f, () => ResumeClicked?.Invoke(), _kit.Ui.Primary);
            TextButton(_pauseScreen.transform, "Techniques", new Vector2(-420f, 292f), 270f,
                () => ShowTechniques(Array.ConvertAll(_pausedRun.Heroes, h => h.Class), _pausedRun, OpenPause), null, "Link");
            TextButton(_pauseScreen.transform, "Party traits", new Vector2(-140f, 292f), 270f, () => ShowTraits(_pausedRun.Traits, OpenPause), null, "Gem");
            TextButton(_pauseScreen.transform, "Quests", new Vector2(140f, 292f), 270f, () => ShowQuests(_pausedRun, OpenPause), null, "Scroll");
            TextButton(_pauseScreen.transform, "Sound", new Vector2(420f, 292f), 270f, () => ShowMusic(OpenPause), null, "Sound");
            TextButton(_pauseScreen.transform, "Leave the run", new Vector2(0f, 188f), 400f,
                () => Ask("Leave this run?", $"The party returns to town. {_keptText}", "Leave", () => LeaveClicked?.Invoke(), OpenPause));
            if (CanQuit)
                TextButton(_pauseScreen.transform, "Quit game", new Vector2(0f, 84f), 400f,
                    () => Ask("Quit the game?", $"This run ends here. {_keptText}", "Quit", () => QuitClicked?.Invoke(), OpenPause));

            _confirmScreen = Screen("Confirm screen", 0.9f);
            GameObject middle = Middle(_confirmScreen);
            PixelFrame panel = _kit.Frame(middle.transform, "Question", _kit.Ui.Panel);
            UiKit.Place(panel.rectTransform, Centre, new Vector2(0f, 0f), new Vector2(960f, 340f));
            _confirmTitle = Ribbon(middle, "", -168f);
            _confirmDetails = Heading(middle, 28, -262f);
            _stay = TextButton(middle.transform, "Cancel", new Vector2(-170f, 222f), 300f, () => _declined());
            Button confirm = TextButton(middle.transform, "", new Vector2(170f, 222f), 300f, () => _confirmed(), _kit.Ui.Danger);
            _confirmLabel = confirm.GetComponentInChildren<Text>();
        }

        /// <summary>The picture keeps its left side dark for the name of the game and the buttons.</summary>
        private void BuildMainScreen()
        {
            _mainScreen = Screen("Main menu", 1f);
            if (_kit.Ui.MainMenu != null) _kit.Cover(_mainScreen.transform, _kit.Ui.MainMenu);
            string[] words = GameName.Split(' ');
            for (int i = 0; i < words.Length; i++)
            {
                Text word = _kit.Label(_mainScreen.transform, 116, TextAnchor.UpperLeft);
                UiKit.Place(word.rectTransform, TopLeft, new Vector2(MainMargin, -28f - i * 100f), new Vector2(560f, 134f));
                word.text = words[i];
                word.color = TitleGold;
                Outline outline = word.gameObject.AddComponent<Outline>();
                outline.effectColor = Night;
                outline.effectDistance = new Vector2(5f, -5f);
                Shadow edge = word.gameObject.AddComponent<Shadow>();
                edge.effectColor = Night;
                edge.effectDistance = new Vector2(0f, -7f);
            }

            float bottom = CanQuit ? 220f : 116f;
            _play = MainButton("Play", bottom, () => TownClicked?.Invoke(), _kit.Ui.Primary, "Swords");
            MainButton("Sound", bottom - 98f, ShowMusic, null, "Sound");
            if (CanQuit) MainButton("Quit game", bottom - 196f, () => QuitClicked?.Invoke(), null, "Door");
        }

        private Button MainButton(string text, float y, Action onClick, UiSkin skin, string icon)
        {
            Button button = TextButton(_mainScreen.transform, text, Vector2.zero, 360f, onClick, skin, icon);
            UiKit.Place((RectTransform)button.transform, Vector2.zero, new Vector2(MainMargin, y), new Vector2(360f, 84f));
            return button;
        }

        private void AddPauseButton(GameObject screen) =>
            IconButton(screen.transform, TopRight, "Pause", new Vector2(-20f, -24f), new Vector2(84f, 72f), () => PauseClicked?.Invoke());

        private void OpenPause() => Open(_pauseScreen, _resume, 0f);

        private void AskToQuit()
        {
            if (!CanQuit) return;
            Ask("Quit the game?", "Your progress is saved.", "Quit", () => QuitClicked?.Invoke(),
                () => Open(_mainScreen, _play, 0f));
        }

        /// <summary>Starts on the harmless answer, so pressing twice by accident loses nothing.</summary>
        private void Ask(string title, string details, string action, Action confirmed, Action declined)
        {
            SetRibbon(_confirmTitle, title);
            _confirmDetails.text = details;
            _confirmLabel.text = action;
            _confirmed = confirmed;
            _declined = declined;
            Open(_confirmScreen, _stay, 0f);
        }
    }
}

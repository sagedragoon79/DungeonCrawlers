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

        /// <summary>Pixels of the main menu's picture for each unit of a canvas that is 720 high.</summary>
        private const float PaintedScale = 1344f / 720f;

        /// <summary>Where the buttons start in the picture, in its pixels: right of the first torch.</summary>
        private const float PaintedLeft = 307f;
        private const float MainMargin = 40f;
        private static readonly Color PaintedInk = new Color32(0x52, 0x2a, 0x12, 0xff);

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
            else if (_open == _savesScreen) ShowMain();
            else if (_open == _techniqueScreen) _leaveTechniques();
            else if (_open == _traitScreen) _leaveTraits();
            else if (_open == _questScreen) _leaveQuests();
            else if (_open == _musicScreen) _leaveMusic();
            else if (_open == _smith.Screen && _showsBag) CloseBag();
            else if (_open == _oathScreen) Show(_gateScreen, _start);
            else if (_open == _gateScreen) OpenDungeons();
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
            WithTip(TextButton(_pauseScreen.transform, "Techniques", new Vector2(-420f, 292f), 270f,
                () => ShowTechniques(Array.ConvertAll(_pausedRun.Heroes, h => h.Class), _pausedRun, OpenPause), null, "Link"), "Attacks that two heroes do together, and how far this party is with learning them.");
            WithTip(TextButton(_pauseScreen.transform, "Party traits", new Vector2(-140f, 292f), 270f, () => ShowTraits(_pausedRun.Traits, OpenPause), null, "Gem"), "The bonuses this party has for its mix of classes and races.");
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

        /// <summary>
        /// Sean's picture, which keeps its left side dark for the name of the game and the buttons. Both are parts of
        /// their own, so they stay on the screen where a squarer one cuts off the sides of the picture.
        /// </summary>
        private void BuildMainScreen()
        {
            _mainScreen = Screen("Main menu", 1f);
            CoverImage picture = _kit.Cover(_mainScreen.transform, _kit.Ui.MainMenu);
            MovingPicture.Add(picture);
            MovingLights.Add(picture, _kit.Ui.MainMenuParts.One("Glow"));

            var column = new GameObject("Column", typeof(RectTransform));
            column.transform.SetParent(_mainScreen.transform, false);
            column.AddComponent<PictureColumn>().Begin(picture, PaintedLeft, MainMargin);
            Sprite name = _kit.Ui.MainMenuParts.One("Name");
            Image title = _kit.Box(column.transform, GameName, Color.white, name);
            // The dark edge of the letters reaches a little further left than the buttons.
            UiKit.Place(title.rectTransform, TopLeft, new Vector2(-12f, -40f), name.rect.size / PaintedScale);

            float bottom = CanQuit ? 219f : 122f;
            _play = MainButton(column.transform, "Play", "Play", bottom, () => PlayClicked?.Invoke());
            _play.GetComponentInChildren<Text>().color = PaintedInk;
            MainButton(column.transform, "Sound", "Sound", bottom - 97f, ShowMusic);
            if (CanQuit) MainButton(column.transform, "Quit game", "Quit", bottom - 194f, () => QuitClicked?.Invoke());
        }

        private Button MainButton(Transform column, string text, string look, float y, Action onClick)
        {
            Button button = _kit.PaintedButton(column, text, _kit.Ui.MainMenuParts.Frames(look), Vector2.zero, new Vector2(0f, y),
                new Vector2(360f, 79f), 24f / PaintedScale, onClick);
            Text label = _kit.Label(button.transform, 34, TextAnchor.MiddleCenter);
            label.font = _kit.Painted;
            label.text = text;
            UiKit.Fill(label.rectTransform);
            // In the middle of what the icon leaves free.
            label.rectTransform.offsetMin = new Vector2(56f, 0f);
            if (look != "Play") UiKit.Lift(label);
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

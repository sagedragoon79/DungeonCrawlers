using System;
using DungeonCrawlers.Sim;
using UnityEngine;
using UnityEngine.UI;

namespace DungeonCrawlers.Game
{
    // The main menu, the pause menu and the question asked before a run is given up.
    public sealed partial class Menus
    {
        private readonly Image[] _mainPortraits = new Image[CombatSim.PartySize];
        private readonly Text[] _mainNames = new Text[CombatSim.PartySize];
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

        public event Action MainMenuClicked;
        public event Action PauseClicked;
        public event Action ResumeClicked;
        public event Action LeaveClicked;
        public event Action QuitClicked;

        /// <summary>Apple does not want apps to close themselves, so an iPhone or iPad gets no quit button.</summary>
        private static bool CanQuit => Application.platform != RuntimePlatform.IPhonePlayer;

        public void ShowMain(Profile profile)
        {
            for (int i = 0; i < _mainPortraits.Length; i++)
            {
                HeroProgress hero = profile.Party[i];
                _mainPortraits[i].sprite = PortraitOf(hero);
                _mainNames[i].text = $"{Profile.NameOf(hero)}\n<color=#ffd966>{Profile.EpithetOf(hero)}</color>";
            }

            Open(_mainScreen, _play, 0f);
        }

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
            _mainScreen = Screen("Main menu", 1f);
            Text title = Heading(_mainScreen, 80, -90f);
            title.text = GameName;
            title.color = UiKit.Gold;
            for (int i = 0; i < _mainPortraits.Length; i++)
            {
                _mainPortraits[i] = _kit.Portrait(_mainScreen.transform, "Portrait");
                UiKit.Place(_mainPortraits[i].rectTransform, Top, new Vector2((i - 1.5f) * 190f, -218f), new Vector2(112f, 112f));
                _mainNames[i] = _kit.Label(_mainScreen.transform, 22, TextAnchor.UpperCenter);
                UiKit.Place(_mainNames[i].rectTransform, Top, new Vector2((i - 1.5f) * 190f, -334f), new Vector2(186f, 60f));
            }

            _play = TextButton(_mainScreen.transform, "Play", new Vector2(0f, 220f), 400f, () => TownClicked?.Invoke());
            TextButton(_mainScreen.transform, "Sound", new Vector2(0f, 116f), 400f, ShowMusic);
            if (CanQuit) TextButton(_mainScreen.transform, "Quit game", new Vector2(0f, 12f), 400f, () => QuitClicked?.Invoke());

            _pauseScreen = Screen("Pause screen", 0.8f);
            Heading(_pauseScreen, 56, -70f).text = "Paused";
            _pauseDetails = Heading(_pauseScreen, 28, -140f);
            _resume = TextButton(_pauseScreen.transform, "Resume", new Vector2(0f, 396f), 400f, () => ResumeClicked?.Invoke());
            TextButton(_pauseScreen.transform, "Team techniques", new Vector2(-420f, 292f), 270f,
                () => ShowTechniques(Array.ConvertAll(_pausedRun.Heroes, h => h.Class), _pausedRun, OpenPause));
            TextButton(_pauseScreen.transform, "Party traits", new Vector2(-140f, 292f), 270f, () => ShowTraits(_pausedRun.Traits, OpenPause));
            TextButton(_pauseScreen.transform, "Quests", new Vector2(140f, 292f), 270f, () => ShowQuests(_pausedRun, OpenPause));
            TextButton(_pauseScreen.transform, "Sound", new Vector2(420f, 292f), 270f, () => ShowMusic(OpenPause));
            TextButton(_pauseScreen.transform, "Leave the run", new Vector2(0f, 188f), 400f,
                () => Ask("Leave this run?", $"The party returns to town. {_keptText}", "Leave", () => LeaveClicked?.Invoke(), OpenPause));
            if (CanQuit)
                TextButton(_pauseScreen.transform, "Quit game", new Vector2(0f, 84f), 400f,
                    () => Ask("Quit the game?", $"This run ends here. {_keptText}", "Quit", () => QuitClicked?.Invoke(), OpenPause));

            _confirmScreen = Screen("Confirm screen", 0.9f);
            _confirmTitle = Heading(_confirmScreen, 56, -200f);
            _confirmDetails = Heading(_confirmScreen, 28, -290f);
            _stay = TextButton(_confirmScreen.transform, "Cancel", new Vector2(-170f, 240f), 300f, () => _declined());
            Button confirm = TextButton(_confirmScreen.transform, "", new Vector2(170f, 240f), 300f, () => _confirmed());
            _confirmLabel = confirm.GetComponentInChildren<Text>();
        }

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
            _confirmTitle.text = title;
            _confirmDetails.text = details;
            _confirmLabel.text = action;
            _confirmed = confirmed;
            _declined = declined;
            Open(_confirmScreen, _stay, 0f);
        }
    }
}

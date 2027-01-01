using System.Linq;
using DungeonCrawlers.Sim;
using UnityEngine;

namespace DungeonCrawlers.Game
{
    /// <summary>Runs the game: opens the menus, visits the town, feeds input to the simulation and hands its state to the view.</summary>
    public sealed class CombatGame : MonoBehaviour
    {
        /// <summary>After a long hitch the game slows down briefly instead of trying to catch up.</summary>
        private const int MaxStepsPerFrame = 5;

        [SerializeField] private Material _spriteMaterial;
        [SerializeField] private Camera _camera;

        private Profile _profile;
        private ProfileStore _store;
        private RunHistory _history;

        /// <summary>The save being played, counting from 1. In the main menu and in the demo it is 0, and nothing is saved.</summary>
        private int _slot;
        private PlayerInput _input;
        private CombatView _view;
        private Hud _hud;
        private SoundPlayer _sounds;
        private MusicPlayer _music;
        private DemoRun _demo;
        private bool _inTown;
        private bool _runFinished;
        private bool _paused;

        /// <summary>The run waits while the player reads about a new technique.</summary>
        private bool _celebrating;

        /// <summary>The new technique on screen. One card can teach several.</summary>
        private int _celebrated;
        private float _unspentTime;

        /// <summary>What the player chose last, which an oath can overrule for a run.</summary>
        private Formation _formation = Formation.Diamond;

        /// <summary>The deepest open depth when the run began.</summary>
        private int _deepestBefore;
        private Dungeon _newestBefore;
        private int _menuClosedFrame = -1;

        public CombatSim Sim { get; private set; }

        private void Awake()
        {
            Application.targetFrameRate = 60;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;

            // The demo brings its own progress and must never touch the player's.
            _demo = DemoRun.FromCommandLine();
            _store = new ProfileStore(_demo?.SaveFolder ?? Application.persistentDataPath);
            _history = _demo == null ? new RunHistory(Application.persistentDataPath) : null;
            // Stands in until the player picks a save.
            _profile = _demo?.Profile ?? new Profile();

            var config = new SimConfig();
            var art = new GameArt(config.Paladin.ArcDegrees, config.BossFanDegrees);
            _input = gameObject.AddComponent<PlayerInput>();
            _view = NewChild("View").AddComponent<CombatView>();
            _view.Build(art, _spriteMaterial, _camera);
            _hud = NewChild("HUD").AddComponent<Hud>();
            _hud.Build(art, _camera);
            _hud.FormationClicked += NextFormation;
            _hud.AutoCastClicked += ToggleAutoCast;
            _hud.HeroAutoCastClicked += ToggleAutoCast;
            _hud.PauseClicked += Pause;
            _hud.ScootClicked += () => Sim.RequestScoot();
            _hud.AbilityClicked += index => Sim.RequestCast(index);
            _sounds = NewChild("Sounds").AddComponent<SoundPlayer>();
            _sounds.Build(_demo != null);
            _hud.Menus.Sounds = _sounds;
            _music = NewChild("Music").AddComponent<MusicPlayer>();
            _music.Sounds = _sounds;
            _music.Build(_demo != null);
            _hud.Menus.Music = _music;
            _hud.Menus.PlayClicked += ShowSaves;
            _hud.Menus.SaveChosen += PlaySave;
            _hud.Menus.SaveDeleted += DeleteSave;
            _hud.Menus.PartyChanged += NewSim;
            _hud.Menus.ProfileChanged += Save;
            _hud.Menus.StartClicked += StartRun;
            _hud.Menus.UpgradeChosen += ChooseUpgrade;
            _hud.Menus.RerollClicked += () => Sim.Reroll();
            _hud.Menus.LeaveDungeonClicked += LeaveDungeon;
            _hud.Menus.GoDeeperClicked += GoDeeper;
            _hud.Menus.TechniqueSeen += CelebrateNext;
            _hud.Menus.TownClicked += EnterTown;
            _hud.Menus.MainMenuClicked += EnterMainMenu;
            _hud.Menus.PauseClicked += Pause;
            _hud.Menus.ResumeClicked += Resume;
            _hud.Menus.LeaveClicked += LeaveRun;
            _hud.Menus.QuitClicked += Quit;
        }

        public Menus Menus => _hud.Menus;
        public MusicPlayer Music => _music;

        private bool InRun => !_inTown && !_runFinished;

        private Moment CurrentMoment => !InRun ? Moment.Normal
            : Sim.IsEscaping ? Moment.Escape
            : Sim.BossHealth > 0f ? Moment.Boss
            : Moment.Normal;

        private void Start()
        {
            EnterMainMenu();
            if (_demo != null) StartCoroutine(_demo.Play(this));
        }

        private void Update()
        {
            ReadMenuButtons();
            // The press that closes a menu must not also cast an ability.
            if (!_hud.Menus.IsOpen && Time.frameCount != _menuClosedFrame) ReadFightButtons();

            if (!_inTown && !_paused && !_celebrating)
            {
                Vector2 move = _demo?.Move ?? _input.Move;
                _unspentTime = Mathf.Min(_unspentTime + Time.deltaTime, MaxStepsPerFrame * CombatSim.StepSeconds);
                while (_unspentTime >= CombatSim.StepSeconds)
                {
                    _unspentTime -= CombatSim.StepSeconds;
                    Sim.Step(move.ToSim());
                    _view.ReadEvents(Sim);
                    _hud.ReadEvents(Sim);
                    _sounds.ReadEvents(Sim);
                }

                if (Sim.IsOver && !_runFinished) FinishRun();
                else if (Sim.Offer != null) _hud.Menus.ShowOffer(Sim);
                else if (Sim.Question != null) _hud.Menus.ShowRiddle(Sim);
                else if (Sim.IsChoosing) _hud.Menus.ShowUpgrades(Sim);
                else if (Sim.AtGate) _hud.Menus.ShowExit(Sim);
            }

            _view.Draw(Sim, _unspentTime / CombatSim.StepSeconds, _hud.FindCovered());
            _hud.Refresh(Sim, _input, !_inTown);
            _music.Enter(CurrentMoment);
        }

        public void StartRun()
        {
            _inTown = false;
            NewSim();
            CloseMenu();
        }

        public void ChooseUpgrade(int index)
        {
            int known = Sim.Techniques.Count;
            Sim.Choose(index);
            if (Sim.Techniques.Count > known)
            {
                _celebrating = true;
                _celebrated = known;
                ShowLearned();
                return;
            }

            // One big gem can be worth two levels, or a shrine was charged at the same moment, and then the next cards are already waiting.
            if (!Sim.IsChoosing) CloseMenu();
        }

        /// <summary>Wins the run. The next frame notices and shows the results.</summary>
        private void LeaveDungeon() => Sim.Leave();

        /// <summary>The same run goes on in the next dungeon down.</summary>
        public void GoDeeper()
        {
            Sim.GoDeeper();
            _unspentTime = 0f;
            _view.EnterFloor(Sim);
            _hud.EnterFloor(Sim);
            CloseMenu();
        }

        private void CelebrateNext()
        {
            _celebrated++;
            if (_celebrated < Sim.Techniques.Count) ShowLearned();
            else StopCelebrating();
        }

        /// <summary>Closes the screen about a new technique, and skips any others.</summary>
        public void StopCelebrating()
        {
            _celebrating = false;
            if (!Sim.IsChoosing) CloseMenu();
        }

        private void ShowLearned() => _hud.Menus.ShowLearned(Sim.Techniques[_celebrated]);

        public void EnterTown()
        {
            _inTown = true;
            NewSim();
            _hud.Menus.ShowTown(_profile);
        }

        /// <summary>Lets the player pick a save, or empty one.</summary>
        public void ShowSaves() => _hud.Menus.ShowSaves(_store.Look());

        private void PlaySave(int slot)
        {
            _profile = _store.Load(slot);
            _slot = slot;
            // A new game takes its slot right away.
            Save();
            EnterTown();
        }

        public void DeleteSave(int slot)
        {
            _store.Delete(slot);
            ShowSaves();
        }

        private void EnterMainMenu()
        {
            // From here on nothing may write to the save, because the player can delete it.
            Save();
            _slot = 0;
            _inTown = true;
            NewSim();
            _hud.Menus.ShowMain();
        }

        public void Pause()
        {
            if (!InRun || _paused) return;
            _paused = true;
            _hud.Menus.ShowPause(Sim);
        }

        public void Resume()
        {
            _paused = false;
            // Upgrade cards that were waiting come back by themselves.
            if (_celebrating) ShowLearned();
            else CloseMenu();
        }

        /// <summary>Gives up the run but keeps what it earned, the same as losing it.</summary>
        private void LeaveRun()
        {
            Record();
            KeepAndSave();
            EnterTown();
        }

        /// <summary>Progress is saved in <see cref="OnApplicationQuit"/>, however the game is closed.</summary>
        private static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        /// <summary>Banks the run's gold and experience, and moves on to a depth it has just opened.</summary>
        private void FinishRun()
        {
            _runFinished = true;
            Record();
            _profile.Keep(Sim);
            // Compared with the start, because a pause during the escape has already saved the new depth.
            Dungeon dungeon = _profile.ChosenDungeon;
            string opened = _profile.NewestDungeon != _newestBefore ? $"{_profile.NewestDungeon.Name} is open! " : "";
            if (_profile.DeepestIn(dungeon) > _deepestBefore)
            {
                _profile.ChangeDepth(1);
                opened = $"Depth {_profile.Data.ChosenDepth} is open! " + opened;
            }

            Save();
            _hud.Menus.ShowEnd(Sim, _profile, opened);
        }

        private void Save()
        {
            if (_slot > 0) _store.Save(_slot, _profile);
        }

        // A phone may close the game without warning once it is in the background.
        private void OnApplicationPause(bool isPaused)
        {
            if (!isPaused) return;
            KeepAndSave();
            // Nobody should come back from a phone call to a fight that is already running.
            if (Sim != null && _demo == null) Pause();
        }

        private void OnApplicationQuit()
        {
            if (Sim != null && InRun) Record();
            KeepAndSave();
        }

        private void Record() => _history?.Add(RunRecord.Of(Sim, _profile, System.DateTime.Now, _slot));

        private void KeepAndSave()
        {
            if (Sim == null) return;
            if (!_inTown) _profile.Keep(Sim);
            Save();
        }

        /// <summary>The formation carries over from the run before. Each hero remembers their own auto-cast.</summary>
        private void NewSim()
        {
            Sim = _profile.StartRun(_demo?.NewConfig() ?? new SimConfig(), System.Environment.TickCount);
            Sim.Formation = _formation;
            _deepestBefore = _profile.DeepestIn(_profile.ChosenDungeon);
            _newestBefore = _profile.NewestDungeon;
            _runFinished = false;
            _paused = false;
            _celebrating = false;
            _unspentTime = 0f;
            _view.Begin(Sim);
            _hud.Begin(Sim);
        }

        private void CloseMenu()
        {
            _hud.Menus.Close();
            _menuClosedFrame = Time.frameCount;
        }

        private void ReadMenuButtons()
        {
            _hud.Menus.HasGamepad = _input.HasGamepad;
            _hud.Menus.UsesGamepad = _input.UsesGamepad;
            if (_input.ExplainPressed) _hud.Menus.ToggleTip();
            if (_input.PointerPressed) _hud.Menus.HideTip();
            if (InRun && !_paused && !_celebrating)
            {
                if (_input.PausePressed) Pause();
            }
            else if (_input.BackPressed || ((_paused || _celebrating) && _input.PausePressed)) _hud.Menus.GoBack();
        }

        private void ReadFightButtons()
        {
            if (_input.NextFormationPressed) NextFormation();
            if (_input.ScootPressed) Sim.RequestScoot();
            if (_input.AutoCastPressed) ToggleAutoCast();
            for (int i = 0; i < CombatSim.PartySize; i++)
            {
                if (_input.CastPressed(i)) Sim.RequestCast(i);
                if (_input.HeroAutoCastPressed(i)) ToggleAutoCast(i);
            }
        }

        private void NextFormation()
        {
            if (Sim.Rules.Contains(RunRule.LongRoad)) return;
            Sim.Formation = _formation = (Formation)(((int)Sim.Formation + 1) % 3);
        }

        /// <summary>Turns auto-cast on for everyone, or off if everyone already uses it.</summary>
        private void ToggleAutoCast()
        {
            if (IsSilent) return;
            bool isOn = !Sim.AutoCast;
            for (int i = 0; i < CombatSim.PartySize; i++) _profile.SetAutoCast(Sim, i, isOn);
        }

        private void ToggleAutoCast(int heroIndex)
        {
            if (!IsSilent) _profile.SetAutoCast(Sim, heroIndex, !Sim.Heroes[heroIndex].AutoCast);
        }

        /// <summary>The buttons say so, and a press must not quietly change what the hero does in the next run.</summary>
        private bool IsSilent => Sim.Rules.Contains(RunRule.Silence);

        private GameObject NewChild(string label)
        {
            var child = new GameObject(label);
            child.transform.SetParent(transform, false);
            return child;
        }
    }
}

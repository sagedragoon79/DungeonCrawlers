using DungeonCrawlers.Sim;
using UnityEngine;

namespace DungeonCrawlers.Game
{
    /// <summary>Runs the game: picks the party, feeds input to the simulation and hands its state to the view.</summary>
    public sealed class CombatGame : MonoBehaviour
    {
        /// <summary>After a long hitch the game slows down briefly instead of trying to catch up.</summary>
        private const int MaxStepsPerFrame = 5;

        [SerializeField] private Material _spriteMaterial;
        [SerializeField] private Camera _camera;

        private readonly HeroClass[] _party = { HeroClass.Knight, HeroClass.Ranger, HeroClass.Wizard, HeroClass.Cleric };
        private PlayerInput _input;
        private CombatView _view;
        private Hud _hud;
        private DemoRun _demo;
        private bool _pickingParty;
        private float _unspentTime;
        private int _menuClosedFrame = -1;

        public CombatSim Sim { get; private set; }

        private void Awake()
        {
            Application.targetFrameRate = 60;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;

            var config = new SimConfig();
            var art = new PlaceholderArt(config.Knight.ArcDegrees);
            _input = gameObject.AddComponent<PlayerInput>();
            _view = NewChild("View").AddComponent<CombatView>();
            _view.Build(art, _spriteMaterial, _camera, config);
            _hud = NewChild("HUD").AddComponent<Hud>();
            _hud.Build(art, _camera);
            _hud.FormationClicked += NextFormation;
            _hud.AutoCastClicked += ToggleAutoCast;
            _hud.FillRoomClicked += ToggleFillRoom;
            _hud.AbilityClicked += index => Sim.RequestCast(index);
            _hud.Menus.SlotClicked += ChangeClass;
            _hud.Menus.StartClicked += StartRun;
            _hud.Menus.UpgradeChosen += ChooseUpgrade;
            _hud.Menus.ChangePartyClicked += PickParty;
        }

        private void Start()
        {
            _demo = DemoRun.FromCommandLine();
            PickParty();
            if (_demo != null) StartCoroutine(_demo.Play(this));
        }

        private void Update()
        {
            // The press that closes a menu must not also cast an ability.
            if (!_hud.Menus.IsOpen && Time.frameCount != _menuClosedFrame) ReadFightButtons();

            if (!_pickingParty)
            {
                Vector2 move = _demo?.Move ?? _input.Move;
                _unspentTime = Mathf.Min(_unspentTime + Time.deltaTime, MaxStepsPerFrame * CombatSim.StepSeconds);
                while (_unspentTime >= CombatSim.StepSeconds)
                {
                    _unspentTime -= CombatSim.StepSeconds;
                    Sim.Step(move.ToSim());
                    _view.ReadEvents(Sim);
                    _hud.ReadEvents(Sim);
                }

                if (Sim.IsOver) _hud.Menus.ShowEnd(Sim);
                else if (Sim.IsChoosing) _hud.Menus.ShowUpgrades(Sim);
            }

            _view.Draw(Sim, _unspentTime / CombatSim.StepSeconds);
            _hud.Refresh(Sim, _input, !_pickingParty);
        }

        public void StartRun()
        {
            _pickingParty = false;
            NewSim();
            CloseMenu();
        }

        public void ChooseUpgrade(int index)
        {
            Sim.Choose(index);
            // One big gem can be worth two levels, and then the next cards are already waiting.
            if (!Sim.IsChoosing) CloseMenu();
        }

        private void PickParty()
        {
            _pickingParty = true;
            NewSim();
            _hud.Menus.ShowParty(_party);
        }

        private void ChangeClass(int slot)
        {
            _party[slot] = (HeroClass)(((int)_party[slot] + 1) % 4);
            NewSim();
            _hud.Menus.ShowParty(_party);
        }

        /// <summary>Formation and auto-cast carry over from the run before.</summary>
        private void NewSim()
        {
            Formation formation = Sim?.Formation ?? Formation.Diamond;
            bool autoCast = Sim?.AutoCast ?? true;
            Sim = new CombatSim(_demo?.Config ?? new SimConfig(), System.Environment.TickCount, _party)
            {
                Formation = formation, AutoCast = autoCast
            };
            _unspentTime = 0f;
            _view.Begin(Sim);
            _hud.Begin(Sim);
        }

        private void CloseMenu()
        {
            _hud.Menus.Close();
            _menuClosedFrame = Time.frameCount;
        }

        private void ReadFightButtons()
        {
            if (_input.NextFormationPressed) NextFormation();
            if (_input.AutoCastPressed) ToggleAutoCast();
            if (_input.FillRoomPressed) ToggleFillRoom();
            for (int i = 0; i < CombatSim.PartySize; i++)
                if (_input.CastPressed(i)) Sim.RequestCast(i);
        }

        private void NextFormation() => Sim.Formation = (Formation)(((int)Sim.Formation + 1) % 3);

        private void ToggleAutoCast() => Sim.AutoCast = !Sim.AutoCast;

        private void ToggleFillRoom() => Sim.FillRoom = !Sim.FillRoom;

        private GameObject NewChild(string label)
        {
            var child = new GameObject(label);
            child.transform.SetParent(transform, false);
            return child;
        }
    }
}

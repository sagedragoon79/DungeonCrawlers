using DungeonCrawlers.Sim;
using UnityEngine;

namespace DungeonCrawlers.Game
{
    /// <summary>Runs the combat room: feeds input to the simulation and hands its state to the view.</summary>
    public sealed class CombatGame : MonoBehaviour
    {
        /// <summary>After a long hitch the game slows down briefly instead of trying to catch up.</summary>
        private const int MaxStepsPerFrame = 5;

        [SerializeField] private Material _spriteMaterial;
        [SerializeField] private Camera _camera;

        private CombatSim _sim;
        private PlayerInput _input;
        private CombatView _view;
        private Hud _hud;
        private DemoRun _demo;
        private float _unspentTime;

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
            _hud.Build(art);
            _hud.FormationClicked += NextFormation;
            _hud.FillRoomClicked += ToggleFillRoom;
            _hud.RestartClicked += StartRun;

            _demo = DemoRun.FromCommandLine();
            StartRun();
        }

        private void Update()
        {
            if (_input.NextFormationPressed) NextFormation();
            if (_input.FillRoomPressed) ToggleFillRoom();
            if (_sim.IsOver && _input.ConfirmPressed) StartRun();

            Vector2 move = _input.Move;
            if (_demo != null) move = _demo.Drive(_sim);

            _unspentTime = Mathf.Min(_unspentTime + Time.deltaTime, MaxStepsPerFrame * CombatSim.StepSeconds);
            while (_unspentTime >= CombatSim.StepSeconds)
            {
                _unspentTime -= CombatSim.StepSeconds;
                _sim.Step(move.ToSim());
                _view.ReadEvents(_sim);
            }

            _view.Draw(_sim, _unspentTime / CombatSim.StepSeconds);
            _hud.Refresh(_sim, _input);
        }

        private void StartRun()
        {
            Formation formation = _sim?.Formation ?? Formation.Diamond;
            _sim = new CombatSim(new SimConfig(), System.Environment.TickCount) { Formation = formation };
            _unspentTime = 0f;
            _view.Clear();
        }

        private void NextFormation() => _sim.Formation = (Formation)(((int)_sim.Formation + 1) % 3);

        private void ToggleFillRoom() => _sim.FillRoom = !_sim.FillRoom;

        private GameObject NewChild(string label)
        {
            var child = new GameObject(label);
            child.transform.SetParent(transform, false);
            return child;
        }
    }
}

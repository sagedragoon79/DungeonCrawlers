using System.Collections.Generic;
using DungeonCrawlers.Sim;
using UnityEngine;

namespace DungeonCrawlers.Game
{
    // The hoard of a fallen boss, the gate and the pointer to it.
    public sealed partial class CombatView
    {
        private const float ShakeSeconds = 1.2f;
        private const float ShakeDistance = 0.2f;

        /// <summary>The arch stands on the spot the party has to reach, so its picture is drawn higher.</summary>
        private const float GateHeight = 0.85f;

        private static readonly Color Dust = new Color(0.72f, 0.68f, 0.62f);
        private static readonly Color WardenGreen = new Color(0.45f, 0.95f, 0.4f);

        private readonly List<SpriteRenderer> _hoard = new List<SpriteRenderer>();
        private readonly List<SpriteRenderer> _hoardGlows = new List<SpriteRenderer>();
        private SpriteRenderer _gate;
        private SpriteRenderer _gateRing;
        private SpriteRenderer _scytheArea;
        private SpriteRenderer _scytheFill;
        private SpriteRenderer _scytheEdge;
        private float _shakeUntil;

        private void BuildEndings()
        {
            _gate = NewRenderer(_art.Gate, "Gate");
            _gateRing = NewRenderer(_art.Ring, "Gate ring", GroundOrder + 1);
            _scytheArea = NewRenderer(_art.Half, "Scythe area", GroundOrder + 3);
            _scytheFill = NewRenderer(_art.Half, "Scythe warning", GroundOrder + 4);
            _scytheEdge = NewRenderer(_art.HalfEdge, "Scythe edge", DangerEdgeOrder);
        }

        /// <returns>False if the event is about something else.</returns>
        private bool ReadEndingEvent(in SimEvent simEvent)
        {
            Vector2 position = simEvent.Position.ToUnity();
            switch (simEvent.Type)
            {
                case SimEventType.EscapeStarted:
                    _shakeUntil = Time.time + ShakeSeconds;
                    Fill(Fx.Burst(Element.Holy), position, 3f, 14, 0.6f, 0.35f);
                    Spray(_deathShard, position, 16, 7f, 0.8f);
                    AddEffect(_art.Ring, position, 0f, UiKit.Gold, 1.1f, simEvent.Radius, 9f);
                    AddEffect(_art.Ring, position + simEvent.Direction.ToUnity(), 0f, UiKit.Gold, 1.4f, 4f, 0.5f);
                    AddPillar(position + simEvent.Direction.ToUnity());
                    return true;
                case SimEventType.HoardTaken:
                    AddEffect(_art.Ring, position, 0f, UiKit.Gold, 0.45f, 0.4f, simEvent.Radius);
                    Spray(Fx.Spark(Element.Holy), position, 6, 3f, 0.5f);
                    return true;
                case SimEventType.WardenArrived:
                    _shakeUntil = Time.time + ShakeSeconds;
                    AddEffect(_art.Ring, position, 0f, WardenGreen, 1.2f, 1f, 9f);
                    AddSlam(position, 2.5f, WardenGreen);
                    Circle(Fx.BoneSpike, position, 10, 1.8f, 0.9f, 0.1f);
                    return true;
                case SimEventType.WardenCleaved:
                    _shakeUntil = Mathf.Max(_shakeUntil, Time.time + ShakeSeconds * 0.4f);
                    Swing(position, Degrees(simEvent.Direction.ToUnity()), simEvent.Radius, WardenGreen, 0.35f);
                    Swing(position, Degrees(simEvent.Direction.ToUnity()), simEvent.Radius * 0.65f, Color.white, 0.3f);
                    return true;
                case SimEventType.WardenTouched:
                    Fill(Fx.Burst(Element.Shadow), position, 1f, 5, 0.6f, 0.1f);
                    AddEffect(_art.Ring, position, 0f, WardenGreen, 0.7f, 2.5f, 0.3f);
                    return true;
                case SimEventType.WardenBeaten:
                    Fill(Fx.Burst(Element.Nature), position, 2.5f, 10, 0.6f, 0.3f);
                    Spray(Fx.BoneShard, position, 16, 6f, 0.8f);
                    AddEffect(_art.Ring, position, 0f, UiKit.Gold, 1f, simEvent.Radius, 7f);
                    return true;
                case SimEventType.RuneFound:
                    AddEffect(_art.Runes[simEvent.Subject], position + Vector2.up, 0f, Color.white, 1.6f, 1f, 1f, isOnTop: true);
                    AddPillar(position);
                    Spray(Fx.Spark(Element.Arcane), position, 8, 3.5f, 0.6f);
                    return true;
                default:
                    return false;
            }
        }

        /// <summary>The whole half circle shows at once. It fills up until the scythe comes down.</summary>
        private void DrawScythe(CombatSim sim)
        {
            _scytheArea.enabled = _scytheFill.enabled = _scytheEdge.enabled = false;
            if (!sim.WardenCame || sim.WardenBeaten || sim.IsOver) return;
            foreach (Enemy enemy in sim.Enemies)
            {
                if (enemy.Type != EnemyType.Gravewarden || enemy.Action != EnemyAction.WindUp) continue;
                float reach = sim.Config.WardenCleaveReach;
                float done = 1f - Mathf.Clamp01(enemy.ActionTime / sim.Config.WardenCleaveWarning);
                Quaternion turn = Quaternion.Euler(0f, 0f, Degrees(enemy.DashDirection.ToUnity()));
                Show(_scytheArea, reach, 0.35f);
                Show(_scytheFill, reach * done, 0.35f);
                DrawEdge(_scytheEdge, _art.HalfEdge, enemy.Position.ToUnity(), turn, reach, Danger);

                void Show(SpriteRenderer area, float radius, float alpha)
                {
                    area.enabled = true;
                    area.sprite = _art.Fit(_art.Half, radius);
                    area.color = new Color(Danger.r, Danger.g, Danger.b, alpha);
                    area.transform.SetPositionAndRotation(enemy.Position.ToUnity(), turn);
                    area.transform.localScale = Vector3.one * radius;
                }
            }
        }

        private void DrawEnding(CombatSim sim)
        {
            DrawScythe(sim);
            Match(_hoardGlows, sim.Hoard.Count, _art.Circle, "Hoard glow", GroundOrder + 4);
            Match(_hoard, sim.Hoard.Count, _art.Hoard, "Hoard", GroundOrder + 5);
            for (int i = 0; i < sim.Hoard.Count; i++)
            {
                Vector2 pile = sim.Hoard[i].ToUnity();
                _hoard[i].transform.position = pile;
                _hoardGlows[i].transform.position = pile;
                _hoardGlows[i].transform.localScale = Vector3.one * 0.85f;
                _hoardGlows[i].color = new Color(1f, 0.85f, 0.4f, 0.25f + 0.1f * Mathf.Sin(Time.time * 5f));
            }

            _gate.enabled = _gateRing.enabled = sim.IsEscaping;
            if (!sim.IsEscaping)
            {
                _gatePointer.Hide();
                return;
            }

            Vector2 gate = sim.GatePosition.ToUnity();
            _gate.transform.position = gate + new Vector2(0f, GateHeight);
            _gate.sortingOrder = OrderFor(gate);
            _gateRing.sprite = _art.Fit(_art.Ring, sim.Config.GateReach);
            _gateRing.transform.position = gate;
            _gateRing.transform.localScale = Vector3.one * sim.Config.GateReach;
            _gateRing.color = new Color(1f, 0.85f, 0.4f, 0.6f + 0.3f * Mathf.Sin(Time.time * 6f));
            if (sim.IsOver || IsInClearView(gate)) _gatePointer.Hide();
            else PointToMain(_gatePointer, gate, _art.GateIcon);
        }

        /// <summary>Stones from the ceiling land in dust, everything else that erupts is fire.</summary>
        private static Color EruptionColor(CombatSim sim) =>
            StonesFall(sim) ? Dust : Fire;

        private static bool StonesFall(CombatSim sim) => sim.IsEscaping && sim.Config.EscapeDanger == EscapeDanger.FallingStones;

        /// <summary>How far the camera is off while the ground shakes.</summary>
        private Vector2 Shake()
        {
            float left = Mathf.Clamp01((_shakeUntil - Time.time) / ShakeSeconds);
            return left <= 0f ? Vector2.zero : UnityEngine.Random.insideUnitCircle * (ShakeDistance * left);
        }
    }
}

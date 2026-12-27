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

        /// <summary>The dark badge around the icon, so nobody takes the pointer for the gate itself.</summary>
        private const float BadgeRadius = 0.65f;

        private static readonly Color Dust = new Color(0.72f, 0.68f, 0.62f);
        private static readonly Color WardenGreen = new Color(0.45f, 0.95f, 0.4f);

        private readonly List<SpriteRenderer> _hoard = new List<SpriteRenderer>();
        private readonly List<SpriteRenderer> _hoardGlows = new List<SpriteRenderer>();
        private SpriteRenderer _gate;
        private SpriteRenderer _gateRing;
        private SpriteRenderer _gatePointer;
        private SpriteRenderer _gatePointerIcon;
        private SpriteRenderer _gateBadge;
        private SpriteRenderer _gateBadgeEdge;
        private float _shakeUntil;

        private void BuildEndings()
        {
            _gate = NewRenderer(_art.Gate, "Gate");
            _gateRing = NewRenderer(_art.Ring, "Gate ring", GroundOrder + 1);
            // The boss's own pointer is free by now, so this takes its place around the party.
            _gatePointer = NewRenderer(_art.Pointer, "Gate pointer", EffectOrder + 13);
            _gatePointer.color = UiKit.Gold;
            _gatePointer.transform.localScale = Vector3.one * 1.6f;
            _gatePointerIcon = NewRenderer(_art.GateIcon, "Gate pointer icon", EffectOrder + 13);
            _gateBadge = NewRenderer(_art.Fit(_art.Circle, BadgeRadius), "Gate badge", EffectOrder + 11);
            _gateBadge.color = new Color(0.08f, 0.07f, 0.12f, 0.92f);
            _gateBadgeEdge = NewRenderer(_art.Fit(_art.Ring, BadgeRadius), "Gate badge edge", EffectOrder + 12);
            _gateBadgeEdge.color = UiKit.Gold;
            _gateBadge.transform.localScale = _gateBadgeEdge.transform.localScale = Vector3.one * BadgeRadius;
        }

        /// <returns>False if the event is about something else.</returns>
        private bool ReadEndingEvent(in SimEvent simEvent)
        {
            Vector2 position = simEvent.Position.ToUnity();
            switch (simEvent.Type)
            {
                case SimEventType.EscapeStarted:
                    _shakeUntil = Time.time + ShakeSeconds;
                    AddEffect(_art.Circle, position, 0f, new Color(1f, 0.95f, 0.75f, 0.9f), 0.7f, simEvent.Radius, 5f);
                    AddEffect(_art.Ring, position, 0f, UiKit.Gold, 1.1f, simEvent.Radius, 9f);
                    AddEffect(_art.Ring, position + simEvent.Direction.ToUnity(), 0f, UiKit.Gold, 1.4f, 4f, 0.5f);
                    return true;
                case SimEventType.HoardTaken:
                    AddEffect(_art.Ring, position, 0f, UiKit.Gold, 0.45f, 0.4f, simEvent.Radius);
                    return true;
                case SimEventType.WardenArrived:
                    _shakeUntil = Time.time + ShakeSeconds;
                    AddEffect(_art.Ring, position, 0f, WardenGreen, 1.2f, 1f, 9f);
                    return true;
                case SimEventType.WardenBeaten:
                    AddEffect(_art.Circle, position, 0f, WardenGreen, 0.7f, simEvent.Radius, 4f);
                    AddEffect(_art.Ring, position, 0f, UiKit.Gold, 1f, simEvent.Radius, 7f);
                    return true;
                case SimEventType.RuneFound:
                    AddEffect(_art.Runes[simEvent.Subject], position + Vector2.up, 0f, Color.white, 1.6f, 1f, 2f);
                    return true;
                default:
                    return false;
            }
        }

        private void DrawEnding(CombatSim sim, float blend)
        {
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
            ShowGatePointer(false);
            if (!sim.IsEscaping) return;

            Vector2 gate = sim.GatePosition.ToUnity();
            _gate.transform.position = gate + new Vector2(0f, GateHeight);
            _gate.sortingOrder = OrderFor(gate);
            _gateRing.sprite = _art.Fit(_art.Ring, sim.Config.GateReach);
            _gateRing.transform.position = gate;
            _gateRing.transform.localScale = Vector3.one * sim.Config.GateReach;
            _gateRing.color = new Color(1f, 0.85f, 0.4f, 0.6f + 0.3f * Mathf.Sin(Time.time * 6f));
            if (sim.IsOver || IsInClearView(gate)) return;

            Vector2 party = Vector2.Lerp(sim.PreviousPartyPosition.ToUnity(), sim.PartyPosition.ToUnity(), blend);
            Vector2 direction = (gate - party).normalized;
            ShowGatePointer(true);
            _gatePointerIcon.transform.position = _gateBadge.transform.position = _gateBadgeEdge.transform.position = party + direction * BossPointerDistance;
            _gatePointer.transform.SetPositionAndRotation(party + direction * (BossPointerDistance + 1f),
                Quaternion.Euler(0f, 0f, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg));
        }

        private void ShowGatePointer(bool show) =>
            _gatePointer.enabled = _gatePointerIcon.enabled = _gateBadge.enabled = _gateBadgeEdge.enabled = show;

        /// <summary>Stones from the ceiling land in dust, everything else that erupts is fire.</summary>
        private static Color EruptionColor(CombatSim sim) =>
            sim.IsEscaping && sim.Config.EscapeDanger == EscapeDanger.FallingStones ? Dust : Fire;

        /// <summary>How far the camera is off while the ground shakes.</summary>
        private Vector2 Shake()
        {
            float left = Mathf.Clamp01((_shakeUntil - Time.time) / ShakeSeconds);
            return left <= 0f ? Vector2.zero : UnityEngine.Random.insideUnitCircle * (ShakeDistance * left);
        }
    }
}

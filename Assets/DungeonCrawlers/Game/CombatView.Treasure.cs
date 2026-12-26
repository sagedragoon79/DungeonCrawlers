using System;
using System.Collections.Generic;
using DungeonCrawlers.Sim;
using UnityEngine;

namespace DungeonCrawlers.Game
{
    // Chests, pickups and the pointer to a chest off screen.
    public sealed partial class CombatView
    {
        private const float PointerDistance = 2.4f;

        /// <summary>Pickups blink for this long before they disappear.</summary>
        private const float BlinkSeconds = 5f;

        private readonly List<SpriteRenderer> _chests = new List<SpriteRenderer>();
        private readonly List<SpriteRenderer> _chestRings = new List<SpriteRenderer>();
        private readonly List<SpriteRenderer> _lockBacks = new List<SpriteRenderer>();
        private readonly List<SpriteRenderer> _lockFills = new List<SpriteRenderer>();
        private readonly List<SpriteRenderer> _pickups = new List<SpriteRenderer>();
        private readonly List<SpriteRenderer> _pickupGlows = new List<SpriteRenderer>();
        private readonly List<SpriteRenderer> _boostRings = new List<SpriteRenderer>();
        private SpriteRenderer _pointer;
        private SpriteRenderer _pointerChest;

        private void BuildTreasure()
        {
            _pointer = NewRenderer(_art.Arrow, "Chest pointer", EffectOrder + 12);
            _pointer.color = UiKit.Gold;
            _pointerChest = NewRenderer(_art.Chest, "Chest pointer icon", EffectOrder + 12);
            _pointerChest.transform.localScale = Vector3.one * 0.6f;
        }

        private void ReadTreasureEvent(CombatSim sim, in SimEvent simEvent)
        {
            Vector2 position = simEvent.Position.ToUnity();
            switch (simEvent.Type)
            {
                case SimEventType.ChestAppeared:
                    AddEffect(_art.Ring, position, 0f, UiKit.Gold, 0.8f, 0.3f, 2.5f);
                    break;
                case SimEventType.ChestHelped:
                    AddEffect(_art.Ring, position, 0f, HeroColor(sim, simEvent, 1f), 0.5f, 1.6f, 0.5f);
                    break;
                case SimEventType.ChestSmashed:
                    AddEffect(_art.Circle, position, 0f, HeroColor(sim, simEvent, 0.7f), 0.2f, 0.4f, 1.1f);
                    break;
                case SimEventType.ChestOpened:
                    AddEffect(_art.Circle, position, 0f, new Color(1f, 0.9f, 0.5f, 0.7f), 0.5f, 0.4f, simEvent.Radius);
                    AddEffect(_art.Ring, position, 0f, UiKit.Gold, 0.7f, 0.5f, simEvent.Radius * 1.5f);
                    break;
                case SimEventType.PickupTaken:
                    AddEffect(_art.Ring, position, 0f, TreasureInfo.ColorOf((PickupType)simEvent.Subject), 0.45f, 0.4f, simEvent.Radius);
                    break;
            }
        }

        private void DrawTreasure(CombatSim sim, float blend)
        {
            Vector2 party = Vector2.Lerp(sim.PreviousPartyPosition.ToUnity(), sim.PartyPosition.ToUnity(), blend);
            DrawChests(sim);
            DrawPickups(sim, blend);
            DrawBoosts(sim, party);
            DrawPointer(sim, party);
        }

        private void DrawChests(CombatSim sim)
        {
            IReadOnlyList<Chest> chests = sim.Chests;
            Match(_chests, chests.Count, null, "Chest", 0);
            Match(_chestRings, chests.Count, _art.Ring, "Chest reach", GroundOrder + 1);
            Match(_lockBacks, chests.Count, _art.Square, "Lock back", EffectOrder + 10);
            Match(_lockFills, chests.Count, _art.Square, "Lock", EffectOrder + 11);
            for (int i = 0; i < chests.Count; i++)
            {
                Chest chest = chests[i];
                Vector2 position = chest.Position.ToUnity();
                _chests[i].sprite = SpriteOf(chest);
                _chests[i].color = chest.IsOpen ? new Color(0.7f, 0.7f, 0.7f) : Color.white;
                _chests[i].transform.position = position;
                _chests[i].transform.localScale = Vector3.one * (chest.Stats.IsGolden ? 1.4f : 1.15f);
                _chests[i].sortingOrder = OrderFor(position);

                // The ring shows how close the party has to stay.
                _chestRings[i].enabled = !chest.IsOpen;
                _chestRings[i].color = new Color(1f, 0.85f, 0.4f, 0.35f);
                _chestRings[i].transform.position = position;
                _chestRings[i].transform.localScale = Vector3.one * sim.Config.ChestRadius;

                bool showLock = !chest.IsOpen && chest.Progress > 0f;
                _lockBacks[i].enabled = _lockFills[i].enabled = showLock;
                if (!showLock) continue;
                _lockBacks[i].color = new Color(0f, 0f, 0f, 0.75f);
                _lockBacks[i].transform.position = position + new Vector2(0f, 0.95f);
                _lockBacks[i].transform.localScale = new Vector3(1.6f, 0.26f, 1f);
                _lockFills[i].color = UiKit.Gold;
                _lockFills[i].transform.position = position + new Vector2(-0.75f * (1f - chest.Progress), 0.95f);
                _lockFills[i].transform.localScale = new Vector3(1.5f * chest.Progress, 0.16f, 1f);
            }
        }

        private void DrawPickups(CombatSim sim, float blend)
        {
            ReadOnlySpan<Pickup> pickups = sim.Pickups;
            Match(_pickupGlows, pickups.Length, _art.Circle, "Pickup glow", GroundOrder + 4);
            Match(_pickups, pickups.Length, null, "Pickup", GroundOrder + 5);
            for (int i = 0; i < pickups.Length; i++)
            {
                Pickup pickup = pickups[i];
                Vector2 position = Vector2.Lerp(pickup.PreviousPosition.ToUnity(), pickup.Position.ToUnity(), blend);
                bool isBoost = pickup.Type != PickupType.Coins;
                bool isShown = pickup.IsPulled || pickup.Life > BlinkSeconds || Mathf.Repeat(pickup.Life, 0.4f) < 0.25f;

                _pickups[i].enabled = isShown;
                _pickups[i].sprite = _art.Pickups[(int)pickup.Type];
                _pickups[i].transform.position = position + new Vector2(0f, isBoost ? 0.08f * Mathf.Sin(Time.time * 4f) : 0f);
                _pickups[i].transform.localScale = Vector3.one * (isBoost ? 0.8f : 0.55f);

                Color glow = TreasureInfo.ColorOf(pickup.Type);
                glow.a = 0.35f;
                _pickupGlows[i].enabled = isShown && isBoost;
                _pickupGlows[i].color = glow;
                _pickupGlows[i].transform.position = position;
                _pickupGlows[i].transform.localScale = Vector3.one * 0.6f;
            }
        }

        /// <summary>A ring around the party for each boost that lasts. It shrinks as the time runs out.</summary>
        private void DrawBoosts(CombatSim sim, Vector2 party)
        {
            Match(_boostRings, _art.Pickups.Length, _art.Ring, "Boost ring", GroundOrder + 2);
            for (int i = 0; i < _boostRings.Count; i++)
            {
                float left = sim.BoostTime((PickupType)i);
                _boostRings[i].enabled = left > 0f;
                if (left <= 0f) continue;
                Color color = TreasureInfo.ColorOf((PickupType)i);
                color.a = 0.6f;
                _boostRings[i].color = color;
                _boostRings[i].transform.position = party;
                _boostRings[i].transform.localScale = Vector3.one * Mathf.Lerp(0.5f, 2f, left / sim.Config.BoostSeconds);
            }
        }

        /// <summary>Points from the party to the nearest locked chest that is not on screen.</summary>
        private void DrawPointer(CombatSim sim, Vector2 party)
        {
            Chest nearest = null;
            float best = float.MaxValue;
            foreach (Chest chest in sim.Chests)
            {
                float distance = Vector2.Distance(chest.Position.ToUnity(), party);
                if (chest.IsOpen || distance >= best) continue;
                best = distance;
                nearest = chest;
            }

            bool show = nearest != null && !sim.IsOver && !IsOnScreen(nearest.Position.ToUnity());
            _pointer.enabled = _pointerChest.enabled = show;
            if (!show) return;
            Vector2 direction = (nearest.Position.ToUnity() - party).normalized;
            _pointerChest.sprite = SpriteOf(nearest);
            _pointerChest.transform.position = party + direction * PointerDistance;
            _pointer.transform.SetPositionAndRotation(party + direction * (PointerDistance + 0.75f),
                Quaternion.Euler(0f, 0f, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg));
        }

        private Sprite SpriteOf(Chest chest) =>
            chest.IsOpen ? _art.OpenChest : chest.Stats.IsGolden ? _art.GoldenChest : _art.Chest;

        private bool IsOnScreen(Vector2 position)
        {
            Vector3 point = _camera.WorldToViewportPoint(position);
            return point.x > 0.02f && point.x < 0.98f && point.y > 0.02f && point.y < 0.98f;
        }
    }
}

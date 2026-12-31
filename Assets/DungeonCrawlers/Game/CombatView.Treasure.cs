using System;
using System.Collections.Generic;
using DungeonCrawlers.Sim;
using UnityEngine;

namespace DungeonCrawlers.Game
{
    // Chests, the cage, pickups and the pointer to a lock off screen.
    public sealed partial class CombatView
    {
        /// <summary>Pickups blink for this long before they disappear.</summary>
        private const float BlinkSeconds = 5f;

        private readonly List<SpriteRenderer> _chests = new List<SpriteRenderer>();
        private readonly List<Locked> _locks = new List<Locked>();
        private readonly List<SpriteRenderer> _lockRings = new List<SpriteRenderer>();
        private readonly List<SpriteRenderer> _lockBacks = new List<SpriteRenderer>();
        private readonly List<SpriteRenderer> _lockFills = new List<SpriteRenderer>();
        private readonly List<SpriteRenderer> _pickups = new List<SpriteRenderer>();
        private readonly List<SpriteRenderer> _pickupGlows = new List<SpriteRenderer>();
        private readonly List<SpriteRenderer> _boostRings = new List<SpriteRenderer>();
        private SpriteRenderer _cage;
        private SpriteRenderer _captive;

        private void BuildTreasure()
        {
            _cage = NewRenderer(null, "Cage", 0);
            _captive = NewRenderer(null, "Captive", 0);
        }

        private void ReadTreasureEvent(CombatSim sim, in SimEvent simEvent)
        {
            if (ReadItemEvent(sim, simEvent) || ReadShrineEvent(sim, simEvent) || ReadSurpriseEvent(sim, simEvent)) return;
            Vector2 position = simEvent.Position.ToUnity();
            switch (simEvent.Type)
            {
                case SimEventType.ChestAppeared:
                    AddEffect(_art.Ring, position, 0f, UiKit.Gold, 0.8f, 0.3f, 2.5f);
                    break;
                case SimEventType.CageAppeared:
                    AddEffect(_art.Ring, position, 0f, HeroInfo.For(sim.Cage.Captive.Class).Color, 1f, 0.3f, 3f);
                    break;
                case SimEventType.CageOpened:
                    AddEffect(_art.Hero(sim.Cage.Captive.Class, sim.Cage.Captive.Race), position, 0f, Color.white, 1.5f, 1f, 1f);
                    AddPillar(position);
                    Spray(Fx.StoneShard, position, 8, 4f, 0.6f);
                    AddEffect(_art.Ring, position, 0f, HeroInfo.For(sim.Cage.Captive.Class).Color, 0.8f, 0.5f, simEvent.Radius * 1.5f);
                    break;
                case SimEventType.ChestHelped:
                    AddEffect(_art.Ring, position, 0f, HeroColor(sim, simEvent, 1f), 0.5f, 1.6f, 0.5f);
                    break;
                case SimEventType.ChestSmashed:
                    Play(Fx.Hit, position, 0.2f);
                    Spray(Fx.StoneShard, position, 5, 3.5f);
                    break;
                case SimEventType.ChestOpened:
                    AddRiches(position, simEvent.Radius);
                    break;
                case SimEventType.ChestTrapFound:
                    AddEffect(_art.Ring, position, 0f, MapInfo.Armed, 0.7f, simEvent.Radius, 0.4f);
                    break;
                case SimEventType.ChestTrapDisarmed:
                    AddEffect(_art.Ring, position, 0f, MapInfo.Rebuilt, 0.7f, 0.4f, 1.6f);
                    Spray(Fx.StoneShard, position, 5, 3f);
                    break;
                case SimEventType.ChestTrapSprung:
                    Spray(Fx.Spark(Element.Fire), position + new Vector2(0f, 0.3f), 10, 4f, 0.6f);
                    break;
                case SimEventType.MimicWoke:
                    AddEffect(_art.Ring, position, 0f, MapInfo.Armed, 0.5f, 0.3f, 2f);
                    Spray(Fx.StoneShard, position, 8, 4f, 0.6f);
                    break;
                case SimEventType.PickupTaken:
                    Color taken = TreasureInfo.ColorOf((PickupType)simEvent.Subject);
                    AddEffect(_art.Ring, position, 0f, taken, 0.45f, 0.4f, simEvent.Radius);
                    Rise(Fx.Spark(Element.Light), position, 4, 0.6f, taken);
                    break;
            }
        }

        /// <summary>Gold light bursts out of a chest or a sack.</summary>
        private void AddRiches(Vector2 position, float radius)
        {
            AddEffect(_art.Ring, position, 0f, UiKit.Gold, 0.7f, 0.5f, radius * 1.5f);
            Play(Fx.Burst(Element.Holy), position, 0.45f);
            Spray(Fx.Spark(Element.Holy), position + new Vector2(0f, 0.3f), 14, 4.5f, 0.8f);
        }

        private void DrawTreasure(CombatSim sim, float blend)
        {
            Vector2 party = Vector2.Lerp(sim.PreviousPartyPosition.ToUnity(), sim.PartyPosition.ToUnity(), blend);
            DrawChests(sim);
            DrawCage(sim);
            DrawShrines(sim);
            DrawLocks(sim);
            DrawPickups(sim, blend);
            DrawItems(sim, blend);
            DrawBoosts(sim, party);
        }

        private void DrawChests(CombatSim sim)
        {
            IReadOnlyList<Chest> chests = sim.Chests;
            Match(_chests, chests.Count, null, "Chest", 0);
            for (int i = 0; i < chests.Count; i++)
            {
                Chest chest = chests[i];
                Vector2 position = chest.Position.ToUnity();
                _chests[i].enabled = !chest.IsStolen && !chest.IsAwake;
                _chests[i].sprite = SpriteOf(chest);
                _chests[i].color = chest.IsOpen ? new Color(0.7f, 0.7f, 0.7f) : Color.white;
                _chests[i].transform.position = position;
                _chests[i].sortingOrder = OrderFor(position);
            }
        }

        private void DrawCage(CombatSim sim)
        {
            Cage cage = sim.Cage;
            _cage.enabled = sim.CageIsHere;
            _captive.enabled = sim.CageIsHere && !cage.IsOpen;
            if (!sim.CageIsHere) return;
            Vector2 position = cage.Position.ToUnity();
            _cage.sprite = cage.IsOpen ? _art.OpenCage : _art.Cage;
            _cage.color = cage.IsOpen ? new Color(0.7f, 0.7f, 0.7f) : Color.white;
            _cage.transform.position = position;
            _cage.sortingOrder = OrderFor(position);
            _captive.sprite = _art.Hero(cage.Captive.Class, cage.Captive.Race);
            // The captive jumps up and down to be noticed.
            _captive.transform.position = position + new Vector2(0f, -0.2f + 0.1f * Mathf.Abs(Mathf.Sin(Time.time * 6f)));
            _captive.sortingOrder = _cage.sortingOrder - 1;
        }

        /// <summary>How close the party has to stay to a lock, and how far it is with it.</summary>
        private void DrawLocks(CombatSim sim)
        {
            _locks.Clear();
            _locks.AddRange(sim.Chests);
            if (sim.Cage != null) _locks.Add(sim.Cage);
            _locks.AddRange(sim.Shrines);
            if (sim.CrackedWall != null) _locks.Add(sim.CrackedWall);
            if (sim.Map != null)
                foreach (MapDoor door in sim.Map.Doors)
                    if (door.IsFound && !door.IsSecret && !door.IsOpen) _locks.Add(door);
            Match(_lockRings, _locks.Count, _art.Ring, "Lock reach", GroundOrder + 1);
            Match(_lockBacks, _locks.Count, _art.Square, "Lock back", EffectOrder + 10);
            Match(_lockFills, _locks.Count, _art.Square, "Lock", EffectOrder + 11);
            for (int i = 0; i < _locks.Count; i++)
            {
                Locked target = _locks[i];
                Vector2 position = target.Position.ToUnity();
                _lockRings[i].enabled = !target.IsOpen;
                Color ring = ColorOf(target);
                // Faint where nobody here can do anything.
                ring.a = target is CrackedWall && !sim.CanBreakWall ? 0.12f : 0.35f;
                _lockRings[i].color = ring;
                _lockRings[i].transform.position = position;
                _lockRings[i].sprite = _art.Fit(_art.Ring, sim.Config.ChestRadius);
                _lockRings[i].transform.localScale = Vector3.one * sim.Config.ChestRadius;

                float height = target is Chest ? 0.95f : 1.15f;
                // A known trap comes before the lock.
                bool isTrapped = target is Chest trapped && trapped.HasKnownTrap;
                float progress = isTrapped ? ((Chest)target).DisarmProgress : target.Progress;
                bool showLock = !target.IsOpen && (isTrapped || progress > 0f);
                _lockBacks[i].enabled = _lockFills[i].enabled = showLock;
                if (!showLock) continue;
                _lockBacks[i].color = new Color(0f, 0f, 0f, 0.75f);
                _lockBacks[i].transform.position = position + new Vector2(0f, height);
                _lockBacks[i].transform.localScale = new Vector3(1.6f, 0.26f, 1f);
                _lockFills[i].color = target is Shrine || isTrapped ? ColorOf(target) : UiKit.Gold;
                _lockFills[i].transform.position = position + new Vector2(-0.75f * (1f - progress), height);
                _lockFills[i].transform.localScale = new Vector3(1.5f * progress, 0.16f, 1f);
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
                float radius = Mathf.Lerp(0.5f, 2f, left / sim.Config.BoostSeconds);
                _boostRings[i].sprite = _art.Fit(_art.Ring, radius);
                _boostRings[i].transform.localScale = Vector3.one * radius;
            }
        }

        /// <summary>Points from the party to the nearest chest, cage, shrine or puzzle that still waits, if that is not on screen.</summary>
        private void DrawLockPointer(CombatSim sim)
        {
            if (PointToSurprise(sim)) return;
            if (StandsInPuzzle(sim))
            {
                _lockPointer.Hide();
                return;
            }

            Locked nearest = null;
            float best = float.MaxValue;
            foreach (Locked target in _locks)
            {
                if (target is CrackedWall && !sim.CanBreakWall) continue;
                // Around walls, or the pointer would lead to a chest that is close but a long walk away.
                float distance = sim.WalkTo(MapInfo.InFrontOf(target, sim));
                if (target.IsOpen || distance >= best) continue;
                best = distance;
                nearest = target;
            }

            if (sim.KeyIsHere && sim.KeyIsFound && sim.WalkTo(sim.KeyPosition) < best && !sim.IsOver && !IsOnScreen(sim.KeyPosition.ToUnity()))
            {
                PointToLock(sim.KeyPosition.ToUnity(), _art.Key);
                return;
            }

            Puzzle puzzle = sim.Puzzle;
            if (puzzle != null && puzzle.IsFound && !puzzle.IsOver && sim.WalkTo(PlaceOf(puzzle)) < best && !sim.IsOver && !IsOnScreen(PlaceOf(puzzle).ToUnity()))
            {
                PointToLock(PlaceOf(puzzle).ToUnity(), _art.PuzzleMark);
                return;
            }

            if (nearest == null || sim.IsOver || IsOnScreen(nearest.Position.ToUnity()))
            {
                _lockPointer.Hide();
                return;
            }

            Sprite icon = nearest is Chest chest ? SpriteOf(chest) : nearest is Shrine shrine ? SpriteOf(shrine)
                : nearest is CrackedWall ? _art.Rubble : nearest is MapDoor ? _art.Padlock : _captive.sprite;
            PointToLock(MapInfo.InFrontOf(nearest, sim).ToUnity(), icon);
        }

        /// <summary>Where the party has something to do.</summary>
        private static System.Numerics.Vector2 PlaceOf(Puzzle puzzle) => puzzle is MirrorPuzzle mirrors ? mirrors.LastLit : puzzle.Position;

        private static Color ColorOf(Locked target) => target is Cage cage ? HeroInfo.For(cage.Captive.Class).Color
            : target is Shrine shrine ? ShrineInfo.ColorOf(shrine.Kind)
            : target is Chest chest && chest.HasKnownTrap ? MapInfo.Armed
            : target is CrackedWall ? SurpriseInfo.ColorOf(SurpriseKind.CrackedWall) : UiKit.Gold;

        private Sprite SpriteOf(Chest chest) =>
            chest.IsOpen ? _art.OpenChest
            : chest.HasKnownTrap ? chest.Stats.IsGolden ? _art.TrappedGoldenChest : _art.TrappedChest
            : chest.Stats.IsGolden ? _art.GoldenChest : _art.Chest;

        private bool IsOnScreen(Vector2 position)
        {
            if (IsUnseen(position)) return false;
            Vector3 point = _camera.WorldToViewportPoint(position);
            return point.x > 0.02f && point.x < 0.98f && point.y > 0.02f && point.y < 0.98f;
        }
    }
}

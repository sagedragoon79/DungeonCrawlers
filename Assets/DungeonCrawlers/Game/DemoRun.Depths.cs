using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using DungeonCrawlers.Sim;
using UnityEngine;

namespace DungeonCrawlers.Game
{
    // What waits further down: the maps drawn by hand, how the dungeons change, and who only comes there.
    public sealed partial class DemoRun
    {
        /// <summary>The tour starts each map directly, and the party walks faster, or this would take half an hour.</summary>
        private bool _seesDepths;

        private const int DeepMarsh = 22;
        private readonly HashSet<string> _roomsSeen = new HashSet<string>();

        private IEnumerator TourDepths()
        {
            Dungeon first = Profile.ChosenDungeon;
            int start = Profile.Data.ChosenDepth;
            int[] depths = Profile.Data.DungeonDepths.ToArray();
            _seesDepths = _touring = _explores = true;
            float health = _leastHealth;
            _leastHealth = 1f;
            foreach (Dungeon dungeon in Dungeon.All) yield return ShowDesign(dungeon);
            foreach (Dungeon dungeon in Dungeon.All)
            {
                yield return ShowLook(dungeon, 1);
                yield return ShowLook(dungeon, 11);
            }

            foreach (Dungeon dungeon in Dungeon.All) yield return ShowDepth(dungeon);
            yield return ShowRoom(DungeonKind.Caverns, Furniture.Pit);
            yield return ShowRoom(DungeonKind.Forge, Furniture.Lava);
            yield return ShowRoom(DungeonKind.Marsh, Furniture.Water);

            _leastHealth = health;
            _seesDepths = _touring = _explores = false;
            for (int i = 0; i < depths.Length; i++) Profile.Data.DungeonDepths[i] = depths[i];
            Profile.ChooseDungeon(first);
            Profile.ChangeDepth(start - Profile.Data.ChosenDepth);
        }

        /// <summary>Maps are random, so this starts over until one fits.</summary>
        private IEnumerator StartAt(Dungeon dungeon, int depth, Func<CombatSim, bool> fits)
        {
            Profile.Data.DungeonDepths[(int)dungeon.Kind] = depth;
            Profile.ChooseDungeon(dungeon);
            Profile.ChangeDepth(depth - Profile.Data.ChosenDepth);
            for (int i = 0; i < 100; i++)
            {
                _game.StartRun();
                // A Torn Map would open every picture with the news of a secret passage.
                foreach (Hero hero in _game.Sim.Heroes) hero.Stats.TornMap = 0f;
                if (fits(_game.Sim)) break;
                if (i == 99) Debug.LogWarning($"DEMO found no fitting map of {dungeon.Name} at depth {depth}");
                yield return new WaitForSecondsRealtime(0.02f);
            }

            _game.Sim.AutoCast = true;
            // The boss comes when it is called.
            _game.Sim.Config.BossSeconds = 1000f;
            // One blow down there can fell a party this young, however often it is healed.
            _game.Sim.Config.EnemyDamageScale = _game.Sim.Config.MarkedDamageScale = 0.02f;
        }

        private IEnumerator Wait(float seconds, Func<bool> done = null)
        {
            CombatSim sim = _game.Sim;
            float end = sim.Time + seconds;
            yield return PlayUntil(() => (sim.Time >= end || done != null && done()) && !sim.IsChoosing);
        }

        /// <summary>Walks there and stands still until the camera has caught up.</summary>
        private IEnumerator StandAt(System.Numerics.Vector2 spot, float near)
        {
            yield return WalkTo(spot, () => DistanceTo(_game.Sim, spot) < near);
            _spot = spot;
            yield return Wait(1f);
            _spot = null;
        }

        /// <summary>Its name when the party comes in, and then what only this map has.</summary>
        private IEnumerator ShowDesign(Dungeon dungeon)
        {
            yield return StartAt(dungeon, Depths.Stage, s => s.Map.Design != null);
            CombatSim sim = _game.Sim;
            _heading = Vector2.zero;
            yield return Wait(1.2f);
            _heading = null;
            yield return Capture("Design" + dungeon.Kind);
            Causeway Sinking() => sim.Map.Causeways.FirstOrDefault(c => c.IsSinking);
            if (sim.Map.Causeways.Count > 0) yield return Wait(8f, () => Sinking() != null);
            FireHall hall = Nearest(sim, sim.Map.FireHalls, h => (h.Min + h.Max) / 2f);
            System.Numerics.Vector2 spot =
                sim.Tombs.Count > 0 ? Nearest(sim, sim.Tombs, t => t.Position).Position
                : sim.Map.Webs.Count > 0 ? InFrontOf(sim, sim.Map.Webs)
                : hall != null ? (hall.Min + hall.Max) / 2f
                : sim.Map.Causeways.Count > 0 ? (Sinking() ?? sim.Map.Causeways[0]).Middle
                : sim.Puzzle?.Position ?? sim.PartyPosition;
            yield return StandAt(spot, 1.5f);
            // The fire has to reach the party first.
            _spot = spot;
            if (hall != null) yield return Wait(14f, () => hall.Front > hall.Length * 0.3f && hall.Front < hall.Length * 0.6f);
            _spot = null;
            yield return Capture("Design" + dungeon.Kind + "Rules");
            if (dungeon.Kind == DungeonKind.Crypt) yield return ShowStairs(sim);
        }

        /// <summary>The next floor lies in a part of the dungeon that looks different, and the news say so.</summary>
        private IEnumerator ShowStairs(CombatSim sim)
        {
            sim.Config.Boss.Health = 1f;
            sim.Config.BossSeconds = sim.Time + 0.1f;
            yield return Wait(20f, () => sim.IsEscaping);
            // The gate is wherever the party is.
            sim.Config.GateReach = 1000f;
            yield return Wait(3f, () => sim.AtGate);
            // Nobody finds a secret passage there, because that would cover the news.
            foreach (Hero hero in sim.Heroes) hero.Stats.Scouting = 0;
            sim.Config.SecretReach = -1f;
            _game.GoDeeper();
            _heading = Vector2.zero;
            yield return Wait(1f);
            _heading = null;
            yield return Capture("Stairs");
        }

        private IEnumerator ShowLook(Dungeon dungeon, int depth)
        {
            yield return StartAt(dungeon, depth, s => true);
            yield return WalkToWall(_game.Sim);
            yield return Capture($"Look{dungeon.Kind}{depth}");
        }

        /// <summary>The lamps hang on the wall at the far side of a room.</summary>
        private IEnumerator WalkToWall(CombatSim sim)
        {
            System.Numerics.Vector2 cell = sim.PartyPosition - sim.Map.Corner;
            int x = (int)cell.X, y = (int)cell.Y;
            while (sim.Map.IsFloor(x, y + 3)) y++;
            System.Numerics.Vector2 spot = sim.Map.CentreOf(x, y);
            yield return StandAt(spot, 1f);
        }

        /// <summary>The oldest part of a dungeon, the monsters that live there, and its second boss.</summary>
        private IEnumerator ShowDepth(Dungeon dungeon)
        {
            int depth = dungeon.Kind == DungeonKind.Marsh ? DeepMarsh : Dungeon.OldestDepth;
            yield return StartAt(dungeon, depth, s => s.Config.BossIndex == 1);
            CombatSim sim = _game.Sim;
            yield return WalkToWall(sim);
            yield return Capture($"Look{dungeon.Kind}{depth}");
            Action openFire = HoldFire(sim);
            foreach (SpawnRule rule in dungeon.Deeper)
            {
                sim.Config.Spawns = new[] { new SpawnRule(rule.Type, 1, 1f) };
                bool IsNear() => sim.Enemies.ToArray().Any(e => e.Type == rule.Type && !e.IsAsleep && DistanceTo(sim, e.Position) < 3.5f);
                yield return Wait(12f, IsNear);
                // By then some of them are about to strike.
                yield return Wait(1f);
                yield return Capture("Enemy" + rule.Type);
            }

            openFire();
            yield return WalkTo(System.Numerics.Vector2.Zero, () => DistanceTo(sim, System.Numerics.Vector2.Zero) < 2f);
            sim.Config.BossSeconds = sim.Time + 0.1f;
            _meetsBoss = true;
            // Spells would cover it.
            openFire = HoldFire(sim);
            yield return Wait(6f, () => ToBoss(sim) != Vector2.zero);
            bool IsInPicture() => ToBoss(sim) is var way && way.magnitude > 0f && Mathf.Abs(way.x) < 5f && Mathf.Abs(way.y) < 2.5f;
            yield return Wait(20f, () => IsInPicture() && HasWarning(sim));
            if (!IsInPicture()) yield return Wait(10f, IsInPicture);
            _meetsBoss = false;
            yield return Capture("Boss" + sim.Config.BossHere.Type);
            openFire();
            if (depth != DeepMarsh) yield break;
            sim.FillRoom = true;
            // Slow enough for the horde to catch up, because monsters out of sight cost less.
            sim.Config.PartySpeed *= 0.25f;
            yield return MeasureFrames("on a large map with ");
            yield return Capture("StressMarsh");
        }

        /// <summary>A special room with such a piece in it, and every other one on the same map that no picture shows yet.</summary>
        private IEnumerator ShowRoom(DungeonKind kind, Furniture piece)
        {
            yield return StartAt(Dungeon.All.First(d => d.Kind == kind), Dungeon.NewcomerDepth, s => s.Map.Rooms.Any(r => Holds(r, piece)));
            CombatSim sim = _game.Sim;
            foreach (MapRoom room in sim.Map.Rooms.Where(r => r.Special != null).OrderByDescending(r => Holds(r, piece)))
            {
                if (!_roomsSeen.Add(room.Special.Name)) continue;
                System.Numerics.Vector2 middle = room.Middle;
                yield return StandAt(middle, 1.5f);
                yield return Capture("Room" + new string(room.Special.Name.Where(char.IsLetter).ToArray()));
            }
        }

        /// <summary>Nobody can stand in a web, so this is the nearest place beside one.</summary>
        private static System.Numerics.Vector2 InFrontOf(CombatSim sim, IEnumerable<WebWall> webs) =>
            webs.SelectMany(w => new[] { (-2f, 0f), (2f, 0f), (0f, -2f), (0f, 2f) }, (w, by) => w.Position + new System.Numerics.Vector2(by.Item1, by.Item2))
                .OrderBy(sim.WalkTo).First();

        private static bool Holds(MapRoom room, Furniture piece)
        {
            if (room.Special == null) return false;
            for (int y = 0; y < room.Special.Height; y++)
            for (int x = 0; x < room.Special.Width; x++)
                if (room.Special.At(x, y, 0) == piece) return true;
            return false;
        }

        /// <summary>The one with the shortest way, or null when there are none.</summary>
        private static T Nearest<T>(CombatSim sim, IEnumerable<T> things, Func<T, System.Numerics.Vector2> place) where T : class =>
            things.OrderBy(t => sim.WalkTo(place(t))).FirstOrDefault();
    }
}

using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using DungeonCrawlers.Sim;
using UnityEngine;

namespace DungeonCrawlers.Game
{
    // The maps drawn by hand for depth 10 and below, each with the one thing that only it has.
    public sealed partial class DemoRun
    {
        private IEnumerator TourDesigns()
        {
            Dungeon first = Profile.ChosenDungeon;
            int start = Profile.Data.ChosenDepth;
            int[] depths = Profile.Data.DungeonDepths.ToArray();
            _seesDepths = _touring = _explores = true;
            float health = _leastHealth;
            _leastHealth = 1f;
            foreach (Dungeon dungeon in Dungeon.All)
                for (int depth = DesignedMap.Stage * 2; depth <= DesignedMap.Stage * 4; depth += DesignedMap.Stage)
                    yield return ShowIdea(dungeon, depth);

            _leastHealth = health;
            _seesDepths = _touring = _explores = false;
            for (int i = 0; i < depths.Length; i++) Profile.Data.DungeonDepths[i] = depths[i];
            Profile.ChooseDungeon(first);
            Profile.ChangeDepth(start - Profile.Data.ChosenDepth);
        }

        private IEnumerator ShowIdea(Dungeon dungeon, int depth)
        {
            yield return StartAt(dungeon, depth, s => s.Map.Design?.Depth == depth);
            CombatSim sim = _game.Sim;
            DungeonMap map = sim.Map;
            string picture = $"Design{dungeon.Kind}{depth}";
            Device device = Nearest(sim, sim.Devices.Where(d => d.Kind != DeviceKind.Brazier || d.Wait <= 0f), d => d.Position);
            FireHall hall = Nearest(sim, map.FireHalls, h => (h.Min + h.Max) / 2f);
            if (map.Design.HasBeam)
            {
                yield return StandAt(new System.Numerics.Vector2(3.5f, 0f), 1f);
                yield return Wait(sim.Config.BeamTurn, () => sim.IsInBeam(sim.PartyPosition));
            }
            else if (map.Portals.Count > 0)
            {
                System.Numerics.Vector2 portal = map.Portals.OrderBy(sim.WalkTo).First();
                yield return WalkTo(portal, () => DistanceTo(sim, portal) < 3f);
                yield return Capture(picture + "Before");
                yield return WalkTo(portal, () => sim.PortalWait > 0f);
                yield return Wait(0.5f);
            }
            else if (map.Design.Water == WaterKind.Tide)
            {
                yield return Wait(20f, () => map.Causeways.Any(c => c.IsSinking));
                Causeway path = map.Causeways.First(c => c.IsSinking);
                System.Numerics.Vector2 stone = map.StonesOf(path).OrderBy(sim.WalkTo).First();
                yield return WalkTo(stone, () => DistanceTo(sim, stone) < 2f || path.IsGone);
            }
            else if (device != null)
            {
                // A torch is fed by coming near, and has to burn down a little first.
                bool isFire = device.Kind == DeviceKind.Brazier;
                if (isFire)
                {
                    yield return WalkTo(device.Position, () => DistanceTo(sim, device.Position) < 3.5f);
                    _spot = sim.PartyPosition;
                    yield return Wait(8f);
                    _spot = null;
                    yield return Capture(picture);
                }

                // Behind a brazier, so that it shows how the brazier fades in front of a hero.
                System.Numerics.Vector2 place = device.Position + new System.Numerics.Vector2(0f, isFire ? 1.1f : 0f);
                yield return WalkTo(place, () => DistanceTo(sim, place) < (isFire ? 0.4f : 1.5f));
                _spot = place;
                if (!isFire)
                {
                    yield return Wait(6f, () => device.Progress > 0.5f);
                    yield return Capture(picture);
                }

                yield return Wait(8f, () => device.IsOpen);
                // The camera needs a moment, and so does a cannon.
                yield return Wait(device.Kind == DeviceKind.Lever ? 3f : 0.4f, () => map.FireHalls.Any(h => h.Front > 4.5f));
                _spot = null;
                yield return Capture(picture + "Used");
                yield break;
            }
            else if (hall != null)
            {
                System.Numerics.Vector2 middle = (hall.Min + hall.Max) / 2f;
                yield return StandAt(middle, 1.5f);
                _spot = middle;
                yield return Wait(40f, () => hall.Front >= 0f && Mathf.Abs(hall.Front - hall.Along(sim.PartyPosition)) < 3f);
                _spot = null;
            }
            else yield return StandAt(SpecialFloor(sim), 1f);

            yield return Capture(picture);
        }

        /// <summary>The nearest place in the middle of a belt, a river or ice.</summary>
        private static System.Numerics.Vector2 SpecialFloor(CombatSim sim)
        {
            DungeonMap map = sim.Map;
            bool IsSpecial(int x, int y) => map.IsIce(x, y) || map.FlowAt(x, y) != System.Numerics.Vector2.Zero;
            var places = new List<System.Numerics.Vector2>();
            for (int y = 1; y < map.Height - 1; y++)
            for (int x = 1; x < map.Width - 1; x++)
                if (IsSpecial(x, y) && IsSpecial(x - 1, y) && IsSpecial(x + 1, y) && IsSpecial(x, y - 1) && IsSpecial(x, y + 1)) places.Add(map.CentreOf(x, y));
            return places.OrderBy(sim.WalkTo).FirstOrDefault();
        }
    }
}

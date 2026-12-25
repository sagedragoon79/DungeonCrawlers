using System;
using System.Numerics;
using DungeonCrawlers.Sim;

namespace DungeonCrawlers.Tests
{
    /// <summary>Simple stand-ins for a player, used to check difficulty without playing.</summary>
    internal static class Bots
    {
        public static Vector2 StandStill(CombatSim sim) => Vector2.Zero;

        /// <summary>Backs away from nearby enemies, drifts to the middle and goes back for downed heroes.</summary>
        public static Vector2 Kite(CombatSim sim)
        {
            Vector2 move = Vector2.Zero;
            foreach (Enemy enemy in sim.Enemies)
            {
                Vector2 offset = sim.PartyPosition - enemy.Position;
                float distance = offset.Length();
                if (distance < 4.5f && distance > 0.01f) move += offset / (distance * distance);
            }

            Vector2 half = sim.Config.RoomHalfSize;
            Vector2 fromCentre = sim.PartyPosition / half;
            move -= fromCentre * fromCentre.LengthSquared() * 3f;
            // Circling stops the bot from pinning itself against a wall.
            move += new Vector2(-fromCentre.Y, fromCentre.X) * 1.5f;

            foreach (Hero hero in sim.Heroes)
            {
                if (!hero.IsDown) continue;
                Vector2 toHero = hero.Position - sim.PartyPosition;
                if (toHero.Length() > 1f) move += Vector2.Normalize(toHero) * 2.5f;
            }

            return move.LengthSquared() > 1f ? Vector2.Normalize(move) : move;
        }

        /// <summary>Plays until the party falls or the time runs out, and returns the seconds survived.</summary>
        public static float Survive(Func<CombatSim, Vector2> bot, int seed, float maxSeconds,
            Formation formation = Formation.Diamond)
        {
            var sim = new CombatSim(new SimConfig(), seed) { Formation = formation };
            while (!sim.IsOver && sim.Time < maxSeconds) sim.Step(bot(sim));
            return sim.Time;
        }
    }
}

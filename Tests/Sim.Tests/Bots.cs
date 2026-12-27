using System;
using System.Collections.Generic;
using System.Numerics;
using DungeonCrawlers.Sim;

namespace DungeonCrawlers.Tests
{
    /// <summary>Simple stand-ins for a player, used to check difficulty without playing.</summary>
    internal static class Bots
    {
        public static Vector2 StandStill(CombatSim sim) => Vector2.Zero;

        /// <summary>Backs away from danger, picks up gems, opens chests, visits shrines and goes back for downed heroes.</summary>
        public static Vector2 Kite(CombatSim sim)
        {
            // A party with only short attacks has to let enemies come close, or it never hits anything.
            bool canShoot = Array.Exists(sim.Heroes, h => !h.IsDown && h.Stats.ProjectileSpeed > 0f);
            return Steer(sim, canShoot ? 4.5f : 1.6f);
        }

        /// <summary>Stays as far away as possible, the way a careful player does.</summary>
        public static Vector2 KeepAway(CombatSim sim) => Steer(sim, 9f);

        private static Vector2 Steer(CombatSim sim, float comfort)
        {
            Vector2 party = sim.PartyPosition;
            Vector2 move = Vector2.Zero;
            foreach (Enemy enemy in sim.Enemies)
            {
                Vector2 offset = party - enemy.Position;
                float distance = MathF.Max(0.1f, offset.Length() - enemy.Radius);
                float weight = enemy.Type == EnemyType.Boss ? 5f : 1f;
                if (distance < comfort) move += Vector2.Normalize(offset + new Vector2(0.001f)) * weight / distance;
            }

            foreach (Hazard hazard in sim.Hazards)
            {
                Vector2 offset = party - hazard.Position;
                if (offset.Length() < hazard.Radius + 1f) move += Vector2.Normalize(offset + new Vector2(0.001f)) * 1.5f;
            }

            if (sim.IsEscaping) return Limit(move + ToHoardOrGate(sim) * 3f);

            Vector2 half = sim.Config.RoomHalfSize;
            Vector2 fromCentre = party / half;
            Vector2? wall = ToVault(sim);
            if (wall.HasValue) move += wall.Value;
            else
            {
                move -= fromCentre * fromCentre.LengthSquared() * 3f;
                // Circling stops the bot from pinning itself against a wall.
                move += new Vector2(-fromCentre.Y, fromCentre.X) * 1.5f;
            }

            float nearest = 8f;
            Vector2 toGem = Vector2.Zero;
            foreach (Gem gem in sim.Gems)
            {
                float distance = Vector2.Distance(gem.Position, party);
                if (gem.IsPulled || distance >= nearest) continue;
                nearest = distance;
                toGem = (gem.Position - party) / distance;
            }

            move += toGem * 1.2f;

            foreach (Pickup pickup in sim.Pickups)
                if (Vector2.Distance(pickup.Position, party) is > 0.5f and < 8f) move += Vector2.Normalize(pickup.Position - party) * 1.2f;

            // Opening a chest means standing still, so this waits until the party is healthy.
            float health = 0f, full = 0f;
            foreach (Hero hero in sim.Heroes)
            {
                health += hero.Health;
                full += hero.Stats.MaxHealth;
            }

            foreach (Chest chest in sim.Chests)
            {
                Vector2 toChest = chest.Position - party;
                if (!chest.IsOpen && health > full * 0.6f && toChest.Length() > sim.Config.ChestRadius * 0.6f) move += Vector2.Normalize(toChest) * 1.5f;
            }

            foreach (Shrine shrine in sim.Shrines)
            {
                Vector2 toShrine = shrine.Position - party;
                if (!shrine.IsOpen && health > full * 0.6f && toShrine.Length() > sim.Config.ChestRadius * 0.6f) move += Vector2.Normalize(toShrine) * 1.5f;
            }

            if (sim.Cage != null && !sim.Cage.IsOpen && health > full * 0.6f)
            {
                Vector2 toCage = sim.Cage.Position - party;
                if (toCage.Length() > sim.Config.ChestRadius * 0.6f) move += Vector2.Normalize(toCage) * 1.5f;
            }

            if (health > full * 0.6f) move += ToSurprise(sim);

            foreach (Hero hero in sim.Heroes)
            {
                if (!hero.IsDown) continue;
                Vector2 toHero = hero.Position - party;
                if (toHero.Length() > 1f) move += Vector2.Normalize(toHero) * 2.5f;
            }

            return Limit(move);
        }

        /// <summary>Breaks into the vault, empties it and leaves again. Null when there is nothing to do there, or while it is too dangerous.</summary>
        private static Vector2? ToVault(CombatSim sim)
        {
            if (sim.CrackedWall == null || sim.BossHealth >= 0f) return null;
            float health = 0f, full = 0f;
            foreach (Hero hero in sim.Heroes)
            {
                health += hero.Health;
                full += hero.Stats.MaxHealth;
            }

            Vector2 inside = new Vector2(sim.CrackedWall.Side, 0f);
            Vector2 door = sim.CrackedWall.Position - inside * 2f;
            bool isInside = MathF.Abs(sim.PartyPosition.X) > sim.Config.RoomHalfSize.X - 1f;
            Chest treasure = null;
            foreach (Chest chest in sim.Chests)
                if (!chest.IsOpen && MathF.Abs(chest.Position.X) > sim.Config.RoomHalfSize.X) treasure = chest;
            if (sim.VaultIsOpen && treasure == null) return isInside ? -inside * 3f : null;
            if (health < full * 0.6f) return isInside && sim.VaultIsOpen ? -inside * 3f : null;

            Vector2 goal = !sim.VaultIsOpen || !isInside && MathF.Abs(sim.PartyPosition.Y - door.Y) > 1.5f ? door : treasure.Position;
            Vector2 way = goal - sim.PartyPosition;
            return way.Length() > 0.5f ? Vector2.Normalize(way) * 3f : Vector2.Zero;
        }

        /// <summary>Chases goblins, frees souls and keeps the torch burning.</summary>
        private static Vector2 ToSurprise(CombatSim sim)
        {
            Vector2 party = sim.PartyPosition;
            foreach (Enemy enemy in sim.Enemies)
                if (enemy.Type == EnemyType.Goblin && Vector2.Distance(enemy.Position, party) > 2f)
                    return Vector2.Normalize(enemy.Position - party) * 2f;

            bool needsLight = sim.IsDark && sim.LightRadius < 4.5f;
            Vector2 goal = party;
            float nearest = float.MaxValue;
            if (needsLight)
                foreach (Vector2 brazier in sim.Braziers) Consider(brazier);
            foreach (Soul soul in sim.Souls) Consider(soul.Position);
            return nearest is > 0.1f and < float.MaxValue ? Vector2.Normalize(goal - party) * 1.5f : Vector2.Zero;

            void Consider(Vector2 place)
            {
                float distance = Vector2.Distance(place, party);
                if (distance >= nearest) return;
                nearest = distance;
                goal = place;
            }
        }

        private static Vector2 Limit(Vector2 move) => move.LengthSquared() > 1f ? Vector2.Normalize(move) : move;

        /// <summary>Takes the nearest pile for as long as there is time to reach the gate afterwards.</summary>
        public static Vector2 ToHoardOrGate(CombatSim sim)
        {
            Vector2 goal = sim.GatePosition;
            float best = float.MaxValue;
            foreach (Vector2 pile in sim.Hoard)
            {
                float there = Vector2.Distance(pile, sim.PartyPosition);
                float walk = there + Vector2.Distance(pile, sim.GatePosition);
                if (there >= best || walk / sim.Config.PartySpeed * 1.4f > sim.EscapeTime) continue;
                best = there;
                goal = pile;
            }

            return Vector2.Normalize(goal - sim.PartyPosition + new Vector2(0.0001f));
        }

        /// <summary>Goes down until the run has seen enough floors, then climbs out.</summary>
        public static void DecideAtGate(CombatSim sim, int floors = 1)
        {
            if (!sim.AtGate) return;
            if (sim.Floor < floors && sim.CanGoDeeper) sim.GoDeeper();
            else sim.Leave();
        }

        /// <summary>Plays a whole run with automatic abilities, always taking the first card, which leaves an idol alone.</summary>
        public static CombatSim Play(Func<CombatSim, Vector2> bot, int seed, Formation formation = Formation.Diamond,
            IReadOnlyList<HeroClass> party = null, SimConfig config = null, float maxSeconds = 600f, int floors = 1)
        {
            var sim = new CombatSim(config ?? new SimConfig(), seed, party) { Formation = formation, AutoCast = true };
            while (!sim.IsOver && sim.Time < maxSeconds)
            {
                if (sim.IsChoosing) sim.Choose(0);
                DecideAtGate(sim, floors);
                sim.Step(bot(sim));
            }

            return sim;
        }

        /// <summary>Plays like someone still learning: slow to react, picks cards at random and rarely uses abilities.</summary>
        public static CombatSim PlayCasually(int seed, IReadOnlyList<HeroClass> party = null) =>
            PlayCasually(new CombatSim(new SimConfig(), seed, party), seed);

        public static CombatSim PlayCasually(CombatSim sim, int seed, int floors = 1)
        {
            var random = new Random(seed);
            Vector2 move = Vector2.Zero;
            float nextDecision = 0f;
            while (!sim.IsOver && sim.Time < 400f * floors)
            {
                if (sim.IsChoosing) sim.Choose(random.Next(sim.Offer != null ? sim.Offer.Blessings.Count : sim.Choices.Count));
                DecideAtGate(sim, floors);
                if (sim.Time >= nextDecision)
                {
                    move = Kite(sim);
                    nextDecision = sim.Time + 0.2f;
                }

                // About one attempt every ten seconds, for whichever hero comes to mind.
                if (random.Next(600) == 0) sim.RequestCast(random.Next(CombatSim.PartySize));
                sim.Step(move);
            }

            return sim;
        }
    }
}

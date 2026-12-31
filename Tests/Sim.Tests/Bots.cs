using System;
using System.Collections.Generic;
using System.Linq;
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

        /// <summary>The same, but walks through every marked area and stays in front of a charging boss.</summary>
        public static Vector2 Careless(CombatSim sim) => Steer(sim, 4.5f, isCareless: true);

        /// <summary>Stays as far away as possible, the way a careful player does.</summary>
        public static Vector2 KeepAway(CombatSim sim) => Steer(sim, 9f);

        private static Vector2 Steer(CombatSim sim, float comfort, bool isCareless = false)
        {
            if (sim.Map != null) return Explore(sim, comfort, isCareless);
            Vector2 party = sim.PartyPosition;
            Vector2 move = Vector2.Zero;
            foreach (Enemy enemy in sim.Enemies)
            {
                Vector2 offset = party - enemy.Position;
                if (sim.Config.StatsFor(enemy.Type).IsRooted)
                {
                    if (offset.Length() > 3f) move -= Vector2.Normalize(offset) * 1.5f;
                    continue;
                }

                float distance = MathF.Max(0.1f, offset.Length() - enemy.Radius);
                float weight = enemy.Type == EnemyType.Boss ? 5f : 1f;
                if (distance < comfort) move += Vector2.Normalize(offset + new Vector2(0.001f)) * weight / distance;
            }

            if (!isCareless) move += OutOfTheWay(sim);
            foreach (Hazard hazard in sim.Hazards)
            {
                if (isCareless) break;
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

        /// <summary>
        /// Walks through a dungeon of many rooms: visits everything it has seen, then everything it has not, and tries
        /// a few steps in every direction to stay out of trouble.
        /// </summary>
        private static Vector2 Explore(CombatSim sim, float comfort, bool isCareless)
        {
            Vector2 party = sim.PartyPosition;
            Vector2 goal = ChooseGoal(sim, out float pull);
            Vector2 way = sim.WayTo(goal) - party;
            way = way.Length() < 0.3f ? Vector2.Zero : Vector2.Normalize(way);

            Vector2 best = Vector2.Zero;
            float bestScore = -Danger(sim, party, comfort, isCareless);
            for (int i = 0; i < 16; i++)
            {
                float angle = i * MathF.PI / 8f;
                var direction = new Vector2(MathF.Cos(angle), MathF.Sin(angle));
                Vector2 there = party + direction * 1.6f;
                if (!sim.Map.Fits(party, there, 0.9f)) continue;
                float score = pull * Vector2.Dot(direction, way) - Danger(sim, there, comfort, isCareless);
                if (score <= bestScore) continue;
                bestScore = score;
                best = direction;
            }

            return best;
        }

        /// <summary>Explores until a time, then walks to a place and never leaves it, except for downed heroes close by.</summary>
        public static Func<CombatSim, Vector2> Camp(Func<CombatSim, Vector2> place, float from = 20f)
        {
            Vector2? spot = null;
            return sim =>
            {
                if (sim.Time < from) return Kite(sim);
                if (sim.IsEscaping) return Kite(sim);
                spot ??= place(sim);
                Vector2 way = sim.WayTo(spot.Value) - sim.PartyPosition;
                return way.Length() < 0.4f ? Vector2.Zero : Limit(way);
            };
        }

        /// <summary>Kites, but goes to whatever can be used on a map drawn by hand while there is room to breathe.</summary>
        public static Vector2 Handy(CombatSim sim)
        {
            Device best = null;
            float least = 30f;
            foreach (Device device in sim.Devices)
            {
                float walk = device.IsOpen ? float.PositiveInfinity : sim.WalkTo(device.Position);
                if (walk >= least) continue;
                least = walk;
                best = device;
            }

            int close = 0;
            foreach (Enemy enemy in sim.Enemies)
                if (!enemy.IsAsleep && Vector2.Distance(enemy.Position, sim.PartyPosition) < 3f) close++;
            if (best == null || close > 5 || sim.IsEscaping) return Kite(sim);
            return least < 0.8f ? Vector2.Zero : Toward(sim, best.Position);
        }

        /// <summary>The middle of an ordinary hallway.</summary>
        public static Vector2 Hallway(CombatSim sim) => sim.Traps[0].Position + new Vector2(0.01f);

        /// <summary>The far corner of the chamber with the longest way from the hall.</summary>
        public static Vector2 DeadEnd(CombatSim sim)
        {
            Vector2 best = sim.PartyPosition;
            float furthest = 0f;
            foreach (MapRoom room in sim.Map.Rooms)
                for (int corner = 0; corner < 4; corner++)
                {
                    Vector2 spot = sim.Map.CentreOf(corner % 2 == 0 ? room.Cells.X + 1 : room.Cells.Right - 2, corner < 2 ? room.Cells.Y + 1 : room.Cells.Top - 2);
                    float distance = sim.WalkTo(spot);
                    if (float.IsInfinity(distance) || distance <= furthest) continue;
                    furthest = distance;
                    best = spot;
                }

            return best;
        }

        /// <summary>The far end of the secret room, or the hall while it is closed.</summary>
        public static Vector2 SecretRoom(CombatSim sim)
        {
            foreach (MapDoor door in sim.Map.Doors)
                if (door.IsSecret) sim.Map.Open(door);
            foreach (MapRoom room in sim.Map.Rooms)
                if (room.Kind == RoomKind.Secret) return sim.Map.CentreOf(room.Cells.X + 1, room.Cells.Y + 1);
            return Vector2.Zero;
        }

        private static float Danger(CombatSim sim, Vector2 at, float comfort, bool isCareless)
        {
            float danger = 0f;
            foreach (Enemy enemy in sim.Enemies)
            {
                float distance = MathF.Max(0.4f, Vector2.Distance(at, enemy.Position) - enemy.Radius);
                if (sim.Config.StatsFor(enemy.Type).IsRooted) continue;
                if (distance >= comfort || !sim.Map.Sees(at, enemy.Position)) continue;
                danger += (enemy.IsBoss ? 5f : 1f) * (1f / distance - 1f / comfort);
            }

            if (isCareless) return danger;
            if (IsAimedAt(sim, at)) danger += 8f;
            foreach (Hazard hazard in sim.Hazards)
                if (Vector2.Distance(at, hazard.Position) < hazard.Radius + 1f) danger += hazard.Type == HazardType.Pool ? 2f : 6f;
            foreach (Trap trap in sim.Traps)
                if (trap.IsFound && !trap.IsDisarmed && Vector2.Distance(at, trap.Position) < sim.Config.TrapRadius + 1f) danger += 1f;
            return danger;
        }

        /// <summary>In the way of a charge, or in front of a boss that is about to throw a fan of shots.</summary>
        private static bool IsAimedAt(CombatSim sim, Vector2 at)
        {
            bool charges = sim.BossAction == BossAction.WarnCharge || sim.BossAction == BossAction.Charge;
            if (!charges && sim.BossAction != BossAction.WarnFan) return false;
            foreach (Enemy enemy in sim.Enemies)
            {
                if (enemy.Type != EnemyType.Boss) continue;
                Vector2 offset = at - enemy.Position;
                float ahead = Vector2.Dot(offset, sim.BossAim);
                if (!charges) return ahead > offset.Length() * MathF.Cos(sim.Config.BossFanDegrees * MathF.PI / 360f);
                float reach = enemy.Radius + 1.5f;
                return ahead > -reach && ahead < sim.Config.BossChargeSpeed * sim.Config.BossChargeSeconds + reach &&
                    (offset - sim.BossAim * ahead).Length() < reach;
            }

            return false;
        }

        private static Vector2 OutOfTheWay(CombatSim sim)
        {
            if (!IsAimedAt(sim, sim.PartyPosition)) return Vector2.Zero;
            foreach (Enemy enemy in sim.Enemies)
            {
                if (enemy.Type != EnemyType.Boss) continue;
                var side = new Vector2(-sim.BossAim.Y, sim.BossAim.X);
                return Vector2.Dot(sim.PartyPosition - enemy.Position, side) < 0f ? side * -4f : side * 4f;
            }

            return Vector2.Zero;
        }

        private static Vector2 ChooseGoal(CombatSim sim, out float pull)
        {
            Vector2 party = sim.PartyPosition;
            pull = 1.5f;
            foreach (Hero hero in sim.Heroes)
                if (hero.IsDown && Vector2.Distance(hero.Position, party) > 1f)
                {
                    pull = 3f;
                    return hero.Position;
                }

            if (sim.IsEscaping)
            {
                pull = 4f;
                return sim.HoardOrGate();
            }

            if (sim.BossHealth > 0f)
            {
                foreach (Enemy enemy in sim.Enemies)
                    if (sim.Config.StatsFor(enemy.Type).IsRooted) return enemy.Position;
                // The great hall is the best place for it. Around in circles, so the boss never pins the party down.
                float angle = MathF.Atan2(party.Y * 1.6f, party.X) + 0.9f;
                return new Vector2(MathF.Cos(angle) * sim.Map.Plan.HallWidth, MathF.Sin(angle) * sim.Map.Plan.HallHeight) * 0.3f;
            }

            foreach (Gem gem in sim.Gems)
                if (!gem.IsPulled && Vector2.Distance(gem.Position, party) < 6f && sim.WalkTo(gem.Position) < 9f) return gem.Position;
            foreach (Pickup pickup in sim.Pickups)
                if (sim.WalkTo(pickup.Position) < 9f) return pickup.Position;

            Vector2 goal = party;
            float nearest = float.MaxValue;
            bool healthy = sim.Health() > 0.6f;
            if (healthy)
            {
                foreach (Chest chest in sim.Chests) Consider(chest.Position, !chest.IsOpen);
                foreach (Shrine shrine in sim.Shrines) Consider(shrine.Position, !shrine.IsOpen);
                if (sim.Cage != null) Consider(sim.Cage.Position, !sim.Cage.IsOpen);
                if (sim.KeyIsFound) Consider(sim.KeyPosition, sim.KeyIsHere);
                if (sim.CrackedWall != null && (sim.CanBreakWall || sim.VaultIsOpen)) Consider(sim.CrackedWall.Position - new Vector2(sim.CrackedWall.Side * 1.5f, 0f), !sim.VaultIsOpen);
                foreach (MapDoor door in sim.Map.Doors)
                {
                    // The door itself is a wall. Stand on the side that can be reached.
                    Vector2 side = (door.IsSideways ? Vector2.UnitX : Vector2.UnitY) * 1.6f;
                    Vector2 front = sim.WalkTo(door.Position + side) < sim.WalkTo(door.Position - side) ? door.Position + side : door.Position - side;
                    Consider(front, door.IsFound && !door.IsOpen);
                }

                foreach (Enemy enemy in sim.Enemies) Consider(enemy.Position, enemy.Type == EnemyType.Goblin);
            }

            if (nearest < float.MaxValue) return goal;

            for (int y = 1; y < sim.Map.Height - 1; y++)
            for (int x = 1; x < sim.Map.Width - 1; x++)
                if (sim.Map.IsOpen(x, y) && !sim.Map.IsExplored(x, y)) Consider(sim.Map.CentreOf(x, y), true);
            if (nearest < float.MaxValue) return goal;

            // Nothing left to find, so from room to room.
            return sim.Map.Rooms[(int)(sim.Time / 12f) % sim.Map.Rooms.Count].Middle;

            void Consider(Vector2 place, bool isUseful)
            {
                if (!isUseful) return;
                float distance = sim.WalkTo(place);
                if (distance >= nearest) return;
                nearest = distance;
                goal = place;
            }
        }

        /// <summary>From 0 to 1, for the whole party.</summary>
        private static float Health(this CombatSim sim)
        {
            float health = 0f, full = 0f;
            foreach (Hero hero in sim.Heroes)
            {
                health += hero.Health;
                full += hero.Stats.MaxHealth;
            }

            return health / full;
        }

        private static Vector2 HoardOrGate(this CombatSim sim)
        {
            Vector2 goal = sim.GatePosition;
            float best = float.MaxValue;
            foreach (Vector2 pile in sim.Hoard)
            {
                float there = sim.WalkTo(pile);
                float walk = there + Vector2.Distance(pile, sim.GatePosition) * 1.5f;
                if (there >= best || walk / sim.Config.PartySpeed * 1.4f > sim.EscapeTime) continue;
                best = there;
                goal = pile;
            }

            return goal;
        }

        /// <summary>Breaks into the vault, empties it and leaves again. Null when there is nothing to do there, or while it is too dangerous.</summary>
        private static Vector2? ToVault(CombatSim sim)
        {
            if (sim.CrackedWall == null || sim.BossHealth >= 0f || !sim.VaultIsOpen && !sim.CanBreakWall) return null;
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

        /// <summary>The next steps toward a place, around walls if there are any.</summary>
        public static Vector2 Toward(CombatSim sim, Vector2 goal) => Vector2.Normalize(sim.WayTo(goal) - sim.PartyPosition + new Vector2(0.0001f));

        /// <summary>
        /// Walks to the puzzle of the floor and does what it asks for. It knows the answers, like a player who has worked
        /// them out. The riddle has to be answered by the caller.
        /// </summary>
        public static Func<CombatSim, Vector2> PuzzleSolver()
        {
            int figure = -1, leg = 0;
            return sim =>
            {
                Vector2? goal = null;
                switch (sim.Puzzle)
                {
                    case PlatePuzzle plates:
                        if (sim.Formation != plates.Figure) sim.Formation = plates.Figure;
                        if (figure != plates.Done) (figure, leg) = (plates.Done, 0);
                        // The line has to walk along the path to its end. The others only stand in the middle.
                        goal = plates.Figure == Formation.Snake ? plates.Plates[3 - leg] : plates.Position;
                        if (plates.Figure == Formation.Snake && leg < 3 && Vector2.Distance(sim.PartyPosition, goal.Value) < 0.1f) goal = plates.Plates[3 - ++leg];
                        break;
                    case StonePuzzle stones:
                        goal = stones.IsListening ? stones.Stones[stones.Tune[stones.Notes]] : stones.Position;
                        break;
                    case MirrorPuzzle mirrors:
                        goal = mirrors.ToTurn()[0].Position;
                        break;
                    case RiddlePuzzle riddle:
                        goal = riddle.Position;
                        break;
                }

                return goal == null || Vector2.Distance(sim.PartyPosition, goal.Value) < 0.06f ? Vector2.Zero : Toward(sim, goal.Value);
            };
        }

        /// <summary>Shows a party every room before its first step, except that it still has to find secrets and traps.</summary>
        public static void RevealMap(CombatSim sim)
        {
            if (sim.Map == null) return;
            foreach (MapRoom room in sim.Map.Rooms)
                // From many places, because of what stands in the rooms.
                for (int y = room.Cells.Y; y < room.Cells.Top; y += 3)
                for (int x = room.Cells.X; x < room.Cells.Right; x += 3)
                    if (sim.Map.IsOpen(x, y)) sim.Map.Look(sim.Map.CentreOf(x, y), 20f);
        }

        /// <summary>Takes the nearest pile for as long as there is time to reach the gate afterwards.</summary>
        public static Vector2 ToHoardOrGate(CombatSim sim)
        {
            if (sim.Map != null) return Toward(sim, sim.HoardOrGate());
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
            return PlayOn(sim, bot, maxSeconds, floors);
        }

        public static CombatSim PlayOn(CombatSim sim, Func<CombatSim, Vector2> bot, float maxSeconds, int floors = 1)
        {
            Vector2 move = Vector2.Zero;
            float nextDecision = 0f;
            while (!sim.IsOver && sim.Time < maxSeconds)
            {
                if (sim.IsChoosing) sim.Choose(0);
                DecideAtGate(sim, floors);
                // Between walls a new plan every step only makes the party tremble.
                if (sim.Map == null || sim.Time >= nextDecision)
                {
                    move = bot(sim);
                    nextDecision = sim.Time + 0.15f;
                }

                sim.Step(move);
            }

            return sim;
        }

        /// <summary>Plays like someone still learning: slow to react, picks cards at random and rarely uses abilities.</summary>
        public static CombatSim PlayCasually(int seed, IReadOnlyList<HeroClass> party = null) =>
            PlayCasually(new CombatSim(new SimConfig(), seed, party), seed);

        public static CombatSim PlayCasually(CombatSim sim, int seed, int floors = 1, bool isCareless = false)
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
                    move = isCareless ? Careless(sim) : Kite(sim);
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

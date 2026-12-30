using System;
using System.Collections.Generic;
using System.Numerics;

namespace DungeonCrawlers.Sim
{
    // Everything that comes with a dungeon of several rooms: finding the way, what the party has seen, doors, secret
    // passages and traps. A run without a map plan takes place in one open room, and none of this happens.
    public sealed partial class CombatSim
    {
        /// <summary>How far the party sees. A little more than the screen shows.</summary>
        private const float Sight = 15f;

        /// <summary>The party walks into a secret passage or a door it has the key for from this close.</summary>
        private const float DoorReach = 2.6f;
        private const float KeyReach = 1.3f;

        /// <summary>Nothing walks further than this between two looks at the walls.</summary>
        private const float LongestStep = 0.4f;

        /// <summary>Separate, so changing the map does not change which enemies or treasure come.</summary>
        private readonly SimRandom _mapRandom;
        private readonly List<Trap> _traps = new List<Trap>();
        private readonly List<Chest> _unseenChests = new List<Chest>();
        private readonly List<Shrine> _unseenShrines = new List<Shrine>();
        private FlowField _toParty;
        private FlowField _toGoblinGoal;
        private int _lookedFrom;
        private int _lookedAt;

        /// <summary>Null when the whole dungeon is one open room.</summary>
        public DungeonMap Map { get; private set; }

        /// <summary>Traps the party has not found yet are here too.</summary>
        public IReadOnlyList<Trap> Traps => _traps;

        /// <summary>Where the key to the locked door lies, whether the party has seen it or not.</summary>
        public Vector2 KeyPosition { get; private set; }
        public bool KeyIsFound { get; private set; }

        /// <summary>The key is still on the floor.</summary>
        public bool KeyIsHere { get; private set; }
        public bool HasKey { get; private set; }

        /// <summary>Where the healing spring is, or null if there is none.</summary>
        public Vector2? SpringPosition { get; private set; }
        public bool SpringIsFound { get; private set; }

        /// <summary>It heals the party once.</summary>
        public bool SpringIsDry { get; private set; }

        /// <summary>The room where monsters sleep, or null once they are there.</summary>
        private MapRoom _den;
        private float _sleepersSeenAt;
        private bool _sleepersWait;
        private bool _sleepersAreSeen;

        // On all floors together.
        public int SecretsFound { get; private set; }
        public int TrapsDisarmed { get; private set; }
        public int DoorsOpened { get; private set; }

        /// <summary>How good the standing heroes together are at noticing things, up to a limit.</summary>
        public int Scouting
        {
            get
            {
                int sum = 0;
                foreach (Hero hero in Heroes)
                    if (!hero.IsDown) sum += hero.Stats.Scouting;
                return Math.Min(sum, Config.MaxScouting);
            }
        }

        /// <summary>From how far away the party notices traps.</summary>
        public float NoticeRadius => Config.NoticeRadius + Config.NoticePerScouting * Scouting;

        // Setting up

        private void BuildMap()
        {
            _traps.Clear();
            _unseenChests.Clear();
            _unseenShrines.Clear();
            KeyIsFound = KeyIsHere = HasKey = SpringIsFound = SpringIsDry = _sleepersWait = false;
            SpringPosition = null;
            _den = null;
            _lookedFrom = -1;
            Puzzle = null;
            Map = Config.Map == null || Config.IsOneRoom ? null
                : FindDesign() is DesignedMap design ? new DungeonMap(Config.Map, design, _mapRandom)
                : new DungeonMap(Config.Map, Config.Map.RoomsAt(Config.Depth + Floor - 1, _mapRandom), _mapRandom);
            if (Map == null) return;

            Config.RoomHalfSize = Map.HalfSize;
            _toParty = new FlowField(Map);
            _toGoblinGoal = new FlowField(Map);
            PartyPosition = PreviousPartyPosition = Map.StartRoom.Middle;
            _toParty.Lead(PartyPosition);
            FurnishDesign();
            FurnishRooms();
            SetTraps();
        }

        private void FurnishRooms()
        {
            var chambers = new List<MapRoom>();
            var specials = new List<MapRoom>();
            MapRoom treasury = null, secret = null;
            foreach (MapRoom room in Map.Rooms)
            {
                if (room.Special != null) specials.Add(room);
                else if (room.Kind == RoomKind.Chamber && room != Map.PuzzleRoom && room != Map.StartRoom) chambers.Insert((int)(_mapRandom.Next() * (chambers.Count + 1)), room);
                if (room.Kind == RoomKind.Treasury) treasury = room;
                if (room.Kind == RoomKind.Secret) secret = room;
            }

            // A small map may have hardly any other room left.
            if (chambers.Count < 2) chambers.AddRange(specials);

            // The key lies in the most distant chamber, among monsters that sleep. It is the only thing there.
            MapRoom den = chambers[0];
            foreach (MapRoom room in chambers)
                if (WalkTo(PlaceIn(room)) > WalkTo(PlaceIn(den))) den = room;
            chambers.Remove(den);
            if (Config.Map.Sleepers > 0) _den = den;

            int next = 0;
            ChestStats[] chests = Config.Chests;
            // Below the first floor there is one chest, and it is the good one.
            for (int i = Floor > 1 ? Math.Max(0, chests.Length - 1) : 0; i < chests.Length; i++)
            {
                MapRoom room = i == chests.Length - 1 ? treasury : i == chests.Length - 2 ? secret : NextChamber();
                _unseenChests.Add(NewChest(chests[i], i < chests.Length - 2 && SpecialSpot(RoomContent.Chest) is Vector2 spot ? spot : SpotIn(room, _mapRandom)));
            }

            if (Floor == 1)
                foreach (ShrineStats stats in Config.Shrines)
                    _unseenShrines.Add(new Shrine(stats, stats.Kind == ShrineKind.Altar && SpecialSpot(RoomContent.Shrine) is Vector2 spot ? spot : SpotIn(NextChamber(), _mapRandom),
                        stats.Kind == ShrineKind.Altar ? DrawBlessings() : Array.Empty<Blessing>()));

            if (Config.Map.HasSpring) SpringPosition = SpecialSpot(RoomContent.Spring) ?? PlaceIn(NextChamber());
            if (chests.Length == 0) return;
            KeyIsHere = true;
            KeyPosition = FarSideOf(den);

            MapRoom NextChamber() => chambers[next++ % chambers.Count];

            // Each special room is used once, and never if it is the den.
            Vector2? SpecialSpot(RoomContent content)
            {
                MapRoom room = specials.Find(r => r.Special.Holds == content && r != den);
                specials.Remove(room);
                return room?.Mark;
            }
        }

        /// <summary>Something may stand in the middle of a special room.</summary>
        private static Vector2 PlaceIn(MapRoom room) => room.Special != null ? room.Mark : room.Middle;

        /// <summary>Away from where the party comes in, so that sleepers are seen before they wake.</summary>
        private Vector2 FarSideOf(MapRoom room)
        {
            const int margin = 3;
            Vector2 best = PlaceIn(room);
            CellRect cells = room.Cells;
            for (int y = margin; y < cells.Height - margin; y++)
            for (int x = margin; x < cells.Width - margin; x++)
            {
                Vector2 spot = Map.CentreOf(cells.X + x, cells.Y + y);
                if (Map.IsOpenAt(spot) && WalkTo(spot) is var way && !float.IsInfinity(way) && way > WalkTo(best)) best = spot;
            }

            return best;
        }

        /// <summary>Somewhere in a room with space to walk around it.</summary>
        private Vector2 SpotIn(MapRoom room, SimRandom random)
        {
            Vector2 spot = Map.FindSpot(room, random);
            // Not on top of the spring, or of the other things in the room.
            for (int attempt = 0; attempt < 10 && IsTaken(spot); attempt++) spot = Map.FindSpot(room, random);
            return spot;
        }

        private bool IsTaken(Vector2 spot)
        {
            const float apart = 3f;
            return SpringPosition is Vector2 spring && Vector2.Distance(spring, spot) < apart || KeyIsHere && Vector2.Distance(KeyPosition, spot) < apart ||
                   _unseenChests.Exists(c => Vector2.Distance(c.Position, spot) < apart) || _unseenShrines.Exists(s => Vector2.Distance(s.Position, spot) < apart);
        }

        private void SetTraps()
        {
            List<Vector2> spots = Map.TrapSpots;
            for (int i = 0; i < Config.Map.Traps && spots.Count > 0; i++)
            {
                int pick = (int)(_mapRandom.Next() * spots.Count);
                _traps.Add(new Trap(Config.Map.Trap, spots[pick]));
                spots.RemoveAt(pick);
            }
        }

        // Every step

        private void UpdateMap()
        {
            if (Map == null) return;
            _toParty.Lead(PartyPosition);
            LookAround();
            FindSpecialRooms();
            UpdateKey();
            UpdateDoors();
            UpdateGates();
            UpdateDesign();
            UpdateSpring();
            UpdateSleepers();
            UpdateTraps();
            UpdatePuzzle();
        }

        private void LookAround()
        {
            int cell = Map.CellAt(PartyPosition);
            if (cell == _lookedFrom && Map.Version == _lookedAt) return;
            _lookedFrom = cell;
            _lookedAt = Map.Version;
            Map.Look(PartyPosition, Sight);

            for (int i = _unseenChests.Count - 1; i >= 0; i--)
            {
                Chest chest = _unseenChests[i];
                if (!Map.IsExploredAt(chest.Position)) continue;
                _unseenChests.RemoveAt(i);
                _chests.Add(chest);
                Emit(SimEventType.ChestAppeared, chest.Position, Vector2.Zero, 1f, _chests.Count - 1);
            }

            for (int i = _unseenShrines.Count - 1; i >= 0; i--)
            {
                Shrine shrine = _unseenShrines[i];
                if (!Map.IsExploredAt(shrine.Position)) continue;
                _unseenShrines.RemoveAt(i);
                _shrines.Add(shrine);
                Emit(SimEventType.ShrineAppeared, shrine.Position, Vector2.Zero, 1f, _shrines.Count - 1);
            }
        }

        /// <summary>A room has to be entered. What can be seen from the door says enough until then.</summary>
        private void FindSpecialRooms()
        {
            for (int i = 0; i < Map.Rooms.Count; i++)
            {
                MapRoom room = Map.Rooms[i];
                if (room.Special == null || room.IsFound || !Map.IsIn(room, PartyPosition)) continue;
                room.IsFound = true;
                Emit(SimEventType.RoomFound, room.Middle, Vector2.Zero, 1f, i);
            }
        }

        private void UpdateKey()
        {
            if (!KeyIsHere) return;
            if (!KeyIsFound && Map.IsExploredAt(KeyPosition))
            {
                KeyIsFound = true;
                Emit(SimEventType.KeyFound, KeyPosition, Vector2.Zero, 1f, 0);
            }

            if (Vector2.Distance(KeyPosition, PartyPosition) > KeyReach) return;
            KeyIsHere = false;
            HasKey = true;
            Emit(SimEventType.KeyTaken, KeyPosition, Vector2.Zero, 1f, 0);
        }

        private void UpdateDoors()
        {
            ReadTornMap();
            for (int i = 0; i < Map.Doors.Count; i++)
            {
                MapDoor door = Map.Doors[i];
                if (door.IsOpen) continue;
                float distance = door.IsSecret ? DistanceToWall(door) : Vector2.Distance(door.Position, PartyPosition);
                if (!door.IsFound)
                {
                    // Nobody sees a hidden one from afar, and without an eye for such things nobody ever does.
                    if (door.IsSecret && Scouting == 0 || distance > (door.IsSecret ? Config.SecretReach : Sight) || !SeesDoor(door)) continue;
                    door.IsFound = true;
                    if (door.IsSecret)
                    {
                        // The other end of a passage is no secret to someone who knows this one.
                        bool isNew = !door.OtherEnd.IsFound;
                        door.OtherEnd.IsFound = true;
                        door.FoundAt = Time;
                        if (isNew) SecretsFound++;
                    }

                    Emit(door.IsSecret ? SimEventType.SecretFound : SimEventType.DoorFound, door.Position, Vector2.Zero, 1f, i);
                }

                bool near = distance <= DoorReach;
                if (!(door.IsSecret ? near && Time >= door.FoundAt + Config.SecretOpenSeconds : near && HasKey || WorkOn(door))) continue;
                Map.Open(door);
                _toParty.Lead(PartyPosition);
                if (!door.IsSecret)
                {
                    DoorsOpened++;
                    // Nobody needs it once the lock is picked.
                    KeyIsHere = false;
                }

                Emit(SimEventType.DoorOpened, door.Position, Vector2.Zero, 2f, i);
            }
        }

        /// <summary>From the party to the nearest stone of a hidden door, which can be as wide as a hallway.</summary>
        private float DistanceToWall(MapDoor door)
        {
            Vector2 min = Map.MinOf(door.Cells), max = min + new Vector2(door.Cells.Width, door.Cells.Height);
            return Vector2.Distance(PartyPosition, Vector2.Clamp(PartyPosition, min, max));
        }

        /// <summary>A door is part of the wall, so what counts is the floor right in front of it.</summary>
        private bool SeesDoor(MapDoor door)
        {
            Vector2 axis = door.IsSideways ? Vector2.UnitX : Vector2.UnitY;
            float side = Vector2.Dot(PartyPosition - door.Position, axis) < 0f ? -1f : 1f;
            return Map.Sees(PartyPosition, door.Position + axis * side);
        }

        // Gates

        private void UpdateGates()
        {
            for (int i = 0; i < Map.Gates.Count; i++)
            {
                MapGate gate = Map.Gates[i];
                if (gate.IsBroken) continue;
                gate.Wait = MathF.Max(0f, gate.Wait - StepSeconds);
                if (gate.IsShut)
                {
                    bool isSmashed = BossIsAt(gate);
                    if (!isSmashed && gate.Wait > 0f) continue;
                    gate.IsBroken = isSmashed;
                    gate.Wait = Config.GateRestSeconds;
                    MoveGate(gate, false);
                    Emit(isSmashed ? SimEventType.GateBroken : SimEventType.GateRose, gate.Position, Vector2.Zero, 2f, i);
                    continue;
                }

                if (!IsChasedThrough(gate) || gate.Wait > 0f) continue;
                gate.Wait = Config.GateSeconds;
                PushBack(gate);
                MoveGate(gate, true);
                Emit(SimEventType.GateFell, gate.Position, Vector2.Zero, 2f, i);
            }
        }

        private void MoveGate(MapGate gate, bool isShut)
        {
            Map.Move(gate, isShut);
            _toParty.Lead(PartyPosition);
        }

        /// <summary>How far a place is in front of a gate (above 0) or behind it, along the hallway.</summary>
        private static float Along(MapGate gate, Vector2 position) =>
            gate.IsSideways ? position.X - gate.Position.X : position.Y - gate.Position.Y;

        private static float Aside(MapGate gate, Vector2 position) =>
            MathF.Abs(gate.IsSideways ? position.Y - gate.Position.Y : position.X - gate.Position.X) - (gate.Cells.Width + gate.Cells.Height - 1) * 0.5f;

        /// <summary>The whole party has just walked through, and a crowd is right behind it.</summary>
        private bool IsChasedThrough(MapGate gate)
        {
            const float near = 1.2f, far = 6f, clear = 0.8f;
            float along = Along(gate, PartyPosition), side = along > 0f ? 1f : -1f;
            if (MathF.Abs(along) > far || Aside(gate, PartyPosition) > far)
            {
                gate.Side = gate.CameFrom = 0f;
                return false;
            }

            if (MathF.Abs(along) < near) return false;
            if (gate.Side != side) (gate.CameFrom, gate.Side) = (gate.Side, side);
            if (gate.CameFrom == 0f) return false;
            // Nobody gets locked out. The last hero of a Snake is a long way behind.
            if (!Array.TrueForAll(Heroes, h => h.IsDown || Along(gate, h.Position) * side > clear)) return false;

            int followers = 0;
            foreach (Enemy enemy in Enemies)
                if (!enemy.IsAsleep && Along(gate, enemy.Position) * side < 0f && Vector2.Distance(enemy.Position, gate.Position) < far + 1f) followers++;
            if (followers < Config.GateCrowd) return false;
            gate.CameFrom = 0f;
            return true;
        }

        /// <summary>Whoever stands under the gate ends up on the far side.</summary>
        private void PushBack(MapGate gate)
        {
            for (int i = 0; i < EnemyCount; i++)
            {
                ref Enemy enemy = ref _enemies[i];
                float reach = 0.55f + enemy.Radius, along = Along(gate, enemy.Position);
                if (along * gate.Side <= -reach || along * gate.Side > reach || Aside(gate, enemy.Position) > 0f) continue;
                if (Config.StatsFor(enemy.Type).PassesWalls) continue;
                float shift = -gate.Side * reach - along;
                enemy.Position += gate.IsSideways ? new Vector2(shift, 0f) : new Vector2(0f, shift);
            }
        }

        /// <summary>Close enough to smash through. A moment before it would be stopped, so a charge runs on.</summary>
        private bool BossIsAt(MapGate gate)
        {
            foreach (Enemy enemy in Enemies)
                if (enemy.IsBoss && MathF.Abs(Along(gate, enemy.Position)) < enemy.Radius + 1f && Aside(gate, enemy.Position) < enemy.Radius) return true;
            return false;
        }

        // The spring and the sleepers

        private void UpdateSpring()
        {
            if (!(SpringPosition is Vector2 spring) || SpringIsDry) return;
            if (!SpringIsFound && Map.IsExploredAt(spring))
            {
                SpringIsFound = true;
                Emit(SimEventType.SpringFound, spring, Vector2.Zero, 1f, 0);
            }

            if (Vector2.Distance(PartyPosition, spring) > Config.SpringReach) return;
            float health = 0f, full = 0f;
            foreach (Hero hero in Heroes)
            {
                if (hero.IsDown) continue;
                health += hero.Health;
                full += hero.Stats.MaxHealth;
            }

            if (health >= full * Config.SpringThirst) return;
            SpringIsDry = true;
            foreach (Hero hero in Heroes) Heal(hero, hero.Stats.MaxHealth * Config.SpringHeal);
            Emit(SimEventType.SpringUsed, spring, Vector2.Zero, Config.SpringReach, 0);
        }

        private void UpdateSleepers()
        {
            if (_den != null)
            {
                // Before anyone can look inside: what stands in the room may hide them until the party is right beside them.
                if (!Map.IsExploredAt(PlaceIn(_den)) && WalkTo(PlaceIn(_den)) > Config.SleepersAppear) return;
                PutToSleep(KeyPosition);
                _den = null;
            }

            if (!_sleepersWait) return;
            bool isAwake = false;
            for (int i = 0; i < EnemyCount && !isAwake; i++)
            {
                Enemy enemy = _enemies[i];
                if (enemy.IsAsleep && !_sleepersAreSeen && Map.IsExploredAt(enemy.Position))
                {
                    _sleepersAreSeen = true;
                    Emit(SimEventType.SleepersFound, enemy.Position, Vector2.Zero, 1f, 0);
                }

                bool isInSight = enemy.IsAsleep && Map.Sees(enemy.Position, PartyPosition);
                // Around a corner they can be very close. The player gets a moment to stop.
                if (isInSight) _sleepersSeenAt = MathF.Min(_sleepersSeenAt, Time);
                isAwake = enemy.IsAsleep && (enemy.Health < enemy.MaxHealth ||
                    isInSight && Time > _sleepersSeenAt + Config.WakeSeconds && Vector2.Distance(enemy.Position, PartyPosition) < Config.WakeDistance);
                if (isAwake) Emit(SimEventType.SleepersWoke, enemy.Position, Vector2.Zero, 1f, 0);
            }

            if (!isAwake) return;
            _sleepersWait = false;
            for (int i = 0; i < EnemyCount; i++) _enemies[i].IsAsleep = false;
        }

        private void PutToSleep(Vector2 middle)
        {
            int before = EnemyCount;
            for (int i = 0; i < Config.Map.Sleepers; i++)
            {
                bool isGuardian = i == 0;
                float angle = i * MathF.PI * 2f / Config.Map.Sleepers, distance = isGuardian ? 1.6f : 2.2f + _mapRandom.Next() * 1.3f;
                Vector2 bed = ClampToRoom(middle + new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * distance, 0.6f);
                AddEnemy(ChooseSpawn().Type, bed, isGuardian ? ChampionTrait.Giant : ChampionTrait.None);
            }

            for (int i = before; i < EnemyCount; i++) _enemies[i].IsAsleep = true;
            if (EnemyCount == before) return;
            _enemies[before].IsGuardian = true;
            _sleepersWait = true;
            _sleepersAreSeen = false;
            _sleepersSeenAt = float.PositiveInfinity;
        }

        // Traps

        private void UpdateTraps()
        {
            for (int i = 0; i < _traps.Count && !IsOver; i++)
            {
                Trap trap = _traps[i];
                trap.Rest = MathF.Max(0f, trap.Rest - StepSeconds);
                float distance = Vector2.Distance(trap.Position, PartyPosition);
                if (!trap.IsFound && distance <= NoticeRadius && Map.Sees(PartyPosition, trap.Position)) FindTrap(i);

                if (trap.Warning > 0f)
                {
                    trap.Warning -= StepSeconds;
                    if (trap.Warning <= 0f) Spring(i);
                    continue;
                }

                if (trap.IsDisarmed)
                {
                    if (trap.Charges > 0 && trap.Rest <= 0f && EnemiesOn(trap) >= Config.TrapCrowd) SetOff(i);
                    continue;
                }

                if (trap.Rest <= 0f && Array.Exists(Heroes, h => !h.IsDown && h.LeapTime <= 0f && Vector2.Distance(h.Position, trap.Position) <= Config.TrapRadius))
                {
                    FindTrap(i);
                    SetOff(i);
                    continue;
                }

                if (trap.IsFound && distance <= Config.DisarmReach && Map.Sees(PartyPosition, trap.Position)) Disarm(i);
            }
        }

        private void FindTrap(int index)
        {
            if (_traps[index].IsFound) return;
            _traps[index].IsFound = true;
            Emit(SimEventType.TrapFound, _traps[index].Position, Vector2.Zero, Config.TrapRadius, index);
        }

        private void SetOff(int index)
        {
            _traps[index].Warning = Config.TrapWarningSeconds;
            Emit(SimEventType.TrapTriggered, _traps[index].Position, Vector2.Zero, Config.TrapRadius, index);
        }

        private void Disarm(int index)
        {
            Trap trap = _traps[index];
            int scouting = Scouting;
            trap.Progress += (1f + Config.DisarmPerScouting * scouting) / Config.DisarmSeconds * StepSeconds;
            if (trap.Progress < 1f) return;
            trap.Progress = 1f;
            trap.IsDisarmed = true;
            // Someone who knows how these work turns them on the monsters.
            if (scouting > 0) trap.Charges = Config.TrapCharges;
            TrapsDisarmed++;
            Emit(SimEventType.TrapDisarmed, trap.Position, Vector2.Zero, Config.TrapRadius, index);
        }

        private int EnemiesOn(Trap trap)
        {
            int count = 0;
            _grid.Query(trap.Position, Config.TrapRadius + MaxEnemyRadius, _nearby);
            foreach (int i in _nearby)
                if (_enemies[i].Health > 0f && Touches(_enemies[i], trap.Position, Config.TrapRadius))
                    count += _enemies[i].IsBoss ? Config.TrapCrowd : 1;
            return count;
        }

        private void Spring(int index)
        {
            Trap trap = _traps[index];
            trap.Rest = Config.TrapRestSeconds;
            Emit(SimEventType.TrapSprung, trap.Position, Vector2.Zero, Config.TrapRadius, index);
            bool holds = trap.Kind == TrapKind.Webs || trap.Kind == TrapKind.Frost;

            _grid.Query(trap.Position, Config.TrapRadius + MaxEnemyRadius, _nearby);
            foreach (int i in _nearby)
            {
                ref Enemy enemy = ref _enemies[i];
                if (enemy.Health <= 0f || !Touches(enemy, trap.Position, Config.TrapRadius)) continue;
                if (holds)
                {
                    float seconds = Config.TrapHoldSeconds * (enemy.IsBoss ? Config.BossFreezeShare : 1f);
                    enemy.FreezeTime = MathF.Max(enemy.FreezeTime, seconds);
                }

                Smite(i, enemy.MaxHealth * (enemy.IsBoss ? Config.TrapBossShare : Config.TrapEnemyShare) * (holds ? 0.5f : 1f));
            }

            if (trap.IsDisarmed)
            {
                trap.Charges--;
                return;
            }

            float damage = Config.TrapDamage * (1f + Config.EnemyDamageGrowthPerWave * (Wave - 1)) * (holds ? 0.5f : 1f) * Config.MarkedDamageScale;
            for (int h = 0; h < PartySize; h++)
            {
                if (Vector2.Distance(Heroes[h].Position, trap.Position) > Config.TrapRadius || EscapesTrap(h)) continue;
                HurtHero(h, damage, HurtBy.Trap, KindOf(trap.Kind));
                if (holds) WebTime = MathF.Max(WebTime, Config.TrapHoldSeconds);
            }

            if (trap.Kind == TrapKind.Spores) AddPool(trap.Position, Config.Sporecap.PoolDamage, HurtBy.Trap, DamageKind.Poison);
        }

        private static DamageKind KindOf(TrapKind trap) => trap switch
        {
            TrapKind.Flames => DamageKind.Fire,
            TrapKind.Spores => DamageKind.Poison,
            TrapKind.Frost => DamageKind.Frost,
            _ => DamageKind.Physical
        };

        // Finding the way

        /// <summary>
        /// Where the party has to walk first to get somewhere: around the next corner, or straight there when nothing is
        /// in between.
        /// </summary>
        public Vector2 WayTo(Vector2 target) => Map == null ? target : _toParty.FirstStop(PartyPosition, target);

        /// <summary>How far the party has to walk to get somewhere. Infinity while there is no way.</summary>
        public float WalkTo(Vector2 target) => Map == null ? Vector2.Distance(PartyPosition, target) : _toParty.DistanceFrom(target);

        /// <summary>No wall is in between. Pillars do not count, because heroes shoot past them.</summary>
        private bool Sees(Vector2 from, Vector2 to) => Map == null || Map.Sees(from, to);

        /// <summary>Which way an enemy walks to get to a hero.</summary>
        private Vector2 Chase(in Enemy enemy, EnemyStats stats, Vector2 target)
        {
            if (Map == null || stats.PassesWalls || Map.Fits(enemy.Position, target, enemy.Radius)) return DirectionTo(enemy.Position, target);
            Vector2 way = _toParty.Toward(enemy.Position, enemy.Radius);
            return way == Vector2.Zero ? DirectionTo(enemy.Position, target) : way;
        }

        /// <summary>An enemy that has lost the party comes back from somewhere closer.</summary>
        private bool HasLostTheParty(in Enemy enemy, EnemyStats stats)
        {
            if (Map == null || enemy.IsBoss || enemy.Type == EnemyType.Goblin) return false;
            float distance = stats.PassesWalls ? Vector2.Distance(enemy.Position, PartyPosition) : _toParty.DistanceFrom(enemy.Position);
            return distance > Config.LostDistance;
        }

        private Vector2 FindSpawnPointOnMap(float distance)
        {
            for (int attempt = 0; attempt < 8; attempt++)
            {
                int cell = _toParty.Pick(distance, distance + Config.SpawnDepth, _random);
                if (cell < 0) break;
                Vector2 point = Map.CentreOf(cell);
                // Around a corner if possible.
                if (attempt < 6 && Map.Sees(PartyPosition, point)) continue;
                return AwayFromWalls(point);
            }

            int anywhere = _toParty.Pick(0f, float.MaxValue, _random);
            return AwayFromWalls(Map.CentreOf(anywhere));
        }

        /// <summary>Where the walls are too close together for that, the middle of the cell has to do.</summary>
        private Vector2 AwayFromWalls(Vector2 middle)
        {
            Vector2 point = ClampToRoom(middle, 1.1f);
            return Map.IsOpenAt(point) ? point : middle;
        }

        /// <summary>Anywhere the party can walk to.</summary>
        private Vector2 RandomPlace(SimRandom random, float margin, float furthest = float.MaxValue)
        {
            int cell = _toParty.Pick(0f, furthest, random);
            return ClampToRoom(Map.CentreOf(Math.Max(0, cell)), margin);
        }

        /// <summary>A free spot in a chamber, away from the party.</summary>
        private Vector2 FindChestPointOnMap(SimRandom random)
        {
            const float apart = 3f;
            Vector2 point = Vector2.Zero;
            for (int attempt = 0; attempt < 30; attempt++)
            {
                MapRoom room = Map.Rooms[(int)(random.Next() * Map.Rooms.Count)];
                if (room.Kind == RoomKind.Treasury || room.Kind == RoomKind.Secret || room == Map.PuzzleRoom) continue;
                point = ClampToRoom(SpotIn(room, random), 1.5f);
                if (Vector2.Distance(point, PartyPosition) < Config.MinChestDistance) continue;
                if (CageIsHere && Vector2.Distance(Cage.Position, point) < apart) continue;
                if (Puzzle != null && !Puzzle.IsOver && Puzzle.DistanceTo(point) < apart) continue;
                if (_shrines.Exists(s => Vector2.Distance(s.Position, point) < apart) || _unseenShrines.Exists(s => Vector2.Distance(s.Position, point) < apart)) continue;
                if (_chests.TrueForAll(c => Vector2.Distance(c.Position, point) >= apart) && _unseenChests.TrueForAll(c => Vector2.Distance(c.Position, point) >= apart)) break;
            }

            return point;
        }

        /// <summary>Moves something along a line and stops it at the first wall.</summary>
        private Vector2 Slide(Vector2 from, Vector2 offset, float radius)
        {
            int steps = (int)MathF.Ceiling(offset.Length() / LongestStep);
            for (int i = 0; i < steps; i++) from = ClampToRoom(from + offset / steps, radius);
            return from;
        }
    }
}

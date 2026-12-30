using System;
using System.Collections.Generic;
using System.Numerics;

namespace DungeonCrawlers.Sim
{
    // What happens after a boss falls: the scramble for its hoard, the race to the gate, and the way further down.
    public sealed partial class CombatSim
    {
        private const float GateMargin = 2f;
        private const float HoardMargin = 1f;

        /// <summary>Distance between the shots of one volley. A careful party fits through.</summary>
        private const float VolleyGap = 2.6f;
        private const int VolleyShots = 9;

        /// <summary>On a map, volleys come from no further away than this.</summary>
        private const float VolleyReach = 11f;
        private const int CrackLength = 5;

        /// <summary>Separate, so the endings do not change which enemies come.</summary>
        private readonly SimRandom _endingRandom;
        private readonly List<Vector2> _hoard = new List<Vector2>();
        private float _floorStart;
        private float _nextDanger;
        private float _lowerChestAt = float.PositiveInfinity;
        private int _chestsAbove;

        /// <summary>The one of the first floor. <see cref="SimConfig.BossIndex"/> changes when the party goes deeper.</summary>
        public DungeonBoss FirstBoss { get; }

        /// <summary>1 until the party goes down through a gate.</summary>
        public int Floor { get; private set; } = 1;

        /// <summary>Beating one is enough to open the next depth, whatever happens after.</summary>
        public int BossesBeaten { get; private set; }

        /// <summary>The boss is dead, the gate is open and the dungeon is falling apart.</summary>
        public bool IsEscaping { get; private set; }

        /// <summary>Seconds until the Gravewarden comes.</summary>
        public float EscapeTime { get; private set; }
        public Vector2 GatePosition { get; private set; }

        /// <summary>The run waits for <see cref="Leave"/> or <see cref="GoDeeper"/>.</summary>
        public bool AtGate { get; private set; }

        /// <summary>Gold from the hoards. The party only keeps it by leaving through a gate.</summary>
        public float Sack { get; private set; }

        /// <summary>The piles of the boss's hoard that are still on the floor.</summary>
        public IReadOnlyList<Vector2> Hoard => _hoard;

        public bool WardenCame { get; private set; }
        public bool WardenBeaten { get; private set; }

        /// <summary>On all floors together.</summary>
        public int WardensBeaten { get; private set; }
        public bool CanGoDeeper => Floor < Config.MaxFloors;

        /// <summary>Who waits at the end of the stairs. Never the same one twice in a row, except that a map drawn by hand is made for the first.</summary>
        public DungeonBoss NextBoss => Config.Dungeon.Bosses[NextBossIndex];
        private int NextBossIndex =>
            Config.HasDesignedMaps && Config.Map != null && DesignedMap.For(Config.Dungeon.Kind, Config.Depth + Floor) != null ? 0 : (Config.BossIndex + 1) % Config.Dungeon.Bosses.Count;

        /// <summary>When the boss of this floor arrives, on the clock of the whole run.</summary>
        public float BossArrivesAt => _floorStart + (Floor == 1 ? Config.BossSeconds : Config.LowerFloorSeconds);

        /// <summary>Chests that appeared on this floor and the ones above it.</summary>
        public int ChestsSeen => _chestsAbove + _chests.Count;

        /// <summary>An opened cage stays behind when the party goes deeper.</summary>
        /// <summary>The depth of the floor the party is on.</summary>
        public int DepthHere => Config.Depth + Floor - 1;

        /// <summary>What this part of the dungeon is called.</summary>
        public string PlaceHere => Config.Dungeon.Places[Depths.LookOf(DepthHere)];

        public bool CageIsHere => Cage != null && _cageFloor == Floor;
        private int _cageFloor;

        private float FloorHealth => MathF.Pow(Config.FloorHealth, Floor - 1);
        private float FloorDamage => MathF.Pow(Config.FloorDamage, Floor - 1);

        /// <summary>Climbs out with everything in the sack. This wins the run.</summary>
        public void Leave()
        {
            if (!AtGate) return;
            AtGate = false;
            Gold += Sack;
            GatherItems();
            Outcome = RunOutcome.Won;
        }

        /// <summary>
        /// Takes the stairs further down in the same dungeon with all upgrades. Its enemies are tougher, its boss doubles
        /// the sack, and a party that falls there loses the sack.
        /// </summary>
        public void GoDeeper()
        {
            if (!AtGate || !CanGoDeeper) return;
            GatherItems();
            int boss = NextBossIndex;
            Floor++;
            AtGate = IsEscaping = false;
            WardenCame = WardenBeaten = false;
            _floorStart = Time;
            _lowerChestAt = Time + Config.LowerChestSeconds;
            ClearFloor();

            Config.BossIndex = boss;
            Config.Dungeon.ReplaceIn(Config, Floor - 1);
            PartyPosition = PreviousPartyPosition = Vector2.Zero;
            BuildMap();
            _grid = new SpatialGrid(Config.RoomHalfSize, GridCellSize);
            _grid.Rebuild(_enemies, EnemyCount);
            PlacePillars();
            PlacePuzzle();
            _trail = NewTrail();
            for (int i = 0; i < PartySize; i++)
            {
                Hero hero = Heroes[i];
                // The walk down is a moment to catch breath, and nobody is left behind.
                hero.IsDown = false;
                hero.ReviveProgress = hero.LeapTime = 0f;
                hero.Health = MathF.Max(hero.Health, hero.Stats.MaxHealth * Config.StairsHealth);
                hero.Position = hero.PreviousPosition = SlotPosition(i);
            }

            BeginFloorCharms();
            for (int i = 0; i < _companions.Length; i++)
                _companions[i].Position = _companions[i].PreviousPosition = CompanionPost(_companions[i].HeroIndex, i);
        }

        private void ClearFloor()
        {
            _events.Clear();
            EnemyCount = GemCount = 0;
            _projectileCount = _zoneCount = _enemyShotCount = _hazardCount = _pickupCount = 0;
            _pillars.Clear();
            _hoard.Clear();
            _chestsAbove += _chests.Count;
            _chests.Clear();
            _shrines.Clear();
            _chills.Clear();
            _corpseBursts.Clear();
            _landedStars.Clear();
            EndSurprises();
            CrackedWall = null;
            _vaultTime = 0f;
            // A captive nobody freed is dragged along and shows up again below.
            if (Cage != null && !Cage.IsOpen) Cage = null;
            foreach (TeamTechnique team in _techniques) team.BeatsLeft = 0;
            _bossArrived = false;
            ResetBoss();
            _spawnDebt = 0f;
            _nextSpawn = default;
            WebTime = 0f;
        }

        private void OnBossDied(in Enemy boss)
        {
            BossesBeaten++;
            Gold += Config.BossGold * Config.GoldScale;
            TeachHeroes(Config.BossHeroExperience);
            FindRuneStones(Rune.OfBoss(Config.Dungeon), Config.RuneStones, boss.Position);
            // The first is always worth a look.
            for (int i = 0; i < Config.BossItems; i++) DropItem(boss.Position, i == 0 ? Rarity.Rare : Rarity.Magic);
            MaybeDropSetPiece(boss.Position);
            foreach (Hero hero in Heroes) Heal(hero, hero.Stats.MaxHealth * Config.BossDefeatHeal);

            // Its last attack dies with it.
            BossAction = BossAction.Chase;
            _enemyShotCount = _hazardCount = 0;
            DestroyBossWork();

            if (Floor > 1) Sack *= 2f;
            IsEscaping = true;
            EscapeTime = Config.EscapeSeconds;
            _nextDanger = Config.EscapeDangerSeconds;
            PlaceGate();
            SpillHoard();
            Emit(SimEventType.EscapeStarted, boss.Position, GatePosition - boss.Position, boss.Radius, boss.Id);
        }

        /// <summary>As far from the party as the room allows.</summary>
        private void PlaceGate()
        {
            float best = -1f;
            for (int attempt = 0; attempt < 40; attempt++)
            {
                Vector2 point = RandomPoint(GateMargin);
                float distance = WalkTo(point);
                if (distance <= best) continue;
                best = distance;
                GatePosition = point;
            }
        }

        private void SpillHoard()
        {
            _hoard.Clear();
            for (int attempt = 0; attempt < Config.HoardPiles * 30 && _hoard.Count < Config.HoardPiles; attempt++)
            {
                Vector2 point = RandomPoint(HoardMargin);
                bool free = Vector2.Distance(point, GatePosition) > Config.HoardSpacing &&
                            Vector2.Distance(point, PartyPosition) > Config.HoardSpacing;
                foreach (Vector2 other in _hoard) free &= Vector2.Distance(point, other) > Config.HoardSpacing;
                if (free) _hoard.Add(point);
            }
        }

        /// <summary>Anywhere in the room, but never inside a pillar. On a map, not too far to get there in time.</summary>
        private Vector2 RandomPoint(float margin)
        {
            if (Map != null) return RandomPlace(_endingRandom, margin, Config.EscapeDistance);
            Vector2 limit = Config.RoomHalfSize - new Vector2(margin);
            return ClampToRoom(new Vector2(_endingRandom.Range(-limit.X, limit.X), _endingRandom.Range(-limit.Y, limit.Y)), margin);
        }

        private void UpdateEnding()
        {
            if (Map == null && Time >= _lowerChestAt && Config.Chests.Length > 0)
            {
                _lowerChestAt = float.PositiveInfinity;
                AddChest(Config.Chests[Config.Chests.Length - 1]);
            }

            if (!IsEscaping) return;
            for (int i = _hoard.Count - 1; i >= 0; i--)
            {
                Vector2 pile = _hoard[i];
                if (Vector2.Distance(pile, PartyPosition) > Config.HoardReach) continue;
                _hoard.RemoveAt(i);
                Sack += Config.HoardGold * Config.GoldScale;
                Emit(SimEventType.HoardTaken, pile, Vector2.Zero, 1.2f, 0);
            }

            EscapeTime = MathF.Max(0f, EscapeTime - StepSeconds);
            if (EscapeTime <= 0f && !WardenCame) SendWarden();

            _nextDanger -= StepSeconds;
            if (_nextDanger <= 0f)
            {
                _nextDanger += Config.EscapeDangerSeconds;
                Endanger();
            }

            // Upgrade cards come first. The gate is still there afterwards.
            AtGate = !IsChoosing && Vector2.Distance(PartyPosition, GatePosition) <= Config.GateReach;
        }

        private void SendWarden()
        {
            WardenCame = true;
            // It always gets a place, even in a full room.
            if (EnemyCount == _enemies.Length) EnemyCount--;
            Vector2 entrance = FindSpawnPoint();
            AddEnemy(EnemyType.Gravewarden, entrance);
            Emit(SimEventType.WardenArrived, entrance, Vector2.Zero, Config.Gravewarden.Radius, 0);
        }

        private void OnWardenDied(in Enemy warden)
        {
            WardenBeaten = true;
            WardensBeaten++;
            Sack += Config.WardenGold * Config.GoldScale;
            FindRuneStones(Rune.OfGravewarden, 1, warden.Position);
            DropItem(warden.Position, Rarity.Rare);
            MaybeDropSetPiece(warden.Position);
            Emit(SimEventType.WardenBeaten, warden.Position, Vector2.Zero, warden.Radius, warden.Id);
        }

        /// <summary>Every dungeon falls apart in its own way.</summary>
        private void Endanger()
        {
            float growth = 1f + Config.EnemyDamageGrowthPerWave * (Wave - 1);
            switch (Config.EscapeDanger)
            {
                case EscapeDanger.FallingStones:
                    for (int i = 0; i < 2; i++)
                        AddEruption(NearParty(2f + 4f * i), Config.EruptionRadius, Config.EruptionDamage * growth, Config.EruptionWarningSeconds, HurtBy.Escape, DamageKind.Physical);
                    break;

                case EscapeDanger.Hatching:
                    for (int i = 0; i < 2; i++) SpawnPack(new SpawnRule(EnemyType.Spiderling, 1, 1f, 4));
                    break;

                case EscapeDanger.Cracks:
                    float angle = _endingRandom.Angle();
                    var along = new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * Config.EruptionRadius * 1.6f;
                    Vector2 middle = NearParty(3f);
                    // One end goes first, so the crack runs across the floor.
                    for (int i = 0; i < CrackLength; i++)
                    {
                        Vector2 point = middle + along * (i - (CrackLength - 1) * 0.5f);
                        if (ClampToWalls(point, 0f) == point)
                            AddEruption(point, Config.EruptionRadius, Config.EruptionDamage * growth, Config.EruptionWarningSeconds + 0.12f * i, HurtBy.Escape, Config.Dungeon.Element);
                    }

                    break;

                case EscapeDanger.Flood:
                    for (int i = 0; i < 2; i++) AddPool(NearParty(3f + 4f * i), Config.BossPoolDamage, HurtBy.Escape, Config.Dungeon.Element);
                    break;

                default:
                    // From the wall that is further away, so there is time to see it coming.
                    float side = PartyPosition.Y > 0f ? -1f : 1f;
                    if (Map != null) side = Map.Reach(PartyPosition, 1f, VolleyReach) > Map.Reach(PartyPosition, -1f, VolleyReach) ? 1f : -1f;
                    float start = PartyPosition.X + _endingRandom.Range(-0.5f, 0.5f) * VolleyGap;
                    for (int i = 0; i < VolleyShots; i++)
                    {
                        float x = start + (i - VolleyShots / 2) * VolleyGap;
                        var from = new Vector2(x, side * (Config.RoomHalfSize.Y - 0.3f));
                        if (Map != null) from.Y = PartyPosition.Y + side * Map.Reach(new Vector2(x, PartyPosition.Y), side, VolleyReach);
                        if (ClampToWalls(from, 0f) == from) FireAt(from, new Vector2(0f, -side), Config.BossShotDamage * Config.MarkedDamageScale, HurtBy.Escape, Config.Dungeon.Element);
                    }

                    break;
            }
        }

        private Vector2 NearParty(float spread)
        {
            float angle = _endingRandom.Angle();
            Vector2 offset = new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * _endingRandom.Range(0f, spread);
            return ClampToRoom(PartyPosition + offset, 0f);
        }
    }
}

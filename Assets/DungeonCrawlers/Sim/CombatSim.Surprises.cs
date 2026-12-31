using System;
using System.Collections.Generic;
using System.Numerics;

namespace DungeonCrawlers.Sim
{
    // The surprises of a run: a treasure goblin, restless souls, a cracked wall, darkness and a dungeon that wakes up.
    // They only happen on the first floor, and all but the vault are over when the boss arrives.
    public sealed partial class CombatSim
    {
        /// <summary>How far the vault reaches into the room, so that the way in has no edge to get stuck on.</summary>
        private const float VaultOverlap = 4f;

        /// <summary>Barbarians swing at a wall as often as at a chest.</summary>
        private const float BlowSeconds = 1f;

        /// <summary>Separate, so the surprises do not change the treasure, shrines or endings.</summary>
        private readonly SimRandom _surpriseRandom;
        private int _nextSurprise;

        private void UpdateSurprises()
        {
            if (Floor > 1) return;
            if (_nextSurprise < Math.Min(Config.Surprises?.Length ?? 0, Config.SurprisesAt.Length) && !_bossArrived &&
                Time >= Config.SurprisesAt[_nextSurprise])
                Begin(Config.Surprises[_nextSurprise++]);

            UpdateGoblin();
            UpdateSouls();
            UpdateCrackedWall();
            UpdateDark();
            UpdateWaking();
            if (_bossArrived) EndSurprises();
        }

        private void Begin(SurpriseKind kind)
        {
            switch (kind)
            {
                case SurpriseKind.TreasureGoblin:
                    // Announced once there is a chest to steal.
                    _goblinWaits = true;
                    return;
                case SurpriseKind.RestlessSouls:
                    SoulTime = Config.SoulSeconds;
                    break;
                case SurpriseKind.CrackedWall:
                    PlaceCrackedWall();
                    break;
                case SurpriseKind.LightsOut:
                    if (IsAlwaysDark) return;
                    DarkTime = Config.DarkSeconds;
                    LightRadius = Config.TorchLight;
                    TorchBearer = FirstInLine();
                    for (int i = 0; i < Config.Braziers; i++) _braziers.Add(FindBrazierPoint());
                    break;
                case SurpriseKind.WakingDungeon:
                    _canWake = true;
                    break;
            }

            Emit(SimEventType.SurpriseStarted, PartyPosition, Vector2.Zero, 1f, (int)kind);
        }

        /// <summary>A vault stays open. Everything else makes way for the boss.</summary>
        private void EndSurprises()
        {
            _goblinWaits = _canWake = false;
            if (GoblinIsHere) LoseGoblin();
            SoulTime = Unrest = 0f;
            _souls.Clear();
            if (IsAlwaysDark) return;
            DarkTime = 0f;
            _braziers.Clear();
        }

        private void OnSurprisingDeath(in Enemy dead)
        {
            if (dead.Type == EnemyType.Goblin) CatchGoblin(dead.Position);
            if (dead.Type == EnemyType.Mimic) SplitMimic(dead);
            if (dead.CarriesTreasure) Scatter(Config.WokenCoins, Config.WokenBoosts, dead.Position);
            LeaveSoul(dead);
            Stir();
        }

        // The goblin

        private bool _goblinWaits;
        private int _goblinId;
        private Vector2 _goblinGoal;
        private float _goblinThinks;
        private Chest _prey;

        public int GoblinsCaught { get; private set; }
        public bool GoblinIsHere { get; private set; }

        /// <summary>The goblin has the chest and is running from the party.</summary>
        public bool GoblinFlees { get; private set; }

        /// <summary>The chest on the goblin's back, or null.</summary>
        public Chest Loot { get; private set; }

        /// <summary>Seconds until a fleeing goblin is gone for good.</summary>
        public float GoblinTime { get; private set; }

        private void UpdateGoblin()
        {
            if (_goblinWaits) SendGoblin();
            if (!GoblinFlees) return;
            GoblinTime -= StepSeconds;
            if (GoblinTime <= 0f) LoseGoblin();
        }

        private void SendGoblin()
        {
            foreach (Chest chest in _chests)
                if (!chest.IsOpen) _prey = chest;
            if (_prey == null || EnemyCount == _enemies.Length) return;

            _goblinWaits = false;
            Vector2 entrance = FindSpawnPoint();
            AddEnemy(EnemyType.Goblin, entrance);
            ref Enemy goblin = ref _enemies[EnemyCount - 1];
            _goblinId = goblin.Id;
            goblin.Speed = Config.Goblin.Speed;
            GoblinIsHere = true;
            Emit(SimEventType.SurpriseStarted, entrance, Vector2.Zero, 1f, (int)SurpriseKind.TreasureGoblin);
        }

        private void MoveGoblin(ref Enemy goblin)
        {
            if (goblin.HoldTime > 0f) return;
            if (!GoblinFlees)
            {
                _goblinGoal = _prey.Position;
                if (_prey.IsOpen || Vector2.Distance(goblin.Position, _prey.Position) < 0.7f) GrabChest(goblin.Position);
            }
            else if ((_goblinThinks -= StepSeconds) <= 0f || Vector2.Distance(goblin.Position, _goblinGoal) < 0.7f)
            {
                _goblinThinks = Config.GoblinThinkSeconds;
                _goblinGoal = FindWayOut(goblin.Position);
            }

            Vector2 way = DirectionTo(goblin.Position, _goblinGoal);
            if (Map != null && !Map.Fits(goblin.Position, _goblinGoal, goblin.Radius))
            {
                _toGoblinGoal.Lead(_goblinGoal);
                way = _toGoblinGoal.Toward(goblin.Position, goblin.Radius);
            }

            way = AroundPillars(goblin.Position, way, goblin.Radius);
            float speed = goblin.Speed * PaceOf(goblin);
            goblin.Position = ClampToRoom(goblin.Position + way * speed * StepSeconds, goblin.Radius);
        }

        /// <summary>A party that opened the chest just in time leaves the goblin with only its own coins.</summary>
        private void GrabChest(Vector2 position)
        {
            GoblinFlees = true;
            GoblinTime = Config.GoblinSeconds;
            _goblinThinks = 0f;
            if (!_prey.IsOpen)
            {
                Loot = _prey;
                Loot.IsOpen = Loot.IsStolen = true;
            }

            Emit(SimEventType.GoblinGrabbed, position, Vector2.Zero, 1f, Loot == null ? 0 : 1);
        }

        /// <summary>Away from the party, and not straight through it.</summary>
        private Vector2 FindWayOut(Vector2 from)
        {
            Vector2 best = from, away = DirectionTo(PartyPosition, from);
            float bestScore = float.NegativeInfinity;
            Vector2 limit = Config.RoomHalfSize - new Vector2(1.5f);
            for (int i = 0; i < 10; i++)
            {
                Vector2 point = Map != null
                    ? RandomPlace(_surpriseRandom, 1f, Config.LostDistance)
                    : ClampToRoom(new Vector2(_surpriseRandom.Range(-limit.X, limit.X), _surpriseRandom.Range(-limit.Y, limit.Y)), 1f);
                float score = Vector2.Distance(point, PartyPosition) + 6f * Vector2.Dot(DirectionTo(from, point), away);
                if (score <= bestScore) continue;
                bestScore = score;
                best = point;
            }

            return best;
        }

        private void CatchGoblin(Vector2 position)
        {
            int coins = Config.GoblinCoins, boosts = 0;
            if (Loot != null)
            {
                ChestsOpened++;
                coins += Loot.Stats.Coins;
                boosts = Loot.Stats.Boosts;
            }

            Scatter(coins, boosts, position);
            DropItem(position, Loot != null && Loot.Stats.IsGolden ? Rarity.Rare : Rarity.Magic);
            Emit(SimEventType.GoblinCaught, position, Vector2.Zero, 2f, Loot == null ? 0 : 1);
            GoblinsCaught++;
            ForgetGoblin();
        }

        private void LoseGoblin()
        {
            for (int i = 0; i < EnemyCount; i++)
            {
                if (_enemies[i].Id != _goblinId) continue;
                Emit(SimEventType.GoblinEscaped, _enemies[i].Position, Vector2.Zero, 1f, Loot == null ? 0 : 1);
                _enemies[i] = _enemies[--EnemyCount];
                _grid.Rebuild(_enemies, EnemyCount);
                break;
            }

            ForgetGoblin();
        }

        private void ForgetGoblin()
        {
            GoblinIsHere = GoblinFlees = false;
            Loot = _prey = null;
        }

        // Souls

        private readonly List<Soul> _souls = new List<Soul>();

        public IReadOnlyList<Soul> Souls => _souls;

        /// <summary>Seconds in which the dead still leave souls.</summary>
        public float SoulTime { get; private set; }
        public int SoulsFreed { get; private set; }

        /// <summary>A Paladin or Cleric who still stands reaches souls from further away.</summary>
        public float SoulReach => Array.Exists(Heroes, h => !h.IsDown && h.Stats.Prayer > 0f) ? Config.HolySoulReach : Config.SoulReach;

        private void LeaveSoul(in Enemy dead)
        {
            if (SoulTime <= 0f || dead.IsRisen || dead.Type == EnemyType.Goblin || _souls.Count >= Config.MaxSouls ||
                _surpriseRandom.Next() >= Config.SoulChance) return;
            _souls.Add(new Soul { Position = ClampToRoom(dead.Position, 0.5f), Life = Config.SoulRiseSeconds });
        }

        private void UpdateSouls()
        {
            SoulTime = MathF.Max(0f, SoulTime - StepSeconds);
            float reach = SoulReach;
            for (int i = _souls.Count - 1; i >= 0; i--)
            {
                Soul soul = _souls[i];
                soul.Life -= StepSeconds;
                bool free = Vector2.Distance(soul.Position, PartyPosition) <= reach;
                if (!free && soul.Life > 0f)
                {
                    _souls[i] = soul;
                    continue;
                }

                _souls.RemoveAt(i);
                if (free) FreeSoul(soul.Position);
                else RaiseSoul(soul.Position);
            }
        }

        private void FreeSoul(Vector2 position)
        {
            SoulsFreed++;
            Emit(SimEventType.SoulFreed, position, Vector2.Zero, 1f, SoulsFreed);
            // The boost lies where the last soul was, which is always close.
            if (SoulsFreed % Config.SoulsPerBoost == 0) Scatter(0, 1, position);
        }

        private void RaiseSoul(Vector2 position)
        {
            if (EnemyCount == _enemies.Length) return;
            AddEnemy(EnemyType.Wraith, position);
            _enemies[EnemyCount - 1].IsRisen = true;
            Emit(SimEventType.SoulRose, position, Vector2.Zero, 1f, 0);
        }

        // The cracked wall and the vault behind it

        private float _vaultTime;
        private float _nextRubble;

        /// <summary>Null in a run without one, and before it appears.</summary>
        public CrackedWall CrackedWall { get; private set; }

        public bool VaultOpened { get; private set; }
        public bool VaultIsOpen => CrackedWall != null && CrackedWall.IsOpen;

        /// <summary>The ceiling of the vault comes down on a party that stays too long.</summary>
        public bool VaultIsFalling => _vaultTime > Config.VaultCalmSeconds;

        /// <summary>The corners of the vault's floor. It starts at the inside of the wall.</summary>
        public Vector2 VaultMin => new Vector2(CrackedWall.Side > 0f ? CrackedWall.Position.X : CrackedWall.Position.X - Config.VaultDepth, CrackedWall.Position.Y - Config.VaultHalfWidth);
        public Vector2 VaultMax => VaultMin + new Vector2(Config.VaultDepth, Config.VaultHalfWidth * 2f);

        private void PlaceCrackedWall()
        {
            if (Map != null)
            {
                // The vault hides in the rock behind the furthest wall that has enough of it.
                if (Map.FindVault(PartyPosition, (int)(Config.VaultHalfWidth * 2f), (int)Config.VaultDepth, out Vector2 crack, out float way))
                    CrackedWall = new CrackedWall(crack, way, Config.CrackedWallSeconds);
                return;
            }

            // On the side that is further away, so finding it is a trip.
            float side = PartyPosition.X > 0f ? -1f : 1f;
            float limit = MathF.Max(0f, Config.RoomHalfSize.Y - Config.VaultHalfWidth - 2f);
            CrackedWall = new CrackedWall(new Vector2(side * Config.RoomHalfSize.X, _surpriseRandom.Range(-limit, limit)), side, Config.CrackedWallSeconds);
        }

        private void UpdateCrackedWall()
        {
            if (CrackedWall == null) return;
            if (!CrackedWall.IsOpen)
            {
                if (WorkOnWall()) OpenVault();
                return;
            }

            if (!IsInVault(PartyPosition))
            {
                // Outside, the ceiling settles again.
                _vaultTime = MathF.Max(0f, _vaultTime - StepSeconds);
                return;
            }

            bool wasFalling = VaultIsFalling;
            _vaultTime += StepSeconds;
            if (!VaultIsFalling) return;
            if (!wasFalling) Emit(SimEventType.VaultFalling, PartyPosition, Vector2.Zero, 1f, 0);
            if ((_nextRubble -= StepSeconds) > 0f) return;
            _nextRubble = Config.VaultRubbleSeconds;
            // Ever harder, because enemies can only come from one side here and the party could hold out for the whole run.
            float damage = Config.EruptionDamage * (1f + Config.EnemyDamageGrowthPerWave * (Wave - 1)) *
                (1f + Config.VaultRubbleGrowth * (_vaultTime - Config.VaultCalmSeconds));
            foreach (Hero hero in Heroes)
                if (!hero.IsDown) AddEruption(hero.Position, Config.EruptionRadius, damage / PartySize, Config.EruptionWarningSeconds, HurtBy.Dungeon, DamageKind.Physical);
        }

        /// <summary>Whether anyone who stands can break through the wall. The others can't even scratch it.</summary>
        public bool CanBreakWall
        {
            get
            {
                foreach (Hero hero in Heroes)
                    if (!hero.IsDown && hero.BreaksWalls) return true;
                return false;
            }
        }

        /// <summary>The party stands at the wall, but nobody there can break it.</summary>
        public bool WallIsTooSolid => CrackedWall != null && !CrackedWall.IsOpen && IsAtWall(1f) && !CanBreakWall;

        private bool IsAtWall(float scale) => Vector2.Distance(CrackedWall.Position, PartyPosition) <= Config.ChestRadius * scale;

        /// <returns>True when this step broke through.</returns>
        private bool WorkOnWall()
        {
            CrackedWall wall = CrackedWall;
            // Not again for a party that only shuffles its feet.
            if (!IsAtWall(2f)) wall.HasRefused = false;
            if (!IsAtWall(1f)) return false;
            if (!CanBreakWall)
            {
                if (!wall.HasRefused) Emit(SimEventType.WallTooSolid, wall.Position, Vector2.Zero, 0f, 0);
                wall.HasRefused = true;
                return false;
            }

            bool blow = (wall.NextBlow -= StepSeconds) <= 0f;
            if (blow) wall.NextBlow += BlowSeconds;
            int striker = 0;
            for (int i = 0; i < PartySize; i++)
            {
                Hero hero = Heroes[i];
                if (hero.IsDown || !hero.BreaksWalls) continue;
                if (wall.Helpers.Add(i)) Emit(SimEventType.WallHelped, wall.Position, Vector2.Zero, 0f, i);
                wall.Work += StepSeconds;
                ChestHelp help = CanHelp(i) ? hero.Stats.ChestHelp : ChestHelp.None;
                if (help == ChestHelp.Pry) wall.Work += hero.Stats.ChestPower * StepSeconds;
                else if (help == ChestHelp.Smash && blow) wall.Work += hero.Stats.ChestPower * Config.WallSmash * BlowSeconds;
                striker = i;
            }

            // Once for all of them is loud enough.
            if (blow) Emit(SimEventType.WallSmashed, wall.Position, Vector2.Zero, 0f, striker);
            return wall.Progress >= 1f;
        }

        private void OpenVault()
        {
            CrackedWall.IsOpen = VaultOpened = true;
            Map?.Dig(VaultMin, (int)Config.VaultDepth, (int)(Config.VaultHalfWidth * 2f));
            Emit(SimEventType.WallBroken, CrackedWall.Position, Vector2.Zero, 2.5f, 0);
            // Not against the far wall, where the party could not walk around it.
            Vector2 middle = CrackedWall.Position + new Vector2(CrackedWall.Side * Config.VaultDepth * 0.6f, 0f);
            _chests.Add(new Chest(Config.VaultChest, middle));
            Emit(SimEventType.ChestAppeared, middle, Vector2.Zero, 1f, _chests.Count - 1);
        }

        public bool PartyIsInVault => IsInVault(PartyPosition);

        private bool IsInVault(Vector2 point)
        {
            if (!VaultIsOpen || Map == null) return VaultIsOpen && !IsInRoom(point);
            return Vector2.Clamp(point, VaultMin, VaultMax) == point;
        }

        private bool IsInRoom(Vector2 point) =>
            MathF.Abs(point.X) <= Config.RoomHalfSize.X && MathF.Abs(point.Y) <= Config.RoomHalfSize.Y;

        /// <summary>The nearest place inside an open vault or its entrance.</summary>
        private Vector2 ClampToVault(Vector2 point, float margin)
        {
            Vector2 min = VaultMin, max = VaultMax;
            if (CrackedWall.Side > 0f) min.X -= VaultOverlap;
            else max.X += VaultOverlap;
            return Vector2.Clamp(point, min + new Vector2(margin), max - new Vector2(margin));
        }

        // Darkness

        private readonly List<Vector2> _braziers = new List<Vector2>();

        /// <summary>Seconds of darkness left.</summary>
        public float DarkTime { get; private set; }
        public bool IsDark => DarkTime > 0f;

        /// <summary>How far the torch reaches. It burns down until the party finds a brazier.</summary>
        public float LightRadius { get; private set; }

        /// <summary>Index of the hero with the torch. If they fall, whoever is closest picks it up.</summary>
        public int TorchBearer { get; private set; }

        /// <summary>Each of them lights the torch again, once.</summary>
        public IReadOnlyList<Vector2> Braziers => _braziers;

        private void UpdateDark()
        {
            if (!IsDark) return;
            if (!IsAlwaysDark) DarkTime = MathF.Max(0f, DarkTime - StepSeconds);
            if (!IsDark)
            {
                _braziers.Clear();
                return;
            }

            if (Heroes[TorchBearer].IsDown) PassTorch();
            float burnt = (Config.TorchLight - Config.TorchGlow) / (IsAlwaysDark ? Config.LongTorchSeconds : Config.TorchSeconds) * StepSeconds;
            LightRadius = MathF.Max(Config.TorchGlow, LightRadius - burnt);
            for (int i = _braziers.Count - 1; i >= 0; i--)
            {
                if (Vector2.Distance(_braziers[i], PartyPosition) > Config.BrazierReach) continue;
                LightRadius = Config.TorchLight;
                Emit(SimEventType.TorchLit, _braziers[i], Vector2.Zero, Config.TorchLight, TorchBearer);
                _braziers.RemoveAt(i);
            }
        }

        private void PassTorch()
        {
            float best = float.MaxValue;
            Vector2 from = Heroes[TorchBearer].Position;
            for (int i = 0; i < PartySize; i++)
            {
                float distance = Vector2.Distance(Heroes[i].Position, from);
                if (Heroes[i].IsDown || distance >= best) continue;
                best = distance;
                TorchBearer = i;
            }

            Emit(SimEventType.TorchPassed, Heroes[TorchBearer].Position, Vector2.Zero, 1f, TorchBearer);
        }

        private int FirstInLine() => Math.Max(0, Array.FindIndex(Heroes, h => !h.IsDown));

        private Vector2 FindBrazierPoint()
        {
            const float margin = 2.5f, apart = 8f;
            if (Map != null)
            {
                Vector2 place = Vector2.Zero;
                for (int attempt = 0; attempt < 20; attempt++)
                {
                    place = RandomPlace(_surpriseRandom, 1f, Config.LostDistance);
                    if (WalkTo(place) >= apart && _braziers.TrueForAll(b => Vector2.Distance(b, place) >= apart)) break;
                }

                return place;
            }

            Vector2 limit = Config.RoomHalfSize - new Vector2(margin);
            Vector2 point = Vector2.Zero;
            for (int attempt = 0; attempt < 20; attempt++)
            {
                point = new Vector2(_surpriseRandom.Range(-limit.X, limit.X), _surpriseRandom.Range(-limit.Y, limit.Y));
                if (ClampToRoom(point, 1f) == point && Vector2.Distance(point, PartyPosition) >= apart &&
                    _braziers.TrueForAll(b => Vector2.Distance(b, point) >= apart)) break;
            }

            return ClampToRoom(point, 1f);
        }

        /// <summary>Enemies outside the light are stronger, and carry more.</summary>
        private bool IsInTheDark(Vector2 position) =>
            IsDark && Vector2.Distance(position, Heroes[TorchBearer].Position) > LightRadius;

        private float DamageOf(in Enemy enemy) => enemy.Damage * (IsInTheDark(enemy.Position) ? Config.DarkDamage : 1f) *
                                                  (enemy.WeakenTime > 0f ? Config.WeakenedDamage : 1f) * (Map?.Design?.Danger ?? 1f);

        // The waking dungeon

        private bool _canWake;

        /// <summary>From 0 to 1, when the dungeon sends champions. It sinks while nothing dies.</summary>
        public float Unrest { get; private set; }
        public bool IsWaking => _canWake;

        /// <summary>How often the dungeon has woken up in this run.</summary>
        public int TimesWoken { get; private set; }

        private void UpdateWaking()
        {
            if (!_canWake) return;
            Unrest = MathF.Max(0f, Unrest - Config.UnrestFadePerSecond * StepSeconds);
            if (Unrest < 1f) return;

            Unrest = 0f;
            TimesWoken++;
            EnemyType type = ToughestSpawn();
            int count = Math.Min(TimesWoken, Config.MaxWoken);
            for (int i = 0; i < count && EnemyCount < _enemies.Length; i++)
            {
                AddEnemy(type, FindSpawnPoint(), (ChampionTrait)(1 + (int)(_surpriseRandom.Next() * 3f)));
                _enemies[EnemyCount - 1].CarriesTreasure = true;
            }

            Emit(SimEventType.DungeonWoke, PartyPosition, Vector2.Zero, 3f, count);
        }

        private void Stir()
        {
            if (_canWake) Unrest += 1f / (Config.KillsToWake + Config.MoreKillsToWake * TimesWoken);
        }

        private EnemyType ToughestSpawn()
        {
            EnemyType best = Config.Spawns[0].Type;
            foreach (SpawnRule rule in Config.Spawns)
                if (Wave >= rule.FromWave && Config.StatsFor(rule.Type).Health > Config.StatsFor(best).Health) best = rule.Type;
            return best;
        }
    }
}

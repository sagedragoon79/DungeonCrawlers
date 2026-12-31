using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace DungeonCrawlers.Sim
{
    /// <summary>
    /// The rules of one run. Knows nothing about Unity: the game feeds it a movement direction and calls
    /// <see cref="Step"/> at a fixed rate, then draws whatever state it finds here. This file holds the
    /// party; the other parts hold hero attacks, enemies and experience.
    /// </summary>
    public sealed partial class CombatSim
    {
        public const float StepSeconds = 1f / 60f;
        public const int PartySize = 4;

        private const float GridCellSize = 1.5f;

        public readonly SimConfig Config;
        public readonly Hero[] Heroes;

        /// <summary>Bonuses for who is in the party. They last the whole run.</summary>
        public readonly PartyTraits Traits;

        private readonly SimRandom _random;

        /// <summary>Separate, so changing the treasure does not change which enemies come.</summary>
        private readonly SimRandom _treasureRandom;
        private SpatialGrid _grid;
        private PathTrail _trail;
        private readonly List<SimEvent> _events = new List<SimEvent>(64);

        // Two lists because damaging an area can happen while walking through the results of another query.
        private readonly List<int> _nearby = new List<int>(64);
        private readonly List<int> _inArea = new List<int>(64);

        private int _nextId = 1;

        /// <summary>A run with fresh heroes, without anything earned in earlier runs.</summary>
        public CombatSim(SimConfig config, int seed, IReadOnlyList<HeroClass> party = null)
            : this(config, seed, FreshHeroes(config, party))
        {
        }

        public CombatSim(SimConfig config, int seed, IReadOnlyList<HeroSetup> party)
        {
            if (party.Count != PartySize) throw new ArgumentException("A party has exactly four heroes.", nameof(party));

            Config = config;
            _random = new SimRandom(seed);
            _treasureRandom = new SimRandom(~seed);
            _techniqueRandom = new SimRandom(seed ^ 0x5EA3);
            _endingRandom = new SimRandom(seed ^ 0x3D07);
            FirstBoss = config.BossHere;
            _shrineRandom = new SimRandom(seed ^ 0x3C19);
            _runeRandom = new SimRandom(seed ^ 0x7A55);
            _lootRandom = new SimRandom(seed ^ 0x2C6F);
            _gearRandom = new SimRandom(seed ^ 0x6A21);
            _ruleRandom = new SimRandom(seed ^ 0x6D21);
            Patron = config.Rules.Find(r => r.Kind == RunRuleKind.Patron);
            _surpriseRandom = new SimRandom(seed ^ 0x60B1);
            _mapRandom = new SimRandom(seed ^ 0x4D9B);
            _secretRandom = new SimRandom(seed ^ 0x1E8D);
            _puzzleRandom = new SimRandom(seed ^ 0x52F7);
            RiddlesHeard = new List<string>(config.RiddlesHeard);
            BuildMap();
            _grid = new SpatialGrid(config.RoomHalfSize, GridCellSize);
            _enemies = new Enemy[config.MaxEnemies];
            _gems = new Gem[config.MaxGems];

            _trail = NewTrail();
            Heroes = new Hero[PartySize];
            for (int i = 0; i < PartySize; i++) Heroes[i] = new Hero(party[i]);
            Traits = new PartyTraits(party.Select(h => (h.Class, h.Race)));
            foreach (Hero hero in Heroes)
            foreach (PartyTrait trait in Traits.Active) trait.ApplyTo(hero.Class, hero.Stats);
            BeginRules();
            BeginGreatWorks();
            for (int i = 0; i < PartySize; i++)
                Heroes[i].Position = Heroes[i].PreviousPosition = SlotPosition(i);
            BeginFloorCharms();
            PutOnSets();
            CallCompanions();
            PlacePillars();
            PlacePuzzle();
        }

        private PathTrail NewTrail() => new PathTrail(PartyPosition, -Vector2.UnitX, Config.SnakeSpacing * PartySize);

        private static HeroSetup[] FreshHeroes(SimConfig config, IReadOnlyList<HeroClass> classes)
        {
            classes ??= new[] { HeroClass.Paladin, HeroClass.Ranger, HeroClass.Wizard, HeroClass.Cleric };
            return classes.Select(c => new HeroSetup(c, config.StatsFor(c))).ToArray();
        }

        public Vector2 PartyPosition { get; private set; }
        public Vector2 PreviousPartyPosition { get; private set; }

        /// <summary>Direction the front of the formation points, in radians.</summary>
        public float Facing { get; private set; }

        public float Time { get; private set; }
        public int Kills { get; private set; }
        public RunOutcome Outcome { get; private set; }
        public bool IsOver => Outcome != RunOutcome.Playing;

        /// <summary>What happened during the latest step.</summary>
        public IReadOnlyList<SimEvent> Events => _events;

        /// <summary>
        /// Advances the run by <see cref="StepSeconds"/>. Does nothing once the run is over or while a
        /// level-up choice, a shrine, a riddle or a decision at the gate is waiting.
        /// </summary>
        /// <param name="move">Stick direction. Length is clamped to 1.</param>
        public void Step(Vector2 move)
        {
            _events.Clear();
            RememberPositions();
            if (IsOver || IsChoosing || AtGate) return;

            Time += StepSeconds;
            _grid.Rebuild(_enemies, EnemyCount);

            CountPartyGear();
            MoveParty(move);
            MoveHeroes();
            UpdateMap();
            UpdateRevives();
            UpdateChests();
            UpdateCage();
            UpdateShrines();
            UpdateRules();
            BurnAroundPhoenix();
            UpdateSurprises();
            CastSignatures();
            HeroAttacks();
            AutoAbilities();
            DropStars();
            UpdateSets();
            UpdateCharms();
            UpdatePowers();
            UpdateCompanions();
            UpdateTechniques();
            MoveProjectiles();
            UpdateZones();
            UpdateAilments();
            BurstCurses();
            RemoveDeadEnemies();
            if (IsOver) return;

            UpdateEnemies();
            MoveEnemyShots();
            UpdateHazards();
            if (IsOver) return;

            SpawnEnemies();
            CollectPickups();
            CollectItems();
            CollectGems();
            UpdateEnding();
            WeighHaul();
            WatchBossFight();
        }

        private void RememberPositions()
        {
            PreviousPartyPosition = PartyPosition;
            foreach (Hero hero in Heroes) hero.PreviousPosition = hero.Position;
            for (int i = 0; i < _companions.Length; i++) _companions[i].PreviousPosition = _companions[i].Position;
            for (int i = 0; i < EnemyCount; i++) _enemies[i].PreviousPosition = _enemies[i].Position;
            for (int i = 0; i < ProjectileCount; i++) _projectiles[i].PreviousPosition = _projectiles[i].Position;
            for (int i = 0; i < EnemyShotCount; i++) _enemyShots[i].PreviousPosition = _enemyShots[i].Position;
            for (int i = 0; i < _pickupCount; i++) _pickups[i].PreviousPosition = _pickups[i].Position;
            for (int i = 0; i < GemCount; i++) _gems[i].PreviousPosition = _gems[i].Position;
        }

        /// <summary>The way the party went last, 1 long.</summary>
        private Vector2 _walk = Vector2.UnitX;

        private void MoveParty(Vector2 move)
        {
            if (move.LengthSquared() > 1f) move = Vector2.Normalize(move);
            _isWalking = move.LengthSquared() > 0.04f;
            UpdateScoot(move);
            float speed = Config.PartySpeed * ScootSpeed * _blessedSpeed * FearSpeed * (1f + _wornSpeed) * (Formation == Formation.Snake ? Config.SnakeSpeedBonus : 1f);
            if (Traits.Has(PartyTrait.Wild)) speed *= Config.WildSpeed;
            if (WebTime > 0f) speed *= Config.WebbedSpeed + (1f - Config.WebbedSpeed) * MathF.Min(1f, _wornFooting);
            if (HasBoost(PickupType.Haste)) speed *= Config.HasteWalk;
            // Walking straight at a pillar would otherwise stop the party until the player steers around it.
            Vector2 around = AroundPillars(PartyPosition, move, 1f);
            if (around != move) move = around * move.Length();
            if (_isWalking) _walk = Vector2.Normalize(move);
            PartyPosition = ClampToRoom(PartyPosition + (Slide(move * speed) + PullOfBoss() + FlowUnder(PartyPosition)) * StepSeconds, 1f);
            _trail.Record(PartyPosition);

            // The front row turns toward the horde rather than the stick, so retreating keeps the
            // Paladin between the enemies and the casters.
            Vector2 threat = Vector2.Zero;
            _grid.Query(PartyPosition, Config.ThreatRadius, _nearby);
            foreach (int i in _nearby)
            {
                Vector2 offset = _enemies[i].Position - PartyPosition;
                float distance = offset.Length();
                if (distance > Config.ThreatRadius || distance < 0.01f) continue;
                threat += offset / distance * (1f - distance / Config.ThreatRadius);
            }

            Vector2 wanted = threat.LengthSquared() > 0.04f ? threat : _nearby.Count == 0 ? move : Vector2.Zero;
            if (FacingOnPlates() is float facing) wanted = new Vector2(MathF.Cos(facing), MathF.Sin(facing));
            if (wanted.LengthSquared() < 0.01f) return;

            float turn = MathF.IEEERemainder(MathF.Atan2(wanted.Y, wanted.X) - Facing, MathF.PI * 2f);
            float maxTurn = Config.TurnSpeed * StepSeconds;
            Facing += Math.Clamp(turn, -maxTurn, maxTurn);
        }

        private Vector2 SlotPosition(int heroIndex)
        {
            if (Formation == Formation.Snake) return _trail.Sample(PartyPosition, PlaceInLine(heroIndex) * Config.SnakeSpacing);

            Vector2 slot = (Formation == Formation.Square ? Config.SquareSlots : Config.DiamondSlots)[heroIndex];
            float cos = MathF.Cos(Facing), sin = MathF.Sin(Facing);
            return PartyPosition + new Vector2(slot.X * cos - slot.Y * sin, slot.X * sin + slot.Y * cos);
        }

        /// <summary>Downed heroes are skipped, so the next one steps up to lead.</summary>
        private int PlaceInLine(int heroIndex)
        {
            int place = 0;
            for (int i = 0; i < heroIndex; i++)
                if (!Heroes[i].IsDown) place++;
            return place;
        }

        private void MoveHeroes()
        {
            for (int i = 0; i < Heroes.Length; i++)
            {
                Hero hero = Heroes[i];
                if (hero.IsDown) continue;
                if (hero.LeapTime > 0f)
                {
                    Fly(i);
                    continue;
                }

                Heal(hero, (PartyRegeneration + hero.Stats.MaxHealth * (hero.Stats.Renewal + _neckRenewal + TrinketBonus(i, TrinketKind.FieldSatchel))) * StepSeconds);
                Vector2 place = SlotPosition(i);
                bool sprints = Sprints(i, place, out Vector2 ahead);
                Vector2 target = ClampToRoom(sprints ? ahead : place, Config.HeroRadius);
                float step = Config.HeroSpeed * ScootSpeed * (sprints ? Config.SprintSpeed : 1f) * StepSeconds;
                if (Map != null && !Map.Fits(hero.Position, target, Config.HeroRadius * 0.5f))
                {
                    // Left behind around a corner.
                    Vector2 way = _toParty.Toward(hero.Position, Config.HeroRadius);
                    if (way != Vector2.Zero) target = hero.Position + way * step;
                }

                hero.Position = MoveTowards(hero.Position, target, step);
                if (Map != null) hero.Position = ClampToRoom(hero.Position, Config.HeroRadius);
            }
        }

        private void UpdateRevives()
        {
            for (int i = 0; i < Heroes.Length; i++)
            {
                Hero hero = Heroes[i];
                if (!hero.IsDown) continue;

                // The oath is stronger than any omen.
                if (Follows(RunRule.Sacrifice)) continue;
                bool helped = Follows(RunRule.OpenGraves) || Vector2.Distance(PartyPosition, hero.Position) <= Config.ReviveRadius;
                // A healer speeds up the revive, but progress is never lost faster because of one.
                float change = StepSeconds / Config.ReviveSeconds * (helped ? PartyReviveSpeed : 1f);
                hero.ReviveProgress = Math.Clamp(hero.ReviveProgress + (helped ? change : -change), 0f, 1f);
                if (hero.ReviveProgress < 1f) continue;

                StandUp(i, Config.ReviveHealthFraction);
            }
        }

        private void StandUp(int heroIndex, float health)
        {
            Hero hero = Heroes[heroIndex];
            hero.IsDown = false;
            hero.ReviveProgress = 0f;
            hero.Health = hero.Stats.MaxHealth * health;
            hero.Cooldown = 0f;
            Emit(SimEventType.HeroRevived, hero.Position, Vector2.Zero, 1f, heroIndex);
        }

        // Benefits from every hero still standing. Two of the same kind do not add up.
        private float PartyReviveSpeed
        {
            get
            {
                float best = 1f;
                foreach (Hero hero in Heroes)
                    if (!hero.IsDown) best = MathF.Max(best, hero.Stats.PartyReviveSpeed);
                return best;
            }
        }

        private float PartyRegeneration
        {
            get
            {
                float best = 0f;
                foreach (Hero hero in Heroes)
                    if (!hero.IsDown) best = MathF.Max(best, hero.Stats.PartyRegeneration);
                return best;
            }
        }

        private float PartyDamage
        {
            get
            {
                float best = 1f;
                foreach (Hero hero in Heroes)
                    if (!hero.IsDown) best = MathF.Max(best, hero.Stats.PartyDamage);
                return best + _neckPower;
            }
        }

        private float PartyHaste
        {
            get
            {
                float best = 0f;
                foreach (Hero hero in Heroes)
                    if (!hero.IsDown) best = MathF.Max(best, hero.Stats.PartyHaste);
                return _finaleTime > 0f ? best + Config.FinaleHaste : best;
            }
        }

        private float ShieldFromParty(float damage)
        {
            Hero guardian = null;
            foreach (Hero hero in Heroes)
                if (!hero.IsDown && hero.Stats.PartyDamageTaken < (guardian?.Stats.PartyDamageTaken ?? 1f)) guardian = hero;
            return guardian == null ? damage : Block(guardian, damage, guardian.Stats.PartyDamageTaken);
        }

        /// <summary>A Knight behind their shield takes the edge off every blow against the others.</summary>
        private float ShieldFromWall(Hero target, float damage)
        {
            foreach (Hero knight in Heroes)
            {
                if (knight == target || knight.IsDown || knight.TauntTime <= 0f || knight.Stats.Signature != Signature.ShieldWall) continue;
                knight.SignatureTotal += damage * (1f - Config.ShieldWallDamageTaken);
                if (Wears(knight, "knight")) knight.SetCount += damage * (1f - Config.ShieldWallDamageTaken);
                return Block(knight, damage, Config.ShieldWallDamageTaken);
            }

            return damage;
        }

        /// <returns>The damage that still gets through.</returns>
        private static float Block(Hero blocker, float damage, float shareTaken)
        {
            blocker.DamageBlocked += damage * (1f - shareTaken);
            return damage * shareTaken;
        }

        /// <param name="biter">Index of the enemy that has to touch the hero for this, or -1.</param>
        private void HurtHero(int index, float damage, HurtBy source, DamageKind kind, int biter = -1)
        {
            Hero hero = Heroes[index];
            if (hero.IsDown || hero.LeapTime > 0f || Misses(index)) return;
            if (IsCovered(index, damage, source, kind, biter)) return;
            if (biter >= 0) ChillBiter(hero, biter);
            if (biter >= 0 && hero.Stats.Thorns > 0f) DamageEnemy(biter, hero.Stats.Damage * hero.Stats.Thorns, index);
            if (biter >= 0 && hero.TauntTime > 0f && hero.Stats.Signature == Signature.DayOfWrath) DamageEnemy(biter, hero.Stats.SignatureDamage, index);
            if (hero.TauntTime > 0f && Wears(hero, "avenger")) hero.SetCount = MathF.Min(Config.MemoryBlows, hero.SetCount + 1f);
            damage *= Config.EnemyDamageScale * FloorDamage * CursedDamage;
            if (IsUntouched(index, damage) || Blocks(index, damage)) return;
            damage = ShieldFromArmor(hero, damage, kind);
            damage = ShieldFromDie(hero, damage);
            if (HasBoost(PickupType.Shield)) damage *= Config.ShieldDamageTaken;
            if (hero.Stats.DamageTaken < 1f) damage = Block(hero, damage, hero.Stats.DamageTaken);
            else damage *= hero.Stats.DamageTaken;
            damage *= 1f - LastStand(hero);
            damage = ShieldFromItems(index, damage);
            damage = ShieldFromPowers(hero, damage, kind);
            float banner = TrinketBonus(index, TrinketKind.VanguardBanner);
            if (banner > 0f) damage = Block(hero, damage, 1f - banner);
            damage = ShieldFromParty(damage);
            damage = ShieldFromAegis(damage);
            damage = ShieldFromWall(hero, damage);
            if (FindSanctuary(hero.Position, out Hero cleric)) damage = Block(cleric, damage, cleric.Stats.SanctuaryDamageTaken);
            if (hero.GuardTime > 0f)
            {
                if (hero.GuardedBy == hero && Wears(hero, "juggernaut")) hero.SetCount += damage * (1f - hero.GuardDamageTaken);
                damage = Block(hero.GuardedBy, damage, hero.GuardDamageTaken);
            }

            if (hero.TauntTime > 0f)
            {
                // For a Juggernaut this counts the damage of the Leap.
                if (hero.Stats.Signature != Signature.Leap) hero.SignatureTotal += damage * (1f - TauntDamageTaken(hero));
                if (Wears(hero, "knight")) hero.SetCount += damage * (1f - TauntDamageTaken(hero));
                damage = Block(hero, damage, TauntDamageTaken(hero));
            }

            damage = Absorb(hero, ShareBlow(index, damage, source));
            hero.LoseHealth(damage, source);
            Emit(SimEventType.HeroHurt, hero.Position, Vector2.Zero, 0f, index);
            if (hero.Health <= 0f) Fall(index, source);
            GetColdFeet(hero);
        }

        /// <summary>A hero without health goes down, unless something keeps them on their feet.</summary>
        private void Fall(int index, HurtBy source)
        {
            if (CheatsGrave(index) || CheatsDeath(index)) return;
            Hero hero = Heroes[index];
            hero.Health = 0f;
            hero.IsDown = true;
            hero.ReviveProgress = 0f;
            hero.TauntTime = hero.RallyTime = hero.GuardTime = hero.FrenzyTime = 0f;
            hero.Barrier = 0f;
            BreakSong();
            HeroesFallen++;
            hero.GhostTime = hero.Stats.GhostSeconds;
            hero.AddFall(source, Time);
            Unrest = 0f;
            Emit(SimEventType.HeroDowned, hero.Position, Vector2.Zero, 0f, index);
            if (Array.TrueForAll(Heroes, h => h.IsDown) && !Rise()) Outcome = RunOutcome.Lost;
        }

        /// <returns>The health actually gained.</returns>
        private float Heal(Hero hero, float amount, Hero healer = null)
        {
            if (hero.IsDown || Refuses(hero, healer)) return 0f;
            if (hero.Stats.CursedDoll > 0f) amount *= Config.CursedHealing;
            if (Follows(RunRule.Fasting)) amount *= Config.FastingHeal;
            float gained = MathF.Min(amount, hero.Stats.MaxHealth - hero.Health);
            hero.Health += gained;
            if (Follows(RunRule.BloodMoon)) _moonlight[Array.IndexOf(Heroes, hero)] += gained;
            if (healer != null) healer.HealthRestored += gained;
            if (healer != null && WearsSetOf(healer, HeroClass.Cleric)) healer.WastedHealing += amount - gained;
            if (healer != null && amount > gained && Wears(healer, "high-priest")) AddBarrier(hero, amount - gained, Config.SecondSkin);
            return gained;
        }

        /// <summary>A standing hero whose full health has grown gets the difference at once. This is not healing.</summary>
        private static void GrowInto(Hero hero, float healthBefore)
        {
            if (!hero.IsDown) hero.Health = MathF.Min(hero.Stats.MaxHealth, hero.Health + (hero.Stats.MaxHealth - healthBefore));
        }

        /// <summary>A Paladin and a Warlock in one party do not accept healing from each other.</summary>
        /// <param name="healer">Null for healing that comes from nobody.</param>
        private bool Refuses(Hero hero, Hero healer) =>
            healer != null && healer.Class != hero.Class && Traits.Has(PartyTrait.UneasyTruce) &&
            PartyTrait.UneasyTruce.Classes.Contains(hero.Class) && PartyTrait.UneasyTruce.Classes.Contains(healer.Class);

        /// <summary>The nearest place inside the walls and outside the pillars.</summary>
        private Vector2 ClampToRoom(Vector2 point, float margin) => PushOutOfPillars(ClampToWalls(point, margin), margin);

        private Vector2 ClampToWalls(Vector2 point, float margin)
        {
            if (Map != null) return Map.PushOutOfWalls(point, margin);
            Vector2 limit = Config.RoomHalfSize - new Vector2(margin);
            Vector2 inRoom = Vector2.Clamp(point, -limit, limit);
            if (!VaultIsOpen || inRoom == point) return inRoom;
            Vector2 inVault = ClampToVault(point, margin);
            return Vector2.DistanceSquared(inVault, point) < Vector2.DistanceSquared(inRoom, point) ? inVault : inRoom;
        }

        private static Vector2 DirectionTo(Vector2 from, Vector2 to)
        {
            Vector2 offset = to - from;
            float length = offset.Length();
            return length > 0.0001f ? offset / length : Vector2.UnitX;
        }

        private static Vector2 MoveTowards(Vector2 from, Vector2 to, float maxDistance)
        {
            Vector2 offset = to - from;
            float length = offset.Length();
            return length <= maxDistance ? to : from + offset / length * maxDistance;
        }

        /// <summary>Adds an item to a list that grows as needed.</summary>
        private static void Add<T>(ref T[] items, ref int count, T item)
        {
            if (count == items.Length) Array.Resize(ref items, items.Length * 2);
            items[count++] = item;
        }

        private void Emit(SimEventType type, Vector2 position, Vector2 direction, float radius, int subject) =>
            _events.Add(new SimEvent(type, position, direction, radius, subject));
    }
}

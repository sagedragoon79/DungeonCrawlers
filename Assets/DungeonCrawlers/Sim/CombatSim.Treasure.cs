using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace DungeonCrawlers.Sim
{
    // Chests, the cage, coins and boosts.
    public sealed partial class CombatSim
    {
        /// <summary>Pickups scattered from one chest land this far from it.</summary>
        private const float ScatterDistance = 1.3f;
        private const float SmashSeconds = 1f;

        private static readonly PickupType[] BoostTypes =
            ((PickupType[])Enum.GetValues(typeof(PickupType))).Where(t => t != PickupType.Coins).ToArray();

        private readonly List<Chest> _chests = new List<Chest>();
        private readonly float[] _boostTimes = new float[BoostTypes.Length + 1];
        private Pickup[] _pickups = new Pickup[16];
        private int _pickupCount;
        private int _nextChest;
        private float _nextDrop;

        /// <summary>Every chest that has appeared, opened ones included.</summary>
        public IReadOnlyList<Chest> Chests => _chests;

        /// <summary>Null until it appears, or in a run without a captive.</summary>
        public Cage Cage { get; private set; }

        public ReadOnlySpan<Pickup> Pickups => new ReadOnlySpan<Pickup>(_pickups, 0, _pickupCount);
        public int ChestsOpened { get; private set; }
        public int BoostsTaken { get; private set; }

        /// <summary>Seconds left of a boost that lasts, or 0.</summary>
        public float BoostTime(PickupType boost) => _boostTimes[(int)boost];

        private bool HasBoost(PickupType boost) => _boostTimes[(int)boost] > 0f;

        private void UpdateChests()
        {
            for (int i = 0; i < _boostTimes.Length; i++) _boostTimes[i] = MathF.Max(0f, _boostTimes[i] - StepSeconds);

            // On a map they lie in the rooms from the start.
            if (Map == null && _nextChest < Config.Chests.Length && Time >= Config.Chests[_nextChest].AppearsAt)
                AddChest(Config.Chests[_nextChest++]);

            foreach (Chest chest in _chests)
            {
                LookForTrap(chest);
                if (chest.HasKnownTrap) DisarmChest(chest);
                else if (WorkOn(chest) && chest.Secret != ChestSecret.Mimic) Open(chest);
                else if (chest.Secret == ChestSecret.Mimic && chest.Progress >= Config.MimicWakesAt) WakeMimic(chest);
            }
        }

        private void AddChest(ChestStats stats)
        {
            Chest chest = NewChest(stats, FindChestPoint(_treasureRandom));
            _chests.Add(chest);
            Emit(SimEventType.ChestAppeared, chest.Position, Vector2.Zero, 1f, _chests.Count - 1);
        }

        /// <summary>A captive waits in the prison if this floor has one the party is not in already.</summary>
        private Vector2? PrisonSpot()
        {
            if (Map == null) return null;
            foreach (MapRoom room in Map.Rooms)
                if (room.Special?.Holds == RoomContent.Captive && !Map.IsIn(room, PartyPosition)) return room.Mark;
            return null;
        }

        private void UpdateCage()
        {
            if (Cage == null && Config.Captive != null && Time >= Config.CaptiveAppearsAt)
            {
                Cage = new Cage(Config.Captive, PrisonSpot() ?? FindChestPoint(_treasureRandom), Config.CageLockSeconds);
                _cageFloor = Floor;
                Emit(SimEventType.CageAppeared, Cage.Position, Vector2.Zero, 1f, 0);
            }

            if (Cage == null || !WorkOn(Cage)) return;
            Cage.IsOpen = true;
            Emit(SimEventType.CageOpened, Cage.Position, Vector2.Zero, 2f, 0);
        }

        /// <returns>True when this step finished the lock.</returns>
        private bool WorkOn(Locked target)
        {
            if (target.IsOpen || Vector2.Distance(target.Position, PartyPosition) > Config.ChestRadius) return false;
            target.Work += StepSeconds;
            target.NextBlow -= StepSeconds;
            bool blow = target.NextBlow <= 0f;
            if (blow) target.NextBlow += SmashSeconds;

            for (int i = 0; i < PartySize; i++)
            {
                Hero hero = Heroes[i];
                if (!CanHelp(i)) continue;

                bool isNew = target.Helpers.Add(i);
                if (isNew) Emit(SimEventType.ChestHelped, target.Position, Vector2.Zero, 0f, i);
                switch (hero.Stats.ChestHelp)
                {
                    case ChestHelp.Knock:
                        // Counted per class, so a second Wizard does not get another spell when the first one falls.
                        if (isNew && !target.Helpers.Any(h => h != i && Heroes[h].Class == hero.Class)) target.Work += hero.Stats.ChestPower;
                        break;
                    case ChestHelp.Smash:
                        if (!blow) break;
                        target.Work += hero.Stats.ChestPower * SmashSeconds;
                        Emit(SimEventType.ChestSmashed, target.Position, Vector2.Zero, 0f, i);
                        break;
                    default:
                        target.Work += hero.Stats.ChestPower * StepSeconds;
                        break;
                }
            }

            return target.Progress >= 1f;
        }

        /// <summary>Two heroes of the same class do not add up, which rewards a mixed party.</summary>
        private bool CanHelp(int heroIndex) => Heroes[heroIndex].Stats.ChestHelp != ChestHelp.None && IsFirstOfClass(heroIndex);

        /// <summary>False for a fallen hero, and for one with a standing hero of the same class before them.</summary>
        private bool IsFirstOfClass(int heroIndex)
        {
            Hero hero = Heroes[heroIndex];
            if (hero.IsDown) return false;
            for (int i = 0; i < heroIndex; i++)
                if (!Heroes[i].IsDown && Heroes[i].Class == hero.Class) return false;
            return true;
        }

        private void Open(Chest chest)
        {
            chest.IsOpen = true;
            ChestsOpened++;
            Emit(SimEventType.ChestOpened, chest.Position, Vector2.Zero, 2f, _chests.IndexOf(chest));

            if (chest.Secret == ChestSecret.Trap && !chest.TrapIsDisarmed) SpringChest(chest);
            Scatter(chest.Stats.Coins, chest.Stats.Boosts, chest.Position);
            DropItem(chest.Position, chest.Stats.IsGolden ? Rarity.Rare : Rarity.Magic);
            MaybeTame(chest);
        }

        /// <summary>Drops treasure in a circle.</summary>
        private void Scatter(int coins, int boosts, Vector2 from)
        {
            int count = coins + boosts;
            float turn = _treasureRandom.Angle();
            int firstBoost = (int)(_treasureRandom.Next() * BoostTypes.Length);
            for (int i = 0; i < count; i++)
            {
                float angle = turn + i * MathF.PI * 2f / count;
                Vector2 position = from + new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * ScatterDistance;
                // Coins fly to the party. Boosts wait for the right moment, and are all different.
                int boost = i - coins;
                if (boost < 0) Drop(PickupType.Coins, position, true);
                else Drop(BoostTypes[(firstBoost + boost) % BoostTypes.Length], position);
            }
        }

        /// <summary>A place for a chest, cage or shrine.</summary>
        private Vector2 FindChestPoint(SimRandom random)
        {
            if (Map != null) return FindChestPointOnMap(random);

            // Far enough to be a detour, and never in a corner where the party would be trapped.
            const float margin = 3f, apart = 5f;
            Vector2 limit = Config.RoomHalfSize - new Vector2(margin);
            Vector2 point = Vector2.Zero;
            for (int attempt = 0; attempt < 20; attempt++)
            {
                point = new Vector2(random.Range(-limit.X, limit.X), random.Range(-limit.Y, limit.Y));
                if (ClampToRoom(point, margin) != point || Vector2.Distance(point, PartyPosition) < Config.MinChestDistance) continue;
                if (CageIsHere && Vector2.Distance(Cage.Position, point) < apart) continue;
                if (_shrines.Exists(s => Vector2.Distance(s.Position, point) < apart)) continue;
                if (_chests.TrueForAll(c => Vector2.Distance(c.Position, point) >= apart)) break;
            }

            // Every try may have failed, and the last one may be inside a pillar.
            return ClampToRoom(point, 1.5f);
        }

        /// <summary>Tougher enemies are worth more experience and drop something more often.</summary>
        private void MaybeDropBoost(Vector2 position, int experience)
        {
            float luck = 1f + PatronCard.StickyShare(LevelOf(PatronCardKind.StickyFingers));
            float chance = experience * Config.DropChancePerExperience * (HidesTreasure(position) ? Config.DarkTreasure : 1f) * luck;
            if (_treasureRandom.Next() >= chance || Time < _nextDrop) return;
            _nextDrop = Time + Config.SecondsBetweenDrops / luck;
            bool coins = _treasureRandom.Next() < Config.CoinShareOfDrops;
            Drop(coins ? PickupType.Coins : BoostTypes[(int)(_treasureRandom.Next() * BoostTypes.Length)], position);
        }

        private void Drop(PickupType type, Vector2 position, bool isPulled = false)
        {
            position = ClampToRoom(position, 0.5f);
            Add(ref _pickups, ref _pickupCount, new Pickup
            {
                Type = type, Position = position, PreviousPosition = position, Life = Config.PickupSeconds,
                IsPulled = isPulled
            });
        }

        private void CollectPickups()
        {
            for (int i = _pickupCount - 1; i >= 0; i--)
            {
                ref Pickup pickup = ref _pickups[i];
                float distance = Vector2.Distance(pickup.Position, PartyPosition);
                pickup.IsPulled |= distance <= (pickup.Type == PickupType.Coins ? Config.PickupRadius : Config.BoostReach);
                if (pickup.IsPulled) pickup.Position = MoveTowards(pickup.Position, PartyPosition, GemSpeed * StepSeconds);
                else pickup.Life -= StepSeconds;

                bool taken = pickup.IsPulled && distance <= GemCollectDistance;
                if (!taken && pickup.Life > 0f) continue;
                PickupType type = pickup.Type;
                _pickups[i] = _pickups[--_pickupCount];
                if (taken) Take(type);
            }
        }

        private void Take(PickupType type)
        {
            Emit(SimEventType.PickupTaken, PartyPosition, Vector2.Zero, 1.5f, (int)type);
            if (type == PickupType.Coins)
            {
                Gold += Config.CoinGold * Config.GoldScale * (Traits.Has(PartyTrait.PartnersInCrime) ? Config.PartnersCoinValue : 1f);
                return;
            }

            BoostsTaken++;
            switch (type)
            {
                case PickupType.Potion:
                    foreach (Hero hero in Heroes) Heal(hero, hero.Stats.MaxHealth * Config.PotionHeal);
                    break;
                case PickupType.Magnet:
                    for (int i = 0; i < GemCount; i++) _gems[i].IsPulled = true;
                    break;
                case PickupType.Hourglass:
                    foreach (Hero hero in Heroes) hero.SignatureWait = 0f;
                    break;
                default:
                    _boostTimes[(int)type] = Config.BoostSeconds;
                    break;
            }
        }
    }
}

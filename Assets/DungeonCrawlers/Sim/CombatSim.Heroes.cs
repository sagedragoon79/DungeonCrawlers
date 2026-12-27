using System;
using System.Collections.Generic;
using System.Numerics;

namespace DungeonCrawlers.Sim
{
    // Automatic attacks, signature abilities and everything heroes leave on the battlefield.
    public sealed partial class CombatSim
    {
        private const float ProjectileLifetime = 1.6f;
        private const float VolleyTickSeconds = 0.25f;
        private const float ZoneTickSeconds = 0.5f;

        /// <summary>Held enemies stay held until a zone's next tick, with a little to spare.</summary>
        private const float HoldSeconds = ZoneTickSeconds + 0.1f;
        private const float SplitShotDegrees = 9f;

        /// <summary>Auto-cast waits for a crowd of this size. The boss alone counts as a crowd.</summary>
        private const int AutoCastCrowd = 5;
        private const float BlastnovaPush = 1.8f;

        private readonly bool[] _castRequests = new bool[PartySize];
        private readonly List<Vector2> _shatters = new List<Vector2>();
        private readonly List<int> _struck = new List<int>();
        private Projectile[] _projectiles = new Projectile[64];
        private int _projectileCount;
        private Zone[] _zones = new Zone[8];
        private int _zoneCount;
        private int _autoCastTurn;

        /// <summary>
        /// Heroes use their signature abilities by themselves, for one-handed play. True when everyone does.
        /// Setting it changes all four; use <see cref="Hero.AutoCast"/> for one.
        /// </summary>
        public bool AutoCast
        {
            get => Array.TrueForAll(Heroes, h => h.AutoCast);
            set
            {
                foreach (Hero hero in Heroes) hero.AutoCast = value;
            }
        }

        public int ProjectileCount => _projectileCount;
        public ReadOnlySpan<Projectile> Projectiles => new ReadOnlySpan<Projectile>(_projectiles, 0, _projectileCount);
        public ReadOnlySpan<Zone> Zones => new ReadOnlySpan<Zone>(_zones, 0, _zoneCount);

        /// <summary>Uses a hero's signature ability on the next step, if it is ready and has something to do.</summary>
        public void RequestCast(int heroIndex)
        {
            if (!IsOver && !IsChoosing) _castRequests[heroIndex] = true;
        }

        private void CastSignatures()
        {
            if (Follows(RunRule.Silence))
            {
                Array.Clear(_castRequests, 0, PartySize);
                foreach (Hero hero in Heroes) KeepSilent(hero);
                return;
            }

            for (int i = 0; i < PartySize; i++)
            {
                Hero hero = Heroes[i];
                hero.SignatureWait = MathF.Max(0f, hero.SignatureWait - StepSeconds * (1f + TrinketBonus(i, TrinketKind.SageLantern)));
                hero.TauntTime = MathF.Max(0f, hero.TauntTime - StepSeconds);
                hero.RallyTime = MathF.Max(0f, hero.RallyTime - StepSeconds);
                if (hero.SignatureTime <= 0f) continue;
                hero.SignatureTime -= StepSeconds;
                if (hero.SignatureTime <= 0f) Emit(SimEventType.SignatureEnded, hero.Position, Vector2.Zero, 0f, i);
            }

            // One hero is considered per step, which spreads out the cost of looking for crowds.
            _autoCastTurn = (_autoCastTurn + 1) % PartySize;
            Hero considered = Heroes[_autoCastTurn];
            considered.SignatureUseful = considered.SignatureReady && WorthCasting(considered);
            if (considered.AutoCast && considered.SignatureUseful) _castRequests[_autoCastTurn] = true;

            for (int i = 0; i < PartySize; i++)
            {
                if (!_castRequests[i]) continue;
                _castRequests[i] = false;
                Hero hero = Heroes[i];
                if (!hero.SignatureReady) continue;
                float previousTotal = hero.SignatureTotal;
                hero.SignatureTotal = 0f;
                if (!Cast(i))
                {
                    hero.SignatureTotal = previousTotal;
                    continue;
                }

                hero.SignatureUseful = false;
                hero.SignatureWait = hero.Stats.SignatureCooldown;
                MaybeDouble(hero);
                // These do all their work at once; the others keep going.
                bool instant = hero.Stats.Signature == Signature.Blizzard || hero.Stats.Signature == Signature.ShadowStrike ||
                               hero.Stats.Signature == Signature.Encore || hero.Stats.Signature == Signature.Blastnova;
                hero.SignatureTime = instant ? StepSeconds : hero.Stats.SignatureDuration;
            }
        }

        private bool WorthCasting(Hero hero)
        {
            HeroStats stats = hero.Stats;
            switch (stats.Signature)
            {
                case Signature.Taunt:
                case Signature.Roar:
                case Signature.ShieldWall:
                case Signature.Rally:
                case Signature.Blastnova:
                case Signature.TimeStop:
                    return CrowdAt(hero.Position, stats.SignatureRadius) >= AutoCastCrowd;
                case Signature.Sanctuary:
                    return PartyHealth < 0.7f;
                case Signature.SpiritTotem:
                    return PartyHealth < 0.7f || CrowdAt(hero.Position, stats.SignatureRadius) >= AutoCastCrowd;
                case Signature.Encore:
                    // Worth about two abilities brought back in full, or a good heal.
                    return EncoreGain(stats) >= stats.EncoreSeconds * 2f || PartyHealth < 0.7f;
                case Signature.Leap:
                    // Jumping into a crowd while badly hurt is a choice for the player to make.
                    return hero.Health > stats.MaxHealth * 0.4f && FindCrowd(hero, out _) >= AutoCastCrowd;
                default:
                    return FindCrowd(hero, out _) >= AutoCastCrowd;
            }
        }

        /// <summary>The share of their health that the standing heroes have left, all together.</summary>
        private float PartyHealth
        {
            get
            {
                float health = 0f, most = 0f;
                foreach (Hero ally in Heroes)
                {
                    if (ally.IsDown) continue;
                    health += ally.Health;
                    most += ally.Stats.MaxHealth;
                }

                return health / most;
            }
        }

        /// <returns>False if there was nothing to use the ability on, so it is not wasted.</returns>
        private bool Cast(int heroIndex)
        {
            Hero hero = Heroes[heroIndex];
            HeroStats stats = hero.Stats;
            switch (stats.Signature)
            {
                case Signature.Taunt:
                case Signature.ShieldWall:
                    Draw(hero, stats.SignatureDuration, stats.SignatureRadius);
                    Emit(SimEventType.Taunt, hero.Position, Vector2.Zero, stats.SignatureRadius, heroIndex);
                    return true;

                case Signature.Roar:
                    Draw(hero, stats.SignatureDuration, stats.SignatureRadius);
                    Emit(SimEventType.Taunt, hero.Position, Vector2.Zero, stats.SignatureRadius, heroIndex);
                    DamageArea(hero.Position, stats.SignatureRadius, stats.SignatureDamage, heroIndex);
                    Heal(hero, stats.SignatureHeal, hero);
                    return true;

                case Signature.Blastnova:
                    if (CrowdAt(hero.Position, stats.SignatureRadius) == 0) return false;
                    Emit(SimEventType.Blastnova, hero.Position, Vector2.Zero, stats.SignatureRadius, heroIndex);
                    hero.SignatureTotal = DamageArea(hero.Position, stats.SignatureRadius, stats.SignatureDamage, heroIndex,
                        Ailments.Burn | Ailments.Slow, BlastnovaPush);
                    return true;

                case Signature.TimeStop:
                    if (CrowdAt(hero.Position, stats.SignatureRadius) == 0) return false;
                    Emit(SimEventType.TimeStop, hero.Position, Vector2.Zero, stats.SignatureRadius, heroIndex);
                    hero.SignatureTotal = StopTime(hero.Position, stats.SignatureRadius, stats.SignatureDuration);
                    return true;

                case Signature.SpiritTotem:
                    // On the outside of the party, where it does not cover anyone.
                    Vector2 middle = Vector2.Zero;
                    foreach (Hero ally in Heroes) middle += ally.Position / PartySize;
                    Vector2 totem = ClampToRoom(hero.Position + DirectionTo(middle, hero.Position), Config.HeroRadius);
                    AddZone(ZoneType.SpiritTotem, heroIndex, totem);
                    Emit(SimEventType.SpiritTotem, totem, Vector2.Zero, stats.SignatureRadius, heroIndex);
                    return true;

                case Signature.Sanctuary:
                    AddZone(ZoneType.Sanctuary, heroIndex, hero.Position);
                    Emit(SimEventType.Sanctuary, hero.Position, Vector2.Zero, stats.SignatureRadius, heroIndex);
                    return true;

                case Signature.Rally:
                    foreach (Hero ally in Heroes)
                    {
                        if (ally.IsDown) continue;
                        ally.RallyTime = stats.SignatureDuration;
                        ally.RalliedBy = heroIndex;
                    }

                    Emit(SimEventType.Rally, hero.Position, Vector2.Zero, stats.SignatureRadius, heroIndex);
                    return true;

                case Signature.Encore:
                    return Encore(heroIndex);
            }

            // The rest land on the biggest crowd in reach.
            if (FindCrowd(hero, out Vector2 target) == 0) return false;
            switch (stats.Signature)
            {
                case Signature.Volley:
                    AddZone(ZoneType.Volley, heroIndex, target);
                    break;

                case Signature.IceStorm:
                    AddZone(ZoneType.IceStorm, heroIndex, target);
                    break;

                case Signature.Blizzard:
                    Emit(SimEventType.Blizzard, target, Vector2.Zero, stats.SignatureRadius, heroIndex);
                    hero.SignatureTotal += Freeze(hero, target, stats.SignatureRadius, stats.SignatureDuration);
                    DamageArea(target, stats.SignatureRadius, stats.SignatureDamage, heroIndex);
                    break;

                case Signature.ShadowStrike:
                    ShadowStrike(heroIndex, target);
                    break;

                case Signature.Entangle:
                    Emit(SimEventType.Entangle, target, Vector2.Zero, stats.SignatureRadius, heroIndex);
                    AddZone(ZoneType.Entangle, heroIndex, target);
                    break;

                case Signature.SoulDrain:
                    Emit(SimEventType.SoulDrain, target, Vector2.Zero, stats.SignatureRadius, heroIndex);
                    AddZone(ZoneType.SoulDrain, heroIndex, target);
                    break;

                default:
                    hero.LeapTime = stats.SignatureDuration;
                    hero.LeapFrom = hero.Position;
                    hero.LeapTo = ClampToRoom(target, Config.HeroRadius);
                    break;
            }

            return true;
        }

        /// <summary>
        /// Starts in the thickest crowd and always hits the healthiest enemy close to the last one, so a tight
        /// group or a lone boss takes every hit, while a loose group ends the chain early.
        /// </summary>
        private void ShadowStrike(int heroIndex, Vector2 at)
        {
            Hero hero = Heroes[heroIndex];
            HeroStats stats = hero.Stats;
            Vector2 from = hero.Position;
            for (int strike = 0; strike < stats.Strikes; strike++)
            {
                int target = -1;
                _grid.Query(at, stats.SignatureRadius + MaxEnemyRadius, _nearby);
                foreach (int i in _nearby)
                {
                    if (_enemies[i].Health <= 0f || !Touches(_enemies[i], at, stats.SignatureRadius)) continue;
                    // Without this, a dense horde would lead the chain across the whole room.
                    if (!Touches(_enemies[i], hero.Position, stats.SignatureReach)) continue;
                    if (target < 0 || _enemies[i].Health > _enemies[target].Health) target = i;
                }

                if (target < 0) return;
                at = _enemies[target].Position;
                Emit(SimEventType.ShadowStrike, from, at - from, 0f, heroIndex);
                hero.SignatureTotal += DamageEnemy(target, stats.SignatureDamage, heroIndex);
                from = at;
            }
        }

        /// <summary>The seconds an Encore would save right now. Bards cannot bring back each other's.</summary>
        private float EncoreGain(HeroStats stats)
        {
            float saved = 0f;
            foreach (Hero ally in Heroes)
                if (!ally.IsDown && ally.Stats.Signature != Signature.Encore) saved += MathF.Min(ally.SignatureWait, stats.EncoreSeconds);
            return saved;
        }

        private bool Encore(int heroIndex)
        {
            Hero hero = Heroes[heroIndex];
            float saved = EncoreGain(hero.Stats);
            float missing = 0f;
            foreach (Hero ally in Heroes)
                if (!ally.IsDown) missing += ally.Stats.MaxHealth - ally.Health;
            if (saved < 1f && missing < 1f) return false;

            hero.EncoreHealed = 0f;
            foreach (Hero ally in Heroes) hero.EncoreHealed += Heal(ally, hero.Stats.SignatureHeal, hero);
            foreach (Hero ally in Heroes)
                if (!ally.IsDown && ally.Stats.Signature != Signature.Encore)
                    ally.SignatureWait = MathF.Max(0f, ally.SignatureWait - hero.Stats.EncoreSeconds);
            hero.SignatureTotal = saved;
            Emit(SimEventType.Encore, hero.Position, Vector2.Zero, 4f, heroIndex);
            return true;
        }

        /// <summary>Moves a leaping hero along their arc and lands them.</summary>
        private void Fly(int heroIndex)
        {
            Hero hero = Heroes[heroIndex];
            HeroStats stats = hero.Stats;
            hero.LeapTime = MathF.Max(0f, hero.LeapTime - StepSeconds);
            hero.Position = Vector2.Lerp(hero.LeapTo, hero.LeapFrom, hero.LeapTime / stats.SignatureDuration);
            if (hero.LeapTime > 0f) return;

            Emit(SimEventType.LeapLanded, hero.Position, Vector2.Zero, stats.SignatureRadius, heroIndex);
            int hit = 0;
            _grid.Query(hero.Position, stats.SignatureRadius + MaxEnemyRadius, _nearby);
            foreach (int i in _nearby)
            {
                if (_enemies[i].Health <= 0f || !Touches(_enemies[i], hero.Position, stats.SignatureRadius)) continue;
                hit++;
                Push(ref _enemies[i], hero.Position, stats.Knockback * 2f);
                Afflict(ref _enemies[i], Ailments.Slow, heroIndex);
                hero.SignatureTotal += DamageEnemy(i, stats.SignatureDamage, heroIndex);
            }

            Heal(hero, stats.SignatureHeal * hit, hero);
            if (stats.ShoutSeconds <= 0f) return;
            Draw(hero, stats.ShoutSeconds, Config.ShoutRadius);
            Emit(SimEventType.Shout, hero.Position, Vector2.Zero, Config.ShoutRadius, heroIndex);
            _grid.Query(hero.Position, Config.ShoutRadius + MaxEnemyRadius, _nearby);
            foreach (int i in _nearby)
                if (Touches(_enemies[i], hero.Position, Config.ShoutRadius)) Afflict(ref _enemies[i], Ailments.Weaken, heroIndex);
        }

        /// <summary>Enemies this close go for the hero, who takes far less damage from everything meanwhile.</summary>
        private static void Draw(Hero hero, float seconds, float radius)
        {
            hero.TauntTime = seconds;
            hero.TauntRadius = radius;
        }

        /// <summary>Wizards strike back at enemies that get too close, whatever else they are doing.</summary>
        private void CloseSpells()
        {
            for (int i = 0; i < PartySize; i++)
            {
                Hero hero = Heroes[i];
                HeroStats stats = hero.Stats;
                hero.NovaWait = MathF.Max(0f, hero.NovaWait - StepSeconds);
                if (hero.IsDown || stats.Nova == NovaStyle.None || stats.NovaCooldown <= 0f || hero.NovaWait > 0f) continue;
                if (CrowdAt(hero.Position, stats.NovaRadius) < Config.NovaCrowd) continue;
                hero.NovaWait = stats.NovaCooldown;
                if (stats.Nova == NovaStyle.Flame)
                {
                    FlameWave(i);
                    continue;
                }

                bool frost = stats.Nova == NovaStyle.Frost;
                if (frost) Freeze(hero, hero.Position, stats.NovaRadius, stats.NovaSeconds);
                Emit(frost ? SimEventType.FrostNova : SimEventType.ArcaneNova, hero.Position, Vector2.Zero, stats.NovaRadius, i);
                DamageArea(hero.Position, stats.NovaRadius, stats.NovaDamage, i);
            }
        }

        private void FlameWave(int heroIndex)
        {
            Hero hero = Heroes[heroIndex];
            float reach = hero.Stats.NovaRadius;
            FindCrowd(hero.Position, reach, reach * 0.5f, out Vector2 target);
            Vector2 way = DirectionTo(hero.Position, target);
            Emit(SimEventType.FlameWave, hero.Position, way, reach, heroIndex);
            float minDot = MathF.Cos(Config.FlameWaveDegrees * 0.5f * MathF.PI / 180f);
            _grid.Query(hero.Position, reach + MaxEnemyRadius, _nearby);
            foreach (int i in _nearby)
            {
                ref Enemy enemy = ref _enemies[i];
                if (enemy.Health <= 0f || !Touches(enemy, hero.Position, reach)) continue;
                if (Vector2.Dot(DirectionTo(hero.Position, enemy.Position), way) < minDot) continue;
                Afflict(ref enemy, Ailments.Burn, heroIndex);
                DamageEnemy(i, hero.Stats.NovaDamage, heroIndex);
            }
        }

        private void AddZone(ZoneType type, int heroIndex, Vector2 position)
        {
            HeroStats stats = Heroes[heroIndex].Stats;
            bool thorns = type == ZoneType.Thorns;
            Add(ref _zones, ref _zoneCount, new Zone
            {
                Type = type, HeroIndex = heroIndex, Position = position,
                Radius = thorns ? stats.Radius : stats.SignatureRadius,
                Life = thorns ? stats.PatchSeconds : stats.SignatureDuration
            });
        }

        /// <returns>The number of enemies frozen.</returns>
        private int Freeze(Hero wizard, Vector2 centre, float radius, float duration)
        {
            int frozen = 0;
            _grid.Query(centre, radius + MaxEnemyRadius, _nearby);
            foreach (int i in _nearby)
            {
                ref Enemy enemy = ref _enemies[i];
                if (!Touches(enemy, centre, radius)) continue;
                float seconds = duration * (enemy.IsBoss ? Config.BossFreezeShare : 1f);
                enemy.FreezeTime = MathF.Max(enemy.FreezeTime, seconds);
                frozen++;
            }

            wizard.EnemiesFrozen += frozen;
            return frozen;
        }

        /// <summary>Bosses are only slowed.</summary>
        /// <returns>The number of enemies stopped.</returns>
        private int StopTime(Vector2 centre, float radius, float duration)
        {
            int stopped = 0;
            _grid.Query(centre, radius + MaxEnemyRadius, _nearby);
            foreach (int i in _nearby)
            {
                ref Enemy enemy = ref _enemies[i];
                if (enemy.Health <= 0f || !Touches(enemy, centre, radius)) continue;
                if (enemy.IsBoss) enemy.SlowTime = MathF.Max(enemy.SlowTime, duration);
                else
                {
                    enemy.StopTime = MathF.Max(enemy.StopTime, duration);
                    stopped++;
                }
            }

            return stopped;
        }

        private int CrowdAt(Vector2 centre, float radius)
        {
            int crowd = 0;
            _grid.Query(centre, radius + MaxEnemyRadius, _inArea);
            foreach (int i in _inArea)
                if (_enemies[i].Health > 0f && Touches(_enemies[i], centre, radius))
                    crowd += _enemies[i].IsBoss ? AutoCastCrowd : 1;
            return crowd;
        }

        /// <summary>Finds the enemy in range with the most others around it.</summary>
        private int FindCrowd(Hero hero, out Vector2 target) =>
            FindCrowd(hero.Position, hero.Stats.SignatureReach, hero.Stats.SignatureRadius, out target);

        private int FindCrowd(Vector2 from, float reach, float radius, out Vector2 target)
        {
            target = default;
            int best = 0;
            _grid.Query(from, reach + MaxEnemyRadius, _nearby);
            foreach (int i in _nearby)
            {
                if (!Touches(_enemies[i], from, reach)) continue;
                int crowd = CrowdAt(_enemies[i].Position, radius);
                if (crowd <= best) continue;
                best = crowd;
                target = _enemies[i].Position;
            }

            return best;
        }

        private void HeroAttacks()
        {
            // Every kill of a Bloodlust is worth one percent.
            float partyHaste = PartyHaste + 0.01f * _bloodlust;
            for (int h = 0; h < PartySize; h++)
            {
                Hero hero = Heroes[h];
                if (hero.IsDown || hero.LeapTime > 0f) continue;
                RechargeRunes(hero);
                float haste = HasBoost(PickupType.Haste) ? Config.HasteAttack : 1f;
                hero.Cooldown -= StepSeconds * haste * (1f + RallyHaste(hero) + partyHaste + TrinketBonus(h, TrinketKind.FlankerSpurs));
                if (hero.Cooldown > 0f) continue;

                int target = NearestEnemy(hero.Position, hero.Stats.Range);
                bool throws = target < 0 && hero.Stats.ThrowRange > 0f;
                if (throws) target = NearestEnemy(hero.Position, hero.Stats.ThrowRange);
                if (target < 0) continue;

                hero.Cooldown = hero.Stats.Cooldown;
                Vector2 at = _enemies[target].Position;
                Vector2 direction = DirectionTo(hero.Position, at);

                AttackStyle ranged = hero.Stats.PatchSeconds > 0f ? AttackStyle.Thorns : AttackStyle.Shoot;
                switch (throws ? ranged : hero.Stats.Attack)
                {
                    case AttackStyle.Sweep:
                        Sweep(h, direction);
                        break;
                    case AttackStyle.Shoot:
                        Shoot(h, direction);
                        break;
                    case AttackStyle.Pulse:
                        Pulse(h);
                        break;
                    case AttackStyle.Thorns:
                        AddZone(ZoneType.Thorns, h, _enemies[target].Position);
                        break;
                    default:
                        Lightning(h, target);
                        break;
                }

                ReleaseRunes(h, target, at);
            }
        }

        private float RallyHaste(Hero hero) => hero.RallyTime > 0f ? Heroes[hero.RalliedBy].Stats.RallyHaste : 0f;

        /// <summary>A distance below zero pulls the enemy in, but never past the middle.</summary>
        private void Push(ref Enemy enemy, Vector2 from, float distance)
        {
            distance *= Config.StatsFor(enemy.Type).KnockbackTaken;
            distance = MathF.Max(distance, -Vector2.Distance(from, enemy.Position));
            enemy.Position = KeepInRoom(enemy, enemy.Position + DirectionTo(from, enemy.Position) * distance);
        }

        private void Afflict(ref Enemy enemy, Ailments ailments, int heroIndex)
        {
            if (ailments == Ailments.None) return;
            if ((ailments & Ailments.Burn) != 0)
            {
                enemy.BurnTime = Config.BurnSeconds;
                enemy.BurnedBy = heroIndex;
            }

            if ((ailments & Ailments.Curse) != 0)
            {
                enemy.CurseTime = Config.CurseSeconds;
                enemy.CursedBy = heroIndex;
            }

            if ((ailments & Ailments.Mark) != 0) enemy.MarkTime = Config.MarkSeconds;
            if ((ailments & Ailments.Weaken) != 0) enemy.WeakenTime = Config.WeakenSeconds;
            if ((ailments & Ailments.Slow) != 0) enemy.SlowTime = MathF.Max(enemy.SlowTime, Config.SlowSeconds);
            if ((ailments & Ailments.Chill) != 0) enemy.ChillTime = MathF.Max(enemy.ChillTime, Config.SlowSeconds);
            if ((ailments & Ailments.Hold) == 0) return;
            if (enemy.IsBoss) enemy.SlowTime = MathF.Max(enemy.SlowTime, HoldSeconds);
            else enemy.HoldTime = HoldSeconds;
        }

        /// <summary>One automatic attack landing on one enemy.</summary>
        private void Strike(int enemyIndex, float damage, int heroIndex)
        {
            Afflict(ref _enemies[enemyIndex], Heroes[heroIndex].Stats.OnHit, heroIndex);
            DamageEnemy(enemyIndex, damage, heroIndex);
        }

        private void Lightning(int heroIndex, int target)
        {
            HeroStats stats = Heroes[heroIndex].Stats;
            Vector2 from = Heroes[heroIndex].Position;
            _struck.Clear();
            for (int jump = 0; jump <= stats.Jumps && target >= 0; jump++)
            {
                Vector2 to = _enemies[target].Position;
                Emit(SimEventType.Lightning, from, to - from, 0f, heroIndex);
                _struck.Add(target);
                Strike(target, stats.Damage, heroIndex);
                if (stats.LightningHeal > 0f) MendMostWounded(heroIndex);
                from = to;
                target = NearestEnemy(from, stats.Radius, _struck);
            }
        }

        private void MendMostWounded(int healer)
        {
            Hero hero = Heroes[healer];
            Hero wounded = MostWounded(hero);
            if (Heal(wounded, hero.Stats.LightningHeal, hero) >= 0.5f)
                Emit(SimEventType.LightningHeal, hero.Position, wounded.Position - hero.Position, 0f, healer);
        }

        private void Sweep(int heroIndex, Vector2 direction)
        {
            Hero hero = Heroes[heroIndex];
            float range = hero.Stats.Range;
            Emit(SimEventType.Sweep, hero.Position, direction, range, heroIndex);
            float minDot = MathF.Cos(hero.Stats.ArcDegrees * 0.5f * MathF.PI / 180f);

            _shatters.Clear();
            _grid.Query(hero.Position, range + MaxEnemyRadius, _nearby);
            foreach (int i in _nearby)
            {
                ref Enemy enemy = ref _enemies[i];
                if (enemy.Health <= 0f || !Touches(enemy, hero.Position, range)) continue;
                Vector2 away = DirectionTo(hero.Position, enemy.Position);
                if (Vector2.Dot(away, direction) < minDot) continue;

                Push(ref enemy, hero.Position, hero.Stats.Knockback);
                if (enemy.FreezeTime > 0f)
                {
                    enemy.FreezeTime = 0f;
                    _shatters.Add(enemy.Position);
                }

                Strike(i, hero.Stats.Damage, heroIndex);
            }


            // Shattering waits until the sweep is finished, so ice always breaks from the blade itself.
            foreach (Vector2 position in _shatters)
            {
                Emit(SimEventType.Shatter, position, Vector2.Zero, Config.ShatterRadius, 0);
                DamageArea(position, Config.ShatterRadius, Config.ShatterDamage, heroIndex);
            }
        }

        /// <summary>Paladins heal whoever needs it most, whatever else they are doing.</summary>
        private void LayOnHands()
        {
            for (int i = 0; i < PartySize; i++)
            {
                Hero hero = Heroes[i];
                hero.LayOnHandsWait = MathF.Max(0f, hero.LayOnHandsWait - StepSeconds);
                if (hero.IsDown || hero.Stats.LayOnHands <= 0f || hero.LayOnHandsWait > 0f) continue;
                Hero wounded = MostWounded(hero);
                if (wounded.Health >= wounded.Stats.MaxHealth * Config.LayOnHandsBelow) continue;

                hero.LayOnHandsWait = hero.Stats.LayOnHandsCooldown;
                Heal(wounded, hero.Stats.LayOnHands, hero);
                Emit(SimEventType.LayOnHands, hero.Position, wounded.Position - hero.Position, 0f, i);
            }
        }

        /// <summary>
        /// Druids heal the whole party from time to time, whatever else they are doing. Several Druids share
        /// one wait, so their blooms do not add up. The strongest bloom is used.
        /// </summary>
        private void Bloom()
        {
            int druid = -1;
            for (int i = 0; i < PartySize; i++)
            {
                Hero hero = Heroes[i];
                hero.BloomWait = MathF.Max(0f, hero.BloomWait - StepSeconds);
                if (hero.IsDown || hero.Stats.Bloom <= 0f || hero.BloomWait > 0f) continue;
                if (druid < 0 || hero.Stats.Bloom > Heroes[druid].Stats.Bloom) druid = i;
            }

            if (druid < 0 || PartyHealth >= Config.BloomBelow) return;
            Hero healer = Heroes[druid];
            foreach (Hero hero in Heroes)
            {
                hero.BloomWait = healer.Stats.BloomCooldown;
                Heal(hero, healer.Stats.Bloom, healer);
            }

            Emit(SimEventType.Bloom, healer.Position, Vector2.Zero, 0f, druid);
        }

        private Hero MostWounded(Hero healer)
        {
            Hero wounded = null;
            foreach (Hero hero in Heroes)
                if (!hero.IsDown && !Refuses(hero, healer) && (wounded == null || hero.Health / hero.Stats.MaxHealth < wounded.Health / wounded.Stats.MaxHealth))
                    wounded = hero;
            return wounded;
        }

        private void Pulse(int heroIndex)
        {
            Hero hero = Heroes[heroIndex];
            Emit(SimEventType.Pulse, hero.Position, Vector2.Zero, hero.Stats.Radius, heroIndex);
            DamageArea(hero.Position, hero.Stats.Radius, hero.Stats.Damage, heroIndex, hero.Stats.OnHit, hero.Stats.Knockback);
            foreach (Hero ally in Heroes)
                if (Vector2.Distance(ally.Position, hero.Position) <= hero.Stats.Radius) Heal(ally, hero.Stats.Heal, hero);
        }

        private void Shoot(int heroIndex, Vector2 direction)
        {
            Hero hero = Heroes[heroIndex];
            float middle = (hero.Stats.Shots - 1) * 0.5f;
            for (int shot = 0; shot < hero.Stats.Shots; shot++)
            {
                float angle = (shot - middle) * SplitShotDegrees * MathF.PI / 180f;
                Add(ref _projectiles, ref _projectileCount, new Projectile
                {
                    Id = _nextId++,
                    HeroIndex = heroIndex,
                    Style = hero.Stats.Shot,
                    Position = hero.Position,
                    PreviousPosition = hero.Position,
                    Velocity = Rotate(direction, angle) * hero.Stats.ProjectileSpeed,
                    Damage = hero.Stats.Damage,
                    Life = ProjectileLifetime,
                    HitsLeft = hero.Stats.Pierce
                });
            }
        }

        private void MoveProjectiles()
        {
            for (int p = _projectileCount - 1; p >= 0; p--)
            {
                ref Projectile projectile = ref _projectiles[p];
                if (projectile.Style == ShotStyle.Missile) Steer(ref projectile);
                projectile.Position += projectile.Velocity * StepSeconds;
                projectile.Life -= StepSeconds;

                UpdateShot(ref projectile);

                if (projectile.HitsLeft <= 0 || projectile.Life <= 0f || IsOutside(projectile.Position))
                    _projectiles[p] = _projectiles[--_projectileCount];
            }
        }

        private void Steer(ref Projectile missile)
        {
            int target = NearestEnemy(missile.Position, Config.MissileSight);
            if (target < 0) return;
            Vector2 way = _enemies[target].Position - missile.Position;
            float turn = MathF.Atan2(missile.Velocity.X * way.Y - missile.Velocity.Y * way.X, Vector2.Dot(missile.Velocity, way));
            float most = Config.MissileTurn * StepSeconds;
            missile.Velocity = Rotate(missile.Velocity, Math.Clamp(turn, -most, most));
        }

        private void UpdateShot(ref Projectile arrow)
        {
            HeroStats stats = Heroes[arrow.HeroIndex].Stats;
            float radius = stats.Radius;
            _grid.Query(arrow.Position, radius + MaxEnemyRadius, _nearby);
            foreach (int i in _nearby)
            {
                if (arrow.HitsLeft <= 0) return;
                int id = _enemies[i].Id;
                if (_enemies[i].Health <= 0f || id == arrow.HitA || id == arrow.HitB) continue;
                if (!Touches(_enemies[i], arrow.Position, radius)) continue;

                arrow.HitB = arrow.HitA;
                arrow.HitA = id;
                arrow.HitsLeft--;
                if (stats.BlastRadius <= 0f)
                {
                    Strike(i, arrow.Damage * (IsSpell(arrow.Style) ? 1f : Config.StatsFor(_enemies[i].Type).ShotDamageTaken), arrow.HeroIndex);
                    continue;
                }

                arrow.HitsLeft = 0;
                Emit(SimEventType.Explosion, arrow.Position, Vector2.Zero, stats.BlastRadius, arrow.HeroIndex);
                DamageArea(arrow.Position, stats.BlastRadius, arrow.Damage, arrow.HeroIndex, stats.OnHit);
            }
        }

        /// <summary>A Wizard's shots, which shields do not stop.</summary>
        private static bool IsSpell(ShotStyle style) =>
            style == ShotStyle.Firebolt || style == ShotStyle.Fireball || style == ShotStyle.Frostbolt || style == ShotStyle.Missile;

        private void UpdateZones()
        {
            for (int z = _zoneCount - 1; z >= 0; z--)
            {
                ref Zone zone = ref _zones[z];
                if (zone.Type == ZoneType.Sanctuary) HealInside(zone);
                else if (zone.Type == ZoneType.SpiritTotem) HealEveryone(zone);
                if (zone.Type != ZoneType.Sanctuary && (zone.NextTick -= StepSeconds) <= 0f)
                {
                    zone.NextTick += zone.Type == ZoneType.Volley ? VolleyTickSeconds : ZoneTickSeconds;
                    HurtInside(zone);
                }

                zone.Life -= StepSeconds;
                if (zone.Life <= 0f) _zones[z] = _zones[--_zoneCount];
            }
        }

        private void HealInside(in Zone sanctuary)
        {
            Hero cleric = Heroes[sanctuary.HeroIndex];
            foreach (Hero hero in Heroes)
                if (Vector2.Distance(hero.Position, sanctuary.Position) <= sanctuary.Radius)
                    cleric.SignatureTotal += Heal(hero, cleric.Stats.SignatureHeal * StepSeconds, cleric);
        }

        private void HealEveryone(in Zone totem)
        {
            // Several totems heal no more than the strongest one, or four Shamans could hardly be beaten.
            Hero shaman = Heroes[totem.HeroIndex];
            for (int z = 0; z < _zoneCount; z++)
            {
                if (_zones[z].Type != ZoneType.SpiritTotem) continue;
                float other = Heroes[_zones[z].HeroIndex].Stats.SignatureHeal;
                if (other > shaman.Stats.SignatureHeal || other == shaman.Stats.SignatureHeal && _zones[z].HeroIndex < totem.HeroIndex) return;
            }

            foreach (Hero hero in Heroes) shaman.SignatureTotal += Heal(hero, shaman.Stats.SignatureHeal * StepSeconds, shaman);
        }

        private void HurtInside(in Zone zone)
        {
            Hero owner = Heroes[zone.HeroIndex];
            HeroStats stats = owner.Stats;
            if (zone.Type == ZoneType.Thorns)
            {
                DamageArea(zone.Position, zone.Radius, stats.Damage * stats.PatchDamage, zone.HeroIndex, stats.OnHit);
                return;
            }

            if (zone.Type == ZoneType.SpiritTotem)
            {
                DamageArea(zone.Position, zone.Radius, stats.SignatureDamage, zone.HeroIndex, stats.TotemAilments);
                return;
            }

            Ailments ailments = Ailments.Mark;
            if (zone.Type == ZoneType.Volley) Emit(SimEventType.VolleyHit, zone.Position, Vector2.Zero, zone.Radius, zone.HeroIndex);
            else if (zone.Type == ZoneType.IceStorm)
            {
                Emit(SimEventType.IceStorm, zone.Position, Vector2.Zero, zone.Radius, zone.HeroIndex);
                ailments = Ailments.Chill;
            }
            else ailments = zone.Type == ZoneType.Entangle ? Ailments.Hold : Ailments.Slow;

            float dealt = DamageArea(zone.Position, zone.Radius, stats.SignatureDamage, zone.HeroIndex, ailments);
            owner.SignatureTotal += dealt;
            if (zone.Type != ZoneType.SoulDrain) return;
            foreach (Hero hero in Heroes) Heal(hero, dealt * stats.DrainShare, owner);
        }

        /// <returns>The damage dealt to all enemies together.</returns>
        private float DamageArea(Vector2 centre, float radius, float damage, int heroIndex,
            Ailments ailments = Ailments.None, float push = 0f)
        {
            float total = 0f;
            _grid.Query(centre, radius + MaxEnemyRadius, _inArea);
            foreach (int i in _inArea)
            {
                ref Enemy enemy = ref _enemies[i];
                if (enemy.Health <= 0f || !Touches(enemy, centre, radius)) continue;
                Afflict(ref enemy, ailments, heroIndex);
                if (push != 0f) Push(ref enemy, centre, push);
                total += DamageEnemy(i, damage, heroIndex);
            }

            return total;
        }

        /// <returns>The health the enemy lost.</returns>
        private float DamageEnemy(int index, float damage, int heroIndex)
        {
            ref Enemy enemy = ref _enemies[index];
            if (enemy.Health <= 0f) return 0f;
            Hero hero = Heroes[heroIndex];
            HeroStats stats = hero.Stats;
            damage *= PatronDamage(hero, enemy);
            damage *= PartyDamage * (1f + TrinketBonus(heroIndex, TrinketKind.DuelistGauntlet));
            if (HasBoost(PickupType.Might)) damage *= Config.MightDamage;
            if (enemy.MarkTime > 0f) damage *= Config.MarkedDamage;
            if (IsInTheDark(enemy.Position)) damage *= Config.DarkDamageTaken;
            if (Config.StatsFor(enemy.Type).IsUndead) damage *= stats.HolyDamage;
            if (enemy.IsBig) damage *= stats.BigEnemyDamage;
            if (stats.Rage > 0f) damage *= 1f + stats.Rage * (1f - hero.Health / stats.MaxHealth);
            float critChance = stats.CritChance + TrinketBonus(heroIndex, TrinketKind.RearguardCloak) + PatronCard.DiceChance(LevelOf(PatronCardKind.LoadedDice));
            if (critChance > 0f && _random.Next() < critChance)
            {
                damage *= stats.CritDamage;
                Emit(SimEventType.CriticalHit, enemy.Position, Vector2.Zero, enemy.Radius, heroIndex);
            }

            float dealt = MathF.Min(damage, enemy.Health);
            hero.DamageDealt += dealt;
            if (stats.LifeSteal > 0f) Heal(hero, dealt * stats.LifeSteal, hero);
            float haste = RallyHaste(hero);
            if (haste > 0f) Heroes[hero.RalliedBy].SignatureTotal += dealt * haste / (1f + haste + PartyHaste + TrinketBonus(heroIndex, TrinketKind.FlankerSpurs));

            enemy.Health -= damage;
            if (enemy.Health > 0f) Emit(SimEventType.EnemyHit, enemy.Position, Vector2.Zero, 0f, enemy.Id);
            return dealt;
        }

        /// <summary>Cursed enemies that just died burst, which can kill and burst their neighbours in turn.</summary>
        private void BurstCurses()
        {
            bool burst = true;
            while (burst)
            {
                burst = false;
                for (int i = 0; i < EnemyCount; i++)
                {
                    ref Enemy enemy = ref _enemies[i];
                    if (enemy.Health > 0f || enemy.CurseTime <= 0f) continue;
                    enemy.CurseTime = 0f;
                    burst = true;
                    HeroStats stats = Heroes[enemy.CursedBy].Stats;
                    Emit(SimEventType.CurseBurst, enemy.Position, Vector2.Zero, stats.CurseRadius, enemy.CursedBy);
                    DamageArea(enemy.Position, stats.CurseRadius, stats.CurseDamage, enemy.CursedBy,
                        stats.CurseSpreads ? Ailments.Curse : Ailments.None);
                }
            }
        }

        /// <summary>Everything enemies suffer from runs out over time. Fire also hurts while it lasts.</summary>
        private void UpdateAilments()
        {
            for (int i = 0; i < EnemyCount; i++)
            {
                ref Enemy enemy = ref _enemies[i];
                enemy.FreezeTime = MathF.Max(0f, enemy.FreezeTime - StepSeconds);
                enemy.MarkTime = MathF.Max(0f, enemy.MarkTime - StepSeconds);
                enemy.SlowTime = MathF.Max(0f, enemy.SlowTime - StepSeconds);
                enemy.ChillTime = MathF.Max(0f, enemy.ChillTime - StepSeconds);
                enemy.StopTime = MathF.Max(0f, enemy.StopTime - StepSeconds);
                enemy.HoldTime = MathF.Max(0f, enemy.HoldTime - StepSeconds);
                enemy.WeakenTime = MathF.Max(0f, enemy.WeakenTime - StepSeconds);
                // The dead keep their curse, because it is about to burst.
                if (enemy.Health > 0f) enemy.CurseTime = MathF.Max(0f, enemy.CurseTime - StepSeconds);
                if (enemy.BurnTime <= 0f || enemy.Health <= 0f) continue;
                enemy.BurnTime -= StepSeconds;
                float burn = Config.BurnDamagePerSecond * Heroes[enemy.BurnedBy].Stats.BurnPower * StepSeconds;
                Heroes[enemy.BurnedBy].DamageDealt += MathF.Min(burn, enemy.Health);
                enemy.Health -= burn;
                // The last moment of fire still counts as burning, so Holy Fire works on this kill.
                if (enemy.Health <= 0f) enemy.BurnTime = MathF.Max(enemy.BurnTime, StepSeconds);
            }
        }

        private int NearestEnemy(Vector2 from, float range, List<int> except = null)
        {
            int nearest = -1;
            float best = float.MaxValue;
            _grid.Query(from, range + MaxEnemyRadius, _nearby);
            foreach (int i in _nearby)
            {
                if (_enemies[i].Health <= 0f || !Touches(_enemies[i], from, range)) continue;
                if (except != null && except.Contains(i)) continue;
                float distance = Vector2.Distance(_enemies[i].Position, from) - _enemies[i].Radius;
                if (distance >= best) continue;
                best = distance;
                nearest = i;
            }

            return nearest;
        }

        private static bool Touches(in Enemy enemy, Vector2 centre, float radius)
        {
            float reach = radius + enemy.Radius;
            return reach > 0f && Vector2.DistanceSquared(enemy.Position, centre) <= reach * reach;
        }

        /// <summary>Behind a wall, and not in an open vault.</summary>
        private bool IsOutside(Vector2 position) => ClampToWalls(position, 0f) != position;

        private static Vector2 Rotate(Vector2 value, float radians)
        {
            float cos = MathF.Cos(radians), sin = MathF.Sin(radians);
            return new Vector2(value.X * cos - value.Y * sin, value.X * sin + value.Y * cos);
        }
    }
}

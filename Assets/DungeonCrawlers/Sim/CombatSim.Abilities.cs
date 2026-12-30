using System;
using System.Collections.Generic;
using System.Numerics;

namespace DungeonCrawlers.Sim
{
    // The third ability of every hero, which goes off by itself, and the buttons that prestige classes bring.
    public sealed partial class CombatSim
    {
        private const float RaisedSpread = 0.9f;

        /// <summary>Heroes use their third ability when its moment comes, whatever else they are doing.</summary>
        private void AutoAbilities()
        {
            for (int i = 0; i < PartySize; i++)
            {
                Hero hero = Heroes[i];
                HeroStats stats = hero.Stats;
                hero.AutoWait = MathF.Max(0f, hero.AutoWait - StepSeconds * (1f + _neckRecharge));
                hero.GuardTime = MathF.Max(0f, hero.GuardTime - StepSeconds);
                hero.FrenzyTime = MathF.Max(0f, hero.FrenzyTime - StepSeconds);
                KeepSpinning(i);
                if (hero.IsDown || stats.Auto == AutoAbility.None || stats.AutoCooldown <= 0f || hero.AutoWait > 0f) continue;
                bool used;
                switch (MomentOf(stats.Auto))
                {
                    case AutoMoment.HeroHurt:
                        used = HealWounded(i);
                        break;
                    case AutoMoment.PartyHurt:
                        used = HelpParty(i);
                        break;
                    case AutoMoment.SelfHurt:
                        used = SaveSelf(i);
                        break;
                    default:
                        used = StrikeBack(i);
                        break;
                }

                if (used) hero.AutoWait = stats.AutoCooldown;
            }
        }

        public static AutoMoment MomentOf(AutoAbility ability)
        {
            switch (ability)
            {
                case AutoAbility.LayOnHands:
                case AutoAbility.Prayer:
                case AutoAbility.GuardianAngel:
                case AutoAbility.HoldTheLine:
                case AutoAbility.SpiritLink: return AutoMoment.HeroHurt;
                case AutoAbility.HealingBloom:
                case AutoAbility.SoothingSong:
                case AutoAbility.Foresight: return AutoMoment.PartyHurt;
                case AutoAbility.Regrowth:
                case AutoAbility.Bloodlust:
                case AutoAbility.Unstoppable: return AutoMoment.SelfHurt;
                default: return AutoMoment.EnemiesClose;
            }
        }

        private bool HealWounded(int healer)
        {
            Hero hero = Heroes[healer];
            Hero wounded = MostWounded(hero);
            float below = hero.Stats.Auto == AutoAbility.GuardianAngel ? Config.AngelBelow : Config.HeroHurtBelow;
            if (wounded == null || wounded.Health >= wounded.Stats.MaxHealth * below) return false;
            Heal(wounded, hero.Stats.AutoHeal, hero);
            if (Wears(hero, "spiritwalker"))
            {
                Guard(wounded, hero, Config.ForkedSeconds, Config.ForkedDamageTaken);
                Hero second = MostWounded(hero, wounded);
                if (second != null)
                {
                    Heal(second, hero.Stats.AutoHeal, hero);
                    Guard(second, hero, Config.ForkedSeconds, Config.ForkedDamageTaken);
                    Emit(SimEventType.LayOnHands, hero.Position, second.Position - hero.Position, 0f, healer);
                }
            }

            if (hero.Stats.AutoSeconds > 0f) Guard(wounded, hero, hero.Stats.AutoSeconds, Config.HoldTheLineDamageTaken);
            Emit(SimEventType.LayOnHands, hero.Position, wounded.Position - hero.Position, 0f, healer);
            return true;
        }

        /// <summary>Several heroes with the same help share one wait, so it does not add up. The strongest one is used.</summary>
        private bool HelpParty(int helper)
        {
            if (PartyHealth >= Config.PartyHurtBelow) return false;
            Hero best = Heroes[helper];
            foreach (Hero other in Heroes)
                if (!other.IsDown && other.Stats.Auto == best.Stats.Auto && other.Stats.AutoHeal > best.Stats.AutoHeal) best = other;
            helper = Array.IndexOf(Heroes, best);
            foreach (Hero other in Heroes)
                if (other.Stats.Auto == best.Stats.Auto) other.AutoWait = best.Stats.AutoCooldown;

            foreach (Hero hero in Heroes)
            {
                if (hero.IsDown) continue;
                if (best.Stats.AutoSeconds > 0f) Guard(hero, best, best.Stats.AutoSeconds, Config.ForesightDamageTaken);
                if (best.Stats.AutoHeal > 0f) Heal(hero, best.Stats.AutoHeal, best);
            }

            Emit(best.Stats.AutoHeal > 0f ? SimEventType.Bloom : SimEventType.AutoAbility, best.Position, Vector2.Zero, 1.5f, helper);
            return true;
        }

        private bool SaveSelf(int index)
        {
            Hero hero = Heroes[index];
            HeroStats stats = hero.Stats;
            if (hero.Health >= stats.MaxHealth * Config.SelfHurtBelow) return false;
            if (stats.AutoDamage > 0f && CrowdAt(hero.Position, stats.AutoRadius) == 0) return false;
            Emit(SimEventType.AutoAbility, hero.Position, Vector2.Zero, MathF.Max(1.2f, stats.AutoRadius), index);
            Heal(hero, stats.AutoHeal, hero);
            if (stats.AutoSeconds > 0f) Guard(hero, hero, stats.AutoSeconds, Config.UnstoppableDamageTaken);
            if (stats.AutoDamage > 0f) DamageArea(hero.Position, stats.AutoRadius, stats.AutoDamage, index, stats.AutoAilments, stats.AutoPush);
            return true;
        }

        private void Spin(Hero hero, int spins, float radius, float damage, bool isButton)
        {
            if (spins <= 0) return;
            hero.SpinsLeft = spins;
            hero.SpinWait = Config.SpinSeconds;
            hero.SpinRadius = radius;
            hero.SpinDamage = damage;
            hero.SpinIsButton = isButton;
        }

        private void KeepSpinning(int index)
        {
            Hero hero = Heroes[index];
            if (hero.SpinsLeft <= 0) return;
            if (hero.IsDown) hero.SpinsLeft = 0;
            if (hero.IsDown || (hero.SpinWait -= StepSeconds) > 0f) return;
            hero.SpinsLeft--;
            hero.SpinWait += Config.SpinSeconds;
            Emit(SimEventType.Spin, hero.Position, Vector2.Zero, hero.SpinRadius, index);
            float dealt = DamageArea(hero.Position, hero.SpinRadius, hero.SpinDamage, index);
            if (hero.SpinIsButton) hero.SignatureTotal += dealt;
        }

        private static void Guard(Hero hero, Hero guardian, float seconds, float damageTaken)
        {
            hero.GuardTime = seconds;
            hero.GuardedBy = guardian;
            hero.GuardDamageTaken = damageTaken;
        }

        private bool StrikeBack(int index)
        {
            Hero hero = Heroes[index];
            HeroStats stats = hero.Stats;
            float radius = stats.AutoRadius;
            if (CrowdAt(hero.Position, radius) < Config.AutoCrowd) return false;
            switch (stats.Auto)
            {
                case AutoAbility.FlameWave:
                    FlameWave(index);
                    return true;

                case AutoAbility.Backstab:
                    int victim = Strongest(hero.Position, radius);
                    if (victim < 0) return false;
                    Vector2 at = _enemies[victim].Position;
                    Emit(SimEventType.ShadowStrike, hero.Position, at - hero.Position, 0f, index);
                    Emit(SimEventType.CriticalHit, at, Vector2.Zero, _enemies[victim].Radius, index);
                    Execute(index, victim, stats.AutoDamage * stats.CritDamage);
                    return true;

                case AutoAbility.FrostNova:
                    Emit(SimEventType.FrostNova, hero.Position, Vector2.Zero, radius, index);
                    Freeze(hero, hero.Position, radius, stats.AutoSeconds);
                    break;

                case AutoAbility.ArcaneNova:
                    Emit(SimEventType.ArcaneNova, hero.Position, Vector2.Zero, radius, index);
                    break;

                default:
                    Emit(SimEventType.AutoAbility, hero.Position, Vector2.Zero, radius, index);
                    if (stats.AutoSeconds > 0f) StopTime(hero.Position, radius, stats.AutoSeconds);
                    break;
            }

            if (stats.AutoHeal > 0f) Heal(hero, stats.AutoHeal * CrowdAt(hero.Position, radius), hero);
            DamageArea(hero.Position, radius, stats.AutoDamage, index, stats.AutoAilments, stats.AutoPush);
            Spin(hero, stats.AutoSpins, radius, stats.AutoDamage, false);
            return true;
        }

        private void FlameWave(int heroIndex)
        {
            Hero hero = Heroes[heroIndex];
            float reach = hero.Stats.AutoRadius;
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
                DamageEnemy(i, hero.Stats.AutoDamage, heroIndex);
            }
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

        /// <returns>The healthiest enemy this close, or -1.</returns>
        private int Strongest(Vector2 centre, float radius)
        {
            int strongest = -1;
            _grid.Query(centre, radius + MaxEnemyRadius, _nearby);
            foreach (int i in _nearby)
            {
                if (_enemies[i].Health <= 0f || !Touches(_enemies[i], centre, radius) || radius > Config.SightHeight && !IsInSight(_enemies[i].Position)) continue;
                if (strongest < 0 || _enemies[i].Health > _enemies[strongest].Health) strongest = i;
            }

            return strongest;
        }

        /// <summary>An Assassin's blow. What a kill leaves of its force goes on to the strongest enemy close by.</summary>
        /// <returns>The damage dealt to all of them.</returns>
        private float Execute(int heroIndex, int target, float damage)
        {
            float dealt = 0f;
            for (int blow = 0; blow < Config.ExecutionBlows; blow++)
            {
                float before = _enemies[target].Health;
                dealt += DamageEnemy(target, damage, heroIndex);
                float after = _enemies[target].Health;
                if (after >= 0f) break;
                // As a share, because bonuses and critical hits are worked out again for the next enemy.
                damage *= -after / (before - after);
                Vector2 from = _enemies[target].Position;
                target = Strongest(from, Config.ExecutionReach);
                if (target < 0) break;
                Emit(SimEventType.ShadowStrike, from, _enemies[target].Position - from, 0f, heroIndex);
            }

            return dealt;
        }

        /// <summary>Buttons that work around the hero, on the party or on a single enemy.</summary>
        /// <param name="used">False if there was nothing to use the ability on.</param>
        /// <returns>False for abilities that land on the biggest crowd.</returns>
        private bool CastPrestigeAbility(int heroIndex, out bool used)
        {
            Hero hero = Heroes[heroIndex];
            HeroStats stats = hero.Stats;
            used = true;
            switch (stats.Signature)
            {
                case Signature.DivineShield:
                case Signature.DayOfWrath:
                    Draw(hero, stats.SignatureDuration, stats.SignatureRadius);
                    Emit(SimEventType.Taunt, hero.Position, Vector2.Zero, stats.SignatureRadius, heroIndex);
                    return true;

                case Signature.Consecration:
                    AddZone(ZoneType.Field, heroIndex, hero.Position);
                    return true;

                case Signature.Doom:
                    if (CrowdAt(hero.Position, stats.SignatureRadius) == 0) used = false;
                    else Strike(heroIndex, hero.Position);
                    return true;

                case Signature.KillingShot:
                case Signature.Assassinate:
                    int target = Strongest(hero.Position, stats.SignatureReach);
                    if (target < 0)
                    {
                        used = false;
                        return true;
                    }

                    Emit(SimEventType.PrestigeAbility, hero.Position, _enemies[target].Position - hero.Position, 0f, heroIndex);
                    Afflict(ref _enemies[target], stats.SignatureAilments, heroIndex);
                    hero.SignatureTotal = stats.Signature == Signature.Assassinate
                        ? Execute(heroIndex, target, stats.SignatureDamage)
                        : DamageEnemy(target, stats.SignatureDamage, heroIndex);
                    if (_enemies[target].Health <= 0f && Wears(hero, "assassin")) hero.SetCount = 1f;
                    return true;

                case Signature.Miracle:
                    used = Miracle(heroIndex);
                    return true;

                case Signature.Frenzy:
                    hero.FrenzyTime = stats.SignatureDuration;
                    Emit(SimEventType.Rally, hero.Position, Vector2.Zero, 1.5f, heroIndex);
                    return true;

                case Signature.RaiseTheDead:
                    RaiseTheDead(heroIndex);
                    Emit(SimEventType.PrestigeAbility, hero.Position, Vector2.Zero, 1.5f, heroIndex);
                    return true;

                default:
                    return false;
            }
        }

        /// <summary>One heavy blow on an area, with everything it leaves behind.</summary>
        private void Strike(int heroIndex, Vector2 centre, float strength = 1f)
        {
            HeroStats stats = Heroes[heroIndex].Stats;
            Emit(SimEventType.PrestigeAbility, centre, Vector2.Zero, stats.SignatureRadius, heroIndex);
            Heroes[heroIndex].SignatureTotal += DamageArea(centre, stats.SignatureRadius, stats.SignatureDamage * strength, heroIndex,
                stats.SignatureAilments, stats.SignaturePush);
        }

        private bool Miracle(int heroIndex)
        {
            Hero healer = Heroes[heroIndex];
            // An oath can forbid that anyone comes back.
            bool raises = !Follows(RunRule.Sacrifice) && Array.Exists(Heroes, h => h.IsDown);
            if (!raises && PartyHealth > 0.99f) return false;
            for (int i = 0; i < PartySize; i++)
            {
                if (raises && Heroes[i].IsDown) StandUp(i, Config.ReviveHealthFraction);
                healer.SignatureTotal += Heal(Heroes[i], healer.Stats.SignatureHeal, healer);
            }

            Emit(SimEventType.Bloom, healer.Position, Vector2.Zero, 0f, heroIndex);
            return true;
        }

        private void RaiseTheDead(int heroIndex)
        {
            Hero hero = Heroes[heroIndex];
            int before = _companions.Length;
            Array.Resize(ref _companions, before + hero.Stats.Raised);
            for (int c = before; c < _companions.Length; c++)
            {
                float angle = (c - before) * MathF.PI * 2f / hero.Stats.Raised;
                Vector2 position = ClampToRoom(hero.Position + new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * RaisedSpread, CompanionRadius);
                _companions[c] = new Companion
                {
                    Type = CompanionType.Skeleton, HeroIndex = heroIndex, Position = position, PreviousPosition = position,
                    IsRaised = true, Life = hero.Stats.SignatureDuration
                };
            }
        }

        /// <summary>The dummy that an enemy in this place runs after, if there is one.</summary>
        private bool FindDecoy(Vector2 position, out Vector2 decoy)
        {
            foreach (Zone zone in Zones)
            {
                if (zone.Type != ZoneType.Decoy || Vector2.Distance(position, zone.Position) > Config.DecoySight || !Sees(position, zone.Position)) continue;
                decoy = zone.Position;
                return true;
            }

            decoy = default;
            return false;
        }

        /// <summary>The share of damage a hero takes while drawing enemies.</summary>
        private float TauntDamageTaken(Hero hero) => hero.Stats.Signature == Signature.DivineShield ? 0f : Config.TauntDamageTaken;
    }
}

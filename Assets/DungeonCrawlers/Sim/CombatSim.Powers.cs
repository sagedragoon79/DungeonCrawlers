using System;
using System.Collections.Generic;
using System.Numerics;

namespace DungeonCrawlers.Sim
{
    // The powers of legendary offhands, helms, legs, gloves, boots, cloaks, belts and necks. Those of weapons, armor and
    // charms are with the loot.
    public sealed partial class CombatSim
    {
        /// <summary>A blow that an Untouched Mantle takes covers everything else that lands in the same moment.</summary>
        private const float UntouchedMoment = 0.4f;

        private struct Cinder
        {
            public Vector2 Position;
            public float Life;
            public float NextTick;
        }

        private readonly List<Cinder> _cinders = new List<Cinder>();
        private float _cinderWait;
        private float _coldFeetTime;
        private float _hornTime;
        private float _floorTime;

        private void UpdatePowers()
        {
            _floorTime += StepSeconds;
            _coldFeetTime = MathF.Max(0f, _coldFeetTime - StepSeconds);
            _hornTime = MathF.Max(0f, _hornTime - StepSeconds);
            for (int i = 0; i < PartySize; i++)
            {
                Hero hero = Heroes[i];
                hero.UnhurtTime += StepSeconds;
                hero.TaleTime = MathF.Max(0f, hero.TaleTime - StepSeconds);
                hero.ChameleonTime = MathF.Max(0f, hero.ChameleonTime - StepSeconds);
                hero.ColdFeetWait = MathF.Max(0f, hero.ColdFeetWait - StepSeconds);
                hero.WalkTime = _isWalking ? hero.WalkTime + StepSeconds : 0f;
                if (hero.IsDown) continue;
                if (hero.Has(PowerKind.LastLegs) && hero.Health < hero.Stats.MaxHealth * Config.LastLegsBelow)
                    Heal(hero, hero.Stats.MaxHealth * Config.LastLegsRecovery * StepSeconds, hero);
                Echo(i);
                BlessParty(i);
            }

            UpdateCinders();
        }

        // Button abilities

        /// <summary>Uses the button ability of a hero with everything their gear does to it.</summary>
        private bool CastWithGear(int heroIndex)
        {
            Hero hero = Heroes[heroIndex];
            float strength = 1f;
            if (hero.Has(PowerKind.CrowdedMind))
                strength += MathF.Min(Config.MostCrowded, Config.CrowdedPerEnemy * CrowdAt(hero.Position, Config.CrowdedReach));
            if (!(strength > 1f ? CastWeaker(heroIndex, strength) : Cast(heroIndex))) return false;
            hero.EchoIsDue = hero.Has(PowerKind.EchoingCrown);
            if (hero.Has(PowerKind.UnfinishedTale)) hero.TaleTime = Config.TaleSeconds;
            Hero wounded = hero.Has(PowerKind.MercysVisor) ? MostWounded(hero) : null;
            if (wounded == null) return true;
            Heal(wounded, wounded.Stats.MaxHealth * Config.VisorHeal, hero);
            Emit(SimEventType.PowerReleased, wounded.Position, Vector2.Zero, 1f, (int)PowerKind.MercysVisor);
            return true;
        }

        /// <summary>An Echoing Crown waits until the first one is over, so nothing of it is lost.</summary>
        private void Echo(int heroIndex)
        {
            Hero hero = Heroes[heroIndex];
            if (!hero.EchoIsDue || hero.SignatureTime > 0f || hero.LeapTime > 0f || hero.SpinsLeft > 0 || Follows(RunRule.Silence)) return;
            hero.EchoIsDue = false;
            if (CastWeaker(heroIndex, Config.EchoStrength))
                Emit(SimEventType.PowerReleased, hero.Position, Vector2.Zero, 1f, (int)PowerKind.EchoingCrown);
        }

        // Attacks

        /// <summary>How much stronger the attack is that a hero is about to make.</summary>
        private float NextAttack(Hero hero)
        {
            float factor = NextSetAttack(hero);
            if (hero.IsAnswering) factor *= Config.AnsweringDamage;
            hero.IsAnswering = false;
            if (!hero.Has(PowerKind.RunningStart) || hero.WalkTime < Config.RunningStartSeconds) return factor;
            hero.WalkTime = 0f;
            Emit(SimEventType.PowerReleased, hero.Position, Vector2.Zero, 1f, (int)PowerKind.RunningStart);
            return factor * Config.RunningStartDamage;
        }

        private float PowerHaste(Hero hero) =>
            (hero.TaleTime > 0f ? Config.TaleHaste : 0f) + (_hornTime > 0f ? Config.WarHornHaste : 0f);

        /// <summary>Right after an automatic attack.</summary>
        private void ReleaseGloves(int heroIndex, Vector2 at)
        {
            Hero hero = Heroes[heroIndex];
            if (hero.Attacks % Config.GloveAttacks != 0) return;
            float damage = hero.Stats.Damage;
            if (hero.Has(PowerKind.BrawlersFists))
            {
                // Away from the hero, not from the middle of the crowd.
                DamageArea(at, Config.BrawlerRadius, damage * Config.BrawlerDamage, heroIndex);
                PushArea(at, Config.BrawlerRadius, hero.Position, Config.BrawlerPush);
                Emit(SimEventType.PowerReleased, at, Vector2.Zero, Config.BrawlerRadius, (int)PowerKind.BrawlersFists);
            }

            if (hero.Has(PowerKind.ReapersGrip))
            {
                DamageArea(at, Config.ReaperRadius, damage * Config.ReaperDamage, heroIndex);
                Emit(SimEventType.PowerReleased, at, Vector2.Zero, Config.ReaperRadius, (int)PowerKind.ReapersGrip);
            }

            if (!hero.Has(PowerKind.ChannelersTouch)) return;
            DamageArea(at, Config.ChannelerRadius, damage * Config.ChannelerDamage, heroIndex);
            _grid.Query(at, Config.ChannelerRadius + MaxEnemyRadius, _inArea);
            foreach (int i in _inArea)
                if (_enemies[i].Health > 0f && Touches(_enemies[i], at, Config.ChannelerRadius)) ReleaseElements(ref _enemies[i], heroIndex, true);
            Emit(SimEventType.PowerReleased, at, Vector2.Zero, Config.ChannelerRadius, (int)PowerKind.ChannelersTouch);
        }

        private void PushArea(Vector2 centre, float radius, Vector2 from, float distance)
        {
            _grid.Query(centre, radius + MaxEnemyRadius, _inArea);
            foreach (int i in _inArea)
                if (_enemies[i].Health > 0f && Touches(_enemies[i], centre, radius)) Push(ref _enemies[i], from, distance);
        }

        private float Grudge(Hero hero, ref Enemy enemy)
        {
            if (!hero.Has(PowerKind.GrudgeStone)) return 1f;
            float factor = 1f + Config.GrudgePerHit * enemy.Grudge;
            enemy.Grudge = Math.Min(Config.MostGrudge, enemy.Grudge + 1);
            return factor;
        }

        // On the move

        private float FearSpeed => _coldFeetTime > 0f ? 1f + Config.ColdFeetSpeed : 1f;

        private void GetColdFeet(Hero hurt)
        {
            if (hurt.Health >= hurt.Stats.MaxHealth * Config.ColdFeetBelow) return;
            foreach (Hero hero in Heroes)
            {
                if (hero.IsDown || hero.ColdFeetWait > 0f || !hero.Has(PowerKind.ColdFeet)) continue;
                hero.ColdFeetWait = Config.ColdFeetEvery;
                _coldFeetTime = Config.ColdFeetSeconds;
                Emit(SimEventType.PowerReleased, hero.Position, Vector2.Zero, 1f, (int)PowerKind.ColdFeet);
                return;
            }
        }

        private void UpdateCinders()
        {
            int wearer = Array.FindIndex(Heroes, h => !h.IsDown && h.Has(PowerKind.CinderPath));
            _cinderWait -= StepSeconds;
            if (wearer >= 0 && _isWalking && _cinderWait <= 0f)
            {
                _cinderWait = Config.CinderEvery;
                _cinders.Add(new Cinder { Position = PartyPosition, Life = Config.CinderSeconds });
                Emit(SimEventType.PowerReleased, PartyPosition, Vector2.Zero, Config.CinderRadius, (int)PowerKind.CinderPath);
            }

            for (int i = _cinders.Count - 1; i >= 0; i--)
            {
                Cinder cinder = _cinders[i];
                cinder.Life -= StepSeconds;
                cinder.NextTick -= StepSeconds;
                if (cinder.Life <= 0f || wearer < 0)
                {
                    _cinders.RemoveAt(i);
                    continue;
                }

                if (cinder.NextTick <= 0f)
                {
                    cinder.NextTick = 0.5f;
                    DamageArea(cinder.Position, Config.CinderRadius, Config.CinderDamage * Heroes[wearer].Stats.Power, wearer, Ailments.Burn);
                }

                _cinders[i] = cinder;
            }
        }

        // Protection

        /// <returns>True if a hit does nothing at all.</returns>
        private bool IsUntouched(int heroIndex, float damage)
        {
            Hero hero = Heroes[heroIndex];
            if (!hero.Has(PowerKind.UntouchedMantle)) return false;
            if (hero.UnhurtTime >= Config.UntouchedSeconds)
            {
                hero.UnhurtTime = -UntouchedMoment;
                Emit(SimEventType.HitBlocked, hero.Position, Vector2.Zero, 1f, heroIndex);
            }

            if (hero.UnhurtTime < 0f)
            {
                hero.DamageBlocked += damage;
                return true;
            }

            hero.UnhurtTime = 0f;
            return false;
        }

        private float ShieldFromPowers(Hero hero, float damage, DamageKind kind)
        {
            if (_coldFeetTime > 0f) damage *= Config.ColdFeetDamageTaken;
            if (hero.HugeTime > 0f) damage = Block(hero, damage, Config.HugeDamageTaken);
            if (hero.Has(PowerKind.LongRoad)) damage = Block(hero, damage, 1f - MathF.Min(Config.MostLongRoad, _floorTime * Config.LongRoadPerSecond));
            if (hero.Has(PowerKind.StandFast) && !_isWalking) damage = Block(hero, damage, Config.StandFastDamageTaken);
            if (!hero.Has(PowerKind.ChameleonCloak)) return damage;
            if (hero.ChameleonTime > 0f && hero.ChameleonKind == kind) damage = Block(hero, damage, Config.ChameleonDamageTaken);
            hero.ChameleonKind = kind;
            hero.ChameleonTime = Config.ChameleonSeconds;
            return damage;
        }

        /// <summary>What the cloaks of the others add to a hero's armor or resistance.</summary>
        private float SharedResistance(Hero hero, DamageKind kind)
        {
            float best = 0f;
            foreach (Hero other in Heroes)
                if (other != hero && !other.IsDown && other.Has(PowerKind.SharedShelter)) best = MathF.Max(best, other.Stats.Resistance[kind]);
            return best * Config.SharedShelter;
        }

        // Necks

        /// <summary>A legendary neck waits for a moment when it is of use.</summary>
        private void BlessParty(int heroIndex)
        {
            Hero hero = Heroes[heroIndex];
            hero.NeckWait -= StepSeconds;
            if (hero.NeckWait > 0f) return;
            PowerKind kind;
            if (hero.Has(PowerKind.HeartOfTheCompany) && PartyHealth < 0.75f)
            {
                kind = PowerKind.HeartOfTheCompany;
                foreach (Hero ally in Heroes) Heal(ally, ally.Stats.MaxHealth * Config.HeartHeal, hero);
            }
            else if (hero.Has(PowerKind.Dawnstone) && CrowdAt(hero.Position, Config.CrowdedReach) >= AutoCastCrowd)
            {
                kind = PowerKind.Dawnstone;
                foreach (Hero ally in Heroes)
                    if (!ally.IsDown) Guard(ally, hero, Config.DawnstoneSeconds, Config.DawnstoneDamageTaken);
            }
            else if (hero.Has(PowerKind.WarHorn) && _hornTime <= 0f && CrowdAt(hero.Position, Config.CrowdedReach) >= AutoCastCrowd)
            {
                kind = PowerKind.WarHorn;
                _hornTime = Config.WarHornSeconds;
            }
            else
            {
                // Looking around costs time.
                hero.NeckWait = 0.25f;
                return;
            }

            hero.NeckWait = Config.NeckSeconds;
            Emit(SimEventType.PowerReleased, hero.Position, Vector2.Zero, 2.5f, (int)kind);
        }
    }
}

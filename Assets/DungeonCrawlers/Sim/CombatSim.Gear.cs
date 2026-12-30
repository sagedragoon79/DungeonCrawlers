using System;
using System.Linq;
using System.Numerics;

namespace DungeonCrawlers.Sim
{
    // What plain gear does in a fight: elements, armor and resistances, boots, belts and necks.
    public sealed partial class CombatSim
    {
        private static readonly DamageKind[] Elements =
            { DamageKind.Fire, DamageKind.Frost, DamageKind.Poison, DamageKind.Shadow, DamageKind.Holy };

        /// <summary>A holy weapon heals at most this often.</summary>
        private const float HolySeconds = 1f;

        /// <summary>Separate, so gear does not change which enemies come.</summary>
        private readonly SimRandom _gearRandom;

        // The best in the party. Two of the same kind do not add up.
        private float _wornSpeed;
        private float _wornFooting;
        private float _neckPower;
        private float _neckGuard;
        private float _neckRenewal;
        private float _neckRecharge;
        private Hero _neckGuardian;

        private bool _isWalking;

        /// <summary>Heroes on the floor are of no use to the others.</summary>
        private void CountPartyGear()
        {
            _wornSpeed = _wornFooting = _neckPower = _neckGuard = _neckRenewal = _neckRecharge = 0f;
            foreach (Hero hero in Heroes)
            {
                if (hero.IsDown) continue;
                HeroStats stats = hero.Stats;
                _wornSpeed = MathF.Max(_wornSpeed, stats.PartySpeed);
                _wornFooting = MathF.Max(_wornFooting, stats.SureFooting);
                _neckPower = MathF.Max(_neckPower, stats.NeckPower);
                _neckRenewal = MathF.Max(_neckRenewal, stats.NeckRenewal);
                _neckRecharge = MathF.Max(_neckRecharge, stats.NeckRecharge);
                if (stats.NeckGuard <= _neckGuard) continue;
                _neckGuard = stats.NeckGuard;
                _neckGuardian = hero;
            }
        }

        // Elements

        /// <summary>How much more damage the elements of a hero's weapons do to an enemy.</summary>
        private float ElementDamage(HeroStats stats, in Enemy enemy)
        {
            float extra = 0f;
            foreach (DamageKind kind in Elements)
            {
                float share = stats.ElementDamage[kind];
                if (share <= 0f) continue;
                if (Config.Dungeon.Weak.Contains(kind)) share *= 1f + Config.ElementAffinity;
                else if (Config.Dungeon.Tough.Contains(kind)) share *= 1f - Config.ElementAffinity;
                if (kind == DamageKind.Holy && Config.StatsFor(enemy.Type).IsUndead) share *= Config.HolyAgainstUndead;
                extra += share;
            }

            return 1f + extra;
        }

        /// <summary>Now and then a hit also does what its element is known for.</summary>
        private void ReleaseElements(ref Enemy enemy, int heroIndex, bool isCertain = false)
        {
            Hero hero = Heroes[heroIndex];
            foreach (DamageKind kind in Elements)
            {
                if (hero.Stats.ElementDamage[kind] <= 0f || !isCertain && _gearRandom.Next() >= Config.ElementChance) continue;
                switch (kind)
                {
                    case DamageKind.Fire:
                        if (enemy.BurnTime <= 0f) enemy.BurnedBy = heroIndex;
                        enemy.BurnTime = MathF.Max(enemy.BurnTime, Config.ElementBurnSeconds);
                        break;

                    case DamageKind.Frost:
                        enemy.ChillTime = MathF.Max(enemy.ChillTime, Config.SlowSeconds);
                        break;

                    case DamageKind.Poison:
                        enemy.PoisonDrops = Math.Min(Config.MostPoison, enemy.PoisonDrops + 1);
                        enemy.PoisonTime = Config.PoisonSeconds;
                        enemy.PoisonedBy = heroIndex;
                        break;

                    case DamageKind.Shadow:
                        enemy.WeakenTime = MathF.Max(enemy.WeakenTime, Config.ElementWeakenSeconds);
                        break;

                    default:
                        if (hero.HolyWait > Time) break;
                        hero.HolyWait = Time + HolySeconds;
                        Hero wounded = MostWounded(hero);
                        if (wounded != null) Heal(wounded, wounded.Stats.MaxHealth * Config.HolyHeal, hero);
                        break;
                }
            }
        }

        private void Fester(ref Enemy enemy)
        {
            if (enemy.PoisonTime <= 0f || enemy.Health <= 0f) return;
            enemy.PoisonTime -= StepSeconds;
            Hero hero = Heroes[enemy.PoisonedBy];
            float damage = enemy.PoisonDrops * Config.PoisonDamagePerSecond * hero.Stats.Power * StepSeconds * BossOpenness(enemy);
            hero.DamageDealt += MathF.Min(damage, enemy.Health);
            enemy.Health -= damage;
            if (enemy.PoisonTime <= 0f) enemy.PoisonDrops = 0;
        }

        // Protection

        /// <returns>True if a hit does nothing at all.</returns>
        private bool Blocks(int heroIndex, float damage)
        {
            Hero hero = Heroes[heroIndex];
            if (hero.Stats.BlockChance <= 0f || _gearRandom.Next() >= MathF.Min(hero.Stats.BlockChance, Config.MostBlockChance)) return false;
            hero.DamageBlocked += damage;
            hero.IsAnswering = hero.Has(PowerKind.AnsweringWall);
            Emit(SimEventType.HitBlocked, hero.Position, Vector2.Zero, 0.7f, heroIndex);
            return true;
        }

        private float ShieldFromArmor(Hero hero, float damage, DamageKind kind)
        {
            float share = MathF.Min(hero.Stats.Resistance[kind] + SharedResistance(hero, kind), Config.MostResistance);
            if (share > 0f) damage = Block(hero, damage, 1f - share);
            return _neckGuard > 0f ? Block(_neckGuardian, damage, 1f - _neckGuard) : damage;
        }

        /// <returns>True if a hero steps off a trap in time.</returns>
        private bool EscapesTrap(int heroIndex)
        {
            Hero hero = Heroes[heroIndex];
            if (hero.IsDown || hero.Stats.TrapSense <= 0f || _gearRandom.Next() >= hero.Stats.TrapSense) return false;
            Emit(SimEventType.HitBlocked, hero.Position, Vector2.Zero, 0.7f, heroIndex);
            return true;
        }

        private static float PoolDamageTaken(Hero hero) => MathF.Max(0.25f, 1f - hero.Stats.LightStep);

        // Trinkets on belts

        /// <returns>The bonus as a share, or 0 when the hero wears something else or stands elsewhere.</returns>
        private float TrinketBonus(int heroIndex, TrinketKind kind)
        {
            float bonus = 0f;
            for (int i = 0; i < PartySize; i++)
            {
                Hero hero = Heroes[i];
                float share = i == heroIndex ? 1f : hero.Stats.TrinketShare;
                if (hero.IsDown || share <= 0f) continue;
                if (hero.Trinket != null && hero.Trinket.Kind == kind) bonus += TrinketStrength(i, hero.Trinket, hero.TrinketRank) * share;
                if (hero.SecondTrinket != null && hero.SecondTrinket.Kind == kind) bonus += TrinketStrength(i, hero.SecondTrinket, hero.SecondTrinketRank) * share;
            }

            return bonus;
        }

        /// <summary>How much of a trinket works where its hero stands, with what their belt adds.</summary>
        private float TrinketStrength(int heroIndex, Trinket trinket, int rank)
        {
            HeroStats stats = Heroes[heroIndex].Stats;
            float share = Works(heroIndex, trinket) ? 1f : MathF.Min(1f, stats.TrinketReach);
            if (Heroes[heroIndex].Has(PowerKind.AnyWayBuckle)) share *= Config.AnyWayTrinket;
            return share * (1f + stats.TrinketPower) * trinket.ShareAt(rank);
        }
    }
}

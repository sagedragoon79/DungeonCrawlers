using System;
using System.Numerics;

namespace DungeonCrawlers.Sim
{
    // The reaper that comes for a party that stays too long: a wide swing of its scythe, and a deadly touch.
    public sealed partial class CombatSim
    {
        /// <summary>A little more than it needs to stop in front of a hero, so standing next to it counts.</summary>
        private const float TouchReach = 0.15f;

        /// <summary>A hero who cheated death has this long to get away before the next touch counts.</summary>
        private const float TouchWait = 1.5f;

        private readonly float[] _touchedUntil = new float[PartySize];

        /// <returns>True while it stands still for its scythe.</returns>
        private bool UpdateWarden(ref Enemy warden, Hero target)
        {
            if (Config.WardenTouchKills)
                for (int i = 0; i < PartySize && !IsOver; i++) TouchOfDeath(warden, i);
            if (IsOver) return true;

            warden.ActionTime -= StepSeconds;
            switch (warden.Action)
            {
                case EnemyAction.WindUp:
                    if (warden.ActionTime > 0f) return true;
                    Cleave(warden);
                    warden.Action = EnemyAction.Spent;
                    warden.ActionTime = Config.WardenSpentSeconds;
                    return true;

                case EnemyAction.Spent:
                    if (warden.ActionTime > 0f) return true;
                    warden.Action = EnemyAction.Walk;
                    warden.ActionTime = Config.WardenCleaveWait;
                    return false;

                default:
                    if (warden.ActionTime > 0f || warden.HoldTime > 0f || !IsInReach(warden, target.Position, Config.WardenCleaveRange)) return false;
                    warden.Action = EnemyAction.WindUp;
                    warden.ActionTime = Config.WardenCleaveWarning;
                    // Fixed now, so walking around it is enough.
                    warden.DashDirection = DirectionTo(warden.Position, target.Position);
                    Emit(SimEventType.WardenWarned, warden.Position, warden.DashDirection, Config.WardenCleaveReach, warden.Id);
                    return true;
            }
        }

        private bool IsInReach(in Enemy warden, Vector2 point, float reach) =>
            Vector2.Distance(warden.Position, point) <= reach && Sees(warden.Position, point);

        private void Cleave(in Enemy warden)
        {
            Emit(SimEventType.WardenCleaved, warden.Position, warden.DashDirection, Config.WardenCleaveReach, warden.Id);
            float widest = MathF.Cos(Config.WardenCleaveDegrees * MathF.PI / 360f);
            for (int i = 0; i < PartySize && !IsOver; i++)
            {
                Vector2 place = Heroes[i].Position;
                if (!IsInReach(warden, place, Config.WardenCleaveReach)) continue;
                if (Vector2.Dot(DirectionTo(warden.Position, place), warden.DashDirection) < widest) continue;
                HurtHero(i, Config.WardenCleaveDamage * Config.MarkedDamageScale, HurtBy.WardenScythe, DamageKind.Shadow);
            }
        }

        /// <summary>No armour, shield or taunt helps against it, only what brings back the dead.</summary>
        private void TouchOfDeath(in Enemy warden, int index)
        {
            Hero hero = Heroes[index];
            if (hero.IsDown || hero.LeapTime > 0f || Time < _touchedUntil[index]) return;
            if (!Touches(warden, hero.Position, Config.HeroRadius + TouchReach)) return;
            _touchedUntil[index] = Time + TouchWait;
            Emit(SimEventType.WardenTouched, hero.Position, Vector2.Zero, 1f, index);
            hero.LoseHealth(hero.Health, HurtBy.WardenTouch);
            Fall(index, HurtBy.WardenTouch);
        }
    }
}

using System;
using System.Numerics;

namespace DungeonCrawlers.Sim
{
    // What heroes do who wear all three items of their class. The rules are described in ItemSet. Other sets are in CombatSim.PrestigeSets.cs.
    public sealed partial class CombatSim
    {
        /// <summary>The Barbarian's growing strength is shown once for so many kills.</summary>
        private const int HarvestStep = 5;

        private float _finaleTime;

        private bool WearsSetOf(Hero hero, HeroClass heroClass) => hero.Set?.Group == SetGroup.Class && hero.Class == heroClass;

        private void UpdateSets()
        {
            _finaleTime = MathF.Max(0f, _finaleTime - StepSeconds);
            PassMarks();
            UpdateAftershocks();
            for (int i = 0; i < PartySize; i++)
            {
                Hero hero = Heroes[i];
                if (hero.Set == null) continue;
                if (hero.Set.Prestige != null)
                {
                    UpdatePrestigeSet(i);
                    continue;
                }

                if (hero.HarvestTime > 0f && (hero.HarvestTime -= StepSeconds) <= 0f) hero.Harvest = 0;
                if (hero.IsDown || hero.WastedHealing <= 0f || (hero.GraceWait -= StepSeconds) > 0f) continue;
                hero.GraceWait = Config.GraceSeconds;
                float damage = hero.WastedHealing * Config.GraceDamage;
                hero.WastedHealing = 0f;
                // A burst that hits nobody is not worth showing.
                if (DamageArea(hero.Position, Config.GraceRadius, damage, i) > 0f) ShowSet(i, hero.Position, Config.GraceRadius);
            }
        }

        private void ShowSet(int heroIndex, Vector2 at, float radius) =>
            Emit(SimEventType.SetReleased, at, Vector2.Zero, radius, heroIndex);

        private static bool Every(Hero hero, int attacks) => hero.Attacks % attacks == 0;

        /// <summary>Right after an automatic attack, which has been counted already.</summary>
        /// <param name="at">Where its target was.</param>
        private void ReleaseSetAttack(int heroIndex, Vector2 at)
        {
            Hero hero = Heroes[heroIndex];
            if (hero.Set == null) return;
            HeroStats stats = hero.Stats;
            if (hero.Set.Prestige != null)
            {
                if (Wears(hero, "war-priest") && Every(hero, Config.BellPulses)) After(0.1f, heroIndex, at, Config.BellRadius, stats.Damage * Config.BellDamage);
                return;
            }

            switch (hero.Class)
            {
                case HeroClass.Ranger when Every(hero, Config.QuillAttacks):
                    ShowSet(heroIndex, hero.Position, 1f);
                    for (int shot = 0; shot < Config.Quills; shot++)
                        AddShot(heroIndex, Rotate(DirectionTo(hero.Position, at), (shot + 0.5f) * MathF.PI * 2f / Config.Quills), Config.QuillDamage);
                    break;

                case HeroClass.Wizard when Every(hero, Config.ThreefoldAttacks):
                    // The attack itself is the one in the middle.
                    foreach (float side in new[] { -Config.ThreefoldDegrees, Config.ThreefoldDegrees })
                        AddShot(heroIndex, Rotate(DirectionTo(hero.Position, at), side * MathF.PI / 180f), Config.ThreefoldDamage);
                    ShowSet(heroIndex, hero.Position, 0.8f);
                    break;

                case HeroClass.Druid when Every(hero, Config.WildheartAttacks):
                    ShowSet(heroIndex, at, Config.WildheartRadius);
                    _grid.Query(at, Config.WildheartRadius + MaxEnemyRadius, _nearby);
                    foreach (int i in _nearby)
                    {
                        ref Enemy enemy = ref _enemies[i];
                        if (!Touches(enemy, at, Config.WildheartRadius)) continue;
                        if (enemy.IsBoss) enemy.SlowTime = MathF.Max(enemy.SlowTime, Config.WildheartHold);
                        else enemy.HoldTime = MathF.Max(enemy.HoldTime, Config.WildheartHold);
                    }

                    foreach (Hero ally in Heroes) Heal(ally, ally.Stats.MaxHealth * Config.WildheartHeal, hero);
                    break;

                case HeroClass.Fighter when Every(hero, Config.LineAttacks):
                    float reach = stats.Range + Config.LineReach;
                    Emit(SimEventType.Spin, hero.Position, Vector2.Zero, reach, heroIndex);
                    DamageArea(hero.Position, reach, stats.Damage * Config.LineDamage, heroIndex, Ailments.None, Config.LinePush);
                    break;

                case HeroClass.Shaman when Every(hero, Config.StormAttacks):
                    CallStorm(heroIndex);
                    break;
            }
        }

        /// <param name="from">Left out, it comes from the hero.</param>
        private void AddShot(int heroIndex, Vector2 direction, float share, Vector2? from = null)
        {
            Hero hero = Heroes[heroIndex];
            Vector2 start = from ?? hero.Position;
            Add(ref _projectiles, ref _projectileCount, new Projectile
            {
                Id = _nextId++, HeroIndex = heroIndex, Style = hero.Stats.Shot, Position = start, PreviousPosition = start,
                Velocity = direction * hero.Stats.ProjectileSpeed, Damage = hero.Stats.Damage * share, Life = ProjectileLifetime,
                HitsLeft = hero.Stats.Pierce
            });
        }

        private void CallStorm(int heroIndex)
        {
            Hero hero = Heroes[heroIndex];
            _struck.Clear();
            for (int bolt = 0; bolt < Config.StormBolts; bolt++)
            {
                int target = NearestEnemy(PartyPosition, Config.StormReach, _struck);
                if (target < 0) return;
                _struck.Add(target);
                ShowSet(heroIndex, _enemies[target].Position, 0.6f);
                DamageEnemy(target, hero.Stats.Damage * Config.StormDamage, heroIndex);
            }
        }

        /// <summary>Right after a hero has used the ability on their button.</summary>
        private void ReleaseSetAbility(int heroIndex)
        {
            Hero hero = Heroes[heroIndex];
            if (Wears(hero, HeroRole.Support))
            {
                foreach (Hero ally in Heroes)
                {
                    AddBarrier(ally, ally.Stats.MaxHealth * Config.OpenHandShield, Config.OpenHandShield);
                    ally.SignatureWait = MathF.Max(0f, ally.SignatureWait - Config.OpenHandSeconds);
                }

                ShowSet(heroIndex, hero.Position, 2f);
            }

            if (hero.Set?.Prestige != null) ReleasePrestigeAbility(heroIndex);
            else if (WearsSetOf(hero, HeroClass.Paladin))
            {
                foreach (Hero ally in Heroes)
                    if (!ally.IsDown && ally.GuardTime < Config.DawnSeconds) Guard(ally, hero, Config.DawnSeconds, Config.DawnDamageTaken);
                ShowSet(heroIndex, hero.Position, 2.5f);
            }
            else if (WearsSetOf(hero, HeroClass.Bard))
            {
                _finaleTime = Config.FinaleSeconds;
                foreach (Hero ally in Heroes) ally.AutoWait = 0f;
                ShowSet(heroIndex, hero.Position, 2.5f);
            }
        }

        private void HastenNight(Hero hero)
        {
            if (!WearsSetOf(hero, HeroClass.Rogue) || hero.SignatureWait <= 0f) return;
            hero.SignatureWait = MathF.Max(0f, hero.SignatureWait - Config.NightSeconds);
            if (hero.SignatureWait <= 0f) ShowSet(Array.IndexOf(Heroes, hero), hero.Position, 0.8f);
        }

        private float HarvestDamage(Hero hero) => 1f + Config.HarvestDamage * hero.Harvest;

        /// <summary>Kills are not counted for one hero, so whatever falls close to the Barbarian is part of the harvest.</summary>
        private void HarvestSouls(in Enemy dead)
        {
            for (int i = 0; i < PartySize; i++)
            {
                Hero hero = Heroes[i];
                if (hero.IsDown) continue;
                CountSetKill(i, dead);
                if (hero.Set?.Group != SetGroup.Class) continue;
                if (hero.Class == HeroClass.Barbarian && Vector2.Distance(dead.Position, hero.Position) <= Config.HarvestReach)
                {
                    hero.Harvest = Math.Min(hero.Harvest + 1, Config.HarvestKills);
                    hero.HarvestTime = Config.HarvestSeconds;
                    if (hero.Harvest < Config.HarvestKills && hero.Harvest % HarvestStep == 0) ShowSet(i, hero.Position, 0.8f);
                }
                else if (hero.Class == HeroClass.Warlock && dead.WasCursed && ++hero.SoulsBound >= Config.SoulsForServant)
                {
                    hero.SoulsBound = 0;
                    int servants = 0;
                    foreach (Companion companion in _companions)
                        if (companion.IsRaised && companion.HeroIndex == i) servants++;
                    if (servants >= Config.MostServants) continue;
                    Vector2 position = ClampToRoom(dead.Position, CompanionRadius);
                    Array.Resize(ref _companions, _companions.Length + 1);
                    _companions[_companions.Length - 1] = new Companion
                    {
                        Type = CompanionType.Skeleton, HeroIndex = i, Position = position, PreviousPosition = position,
                        IsRaised = true, IsBound = true, Life = Config.ServantSeconds
                    };
                    ShowSet(i, position, 1f);
                }
            }
        }
    }
}

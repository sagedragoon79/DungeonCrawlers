using System;
using System.Collections.Generic;
using System.Numerics;

namespace DungeonCrawlers.Sim
{
    // Runes in weapons, the stones bosses leave behind, and trinkets that depend on a hero's place.
    public sealed partial class CombatSim
    {
        /// <summary>An echo follows this soon after the attack it repeats.</summary>
        private const float EchoSeconds = 0.15f;

        private readonly List<Rune> _runeStones = new List<Rune>();

        /// <summary>Separate, so rune stones do not change which enemies come.</summary>
        private readonly SimRandom _runeRandom;

        /// <summary>Stones found in this run, in order. The party keeps them whether it wins or loses.</summary>
        public IReadOnlyList<Rune> RuneStones => _runeStones;

        /// <summary>Where a standing hero is in the formation. In a Snake the others close up when someone falls.</summary>
        public PartyPlace PlaceOf(int heroIndex)
        {
            if (Formation != Formation.Snake) return Trinket.PlaceOf(Config, Formation, heroIndex, PartySize);
            int standing = 0;
            foreach (Hero hero in Heroes)
                if (!hero.IsDown) standing++;
            return Trinket.PlaceOf(Config, Formation, PlaceInLine(heroIndex), standing);
        }

        /// <summary>True while a hero stands where their trinket works.</summary>
        public bool TrinketWorks(int heroIndex)
        {
            Hero hero = Heroes[heroIndex];
            Trinket trinket = hero.Trinket;
            return trinket != null && !hero.IsDown && (trinket.Only == null || trinket.Only == Formation) && PlaceOf(heroIndex) == trinket.Place;
        }

        /// <returns>The bonus as a share, or 0 when the hero wears something else or stands elsewhere.</returns>
        private float TrinketBonus(int heroIndex, TrinketKind kind)
        {
            Hero hero = Heroes[heroIndex];
            return hero.Trinket != null && hero.Trinket.Kind == kind && TrinketWorks(heroIndex) ? hero.Trinket.ShareAt(hero.TrinketRank) : 0f;
        }

        private void FindRuneStones(Rune first, int count, Vector2 position)
        {
            _runeStones.Add(first);
            // The rest can be from any of the five dungeons. Only the Gravewarden has its own.
            for (int i = 1; i < count; i++) _runeStones.Add(Rune.OfBoss(Dungeon.All[(int)(_runeRandom.Next() * Dungeon.All.Count)]));
            Emit(SimEventType.RuneFound, position, Vector2.Zero, 1.5f, (int)first.Kind);
        }

        private void RechargeRunes(Hero hero)
        {
            foreach (WeaponRune rune in hero.Runes) rune.Wait = MathF.Max(0f, rune.Wait - StepSeconds);
        }

        /// <summary>Sets off every rune that is ready, right after an automatic attack.</summary>
        /// <param name="target">Index of the enemy that was attacked, who may be dead by now.</param>
        /// <param name="at">Where that enemy was when the attack began.</param>
        private void ReleaseRunes(int heroIndex, int target, Vector2 at)
        {
            Hero hero = Heroes[heroIndex];
            foreach (WeaponRune rune in hero.Runes)
            {
                if (rune.Wait > 0f || !Release(rune.Rune.Kind, heroIndex, target, at)) continue;
                rune.Wait = rune.Rune.SecondsAt(rune.Rank);
            }
        }

        /// <returns>False if there was nothing to do, so the rune is not wasted.</returns>
        private bool Release(RuneKind kind, int heroIndex, int target, Vector2 at)
        {
            Hero hero = Heroes[heroIndex];
            float power = hero.Stats.Power;
            float radius = Config.RuneRadius;
            switch (kind)
            {
                case RuneKind.Bone:
                    DamageArea(at, radius, Config.RuneBoneDamage * power, heroIndex);
                    break;

                case RuneKind.Webs:
                    _grid.Query(at, radius + MaxEnemyRadius, _nearby);
                    foreach (int i in _nearby)
                    {
                        ref Enemy enemy = ref _enemies[i];
                        if (enemy.Health <= 0f || !Touches(enemy, at, radius)) continue;
                        if (enemy.IsBoss) enemy.SlowTime = MathF.Max(enemy.SlowTime, Config.RuneWebSeconds);
                        else enemy.HoldTime = MathF.Max(enemy.HoldTime, Config.RuneWebSeconds);
                    }

                    break;

                case RuneKind.Embers:
                    DamageArea(at, radius, Config.RuneEmberDamage * power, heroIndex, Ailments.Burn);
                    break;

                case RuneKind.Leeches:
                    Hero wounded = MostWounded(hero);
                    if (Heal(wounded, wounded.Stats.MaxHealth * Config.RuneLeechHeal, hero) <= 0f) return false;
                    Emit(SimEventType.RuneReleased, wounded.Position, Vector2.Zero, 0.9f, (int)kind);
                    return true;

                case RuneKind.Echoes:
                    hero.Cooldown = MathF.Min(hero.Cooldown, EchoSeconds);
                    radius = 0.7f;
                    break;

                default:
                    if (_enemies[target].Health <= 0f) return false;
                    bool isWeak = _enemies[target].Health < _enemies[target].MaxHealth * Config.RuneReapBelow;
                    DamageEnemy(target, Config.RuneReapDamage * power * (isWeak ? Config.RuneReapWeak : 1f), heroIndex);
                    radius = 0.8f;
                    break;
            }

            Emit(SimEventType.RuneReleased, at, Vector2.Zero, radius, (int)kind);
            return true;
        }
    }
}

using System;
using System.Collections.Generic;
using System.Numerics;

namespace DungeonCrawlers.Sim
{
    // Team techniques: how two heroes learn one, and what each of them does.
    public sealed partial class CombatSim
    {
        /// <summary>A Dawn Aegis waits until the party has lost this much health.</summary>
        private const float AegisBelow = 0.75f;
        private const float StampedeStep = 1.5f;
        private const float WhirlwindSpeed = 5f;

        private readonly List<TeamTechnique> _techniques = new List<TeamTechnique>();

        /// <summary>Separate, so techniques do not change which enemies come.</summary>
        private readonly SimRandom _techniqueRandom;

        /// <summary>Learned in this run, in order.</summary>
        public IReadOnlyList<TeamTechnique> Techniques => _techniques;

        /// <summary>Teaches a technique right away.</summary>
        /// <returns>False if it is known already or this party cannot use it.</returns>
        public bool Learn(Technique technique)
        {
            if (Knows(technique)) return false;
            BestPair(technique, out int first, out int second);
            if (first < 0) return false;
            _techniques.Add(new TeamTechnique(technique, first, second, Time));
            return true;
        }

        /// <summary>How far a hero of the right class has come with an upgrade. The best one counts.</summary>
        public int LevelOf(Upgrade upgrade)
        {
            int best = 0;
            foreach (Hero hero in Heroes) best = Math.Max(best, LevelOf(hero, upgrade));
            return best;
        }

        private static int LevelOf(Hero hero, Upgrade upgrade) => hero.Upgrades.TryGetValue(upgrade, out int level) ? level : 0;

        private bool Knows(Technique technique)
        {
            foreach (TeamTechnique known in _techniques)
                if (known.Technique == technique) return true;
            return false;
        }

        /// <summary>The two heroes who are closest to learning a technique, or -1 if the party lacks a class.</summary>
        private void BestPair(Technique technique, out int first, out int second)
        {
            first = Best(technique.First);
            second = Best(technique.Second);
            if (first < 0 || second < 0) first = second = -1;
        }

        private int Best(Upgrade upgrade)
        {
            int best = -1;
            for (int i = 0; i < PartySize; i++)
                if (Heroes[i].Class == upgrade.Class && (best < 0 || LevelOf(Heroes[i], upgrade) > LevelOf(Heroes[best], upgrade)))
                    best = i;
            return best;
        }

        private void LearnFrom(Upgrade upgrade)
        {
            Technique technique = Technique.With(upgrade);
            if (technique != null && LevelOf(technique.First) >= Technique.Mastery && LevelOf(technique.Second) >= Technique.Mastery)
                Learn(technique);
        }

        /// <summary>
        /// Once a technique is begun, one of the cards always leads to it. Without this, luck would decide
        /// whether a run ever sees one. The technique the party has put the most into goes first.
        /// </summary>
        /// <returns>The place of that card, or -1 if there is none.</returns>
        private int OfferTechniqueCard()
        {
            Technique closest = null;
            float most = 0f;
            foreach (Technique technique in Technique.All)
            {
                BestPair(technique, out int a, out int b);
                if (a < 0 || Knows(technique)) continue;
                int levels = LevelOf(Heroes[a], technique.First) + LevelOf(Heroes[b], technique.Second);
                if (levels < 2) continue;
                // The fraction only breaks ties.
                float score = levels + _techniqueRandom.Next() * 0.5f;
                if (score <= most) continue;
                most = score;
                closest = technique;
            }

            if (closest == null) return -1;
            BestPair(closest, out int first, out int second);
            bool firstDone = LevelOf(Heroes[first], closest.First) >= Upgrade.MaxLevel;
            bool secondDone = LevelOf(Heroes[second], closest.Second) >= Upgrade.MaxLevel;
            bool wantsFirst = secondDone || !firstDone && _techniqueRandom.Next() < 0.5f;
            int hero = wantsFirst ? first : second;
            Upgrade upgrade = wantsFirst ? closest.First : closest.Second;
            int place = _choices.FindIndex(c => c.HeroIndex == hero && c.Upgrade == upgrade);
            if (place >= 0) return place;
            place = (int)(_techniqueRandom.Next() * _choices.Count);
            _choices[place] = new UpgradeChoice(hero, upgrade, LevelOf(Heroes[hero], upgrade) + 1);
            return place;
        }

        private void UpdateTechniques()
        {
            for (int i = 0; i < _techniques.Count; i++)
            {
                TeamTechnique team = _techniques[i];
                bool standing = !Heroes[team.First].IsDown && !Heroes[team.Second].IsDown;
                if (!team.IsActive)
                {
                    team.Wait = MathF.Max(0f, team.Wait - StepSeconds);
                    if (team.Wait > 0f || !standing || !Aim(team)) continue;
                    team.BeatsLeft = team.Technique.Beats;
                    team.NextBeat = 0f;
                    team.Total = 0f;
                    Emit(SimEventType.TechniqueStarted, team.Position, team.Direction, team.Technique.Radius, i);
                }

                // A technique needs both heroes from start to finish.
                if (!standing) team.BeatsLeft = 0;
                else if ((team.NextBeat -= StepSeconds) <= 0f)
                {
                    team.NextBeat += team.Technique.BeatSeconds;
                    Beat(team, i);
                    team.BeatsLeft--;
                }

                if (team.IsActive) continue;
                team.Wait = team.Technique.Cooldown;
                Emit(SimEventType.TechniqueEnded, PartyPosition, Vector2.Zero, 0f, i);
            }
        }

        /// <returns>False if there is nothing to use the technique on yet.</returns>
        private bool Aim(TeamTechnique team)
        {
            Technique technique = team.Technique;
            team.Position = PartyPosition;
            team.Direction = Vector2.Zero;
            Vector2 crowd;
            switch (technique.Kind)
            {
                case TechniqueKind.DawnAegis:
                    return PartyHealth < AegisBelow;

                case TechniqueKind.Sunlance:
                    if (FindCrowd(PartyPosition, technique.Reach, technique.Radius * 2f, out crowd) == 0) return false;
                    team.Direction = DirectionTo(PartyPosition, crowd) * technique.Reach;
                    return true;

                case TechniqueKind.Stampede:
                    if (FindCrowd(PartyPosition, technique.Reach, technique.Radius, out crowd) == 0) return false;
                    team.Direction = DirectionTo(PartyPosition, crowd);
                    // The beasts come from behind the party.
                    team.Position = PartyPosition - team.Direction * (StampedeStep * 2f);
                    return true;

                case TechniqueKind.BlightedGrove:
                    if (FindCrowd(PartyPosition, technique.Reach, technique.Radius, out crowd) == 0) return false;
                    team.Position = crowd;
                    return true;

                default:
                    return NearestEnemy(PartyPosition, technique.Reach) >= 0;
            }
        }

        /// <summary>One step of a technique. The two heroes share the credit for its damage.</summary>
        private void Beat(TeamTechnique team, int index)
        {
            Hero first = Heroes[team.First], second = Heroes[team.Second];
            float before = first.DamageDealt;
            float healed = Act(team, index, (first.Stats.Power + second.Stats.Power) * 0.5f);
            float dealt = first.DamageDealt - before;
            first.DamageDealt -= dealt * 0.5f;
            second.DamageDealt += dealt * 0.5f;
            CountFor(team, dealt + healed);
        }

        private static void CountFor(TeamTechnique team, float amount)
        {
            team.Total += amount;
            team.RunTotal += amount;
        }

        /// <returns>The health restored by a technique that is there to heal.</returns>
        private float Act(TeamTechnique team, int index, float power)
        {
            Technique technique = team.Technique;
            float damage = technique.Damage * power, radius = technique.Radius;
            int beat = technique.Beats - team.BeatsLeft;
            // From the first beat to the last, a wave grows to its full size.
            float wave = radius * (beat + 1f) / technique.Beats;
            switch (technique.Kind)
            {
                case TechniqueKind.MeteorVolley:
                    int struck = RandomEnemy(technique.Reach);
                    if (struck >= 0) Blast(team, index, _enemies[struck].Position, radius, damage, Ailments.Burn);
                    return 0f;

                case TechniqueKind.SunfireBlade:
                    Blast(team, index, PartyPosition, wave, damage, Ailments.Burn, 0.4f);
                    return 0f;

                case TechniqueKind.DawnAegis:
                    Emit(SimEventType.TechniqueHit, PartyPosition, Vector2.Zero, 2f, index);
                    float healed = 0f;
                    foreach (Hero hero in Heroes) healed += Heal(hero, technique.Heal * power, Heroes[team.First]);
                    return healed;

                case TechniqueKind.Sunlance:
                    Emit(SimEventType.TechniqueHit, PartyPosition, team.Direction, radius, index);
                    DamageLine(PartyPosition, team.Direction, radius, damage, team.First);
                    return 0f;

                case TechniqueKind.BlessedBarrage:
                    Blast(team, index, PartyPosition, radius, damage, Ailments.Mark);
                    return 0f;

                case TechniqueKind.Judgement:
                    int judged = StrongestEnemy(technique.Reach);
                    if (judged >= 0) Blast(team, index, _enemies[judged].Position, radius, damage);
                    return 0f;

                case TechniqueKind.DaggerDance:
                    Blast(team, index, PartyPosition, radius, damage);
                    return 0f;

                case TechniqueKind.KissOfDeath:
                    int doomed = StrongestEnemy(technique.Reach);
                    if (doomed < 0) return 0f;
                    // Everyone nearby is cursed first, so the blow can set off a chain of bursts.
                    Blast(team, index, _enemies[doomed].Position, radius, damage * 0.1f, Ailments.Curse);
                    DamageEnemy(doomed, damage, team.First);
                    return 0f;

                case TechniqueKind.FuneralSong:
                    Blast(team, index, PartyPosition, wave, damage, Ailments.Curse | Ailments.Slow);
                    return 0f;

                case TechniqueKind.Stampede:
                    Blast(team, index, team.Position, radius, damage, Ailments.Slow, 0.3f);
                    team.Position += team.Direction * StampedeStep;
                    return 0f;

                case TechniqueKind.Thornwall:
                    Blast(team, index, team.Position, radius, damage, Ailments.Hold);
                    return 0f;

                case TechniqueKind.Whirlwind:
                    int prey = NearestEnemy(team.Position, technique.Reach);
                    if (prey >= 0)
                        team.Position = MoveTowards(team.Position, _enemies[prey].Position, WhirlwindSpeed * technique.BeatSeconds);
                    Blast(team, index, team.Position, radius, damage, Ailments.None, -0.35f);
                    return 0f;

                case TechniqueKind.ThousandCuts:
                    int cut = RandomEnemy(technique.Reach);
                    if (cut < 0) return 0f;
                    Vector2 to = _enemies[cut].Position;
                    Emit(SimEventType.TechniqueHit, team.Position, to - team.Position, 0f, index);
                    DamageEnemy(cut, damage, team.First);
                    team.Position = to;
                    return 0f;

                case TechniqueKind.WarDrums:
                    Blast(team, index, PartyPosition, radius, damage, Ailments.Hold, 1.2f);
                    return 0f;

                default:
                    float drained = Blast(team, index, team.Position, radius, damage, Ailments.Hold | Ailments.Curse);
                    foreach (Hero hero in Heroes) Heal(hero, drained * technique.Heal, Heroes[team.First]);
                    return 0f;
            }
        }

        private float Blast(TeamTechnique team, int index, Vector2 centre, float radius, float damage,
            Ailments ailments = Ailments.None, float push = 0f)
        {
            Emit(SimEventType.TechniqueHit, centre, Vector2.Zero, radius, index);
            return DamageArea(centre, radius, damage, team.First, ailments, push);
        }

        /// <summary>Hurts everything along a line, up to a distance on either side of it.</summary>
        private void DamageLine(Vector2 from, Vector2 along, float halfWidth, float damage, int heroIndex)
        {
            float length = along.Length();
            Vector2 direction = along / length;
            _grid.Query(from + along * 0.5f, length * 0.5f + halfWidth + MaxEnemyRadius, _inArea);
            foreach (int i in _inArea)
            {
                Vector2 offset = _enemies[i].Position - from;
                float distance = Math.Clamp(Vector2.Dot(offset, direction), 0f, length);
                if (Touches(_enemies[i], from + direction * distance, halfWidth)) DamageEnemy(i, damage, heroIndex);
            }
        }

        /// <summary>An index, or -1 if no enemy is within reach of the party.</summary>
        private int RandomEnemy(float reach)
        {
            int found = -1, seen = 0;
            _grid.Query(PartyPosition, reach + MaxEnemyRadius, _nearby);
            foreach (int i in _nearby)
            {
                if (_enemies[i].Health <= 0f || !Touches(_enemies[i], PartyPosition, reach)) continue;
                seen++;
                if (_techniqueRandom.Next() * seen < 1f) found = i;
            }

            return found;
        }

        /// <summary>The enemy with the most health left within reach of the party, or -1.</summary>
        private int StrongestEnemy(float reach)
        {
            int strongest = -1;
            _grid.Query(PartyPosition, reach + MaxEnemyRadius, _nearby);
            foreach (int i in _nearby)
            {
                if (_enemies[i].Health <= 0f || !Touches(_enemies[i], PartyPosition, reach)) continue;
                if (strongest < 0 || _enemies[i].Health > _enemies[strongest].Health) strongest = i;
            }

            return strongest;
        }

        /// <returns>The damage that still gets through while a Dawn Aegis lasts.</returns>
        private float ShieldFromAegis(float damage)
        {
            foreach (TeamTechnique team in _techniques)
            {
                if (!team.IsActive || team.Technique.Kind != TechniqueKind.DawnAegis) continue;
                CountFor(team, damage * (1f - Config.AegisDamageTaken));
                return Block(Heroes[team.Second], damage, Config.AegisDamageTaken);
            }

            return damage;
        }
    }
}

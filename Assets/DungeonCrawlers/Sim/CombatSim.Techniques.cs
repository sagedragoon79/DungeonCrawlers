using System;
using System.Collections.Generic;
using System.Numerics;

namespace DungeonCrawlers.Sim
{
    // Team techniques: how two heroes learn one, and what each of them does.
    public sealed partial class CombatSim
    {
        /// <summary>A shelter waits until the party has less than this share of its health, like the heroes' own healing.</summary>
        private const float ShelterBelow = 0.85f;
        private const float ChargeStep = 1.5f;
        private const float ChaseSpeed = 5f;

        /// <summary>Further than across any room, so a ricochet always finds a wall.</summary>
        private const float WallReach = 60f;

        /// <summary>A ricochet looks for enemies this close to the party.</summary>
        private const float RicochetReach = 16f;

        /// <summary>Walls further away than this are off the screen, so it takes them only if there are no others.</summary>
        private const float WallInSight = 9f;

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
            foreach (Technique technique in Technique.With(upgrade))
                if (LevelOf(technique.First) >= Technique.Mastery && LevelOf(technique.Second) >= Technique.Mastery)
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
            switch (technique.Shape)
            {
                case TechniqueShape.Shelter:
                    return PartyHealth < ShelterBelow;

                case TechniqueShape.Beam:
                case TechniqueShape.Spin:
                    if (FindCrowd(PartyPosition, technique.Reach, technique.Radius * 2f, out crowd) == 0) return false;
                    team.Direction = DirectionTo(PartyPosition, crowd) * technique.Reach;
                    return true;

                case TechniqueShape.Star:
                    team.Direction = Vector2.UnitX * technique.Reach;
                    return NearestEnemy(PartyPosition, technique.Reach) >= 0;

                case TechniqueShape.Charge:
                    if (FindCrowd(PartyPosition, technique.Reach, technique.Radius, out crowd) == 0) return false;
                    team.Direction = DirectionTo(PartyPosition, crowd);
                    // They come from behind the party.
                    team.Position = PartyPosition - team.Direction * (ChargeStep * 2f);
                    return true;

                case TechniqueShape.Crowd:
                    if (FindCrowd(PartyPosition, technique.Reach, technique.Radius, out crowd) == 0) return false;
                    team.Position = crowd;
                    return true;

                case TechniqueShape.Ricochet:
                    team.Struck.Clear();
                    Array.Clear(team.Ways, 0, team.Ways.Length);
                    for (int i = 0; i < team.Shots.Length; i++) team.Shots[i] = PartyPosition;
                    return NearestEnemy(PartyPosition, technique.Reach) >= 0;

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
            Technique technique = team.Technique;
            if (technique.Heal > 0f && technique.Shape != TechniqueShape.Shelter)
                foreach (Hero hero in Heroes) Heal(hero, dealt * technique.Heal, first);
            first.DamageDealt -= dealt * 0.5f;
            second.DamageDealt += dealt * 0.5f;
            CountFor(team, dealt + healed);
        }

        private static void CountFor(TeamTechnique team, float amount)
        {
            team.Total += amount;
            team.RunTotal += amount;
        }

        /// <returns>The health restored by a shelter. All others count by their damage.</returns>
        private float Act(TeamTechnique team, int index, float power)
        {
            Technique technique = team.Technique;
            float damage = technique.Damage * power, radius = technique.Radius;
            int beat = technique.Beats - team.BeatsLeft;
            int target;
            switch (technique.Shape)
            {
                case TechniqueShape.Rain:
                    target = RandomEnemy(technique.Reach);
                    if (target >= 0) Blast(team, index, _enemies[target].Position, radius, damage);
                    return 0f;

                case TechniqueShape.Wave:
                    // From the first beat to the last, it grows to its full size.
                    Blast(team, index, PartyPosition, radius * (beat + 1f) / technique.Beats, damage);
                    return 0f;

                case TechniqueShape.Field:
                    Blast(team, index, PartyPosition, radius, damage);
                    return 0f;

                case TechniqueShape.Ground:
                case TechniqueShape.Crowd:
                    Blast(team, index, team.Position, radius, damage);
                    return 0f;

                case TechniqueShape.Beam:
                    Line(team, index, PartyPosition, team.Direction, damage);
                    return 0f;

                case TechniqueShape.Star:
                    float turned = 1f / Technique.Rays * beat / technique.Beats;
                    for (int i = 0; i < Technique.Rays; i++)
                        Line(team, index, PartyPosition, Turn(team.Direction, turned + (float)i / Technique.Rays), damage);
                    return 0f;

                case TechniqueShape.Spin:
                    Line(team, index, PartyPosition, Turn(team.Direction, (float)beat / technique.Beats), damage);
                    return 0f;

                case TechniqueShape.Smite:
                    target = StrongestEnemy(technique.Reach);
                    if (target >= 0) Blast(team, index, _enemies[target].Position, radius, damage);
                    return 0f;

                case TechniqueShape.Execute:
                    target = StrongestEnemy(technique.Reach);
                    if (target < 0) return 0f;
                    // Everyone nearby is hit first, so the great blow can set off a chain of curses.
                    Blast(team, index, _enemies[target].Position, radius, damage * 0.1f);
                    DamageEnemy(target, damage, team.First);
                    return 0f;

                case TechniqueShape.Charge:
                    // It comes out of a wall behind the party, but does not go on through one.
                    if (Sees(PartyPosition, team.Position) && !IsOutside(team.Position)) Blast(team, index, team.Position, radius, damage);
                    team.Position += team.Direction * ChargeStep;
                    return 0f;

                case TechniqueShape.Chase:
                    target = NearestEnemy(team.Position, technique.Reach);
                    if (target >= 0)
                        team.Position = MoveTowards(team.Position, _enemies[target].Position, ChaseSpeed * technique.BeatSeconds);
                    Blast(team, index, team.Position, radius, damage);
                    return 0f;

                case TechniqueShape.Cuts:
                    target = RandomEnemy(technique.Reach);
                    if (target < 0) return 0f;
                    Vector2 to = _enemies[target].Position;
                    Emit(SimEventType.TechniqueHit, team.Position, to - team.Position, 0f, index);
                    Afflict(ref _enemies[target], technique.Ailments, team.First);
                    DamageEnemy(target, damage, team.First);
                    team.Position = to;
                    return 0f;

                case TechniqueShape.Ricochet:
                    for (int i = 0; i < team.Shots.Length; i++) Bounce(team, index, i, damage * (1f + technique.Growth * beat));
                    return 0f;

                default:
                    if (damage > 0f) Blast(team, index, PartyPosition, radius, damage);
                    else Emit(SimEventType.TechniqueHit, PartyPosition, Vector2.Zero, 2f, index);
                    float healed = 0f;
                    foreach (Hero hero in Heroes) healed += Heal(hero, technique.Heal * power, Heroes[team.First]);
                    return healed;
            }
        }

        private void Blast(TeamTechnique team, int index, Vector2 centre, float radius, float damage)
        {
            Emit(SimEventType.TechniqueHit, centre, Vector2.Zero, radius, index);
            DamageArea(centre, radius, damage, team.First, team.Technique.Ailments, team.Technique.Push);
        }

        /// <summary>
        /// One flight of a ricochet: through every enemy in its way to the next wall, and off it at an angle.
        /// </summary>
        private void Bounce(TeamTechnique team, int index, int shot, float damage)
        {
            Vector2 from = team.Shots[shot], way = team.Ways[shot];
            _grid.Query(PartyPosition, RicochetReach + MaxEnemyRadius, _nearby);
            // From a wall it goes on at about the angle it came in. If it would hit nobody that way, any other will do.
            Vector2 to = from;
            bool finds = way != Vector2.Zero && FindFlight(team, from, way, 0.1f, ref to);
            if (!finds) FindFlight(team, from, way == Vector2.Zero ? Vector2.UnitX : way, 0.5f, ref to);
            Vector2 along = to - from;
            if (along.LengthSquared() < 0.01f) return;
            Line(team, index, from, along, damage);
            foreach (int i in _nearby)
                if (IsInLine(_enemies[i], from, along, team.Technique.Radius)) team.Struck.Add(_enemies[i].Id);
            team.Shots[shot] = to;
            team.Ways[shot] = Mirror(to, Vector2.Normalize(along));
        }

        /// <summary>Looks for the wall to fly to, so that as many enemies as possible are in the way.</summary>
        /// <param name="spread">How far it may turn to either side. 0.5 is all the way round.</param>
        /// <param name="to">Stays as it is if no wall can be found.</param>
        /// <returns>True if an enemy is in the way.</returns>
        private bool FindFlight(TeamTechnique team, Vector2 from, Vector2 way, float spread, ref Vector2 to)
        {
            const float step = 0.025f;
            float best = -1f;
            bool finds = false;
            for (float turn = 0f; turn <= spread; turn += step)
            for (int side = -1; side <= 1; side += 2)
            {
                if (!FindWall(from, Turn(way, turn * side), out Vector2 wall)) continue;
                // The straightest way wins if nobody is there.
                float score = 0.5f - turn;
                bool hits = false;
                bool isPoor = Vector2.Distance(wall, PartyPosition) > WallInSight || Slides(from, wall);
                foreach (int i in _nearby)
                {
                    ref Enemy enemy = ref _enemies[i];
                    if (enemy.Health <= 0f || !IsInLine(enemy, from, wall - from, team.Technique.Radius)) continue;
                    score += team.Struck.Contains(enemy.Id) ? 0.5f : 2f;
                    hits = true;
                }

                if (isPoor) score *= 0.01f;
                if (score <= best) continue;
                best = score;
                to = wall;
                finds = hits && !isPoor;
            }

            return finds;
        }

        /// <summary>True for a flight that would hug a wall for half of its way or more, which does not look like a bounce.</summary>
        private bool Slides(Vector2 from, Vector2 to)
        {
            const int points = 8;
            const float gap = 0.6f;
            Vector2 way = DirectionTo(from, to), side = new Vector2(-way.Y, way.X) * gap;
            int close = 0;
            for (int i = 1; i <= points; i++)
            {
                Vector2 at = Vector2.Lerp(from, to, i / (points + 1f));
                if (IsOutside(at + side) || IsOutside(at - side)) close++;
            }

            return close * 2 >= points;
        }

        private static bool IsInLine(in Enemy enemy, Vector2 from, Vector2 along, float radius)
        {
            float part = Math.Clamp(Vector2.Dot(enemy.Position - from, along) / along.LengthSquared(), 0f, 1f);
            float reach = radius + enemy.Radius;
            return Vector2.DistanceSquared(enemy.Position, from + along * part) <= reach * reach;
        }

        /// <summary>The way on from a wall, as light goes on from a mirror.</summary>
        private Vector2 Mirror(Vector2 at, Vector2 way)
        {
            const float step = 0.2f;
            bool stopsX = IsOutside(at + new Vector2(way.X * step, 0f)), stopsY = IsOutside(at + new Vector2(0f, way.Y * step));
            // The tip of a corner sends it straight back.
            if (!stopsX && !stopsY) return -way;
            return new Vector2(stopsX ? -way.X : way.X, stopsY ? -way.Y : way.Y);
        }

        /// <returns>False if there is no wall that way, or it is too far from the party to see.</returns>
        private bool FindWall(Vector2 from, Vector2 direction, out Vector2 at)
        {
            const float step = 0.1f;
            at = from;
            while (Vector2.DistanceSquared(at, PartyPosition) <= WallReach * WallReach)
            {
                Vector2 next = at + direction * step;
                if (IsOutside(next)) return Vector2.DistanceSquared(at, from) > 0.25f;
                at = next;
            }

            return false;
        }

        /// <summary>Hits everything along a line, up to the technique's radius on either side.</summary>
        private void Line(TeamTechnique team, int index, Vector2 from, Vector2 along, float damage)
        {
            Technique technique = team.Technique;
            along = UpToWall(from, along);
            Emit(SimEventType.TechniqueHit, from, along, technique.Radius, index);
            float length = along.Length();
            Vector2 direction = along / length;
            _grid.Query(from + along * 0.5f, length * 0.5f + technique.Radius + MaxEnemyRadius, _inArea);
            foreach (int i in _inArea)
            {
                ref Enemy enemy = ref _enemies[i];
                float distance = Math.Clamp(Vector2.Dot(enemy.Position - from, direction), 0f, length);
                if (enemy.Health <= 0f || !Touches(enemy, from + direction * distance, technique.Radius)) continue;
                Afflict(ref enemy, technique.Ailments, team.First);
                if (technique.Push != 0f) Push(ref enemy, from, technique.Push);
                DamageEnemy(i, damage, team.First);
            }
        }

        /// <summary>As much of a line as there is before the first wall.</summary>
        private Vector2 UpToWall(Vector2 from, Vector2 along)
        {
            const float step = 0.1f;
            float length = along.Length();
            for (float distance = step; distance < length; distance += step)
                if (IsOutside(from + along * (distance / length)) || !Sees(from, from + along * (distance / length))) return along * (MathF.Max(step, distance - step) / length);
            return along;
        }

        /// <param name="rounds">1 is all the way round.</param>
        private static Vector2 Turn(Vector2 direction, float rounds) =>
            Vector2.Transform(direction, Matrix3x2.CreateRotation(rounds * MathF.PI * 2f));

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

        /// <returns>The damage that still gets through while a shield lasts.</returns>
        private float ShieldFromAegis(float damage)
        {
            foreach (TeamTechnique team in _techniques)
            {
                if (!team.IsActive || !team.Technique.Shields) continue;
                CountFor(team, damage * (1f - Config.AegisDamageTaken));
                return Block(Heroes[team.Second], damage, Config.AegisDamageTaken);
            }

            return damage;
        }
    }
}

using System;
using DungeonCrawlers.Sim;
using UnityEngine;

namespace DungeonCrawlers.Game
{
    // How a boss looks while it is dazed, shielded, under the floor or in the second part of its fight.
    public sealed partial class CombatView
    {
        /// <summary>For this long before it hatches, an egg flickers.</summary>
        private const float HatchingSeconds = 1.8f;

        /// <summary>Between two pieces of what surrounds a boss.</summary>
        private const float BossAuraSeconds = 0.12f;

        /// <summary>The shield is this much wider than the boss.</summary>
        private const float ShieldSize = 1.55f;

        private static readonly Color SoulBlue = new Color(0.45f, 0.95f, 1f);

        private SpriteRenderer _bossShield;
        private float _nextBossAura;
        private int _bossAuraTurn;

        private static bool IsUnderground(CombatSim sim) => sim.BossAction == BossAction.Dive || sim.BossAction == BossAction.Surface;

        /// <returns>False if the event is about something else.</returns>
        private bool ReadBossEvent(CombatSim sim, in SimEvent simEvent)
        {
            Vector2 position = simEvent.Position.ToUnity();
            switch (simEvent.Type)
            {
                case SimEventType.BossChanged:
                    Wave(position, Danger, 0.9f, simEvent.Radius, 6f);
                    Wave(position, Danger, 0.6f, simEvent.Radius, 3.5f);
                    AddSlam(position, 2.5f, Danger);
                    return true;

                case SimEventType.BossShot:
                    AddBossShot(sim, position, simEvent.Direction.ToUnity(), simEvent.Radius);
                    return true;

                case SimEventType.BossCharged:
                    Fill(Fx.Burst(Element.Dust), position, simEvent.Radius, 4, 0.45f, 0.05f);
                    return true;

                case SimEventType.BossSummoned:
                    Wave(position, SummonPurple, 0.6f, simEvent.Radius, simEvent.Radius * 3f);
                    Circle(Fx.ShadowFlame, position, 8, simEvent.Radius * 1.5f, 0.6f, 0.15f);
                    return true;

                case SimEventType.BossDazed:
                    Vector2 front = position + simEvent.Direction.ToUnity() * simEvent.Radius;
                    Play(Fx.Burst(Element.Dust), front, 0.5f);
                    Spray(Fx.StoneShard, front, 8, 4f, 0.6f);
                    return true;

                case SimEventType.BossDived:
                    Fill(Fx.Burst(Element.Nature), position, simEvent.Radius * 1.3f, 6, 0.5f, 0.1f);
                    Spray(Fx.Leaf, position, 10, 4f, 0.6f);
                    return true;

                case SimEventType.BossSurfaced:
                    Wave(position, Poison, 0.5f, simEvent.Radius * 0.5f, simEvent.Radius);
                    Spray(Fx.Leaf, position, 12, 6f, 0.7f);
                    return true;

                case SimEventType.BossShrieked:
                    for (int i = 1; i <= 3; i++) Wave(position, Faded(Color.white, 0.6f), 0.25f + i * 0.15f, simEvent.Radius, simEvent.Radius + i * 1.6f);
                    return true;

                case SimEventType.BossInhaled:
                    // Rings that shrink, because everything goes inward.
                    for (int i = 1; i <= 3; i++) Wave(position, Faded(Poison, 0.8f), 0.4f + i * 0.2f, simEvent.Radius * i / 3f, 1f);
                    return true;

                case SimEventType.BossGulped:
                    Wave(position, Danger, 0.4f, simEvent.Radius, simEvent.Radius * 0.3f);
                    Circle(Fx.BoneSpike, position, 10, simEvent.Radius * 0.75f, 0.4f);
                    Fill(Fx.Burst(Element.Nature), position, simEvent.Radius * 0.6f, 5, 0.4f, 0.05f);
                    return true;

                case SimEventType.EggLaid:
                    Play(Fx.Puff(Element.Nature), position, 0.4f);
                    Spray(Fx.Leaf, position, 2, 2f, isMinor: true);
                    return true;

                case SimEventType.EggHatched:
                    Play(Fx.Burst(Element.Nature), position, 0.45f);
                    Spray(Fx.BoneShard, position, 6, 3.5f);
                    return true;

                case SimEventType.LanternRaised:
                    Stand(Fx.ShadowFlame, position, 0.6f);
                    Streak(position, simEvent.Direction.ToUnity(), Element.Light, 0.5f, SoulBlue);
                    return true;

                case SimEventType.LanternsBroken:
                    Wave(position, SoulBlue, 0.6f, simEvent.Radius * 1.5f, simEvent.Radius * 3f);
                    Spray(Fx.IceShard, position, 14, 5f, 0.6f);
                    return true;

                default:
                    return false;
            }
        }

        /// <returns>False if fire or stones do it better.</returns>
        private bool AddBossEruption(CombatSim sim, Vector2 position, float radius)
        {
            if (sim.IsEscaping) return false;
            BossType kind = sim.Config.BossHere.Type;
            if (kind == BossType.BoneKing && Mathf.Approximately(radius, sim.Config.BossRingRadius))
            {
                // Up to twenty of these come at once, so each is small.
                Play(Fx.Burst(Element.Dust), position, 0.4f, isMinor: true);
                for (int i = 0; i < 3; i++) Stand(Fx.BoneSpike, position + OnCircle(i * 120f + 90f) * (radius * 0.5f), 0.55f, i * 0.03f);
                return true;
            }

            if (kind == BossType.HeadlessRider && Mathf.Approximately(radius, sim.Config.GallopFireRadius))
            {
                Play(Fx.Burst(Element.Shadow), position, 0.4f, isMinor: true);
                for (int i = 0; i < 4; i++) Stand(Fx.ShadowFlame, position + OnCircle(i * 90f + 45f) * (radius * 0.5f), 0.6f, i * 0.03f);
                return true;
            }

            if (kind == BossType.FallenSeraph && Mathf.Approximately(radius, sim.Config.JudgementRadius))
            {
                // Up to eighteen at once.
                Streak(position + new Vector2(0f, 5f), new Vector2(0f, -5f), Element.Holy, 0.3f);
                Play(Fx.Burst(Element.Holy), position, 0.4f, isMinor: true);
                for (int i = 0; i < 3; i++) Stand(Fx.HolyFlame, position + OnCircle(i * 120f + 90f) * (radius * 0.55f), 0.5f, i * 0.03f);
                return true;
            }

            // The bite has its own picture.
            if (kind == BossType.HungryBloom && Mathf.Approximately(radius, sim.Config.GulpRadius)) return true;
            if (kind == BossType.MireQueen && Mathf.Approximately(radius, sim.Config.BossSurfaceRadius))
            {
                Fill(Fx.Burst(Element.Nature), position, radius, 7, 0.5f, 0.12f);
                Fill(Fx.ThornSpike, position, radius, 9, 0.7f, 0.12f, isStanding: true);
                return true;
            }

            return false;
        }

        private void DrawBossState(CombatSim sim, float blend)
        {
            ReadOnlySpan<Enemy> enemies = sim.Enemies;
            int boss = -1;
            for (int i = 0; i < enemies.Length && boss < 0; i++)
                if (enemies[i].Type == EnemyType.Boss) boss = i;

            _bossShield.enabled = boss >= 0 && sim.LanternCount > 0 && !sim.IsOver;
            if (boss < 0 || sim.IsOver) return;
            float radius = enemies[boss].Radius;
            Vector2 position = Vector2.Lerp(enemies[boss].PreviousPosition.ToUnity(), enemies[boss].Position.ToUnity(), blend);
            if (_bossShield.enabled)
            {
                float size = radius * ShieldSize;
                _bossShield.sprite = _art.Fit(_art.Ring, size);
                _bossShield.color = Faded(SoulBlue, 0.65f + 0.2f * Mathf.Sin(Time.time * 6f));
                _bossShield.transform.position = position;
                _bossShield.transform.localScale = Vector3.one * size;
            }

            DrawBossWake(sim, position, radius);
            if (Time.time < _nextBossAura) return;
            _nextBossAura = Time.time + BossAuraSeconds;
            _bossAuraTurn++;
            if (sim.LanternCount > 0) StirLanterns(enemies, position, radius * ShieldSize);
            if (IsUnderground(sim))
            {
                StirBog(position, radius);
                return;
            }

            if (sim.BossAction == BossAction.Gulp) StirPull(position, sim.Config.GulpReach);
            if (sim.BossAction == BossAction.Breathes) Play(Fx.Burst(Element.Fire), position + UnityEngine.Random.insideUnitCircle * (radius * 0.3f), 0.35f, order: ParticleOrder);
            if (sim.BossAction == BossAction.Judges)
                Rise(Fx.Spark(Element.Holy), position, 2, 0.6f, width: radius);

            if (sim.BossAction == BossAction.Dazed)
            {
                // Stars go around above its head.
                for (int i = 0; i < 3; i++)
                {
                    Vector2 way = OnCircle(_bossAuraTurn * 25f + i * 120f);
                    Play(Fx.Spark(Element.Holy), position + new Vector2(way.x * radius * 0.8f, radius * 1.25f + way.y * 0.2f), 0.28f);
                }

                return;
            }

            if (sim.BossHasChanged && _bossAuraTurn % 2 == 0) AddBossAura(sim.Config.BossHere.Type, position, radius);
        }

        /// <summary>In the second part of the fight something burns, drips or glows around the boss.</summary>
        private void AddBossAura(BossType kind, Vector2 position, float radius)
        {
            Vector2 foot = position + new Vector2(UnityEngine.Random.Range(-1f, 1f) * radius, UnityEngine.Random.Range(-1f, -0.4f) * radius);
            switch (kind)
            {
                case BossType.BoneKing:
                case BossType.PaleLich:
                case BossType.HeadlessRider:
                case BossType.NightShrieker:
                    Play(Fx.ShadowFlame, foot, 0.5f, order: OrderFor(foot), isMinor: true);
                    break;
                case BossType.FallenSeraph:
                    Play(Fx.HolyFlame, foot, 0.5f, order: OrderFor(foot), isMinor: true);
                    break;
                case BossType.EmberDrake:
                case BossType.CinderGolem:
                    Play(Fx.Flame, foot, 0.5f, order: OrderFor(foot), isMinor: true);
                    break;
                default:
                    Play(Fx.Puff(Element.Nature), foot, 0.5f, velocity: new Vector2(0f, 0.7f), order: OrderFor(foot), isMinor: true);
                    break;
            }
        }

        /// <summary>Leaves and dust fly into the boss's mouth from as far as it can pull.</summary>
        private void StirPull(Vector2 mouth, float reach)
        {
            const float seconds = 0.55f;
            if (_bossAuraTurn % 5 == 0) Wave(mouth, Faded(Poison, 0.7f), seconds, reach * 0.6f, 1f);
            for (int i = 0; i < 9; i++)
            {
                Vector2 way = OnCircle(UnityEngine.Random.Range(0f, 360f)) * (reach * UnityEngine.Random.Range(0.3f, 0.75f));
                Play(i < 4 ? Fx.Leaf : Fx.Puff(Element.Dust), mouth + way, seconds, velocity: way * (-0.8f / seconds), isMinor: true);
            }
        }

        /// <summary>A trail of mud and bubbles shows where the boss is.</summary>
        private void StirBog(Vector2 position, float radius)
        {
            for (int i = 0; i < 3; i++)
                Play(Fx.Puff(i == 0 ? Element.Dust : Element.Nature), position + UnityEngine.Random.insideUnitCircle * (radius * 0.8f), 0.5f,
                    velocity: new Vector2(0f, 0.6f), order: FlatOrder + 1);
            if (_bossAuraTurn % 2 == 0) Play(Fx.Burst(Element.Nature), position, 0.45f, order: FlatOrder);
        }

        /// <summary>One lantern after the other sends light to the shield, but not across the boss.</summary>
        private void StirLanterns(ReadOnlySpan<Enemy> enemies, Vector2 boss, float shield)
        {
            int lantern = 0;
            foreach (Enemy enemy in enemies)
            {
                if (enemy.Type != EnemyType.SoulLantern || lantern++ % 3 != _bossAuraTurn % 3) continue;
                Vector2 from = enemy.Position.ToUnity();
                Vector2 way = boss - from;
                float distance = way.magnitude;
                if (distance > shield) Streak(from, way * (1f - shield / distance), Element.Light, 0.3f, SoulBlue);
            }
        }
    }
}

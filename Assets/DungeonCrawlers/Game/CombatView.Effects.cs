using DungeonCrawlers.Sim;
using UnityEngine;

namespace DungeonCrawlers.Game
{
    // What attacks, blows and healing look like. What only prestige classes have is in CombatView.Abilities.cs.
    public sealed partial class CombatView
    {
        /// <summary>From steep above, the way every arrow falls.</summary>
        private static readonly Vector2 ArrowFall = new Vector2(3.5f, -13f);
        private static readonly Vector2 HailFall = new Vector2(-3.5f, -11f);

        /// <summary>Added to a hero's place, it puts a cloud at the hero's back instead of over the face.</summary>
        private static readonly Vector2 Behind = new Vector2(0f, 0.15f);

        private Element _deathElement;
        private Sprite[] _deathShard;

        /// <summary>Dust from bones, sparks from what lives in the forge, green slime in the marsh.</summary>
        private static Element DeathElementOf(DungeonKind kind)
        {
            switch (kind)
            {
                case DungeonKind.Caverns: return Element.Smoke;
                case DungeonKind.Forge: return Element.Fire;
                case DungeonKind.Marsh: return Element.Nature;
                default: return Element.Bone;
            }
        }

        private Sprite[] DeathShardOf(DungeonKind kind)
        {
            switch (kind)
            {
                case DungeonKind.Caverns: return Fx.BloodDrop;
                case DungeonKind.Forge: return Fx.StoneShard;
                case DungeonKind.Marsh: return Fx.Leaf;
                default: return Fx.BoneShard;
            }
        }

        private static Element ElementOf(ShotStyle shot)
        {
            switch (shot)
            {
                case ShotStyle.Firebolt:
                case ShotStyle.Fireball: return Element.Fire;
                case ShotStyle.Frostbolt: return Element.Frost;
                case ShotStyle.ShadowBolt: return Element.Shadow;
                default: return Element.Arcane;
            }
        }

        private void AddSweep(CombatSim sim, in SimEvent simEvent, Vector2 position)
        {
            HeroStats stats = sim.Heroes[simEvent.Subject].Stats;
            if (stats.ArcDegrees >= 300f)
            {
                AddWhirl(position, simEvent.Radius, Color.Lerp(HeroColor(sim, simEvent, 1f), Color.white, 0.35f));
                return;
            }

            Swing(position, Degrees(simEvent.Direction.ToUnity()), simEvent.Radius, Color.Lerp(HeroColor(sim, simEvent, 1f), Color.white, 0.6f), 0.2f);
        }

        /// <summary>Two blades that chase each other around the hero.</summary>
        private void AddWhirl(Vector2 position, float radius, Color color)
        {
            float start = Random.Range(0f, 360f);
            for (int i = 0; i < 3; i++) Swing(position, start + i * 120f, radius, color, 0.24f);
        }

        private void AddBlast(Element element, Vector2 position, float radius)
        {
            Wave(position, element == Element.Fire ? new Color(1f, 0.85f, 0.35f, 0.9f) : Color.white, 0.3f, radius * 0.4f, radius);
            Fill(Fx.Burst(element), position, radius, Mathf.Clamp(Mathf.RoundToInt(radius * radius * 1.4f), 1, 9), 0.42f, 0.08f);
            Spray(Fx.Spark(element), position, 4, 3.5f, isMinor: true);
        }

        /// <summary>The enemies come running, so everything closes in on the hero.</summary>
        private void AddTaunt(CombatSim sim, in SimEvent simEvent, Vector2 position)
        {
            Signature signature = sim.Heroes[simEvent.Subject].Stats.Signature;
            Color color = HeroColor(sim, simEvent, 1f);
            Wave(position, color, 0.5f, simEvent.Radius, 0.6f);
            Wave(position, Faded(color, 0.6f), 0.7f, simEvent.Radius * 0.7f, 0.6f);
            switch (signature)
            {
                case Signature.Roar:
                    for (int i = 0; i < 3; i++)
                        Play(Fx.Claw, position + OnCircle(i * 120f + 30f) * 1.4f, 0.35f, i * 0.08f, angle: i * 120f);
                    Rise(Fx.Plus, position, 4, 0.7f);
                    break;

                case Signature.DayOfWrath:
                    Circle(Fx.HolyFlame, position, 8, 1.2f, 0.7f);
                    break;

                case Signature.ShieldWall:
                    foreach (Hero ally in sim.Heroes)
                        if (!ally.IsDown) AddShield(ally.Position.ToUnity());
                    break;

                case Signature.DivineShield:
                    AddShield(position);
                    AddPillar(position);
                    break;

                default:
                    AddShield(position);
                    break;
            }
        }

        /// <summary>Above the head, because it moves behind any hero it touches.</summary>
        private void AddShield(Vector2 foot) =>
            Play(Fx.Shield, foot + new Vector2(0f, 1.25f), 0.8f, velocity: new Vector2(0f, 0.25f), order: ParticleOrder + 1);

        /// <summary>Standing pictures in a ring.</summary>
        private void Circle(Sprite[] frames, Vector2 centre, int count, float radius, float seconds, float delay = 0f, float turn = 0f)
        {
            for (int i = 0; i < count; i++) Stand(frames, centre + OnCircle(turn + i * 360f / count) * radius, seconds, delay);
        }

        private void AddRally(CombatSim sim, in SimEvent simEvent, Vector2 position)
        {
            Color color = HeroColor(sim, simEvent, 1f);
            Wave(position, color, 0.6f, 0.5f, simEvent.Radius * 0.6f);
            if (sim.Heroes[simEvent.Subject].Stats.Signature == Signature.Frenzy)
            {
                Rise(Fx.Chevron, position, 4, 0.7f, Blood);
                Stand(Fx.Burst(Element.Blood), position + Behind, 0.45f);
                return;
            }

            foreach (Hero ally in sim.Heroes)
                if (!ally.IsDown) Rise(Fx.Chevron, ally.Position.ToUnity(), 4, 0.7f, color);
        }

        /// <summary>Something heavy hits the floor.</summary>
        private void AddSlam(Vector2 position, float radius, Color color)
        {
            Wave(position, color, 0.45f, 0.4f, radius);
            AddEffect(_art.Circle, position, 0f, Faded(Stone, 0.35f), 0.5f, radius * 0.6f, radius * 0.9f);
            int puffs = Mathf.RoundToInt(6f + radius * 3f);
            for (int i = 0; i < puffs; i++)
            {
                Vector2 way = OnCircle(i * 360f / puffs + Random.Range(-8f, 8f));
                Play(Fx.Puff(Element.Dust), position + way * 0.5f, 0.5f, 0f, way * (radius * 1.6f));
                if (i % 3 == 0) Stand(Fx.Burst(Element.Dust), position + way * (radius * 0.5f), 0.45f);
            }

            Spray(Fx.StoneShard, position, 10, radius * 2f, 0.6f);
        }

        /// <param name="tint">Null for plain arrows.</param>
        private void AddArrowRain(Vector2 position, float radius, int count, Element impact, Color? tint)
        {
            const float flight = 0.2f;
            float angle = Degrees(ArrowFall);
            float turn = Random.Range(0f, 360f);
            for (int i = 0; i < count; i++)
            {
                Vector2 target = position + Spot(i, count, radius, turn);
                float delay = Random.Range(0f, 0.15f);
                Play(_arrow, target - ArrowFall * flight, flight, delay, ArrowFall, tint: tint, angle: angle);
                Play(_arrow, target, 0.35f, delay + flight, tint: tint, angle: angle, order: OrderFor(target));
                Play(Fx.Puff(impact), target, 0.25f, delay + flight, isMinor: true);
            }
        }

        private void AddHail(Vector2 position, float radius, int count)
        {
            float turn = Random.Range(0f, 360f);
            for (int i = 0; i < count; i++)
                Drop(Fx.IceShard, position + Spot(i, count, radius, turn), HailFall, Random.Range(0f, 0.3f), Element.Frost);
        }

        private void AddArcaneNova(Vector2 position, float radius)
        {
            Wave(position, Arcane, 0.4f, 0.3f, radius);
            Play(Fx.Burst(Element.Arcane), position, 0.35f);
            int stars = Mathf.RoundToInt(6f + radius * 3f);
            for (int i = 0; i < stars; i++)
            {
                Vector2 way = OnCircle(i * 360f / stars);
                Play(i % 2 == 0 ? Fx.Puff(Element.Arcane) : Fx.Spark(Element.Arcane), position + way * 0.4f, 0.4f, 0f, way * ((radius - 0.5f) / 0.4f));
            }
        }

        /// <summary>Fire that runs from the hero to the end of its reach, wider and wider.</summary>
        private void AddFlameWave(Vector2 position, Vector2 direction, float reach, float degrees)
        {
            const int rows = 4;
            for (int row = 0; row < rows; row++)
            {
                float distance = reach * (row + 0.7f) / rows;
                int count = 2 + row;
                for (int i = 0; i < count; i++)
                {
                    float side = (i + 0.5f) / count * 2f - 1f;
                    Vector2 at = position + (Vector2)(Quaternion.Euler(0f, 0f, side * degrees * 0.46f) * direction) * distance;
                    Stand(Fx.Flame, at, 0.45f, row * 0.06f);
                    if (row > 0 && i % 2 == 0) Stand(Fx.Burst(Element.Fire), at + Behind, 0.4f, row * 0.06f);
                }
            }
        }

        /// <summary>Green crosses that rise from every standing hero.</summary>
        private void AddHealing(CombatSim sim)
        {
            foreach (Hero ally in sim.Heroes)
            {
                if (ally.IsDown) continue;
                Vector2 at = ally.Position.ToUnity();
                Wave(at, new Color(0.45f, 1f, 0.5f, 0.9f), 0.5f, 0.5f, 0.9f);
                Rise(Fx.Plus, at, 4, 0.7f);
            }
        }

        private void AddDeath(Vector2 position, float radius)
        {
            if (radius > 0.5f)
            {
                Fill(Fx.Burst(_deathElement), position, radius, 3, 0.5f, 0.08f);
                Spray(_deathShard, position, 8, 4f, 0.6f);
                return;
            }

            Play(Fx.Puff(_deathElement), position, 0.35f, isMinor: true);
            Spray(_deathShard, position, 2, 2.6f, isMinor: true);
        }

        private static readonly Color DustWave = new Color(0.85f, 0.75f, 0.6f);

        /// <summary>Fire comes up through the floor, or stones fall on it.</summary>
        private void AddEruption(CombatSim sim, Vector2 position, float radius, DamageKind kind)
        {
            if (AddBossEruption(sim, position, radius)) return;
            // A wail has waves of its own.
            if (Mathf.Approximately(radius, sim.Config.Banshee.WailRadius) && !sim.IsEscaping) return;
            // Something heavy came down.
            bool isStone = StonesFall(sim) || kind == DamageKind.Physical;
            Wave(position, kind == DamageKind.Physical ? DustWave : EruptionColor(sim), 0.35f, radius * 0.6f, radius);
            Fill(Fx.Burst(isStone ? Element.Dust : Element.Fire), position, radius, 4, 0.45f, 0.1f);
            if (isStone) Spray(Fx.StoneShard, position, 7, 4f, 0.6f);
            else Fill(Fx.LavaSpike, position, radius, 5, 0.5f, 0.1f, isStanding: true);
        }

        private void AddTrail(ShotStyle shot, Vector2 position)
        {
            switch (shot)
            {
                case ShotStyle.Fireball:
                case ShotStyle.Missile:
                    // Magic missiles are dark and thin, so they need something bright behind them.
                    Play(Fx.Puff(ElementOf(shot)), position, 0.25f, isMinor: true);
                    break;

                case ShotStyle.Firebolt:
                case ShotStyle.Frostbolt:
                case ShotStyle.ShadowBolt:
                    Play(Fx.Spark(ElementOf(shot)), position + Random.insideUnitCircle * 0.12f, 0.25f, isMinor: true);
                    break;
            }
        }

        /// <summary>Bubbles rise from poison and burst.</summary>
        private void StirPool(in Hazard pool)
        {
            const float perSquareUnit = 0.35f;
            if (Random.value > perSquareUnit * Mathf.PI * pool.Radius * pool.Radius * _frameSeconds) return;
            Vector2 at = pool.Position.ToUnity() + Random.insideUnitCircle * (pool.Radius * 0.85f);
            Play(Fx.Puff(Element.Nature), at, 0.5f, velocity: new Vector2(0f, 0.5f), order: GroundOrder + 3, isMinor: true);
        }

        /// <summary>Areas that last keep moving, so they are easy to tell from the floor.</summary>
        private void StirZone(in Zone zone, HeroStats owner)
        {
            float perSquareUnit = zone.Type == ZoneType.IceStorm ? 1.3f : 0.5f;
            if (zone.Life < 0.3f || Random.value > perSquareUnit * Mathf.PI * zone.Radius * zone.Radius * _frameSeconds) return;
            Vector2 at = zone.Position.ToUnity() + Random.insideUnitCircle * (zone.Radius * 0.9f);
            var up = new Vector2(0f, 1f);
            switch (zone.Type)
            {
                case ZoneType.Sanctuary:
                    Play(Fx.Spark(Element.Holy), at, 0.7f, velocity: up, isMinor: true);
                    break;
                case ZoneType.IceStorm:
                    // Splinters stay stuck in the floor. The storm is all there is to see, so it may take more than its share.
                    if (_particles.Count > MaxParticles * 2 / 3) break;
                    if (Random.value < 0.4f) Stand(Fx.IceSpike, at, 0.9f);
                    else Drop(Fx.IceShard, at, HailFall, 0f, Element.Frost);
                    break;
                case ZoneType.Thorns:
                    if (_particles.Count < MaxMinorParticles) Stand(Fx.ThornSpike, at, 0.7f);
                    break;
                case ZoneType.Entangle:
                    if (_particles.Count < MaxMinorParticles) Stand(Fx.Vine, at, 0.9f);
                    break;
                case ZoneType.SoulDrain:
                    Play(Fx.Puff(Element.Shadow), at, 0.6f, velocity: up * 1.4f, isMinor: true);
                    break;
                case ZoneType.SpiritTotem:
                    Play(Fx.Spark(Element.Frost), at, 0.7f, velocity: up, isMinor: true);
                    break;
                case ZoneType.Field when owner.Signature == Signature.Consecration:
                    if (_particles.Count < MaxMinorParticles) Stand(Fx.HolyFlame, at, 0.6f);
                    break;
                case ZoneType.Field when owner.Signature == Signature.AncientGrove:
                    Play(Fx.Leaf, at, 0.9f, velocity: new Vector2(0.4f, 0.7f), framesPerSecond: 8f, isMinor: true);
                    break;
            }
        }
    }
}

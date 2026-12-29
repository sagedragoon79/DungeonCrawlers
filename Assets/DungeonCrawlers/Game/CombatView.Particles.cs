using System.Collections.Generic;
using DungeonCrawlers.Sim;
using UnityEngine;

namespace DungeonCrawlers.Game
{
    // The small animated pictures that every effect is put together from. None of them is ever stretched: a bigger
    // blast has more of them, so its pixels stay as small as those of the characters.
    public sealed partial class CombatView
    {
        /// <summary>A phone has to draw them all, on top of a full room.</summary>
        private const int MaxParticles = 300;

        /// <summary>Hits, trails and the like stop here, which leaves room for the abilities.</summary>
        private const int MaxMinorParticles = 140;

        /// <summary>For abilities that hit many places at once.</summary>
        private const int MostPieces = 20;

        /// <summary>Pictures at least this wide or high can hide a hero.</summary>
        private const float HidingPixels = 14f;

        private const int ParticleOrder = EffectOrder + 1;

        /// <summary>Behind every character, for light that would hide them.</summary>
        private const int BacklightOrder = LaneOrder + 4;

        private struct Particle
        {
            public SpriteRenderer Renderer;
            public Sprite[] Frames;
            public Vector2 Position;
            public Vector2 Velocity;
            public float Gravity;

            /// <summary>Below zero while the particle waits for its turn.</summary>
            public float Age;
            public float Duration;

            /// <summary>Above zero, the frames repeat with this many a second. Otherwise they play once.</summary>
            public float FramesPerSecond;

            /// <summary>The picture that shows now, or -1 while it waits.</summary>
            public int Frame;

            /// <summary>For rays and bolts, and the way a blade faces. Zero for everything else.</summary>
            public Vector2 Along;

            /// <summary>Big enough to hide a hero, so it moves behind any that it touches.</summary>
            public bool Yields;
            public int Order;

            /// <summary>From the particle's position to the middle of the picture, and from there to its edges.</summary>
            public Vector2 Middle;
            public Vector2 Reach;

            /// <summary>No part of the picture is further away than this.</summary>
            public float Size;
            public bool IsBlade;
            public Color Tint;

            /// <summary>Almost clear, because a boss is about to charge through it.</summary>
            public bool IsFaded;
        }

        private readonly List<Particle> _particles = new List<Particle>();

        private readonly int[] _heroOrders = new int[CombatSim.PartySize];
        private readonly Vector2[] _heroCentres = new Vector2[CombatSim.PartySize];
        private readonly Vector2[] _heroReaches = new Vector2[CombatSim.PartySize];
        private Vector2 _partyLow;
        private Vector2 _partyHigh;

        private EffectArt Fx => _art.Effects;

        /// <summary>Something that comes out of the floor. Characters in front of it cover it.</summary>
        private void Stand(Sprite[] frames, Vector2 at, float seconds, float delay = 0f) =>
            Play(frames, at, seconds, delay, order: OrderFor(at));

        /// <param name="delay">Seconds until it shows up.</param>
        /// <param name="gravity">Units per second that it falls faster every second.</param>
        /// <param name="tint">For grey pictures.</param>
        /// <param name="framesPerSecond">Repeats the frames instead of playing them once.</param>
        /// <param name="length">For rays and bolts, which repeat to this length.</param>
        /// <param name="isMirrored">For pictures of something that looks to the right, but goes left.</param>
        /// <param name="isBlade">For the path of a blade, which has nothing in its middle.</param>
        /// <param name="isMinor">Left out while a lot is going on.</param>
        private void Play(Sprite[] frames, Vector2 at, float seconds, float delay = 0f, Vector2 velocity = default, float gravity = 0f,
            Color? tint = null, float angle = 0f, int order = ParticleOrder, float framesPerSecond = 0f, float length = 0f,
            float scale = 1f, bool isMinor = false, bool isMirrored = false, bool isBlade = false)
        {
            if (_particles.Count >= (isMinor ? MaxMinorParticles : MaxParticles)) return;
            SpriteRenderer view = _spareEffects.Count > 0 ? _spareEffects.Pop() : NewRenderer(frames[0], "Effect", order);
            view.sprite = frames[0];
            view.drawMode = length > 0f ? SpriteDrawMode.Tiled : SpriteDrawMode.Simple;
            if (length > 0f) view.size = new Vector2(length, frames[0].rect.height / SpriteSheet.PixelsPerUnit);
            view.flipX = isMirrored;
            view.color = tint ?? Color.white;
            view.sortingOrder = order;
            view.enabled = delay <= 0f;
            view.transform.SetPositionAndRotation(at, Quaternion.Euler(0f, 0f, angle));
            view.transform.localScale = Vector3.one * scale;
            Rect rect = frames[0].rect;
            float units = scale / SpriteSheet.PixelsPerUnit;
            Vector2 middle = (rect.size * 0.5f - frames[0].pivot) * units, reach = rect.size * (0.5f * units);
            _particles.Add(new Particle
            {
                Renderer = view, Frames = frames, Position = at, Velocity = velocity, Gravity = gravity, Age = -delay, Duration = seconds,
                FramesPerSecond = framesPerSecond,
                Frame = delay <= 0f ? 0 : -1,
                Along = length > 0f ? OnCircle(angle) * length : isBlade ? OnCircle(angle) : Vector2.zero,
                Tint = view.color, Order = order, Middle = middle, Reach = reach, IsBlade = isBlade,
                Size = isBlade ? rect.width * units : length * 0.5f + middle.magnitude + reach.magnitude,
                Yields = (length > 0f || Mathf.Max(rect.width, rect.height) >= HidingPixels)
            });
        }

        private void DrawParticles()
        {
            float seconds = Time.deltaTime;
            for (int i = _particles.Count - 1; i >= 0; i--)
            {
                Particle particle = _particles[i];
                particle.Age += seconds;
                if (particle.Age >= particle.Duration)
                {
                    Recycle(particle.Renderer);
                    _particles[i] = _particles[_particles.Count - 1];
                    _particles.RemoveAt(_particles.Count - 1);
                    continue;
                }

                if (particle.Age >= 0f)
                {
                    if (particle.Frame < 0) particle.Renderer.enabled = true;
                    int count = particle.Frames.Length;
                    int frame = particle.FramesPerSecond > 0f ? (int)(particle.Age * particle.FramesPerSecond) % count
                        : (int)(particle.Age / particle.Duration * count);
                    if (frame != particle.Frame) particle.Renderer.sprite = particle.Frames[frame];
                    particle.Frame = frame;
                    if (particle.Velocity != Vector2.zero || particle.Gravity != 0f)
                    {
                        particle.Velocity.y -= particle.Gravity * seconds;
                        particle.Position += particle.Velocity * seconds;
                        particle.Renderer.transform.position = particle.Position;
                    }
                }

                bool isInLane = _bossLane.enabled && IsInBossLane(particle.Position + particle.Middle);
                if (isInLane != particle.IsFaded)
                {
                    particle.IsFaded = isInLane;
                    particle.Renderer.color = isInLane ? Faded(particle.Tint, particle.Tint.a * LaneFade) : particle.Tint;
                }

                if (particle.Yields && particle.Age >= 0f) KeepBehindHeroes(ref particle);
                _particles[i] = particle;
            }
        }

        /// <summary>Asked once a frame, because there are hundreds of particles.</summary>
        private void FindHeroes()
        {
            var low = new Vector2(float.MaxValue, float.MaxValue);
            var high = new Vector2(float.MinValue, float.MinValue);
            for (int i = 0; i < _heroes.Length; i++)
            {
                SpriteRenderer body = _heroes[i].Body;
                Bounds bounds = body.bounds;
                _heroOrders[i] = body.enabled ? body.sortingOrder : int.MaxValue;
                _heroCentres[i] = bounds.center;
                _heroReaches[i] = bounds.extents;
                if (!body.enabled) continue;
                low = Vector2.Min(low, _heroCentres[i] - _heroReaches[i]);
                high = Vector2.Max(high, _heroCentres[i] + _heroReaches[i]);
            }

            _partyLow = low;
            _partyHigh = high;
        }

        /// <summary>Players must always see their own heroes, however much is going on around them.</summary>
        private void KeepBehindHeroes(ref Particle particle)
        {
            // Most effects are nowhere near the party.
            if (particle.Position.x + particle.Size < _partyLow.x || particle.Position.x - particle.Size > _partyHigh.x
                || particle.Position.y + particle.Size < _partyLow.y || particle.Position.y - particle.Size > _partyHigh.y) return;
            for (int i = 0; i < _heroOrders.Length; i++)
            {
                if (particle.Order < _heroOrders[i] || !Touches(particle, _heroCentres[i], _heroReaches[i])) continue;
                particle.Order = _heroOrders[i] - 1;
                particle.Renderer.sortingOrder = particle.Order;
            }
        }

        private static bool Touches(in Particle particle, Vector2 hero, Vector2 heroReach)
        {
            Vector2 to = hero - particle.Position;
            if (particle.IsBlade)
            {
                // The path of a blade is empty in the middle.
                float distance = to.magnitude;
                return distance > particle.Size * 0.76f - heroReach.x && distance < particle.Size + heroReach.x && Vector2.Dot(to, particle.Along) > 0f;
            }

            to -= particle.Middle;
            Vector2 reach = particle.Reach + heroReach;
            if (particle.Along != Vector2.zero)
            {
                // What counts is the spot on the ray that is closest to the hero.
                to -= particle.Along * Mathf.Clamp(Vector2.Dot(to, particle.Along) / particle.Along.sqrMagnitude, -0.5f, 0.5f);
                reach.x = reach.y;
            }

            return Mathf.Abs(to.x) < reach.x && Mathf.Abs(to.y) < reach.y;
        }

        /// <summary>For what flies past the heroes or leaves their hands.</summary>
        private int BehindHeroes(Vector2 position, int order)
        {
            const float margin = 0.2f;
            for (int i = 0; i < _heroOrders.Length; i++)
            {
                Vector2 to = _heroCentres[i] - position;
                if (Mathf.Abs(to.x) < _heroReaches[i].x + margin && Mathf.Abs(to.y) < _heroReaches[i].y + margin) order = Mathf.Min(order, _heroOrders[i] - 1);
            }

            return order;
        }

        private void ClearParticles()
        {
            foreach (Particle particle in _particles) Recycle(particle.Renderer);
            _particles.Clear();
        }

        /// <summary>Spreads points evenly over a circle, from the middle outwards, so that no part of an area stays empty.</summary>
        private static Vector2 Spot(int index, int count, float radius, float turn)
        {
            float distance = radius * 0.88f * Mathf.Sqrt((index + 0.5f) / count);
            return OnCircle(turn + index * 137.5f) * distance + Random.insideUnitCircle * 0.12f;
        }

        private static int PiecesFor(float radius, float perSquareUnit) =>
            Mathf.Clamp(Mathf.RoundToInt(Mathf.PI * radius * radius * perSquareUnit), 3, MostPieces);

        /// <summary>Fills a circle with pictures that start in the middle and spread to the edge.</summary>
        /// <param name="spreadSeconds">How long the edge comes after the middle.</param>
        private void Fill(Sprite[] frames, Vector2 centre, float radius, int count, float seconds, float spreadSeconds, bool isStanding = false,
            Color? tint = null)
        {
            float turn = Random.Range(0f, 360f);
            // Most of each picture has to stay inside, or an attack looks bigger than it is.
            float reach = Mathf.Max(radius * 0.4f, radius - frames[0].rect.width / SpriteSheet.PixelsPerUnit * 0.3f);
            for (int i = 0; i < count; i++)
            {
                Vector2 spot = Spot(i, count, reach, turn);
                float delay = spot.magnitude / radius * spreadSeconds;
                if (isStanding) Stand(frames, centre + spot, seconds * Random.Range(0.9f, 1.15f), delay);
                else Play(frames, centre + spot, seconds * Random.Range(0.9f, 1.15f), delay, tint: tint);
            }
        }

        /// <summary>Splinters that fly up and out and fall down again.</summary>
        private void Spray(Sprite[] frames, Vector2 at, int count, float speed, float seconds = 0.45f, float delay = 0f, bool isMinor = false)
        {
            for (int i = 0; i < count; i++)
            {
                Vector2 way = OnCircle(Random.Range(0f, 360f)) * (speed * Random.Range(0.5f, 1f)) + new Vector2(0f, speed * 0.6f);
                Play(frames, at, seconds * Random.Range(0.7f, 1.1f), delay, way, speed * 3f, framesPerSecond: 14f, isMinor: isMinor);
            }
        }

        /// <summary>Things that drift up around a hero.</summary>
        private void Rise(Sprite[] frames, Vector2 foot, int count, float seconds, Color? tint = null, float width = 0.45f, float speed = 1.3f)
        {
            for (int i = 0; i < count; i++)
            {
                Vector2 from = foot + new Vector2(((i + 0.5f) / count * 2f - 1f) * width, Random.Range(-0.35f, 0.35f));
                Play(frames, from, seconds, i * 0.07f % 0.3f, new Vector2(0f, speed * Random.Range(0.8f, 1.2f)), tint: tint);
            }
        }

        /// <summary>
        /// A beam of light from a point to where the direction leads. It stands where it ends: characters in front of
        /// that spot cover it, and those behind it shine through.
        /// </summary>
        private void Ray(Vector2 from, Vector2 direction, Element element, float seconds, float delay = 0f, Color? tint = null) =>
            RoundRay(Fx.Ray(element), Fx.Tip(element), from, direction, seconds, delay, Faded(tint ?? Color.white, 0.7f), OrderFor(from + direction));

        private void RoundRay(Sprite[] frames, Sprite[] tip, Vector2 from, Vector2 direction, float seconds, float delay, Color? tint, int order)
        {
            float angle = Degrees(direction);
            Vector2 to = from + direction;
            Vector2 half = direction.normalized * (tip[0].rect.width * 0.5f / SpriteSheet.PixelsPerUnit);
            Play(frames, from + direction * 0.5f, seconds, delay, tint: tint, angle: angle, order: order, length: direction.magnitude);
            Play(tip, to + half, seconds, delay, tint: tint, angle: angle, order: order);
            Play(tip, from - half, seconds, delay, tint: tint, angle: angle + 180f, order: order);
        }

        /// <summary>The path of a blow or of healing that goes to a single target.</summary>
        private void Streak(Vector2 from, Vector2 direction, Element element, float seconds, Color? tint = null)
        {
            float length = direction.magnitude;
            if (length < 0.05f) return;
            RoundRay(Fx.Streak(element), Fx.StreakTip(element), from, direction, seconds, 0f, tint, ParticleOrder);
        }

        /// <summary>Crackling lightning, with a flash where it strikes.</summary>
        private void Bolt(Vector2 from, Vector2 direction, float seconds = 0.2f, float delay = 0f)
        {
            float length = direction.magnitude;
            if (length < 0.05f) return;
            Play(Fx.Bolt, from + direction * 0.5f, seconds, delay, angle: Degrees(direction), framesPerSecond: 22f, length: length);
            Play(Fx.Puff(Element.Storm), from + direction, 0.25f, delay);
        }

        /// <summary>Falls from the sky onto a point and bursts there.</summary>
        private void Drop(Sprite[] frames, Vector2 target, Vector2 velocity, float delay, Element impact)
        {
            const float seconds = 0.22f;
            Play(frames, target - velocity * seconds, seconds, delay, velocity, framesPerSecond: 14f);
            Play(Fx.Puff(impact), target, 0.3f, delay + seconds);
        }

        /// <summary>The path of a blade.</summary>
        private void Swing(Vector2 from, float degrees, float radius, Color color, float seconds)
        {
            Sprite[] frames = Fx.Slash(radius, out float scale);
            Play(frames, from, seconds, tint: color, angle: degrees, scale: scale, isBlade: true);
        }

        /// <summary>A ring that grows or closes in, on the floor.</summary>
        private void Wave(Vector2 at, Color color, float seconds, float from, float to) =>
            AddEffect(_art.Ring, at, 0f, color, seconds, from, to);
    }
}

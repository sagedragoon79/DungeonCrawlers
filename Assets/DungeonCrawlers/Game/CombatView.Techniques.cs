using DungeonCrawlers.Sim;
using UnityEngine;

namespace DungeonCrawlers.Game
{
    // What team techniques look like. Each beat draws one hit, so the picture always matches the damage.
    public sealed partial class CombatView
    {
        private static readonly Color Light = new Color(1f, 0.97f, 0.8f);

        /// <returns>False if the event is about something else.</returns>
        private bool ReadTechniqueEvent(CombatSim sim, in SimEvent simEvent)
        {
            if (simEvent.Type != SimEventType.TechniqueStarted && simEvent.Type != SimEventType.TechniqueHit) return false;
            TeamTechnique team = sim.Techniques[simEvent.Subject];
            Color color = TechniqueInfo.ColorOf(team.Technique.Kind);
            if (simEvent.Type == SimEventType.TechniqueHit)
            {
                DrawHit(team.Technique, color, simEvent.Position.ToUnity(), simEvent.Direction.ToUnity(), simEvent.Radius);
                return true;
            }

            // Light runs between the two heroes, so it is clear who is doing this.
            Vector2 first = sim.Heroes[team.First].Position.ToUnity(), second = sim.Heroes[team.Second].Position.ToUnity();
            AddBeam(first, second - first, color, 0.5f, 0.25f);
            AddEffect(_art.Ring, first, 0f, color, 0.5f, 1.2f, 0.4f);
            AddEffect(_art.Ring, second, 0f, color, 0.5f, 1.2f, 0.4f);
            return true;
        }

        private void DrawHit(Technique technique, Color color, Vector2 position, Vector2 direction, float radius)
        {
            switch (technique.Kind)
            {
                case TechniqueKind.MeteorVolley:
                    AddBeam(position + new Vector2(2f, 6f), new Vector2(-2f, -6f), color, 0.3f, 0.7f);
                    Disc(position, color, 0.75f, 0.45f, radius * 0.4f, radius);
                    Disc(position, Light, 0.8f, 0.2f, radius * 0.5f, radius * 0.2f);
                    break;

                case TechniqueKind.SunfireBlade:
                    Disc(position, color, 0.3f, 0.35f, radius * 0.6f, radius);
                    AddEffect(_art.Ring, position, 0f, color, 0.45f, radius * 0.6f, radius);
                    break;

                case TechniqueKind.DawnAegis:
                case TechniqueKind.AncestralShield:
                    Disc(position, color, 0.35f, technique.BeatSeconds * 1.6f, radius, radius * 1.1f);
                    AddEffect(_art.Ring, position, 0f, color, technique.BeatSeconds * 1.6f, radius * 1.1f, radius);
                    break;

                case TechniqueKind.Sunlance:
                    AddBeam(position, direction, Transparent(color, 0.7f), 0.4f, radius * 2f);
                    AddBeam(position, direction, Light, 0.3f, radius * 0.7f);
                    break;

                case TechniqueKind.BlessedBarrage:
                    Disc(position, color, 0.15f, 0.4f, radius, radius);
                    for (int i = 0; i < 12; i++)
                        AddEffect(_art.Arrow, position + Random.insideUnitCircle * radius, -75f, color, 0.35f, 1.5f, 1.1f);
                    break;

                case TechniqueKind.Judgement:
                    AddBeam(position + new Vector2(0f, 7f), new Vector2(0f, -7f), color, 0.45f, 0.9f);
                    Disc(position, color, 0.7f, 0.4f, radius * 0.4f, radius);
                    break;

                case TechniqueKind.DaggerDance:
                    // Eight daggers on a circle, a little further round every beat.
                    float turn = Time.time * 140f;
                    for (int i = 0; i < 8; i++)
                    {
                        float angle = turn + i * 45f;
                        AddEffect(_art.Arrow, position + OnCircle(angle) * (radius * 0.8f), angle + 90f, color, 0.4f, 1.3f, 1f);
                    }

                    AddEffect(_art.Ring, position, 0f, Transparent(color, 0.4f), 0.35f, radius * 0.9f, radius);
                    break;

                case TechniqueKind.KissOfDeath:
                    // The cross marks the one who was struck, and the disc everyone who is cursed.
                    AddEffect(_art.Square, position, 45f, Light, 0.9f, 0.5f, 0.1f, 3.4f);
                    AddEffect(_art.Square, position, -45f, Light, 0.9f, 0.5f, 0.1f, 3.4f);
                    Disc(position, color, 0.7f, 0.9f, radius * 0.6f, radius);
                    AddEffect(_art.Ring, position, 0f, color, 0.9f, radius * 1.3f, radius);
                    break;

                case TechniqueKind.FuneralSong:
                    AddEffect(_art.Ring, position, 0f, color, 0.6f, radius * 0.5f, radius);
                    for (int i = 0; i < 6; i++)
                        AddEffect(_art.Note, position + OnCircle(i * 60f + radius * 20f) * (radius * 0.8f), 0f, color, 0.6f, 1.6f, 1f);
                    break;

                case TechniqueKind.Stampede:
                    for (int side = -1; side <= 1; side++)
                    {
                        Vector2 offset = Random.insideUnitCircle * 0.3f + new Vector2(0f, side * radius * 0.6f);
                        AddEffect(_art.Companions[(int)CompanionType.Wolf][0], position + offset, 0f, color, 0.35f, 1.5f, 1.5f);
                    }

                    Disc(position, color, 0.3f, 0.35f, radius, radius * 0.7f);
                    break;

                case TechniqueKind.Thornwall:
                    Disc(position, color, 0.22f, technique.BeatSeconds * 1.4f, radius, radius);
                    for (int i = 0; i < 12; i++)
                        AddEffect(_art.Arrow, position + OnCircle(i * 30f) * (radius * 0.85f), 90f, color, technique.BeatSeconds * 1.4f, 1.8f, 1.2f);
                    break;

                case TechniqueKind.Whirlwind:
                    AddEffect(_art.Sweep, position, Time.time * 900f, color, 0.3f, radius * 0.8f, radius);
                    AddEffect(_art.Sweep, position, Time.time * 900f + 180f, color, 0.3f, radius * 0.5f, radius * 0.7f);
                    AddEffect(_art.Ring, position, 0f, Transparent(color, 0.5f), 0.3f, radius, radius * 0.4f);
                    break;

                case TechniqueKind.ThousandCuts:
                    AddBeam(position, direction, color, 0.25f, 0.18f);
                    AddEffect(_art.Square, position + direction, Random.Range(0f, 180f), Light, 0.25f, 0.14f, 0f, 1.6f);
                    break;

                case TechniqueKind.WarDrums:
                    AddEffect(_art.Ring, position, 0f, color, 0.55f, radius * 0.4f, radius);
                    AddEffect(_art.Ring, position, 0f, Light, 0.55f, radius * 0.2f, radius * 0.8f);
                    Disc(position, color, 0.4f, 0.5f, radius * 0.4f, radius);
                    break;

                case TechniqueKind.BlightedGrove:
                    Disc(position, color, 0.3f, technique.BeatSeconds * 1.5f, radius, radius);
                    AddEffect(_art.Ring, position, 0f, HeroInfo.For(HeroClass.Warlock).Color, technique.BeatSeconds * 1.5f, radius, radius * 0.3f);
                    break;

                default:
                    DrawShape(technique, color, position, direction, radius);
                    break;
            }
        }

        /// <summary>The look of every technique that has none of its own. The second colour is that of the hero who joined in.</summary>
        private void DrawShape(Technique technique, Color color, Vector2 position, Vector2 direction, float radius)
        {
            Color accent = HeroInfo.For(technique.Second.Class).Color;
            bool isMusic = technique.Second.Class == HeroClass.Bard;
            float lasting = technique.BeatSeconds * 1.6f;
            switch (technique.Shape)
            {
                case TechniqueShape.Rain:
                    if (technique.Kind == TechniqueKind.Thunderstorm) Lightning(position, color);
                    else if (technique.Kind == TechniqueKind.HammersOfDawn)
                        AddEffect(_art.Hammer, position + new Vector2(0f, 0.6f), 0f, Color.white, 0.5f, 1.5f, 1.5f, isOnTop: true);
                    else if (technique.Kind == TechniqueKind.FalconDive)
                    {
                        AddBeam(position + new Vector2(-2.5f, 2.5f), new Vector2(2.5f, -2.5f), Transparent(color, 0.6f), 0.3f, 0.3f);
                        AddEffect(_art.Falcon, position, 0f, Color.white, 0.5f, 1.5f, 1.5f, isOnTop: true);
                    }
                    else AddBeam(position + new Vector2(-1f, 5f), new Vector2(1f, -5f), color, 0.3f, radius * 0.35f);
                    Disc(position, color, 0.6f, 0.4f, radius * 0.4f, radius);
                    AddEffect(_art.Ring, position, 0f, accent, 0.4f, radius * 0.5f, radius);
                    break;

                case TechniqueShape.Wave:
                    Disc(position, color, 0.25f, 0.45f, radius * 0.7f, radius);
                    AddEffect(_art.Ring, position, 0f, color, 0.55f, radius * 0.6f, radius);
                    AddEffect(_art.Ring, position, 0f, accent, 0.55f, radius * 0.4f, radius * 0.8f);
                    if (isMusic) Circle(_art.Note, position, 6, radius * 20f, radius * 0.8f, 0f, accent, 0.6f, 1.6f);
                    break;

                case TechniqueShape.Field:
                    Disc(position, color, 0.2f, lasting, radius * 0.9f, radius);
                    AddEffect(_art.Ring, position, 0f, color, lasting, radius * 0.8f, radius);
                    if (technique.Push > 0f)
                    {
                        // Ghostly shields, a little further round every beat.
                        for (int i = 0; i < 6; i++)
                        {
                            Vector2 shield = position + OnCircle(Time.time * 120f + i * 60f) * (radius * 0.8f);
                            Disc(shield, color, 0.8f, 0.4f, 0.45f, 0.35f);
                            Disc(shield, accent, 0.9f, 0.4f, 0.2f, 0.15f);
                        }

                        break;
                    }

                    // Cracks that run out from the party.
                    for (int i = 0; i < 7; i++)
                    {
                        Vector2 crack = OnCircle(Random.Range(0f, 360f));
                        AddBeam(position + crack * (radius * 0.25f), crack * (radius * 0.6f), accent, 0.45f, 0.2f);
                    }

                    break;

                case TechniqueShape.Ground:
                    Disc(position, color, 0.25f, lasting, radius, radius);
                    AddEffect(_art.Ring, position, 0f, accent, lasting, radius, radius * 0.9f);
                    if (technique.Kind == TechniqueKind.SpiritSpring)
                        for (int i = 0; i < 3; i++) AddEffect(_art.Ring, position + Random.insideUnitCircle * (radius * 0.7f), 0f, color, lasting, 0.2f, 1.2f);
                    else Circle(_art.Arrow, position, 12, 0f, radius * 0.8f, 90f, accent, lasting, 1.5f);
                    break;

                case TechniqueShape.Crowd:
                    Disc(position, color, 0.35f, lasting, radius, technique.Push < 0f ? radius * 0.5f : radius);
                    AddEffect(_art.Ring, position, 0f, accent, lasting, radius, technique.Push < 0f ? radius * 0.2f : radius * 0.8f);
                    for (int i = 0; i < 8; i++) DrawInCrowd(technique.Kind, position + Random.insideUnitCircle * (radius * 0.9f), color, accent);
                    break;

                case TechniqueShape.Beam:
                    AddBeam(position, direction, Transparent(color, 0.75f), 0.4f, radius * 2f);
                    AddBeam(position, direction, accent, 0.35f, radius * 1.1f);
                    AddBeam(position, direction, Light, 0.25f, radius * 0.35f);
                    if (technique.Kind == TechniqueKind.BlackArrow)
                        AddEffect(_art.Arrow, position + direction * 0.4f, Degrees(direction), Light, 0.5f, 4f, 4f, isOnTop: true);
                    break;

                case TechniqueShape.Star:
                case TechniqueShape.Spin:
                    AddBeam(position, direction, Transparent(color, 0.7f), 0.3f, radius * 1.6f);
                    AddBeam(position, direction, accent, 0.25f, radius * 0.4f);
                    if (technique.Kind == TechniqueKind.InfernalAxe)
                        AddEffect(_art.Sweep, position + direction * 0.7f, Degrees(direction), color, 0.3f, 1.6f, 1.4f);
                    else if (technique.Kind == TechniqueKind.ChoirOfLight || technique.Kind == TechniqueKind.WhistlingArrows)
                        AddEffect(_art.Note, position + direction, 0f, color, 0.35f, 1.8f, 1.2f);
                    else AddEffect(_art.Arrow, position + direction * 0.9f, Degrees(direction), color, 0.35f, 2.2f, 1.6f);
                    break;

                case TechniqueShape.Smite when technique.Kind == TechniqueKind.RestlessDead:
                    // These come from below.
                    Disc(position, color, 0.6f, 0.5f, radius * 0.4f, radius);
                    for (int side = -1; side <= 1; side++)
                        AddEffect(_art.Soul, position + new Vector2(side * radius * 0.55f, side == 0 ? 0.7f : 0.2f), 0f, Light, 0.5f, 1.3f, 1.8f);
                    break;

                case TechniqueShape.Smite:
                    AddBeam(position + new Vector2(0.6f, 6f), new Vector2(-0.6f, -6f), color, 0.4f, 0.6f);
                    AddBeam(position + new Vector2(0.6f, 6f), new Vector2(-0.6f, -6f), accent, 0.3f, 0.2f);
                    Disc(position, color, 0.6f, 0.4f, radius * 0.4f, radius);
                    break;

                case TechniqueShape.Execute:
                    if (technique.Kind == TechniqueKind.FistOfThunder) Lightning(position, color);
                    else AddBeam(position + new Vector2(-2.5f, 5f), new Vector2(2.5f, -5f), accent, 0.7f, 0.5f);
                    Disc(position, color, 0.7f, 0.9f, radius * 0.5f, radius);
                    AddEffect(_art.Ring, position, 0f, accent, 0.9f, radius * 0.6f, radius * 1.3f);
                    AddEffect(_art.Square, position, 0f, Light, 0.9f, 0.4f, 0.1f, 3f);
                    AddEffect(_art.Square, position, 90f, Light, 0.9f, 0.4f, 0.1f, 3f);
                    break;

                case TechniqueShape.Charge:
                    for (int side = -1; side <= 1; side++)
                    {
                        Vector2 offset = new Vector2(0f, side * radius * 0.6f);
                        if (technique.Kind == TechniqueKind.GhostRiders)
                            AddEffect(_art.Companions[(int)CompanionType.Skeleton][0], position + offset, 0f, color, 0.4f, 1.5f, 1.5f);
                        else
                        {
                            Disc(position + offset, accent, 0.9f, 0.35f, 0.6f, 0.5f);
                            Disc(position + offset, color, 0.9f, 0.35f, 0.35f, 0.3f);
                        }
                    }

                    Disc(position, color, 0.3f, 0.4f, radius, radius * 0.7f);
                    break;

                case TechniqueShape.Chase:
                    Disc(position, color, 0.45f, 0.35f, radius * 0.6f, radius);
                    for (int i = 0; i < 10; i++)
                        Disc(position + Random.insideUnitCircle * radius, i % 2 == 0 ? accent : color, 0.95f, 0.35f, 0.28f, 0.1f);
                    break;

                case TechniqueShape.Cuts:
                    AddBeam(position, direction, color, 0.35f, 0.3f);
                    AddBeam(position, direction, Light, 0.3f, 0.1f);
                    AddEffect(_art.Ring, position + direction, 0f, accent, 0.35f, 0.3f, 0.9f);
                    if (isMusic) AddEffect(_art.Note, position + direction, 0f, accent, 0.5f, 1.6f, 1f);
                    break;

                case TechniqueShape.Shelter:
                    Disc(position, color, 0.25f, lasting, radius, radius);
                    AddEffect(_art.Ring, position, 0f, accent, lasting, radius * 0.9f, radius);
                    for (int i = 0; i < 14; i++)
                        AddBeam(position + Random.insideUnitCircle * radius, new Vector2(-0.15f, -0.9f), color, 0.35f, 0.09f);
                    break;
            }
        }

        /// <summary>One of the many small things that happen inside a crowd.</summary>
        private void DrawInCrowd(TechniqueKind kind, Vector2 position, Color color, Color accent)
        {
            switch (kind)
            {
                case TechniqueKind.SpearRain:
                    AddEffect(_art.Arrow, position, -90f, accent, 0.35f, 1.7f, 1.2f);
                    break;

                case TechniqueKind.Wildfire:
                    Disc(position, color, 0.8f, 0.4f, 0.5f, 0.15f);
                    Disc(position, Light, 0.8f, 0.3f, 0.2f, 0.05f);
                    break;

                case TechniqueKind.ViperNest:
                    // A snake is two short bends.
                    float heading = Random.Range(0f, 360f);
                    Vector2 bend = OnCircle(heading) * 0.55f;
                    AddBeam(position, bend, color, 0.35f, 0.16f);
                    AddBeam(position + bend, OnCircle(heading + 70f) * 0.45f, accent, 0.35f, 0.16f);
                    break;

                default:
                    Disc(position, accent, 0.8f, 0.3f, 0.18f, 0.05f);
                    break;
            }
        }

        /// <summary>A crooked bolt from the sky.</summary>
        private void Lightning(Vector2 target, Color color)
        {
            Vector2 from = target + new Vector2(Random.Range(-1f, 1f), 6f);
            for (int step = 1; step <= 4; step++)
            {
                Vector2 to = target + new Vector2(step == 4 ? 0f : Random.Range(-0.8f, 0.8f), 6f - step * 1.5f);
                AddBeam(from, to - from, color, 0.35f, 0.3f);
                AddBeam(from, to - from, Light, 0.3f, 0.1f);
                from = to;
            }
        }

        /// <param name="tilt">The angle of every sprite.</param>
        private void Circle(Sprite sprite, Vector2 centre, int count, float start, float distance, float tilt, Color color, float duration, float size)
        {
            for (int i = 0; i < count; i++)
                AddEffect(sprite, centre + OnCircle(start + i * 360f / count) * distance, tilt, color, duration, size, size * 0.65f);
        }

        private static float Degrees(Vector2 direction) => Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;

        private void Disc(Vector2 position, Color color, float alpha, float duration, float from, float to) =>
            AddEffect(_art.Circle, position, 0f, Transparent(color, alpha), duration, from, to);

        private static Color Transparent(Color color, float alpha) => new Color(color.r, color.g, color.b, alpha);

        private static Vector2 OnCircle(float degrees) =>
            new Vector2(Mathf.Cos(degrees * Mathf.Deg2Rad), Mathf.Sin(degrees * Mathf.Deg2Rad));
    }
}

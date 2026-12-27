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

                default:
                    Disc(position, color, 0.3f, technique.BeatSeconds * 1.5f, radius, radius);
                    AddEffect(_art.Ring, position, 0f, HeroInfo.For(HeroClass.Warlock).Color, technique.BeatSeconds * 1.5f, radius, radius * 0.3f);
                    break;
            }
        }

        private void Disc(Vector2 position, Color color, float alpha, float duration, float from, float to) =>
            AddEffect(_art.Circle, position, 0f, Transparent(color, alpha), duration, from, to);

        private static Color Transparent(Color color, float alpha) => new Color(color.r, color.g, color.b, alpha);

        private static Vector2 OnCircle(float degrees) =>
            new Vector2(Mathf.Cos(degrees * Mathf.Deg2Rad), Mathf.Sin(degrees * Mathf.Deg2Rad));
    }
}

using DungeonCrawlers.Sim;
using UnityEngine;

namespace DungeonCrawlers.Game
{
    // What team techniques look like. Each beat draws one hit, so the picture always matches the damage. Some beat
    // ten times a second, so a single hit has to stay small.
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
                DrawHit(team, color, simEvent.Position.ToUnity(), simEvent.Direction.ToUnity(), simEvent.Radius);
                return true;
            }

            // Light runs between the two heroes, so it is clear who is doing this.
            Vector2 first = sim.Heroes[team.First].Position.ToUnity(), second = sim.Heroes[team.Second].Position.ToUnity();
            Streak(first, second - first, Element.Light, 0.45f, color);
            foreach (Vector2 foot in new[] { first, second })
            {
                Wave(foot, color, 0.4f, 0.8f, 0.5f);
                Rise(Fx.Spark(Element.Light), foot, 3, 0.6f, color);
            }

            return true;
        }

        private void DrawHit(TeamTechnique team, Color color, Vector2 position, Vector2 direction, float radius)
        {
            Technique technique = team.Technique;
            // Long enough to last until the next beat.
            float lasting = technique.BeatSeconds * 1.6f;
            float turn = Random.Range(0f, 360f);
            switch (technique.Kind)
            {
                // From the sky

                case TechniqueKind.MeteorVolley:
                    var fall = new Vector2(-1.5f, -5f);
                    Ray(position - fall, fall, Element.Fire, 0.3f);
                    AddBlast(Element.Fire, position, radius);
                    Spray(Fx.StoneShard, position, 4, 4f);
                    break;

                case TechniqueKind.HammersOfDawn:
                    Area(position, color, 0.4f, radius);
                    Play(_hammer, position + new Vector2(0f, 0.6f), 0.45f, order: ParticleOrder + 1);
                    Fill(Fx.Burst(Element.Holy), position, radius, 4, 0.4f, 0.1f);
                    Spray(Fx.StoneShard, position, 5, 4f);
                    break;

                case TechniqueKind.FalconDive:
                    Wave(position, color, 0.3f, radius * 0.4f, radius);
                    var dive = new Vector2(10f, -10f);
                    Play(_falcon, position - dive * 0.15f, 0.3f, velocity: dive, order: ParticleOrder + 1);
                    Play(Fx.Claw, position, 0.25f, 0.1f);
                    break;

                case TechniqueKind.Thunderstorm:
                    Wave(position, color, 0.35f, radius * 0.4f, radius);
                    Strike(position);
                    break;

                case TechniqueKind.WrathOfHeaven:
                    Area(position, color, 0.45f, radius);
                    Strike(position);
                    for (int i = 0; i < 4; i++) Bolt(position, OnCircle(turn + i * 90f) * radius, 0.25f, 0.06f);
                    break;

                case TechniqueKind.Judgement:
                    Area(position, color, 0.4f, radius);
                    Ray(position + new Vector2(0f, 5f), new Vector2(0f, -5f), Element.Holy, 0.4f);
                    Play(Fx.Burst(Element.Holy), position, 0.4f);
                    break;

                case TechniqueKind.SilentVerdict:
                    Wave(position, color, 0.4f, radius, radius * 0.4f);
                    // A blade that falls from straight above.
                    Play(_arrow, position + new Vector2(0f, 2.4f), 0.15f, velocity: new Vector2(0f, -16f), tint: color, angle: -90f);
                    Play(Fx.LightCut, position, 0.3f, 0.1f, tint: color);
                    break;

                case TechniqueKind.RestlessDead:
                    // These come from below.
                    Area(position, color, 0.5f, radius);
                    Fill(Fx.ShadowFlame, position, radius, 5, 0.5f, 0.1f, isStanding: true);
                    for (int side = -1; side <= 1; side++)
                        Play(_soul, position + new Vector2(side * radius * 0.55f, 0f), 0.6f, velocity: new Vector2(0f, side == 0 ? 2.2f : 1.5f));
                    break;

                // Around the party

                case TechniqueKind.SunfireBlade:
                    Area(position, color, 0.45f, radius);
                    Circle(Fx.Flame, position, CountAround(radius, 1.8f), radius * 0.88f, 0.45f, turn: turn);
                    break;

                case TechniqueKind.Eclipse:
                    Area(position, color, 0.45f, radius);
                    Circle(Fx.HolyFlame, position, CountAround(radius, 3.2f), radius * 0.88f, 0.45f, turn: turn);
                    Circle(Fx.ShadowFlame, position, CountAround(radius, 3.2f), radius * 0.65f, 0.45f, turn: turn);
                    break;

                case TechniqueKind.FuneralSong:
                case TechniqueKind.BattleHymn:
                case TechniqueKind.SongOfAges:
                    Area(position, color, 0.55f, radius);
                    Wave(position, Faded(color, 0.5f), 0.55f, radius * 0.3f, radius * 0.75f);
                    AddNotes(position, 9, radius, color, isInward: false);
                    if (technique.Kind == TechniqueKind.FuneralSong) Circle(Fx.ShadowFlame, position, 8, radius * 0.7f, 0.5f, 0.1f, turn);
                    break;

                case TechniqueKind.SoulHarvest:
                    Wave(position, color, 0.6f, radius, radius * 0.3f);
                    Gather(Fx.Puff(Element.Light), position, radius, 14, 0.55f, color);
                    break;

                case TechniqueKind.BlessedBarrage:
                    Wave(position, Faded(color, 0.5f), 0.4f, radius * 0.8f, radius);
                    AddArrowRain(position, radius, 14, Element.Holy, color);
                    break;

                case TechniqueKind.DaggerDance:
                    // Eight daggers on a circle, a little further round every beat.
                    Wave(position, Faded(color, 0.5f), 0.35f, radius * 0.9f, radius);
                    for (int i = 0; i < 8; i++)
                    {
                        float angle = _time * 140f + i * 45f;
                        Play(_arrow, position + OnCircle(angle) * (radius * 0.8f), 0.33f, velocity: OnCircle(angle + 90f) * 4f, tint: color,
                            angle: angle + 90f);
                    }

                    break;

                case TechniqueKind.SpiritGuard:
                    Wave(position, Faded(color, 0.5f), 0.35f, radius * 0.9f, radius);
                    for (int i = 0; i < 6; i++)
                    {
                        float angle = _time * 120f + i * 60f;
                        Play(Fx.Shield, position + OnCircle(angle) * (radius * 0.8f), 0.36f, velocity: OnCircle(angle + 90f) * 3.5f);
                    }

                    break;

                case TechniqueKind.WarDrums:
                    Area(position, color, 0.5f, radius);
                    Wave(position, Light, 0.55f, radius * 0.2f, radius * 0.8f);
                    for (int i = 0; i < 10; i++)
                    {
                        Vector2 way = OnCircle(turn + i * 36f);
                        Play(Fx.Puff(Element.Dust), position + way * 0.6f, 0.5f, velocity: way * ((radius - 1f) / 0.5f));
                    }

                    break;

                case TechniqueKind.Earthquake:
                    Area(position, color, 0.5f, radius);
                    Fill(Fx.StoneSpike, position, radius, 12, 0.5f, 0.1f, isStanding: true);
                    Fill(Fx.Puff(Element.Dust), position, radius, 10, 0.5f, 0.15f);
                    Spray(Fx.StoneShard, position, 5, 5f);
                    break;

                case TechniqueKind.Thornwall:
                    Wave(position, Faded(color, 0.6f), lasting, radius, radius);
                    Circle(Fx.ThornSpike, position, 16, radius * 0.88f, lasting);
                    Circle(Fx.ThornSpike, position, 7, radius * 0.5f, lasting, turn: turn);
                    break;

                case TechniqueKind.SacredGrove:
                    Wave(position, Faded(color, 0.6f), lasting, radius, radius);
                    Fill(Fx.Vine, position, radius, 9, lasting, 0.1f, isStanding: true);
                    Fill(Fx.Spark(Element.Holy), position, radius, 6, 0.6f, 0.2f);
                    break;

                case TechniqueKind.SpiritSpring:
                    AddEffect(_art.Circle, position, 0f, Faded(color, 0.2f), lasting, radius, radius);
                    Wave(position, Faded(color, 0.6f), lasting, radius * 0.7f, radius);
                    for (int i = 0; i < 3; i++) Wave(position + Random.insideUnitCircle * (radius * 0.7f), color, lasting, 0.3f, 1f);
                    Fill(Fx.Spark(Element.Frost), position, radius, 7, 0.6f, 0.2f);
                    break;

                case TechniqueKind.DawnAegis:
                case TechniqueKind.AncestralShield:
                    // A dome of light with shields that rise from its edge.
                    AddEffect(_art.Circle, position, 0f, Faded(color, 0.22f), lasting, radius, radius);
                    Wave(position, color, lasting, radius, radius);
                    for (int i = 0; i < 4; i++) AddShield(position + OnCircle(turn + i * 90f) * (radius * 0.8f) - new Vector2(0f, 0.6f));
                    Rise(Fx.Plus, position, 4, 0.6f, width: radius * 0.7f);
                    break;

                case TechniqueKind.SpringRain:
                    AddEffect(_art.Circle, position, 0f, Faded(color, 0.18f), lasting, radius, radius);
                    Wave(position, Faded(color, 0.6f), lasting, radius * 0.9f, radius);
                    AddWater(position, radius, 12);
                    Rise(Fx.Plus, position, 4, 0.6f, width: 1.2f);
                    break;

                // On one crowd

                case TechniqueKind.BlightedGrove:
                    Wave(position, Faded(color, 0.7f), lasting, radius, radius * 0.6f);
                    Fill(Fx.Vine, position, radius, 6, lasting, 0.1f, isStanding: true);
                    Fill(Fx.ShadowFlame, position, radius, 4, 0.5f, 0.1f, isStanding: true);
                    break;

                case TechniqueKind.SpearRain:
                    Wave(position, Faded(color, 0.7f), 0.35f, radius * 0.7f, radius);
                    AddArrowRain(position, radius, 8, Element.Dust, color);
                    break;

                case TechniqueKind.Wildfire:
                    Wave(position, Faded(color, 0.7f), lasting, radius * 0.8f, radius);
                    Fill(Fx.Flame, position, radius, 8, 0.5f, 0.12f, isStanding: true);
                    Fill(Fx.ThornSpike, position, radius, 4, 0.5f, 0.05f, isStanding: true);
                    break;

                case TechniqueKind.VoidRift:
                    Wave(position, color, 0.4f, radius, radius * 0.3f);
                    AddEffect(_art.Circle, position, 0f, new Color(0.09f, 0.05f, 0.15f, 0.75f), lasting, radius * 0.45f, radius * 0.4f);
                    Gather(Fx.Puff(Element.Arcane), position, radius, 7, 0.35f, null);
                    break;

                case TechniqueKind.ViperNest:
                    Wave(position, Faded(color, 0.7f), lasting, radius * 0.9f, radius);
                    for (int i = 0; i < 6; i++)
                    {
                        bool goesLeft = i % 2 == 0;
                        Play(Fx.Snake, position + Spot(i, 6, radius, turn), 0.45f, velocity: new Vector2(goesLeft ? -1.5f : 1.5f, 0f),
                            framesPerSecond: 14f, isMirrored: goesLeft);
                    }

                    Fill(Fx.Puff(Element.Nature), position, radius, 3, 0.4f, 0.1f);
                    break;

                case TechniqueKind.Whirlwind:
                case TechniqueKind.Cyclone:
                    Wave(position, Faded(color, 0.6f), 0.35f, radius, radius * 0.4f);
                    for (int i = 0; i < 3; i++) Swing(position, _time * 900f + i * 120f, radius, color, 0.28f);
                    for (int i = 0; i < 4; i++)
                    {
                        Vector2 way = OnCircle(turn + i * 90f);
                        Play(technique.Kind == TechniqueKind.Cyclone ? Fx.Leaf : Fx.Puff(Element.Dust), position + way * (radius * 0.7f), 0.35f,
                            velocity: new Vector2(-way.y, way.x) * 6f - way * 2f, framesPerSecond: 14f);
                    }

                    break;

                // One after the other

                case TechniqueKind.KissOfDeath:
                    // The cross marks the one who was struck, and the flames everyone who is cursed.
                    Area(position, color, 0.7f, radius);
                    Play(Fx.LightCut, position, 0.4f, tint: color);
                    Play(Fx.LightCut, position, 0.4f, 0.1f, tint: color, angle: 90f);
                    Play(Fx.Skull, position + new Vector2(0f, 1f), 1f, 0.1f, new Vector2(0f, 0.6f), order: ParticleOrder + 1);
                    Fill(Fx.ShadowFlame, position, radius, 10, 0.7f, 0.25f, isStanding: true);
                    break;

                case TechniqueKind.GiantSlayer:
                    var shot = new Vector2(5f, -5f);
                    Area(position, color, 0.6f, radius);
                    Ray(position - shot, shot, Element.Light, 0.45f, tint: color);
                    Play(Fx.Burst(Element.Fire), position, 0.45f);
                    AddSlam(position, radius, color);
                    break;

                case TechniqueKind.LastRites:
                    Area(position, color, 0.6f, radius);
                    Ray(position + new Vector2(0f, 5f), new Vector2(0f, -5f), Element.Holy, 0.6f);
                    Fill(Fx.Burst(Element.Holy), position, radius, 4, 0.5f, 0.1f);
                    Play(_soul, position + new Vector2(0f, 0.4f), 0.9f, 0.1f, new Vector2(0f, 1.8f), order: ParticleOrder + 1);
                    break;

                case TechniqueKind.FistOfThunder:
                    Strike(position);
                    AddSlam(position, radius, color);
                    for (int i = 0; i < 6; i++) Bolt(position, OnCircle(turn + i * 60f) * radius, 0.3f, 0.06f);
                    break;

                case TechniqueKind.ThousandCuts:
                    Streak(position, direction, Element.Light, 0.2f, color);
                    Play(Fx.LightCut, position + direction, 0.2f, tint: color, angle: turn);
                    break;

                case TechniqueKind.BloodFrenzy:
                    Streak(position, direction, Element.Blood, 0.25f);
                    Play(Fx.BloodCut, position + direction, 0.25f, angle: turn);
                    Spray(Fx.BloodDrop, position + direction, 3, 3.5f, isMinor: true);
                    break;

                case TechniqueKind.ChainLightning:
                    Bolt(position, direction, 0.35f);
                    Play(Fx.Burst(Element.Storm), position + direction, 0.25f);
                    Play(_note, position + direction + new Vector2(0f, 0.4f), 0.45f, velocity: new Vector2(0f, 1.2f), tint: color);
                    break;

                case TechniqueKind.Shadowflame:
                    Wave(position, Faded(color, 0.7f), 0.35f, radius * 0.6f, radius);
                    Fill(Fx.ShadowFlame, position, radius, 6, 0.45f, 0.1f, isStanding: true);
                    Play(Fx.Burst(Element.Shadow), position, 0.35f);
                    break;

                case TechniqueKind.BallLightning:
                    Streak(position, direction, Element.Light, technique.BeatSeconds * 2f, Faded(color, 0.8f));
                    Play(Fx.Burst(Element.Storm), position, technique.BeatSeconds, velocity: direction / technique.BeatSeconds,
                        framesPerSecond: 20f, order: ParticleOrder + 1);
                    AddBounce(position + direction, direction, technique.BeatSeconds, color);
                    for (int i = 0; i < 3; i++) Bolt(position + direction, OnCircle(turn + i * 120f) * radius, 0.2f, technique.BeatSeconds);
                    break;

                case TechniqueKind.RicochetShield:
                    Streak(position, direction, Element.Light, technique.BeatSeconds * 2f, Faded(color, 0.8f));
                    Play(Fx.Shield, position, technique.BeatSeconds, velocity: direction / technique.BeatSeconds, order: ParticleOrder + 1);
                    AddBounce(position + direction, direction, technique.BeatSeconds, color);
                    break;

                case TechniqueKind.AngrySwarm:
                    Wave(position, Faded(color, 0.5f), 0.3f, radius * 0.8f, radius);
                    for (int i = 0; i < 9; i++)
                    {
                        Vector2 flight = Random.insideUnitCircle * 4f;
                        Play(Fx.Bee, position + Spot(i, 9, radius, turn), 0.35f, velocity: flight, framesPerSecond: 20f, isMirrored: flight.x < 0f);
                    }

                    break;

                case TechniqueKind.Stampede:
                case TechniqueKind.GhostRiders:
                    DrawCharge(technique.Kind, color, position, team.Direction.ToUnity().normalized, radius);
                    break;

                // In lines

                case TechniqueKind.Sunlance:
                    Beam(position, direction, Element.Holy, 0.45f, team.BeatsLeft == technique.Beats);
                    // The beam is behind everyone, so a thin ray shows where it turns.
                    Streak(position, direction, Element.Holy, 0.35f);
                    AddBounce(position + direction, direction, 0f, color);
                    break;

                case TechniqueKind.BlackArrow:
                    Beam(position, direction, Element.Shadow, 0.45f);
                    FlyAlong(position, direction, 0.3f, color);
                    Fill(Fx.Puff(Element.Shadow), position + direction * 0.5f, radius, 4, 0.4f, 0.1f);
                    break;

                case TechniqueKind.DragonLance:
                    Beam(position, direction, Element.Fire, 0.3f);
                    for (int i = 0; i < 5; i++) Stand(Fx.Flame, position + direction * ((i + Random.value) / 5f), 0.4f, i * 0.02f);
                    break;

                case TechniqueKind.StormArrow:
                    Vector2 edge = new Vector2(-direction.y, direction.x).normalized * (radius * 0.6f);
                    Bolt(position + edge, direction, 0.25f);
                    Bolt(position - edge, direction, 0.25f);
                    Bolt(position, direction, 0.3f);
                    FlyAlong(position, direction, 0.25f, Color.white);
                    break;

                case TechniqueKind.Crossfire:
                    Streak(position, direction, Element.Light, technique.BeatSeconds * 1.8f, Faded(color, 0.8f));
                    FlyAlong(position, direction, technique.BeatSeconds, color);
                    AddBounce(position + direction, direction, technique.BeatSeconds, color);
                    break;

                case TechniqueKind.GrandFinale:
                    Streak(position, direction, Element.Light, 0.25f, color);
                    FlyAlong(position, direction, 0.25f, color);
                    break;

                case TechniqueKind.WhistlingArrows:
                    Streak(position, direction, Element.Light, 0.2f, color);
                    FlyAlong(position, direction, 0.22f, color);
                    Play(_note, position + direction, 0.35f, velocity: new Vector2(0f, 1f), tint: color);
                    break;

                case TechniqueKind.ChoirOfLight:
                    Streak(position, direction, Element.Holy, 0.35f);
                    Play(_note, position + direction, 0.4f, velocity: new Vector2(0f, 1f), tint: color);
                    break;

                case TechniqueKind.InfernalAxe:
                    // It turns with the sweep, so the blades cut ahead.
                    Play(Fx.Axe, position + direction * 0.6f, 0.16f, velocity: new Vector2(-direction.y, direction.x) * 2.6f, angle: Degrees(direction),
                        order: ParticleOrder + 1);
                    for (int i = 1; i <= 4; i++) Stand(Fx.Flame, position + direction * (i * 0.24f), 0.4f);
                    break;

                case TechniqueKind.StormSpear:
                    Bolt(position, direction, 0.22f);
                    Ray(position, direction, Element.Light, 0.18f, tint: color);
                    break;

                default:
                    Area(position, color, 0.45f, radius);
                    Fill(Fx.Burst(Element.Light), position, radius, 4, 0.45f, 0.1f, tint: color);
                    break;
            }
        }

        /// <summary>One step of a stampede or a ride.</summary>
        private void DrawCharge(TechniqueKind kind, Color color, Vector2 position, Vector2 way, float radius)
        {
            const float speed = 9f;
            var side = new Vector2(-way.y, way.x);
            Wave(position, Faded(color, 0.5f), 0.35f, radius * 0.7f, radius);
            for (int i = -1; i <= 1; i++)
            {
                Vector2 at = position + side * (i * radius * 0.6f) - way * (0.5f + Random.value * 0.5f);
                CompanionType runner = kind == TechniqueKind.GhostRiders ? CompanionType.Skeleton : CompanionType.Wolf;
                Play(_art.Companions[(int)runner], at, 0.3f, velocity: way * speed, tint: Faded(color, 0.9f), framesPerSecond: 12f,
                    isMirrored: way.x < 0f);

                Play(Fx.Puff(kind == TechniqueKind.GhostRiders ? Element.Shadow : Element.Dust), at, 0.4f);
            }
        }

        /// <summary>The floor of an area lights up as a wave runs to its edge.</summary>
        private void Area(Vector2 position, Color color, float seconds, float radius)
        {
            AddEffect(_art.Circle, position, 0f, Faded(color, 0.25f), seconds, radius * 0.7f, radius);
            Wave(position, color, seconds, radius * 0.7f, radius);
        }

        private static int CountAround(float radius, float unitsBetween) =>
            Mathf.Clamp(Mathf.RoundToInt(2f * Mathf.PI * radius / unitsBetween), 5, MostPieces);

        /// <summary>Everything flies from the edge to the middle.</summary>
        private void Gather(Sprite[] frames, Vector2 centre, float radius, int count, float seconds, Color? tint)
        {
            float turn = Random.Range(0f, 360f);
            for (int i = 0; i < count; i++)
            {
                Vector2 from = OnCircle(turn + i * 360f / count) * (radius * 0.9f);
                Play(frames, centre + from, seconds, velocity: from * (-0.85f / seconds), tint: tint);
            }
        }

        /// <summary>A ray as wide as the whole blow.</summary>
        private void Beam(Vector2 from, Vector2 direction, Element element, float seconds, bool isFromParty = true)
        {
            // It starts in front of the party, and behind everyone, or nobody could see the heroes.
            float gap = isFromParty ? Mathf.Min(1.3f, direction.magnitude * 0.5f) : 0f;
            Vector2 way = direction.normalized, start = from + way * gap;
            RoundRay(Fx.Beam(element), Fx.BeamTip(element), start, way * (direction.magnitude - gap), seconds, 0f, null, BacklightOrder);
        }

        /// <summary>Sparks where a ricochet turns. They fly back the way it came.</summary>
        private void AddBounce(Vector2 at, Vector2 direction, float delay, Color color)
        {
            Play(Fx.Puff(Element.Light), at, 0.22f, delay, tint: color, order: ParticleOrder + 1);
            float back = Degrees(-direction);
            for (int i = -1; i <= 1; i++)
                Play(Fx.Spark(Element.Light), at, 0.25f, delay, OnCircle(back + i * 40f) * 4f, tint: color, isMinor: true);
        }

        /// <summary>An arrow that flies through everything in a line.</summary>
        private void FlyAlong(Vector2 from, Vector2 direction, float seconds, Color color) =>
            Play(_arrow, from, seconds, velocity: direction / seconds, tint: color, angle: Degrees(direction), order: ParticleOrder + 1);

        /// <summary>Drops of water that splash on the floor.</summary>
        private void AddWater(Vector2 position, float radius, int count)
        {
            float turn = Random.Range(0f, 360f);
            for (int i = 0; i < count; i++)
                Drop(Fx.Spark(Element.Frost), position + Spot(i, count, radius, turn), new Vector2(-1f, -12f), Random.Range(0f, 0.3f), Element.Frost);
        }

        private static float Degrees(Vector2 direction) => Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;

        private static Vector2 OnCircle(float degrees) =>
            new Vector2(Mathf.Cos(degrees * Mathf.Deg2Rad), Mathf.Sin(degrees * Mathf.Deg2Rad));
    }
}

using System.Collections.Generic;
using DungeonCrawlers.Sim;
using UnityEngine;

namespace DungeonCrawlers.Game
{
    // The puzzle of a floor. All but the stone face lies on the floor, so that heroes walk over it.
    public sealed partial class CombatView
    {
        /// <summary>From its middle to a little past its outermost parts.</summary>
        private const float PuzzleRadius = 5f;

        /// <summary>From a single mirror, because these stand far apart.</summary>
        private const float MirrorRadius = 2f;

        private const float BeamWidth = 6f / SpriteSheet.PixelsPerUnit;

        private readonly List<SpriteRenderer> _puzzleParts = new List<SpriteRenderer>();
        private readonly List<SpriteRenderer> _puzzleGlows = new List<SpriteRenderer>();
        private readonly List<SpriteRenderer> _beams = new List<SpriteRenderer>();
        private readonly List<SpriteRenderer> _puzzleBacks = new List<SpriteRenderer>();
        private readonly List<SpriteRenderer> _puzzleFills = new List<SpriteRenderer>();
        private int _puzzlePartCount;
        private int _puzzleGlowCount;
        private int _beamCount;
        private int _puzzleBarCount;

        /// <summary>The party is busy with it. Anything drawn between its parts would be in the way.</summary>
        private static bool StandsInPuzzle(CombatSim sim) =>
            sim.Puzzle != null && !sim.Puzzle.IsOver && sim.Puzzle.DistanceTo(sim.PartyPosition) < (sim.Puzzle is MirrorPuzzle ? MirrorRadius : PuzzleRadius);

        private void DrawPuzzle(CombatSim sim)
        {
            _puzzlePartCount = _puzzleGlowCount = _beamCount = _puzzleBarCount = 0;
            Puzzle puzzle = sim.Puzzle;
            switch (puzzle)
            {
                case PlatePuzzle plates: DrawPlates(plates); break;
                case StonePuzzle stones: DrawStones(sim, stones); break;
                case MirrorPuzzle mirrors: DrawMirrors(sim, mirrors); break;
                case RiddlePuzzle _:
                    Vector2 face = puzzle.Position.ToUnity();
                    bool isAwake = puzzle.IsSolved || !puzzle.IsOver && (sim.PartyPosition - puzzle.Position).Length() < sim.Config.RiddleReach * 2f;
                    if (isAwake) AddGlow(face, sim.Config.RiddleReach, PuzzleInfo.Main, 0.14f);
                    AddPart(_art.StoneFace[puzzle.IsBroken ? 2 : isAwake ? 1 : 0], face, OrderFor(face));
                    break;
            }

            Match(_puzzleParts, _puzzlePartCount, null, "Puzzle", FlatOrder);
            Match(_puzzleGlows, _puzzleGlowCount, _art.Circle, "Puzzle glow", FloorOrder + 4);
            Match(_beams, _beamCount, _art.Square, "Beam", FlatOrder);
            Match(_puzzleBacks, _puzzleBarCount, _art.Square, "Puzzle back", EffectOrder + 10);
            Match(_puzzleFills, _puzzleBarCount, _art.Square, "Puzzle progress", EffectOrder + 11);
        }

        private void DrawPlates(PlatePuzzle puzzle)
        {
            for (int i = 0; i < puzzle.Plates.Count; i++)
            {
                bool isDown = puzzle.IsDown[i] || puzzle.IsSolved;
                Vector2 position = puzzle.Plates[i].ToUnity();
                if (isDown) AddGlow(position, 0.9f, UiKit.Gold, 0.25f);
                AddPart(_art.Plate[isDown ? 1 : 0], position, FloorOrder + 5);
            }

            if (!puzzle.IsSolved && puzzle.Progress > 0f) AddPuzzleBar(puzzle.Position.ToUnity() + new Vector2(0f, 2.1f), puzzle.Progress);
        }

        private void DrawStones(CombatSim sim, StonePuzzle puzzle)
        {
            Color color = puzzle.IsBroken ? new Color(0.45f, 0.45f, 0.5f) : Color.white;
            Vector2 middle = puzzle.Position.ToUnity();
            bool isWaiting = !puzzle.IsOver && !puzzle.IsSinging && !puzzle.IsListening;
            // The slab breathes until someone steps on it.
            if (isWaiting) AddGlow(middle, 1.3f, UiKit.Muted, 0.12f + 0.08f * Mathf.Sin(sim.Time * 4f));
            AddPart(_art.Slab[isWaiting || puzzle.IsSinging || puzzle.IsSolved ? 1 : 0], middle, FloorOrder + 5, color);
            for (int i = 0; i < puzzle.Stones.Length; i++)
            {
                Vector2 position = puzzle.Stones[i].ToUnity();
                bool isLit = puzzle.IsSolved || i == puzzle.Lit;
                if (isLit) AddGlow(position, 1.4f, PuzzleInfo.Stones[i], 0.4f);
                else if (i == puzzle.Hint) AddGlow(position, 1.1f, PuzzleInfo.Stones[i], 0.2f + 0.15f * Mathf.Sin(sim.Time * 8f));
                AddPart(_art.SongStones[i][isLit ? 1 : 0], position, FloorOrder + 5, color);
            }
        }

        private void DrawMirrors(CombatSim sim, MirrorPuzzle puzzle)
        {
            for (int i = 1; i < puzzle.Light.Count; i++)
            {
                Vector2 from = puzzle.Light[i - 1].ToUnity(), to = puzzle.Light[i].ToUnity();
                bool isLast = i == puzzle.Light.Count - 1;
                float flicker = 0.9f + 0.1f * Mathf.Sin(sim.Time * 9f + i);
                AddBeam(from, to, BeamWidth * 3f, new Color(PuzzleInfo.Light.r, PuzzleInfo.Light.g, PuzzleInfo.Light.b, 0.28f * flicker), FloorOrder + 6, isLast);
                AddBeam(from, to, BeamWidth, PuzzleInfo.Light, FloorOrder + 7, isLast);
            }

            AddPart(_art.Lamp, puzzle.Lamp.ToUnity(), FloorOrder + 8);
            AddPart(_art.Crystal[puzzle.IsSolved ? 1 : 0], puzzle.Crystal.ToUnity(), FloorOrder + 8);
            if (puzzle.IsSolved) AddGlow(puzzle.Crystal.ToUnity(), 1.8f, PuzzleInfo.Light, 0.35f);
            foreach (Mirror mirror in puzzle.Mirrors)
            {
                Vector2 position = mirror.Position.ToUnity();
                AddPart(_art.Mirror[mirror.IsRising ? 1 : 0], position, FloorOrder + 8);
                if (mirror.Progress > 0f) AddPuzzleBar(position + new Vector2(0f, 1.15f), mirror.Progress);
            }
        }

        private void AddPart(Sprite sprite, Vector2 position, int order, Color? color = null)
        {
            if (_puzzlePartCount == _puzzleParts.Count) _puzzleParts.Add(NewRenderer(sprite, "Puzzle", order));
            SpriteRenderer view = _puzzleParts[_puzzlePartCount++];
            view.sprite = sprite;
            view.sortingOrder = order;
            view.color = color ?? Color.white;
            view.transform.position = position;
        }

        private void AddGlow(Vector2 position, float radius, Color color, float strength)
        {
            if (_puzzleGlowCount == _puzzleGlows.Count) _puzzleGlows.Add(NewRenderer(_art.Circle, "Puzzle glow", FloorOrder + 4));
            color.a = strength;
            PlaceShape(_puzzleGlows[_puzzleGlowCount++], _art.Circle, position, radius, color);
        }

        /// <summary>Light only runs along the rows and columns of the puzzle.</summary>
        /// <param name="isLast">It ends exactly there, at a wall. Otherwise it reaches half its width further, which fills the corner at a mirror.</param>
        private void AddBeam(Vector2 from, Vector2 to, float width, Color color, int order, bool isLast)
        {
            if (isLast) to -= (to - from).normalized * (width * 0.5f);
            if (_beamCount == _beams.Count) _beams.Add(NewRenderer(_art.Square, "Beam", order));
            SpriteRenderer view = _beams[_beamCount++];
            view.sortingOrder = order;
            view.color = color;
            view.transform.position = (from + to) * 0.5f;
            view.transform.localScale = new Vector3(Mathf.Abs(to.x - from.x) + width, Mathf.Abs(to.y - from.y) + width, 1f);
        }

        private void AddPuzzleBar(Vector2 position, float progress)
        {
            if (_puzzleBarCount == _puzzleBacks.Count)
            {
                _puzzleBacks.Add(NewRenderer(_art.Square, "Puzzle back", EffectOrder + 10));
                _puzzleFills.Add(NewRenderer(_art.Square, "Puzzle progress", EffectOrder + 11));
            }

            SpriteRenderer back = _puzzleBacks[_puzzleBarCount], fill = _puzzleFills[_puzzleBarCount++];
            back.color = new Color(0f, 0f, 0f, 0.75f);
            back.transform.position = position;
            back.transform.localScale = new Vector3(1.6f, 0.26f, 1f);
            fill.color = PuzzleInfo.Main;
            fill.transform.position = position - new Vector2(0.75f * (1f - progress), 0f);
            fill.transform.localScale = new Vector3(1.5f * progress, 0.16f, 1f);
        }

        /// <returns>False if the event is about something else.</returns>
        private bool ReadPuzzleEvent(CombatSim sim, in SimEvent simEvent)
        {
            Vector2 position = simEvent.Position.ToUnity();
            switch (simEvent.Type)
            {
                case SimEventType.PuzzleFound:
                    AddEffect(_art.Ring, position, 0f, PuzzleInfo.Main, 0.9f, 0.3f, 4f);
                    return true;
                case SimEventType.PlatePressed:
                    AddEffect(_art.Ring, position, 0f, UiKit.Gold, 0.3f, 0.5f, 0.9f);
                    return true;
                case SimEventType.FigureDone:
                    Wave(position, UiKit.Gold, 0.5f, 0.4f, 2.5f);
                    Rise(Fx.Spark(Element.Holy), position, 8, 0.9f, width: 1.2f);
                    return true;
                case SimEventType.StoneSang:
                case SimEventType.StoneStruck:
                    Color note = PuzzleInfo.Stones[simEvent.Subject];
                    AddEffect(_art.Ring, position, 0f, note, 0.5f, 0.4f, 1.6f);
                    if (simEvent.Type == SimEventType.StoneStruck) Rise(Fx.Spark(Element.Light), position, 6, 0.8f, note, 0.7f);
                    return true;
                case SimEventType.MirrorTurned:
                    AddEffect(_art.Ring, position, 0f, PuzzleInfo.Light, 0.35f, 0.4f, 1.1f);
                    return true;
                case SimEventType.PuzzleFailed:
                    _shakeUntil = Time.time + 0.3f;
                    Wave(position, MapInfo.Armed, 0.6f, 0.4f, simEvent.Radius);
                    return true;
                case SimEventType.PuzzleSolved:
                    Wave(position, PuzzleInfo.Light, 0.8f, 0.4f, simEvent.Radius * 1.6f);
                    Rise(Fx.Spark(Element.Holy), position, 14, 1.2f, width: 2f);
                    return true;
                case SimEventType.PuzzleHelped:
                case SimEventType.RiddleAsked:
                    return true;
                default:
                    return false;
            }
        }
    }
}

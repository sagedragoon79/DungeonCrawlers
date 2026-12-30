using System.Collections.Generic;
using DungeonCrawlers.Sim;
using UnityEngine;

namespace DungeonCrawlers.Game
{
    // What makes a dungeon look different every five depths: less light, fewer lamps on the walls, and other things on the floor.
    public sealed partial class CombatView
    {
        /// <summary>The light on stone, for each look. Heroes, enemies and warnings keep theirs, so they only stand out more.</summary>
        private static readonly Color[] StoneLight = { Lit(1f), Lit(0.96f), Lit(0.92f), Lit(0.78f), Lit(0.86f) };

        /// <summary>Walls shorter than this never have a lamp, and long ones have one for each of these many cells.</summary>
        private static readonly int[] CellsPerLamp = { 7, 9, 10, 15, 12 };

        /// <summary>One in this many free places has something lying on it.</summary>
        private static readonly int[] PlacesPerDecal = { 5, 3, 3, 2, 3 };

        /// <summary>The floor is searched in squares of this many cells.</summary>
        private const int DecalGrid = 4;
        private const float LampFrames = 7f;

        private readonly List<SpriteRenderer> _decals = new List<SpriteRenderer>();
        private readonly List<SpriteRenderer> _lamps = new List<SpriteRenderer>();
        private readonly List<SpriteRenderer> _lampGlows = new List<SpriteRenderer>();
        private int _lampFrame;

        private static Color Lit(float share) => new Color(share, share, share, 1f);

        /// <summary>Always the same for the same map, so nothing jumps when a wall gives way.</summary>
        private void Decorate(CombatSim sim, int kind, int look)
        {
            DungeonMap map = sim.Map;
            int lamps = 0, decals = 0;
            for (int y = 1; y < map.Height - 1; y++)
            {
                int start = 0;
                for (int x = 0; x <= map.Width; x++)
                {
                    if (x < map.Width && PartAt(map, x, y) == WallPart.Face && !HasDoor(map, x, y)) continue;
                    // Lamps share the wall evenly.
                    int length = x - start, count = length / CellsPerLamp[look];
                    if (count == 0 && look == 0 && length >= 4) count = 1;
                    for (int i = 0; i < count; i++) AddLamp(map.CentreOf(start + (2 * i + 1) * length / (2 * count), y).ToUnity());
                    start = x + 1;
                }
            }

            Sprite[] pictures = _art.Decals[kind][look];
            for (int gy = 0; gy < map.Height / DecalGrid; gy++)
            for (int gx = 0; gx < map.Width / DecalGrid; gx++)
            {
                int dice = Mix(gx, gy);
                if (dice % PlacesPerDecal[look] != 0) continue;
                int x = gx * DecalGrid + dice / 7 % DecalGrid, y = gy * DecalGrid + dice / 31 % DecalGrid;
                if (!IsBare(sim, x, y)) continue;
                if (decals == _decals.Count) _decals.Add(NewRenderer(null, "Decal"));
                SpriteRenderer view = _decals[decals++];
                view.sprite = pictures[dice / 127 % pictures.Length];
                view.flipX = dice / 511 % 2 == 0;
                view.color = StoneLight[look];
                view.sortingOrder = FloorOrder + 1;
                view.transform.position = map.CentreOf(x, y).ToUnity();
            }

            Match(_decals, decals, null, "Decal", FloorOrder + 1);
            Match(_lamps, lamps, null, "Wall lamp", FloorOrder + 3);
            Match(_lampGlows, lamps, _art.Glow, "Wall lamp glow", FloorOrder + 4);
            _lampFrame = -1;

            void AddLamp(Vector2 position)
            {
                if (lamps == _lamps.Count)
                {
                    _lamps.Add(NewRenderer(null, "Wall lamp", FloorOrder + 3));
                    _lampGlows.Add(NewRenderer(_art.Glow, "Wall lamp glow", FloorOrder + 4));
                }

                _lamps[lamps].transform.position = position;
                Color glow = _art.LampGlows[kind];
                glow.a = 0.26f;
                _lampGlows[lamps].color = glow;
                _lampGlows[lamps].transform.position = position - new Vector2(0f, 0.3f);
                _lampGlows[lamps++].transform.localScale = Vector3.one * GameArt.GlowReach;
            }
        }

        private void DrawLamps(CombatSim sim)
        {
            Sprite[] frames = _art.WallLamps[(int)sim.Config.Dungeon.Kind];
            int frame = (int)(sim.Time * LampFrames);
            if (frame == _lampFrame) return;
            _lampFrame = frame;
            for (int i = 0; i < _lamps.Count; i++) _lamps[i].sprite = frames[(frame + i) % frames.Length];
        }

        /// <summary>A lamp must not hide the crack of a hidden door, or hang on a door.</summary>
        private static bool HasDoor(DungeonMap map, int x, int y)
        {
            foreach (MapDoor door in map.Doors)
                if (x >= door.Cells.X - 1 && x <= door.Cells.Right && y >= door.Cells.Y - 1 && y <= door.Cells.Top) return true;
            return false;
        }

        /// <summary>Floor with nothing on it that matters, and nothing around it.</summary>
        private bool IsBare(CombatSim sim, int x, int y)
        {
            DungeonMap map = sim.Map;
            if (x < 1 || y < 1 || x >= map.Width - 1 || y >= map.Height - 1) return false;
            for (int dy = -1; dy <= 1; dy++)
            for (int dx = -1; dx <= 1; dx++)
                if (!IsFloor(map, x + dx, y + dy) || map.FurnitureAt(x + dx, y + dy) != Furniture.None || IsSpecialFloor(map, x + dx, y + dy)) return false;

            System.Numerics.Vector2 place = map.CentreOf(x, y);
            foreach (Trap trap in sim.Traps)
                if (System.Numerics.Vector2.Distance(trap.Position, place) < 2.5f) return false;
            MapRoom puzzle = map.PuzzleRoom;
            return puzzle == null || x < puzzle.Cells.X || x >= puzzle.Cells.Right || y < puzzle.Cells.Y || y >= puzzle.Cells.Top;
        }

        /// <summary>A number that looks random, but is the same for the same place.</summary>
        private static int Mix(int x, int y)
        {
            unchecked
            {
                uint mixed = (uint)(x * 73856093 ^ y * 19349663) * 2654435761u;
                return (int)((mixed ^ mixed >> 15) & 0x7fffffff);
            }
        }
    }
}

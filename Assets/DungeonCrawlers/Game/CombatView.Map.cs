using System;
using System.Collections.Generic;
using DungeonCrawlers.Sim;
using UnityEngine;

namespace DungeonCrawlers.Game
{
    // Walls, doors, gates, the key, the spring and traps of a dungeon with more than one room, and the dark over what nobody has seen yet.
    public sealed partial class CombatView
    {
        /// <summary>Below the darkness of a torch run and every bar, but over everything that stands in the dungeon.</summary>
        private const int FogOrder = EffectOrder - 2;

        /// <summary>Cells around the map that are always dark, so the edge of the picture never shows.</summary>
        private const int FogBorder = 16;

        /// <summary>How dark it is where the party has been but cannot see now, from 0 to 1.</summary>
        private const float RememberedFog = 0.5f;

        /// <summary>How much of the dark lifts in a second.</summary>
        private const float FogSpeed = 4f;

        /// <summary>The bright edge along the top of a wall, in units.</summary>
        private const float RimWidth = 3f / SpriteSheet.PixelsPerUnit;
        private const float ShadowHeight = 10f / SpriteSheet.PixelsPerUnit;
        private const float SprungSeconds = 0.4f;

        private static readonly Color Rock = new Color32(0x18, 0x14, 0x25, 0xff);

        private enum WallPart : byte
        {
            /// <summary>Floor, or rock that is too far from any floor to be seen.</summary>
            None,

            /// <summary>The side of a wall that faces the player, right above the floor.</summary>
            Face,
            Top
        }

        private readonly List<SpriteRenderer> _rock = new List<SpriteRenderer>();
        private readonly List<SpriteRenderer> _faces = new List<SpriteRenderer>();
        private readonly List<SpriteRenderer> _tops = new List<SpriteRenderer>();
        private readonly List<SpriteRenderer> _rims = new List<SpriteRenderer>();
        private readonly List<SpriteRenderer> _shadows = new List<SpriteRenderer>();
        private readonly List<SpriteRenderer> _basins = new List<SpriteRenderer>();
        private readonly List<SpriteRenderer> _furniture = new List<SpriteRenderer>();
        private readonly List<SpriteRenderer> _doors = new List<SpriteRenderer>();
        private readonly List<SpriteRenderer> _padlocks = new List<SpriteRenderer>();
        private readonly List<SpriteRenderer> _wallCracks = new List<SpriteRenderer>();
        private readonly List<SpriteRenderer> _gates = new List<SpriteRenderer>();
        private readonly List<SpriteRenderer> _sleepSigns = new List<SpriteRenderer>();
        private readonly List<SpriteRenderer> _traps = new List<SpriteRenderer>();
        private readonly List<SpriteRenderer> _trapRings = new List<SpriteRenderer>();
        private readonly List<SpriteRenderer> _trapWarnings = new List<SpriteRenderer>();
        private readonly List<SpriteRenderer> _trapEdges = new List<SpriteRenderer>();
        private readonly List<SpriteRenderer> _trapBacks = new List<SpriteRenderer>();
        private readonly List<SpriteRenderer> _trapFills = new List<SpriteRenderer>();
        private readonly List<float> _sprungUntil = new List<float>();
        private readonly List<CellRect> _runs = new List<CellRect>();
        private SpriteRenderer _key;
        private SpriteRenderer _keyGlow;
        private SpriteRenderer _spring;
        private SpriteRenderer _springGlow;
        private SpriteRenderer _fog;
        private Texture2D _fogTexture;
        private Color32[] _fogPixels;
        private float[] _fogNow;
        private float[] _fogGoal;
        private WallPart[] _parts;

        /// <summary>
        /// The floor that can be reached so far. The rest looks like solid rock, or the shape of a wall would give away
        /// that there is something behind it.
        /// </summary>
        private bool[] _reached;
        private readonly Queue<(int X, int Y)> _toVisit = new Queue<(int X, int Y)>();
        private DungeonMap _shownMap;
        private int _shownVersion;
        private int _shownSight;

        /// <summary>Pixels of the fog on their way to another brightness.</summary>
        private List<int> _fogMoves = new List<int>();
        private List<int> _stillMoves = new List<int>();

        private void BuildMap()
        {
            _key = NewRenderer(_art.Key, "Key", GroundOrder + 6);
            _keyGlow = NewRenderer(_art.Circle, "Key glow", GroundOrder + 4);
            _spring = NewRenderer(_art.Spring[0], "Spring", FloorOrder + 5);
            _springGlow = NewRenderer(_art.Circle, "Spring glow", FloorOrder + 4);
            _fog = NewRenderer(null, "Fog", FogOrder);
        }

        // The building itself

        /// <summary>Draws the walls again after one of them gave way. Does nothing most of the time.</summary>
        private void DrawMap(CombatSim sim)
        {
            DungeonMap map = sim.Map;
            if (map != _shownMap)
            {
                _shownMap = map;
                _shownVersion = _shownSight = -1;
                _sprungUntil.Clear();
                BeginFog(map);
            }

            bool isOneRoom = map == null;
            foreach (SpriteRenderer wall in _walls) wall.enabled = isOneRoom;
            _key.enabled = _keyGlow.enabled = !isOneRoom && sim.KeyIsHere && sim.KeyIsFound;
            DrawTraps(sim);
            DrawSpring(sim);
            DrawPuzzle(sim);
            DrawSleepers(sim);
            DrawDesign(sim);
            if (isOneRoom)
            {
                foreach (List<SpriteRenderer> pool in new[] { _rock, _faces, _tops, _rims, _shadows, _basins, _shoreCorners, _furniture, _doors, _padlocks, _wallCracks, _gates, _decals, _lamps, _lampGlows, _iceFloor, _banks, _movingFloor[0], _movingFloor[1], _movingFloor[2], _movingFloor[3] })
                    Match(pool, 0, null, "", 0);
                return;
            }

            if (_shownVersion != map.WallVersion || _shownSecrets != sim.SecretsFound)
            {
                _shownVersion = map.WallVersion;
                _shownSecrets = sim.SecretsFound;
                _shownSight = -1;
                RaiseWalls(sim);
            }

            DrawDoors(map);
            DrawLamps(sim);
            DrawGates(map);
            DrawFog(map);
            if (!_key.enabled) return;
            Vector2 key = sim.KeyPosition.ToUnity();
            _key.transform.position = key + new Vector2(0f, 0.15f + 0.1f * Mathf.Sin(sim.Time * 4f));
            _keyGlow.transform.position = key;
            _keyGlow.transform.localScale = Vector3.one * 0.8f;
            _keyGlow.color = UiKit.Gold * new Color(1f, 1f, 1f, 0.35f);
        }

        private void RaiseWalls(CombatSim sim)
        {
            DungeonMap map = sim.Map;
            int kind = (int)sim.Config.Dungeon.Kind, look = Depths.LookOf(sim.DepthHere);
            FindFloor(map, sim.PartyPosition);
            _parts = new WallPart[map.Width * map.Height];
            for (int y = 0; y < map.Height; y++)
            for (int x = 0; x < map.Width; x++)
                _parts[y * map.Width + x] = PartOf(map, x, y);

            // The floor lies under everything, so its pattern runs on from room to room.
            FindRuns(map, (x, y) => !IsFloor(map, x, y) && PartAt(map, x, y) == WallPart.None);
            Lay(map, _rock, _art.Square, "Rock", FloorOrder + 1, false, Rock);
            FindRuns(map, (x, y) => PartAt(map, x, y) == WallPart.Face);
            Lay(map, _faces, _art.Walls[kind][look], "Wall", FloorOrder + 1, true, StoneLight[look]);
            FindRuns(map, (x, y) => PartAt(map, x, y) == WallPart.Top);
            Lay(map, _tops, _art.WallTops[kind][look], "Wall top", FloorOrder + 1, true, StoneLight[look]);
            FindRuns(map, (x, y) => IsFloor(map, x, y) && !IsFloor(map, x, y + 1), 1);
            Lay(map, _shadows, _art.Square, "Wall shadow", FloorOrder + 2, false, new Color(0f, 0f, 0f, 0.35f));
            // Only the upper third of the cell, right below the wall.
            foreach (SpriteRenderer shadow in _shadows)
            {
                shadow.transform.localScale = new Vector3(shadow.transform.localScale.x, ShadowHeight, 1f);
                shadow.transform.position += new Vector3(0f, (1f - ShadowHeight) * 0.5f, 0f);
            }

            RaiseRims(map, _art.RimColors[kind][look] * StoneLight[look]);
            Furnish(map);
            LayFloors(map, look);
            Decorate(sim, kind, look);
        }

        private readonly List<SpriteRenderer> _shoreCorners = new List<SpriteRenderer>();

        private void Furnish(DungeonMap map)
        {
            // A lake is one large picture inside its shore.
            FindRuns(map, (x, y) => map.FurnitureAt(x, y) == Furniture.Water && IsInside(map, x, y));
            Lay(map, _basins, _art.Furniture[(int)Furniture.Water][0], "Water", FloorOrder + 1, true, Color.white);

            int count = 0;
            for (int y = 0; y < map.Height; y++)
            for (int x = 0; x < map.Width; x++)
            {
                Furniture piece = map.FurnitureAt(x, y);
                if (piece <= Furniture.Upper || !IsFloor(map, x, y) || piece == Furniture.Water && IsInside(map, x, y)) continue;
                if (count == _furniture.Count) _furniture.Add(NewRenderer(null, "Furniture"));
                SpriteRenderer view = _furniture[count++];
                Sprite[] frames = _art.Furniture[(int)piece];
                bool isFlat = piece >= Furniture.Pit && piece <= Furniture.Water;
                bool Goes(int dx, int dy) => map.FurnitureAt(x + dx, y + dy) == piece;
                view.sprite = frames[isFlat ? (Goes(0, 1) ? 0 : 1) + (Goes(1, 0) ? 0 : 2) + (Goes(0, -1) ? 0 : 4) + (Goes(-1, 0) ? 0 : 8)
                    : piece == Furniture.Shelf || piece == Furniture.Table || piece == Furniture.Pew ? Goes(-1, 0) ? Goes(1, 0) ? 2 : 3 : Goes(1, 0) ? 1 : 0
                    : (x * 7 + y * 13 + x * y) % frames.Length];
                Vector2 middle = map.CentreOf(x, y).ToUnity();
                view.transform.position = isFlat ? middle : middle - new Vector2(0f, 0.4f);
                view.sortingOrder = isFlat ? FloorOrder + 1 : OrderFor(middle);
            }

            Match(_furniture, count, null, "Furniture", 0);
            RoundCorners(map);
        }

        /// <summary>Where a shore turns inwards, the last piece of its rim lies in a cell that has no rim of its own.</summary>
        private void RoundCorners(DungeonMap map)
        {
            int count = 0;
            for (int y = 1; y < map.Height - 1; y++)
            for (int x = 1; x < map.Width - 1; x++)
            {
                Furniture piece = map.FurnitureAt(x, y);
                if (piece < Furniture.Pit || piece > Furniture.Water || !IsFloor(map, x, y)) continue;
                for (int corner = 0; corner < 4; corner++)
                {
                    int dx = corner % 2 == 0 ? -1 : 1, dy = corner < 2 ? 1 : -1;
                    if (map.FurnitureAt(x + dx, y) != piece || map.FurnitureAt(x, y + dy) != piece || map.FurnitureAt(x + dx, y + dy) == piece) continue;
                    if (count == _shoreCorners.Count) _shoreCorners.Add(NewRenderer(null, "Shore corner", FloorOrder + 2));
                    SpriteRenderer view = _shoreCorners[count++];
                    view.sprite = _art.ShoreCorners[(int)piece][corner];
                    view.transform.position = map.CentreOf(x, y).ToUnity();
                }
            }

            Match(_shoreCorners, count, null, "Shore corner", FloorOrder + 2);
        }

        /// <summary>The same thing lies on all four sides.</summary>
        private static bool IsInside(DungeonMap map, int x, int y)
        {
            Furniture piece = map.FurnitureAt(x, y);
            return x > 0 && y > 0 && x < map.Width - 1 && y < map.Height - 1 && map.FurnitureAt(x + 1, y) == piece && map.FurnitureAt(x - 1, y) == piece &&
                   map.FurnitureAt(x, y + 1) == piece && map.FurnitureAt(x, y - 1) == piece;
        }

        private void FindFloor(DungeonMap map, System.Numerics.Vector2 party)
        {
            _reached = new bool[map.Width * map.Height];
            System.Numerics.Vector2 cell = party - map.Corner;
            Visit((int)cell.X, (int)cell.Y);
            foreach (System.Numerics.Vector2 portal in map.Portals) Visit((int)(portal.X - map.Corner.X), (int)(portal.Y - map.Corner.Y));
            while (_toVisit.Count > 0)
            {
                (int x, int y) = _toVisit.Dequeue();
                Visit(x + 1, y);
                Visit(x - 1, y);
                Visit(x, y + 1);
                Visit(x, y - 1);
            }

            void Visit(int x, int y)
            {
                if (!map.IsFloor(x, y) || _reached[y * map.Width + x]) return;
                _reached[y * map.Width + x] = true;
                _toVisit.Enqueue((x, y));
            }
        }

        private bool IsFloor(DungeonMap map, int x, int y) => map.IsFloor(x, y) && _reached[y * map.Width + x];

        private WallPart PartOf(DungeonMap map, int x, int y)
        {
            if (IsFloor(map, x, y)) return WallPart.None;
            if (IsFloor(map, x, y - 1)) return WallPart.Face;
            // A face hides one more row of floor below it, so the top of the wall starts two rows up.
            for (int dy = -2; dy <= 1; dy++)
            for (int dx = -1; dx <= 1; dx++)
                if (IsFloor(map, x + dx, y + dy)) return WallPart.Top;
            return WallPart.None;
        }

        private WallPart PartAt(DungeonMap map, int x, int y) =>
            x < 0 || y < 0 || x >= map.Width || y >= map.Height ? WallPart.None : _parts[y * map.Width + x];

        /// <summary>Thin light lines where the top of a wall ends, or dark stone would run into dark floor.</summary>
        private void RaiseRims(DungeonMap map, Color color)
        {
            int count = 0;
            bool IsEdge(int x, int y, int dx, int dy) =>
                PartAt(map, x, y) == WallPart.Top && (IsFloor(map, x + dx, y + dy) || PartAt(map, x + dx, y + dy) == WallPart.Face);

            foreach ((int dx, int dy) in new[] { (0, 1), (0, -1), (1, 0), (-1, 0) })
            {
                int lines = dy != 0 ? map.Height : map.Width, length = dy != 0 ? map.Width : map.Height;
                for (int line = 0; line < lines; line++)
                for (int start = 0; start < length; start++)
                {
                    int end = start;
                    while (end < length && (dy != 0 ? IsEdge(end, line, dx, dy) : IsEdge(line, end, dx, dy))) end++;
                    if (end == start) continue;
                    if (count == _rims.Count) _rims.Add(NewRenderer(_art.Square, "Wall rim", FloorOrder + 2));
                    SpriteRenderer rim = _rims[count++];
                    float along = (start + end) * 0.5f, across = line + 0.5f + (dx + dy) * (0.5f - RimWidth * 0.5f);
                    Vector2 corner = map.Corner.ToUnity();
                    rim.transform.position = corner + (dy != 0 ? new Vector2(along, across) : new Vector2(across, along));
                    rim.transform.localScale = dy != 0 ? new Vector3(end - start, RimWidth, 1f) : new Vector3(RimWidth, end - start, 1f);
                    rim.color = color;
                    start = end;
                }
            }

            Match(_rims, count, _art.Square, "Wall rim", FloorOrder + 2);
        }

        /// <summary>Covers all cells that fit with as few rectangles as a simple search finds.</summary>
        private void FindRuns(DungeonMap map, Func<int, int, bool> fits, int highest = int.MaxValue)
        {
            _runs.Clear();
            var isTaken = new bool[map.Width * map.Height];
            bool IsFree(int x, int y) => !isTaken[y * map.Width + x] && fits(x, y);
            for (int y = 0; y < map.Height; y++)
            for (int x = 0; x < map.Width; x++)
            {
                if (!IsFree(x, y)) continue;
                int width = 1, height = 1;
                while (x + width < map.Width && IsFree(x + width, y)) width++;
                while (height < highest && y + height < map.Height && IsRowFree(x, y + height, width)) height++;
                for (int row = y; row < y + height; row++) Array.Fill(isTaken, true, row * map.Width + x, width);
                _runs.Add(new CellRect(x, y, width, height));
            }

            bool IsRowFree(int x, int y, int width)
            {
                for (int i = 0; i < width; i++)
                    if (!IsFree(x + i, y)) return false;
                return true;
            }
        }

        /// <summary>Places one picture on each of the rectangles found before.</summary>
        /// <param name="isTiled">Repeats the picture instead of stretching it.</param>
        private void Lay(DungeonMap map, List<SpriteRenderer> pool, Sprite sprite, string label, int order, bool isTiled, Color color)
        {
            Match(pool, _runs.Count, sprite, label, order);
            for (int i = 0; i < _runs.Count; i++)
            {
                pool[i].color = color;
                Cover(pool[i], sprite, map, _runs[i], isTiled);
            }
        }

        private static void Cover(SpriteRenderer view, Sprite sprite, DungeonMap map, CellRect cells, bool isTiled)
        {
            var size = new Vector2(cells.Width, cells.Height);
            view.sprite = sprite;
            view.transform.position = map.MinOf(cells).ToUnity() + size * 0.5f;
            if (isTiled)
            {
                view.drawMode = SpriteDrawMode.Tiled;
                view.size = size;
            }
            else view.transform.localScale = new Vector3(size.x, size.y, 1f);
        }

        // Doors, gates, the spring, sleepers and traps

        private void DrawDoors(DungeonMap map)
        {
            int locked = 0, hidden = 0;
            foreach (MapDoor door in map.Doors)
            {
                if (door.IsOpen) continue;
                Vector2 middle = door.Position.ToUnity();
                if (door.IsSecret)
                {
                    // Like any other wall until someone finds the crack.
                    if (!door.IsFound) continue;
                    if (hidden == _wallCracks.Count) _wallCracks.Add(NewRenderer(_art.WallCrack, "Wall crack", FloorOrder + 3));
                    _wallCracks[hidden++].transform.position = middle;
                    continue;
                }

                if (locked == _doors.Count)
                {
                    _doors.Add(NewRenderer(_art.DoorLeaf, "Door", FloorOrder + 3));
                    _padlocks.Add(NewRenderer(_art.Padlock, "Padlock", FloorOrder + 4));
                }

                Cover(_doors[locked], _art.DoorLeaf, map, door.Cells, true);
                _padlocks[locked++].transform.position = middle;
            }

            Match(_doors, locked, _art.DoorLeaf, "Door", FloorOrder + 3);
            Match(_padlocks, locked, _art.Padlock, "Padlock", FloorOrder + 4);
            Match(_wallCracks, hidden, _art.WallCrack, "Wall crack", FloorOrder + 3);
        }

        private void DrawGates(DungeonMap map)
        {
            // The bars hang on the floor's side of everyone, because nobody can stand in them.
            Match(_gates, map.Gates.Count, null, "Gate", FloorOrder + 3);
            for (int i = 0; i < map.Gates.Count; i++)
            {
                MapGate gate = map.Gates[i];
                bool isTurned = gate.IsSideways && !gate.IsShut;
                Sprite sprite = gate.IsBroken ? _art.GateBroken : !gate.IsShut ? _art.GateSlot : gate.IsSideways ? _art.GateSide : _art.GateBars;
                Cover(_gates[i], sprite, map, gate.Cells, true);
                // The sill is drawn for a hallway that leads up.
                if (isTurned) _gates[i].size = new Vector2(gate.Cells.Height, gate.Cells.Width);
                _gates[i].transform.rotation = Quaternion.Euler(0f, 0f, isTurned ? 90f : 0f);
            }
        }

        private void DrawSpring(CombatSim sim)
        {
            bool isHere = sim.Map != null && sim.SpringPosition.HasValue;
            _spring.enabled = isHere;
            _springGlow.enabled = isHere && !sim.SpringIsDry;
            if (!isHere) return;
            Vector2 position = sim.SpringPosition.Value.ToUnity();
            _spring.sprite = _art.Spring[sim.SpringIsDry ? 1 : 0];
            _spring.transform.position = position;
            Color glow = MapInfo.Spring;
            glow.a = 0.1f + 0.05f * Mathf.Sin(sim.Time * 2.5f);
            PlaceShape(_springGlow, _art.Circle, position, sim.Config.SpringReach, glow);
        }

        private void DrawSleepers(CombatSim sim)
        {
            int count = 0;
            foreach (Enemy enemy in sim.Enemies)
            {
                if (!enemy.IsAsleep) continue;
                if (count == _sleepSigns.Count) _sleepSigns.Add(NewRenderer(_art.Sleep, "Sleep", EffectOrder - 3));
                // Each one breathes in its own time.
                float breath = Mathf.Repeat(sim.Time * 0.5f + enemy.Id * 0.37f, 1f);
                SpriteRenderer sign = _sleepSigns[count++];
                sign.transform.position = enemy.Position.ToUnity() + new Vector2(0.2f + 0.2f * breath, enemy.Radius + 0.45f + 0.4f * breath);
                // Clear for most of a breath, and gone just before the next one.
                sign.color = new Color(1f, 1f, 1f, Mathf.Clamp01((1f - breath) * 5f));
            }

            Match(_sleepSigns, count, _art.Sleep, "Sleep", EffectOrder - 3);
        }

        private void DrawTraps(CombatSim sim)
        {
            IReadOnlyList<Trap> traps = sim.Traps;
            Match(_traps, traps.Count, null, "Trap", FloorOrder + 5);
            Match(_trapRings, traps.Count, _art.Ring, "Trap reach", GroundOrder + 1);
            Match(_trapWarnings, traps.Count, _art.Circle, "Trap warning", GroundOrder + 4);
            Match(_trapEdges, traps.Count, _art.Ring, "Trap warning edge", DangerEdgeOrder);
            Match(_trapBacks, traps.Count, _art.Square, "Trap back", EffectOrder + 10);
            Match(_trapFills, traps.Count, _art.Square, "Trap progress", EffectOrder + 11);
            while (_sprungUntil.Count < traps.Count) _sprungUntil.Add(0f);
            for (int i = 0; i < traps.Count; i++)
            {
                Trap trap = traps[i];
                Vector2 position = trap.Position.ToUnity();
                bool isSprung = sim.Time < _sprungUntil[i], isSpent = trap.IsDisarmed && trap.Charges == 0 && !isSprung;
                _traps[i].enabled = trap.IsFound;
                _traps[i].sprite = _art.Traps[(int)trap.Kind][isSprung ? 1 : 0];
                _traps[i].color = isSpent ? new Color(0.45f, 0.45f, 0.5f) : Color.white;
                _traps[i].transform.position = position;

                Color ring = trap.IsDisarmed ? MapInfo.Rebuilt : MapInfo.Armed;
                ring.a = 0.55f;
                _trapRings[i].enabled = trap.IsFound && !isSpent;
                PlaceShape(_trapRings[i], _art.Ring, position, sim.Config.TrapRadius, ring);

                _trapWarnings[i].enabled = trap.Warning > 0f;
                float grown = 1f - Mathf.Clamp01(trap.Warning / sim.Config.TrapWarningSeconds);
                ring.a = 0.45f;
                PlaceShape(_trapWarnings[i], _art.Circle, position, Mathf.Lerp(0.3f, 1f, grown) * sim.Config.TrapRadius, ring);
                _trapEdges[i].enabled = false;
                if (trap.Warning > 0f) DrawRound(_trapEdges[i], position, sim.Config.TrapRadius, ring);

                bool showProgress = trap.IsFound && !trap.IsDisarmed && trap.Progress > 0f;
                _trapBacks[i].enabled = _trapFills[i].enabled = showProgress;
                if (!showProgress) continue;
                Vector2 bar = position + new Vector2(0f, 1.15f);
                _trapBacks[i].color = new Color(0f, 0f, 0f, 0.75f);
                _trapBacks[i].transform.position = bar;
                _trapBacks[i].transform.localScale = new Vector3(1.6f, 0.26f, 1f);
                _trapFills[i].color = MapInfo.Rebuilt;
                _trapFills[i].transform.position = bar - new Vector2(0.75f * (1f - trap.Progress), 0f);
                _trapFills[i].transform.localScale = new Vector3(1.5f * trap.Progress, 0.16f, 1f);
            }
        }

        private void PlaceShape(SpriteRenderer view, Sprite shape, Vector2 position, float radius, Color color)
        {
            view.sprite = _art.Fit(shape, radius);
            view.transform.position = position;
            view.transform.localScale = Vector3.one * radius;
            view.color = color;
        }

        // The dark

        private void BeginFog(DungeonMap map)
        {
            _fog.enabled = map != null;
            if (_fogTexture != null)
            {
                Destroy(_fog.sprite);
                Destroy(_fogTexture);
                _fogTexture = null;
            }

            if (map == null) return;
            int width = map.Width + FogBorder * 2, height = map.Height + FogBorder * 2;
            // Smooth, so the light fades out instead of ending in steps as big as a hero.
            _fogTexture = new Texture2D(width, height, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, name = "Fog"
            };
            _fogPixels = new Color32[width * height];
            _fogNow = new float[width * height];
            _fogGoal = new float[width * height];
            Array.Fill(_fogNow, 1f);
            Array.Fill(_fogGoal, 1f);
            Color32 dark = Rock;
            Array.Fill(_fogPixels, dark);
            _fogMoves.Clear();
            _fog.sprite = Sprite.Create(_fogTexture, new Rect(0f, 0f, width, height), new Vector2(0.5f, 0.5f), 1f, 0, SpriteMeshType.FullRect);
            _fog.transform.position = map.Corner.ToUnity() + new Vector2(map.Width, map.Height) * 0.5f;
        }

        private void DrawFog(DungeonMap map)
        {
            if (_shownSight != map.SightVersion)
            {
                _shownSight = map.SightVersion;
                _fogMoves.Clear();
                for (int y = 0; y < map.Height; y++)
                for (int x = 0; x < map.Width; x++)
                {
                    int i = (y + FogBorder) * _fogTexture.width + x + FogBorder;
                    _fogGoal[i] = FogAt(map, x, y);
                    if (_fogNow[i] != _fogGoal[i]) _fogMoves.Add(i);
                }
            }

            if (_fogMoves.Count == 0) return;
            float step = FogSpeed * Time.deltaTime;
            // Most of a large map stands still, so only the places that change are looked at.
            foreach (int i in _fogMoves)
            {
                _fogNow[i] = Mathf.MoveTowards(_fogNow[i], _fogGoal[i], step);
                _fogPixels[i].a = (byte)(_fogNow[i] * 255f);
                if (_fogNow[i] != _fogGoal[i]) _stillMoves.Add(i);
            }

            (_fogMoves, _stillMoves) = (_stillMoves, _fogMoves);
            _stillMoves.Clear();

            _fogTexture.SetPixels32(_fogPixels);
            _fogTexture.Apply(false);
        }

        /// <summary>A wall is as bright as the brightest floor it stands beside.</summary>
        private float FogAt(DungeonMap map, int x, int y)
        {
            if (IsFloor(map, x, y)) return FogOver(map, x, y);
            float fog = 1f;
            if (PartAt(map, x, y) == WallPart.None) return fog;
            for (int dy = -2; dy <= 1; dy++)
            for (int dx = -1; dx <= 1; dx++)
                if (IsFloor(map, x + dx, y + dy)) fog = Mathf.Min(fog, FogOver(map, x + dx, y + dy));
            return fog;
        }

        private static float FogOver(DungeonMap map, int x, int y) =>
            map.IsVisible(x, y) ? 0f : map.IsExplored(x, y) ? RememberedFog : 1f;

        /// <summary>The spot is in the dark, so it does not count as on screen.</summary>
        private bool IsUnseen(Vector2 position)
        {
            if (_shownMap == null) return false;
            Vector2 cell = position - _shownMap.Corner.ToUnity();
            int x = Mathf.FloorToInt(cell.x), y = Mathf.FloorToInt(cell.y);
            return _shownMap.IsFloor(x, y) && !_shownMap.IsExplored(x, y);
        }

        // What happens

        /// <returns>False if the event is about something else.</returns>
        private bool ReadMapEvent(CombatSim sim, in SimEvent simEvent)
        {
            Vector2 position = simEvent.Position.ToUnity();
            switch (simEvent.Type)
            {
                case SimEventType.KeyFound:
                case SimEventType.DoorFound:
                    AddEffect(_art.Ring, position, 0f, UiKit.Gold, 0.8f, 0.3f, 2.5f);
                    return true;
                case SimEventType.KeyTaken:
                    AddEffect(_art.Key, position, 0f, Color.white, 0.9f, 1f, 1f, isOnTop: true);
                    Spray(Fx.Spark(Element.Holy), position, 8, 3.5f, 0.6f);
                    AddEffect(_art.Ring, position, 0f, UiKit.Gold, 0.6f, 0.4f, 2.5f);
                    return true;
                case SimEventType.SecretFound:
                    AddEffect(_art.Ring, position, 0f, MapInfo.Secret, 0.9f, 0.3f, 3f);
                    Rise(Fx.Spark(Element.Light), position, 6, 0.9f, MapInfo.Secret, 0.9f);
                    return true;
                case SimEventType.DoorOpened:
                    bool isSecret = sim.Map.Doors[simEvent.Subject].IsSecret;
                    if (isSecret) _shakeUntil = Time.time + 0.4f;
                    Fill(Fx.Burst(Element.Dust), position, simEvent.Radius, 6, 0.55f, 0.15f);
                    if (isSecret) Spray(Fx.StoneShard, position, 12, 5f, 0.7f);
                    AddEffect(_art.Ring, position, 0f, isSecret ? MapInfo.Secret : UiKit.Gold, 0.8f, 0.5f, simEvent.Radius * 1.5f);
                    return true;
                case SimEventType.GateFell:
                    _shakeUntil = Time.time + 0.2f;
                    AlongGate(sim.Map.Gates[simEvent.Subject], Fx.Burst(Element.Dust), 0.45f);
                    return true;
                case SimEventType.GateRose:
                    AlongGate(sim.Map.Gates[simEvent.Subject], Fx.Spark(Element.Dust), 0.4f);
                    return true;
                case SimEventType.GateBroken:
                    _shakeUntil = Time.time + 0.5f;
                    AlongGate(sim.Map.Gates[simEvent.Subject], Fx.Burst(Element.Dust), 0.5f);
                    Spray(Fx.StoneShard, position, 14, 6f, 0.7f);
                    return true;
                case SimEventType.SpringFound:
                    AddEffect(_art.Ring, position, 0f, MapInfo.Spring, 0.9f, 0.3f, 3f);
                    return true;
                case SimEventType.SpringUsed:
                    Wave(position, MapInfo.Spring, 0.6f, 0.3f, simEvent.Radius);
                    foreach (Hero hero in sim.Heroes)
                        if (!hero.IsDown) Rise(Fx.Spark(Element.Light), hero.Position.ToUnity(), 6, 1f, MapInfo.Spring);
                    return true;
                case SimEventType.SleepersFound:
                    return true;
                case SimEventType.SleepersWoke:
                    AddEffect(_art.Ring, position, 0f, MapInfo.Armed, 0.5f, 0.3f, 3f);
                    return true;
                case SimEventType.TrapFound:
                    AddEffect(_art.Ring, position, 0f, MapInfo.Armed, 0.7f, 3f, simEvent.Radius);
                    return true;
                case SimEventType.TrapTriggered:
                    return true;
                case SimEventType.TrapSprung:
                    TrapKind kind = sim.Traps[simEvent.Subject].Kind;
                    while (_sprungUntil.Count <= simEvent.Subject) _sprungUntil.Add(0f);
                    _sprungUntil[simEvent.Subject] = sim.Time + SprungSeconds;
                    Wave(position, MapInfo.ColorOf(kind), 0.45f, simEvent.Radius * 0.6f, simEvent.Radius);
                    AddTrap(kind, position, simEvent.Radius);
                    return true;
                case SimEventType.TrapDisarmed:
                    AddEffect(_art.Ring, position, 0f, MapInfo.Rebuilt, 0.7f, simEvent.Radius, 0.4f);
                    Spray(Fx.StoneShard, position, 5, 3f);
                    return true;
                default:
                    return ReadDesignEvent(sim, simEvent);
            }
        }

        /// <summary>One piece for every two cells that a gate is wide.</summary>
        private void AlongGate(MapGate gate, Sprite[] frames, float seconds)
        {
            int cells = Mathf.Max(gate.Cells.Width, gate.Cells.Height);
            Vector2 axis = gate.IsSideways ? Vector2.up : Vector2.right;
            for (float at = 1f - cells * 0.5f; at < cells * 0.5f; at += 2f) Play(frames, gate.Position.ToUnity() + axis * at, seconds);
        }

        private void AddTrap(TrapKind kind, Vector2 position, float radius)
        {
            switch (kind)
            {
                case TrapKind.Webs:
                    Fill(Fx.Burst(Element.Smoke), position, radius, 5, 0.6f, 0.15f);
                    break;
                case TrapKind.Flames:
                    Fill(Fx.Flame, position, radius, PiecesFor(radius, 0.8f), 0.6f, 0.15f, isStanding: true);
                    Play(Fx.Burst(Element.Fire), position, 0.4f);
                    break;
                case TrapKind.Spores:
                    Fill(Fx.Burst(Element.Nature), position, radius, 5, 0.7f, 0.2f);
                    break;
                case TrapKind.Frost:
                    Fill(Fx.IceSpike, position, radius, PiecesFor(radius, 0.8f), 0.8f, 0.15f, isStanding: true);
                    break;
                default:
                    Fill(Fx.StoneSpike, position, radius, PiecesFor(radius, 1f), 0.7f, 0.05f, isStanding: true);
                    break;
            }
        }
    }
}

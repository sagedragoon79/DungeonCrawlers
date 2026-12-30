using System;
using System.Collections.Generic;
using System.Numerics;

namespace DungeonCrawlers.Sim
{
    public enum RoomKind
    {
        /// <summary>The great hall, a large open space for the boss.</summary>
        Hall,
        Chamber,

        /// <summary>Behind a locked door.</summary>
        Treasury,

        /// <summary>Only hidden passages lead here.</summary>
        Secret
    }

    /// <summary>A block of cells.</summary>
    public readonly struct CellRect
    {
        public readonly int X;
        public readonly int Y;
        public readonly int Width;
        public readonly int Height;

        public CellRect(int x, int y, int width, int height)
        {
            X = x;
            Y = y;
            Width = width;
            Height = height;
        }

        public int Right => X + Width;
        public int Top => Y + Height;
    }

    public sealed class MapRoom
    {
        public readonly RoomKind Kind;
        public readonly CellRect Cells;

        /// <summary>What it is if it was drawn by hand, or null.</summary>
        public SpecialRoom Special { get; internal set; }

        /// <summary>The place for what a special room holds.</summary>
        public Vector2 Mark { get; internal set; }
        public bool IsFound { get; internal set; }

        /// <summary>What stands inside.</summary>
        public RoomShape Shape { get; internal set; }

        /// <summary>The free place with some space around it that is closest to the middle.</summary>
        public Vector2 Middle { get; internal set; }

        public MapRoom(RoomKind kind, CellRect cells)
        {
            Kind = kind;
            Cells = cells;
        }
    }

    /// <summary>Closes off a hallway. A locked one opens like a chest, a hidden one looks like any other wall until it is found.</summary>
    public sealed class MapDoor : Locked
    {
        public readonly CellRect Cells;
        public readonly bool IsSecret;

        /// <summary>The hallway leads from left to right, so the door stands upright on the map.</summary>
        public readonly bool IsSideways;

        /// <summary>The party has seen it, and knows that it is a door.</summary>
        public bool IsFound { get; internal set; }

        /// <summary>When the party found it, for one that is hidden.</summary>
        internal float FoundAt;

        /// <summary>The door at the other end of a hidden passage.</summary>
        public MapDoor OtherEnd { get; internal set; }

        public MapDoor(CellRect cells, Vector2 middle, bool isSecret, bool isSideways, float lockSeconds) : base(middle, lockSeconds)
        {
            Cells = cells;
            IsSecret = isSecret;
            IsSideways = isSideways;
        }
    }

    /// <summary>
    /// Iron bars that hang over the end of a hallway. They fall behind the party when it is chased, and rise again after a
    /// moment. Nobody walks through them, but everyone sees and shoots through.
    /// </summary>
    public sealed class MapGate
    {
        public readonly CellRect Cells;
        public readonly Vector2 Position;

        /// <summary>The hallway leads from left to right.</summary>
        public readonly bool IsSideways;

        public bool IsShut { get; internal set; }

        /// <summary>A boss has smashed it.</summary>
        public bool IsBroken { get; internal set; }

        /// <summary>Seconds until it rises, or until it can fall again.</summary>
        public float Wait { get; internal set; }

        /// <summary>The side the party was on when it last stood clear of the gate, or 0.</summary>
        internal float Side;

        /// <summary>The side it was on before that, or 0 when it has not walked through.</summary>
        internal float CameFrom;

        internal MapGate(CellRect cells, Vector2 position, bool isSideways)
        {
            Cells = cells;
            Position = position;
            IsSideways = isSideways;
        }
    }

    /// <summary>
    /// The floor plan of one dungeon, made of cells of one unit. Cells are walls or floor, and doors change them while
    /// the run goes on.
    /// </summary>
    public sealed class DungeonMap
    {
        /// <summary>Solid rock around everything. The sides leave room for a vault behind a cracked wall.</summary>
        private const int SideMargin = 9;
        private const int EdgeMargin = 2;

        private const float DoorLockSeconds = 10f;

        /// <summary>Cells in front of a hallway where no rock may stand.</summary>
        private const int Landing = 3;

        public readonly MapPlan Plan;

        /// <summary>Null for a map that grew at random.</summary>
        public readonly DesignedMap Design;
        public readonly int Width;
        public readonly int Height;

        /// <summary>Where the first cell begins. The middle of the great hall is at 0, 0.</summary>
        public readonly Vector2 Corner;

        /// <summary>Nothing lies further from the middle of the great hall than this.</summary>
        public readonly Vector2 HalfSize;

        private readonly bool[] _open;

        /// <summary>Cells under a gate that is shut. They are not open.</summary>
        private readonly bool[] _barred;
        private readonly Furniture[] _furniture;
        private readonly bool[] _explored;
        private readonly bool[] _visible;

        /// <summary>Steps from each cell to the nearest wall, up to 3. Walls are 0.</summary>
        private readonly byte[] _clearance;
        private readonly List<int> _floor = new List<int>();
        private readonly List<MapRoom> _rooms = new List<MapRoom>();
        private readonly List<MapDoor> _doors = new List<MapDoor>();
        private readonly List<MapGate> _gates = new List<MapGate>();
        private readonly List<Vector2> _trapSpots = new List<Vector2>();
        private readonly List<Vector2> _tombSpots = new List<Vector2>();
        private readonly List<WebWall> _webs = new List<WebWall>();
        private readonly List<FireHall> _fireHalls = new List<FireHall>();
        private readonly List<Causeway> _causeways = new List<Causeway>();
        private readonly List<Vector2> _portals = new List<Vector2>();

        /// <summary>The letters of the drawing for floor that moves or is slippery, or null.</summary>
        private char[] _ground;

        /// <summary>Where open hallways begin and end, as the last row of cells inside the hallway.</summary>
        private readonly List<(CellRect Cells, bool IsSideways)> _mouths = new List<(CellRect, bool)>();

        /// <summary>The first steps into a room from every hallway, which have to stay free.</summary>
        private readonly List<CellRect> _landings = new List<CellRect>();

        /// <summary>The great hall comes first.</summary>
        public IReadOnlyList<MapRoom> Rooms => _rooms;

        /// <summary>A chamber with nothing but open floor, or null if the plan has no puzzles.</summary>
        public MapRoom PuzzleRoom { get; private set; }
        public IReadOnlyList<MapDoor> Doors => _doors;
        public IReadOnlyList<MapGate> Gates => _gates;

        // Only on maps drawn by hand.
        public IReadOnlyList<WebWall> Webs => _webs;
        public IReadOnlyList<FireHall> FireHalls => _fireHalls;

        /// <summary>In the order the water takes them.</summary>
        public IReadOnlyList<Causeway> Causeways => _causeways;
        internal IReadOnlyList<Vector2> TombSpots => _tombSpots;

        /// <summary>The first and second lead to each other, and so on.</summary>
        public IReadOnlyList<Vector2> Portals => _portals;

        /// <summary>Which way the floor carries whoever stands here, or zero.</summary>
        public Vector2 FlowAt(Vector2 place) => _ground == null || CellAt(place) is var cell && cell < 0 ? Vector2.Zero : FlowOf(_ground[cell]);
        public Vector2 FlowAt(int x, int y) => _ground == null ? Vector2.Zero : FlowOf(_ground[y * Width + x]);
        public bool IsIceAt(Vector2 place) => _ground != null && CellAt(place) is var cell && cell >= 0 && _ground[cell] == '~';
        public bool IsIce(int x, int y) => _ground != null && _ground[y * Width + x] == '~';

        private static Vector2 FlowOf(char letter) =>
            letter == '>' ? Vector2.UnitX : letter == '<' ? -Vector2.UnitX : letter == 'n' ? Vector2.UnitY : letter == 'u' ? -Vector2.UnitY : Vector2.Zero;

        /// <summary>Where something stands that the drawing lists beside its rows.</summary>
        internal Vector2 PlaceOf(int left, int top) => CentreOf(left + SideMargin, Design.Height - 1 - top + EdgeMargin);

        /// <summary>The middle of every cell of a causeway.</summary>
        public IEnumerable<Vector2> StonesOf(Causeway causeway)
        {
            foreach (int cell in causeway.Cells) yield return CentreOf(cell);
        }

        /// <summary>A chamber close to the great hall, where the party begins.</summary>
        public MapRoom StartRoom { get; private set; }

        /// <summary>The middle of each hallway that everyone can walk through.</summary>
        internal List<Vector2> TrapSpots => _trapSpots;

        /// <summary>Grows every time a wall or door gives way.</summary>
        public int WallVersion { get; private set; }

        /// <summary>Also grows when a gate falls or rises.</summary>
        public int Version { get; private set; }

        /// <summary>Grows every time the party sees something else.</summary>
        public int SightVersion { get; private set; }

        /// <summary>Share of the floor the party has seen, from 0 to 1. Closed rooms count too.</summary>
        public float Explored { get; private set; }

        /// <param name="roomCount">With the great hall and the closed rooms.</param>
        public DungeonMap(MapPlan plan, int roomCount, SimRandom random)
        {
            Plan = plan;
            MapSketch sketch = MapGrower.Grow(plan, roomCount, random, out _);
            CellRect bounds = sketch.Bounds;
            Width = bounds.Width + 2 * SideMargin;
            Height = bounds.Height + 2 * EdgeMargin;
            Corner = new Vector2(bounds.X - SideMargin, bounds.Y - EdgeMargin);
            HalfSize = Vector2.Max(-Corner, Corner + new Vector2(Width, Height));
            _open = new bool[Width * Height];
            _barred = new bool[Width * Height];
            _furniture = new Furniture[Width * Height];
            _explored = new bool[Width * Height];
            _visible = new bool[Width * Height];
            _clearance = new byte[Width * Height];
            Build(sketch, random);
            WallVersion++;
            Survey();
            foreach (MapRoom room in _rooms) room.Middle = MiddleOf(room);
        }

        /// <param name="plan">Decides about everything that the drawing leaves open.</param>
        public DungeonMap(MapPlan plan, DesignedMap design, SimRandom random)
        {
            Design = design;
            CellRect hall = design.Turned(design.Rooms[0].Cells);
            Plan = plan.For(design);
            Width = design.Width + 2 * SideMargin;
            Height = design.Height + 2 * EdgeMargin;
            Corner = new Vector2(-SideMargin - hall.X - hall.Width / 2, -EdgeMargin - hall.Y - hall.Height / 2);
            HalfSize = Vector2.Max(-Corner, Corner + new Vector2(Width, Height));
            _open = new bool[Width * Height];
            _barred = new bool[Width * Height];
            _furniture = new Furniture[Width * Height];
            _explored = new bool[Width * Height];
            _visible = new bool[Width * Height];
            _clearance = new byte[Width * Height];
            Copy(design, random);
            WallVersion++;
            Survey();
            foreach (MapRoom room in _rooms) room.Middle = MiddleOf(room);
        }

        // Building

        private void Build(MapSketch sketch, SimRandom random)
        {
            foreach (SketchedRoom sketched in sketch.Rooms) AddRoom(sketched.Kind, Moved(sketched.Cells));
            StartRoom = _rooms[sketch.StartRoom];
            if (Plan.Puzzles.Length > 0 && sketch.PuzzleRoom >= 0) PuzzleRoom = _rooms[sketch.PuzzleRoom];
            if (Plan.Roughness > 0)
                foreach (MapRoom room in _rooms) Roughen(room.Cells, random);
            foreach (SketchedWay way in sketch.Ways) Dig(sketch, way);

            for (int i = 0; i < _rooms.Count; i++)
                if (sketch.Rooms[i].Special != null) Arrange(_rooms[i], sketch.Rooms[i].Special, random);

            foreach (MapRoom room in _rooms)
            {
                if (room.Kind != RoomKind.Chamber || room.Special != null) continue;
                // A shape is drawn for the puzzle room too, so the other rooms look the same with and without puzzles.
                RoomShape shape = Plan.Shapes[Pick(random, Plan.Shapes.Length)];
                Furnish(room, room == PuzzleRoom ? RoomShape.Open : shape);
                if (room == PuzzleRoom) Clear(room.Cells);
            }

            HangGates(random);
            foreach (MapDoor door in _doors) Set(door.Cells, false);
        }

        /// <summary>Builds what somebody has drawn.</summary>
        private void Copy(DesignedMap design, SimRandom random)
        {
            foreach (DesignedMap.Room drawn in design.Rooms)
            {
                var room = new MapRoom(drawn.Kind, InDrawing(design.Turned(drawn.Cells)));
                _rooms.Add(room);
                if (drawn.IsStart) StartRoom = room;
                if (drawn.HasPuzzle && Plan.Puzzles.Length > 0) PuzzleRoom = room;
            }

            foreach (DesignedMap.Fire drawn in design.Fires)
            {
                CellRect cells = InDrawing(design.Turned(drawn.Cells));
                _fireHalls.Add(new FireHall(cells, MinOf(cells), drawn.IsSideways, drawn.IsReversed));
            }

            var gates = new List<CellRect>();
            for (int y = 0; y < design.Height; y++)
            for (int x = 0; x < design.Width; x++)
            {
                char letter = design.LetterAt(x, y);
                int i = Index(x + SideMargin, y + EdgeMargin);
                _furniture[i] = letter == 'z' ? Furniture.Web : SpecialRoom.PieceFor(letter);
                _open[i] = letter != '#' && letter != 'D' && letter != 'H' && _furniture[i] == Furniture.None;
                if (letter == '^') _trapSpots.Add(CentreOf(i));
                if (letter == 't') _tombSpots.Add(CentreOf(i));
                if (letter == '~' || FlowOf(letter) != Vector2.Zero) (_ground ??= new char[Width * Height])[i] = letter;
                if (letter >= '1' && letter <= '9')
                {
                    while (_causeways.Count <= letter - '1') _causeways.Add(new Causeway());
                    _causeways[letter - '1'].Cells.Add(i);
                }

                // The lower left corner of a block stands for all of it.
                if (letter != 'D' && letter != 'H' && letter != 'z' && letter != 'g' || Is(x - 1, y, letter) || Is(x, y - 1, letter)) continue;
                int width = 1, height = 1;
                while (Is(x + width, y, letter)) width++;
                while (Is(x, y + height, letter)) height++;
                CellRect cells = InDrawing(new CellRect(x, y, width, height));
                if (letter == 'g') gates.Add(cells);
                else if (letter == 'z') _webs.Add(new WebWall(cells, MinOf(cells) + new Vector2(width, height) * 0.5f));
                else if (AddDoor(cells, letter == 'H', height > width) is var door && door.IsSecret) door.OtherEnd = door;
            }

            foreach (Causeway causeway in _causeways)
            {
                foreach (int cell in causeway.Cells) causeway.Middle += CentreOf(cell);
                causeway.Middle /= causeway.Cells.Count;
                if (design.Water != WaterKind.Dammed) continue;
                causeway.IsGone = true;
                Flood(causeway);
            }

            foreach ((int left, int top) in design.Portals) _portals.Add(PlaceOf(left, top));

            while (gates.Count > Plan.Gates) gates.RemoveAt(Pick(random, gates.Count));
            foreach (CellRect cells in gates) _gates.Add(new MapGate(cells, MinOf(cells) + new Vector2(cells.Width, cells.Height) * 0.5f, cells.Height > cells.Width));

            bool Is(int x, int y, char letter) => x >= 0 && y >= 0 && x < design.Width && y < design.Height && design.LetterAt(x, y) == letter;
            CellRect InDrawing(CellRect cells) => new CellRect(cells.X + SideMargin, cells.Y + EdgeMargin, cells.Width, cells.Height);
        }

        internal void Cut(WebWall web)
        {
            web.IsCut = true;
            for (int y = web.Cells.Y; y < web.Cells.Top; y++)
            for (int x = web.Cells.X; x < web.Cells.Right; x++) _furniture[Index(x, y)] = Furniture.None;
            Set(web.Cells, true);
            WallVersion++;
            Survey();
        }

        internal void Sink(Causeway causeway)
        {
            causeway.IsGone = true;
            Flood(causeway);
            WallVersion++;
            Survey();
        }

        private void Flood(Causeway causeway)
        {
            foreach (int cell in causeway.Cells)
            {
                _open[cell] = false;
                _furniture[cell] = Furniture.Water;
            }
        }

        /// <summary>The water gives a path back.</summary>
        internal void Drain(Causeway causeway)
        {
            causeway.IsGone = causeway.IsSinking = false;
            foreach (int cell in causeway.Cells)
            {
                _open[cell] = true;
                _furniture[cell] = Furniture.None;
            }

            WallVersion++;
            Survey();
        }

        /// <summary>From cells around the great hall to cells of this map.</summary>
        private CellRect Moved(CellRect cells) => new CellRect(cells.X - (int)Corner.X, cells.Y - (int)Corner.Y, cells.Width, cells.Height);

        private MapRoom AddRoom(RoomKind kind, CellRect cells)
        {
            var room = new MapRoom(kind, cells);
            _rooms.Add(room);
            Set(cells, true);
            return room;
        }

        /// <summary>A hallway from a room to the one on its right, or to the one above it.</summary>
        private void Dig(MapSketch sketch, SketchedWay way)
        {
            CellRect a = _rooms[way.From].Cells, b = _rooms[way.To].Cells;
            int width = Plan.HallwayWidth, across = (int)(way.IsSideways ? Corner.Y : Corner.X), along = (int)(way.IsSideways ? Corner.X : Corner.Y);
            int from = way.Start - across, to = way.End - across, turn = way.Turn - along;
            int start = way.IsSideways ? a.Right : a.Top, end = way.IsSideways ? b.X : b.Y;
            // A little into both rooms, in case their corners are rough.
            int rough = Plan.Roughness;
            Set(Lay(start - rough, from, turn + width - start + rough, width), true);
            Set(Lay(turn, Math.Min(from, to), width, Math.Abs(to - from) + width), true);
            Set(Lay(turn, to, end - turn + rough, width), true);

            _landings.Add(Lay(start - Landing, from, Landing, width));
            _landings.Add(Lay(end, to, Landing, width));
            Close(way.Way, Lay(start, from, 1, width), Lay(end - 1, to, 1, width), sketch.Rooms[way.From].Kind == RoomKind.Treasury, way.IsSideways);
            if (way.Way != Way.Open) return;
            float middle = turn + width * 0.5f, side = (from + to + width) * 0.5f;
            _trapSpots.Add(way.IsSideways ? At(middle, side) : At(side, middle));

            // Measured along the hallway, and across it.
            CellRect Lay(int u, int v, int length, int breadth) => way.IsSideways ? new CellRect(u, v, length, breadth) : new CellRect(v, u, breadth, length);
        }

        /// <summary>Puts everything into a room drawn by hand, except what would be in the way of a crowd.</summary>
        private void Arrange(MapRoom room, SpecialRoom special, SimRandom random)
        {
            CellRect cells = room.Cells;
            room.Special = special;
            int turn = BestTurn(cells, special, (int)(random.Next() * special.Turns));
            for (int y = 0; y < cells.Height; y++)
            for (int x = 0; x < cells.Width; x++)
            {
                int i = Index(cells.X + x, cells.Y + y);
                Furniture piece = special.At(x, y, turn);
                if (piece == Furniture.None && !special.IsRock(x, y, turn)) continue;
                if (IsLanding(cells.X + x, cells.Y + y)) continue;
                // The upper half never stands alone.
                if (piece == Furniture.Upper && _furniture[i - Width] == Furniture.None) continue;
                _open[i] = false;
                _furniture[i] = piece;
            }

            // What hallways left standing can be in the way too. Then the piece that is closest to the problem goes.
            while (!IsRoomy(cells, out (int X, int Y)? tight))
            {
                (int X, int Y) from = tight ?? (cells.X + cells.Width / 2, cells.Y + cells.Height / 2), nearest = (-1, -1);
                for (int y = cells.Y; y < cells.Top; y++)
                for (int x = cells.X; x < cells.Right; x++)
                    if (!_open[Index(x, y)] && (nearest.X < 0 || Apart(x, y) < Apart(nearest.X, nearest.Y))) nearest = (x, y);
                if (nearest.X < 0) break;
                TakeAway(nearest.X, nearest.Y, cells);

                int Apart(int x, int y) => (x - from.X) * (x - from.X) + (y - from.Y) * (y - from.Y);
            }

            (int markX, int markY) = special.MarkedCell(turn);
            room.Mark = CentreOf(cells.X + markX, cells.Y + markY);
        }

        /// <summary>The turn that loses the fewest pieces to the hallways.</summary>
        private int BestTurn(CellRect cells, SpecialRoom special, int first)
        {
            int best = first, fewest = int.MaxValue;
            for (int i = 0; i < special.Turns; i++)
            {
                int turn = (first + i) % special.Turns, lost = 0;
                for (int y = 0; y < cells.Height; y++)
                for (int x = 0; x < cells.Width; x++)
                    if (special.At(x, y, turn) != Furniture.None && IsLanding(cells.X + x, cells.Y + y)) lost++;
                if (lost < fewest) (best, fewest) = (turn, lost);
            }

            return best;
        }

        private bool IsLanding(int x, int y) => _landings.Exists(l => x >= l.X && x < l.Right && y >= l.Y && y < l.Top);

        /// <summary>Clears a piece and everything that touches it.</summary>
        private void TakeAway(int x, int y, CellRect room)
        {
            if (x < room.X || y < room.Y || x >= room.Right || y >= room.Top || _open[Index(x, y)]) return;
            _open[Index(x, y)] = true;
            _furniture[Index(x, y)] = Furniture.None;
            TakeAway(x + 1, y, room);
            TakeAway(x - 1, y, room);
            TakeAway(x, y + 1, room);
            TakeAway(x, y - 1, room);
        }

        private static CellRect Overlap(CellRect a, CellRect b)
        {
            int x = Math.Max(a.X, b.X), y = Math.Max(a.Y, b.Y);
            return new CellRect(x, y, Math.Max(0, Math.Min(a.Right, b.Right) - x), Math.Max(0, Math.Min(a.Top, b.Top) - y));
        }

        /// <summary>Puts rock into a room, unless that would leave a place too narrow for a crowd.</summary>
        private void Furnish(MapRoom room, RoomShape shape)
        {
            CellRect cells = room.Cells;
            bool isWide = cells.Width >= cells.Height;
            int length = Math.Max(cells.Width, cells.Height), depth = Math.Min(cells.Width, cells.Height);
            // In a long room, one thing in the middle would look lost.
            if (length >= 18 && (shape == RoomShape.Block || shape == RoomShape.Island)) shape = RoomShape.Columns;
            if (length >= 18 && shape == RoomShape.Cross) shape = RoomShape.Niches;
            var rocks = new List<CellRect>();
            switch (shape)
            {
                case RoomShape.Block:
                case RoomShape.Island:
                    int inset = Math.Max(4, (length - 8) / 2);
                    int bite = shape == RoomShape.Island && depth >= 9 ? 1 : 0;
                    Put(inset, 3 + bite, length - inset * 2, depth - 6 - bite * 2);
                    if (bite > 0) Put(inset + 1, 3, length - inset * 2 - 2, depth - 6);
                    break;
                case RoomShape.Columns:
                    int count = (length - 3) / 5, size = depth < 8 ? 1 : 2;
                    for (int i = 0; i < count; i++) Put((length - count * 5 + 3) / 2 + i * 5, (depth - size) / 2, 2, size);
                    break;
                case RoomShape.Dividers:
                    int walls = Math.Max(1, (length - 4) / 6);
                    for (int i = 0; i < walls; i++) Put((i + 1) * length / (walls + 1) - 1, i % 2 == 0 ? 0 : 4, 2, depth - 4);
                    break;
                case RoomShape.Niches:
                    int ribs = (length - 2) / 5, rib = depth < 8 ? 1 : 2;
                    for (int i = 0; i < ribs; i++)
                    {
                        Put((i + 1) * length / (ribs + 1) - 1, 0, 2, rib);
                        Put((i + 1) * length / (ribs + 1) - 1, depth - rib, 2, rib);
                    }

                    break;
                case RoomShape.Cross:
                    int corner = Math.Min(4, length / 4);
                    foreach (int u in new[] { 0, length - corner })
                    foreach (int v in new[] { 0, depth - 2 }) Put(u, v, corner, 2);
                    break;
            }

            var filled = new List<int>();
            foreach (CellRect rock in rocks)
                for (int y = rock.Y; y < rock.Top; y++)
                for (int x = rock.X; x < rock.Right; x++)
                    if (IsOpen(x, y))
                    {
                        _open[Index(x, y)] = false;
                        filled.Add(Index(x, y));
                    }

            room.Shape = filled.Count > 0 ? shape : RoomShape.Open;
            if (IsRoomy(cells)) return;
            foreach (int cell in filled) _open[cell] = true;
            room.Shape = RoomShape.Open;

            // Measured along the longer side of the room, and across it.
            void Put(int u, int v, int along, int across)
            {
                if (along <= 0 || across <= 0) return;
                CellRect rock = isWide ? new CellRect(cells.X + u, cells.Y + v, along, across) : new CellRect(cells.X + v, cells.Y + u, across, along);
                foreach (CellRect landing in _landings)
                    if (Overlap(rock, landing) is var shared && shared.Width > 0 && shared.Height > 0) return;
                rocks.Add(rock);
            }
        }

        /// <summary>True when something three cells wide can walk everywhere in a room.</summary>
        private bool IsRoomy(CellRect room) => IsRoomy(room, out _);

        /// <param name="tight">A cell that is too narrow. Without one, the room falls into two parts.</param>
        private bool IsRoomy(CellRect room, out (int X, int Y)? tight)
        {
            tight = null;
            var wide = new HashSet<int>();
            for (int y = room.Y; y < room.Top; y++)
            for (int x = room.X; x < room.Right; x++)
                if (IsOpen(x, y) && !HasWallWithin(x, y, 1)) wide.Add(Index(x, y));

            for (int y = room.Y; y < room.Top; y++)
            for (int x = room.X; x < room.Right; x++)
            {
                if (!IsOpen(x, y)) continue;
                bool isNear = false;
                for (int v = -1; v <= 1; v++)
                for (int u = -1; u <= 1; u++) isNear |= wide.Contains(Index(x + u, y + v));
                if (isNear) continue;
                tight = (x, y);
                return false;
            }

            var left = new HashSet<int>(wide);
            var toVisit = new Stack<int>();
            foreach (int first in wide)
            {
                toVisit.Push(first);
                left.Remove(first);
                break;
            }

            while (toVisit.Count > 0)
            {
                int cell = toVisit.Pop();
                foreach (int next in new[] { cell + 1, cell - 1, cell + Width, cell - Width })
                    if (left.Remove(next)) toVisit.Push(next);
            }

            return left.Count == 0;
        }

        /// <summary>At one end of some hallways that are open from the start.</summary>
        private void HangGates(SimRandom random)
        {
            // Two in a row belong to the same hallway.
            var hallways = new List<int>();
            for (int i = 0; i < _mouths.Count; i += 2) hallways.Add(i);
            for (int i = 0; i < Plan.Gates && hallways.Count > 0; i++)
            {
                int pick = Pick(random, hallways.Count);
                (CellRect cells, bool isSideways) = _mouths[hallways[pick] + Pick(random, 2)];
                hallways.RemoveAt(pick);
                _gates.Add(new MapGate(cells, At(cells.X + cells.Width * 0.5f, cells.Y + cells.Height * 0.5f), isSideways));
            }
        }

        /// <summary>Fills each corner of a room with a few steps of rock.</summary>
        private void Roughen(CellRect room, SimRandom random)
        {
            for (int corner = 0; corner < 4; corner++)
            {
                int size = Pick(random, Plan.Roughness + 1);
                for (int y = 0; y < size; y++)
                for (int x = 0; x < size - y; x++)
                    _open[Index(corner % 2 == 0 ? room.X + x : room.Right - 1 - x, corner < 2 ? room.Y + y : room.Top - 1 - y)] = false;
            }
        }

        private void Close(Way way, CellRect first, CellRect second, bool endsAtFirst, bool isSideways)
        {
            if (way == Way.Open)
            {
                _mouths.Add((first, isSideways));
                _mouths.Add((second, isSideways));
                return;
            }

            if (way == Way.Locked)
            {
                AddDoor(endsAtFirst ? first : second, false, isSideways);
                return;
            }

            MapDoor one = AddDoor(first, true, isSideways), other = AddDoor(second, true, isSideways);
            one.OtherEnd = other;
            other.OtherEnd = one;
        }

        private MapDoor AddDoor(CellRect cells, bool isSecret, bool isSideways)
        {
            Vector2 middle = At(cells.X + cells.Width * 0.5f, cells.Y + cells.Height * 0.5f);
            var door = new MapDoor(cells, middle, isSecret, isSideways, DoorLockSeconds);
            _doors.Add(door);
            return door;
        }

        /// <summary>Takes the rough edges away where a puzzle needs the floor.</summary>
        private void Clear(CellRect cells)
        {
            const int width = 9, height = 7;
            int left = (cells.Width - width) / 2, bottom = (cells.Height - height) / 2;
            Set(new CellRect(cells.X + left, cells.Y + bottom, cells.Width - left * 2, cells.Height - bottom * 2), true);
        }

        private void Set(CellRect cells, bool open)
        {
            for (int y = cells.Y; y < cells.Top; y++)
            for (int x = cells.X; x < cells.Right; x++) _open[Index(x, y)] = open;
        }

        private static int Pick(SimRandom random, int count) => count <= 1 ? 0 : (int)(random.Next() * count);

        /// <summary>Measures everything that depends on where the walls are.</summary>
        private void Survey()
        {
            Version++;
            _floor.Clear();
            for (int y = 0; y < Height; y++)
            for (int x = 0; x < Width; x++)
            {
                int i = Index(x, y);
                _clearance[i] = 0;
                if (!_open[i]) continue;
                _floor.Add(i);
                byte steps = 1;
                while (steps < 3 && !HasWallWithin(x, y, steps)) steps++;
                _clearance[i] = steps;
            }

            MeasureExplored();
        }

        private bool HasWallWithin(int x, int y, int steps)
        {
            for (int v = y - steps; v <= y + steps; v++)
            for (int u = x - steps; u <= x + steps; u++)
                if (!IsOpen(u, v)) return true;
            return false;
        }

        // Cells and places

        private int Index(int x, int y) => y * Width + x;

        /// <summary>The place of a corner between cells.</summary>
        private Vector2 At(float x, float y) => new Vector2(x, y) + Corner;

        public Vector2 CentreOf(int x, int y) => At(x + 0.5f, y + 0.5f);
        internal Vector2 CentreOf(int index) => CentreOf(index % Width, index / Width);
        public Vector2 MinOf(CellRect cells) => At(cells.X, cells.Y);

        /// <summary>The cell a place is in, or -1 for one that is off the map.</summary>
        internal int CellAt(Vector2 position)
        {
            int x = (int)MathF.Floor(position.X - Corner.X), y = (int)MathF.Floor(position.Y - Corner.Y);
            return x < 0 || y < 0 || x >= Width || y >= Height ? -1 : Index(x, y);
        }

        /// <summary>The nearest free place to the middle of a room.</summary>
        private Vector2 MiddleOf(MapRoom room)
        {
            Vector2 middle = MinOf(room.Cells) + new Vector2(room.Cells.Width, room.Cells.Height) * 0.5f;
            if (CellAt(middle) is var cell && _clearance[cell] > 1) return middle;
            Vector2 best = middle;
            float nearest = float.MaxValue;
            for (int y = room.Cells.Y; y < room.Cells.Top; y++)
            for (int x = room.Cells.X; x < room.Cells.Right; x++)
            {
                float distance = Vector2.DistanceSquared(CentreOf(x, y), middle);
                if (_clearance[Index(x, y)] < 2 || distance >= nearest) continue;
                nearest = distance;
                best = CentreOf(x, y);
            }

            return best;
        }

        /// <summary>Somewhere in a room, with as much space around it as there is.</summary>
        internal Vector2 FindSpot(MapRoom room, SimRandom random)
        {
            for (int space = 3; space > 1; space--)
            {
                var free = new List<int>();
                for (int y = room.Cells.Y; y < room.Cells.Top; y++)
                for (int x = room.Cells.X; x < room.Cells.Right; x++)
                    if (_clearance[Index(x, y)] >= space) free.Add(Index(x, y));
                if (free.Count > 0) return CentreOf(free[Pick(random, free.Count)]);
            }

            return room.Middle;
        }

        public bool IsOpen(int x, int y) => x >= 0 && y >= 0 && x < Width && y < Height && _open[Index(x, y)];
        internal bool IsOpen(int index) => index >= 0 && _open[index];

        /// <summary>Open, or closed only by the bars of a gate or something low that stands there.</summary>
        public bool IsFloor(int x, int y) => x >= 0 && y >= 0 && x < Width && y < Height && IsFloor(Index(x, y));
        internal bool IsFloor(int index) => index >= 0 && (_open[index] || _barred[index] || _furniture[index] != Furniture.None);
        internal bool IsFloorAt(Vector2 position) => IsFloor(CellAt(position));
        internal bool IsIn(MapRoom room, Vector2 position)
        {
            Vector2 cell = position - Corner;
            return cell.X >= room.Cells.X && cell.X < room.Cells.Right && cell.Y >= room.Cells.Y && cell.Y < room.Cells.Top;
        }

        public Furniture FurnitureAt(int x, int y) => _furniture[Index(x, y)];

        /// <summary>Open, or closed by a gate that will rise again.</summary>
        internal bool IsWay(int x, int y) => x >= 0 && y >= 0 && x < Width && y < Height && (_open[Index(x, y)] || _barred[Index(x, y)]);
        internal bool IsBarred(int index) => _barred[index];
        public bool IsOpenAt(Vector2 position) => IsOpen(CellAt(position));

        /// <summary>The party has seen this cell at some time.</summary>
        public bool IsExplored(int x, int y) => _explored[Index(x, y)];
        public bool IsExploredAt(Vector2 position) => CellAt(position) is var cell && cell >= 0 && _explored[cell];

        /// <summary>The party sees this cell right now.</summary>
        public bool IsVisible(int x, int y) => _visible[Index(x, y)];

        internal int Clearance(int index) => _clearance[index];

        /// <summary>Every cell of floor that is not behind a closed door on its own, in no useful order.</summary>
        internal IReadOnlyList<int> Floor => _floor;

        internal bool Contains(CellRect cells, Vector2 position)
        {
            Vector2 min = MinOf(cells);
            return position.X >= min.X && position.Y >= min.Y && position.X <= min.X + cells.Width && position.Y <= min.Y + cells.Height;
        }

        /// <summary>Turns a door into floor.</summary>
        internal void Open(MapDoor door)
        {
            door.IsOpen = door.IsFound = true;
            Set(door.Cells, true);
            WallVersion++;
            Survey();
        }

        internal void Move(MapGate gate, bool isShut)
        {
            gate.IsShut = isShut;
            for (int y = gate.Cells.Y; y < gate.Cells.Top; y++)
            for (int x = gate.Cells.X; x < gate.Cells.Right; x++) _barred[Index(x, y)] = isShut;
            Set(gate.Cells, !isShut);
            Survey();
        }

        /// <summary>
        /// Finds a stretch of solid rock beside a chamber or the hall that is big enough for a vault.
        /// </summary>
        /// <param name="from">The way into the vault will be as far from here as possible.</param>
        /// <returns>False if there is none.</returns>
        internal bool FindVault(Vector2 from, int width, int depth, out Vector2 door, out float side)
        {
            float best = 0f;
            door = default;
            side = 1f;
            foreach (MapRoom room in _rooms)
            {
                if (room.Kind == RoomKind.Treasury || room.Kind == RoomKind.Secret) continue;
                foreach (int way in new[] { -1, 1 })
                for (int y = room.Cells.Y; y + width <= room.Cells.Top; y++)
                {
                    int inside = way < 0 ? room.Cells.X : room.Cells.Right - 1;
                    int start = way < 0 ? inside - depth : inside + 1;
                    // One more cell on every side, so the vault has walls of its own.
                    if (!IsAll(new CellRect(way < 0 ? start - 1 : start, y - 1, depth + 1, width + 2), false) ||
                        !IsAll(new CellRect(inside, y, 1, width), true)) continue;
                    Vector2 middle = At(way < 0 ? inside : inside + 1, y + width * 0.5f);
                    float distance = Vector2.Distance(middle, from);
                    if (distance <= best) continue;
                    best = distance;
                    door = middle;
                    side = way;
                }
            }

            return best > 0f;
        }

        /// <summary>Digs out a block of cells.</summary>
        /// <param name="min">Its lower left corner, on the edge of a cell.</param>
        internal void Dig(Vector2 min, int width, int height)
        {
            Vector2 cell = min - Corner;
            Set(new CellRect((int)MathF.Round(cell.X), (int)MathF.Round(cell.Y), width, height), true);
            WallVersion++;
            Survey();
        }

        private bool IsAll(CellRect cells, bool open)
        {
            for (int y = cells.Y; y < cells.Top; y++)
            for (int x = cells.X; x < cells.Right; x++)
                if (x < 0 || y < 0 || x >= Width || y >= Height || _open[Index(x, y)] != open) return false;
            return true;
        }

        // Walls

        /// <summary>The nearest place that is at least this far from every wall.</summary>
        internal Vector2 PushOutOfWalls(Vector2 point, float margin)
        {
            int cell = CellAt(point);
            if (!IsOpen(cell))
            {
                cell = NearestFloor(point);
                point = CentreOf(cell);
            }

            // The nearest wall can start right where the last free cell ends.
            if (_clearance[cell] - 1 >= margin) return point;
            // The deepest wall first. In a corner, the next round takes care of the other one.
            for (int round = 0; round < 4; round++)
            {
                int x0 = (int)MathF.Floor(point.X - margin - Corner.X), x1 = (int)MathF.Floor(point.X + margin - Corner.X);
                int y0 = (int)MathF.Floor(point.Y - margin - Corner.Y), y1 = (int)MathF.Floor(point.Y + margin - Corner.Y);
                float nearest = margin - 0.0005f;
                Vector2 from = default;
                for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                {
                    if (IsOpen(x, y)) continue;
                    Vector2 min = At(x, y);
                    Vector2 edge = Vector2.Clamp(point, min, min + Vector2.One);
                    float distance = Vector2.Distance(edge, point);
                    if (distance >= nearest) continue;
                    nearest = distance;
                    from = edge;
                }

                if (nearest >= margin - 0.0005f) return point;
                if (nearest < 0.0001f)
                {
                    // Exactly on a wall: any way into the open will do.
                    point = Vector2.Lerp(point, CentreOf(CellAt(point) is var on && IsOpen(on) ? on : NearestFloor(point)), 0.1f);
                    continue;
                }

                point = from + (point - from) / nearest * margin;
            }

            return point;
        }

        private int NearestFloor(Vector2 point)
        {
            int cx = Math.Clamp((int)MathF.Floor(point.X - Corner.X), 0, Width - 1);
            int cy = Math.Clamp((int)MathF.Floor(point.Y - Corner.Y), 0, Height - 1);
            for (int ring = 0; ring < Width; ring++)
            {
                int best = -1;
                float bestDistance = float.MaxValue;
                for (int y = cy - ring; y <= cy + ring; y++)
                for (int x = cx - ring; x <= cx + ring; x++)
                {
                    if (Math.Max(Math.Abs(x - cx), Math.Abs(y - cy)) != ring || !IsOpen(x, y)) continue;
                    float distance = Vector2.DistanceSquared(CentreOf(x, y), point);
                    if (distance >= bestDistance) continue;
                    bestDistance = distance;
                    best = Index(x, y);
                }

                if (best >= 0) return best;
            }

            throw new InvalidOperationException("The map has no floor.");
        }

        /// <summary>
        /// True when no wall stands between two places. The places themselves can be inside a wall, because ghosts are.
        /// </summary>
        public bool Sees(Vector2 from, Vector2 to) => IsClear(from, to, false);

        /// <param name="toWalk">Low things are in the way as well.</param>
        private bool IsClear(Vector2 from, Vector2 to, bool toWalk)
        {
            Vector2 a = from - Corner, b = to - Corner, way = b - a;
            int x = (int)MathF.Floor(a.X), y = (int)MathF.Floor(a.Y);
            int endX = (int)MathF.Floor(b.X), endY = (int)MathF.Floor(b.Y);
            int stepX = way.X > 0f ? 1 : -1, stepY = way.Y > 0f ? 1 : -1;
            float deltaX = way.X == 0f ? float.MaxValue : MathF.Abs(1f / way.X);
            float deltaY = way.Y == 0f ? float.MaxValue : MathF.Abs(1f / way.Y);
            float nextX = way.X == 0f ? float.MaxValue : (way.X > 0f ? x + 1 - a.X : a.X - x) * deltaX;
            float nextY = way.Y == 0f ? float.MaxValue : (way.Y > 0f ? y + 1 - a.Y : a.Y - y) * deltaY;
            // One step for every edge between cells on the way.
            for (int left = Math.Abs(endX - x) + Math.Abs(endY - y); left > 1; left--)
            {
                if (nextX < nextY)
                {
                    nextX += deltaX;
                    x += stepX;
                }
                else
                {
                    nextY += deltaY;
                    y += stepY;
                }

                if (toWalk ? !IsWay(x, y) : !IsFloor(x, y)) return false;
            }

            return true;
        }

        /// <summary>How far it is from a place straight up or down to the nearest wall, up to a limit.</summary>
        internal float Reach(Vector2 from, float up, float limit)
        {
            float distance = 0f;
            while (distance < limit && IsOpenAt(from + new Vector2(0f, up * distance))) distance += 0.5f;
            return MathF.Max(0f, distance - 0.5f);
        }

        /// <summary>True when something this wide can walk straight from one place to the other.</summary>
        internal bool Fits(Vector2 from, Vector2 to, float radius)
        {
            Vector2 way = to - from;
            float length = way.Length();
            if (length < 0.01f) return true;
            Vector2 side = new Vector2(-way.Y, way.X) / length * radius;
            // The middle too, because a column can be narrower than a boss.
            return IsClear(from + side, to + side, true) && IsClear(from - side, to - side, true) && IsClear(from, to, true);
        }

        /// <summary>Works out what the party sees from here.</summary>
        internal void Look(Vector2 from, float radius)
        {
            Array.Clear(_visible, 0, _visible.Length);
            int minX = Math.Max(0, (int)(from.X - radius - Corner.X)), maxX = Math.Min(Width - 1, (int)(from.X + radius - Corner.X));
            int minY = Math.Max(0, (int)(from.Y - radius - Corner.Y)), maxY = Math.Min(Height - 1, (int)(from.Y + radius - Corner.Y));
            bool isNew = false;
            for (int y = minY; y <= maxY; y++)
            for (int x = minX; x <= maxX; x++)
            {
                int i = Index(x, y);
                Vector2 centre = CentreOf(x, y);
                if (!IsFloor(i) || Vector2.DistanceSquared(centre, from) > radius * radius || !Sees(from, centre)) continue;
                _visible[i] = true;
                isNew |= !_explored[i];
                _explored[i] = true;
            }

            SightVersion++;
            if (isNew) MeasureExplored();
        }

        private void MeasureExplored()
        {
            int seen = 0;
            foreach (int cell in _floor)
                if (_explored[cell]) seen++;
            Explored = (float)seen / _floor.Count;
        }
    }
}

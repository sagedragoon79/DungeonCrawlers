using System;
using System.Collections.Generic;
using System.Numerics;

namespace DungeonCrawlers.Sim
{
    public enum RoomKind
    {
        /// <summary>The great hall in the middle, where the party starts.</summary>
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
        public readonly int Width;
        public readonly int Height;

        /// <summary>Half the size of the whole map in units. Its middle is the middle of the great hall.</summary>
        public readonly Vector2 HalfSize;

        private readonly bool[] _open;

        /// <summary>Cells under a gate that is shut. They are not open.</summary>
        private readonly bool[] _barred;
        private readonly bool[] _explored;
        private readonly bool[] _visible;

        /// <summary>Steps from each cell to the nearest wall, up to 3. Walls are 0.</summary>
        private readonly byte[] _clearance;
        private readonly List<int> _floor = new List<int>();
        private readonly List<MapRoom> _rooms = new List<MapRoom>();
        private readonly List<MapDoor> _doors = new List<MapDoor>();
        private readonly List<MapGate> _gates = new List<MapGate>();
        private readonly List<Vector2> _trapSpots = new List<Vector2>();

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
        public MapLayout Layout { get; private set; }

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

        public DungeonMap(MapPlan plan, SimRandom random)
        {
            Plan = plan;
            Width = plan.HallWidth + 2 * (plan.HallwayLength + plan.ChamberWidth + SideMargin);
            Height = plan.HallHeight + 2 * (plan.HallwayLength + plan.ChamberHeight + EdgeMargin);
            HalfSize = new Vector2(Width, Height) * 0.5f;
            _open = new bool[Width * Height];
            _barred = new bool[Width * Height];
            _explored = new bool[Width * Height];
            _visible = new bool[Width * Height];
            _clearance = new byte[Width * Height];
            Build(random);
            WallVersion++;
            Survey();
            foreach (MapRoom room in _rooms) room.Middle = MiddleOf(room);
        }

        // Building

        // Rooms stand on a board of three by three with the great hall in the middle. The places around it are numbered
        // from the lower left corner to the right, up, and back around: corners are even, sides are odd.
        private static readonly (int Column, int Row)[] Ring = { (0, 0), (1, 0), (2, 0), (2, 1), (2, 2), (1, 2), (0, 2), (0, 1) };

        private enum Way
        {
            None,
            Open,
            Locked,
            Hidden,

            /// <summary>The two places are one long room.</summary>
            Merged
        }

        /// <summary>How the places around the hall are used.</summary>
        private sealed class Board
        {
            /// <summary>From each place to the next one.</summary>
            public readonly Way[] Around = new Way[8];

            /// <summary>From the hall to each place. Only sides have one.</summary>
            public readonly Way[] FromHall = new Way[8];
            public int Treasury;
            public int Secret;

            /// <param name="around">One letter for each place: open, locked, hidden, merged, or a dot for a wall.</param>
            /// <param name="fromHall">The same for the four sides.</param>
            public Board(string around, string fromHall, int treasury, int secret)
            {
                for (int i = 0; i < 8; i++) Around[i] = WayOf(around[i]);
                for (int i = 0; i < 4; i++) FromHall[i * 2 + 1] = WayOf(fromHall[i]);
                Treasury = treasury;
                Secret = secret;
            }

            private Board()
            {
            }

            private static Way WayOf(char letter) =>
                letter == 'o' ? Way.Open : letter == 'l' ? Way.Locked : letter == 'h' ? Way.Hidden : letter == 'm' ? Way.Merged : Way.None;

            /// <summary>Turned by a number of quarters, and mirrored before that if asked for.</summary>
            public Board Turned(int quarters, bool isMirrored)
            {
                var turned = new Board { Treasury = Move(Treasury), Secret = Move(Secret) };
                for (int i = 0; i < 8; i++)
                {
                    turned.FromHall[Move(i)] = FromHall[i];
                    // The way to the next place becomes the way from it when the board is mirrored.
                    turned.Around[isMirrored ? Move(i + 1) : Move(i)] = Around[i];
                }

                return turned;

                int Move(int place) => ((isMirrored ? -place : place) + quarters * 2 + 16) % 8;
            }
        }

        private static Board BoardFor(MapLayout layout, SimRandom random)
        {
            switch (layout)
            {
                case MapLayout.Galleries: return new Board("ohhmolhm", "oooo", 6, 2);
                case MapLayout.Cloister: return new Board("ooooolhh", "o.oh", 6, 7);
                case MapLayout.Winding: return new Board("oh.omlho", "ooho", 6, 2);
                case MapLayout.LongHalls: return new Board("mooomlhh", "oooh", 6, 7);
                default: return Crossroads(random);
            }
        }

        /// <summary>Every corner gets another job, and each has one way to the side before it and one to the side after it.</summary>
        private static Board Crossroads(SimRandom random)
        {
            // A loop, the treasury with a hidden back door, the secret room, and a chamber with a hidden way out.
            string[] jobs = Shuffle(new[] { "oo", "lh", "h.", "oh" }, random);
            var around = new char[8];
            int treasury = 0, secret = 0;
            for (int i = 0; i < 4; i++)
            {
                int corner = i * 2, first = random.Next() < 0.5f ? 0 : 1;
                around[(corner + 7) % 8] = jobs[i][first];
                around[corner] = jobs[i][1 - first];
                if (jobs[i] == "lh") treasury = corner;
                if (jobs[i] == "h.") secret = corner;
            }

            return new Board(new string(around), "oooo", treasury, secret);
        }

        private void Build(SimRandom random)
        {
            Layout = Plan.Layouts[Pick(random, Plan.Layouts.Length)];
            Board board = BoardFor(Layout, random).Turned(Pick(random, 4), random.Next() < 0.5f);
            MapRoom hall = AddRoom(RoomKind.Hall, Slot(1, 1));
            var places = new MapRoom[8];
            for (int i = 0; i < 8; i++)
            {
                int next = (i + 1) % 8;
                if (board.Around[i] == Way.Merged) places[i] = places[next] = AddRoom(RoomKind.Chamber, LongRoom(Ring[i], Ring[next], random));
            }

            for (int i = 0; i < 8; i++)
            {
                RoomKind kind = i == board.Treasury ? RoomKind.Treasury : i == board.Secret ? RoomKind.Secret : RoomKind.Chamber;
                CellRect slot = Slot(Ring[i].Column, Ring[i].Row);
                int width = Plan.ChamberWidth - Pick(random, Plan.ChamberShrink + 1), height = Plan.ChamberHeight - Pick(random, Plan.ChamberShrink + 1);
                places[i] ??= AddRoom(kind, new CellRect(slot.X + Pick(random, slot.Width - width + 1), slot.Y + Pick(random, slot.Height - height + 1), width, height));
            }

            if (Plan.Roughness > 0)
                foreach (MapRoom room in _rooms) Roughen(room.Cells, random);

            for (int i = 0; i < 8; i++)
            {
                Join(hall, (1, 1), places[i], Ring[i], board.FromHall[i], random);
                Join(places[i], Ring[i], places[(i + 1) % 8], Ring[(i + 1) % 8], board.Around[i], random);
            }

            if (Plan.Puzzles.Length > 0)
                for (int i = 0; i < 8; i++)
                {
                    bool isLong = board.Around[i] == Way.Merged || board.Around[(i + 7) % 8] == Way.Merged;
                    if (places[i].Kind != RoomKind.Chamber || isLong) continue;
                    if (PuzzleRoom == null || SizeOf(places[i]) > SizeOf(PuzzleRoom)) PuzzleRoom = places[i];
                }

            foreach (MapRoom room in _rooms)
            {
                if (room.Kind != RoomKind.Chamber) continue;
                // A shape is drawn for the puzzle room too, so the other rooms look the same with and without puzzles.
                RoomShape shape = Plan.Shapes[Pick(random, Plan.Shapes.Length)];
                Furnish(room, room == PuzzleRoom ? RoomShape.Open : shape);
                if (room == PuzzleRoom) Clear(room.Cells);
            }

            HangGates(random);
            foreach (MapDoor door in _doors) Set(door.Cells, false);
        }

        /// <summary>The part of the map that belongs to one place on the board.</summary>
        private CellRect Slot(int column, int row) => new CellRect(
            SideMargin + (column > 0 ? Plan.ChamberWidth + Plan.HallwayLength : 0) + (column > 1 ? Plan.HallWidth + Plan.HallwayLength : 0),
            EdgeMargin + (row > 0 ? Plan.ChamberHeight + Plan.HallwayLength : 0) + (row > 1 ? Plan.HallHeight + Plan.HallwayLength : 0),
            column == 1 ? Plan.HallWidth : Plan.ChamberWidth, row == 1 ? Plan.HallHeight : Plan.ChamberHeight);

        private MapRoom AddRoom(RoomKind kind, CellRect cells)
        {
            var room = new MapRoom(kind, cells);
            _rooms.Add(room);
            Set(cells, true);
            return room;
        }

        /// <summary>One room over two neighbouring places and the gap between them.</summary>
        private CellRect LongRoom((int Column, int Row) one, (int Column, int Row) other, SimRandom random)
        {
            bool isWide = one.Row == other.Row;
            bool swap = isWide ? other.Column < one.Column : other.Row < one.Row;
            if (swap) (one, other) = (other, one);
            CellRect a = Slot(one.Column, one.Row), b = Slot(other.Column, other.Row);
            int width = Plan.ChamberWidth - Pick(random, Plan.ChamberShrink + 1), height = Plan.ChamberHeight - Pick(random, Plan.ChamberShrink + 1);
            // The two halves lie as close together as their places allow.
            if (isWide)
            {
                int left = Math.Max(a.X, a.Right - width), right = Math.Min(b.Right, b.X + width);
                return new CellRect(left, a.Y + Pick(random, a.Height - height + 1), right - left, height);
            }

            int bottom = Math.Max(a.Y, a.Top - height), top = Math.Min(b.Top, b.Y + height);
            return new CellRect(a.X + Pick(random, a.Width - width + 1), bottom, width, top - bottom);
        }

        private static CellRect Overlap(CellRect a, CellRect b)
        {
            int x = Math.Max(a.X, b.X), y = Math.Max(a.Y, b.Y);
            return new CellRect(x, y, Math.Max(0, Math.Min(a.Right, b.Right) - x), Math.Max(0, Math.Min(a.Top, b.Top) - y));
        }

        private void Join(MapRoom from, (int Column, int Row) fromPlace, MapRoom to, (int Column, int Row) toPlace, Way way, SimRandom random)
        {
            if (way == Way.None || way == Way.Merged) return;
            if (toPlace.Column < fromPlace.Column || toPlace.Row < fromPlace.Row) (from, fromPlace, to, toPlace) = (to, toPlace, from, fromPlace);
            // A long room has hallways only where it belongs to this place, or they could cross others.
            CellRect a = Overlap(from.Cells, Slot(fromPlace.Column, fromPlace.Row)), b = Overlap(to.Cells, Slot(toPlace.Column, toPlace.Row));
            bool endsAtFirst = from.Kind == RoomKind.Treasury;
            if (fromPlace.Row == toPlace.Row) JoinAcross(a, b, way, endsAtFirst, random);
            else JoinUp(a, b, way, endsAtFirst, random);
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
        private bool IsRoomy(CellRect room)
        {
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
                if (!isNear) return false;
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

        /// <summary>A hallway from a room to the one on its right.</summary>
        /// <param name="endsLeft">Which end leads into the closed room.</param>
        private void JoinAcross(CellRect a, CellRect b, Way way, bool endsLeft, SimRandom random)
        {
            ChooseEnds(a.Y, a.Height, b.Y, b.Height, random, out int from, out int to);
            int width = Plan.HallwayWidth;
            int turn = a.Right + 2 + Pick(random, b.X - a.Right - width - 3);
            // A little into both rooms, in case their corners are rough.
            int rough = Plan.Roughness;
            Set(new CellRect(a.Right - rough, from, turn + width - a.Right + rough, width), true);
            Set(new CellRect(turn, Math.Min(from, to), width, Math.Abs(to - from) + width), true);
            Set(new CellRect(turn, to, b.X - turn + rough, width), true);

            _landings.Add(new CellRect(a.Right - Landing, from, Landing, width));
            _landings.Add(new CellRect(b.X, to, Landing, width));
            Close(way, new CellRect(a.Right, from, 1, width), new CellRect(b.X - 1, to, 1, width), endsLeft, true);
            if (way == Way.Open) _trapSpots.Add(At(turn + width * 0.5f, (from + to + width) * 0.5f));
        }

        /// <summary>A hallway from a room to the one above it.</summary>
        private void JoinUp(CellRect a, CellRect b, Way way, bool endsBelow, SimRandom random)
        {
            ChooseEnds(a.X, a.Width, b.X, b.Width, random, out int from, out int to);
            int width = Plan.HallwayWidth;
            int turn = a.Top + 2 + Pick(random, b.Y - a.Top - width - 3);
            int rough = Plan.Roughness;
            Set(new CellRect(from, a.Top - rough, width, turn + width - a.Top + rough), true);
            Set(new CellRect(Math.Min(from, to), turn, Math.Abs(to - from) + width, width), true);
            Set(new CellRect(to, turn, width, b.Y - turn + rough), true);

            _landings.Add(new CellRect(from, a.Top - Landing, width, Landing));
            _landings.Add(new CellRect(to, b.Y, width, Landing));
            Close(way, new CellRect(from, a.Top, width, 1), new CellRect(to, b.Y - 1, width, 1), endsBelow, false);
            if (way == Way.Open) _trapSpots.Add(At((from + to + width) * 0.5f, turn + width * 0.5f));
        }

        /// <summary>Where a hallway leaves one room and enters the next: in line where that works, or with a bend.</summary>
        private void ChooseEnds(int startA, int lengthA, int startB, int lengthB, SimRandom random, out int from, out int to)
        {
            int width = Plan.HallwayWidth;
            int minA = startA + 1, maxA = startA + lengthA - width - 1;
            int minB = startB + 1, maxB = startB + lengthB - width - 1;
            from = minA + Pick(random, maxA - minA + 1);
            to = minB + Pick(random, maxB - minB + 1);
            int low = Math.Max(minA, minB), high = Math.Min(maxA, maxB);
            bool bends = random.Next() < Plan.BendChance && Math.Abs(from - to) >= width;
            if (!bends && low <= high) from = to = low + Pick(random, high - low + 1);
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

        private static int SizeOf(MapRoom room) => room.Cells.Width * room.Cells.Height;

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

        private static T[] Shuffle<T>(T[] items, SimRandom random)
        {
            for (int i = items.Length - 1; i > 0; i--)
            {
                int other = Pick(random, i + 1);
                (items[i], items[other]) = (items[other], items[i]);
            }

            return items;
        }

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
        private Vector2 At(float x, float y) => new Vector2(x, y) - HalfSize;

        public Vector2 CentreOf(int x, int y) => At(x + 0.5f, y + 0.5f);
        internal Vector2 CentreOf(int index) => CentreOf(index % Width, index / Width);
        public Vector2 MinOf(CellRect cells) => At(cells.X, cells.Y);

        /// <summary>The cell a place is in, or -1 for one that is off the map.</summary>
        internal int CellAt(Vector2 position)
        {
            int x = (int)MathF.Floor(position.X + HalfSize.X), y = (int)MathF.Floor(position.Y + HalfSize.Y);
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

        /// <summary>Open, or closed only by the bars of a gate.</summary>
        public bool IsFloor(int x, int y) => x >= 0 && y >= 0 && x < Width && y < Height && (_open[Index(x, y)] || _barred[Index(x, y)]);
        internal bool IsFloor(int index) => index >= 0 && (_open[index] || _barred[index]);
        internal bool IsFloorAt(Vector2 position) => CellAt(position) is var cell && cell >= 0 && (_open[cell] || _barred[cell]);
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
            Vector2 cell = min + HalfSize;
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
                int x0 = (int)MathF.Floor(point.X - margin + HalfSize.X), x1 = (int)MathF.Floor(point.X + margin + HalfSize.X);
                int y0 = (int)MathF.Floor(point.Y - margin + HalfSize.Y), y1 = (int)MathF.Floor(point.Y + margin + HalfSize.Y);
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
            int cx = Math.Clamp((int)MathF.Floor(point.X + HalfSize.X), 0, Width - 1);
            int cy = Math.Clamp((int)MathF.Floor(point.Y + HalfSize.Y), 0, Height - 1);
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
        public bool Sees(Vector2 from, Vector2 to)
        {
            Vector2 a = from + HalfSize, b = to + HalfSize, way = b - a;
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

                if (!IsFloor(x, y)) return false;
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
            return Sees(from + side, to + side) && Sees(from - side, to - side);
        }

        /// <summary>Works out what the party sees from here.</summary>
        internal void Look(Vector2 from, float radius)
        {
            Array.Clear(_visible, 0, _visible.Length);
            int minX = Math.Max(0, (int)(from.X - radius + HalfSize.X)), maxX = Math.Min(Width - 1, (int)(from.X + radius + HalfSize.X));
            int minY = Math.Max(0, (int)(from.Y - radius + HalfSize.Y)), maxY = Math.Min(Height - 1, (int)(from.Y + radius + HalfSize.Y));
            bool isNew = false;
            for (int y = minY; y <= maxY; y++)
            for (int x = minX; x <= maxX; x++)
            {
                int i = Index(x, y);
                Vector2 centre = CentreOf(x, y);
                if (!_open[i] && !_barred[i] || Vector2.DistanceSquared(centre, from) > radius * radius || !Sees(from, centre)) continue;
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

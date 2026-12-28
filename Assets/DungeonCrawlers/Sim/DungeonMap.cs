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
    /// The floor plan of one dungeon, made of cells of one unit. Cells are walls or floor, and doors change them while
    /// the run goes on.
    /// </summary>
    public sealed class DungeonMap
    {
        /// <summary>Solid rock around everything. The sides leave room for a vault behind a cracked wall.</summary>
        private const int SideMargin = 9;
        private const int EdgeMargin = 2;

        private const float DoorLockSeconds = 10f;

        // The four corners each get one of these jobs, in a different order every time.
        private enum Corner
        {
            /// <summary>Joins both of its neighbours, so there is always a way to walk in a circle.</summary>
            Loop,
            Treasury,
            Secret,

            /// <summary>A plain way in, and a hidden way out.</summary>
            Shortcut
        }

        public readonly MapPlan Plan;
        public readonly int Width;
        public readonly int Height;

        /// <summary>Half the size of the whole map in units. Its middle is the middle of the great hall.</summary>
        public readonly Vector2 HalfSize;

        private readonly bool[] _open;
        private readonly bool[] _explored;
        private readonly bool[] _visible;

        /// <summary>Steps from each cell to the nearest wall, up to 3. Walls are 0.</summary>
        private readonly byte[] _clearance;
        private readonly List<int> _floor = new List<int>();
        private readonly List<MapRoom> _rooms = new List<MapRoom>();
        private readonly List<MapDoor> _doors = new List<MapDoor>();
        private readonly List<Vector2> _trapSpots = new List<Vector2>();

        /// <summary>The great hall comes first.</summary>
        public IReadOnlyList<MapRoom> Rooms => _rooms;
        public IReadOnlyList<MapDoor> Doors => _doors;

        /// <summary>The middle of each hallway that everyone can walk through.</summary>
        internal List<Vector2> TrapSpots => _trapSpots;

        /// <summary>Grows every time a wall or door gives way.</summary>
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
            _explored = new bool[Width * Height];
            _visible = new bool[Width * Height];
            _clearance = new byte[Width * Height];
            Build(random);
            Survey();
        }

        // Building

        private void Build(SimRandom random)
        {
            // Rooms stand on a board of three by three, numbered by column and row. The hall is in the middle.
            var board = new MapRoom[3, 3];
            Corner[] jobs = Shuffle((Corner[])Enum.GetValues(typeof(Corner)), random);
            AddRoom(board, 1, 1, RoomKind.Hall, random);
            for (int row = 0; row < 3; row++)
            for (int column = 0; column < 3; column++)
            {
                if (column == 1 && row == 1) continue;
                RoomKind kind = RoomKind.Chamber;
                if (column != 1 && row != 1)
                {
                    Corner job = jobs[column / 2 + row];
                    if (job == Corner.Treasury) kind = RoomKind.Treasury;
                    if (job == Corner.Secret) kind = RoomKind.Secret;
                }

                AddRoom(board, column, row, kind, random);
            }

            JoinAcross(board[0, 1], board[1, 1], random);
            JoinAcross(board[1, 1], board[2, 1], random);
            JoinUp(board[1, 0], board[1, 1], random);
            JoinUp(board[1, 1], board[1, 2], random);

            foreach (int row in new[] { 0, 2 })
            foreach (int column in new[] { 0, 2 })
            {
                // One way leads to the chamber above or below the hall, the other to the one beside it.
                bool acrossFirst = random.Next() < 0.5f;
                for (int i = 0; i < 2; i++)
                {
                    bool isFirst = i == 0, across = isFirst == acrossFirst;
                    Way way = Way.Open;
                    switch (jobs[column / 2 + row])
                    {
                        case Corner.Treasury:
                            // A hidden back door leads past the lock.
                            way = isFirst ? Way.Locked : Way.Hidden;
                            break;
                        case Corner.Secret:
                            if (!isFirst) continue;
                            way = Way.Hidden;
                            break;
                        case Corner.Shortcut:
                            if (!isFirst) way = Way.Hidden;
                            break;
                    }

                    MapRoom corner = board[column, row];
                    if (across && column == 0) JoinAcross(corner, board[1, row], random, way, true);
                    else if (across) JoinAcross(board[1, row], corner, random, way, false);
                    else if (row == 0) JoinUp(corner, board[column, 1], random, way, true);
                    else JoinUp(board[column, 1], corner, random, way, false);
                }
            }

            foreach (MapDoor door in _doors) Set(door.Cells, false);
        }

        private enum Way
        {
            Open,
            Locked,
            Hidden
        }

        private void AddRoom(MapRoom[,] board, int column, int row, RoomKind kind, SimRandom random)
        {
            int slotWidth = column == 1 ? Plan.HallWidth : Plan.ChamberWidth;
            int slotHeight = row == 1 ? Plan.HallHeight : Plan.ChamberHeight;
            int left = SideMargin + (column > 0 ? Plan.ChamberWidth + Plan.HallwayLength : 0) + (column > 1 ? Plan.HallWidth + Plan.HallwayLength : 0);
            int bottom = EdgeMargin + (row > 0 ? Plan.ChamberHeight + Plan.HallwayLength : 0) + (row > 1 ? Plan.HallHeight + Plan.HallwayLength : 0);
            int width = slotWidth, height = slotHeight;
            if (kind != RoomKind.Hall)
            {
                width = Plan.ChamberWidth - Pick(random, Plan.ChamberShrink + 1);
                height = Plan.ChamberHeight - Pick(random, Plan.ChamberShrink + 1);
            }

            var cells = new CellRect(left + Pick(random, slotWidth - width + 1), bottom + Pick(random, slotHeight - height + 1), width, height);
            board[column, row] = new MapRoom(kind, cells);
            _rooms.Add(board[column, row]);
            Set(cells, true);
            if (Plan.Roughness > 0) Roughen(cells, random);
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
        private void JoinAcross(MapRoom left, MapRoom right, SimRandom random, Way way = Way.Open, bool endsLeft = false)
        {
            CellRect a = left.Cells, b = right.Cells;
            ChooseEnds(a.Y, a.Height, b.Y, b.Height, random, out int from, out int to);
            int width = Plan.HallwayWidth;
            int turn = a.Right + 2 + Pick(random, b.X - a.Right - width - 3);
            // A little into both rooms, in case their corners are rough.
            int rough = Plan.Roughness;
            Set(new CellRect(a.Right - rough, from, turn + width - a.Right + rough, width), true);
            Set(new CellRect(turn, Math.Min(from, to), width, Math.Abs(to - from) + width), true);
            Set(new CellRect(turn, to, b.X - turn + rough, width), true);

            Close(way, new CellRect(a.Right, from, 1, width), new CellRect(b.X - 1, to, 1, width), endsLeft, true);
            if (way == Way.Open) _trapSpots.Add(At(turn + width * 0.5f, (from + to + width) * 0.5f));
        }

        /// <summary>A hallway from a room to the one above it.</summary>
        private void JoinUp(MapRoom lower, MapRoom upper, SimRandom random, Way way = Way.Open, bool endsBelow = false)
        {
            CellRect a = lower.Cells, b = upper.Cells;
            ChooseEnds(a.X, a.Width, b.X, b.Width, random, out int from, out int to);
            int width = Plan.HallwayWidth;
            int turn = a.Top + 2 + Pick(random, b.Y - a.Top - width - 3);
            int rough = Plan.Roughness;
            Set(new CellRect(from, a.Top - rough, width, turn + width - a.Top + rough), true);
            Set(new CellRect(Math.Min(from, to), turn, Math.Abs(to - from) + width, width), true);
            Set(new CellRect(to, turn, width, b.Y - turn + rough), true);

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
            if (way == Way.Open) return;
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

        public bool IsOpen(int x, int y) => x >= 0 && y >= 0 && x < Width && y < Height && _open[Index(x, y)];
        internal bool IsOpen(int index) => index >= 0 && _open[index];
        public bool IsOpenAt(Vector2 position) => IsOpen(CellAt(position));

        /// <summary>The party has seen this cell at some time.</summary>
        public bool IsExplored(int x, int y) => _explored[Index(x, y)];
        internal bool IsExploredAt(Vector2 position) => CellAt(position) is var cell && cell >= 0 && _explored[cell];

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

                if (!IsOpen(x, y)) return false;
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
                if (!_open[i] || Vector2.DistanceSquared(centre, from) > radius * radius || !Sees(from, centre)) continue;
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

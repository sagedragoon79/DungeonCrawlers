using System;
using System.Collections.Generic;

namespace DungeonCrawlers.Sim
{
    /// <summary>
    /// Draws a new floor plan room by room, starting at the great hall. A plan that would be dull or unfair is thrown away.
    /// </summary>
    internal sealed class MapGrower
    {
        /// <summary>Rock between two things that do not belong together.</summary>
        private const int RoomGap = 3;
        private const int HallwayGap = 2;

        /// <summary>Hidden doors look for other rooms no further away than this.</summary>
        private const int LongestShortcut = 18;

        private const int MaxWaysPerRoom = 4;

        /// <summary>Nothing may stand where a hallway comes in, so with more there would be little left of what was drawn.</summary>
        private const int MaxWaysPerSpecialRoom = 2;
        private const int Attempts = 4000;

        /// <summary>After this many plans, two loops are enough. A small map may have no space for more.</summary>
        private const int PatientAttempts = 60;
        private const int FewestLoops = 2;

        private readonly MapPlan _plan;
        private readonly SimRandom _random;
        private readonly int _roomCount;
        private int _openLoops, _waysPerSpecialRoom, _mostSpecials;
        private MapSketch _sketch;

        /// <summary>The space each hallway takes.</summary>
        private readonly List<CellRect> _taken = new List<CellRect>();

        /// <summary>Rooms drawn by hand that still need a place.</summary>
        private readonly List<SpecialRoom> _specials = new List<SpecialRoom>();

        /// <summary>The mirror image of each room, which can be the room itself. Only used by mirrored plans.</summary>
        private readonly List<int> _twins = new List<int>();

        private MapGrower(MapPlan plan, int roomCount, SimRandom random)
        {
            _plan = plan;
            _roomCount = roomCount;
            _random = random;
        }

        /// <param name="attempts">How many plans it took.</param>
        public static MapSketch Grow(MapPlan plan, int roomCount, SimRandom random, out int attempts)
        {
            var grower = new MapGrower(plan, roomCount, random);
            for (attempts = 1; attempts <= Attempts; attempts++)
            {
                grower._openLoops = attempts > PatientAttempts ? FewestLoops : plan.OpenLoops;
                grower._waysPerSpecialRoom = attempts > PatientAttempts ? MaxWaysPerSpecialRoom + 1 : MaxWaysPerSpecialRoom;
                grower._mostSpecials = attempts > PatientAttempts * 14 ? 0 : attempts > PatientAttempts * 7 ? 1 : 3;
                if (grower.TryGrow()) return grower._sketch;
            }

            throw new InvalidOperationException($"No {plan.Style} map with {roomCount} rooms fits together.");
        }

        private bool IsMirrored => _plan.Style == MapStyle.Mirrored;

        private bool TryGrow()
        {
            _sketch = new MapSketch();
            _taken.Clear();
            _twins.Clear();
            Add(new CellRect(-_plan.HallWidth / 2, -_plan.HallHeight / 2, _plan.HallWidth, _plan.HallHeight), RoomKind.Hall);
            _twins.Add(0);
            DrawSpecials();
            for (int i = 0; i < _roomCount * 40 && _sketch.Rooms.Count < _roomCount; i++) AddRoomSomewhere();
            if (_sketch.Rooms.Count < _roomCount || _specials.Count > 0) return false;
            CloseLoops();
            return HideRooms() && IsFair() && ChooseRooms();
        }

        // Rooms

        private void Add(CellRect cells, RoomKind kind = RoomKind.Chamber) => _sketch.Rooms.Add(new SketchedRoom { Cells = cells, Kind = kind });

        private void AddRoomSomewhere()
        {
            int count = _sketch.Rooms.Count;
            // The last room is where a winding dungeon goes on.
            int parent = _random.Next() < _plan.Winding ? count - 1 : Pick(count);
            if (WaysOf(parent) >= MostWaysOf(parent)) return;
            CellRect from = _sketch.Rooms[parent].Cells;
            bool isSideways = _random.Next() < 0.5f, isBack = _random.Next() < 0.5f;
            SpecialRoom special = _specials.Count > 0 && _random.Next() < 0.4f ? _specials[0] : null;
            (int width, int height) = special != null ? (special.Width, special.Height) : RoomSize();
            int gap = _plan.HallwayLength + Pick(_plan.HallwayStretch + 1);
            bool isOnAxis = IsMirrored && !isSideways && _twins[parent] == parent && _random.Next() < 0.5f;
            // The middle of an odd number of cells is not on the axis.
            if (isOnAxis && special != null && width % 2 > 0) return;
            if (isOnAxis) width += width % 2;
            CellRect cells;
            if (isSideways)
                cells = new CellRect(isBack ? from.X - gap - width : from.Right + gap, Beside(from.Y, from.Height, height), width, height);
            else
                cells = new CellRect(isOnAxis ? -width / 2 : Beside(from.X, from.Width, width), isBack ? from.Y - gap - height : from.Top + gap, width, height);
            if (!IsFree(cells, RoomGap, -1, -1)) return;

            CellRect twin = Mirror(cells);
            bool hasTwin = IsMirrored && !isOnAxis;
            // A pair stands well apart, or it would be one odd room across the axis.
            if (hasTwin && (count + 2 > _roomCount || Touch(cells, twin, RoomGap) || !IsFree(twin, RoomGap, -1, -1))) return;
            if (!FitsOnMap(cells) || hasTwin && !FitsOnMap(twin)) return;

            Add(cells);
            _sketch.Rooms[count].Special = special;
            _twins.Add(count);
            if (hasTwin)
            {
                Add(twin);
                _twins[count] = count + 1;
                _twins.Add(count);
            }

            if (TryJoin(parent, count))
            {
                if (special != null) _specials.RemoveAt(0);
                return;
            }

            _sketch.Rooms.RemoveRange(count, _sketch.Rooms.Count - count);
            _twins.RemoveRange(count, _twins.Count - count);
        }

        private void DrawSpecials()
        {
            _specials.Clear();
            _specials.AddRange(_plan.SpecialRooms);
            Shuffle(_specials);
            // Most rooms stay free for everything else a run needs.
            int count = Math.Min(_specials.Count, Math.Min(_mostSpecials, Math.Max(1, (_roomCount - 7) / 2)));
            _specials.RemoveRange(count, _specials.Count - count);
        }

        private (int Width, int Height) RoomSize()
        {
            // A hallway needs a little wall on both sides.
            int least = Math.Max(8, _plan.HallwayWidth + 3);
            int width = Math.Max(least, _plan.ChamberWidth - Pick(_plan.ChamberShrink + 1));
            int height = Math.Max(least, _plan.ChamberHeight - Pick(_plan.ChamberShrink + 1));
            float kind = _random.Next();
            if (kind < _plan.LongRooms) width = Math.Max(20, width + 6 + Pick(5));
            else if (kind < _plan.LongRooms + _plan.LargeRooms) (width, height) = (width + 4, height + 4);
            return _random.Next() < 0.35f ? (height, width) : (width, height);
        }

        /// <summary>Where a room begins that is as good as in line with another one.</summary>
        private int Beside(int start, int length, int size)
        {
            if (_plan.IsOrderly) return start + (length - size) / 2;
            int overlap = _plan.HallwayWidth + 2;
            int stray = _random.Next() < _plan.BendChance ? 6 : 0;
            int low = start + overlap - size - stray, high = start + length - overlap + stray;
            return low + Pick(high - low + 1);
        }

        private bool FitsOnMap(CellRect cells)
        {
            CellRect all = _sketch.Bounds;
            return Math.Max(all.Right, cells.Right) - Math.Min(all.X, cells.X) <= _plan.LargestWidth &&
                   Math.Max(all.Top, cells.Top) - Math.Min(all.Y, cells.Y) <= _plan.LargestHeight;
        }

        private static CellRect Mirror(CellRect cells) => new CellRect(-cells.Right, cells.Y, cells.Width, cells.Height);

        private static bool Touch(CellRect a, CellRect b, int gap) =>
            a.X < b.Right + gap && b.X < a.Right + gap && a.Y < b.Top + gap && b.Y < a.Top + gap;

        /// <summary>Nothing else is here, apart from two rooms that may be.</summary>
        private bool IsFree(CellRect cells, int gap, int one, int other)
        {
            for (int i = 0; i < _sketch.Rooms.Count; i++)
                if (i != one && i != other && Touch(cells, _sketch.Rooms[i].Cells, gap)) return false;
            foreach (CellRect way in _taken)
                if (Touch(cells, way, HallwayGap)) return false;
            return true;
        }

        // Hallways

        /// <summary>Adds a hallway between two rooms, and its mirror image.</summary>
        private bool TryJoin(int a, int b)
        {
            SketchedWay way = WayBetween(a, b);
            if (way == null) return false;
            CellRect cells = SpaceOf(way);
            if (!IsFree(cells, HallwayGap, a, b)) return false;
            if (!IsMirrored)
            {
                _taken.Add(cells);
                _sketch.Ways.Add(way);
                return true;
            }

            int width = _plan.HallwayWidth;
            CellRect image = Mirror(cells);
            bool isOwnImage = _twins[a] == b || _twins[a] == a && _twins[b] == b;
            if (isOwnImage)
            {
                // It has to lie on the axis, or straight across it.
                if (way.IsSideways) way.End = way.Start;
                else way.Start = way.End = -width / 2;
                if (!FitsBoth(way) || !IsFree(SpaceOf(way), HallwayGap, a, b)) return false;
                _taken.Add(SpaceOf(way));
                _sketch.Ways.Add(way);
                return true;
            }

            if (Touch(cells, image, HallwayGap) || !IsFree(image, HallwayGap, _twins[a], _twins[b])) return false;
            _taken.Add(cells);
            _taken.Add(image);
            _sketch.Ways.Add(way);
            _sketch.Ways.Add(way.IsSideways
                ? new SketchedWay { From = _twins[way.To], To = _twins[way.From], IsSideways = true, Start = way.End, End = way.Start, Turn = -way.Turn - width }
                : new SketchedWay { From = _twins[way.From], To = _twins[way.To], Start = -way.Start - width, End = -way.End - width, Turn = way.Turn });
            return true;
        }

        /// <summary>A hallway that leaves from facing walls, or null if the rooms do not face each other.</summary>
        private SketchedWay WayBetween(int a, int b)
        {
            CellRect one = _sketch.Rooms[a].Cells, other = _sketch.Rooms[b].Cells;
            bool isSideways = one.Right <= other.X || other.Right <= one.X;
            bool isUp = one.Top <= other.Y || other.Top <= one.Y;
            // Rooms that lie at an angle can be joined either way.
            if (isSideways && isUp) isSideways = _random.Next() < 0.5f;
            else if (!isSideways && !isUp) return null;
            if (isSideways ? other.X < one.X : other.Y < one.Y) (a, b, one, other) = (b, a, other, one);
            int gap = isSideways ? other.X - one.Right : other.Y - one.Top;
            if (gap < _plan.HallwayLength || gap > LongestShortcut) return null;

            bool isShort = gap < _plan.HallwayWidth + 4;
            var way = new SketchedWay { From = a, To = b, IsSideways = isSideways };
            if (isSideways) ChooseEnds(one.Y, one.Height, other.Y, other.Height, isShort, way);
            else ChooseEnds(one.X, one.Width, other.X, other.Width, isShort, way);
            // Without enough rock on both sides, a bend would break through the wall beside a door.
            if (isShort && way.Start != way.End) return null;
            // A detour much longer than the gap would be a hallway along a wall.
            if (Math.Abs(way.Start - way.End) > gap + 8) return null;
            way.Turn = (isSideways ? one.Right : one.Top) + 2 + Pick(gap - _plan.HallwayWidth - 3);
            return way;
        }

        private bool FitsBoth(SketchedWay way) => IsInWall(_sketch.Rooms[way.From].Cells, way.Start, way.IsSideways) && IsInWall(_sketch.Rooms[way.To].Cells, way.End, way.IsSideways);

        private bool IsInWall(CellRect room, int start, bool isSideways) => isSideways
            ? start > room.Y && start + _plan.HallwayWidth < room.Top
            : start > room.X && start + _plan.HallwayWidth < room.Right;

        /// <summary>Where a hallway leaves one room and enters the next: in line where that works, or with a bend.</summary>
        private void ChooseEnds(int startA, int lengthA, int startB, int lengthB, bool isShort, SketchedWay way)
        {
            int width = _plan.HallwayWidth;
            int minA = startA + 1, maxA = startA + lengthA - width - 1;
            int minB = startB + 1, maxB = startB + lengthB - width - 1;
            way.Start = minA + Pick(maxA - minA + 1);
            way.End = minB + Pick(maxB - minB + 1);
            int low = Math.Max(minA, minB), high = Math.Min(maxA, maxB);
            bool bends = _random.Next() < _plan.BendChance && Math.Abs(way.Start - way.End) >= width;
            if ((!bends || isShort) && low <= high) way.Start = way.End = _plan.IsOrderly ? (low + high) / 2 : low + Pick(high - low + 1);
        }

        private CellRect SpaceOf(SketchedWay way)
        {
            CellRect from = _sketch.Rooms[way.From].Cells, to = _sketch.Rooms[way.To].Cells;
            int low = Math.Min(way.Start, way.End), breadth = Math.Abs(way.Start - way.End) + _plan.HallwayWidth;
            return way.IsSideways ? new CellRect(from.Right, low, to.X - from.Right, breadth) : new CellRect(low, from.Top, breadth, to.Y - from.Top);
        }

        private int MostWaysOf(int room) => _sketch.Rooms[room].Special != null ? _waysPerSpecialRoom : MaxWaysPerRoom;

        private int WaysOf(int room) => _sketch.Ways.FindAll(w => w.Joins(room)).Count;

        /// <summary>Joins rooms that are close to each other but far apart for someone who walks.</summary>
        private void CloseLoops()
        {
            var pairs = new List<(int A, int B)>();
            for (int a = 0; a < _sketch.Rooms.Count; a++)
            for (int b = a + 1; b < _sketch.Rooms.Count; b++) pairs.Add((a, b));
            Shuffle(pairs);
            foreach (int shortest in new[] { 3, 2 })
            foreach ((int a, int b) in pairs)
            {
                if (_sketch.Ways.Count - _sketch.Rooms.Count + 1 >= _plan.Loops) return;
                if (_sketch.AreJoined(a, b) || WaysOf(a) >= MostWaysOf(a) + (a == 0 ? 1 : 0) || WaysOf(b) >= MostWaysOf(b)) continue;
                if (_sketch.StepsFrom(a, false)[b] < shortest) continue;
                TryJoin(a, b);
            }
        }

        // What the rooms are for

        /// <summary>Picks the treasury and the secret room, and hides a shortcut or two.</summary>
        private bool HideRooms()
        {
            int treasury = RoomToClose(-1);
            if (treasury < 0) return false;
            _sketch.Rooms[treasury].Kind = RoomKind.Treasury;
            bool isLocked = false;
            foreach (SketchedWay way in _sketch.Ways)
            {
                if (!way.Joins(treasury)) continue;
                way.Way = isLocked ? Way.Hidden : Way.Locked;
                isLocked = true;
            }

            int secret = RoomToClose(treasury);
            if (secret < 0) return false;
            _sketch.Rooms[secret].Kind = RoomKind.Secret;
            foreach (SketchedWay way in _sketch.Ways)
                if (way.Joins(secret)) way.Way = Way.Hidden;

            int hidden = _sketch.Ways.FindAll(w => w.Way == Way.Hidden).Count;
            var ways = new List<SketchedWay>(_sketch.Ways);
            Shuffle(ways);
            foreach (SketchedWay way in ways)
            {
                if (hidden >= _plan.HiddenWays) break;
                if (way.Way != Way.Open) continue;
                way.Way = Way.Hidden;
                if (IsFair()) hidden++;
                else way.Way = Way.Open;
            }

            return hidden >= 2 && hidden <= 5;
        }

        /// <summary>A small room that nobody has to walk through, or -1.</summary>
        private int RoomToClose(int treasury)
        {
            int best = -1;
            float bestScore = float.MaxValue;
            for (int i = 1; i < _sketch.Rooms.Count; i++)
            {
                if (_sketch.IsClosed(i) || _sketch.Rooms[i].Special != null || treasury >= 0 && _sketch.AreJoined(i, treasury)) continue;
                int[] steps = _sketch.StepsFrom(0, true, i);
                bool isNeeded = false;
                for (int k = 0; k < steps.Length; k++) isNeeded |= k != i && !_sketch.IsClosed(k) && steps[k] < 0;
                if (isNeeded) continue;
                float score = WaysOf(i) * 60f + _sketch.Rooms[i].Cells.Width * _sketch.Rooms[i].Cells.Height * 0.5f + _random.Next() * 60f;
                if (score >= bestScore) continue;
                bestScore = score;
                best = i;
            }

            return best;
        }

        /// <summary>
        /// Everything that is not closed can be reached, there are loops to lead a crowd around, and few rooms where it
        /// could corner the party.
        /// </summary>
        private bool IsFair()
        {
            int[] steps = _sketch.StepsFrom(0, true);
            int rooms = 0, ends = 0;
            for (int i = 0; i < _sketch.Rooms.Count; i++)
            {
                if (_sketch.IsClosed(i)) continue;
                if (steps[i] < 0) return false;
                rooms++;
                if (_sketch.OpenWaysOf(i) == 1) ends++;
            }

            int ways = _sketch.Ways.FindAll(w => w.Way == Way.Open).Count;
            return ways - rooms + 1 >= _openLoops && ends <= _plan.DeadEnds && _sketch.OpenWaysOf(0) >= 2;
        }

        private bool ChooseRooms()
        {
            int[] steps = _sketch.StepsFrom(0, true);
            var starts = new List<int>();
            for (int i = 1; i < _sketch.Rooms.Count; i++)
            {
                if (_sketch.Rooms[i].Kind != RoomKind.Chamber || _sketch.Rooms[i].Special != null) continue;
                // Close to the hall, and with more than one way to go.
                if (steps[i] <= 2 && _sketch.OpenWaysOf(i) >= 2) starts.Add(i);
            }

            if (starts.Count == 0) return false;
            _sketch.StartRoom = starts[Pick(starts.Count)];
            for (int i = 1; i < _sketch.Rooms.Count; i++)
            {
                CellRect cells = _sketch.Rooms[i].Cells;
                if (_sketch.Rooms[i].Kind != RoomKind.Chamber || _sketch.Rooms[i].Special != null || i == _sketch.StartRoom || cells.Width < 11 || cells.Height < 8 || cells.Width >= 20 || cells.Height >= 20) continue;
                if (_sketch.PuzzleRoom < 0 || cells.Width * cells.Height > SizeOf(_sketch.PuzzleRoom)) _sketch.PuzzleRoom = i;
            }

            return _sketch.PuzzleRoom >= 0;
        }

        private int SizeOf(int room) => _sketch.Rooms[room].Cells.Width * _sketch.Rooms[room].Cells.Height;

        private int Pick(int count) => count <= 1 ? 0 : (int)(_random.Next() * count);

        private void Shuffle<T>(List<T> items)
        {
            for (int i = items.Count - 1; i > 0; i--)
            {
                int other = Pick(i + 1);
                (items[i], items[other]) = (items[other], items[i]);
            }
        }
    }
}

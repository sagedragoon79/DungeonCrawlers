using System;
using System.Collections.Generic;

namespace DungeonCrawlers.Sim
{
    /// <summary>How a hallway is closed off.</summary>
    internal enum Way
    {
        Open,
        Locked,

        /// <summary>A hidden door at both ends.</summary>
        Hidden
    }

    /// <summary>A hallway between two rooms. The first one lies to the left of the other, or below it.</summary>
    internal sealed class SketchedWay
    {
        public int From;
        public int To;
        public Way Way;

        /// <summary>It leads from left to right instead of up.</summary>
        public bool IsSideways;

        /// <summary>The first row of cells where it leaves one room and enters the other.</summary>
        public int Start;
        public int End;

        /// <summary>The first cell of the bend, counted along the hallway.</summary>
        public int Turn;

        public bool Joins(int room) => From == room || To == room;
        public int OtherThan(int room) => From == room ? To : From;
    }

    internal sealed class SketchedRoom
    {
        public CellRect Cells;
        public RoomKind Kind = RoomKind.Chamber;

        /// <summary>Drawn by hand, or null.</summary>
        public SpecialRoom Special;
    }

    /// <summary>
    /// The rooms and hallways of a floor before anything is built. The middle of the great hall is at 0, 0, and the other
    /// rooms can lie anywhere around it.
    /// </summary>
    internal sealed class MapSketch
    {
        /// <summary>The great hall comes first.</summary>
        public readonly List<SketchedRoom> Rooms = new List<SketchedRoom>();
        public readonly List<SketchedWay> Ways = new List<SketchedWay>();

        /// <summary>Where the party begins.</summary>
        public int StartRoom;

        /// <summary>A chamber with space for a puzzle, or -1.</summary>
        public int PuzzleRoom = -1;

        /// <summary>The block of cells that holds everything.</summary>
        public CellRect Bounds
        {
            get
            {
                int left = int.MaxValue, bottom = int.MaxValue, right = int.MinValue, top = int.MinValue;
                foreach (SketchedRoom room in Rooms)
                {
                    left = Math.Min(left, room.Cells.X);
                    bottom = Math.Min(bottom, room.Cells.Y);
                    right = Math.Max(right, room.Cells.Right);
                    top = Math.Max(top, room.Cells.Top);
                }

                return new CellRect(left, bottom, right - left, top - bottom);
            }
        }

        public bool AreJoined(int a, int b) => Ways.Exists(w => w.Joins(a) && w.Joins(b));

        /// <summary>Hallways from each room to the next on the shortest way, or -1 where there is no way.</summary>
        /// <param name="isOpenOnly">Leaves out hidden and locked hallways.</param>
        /// <param name="without">Nobody can walk through this room.</param>
        public int[] StepsFrom(int room, bool isOpenOnly, int without = -1)
        {
            var steps = new int[Rooms.Count];
            Array.Fill(steps, -1);
            steps[room] = 0;
            var toVisit = new Queue<int>();
            toVisit.Enqueue(room);
            while (toVisit.Count > 0)
            {
                int at = toVisit.Dequeue();
                foreach (SketchedWay way in Ways)
                {
                    if (!way.Joins(at) || isOpenOnly && way.Way != Way.Open) continue;
                    int next = way.OtherThan(at);
                    if (next == without || steps[next] >= 0) continue;
                    steps[next] = steps[at] + 1;
                    toVisit.Enqueue(next);
                }
            }

            return steps;
        }

        public int OpenWaysOf(int room)
        {
            int count = 0;
            foreach (SketchedWay way in Ways)
                if (way.Way == Way.Open && way.Joins(room)) count++;
            return count;
        }

        public bool IsClosed(int room) => Rooms[room].Kind == RoomKind.Treasury || Rooms[room].Kind == RoomKind.Secret;
    }
}

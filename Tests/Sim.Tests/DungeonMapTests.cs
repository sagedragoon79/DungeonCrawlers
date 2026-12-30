using System;
using System.Linq;
using System.Numerics;
using System.Text;
using DungeonCrawlers.Sim;
using NUnit.Framework;

namespace DungeonCrawlers.Tests
{
    public class DungeonMapTests
    {
        /// <summary>Every dungeon in turn, with every kind of room and between 9 and 14 rooms.</summary>
        private static DungeonMap MapFor(int seed)
        {
            var config = new SimConfig();
            Dungeon.All[seed % 5].ApplyTo(config);
            MapPlan plan = config.Map;
            plan.Shapes = new[] { (RoomShape)(seed % 7) };
            var random = new SimRandom(seed * 7919 + 1);
            return new DungeonMap(plan, plan.RoomsAt(1 + seed % 30, random), random);
        }

        internal static string Draw(DungeonMap map)
        {
            var text = new StringBuilder();
            for (int y = map.Height - 1; y >= 0; y--)
            {
                for (int x = 0; x < map.Width; x++)
                {
                    char c = map.IsOpen(x, y) ? '.' : '#';
                    if (map.FurnitureAt(x, y) != Furniture.None) c = map.FurnitureAt(x, y).ToString()[0];
                    foreach (MapDoor door in map.Doors)
                        if (x >= door.Cells.X && x < door.Cells.Right && y >= door.Cells.Y && y < door.Cells.Top) c = door.IsSecret ? '?' : 'D';
                    foreach (MapGate gate in map.Gates)
                        if (x >= gate.Cells.X && x < gate.Cells.Right && y >= gate.Cells.Y && y < gate.Cells.Top) c = '=';
                    if (map.TrapSpots.Any(s => Vector2.Distance(s, map.CentreOf(x, y)) < 1f)) c = '^';
                    text.Append(c);
                }

                text.AppendLine();
            }

            return text.ToString();
        }

        [Test, Explicit("Prints a few maps.")]
        public void DrawMaps()
        {
            for (int seed = 0; seed < 10; seed++)
            {
                DungeonMap map = MapFor(seed);
                TestContext.Out.WriteLine($"{(DungeonKind)(seed % 5)}, {map.Rooms.Count} rooms, {map.Width} x {map.Height}, start at {map.StartRoom.Middle}, {string.Join(" ", map.Rooms.Select(r => r.Shape))}\n{Draw(map)}");
            }
        }

        [Test]
        public void EveryRoomCanBeReached([Range(0, 60)] int seed)
        {
            DungeonMap map = MapFor(seed);
            var field = new FlowField(map);
            field.Lead(map.StartRoom.Middle);
            foreach (MapRoom room in map.Rooms)
            {
                Vector2 middle = room.Middle;
                bool closed = room.Kind == RoomKind.Treasury || room.Kind == RoomKind.Secret;
                Assert.That(float.IsInfinity(field.DistanceFrom(middle)), Is.EqualTo(closed), $"{room.Kind} at {room.Cells.X} {room.Cells.Y} {room.Cells.Width} {room.Cells.Height}\n{Draw(map)}");
            }

            foreach (MapDoor door in map.Doors) map.Open(door);
            field.Lead(map.StartRoom.Middle);
            int cutOff = map.Floor.Count(cell => float.IsInfinity(field.DistanceFrom(map.CentreOf(cell))));
            Assert.That(cutOff, Is.Zero, Draw(map));
        }

        [Test]
        public void HasALockedTreasuryASecretRoomAndHallwaysWithTraps([Range(0, 20)] int seed)
        {
            DungeonMap map = MapFor(seed);
            Assert.That(map.Rooms.Count, Is.InRange(9, 14));
            Assert.That(map.Rooms.Count(r => r.Kind == RoomKind.Chamber), Is.InRange(4, 11), "room for all that a run has to offer");
            Assert.That(map.Rooms.Count(r => r.Kind == RoomKind.Treasury), Is.EqualTo(1));
            Assert.That(map.Rooms.Count(r => r.Kind == RoomKind.Secret), Is.EqualTo(1));
            Assert.That(map.Doors.Count(d => !d.IsSecret), Is.EqualTo(1));
            Assert.That(map.Doors.Count(d => d.IsSecret), Is.InRange(4, 10));
            Assert.That(map.Gates.Count, Is.EqualTo(2));
            Assert.That(map.TrapSpots.Count, Is.GreaterThanOrEqualTo(4));
            Assert.That(map.TrapSpots.All(map.IsOpenAt));
        }

        [Test]
        public void WallsPushEveryoneOut()
        {
            var random = new SimRandom(5);
            for (int seed = 0; seed < 20; seed++)
            {
                DungeonMap map = MapFor(seed);
                for (int i = 0; i < 2000; i++)
                {
                    var point = new Vector2(random.Next() * 2f - 1f, random.Next() * 2f - 1f) * map.HalfSize * 1.1f;
                    float margin = random.Next() < 0.5f ? 0.4f : 1f;
                    Vector2 pushed = map.PushOutOfWalls(point, margin);
                    bool isFree = map.PushOutOfWalls(pushed, margin) == pushed;
                    for (float angle = 0f; angle < 6.28f; angle += 0.4f)
                        isFree &= map.IsOpenAt(pushed + new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * (margin - 0.05f));
                    if (!isFree) Assert.Fail($"seed {seed} {point} went to {pushed} with {margin}");
                }
            }
        }

        [Test]
        public void WalkingTheFieldLeadsToTheGoal([Range(0, 20)] int seed)
        {
            DungeonMap map = MapFor(seed);
            var field = new FlowField(map);
            field.Lead(map.StartRoom.Middle);
            foreach (MapRoom room in map.Rooms.Where(r => r.Kind == RoomKind.Chamber))
            foreach (float radius in new[] { 0.35f, 1.1f })
            {
                Vector2 at = room.Middle;
                float steps = 0f;
                while (Vector2.Distance(at, map.StartRoom.Middle) > 1.5f && steps < 250f)
                {
                    at = map.PushOutOfWalls(at + field.Toward(at, radius) * 0.05f, radius);
                    steps += 0.05f;
                }

                Assert.That(steps, Is.LessThan(250f), $"{room.Kind} stuck at {at}\n{Draw(map)}");
            }
        }

        [Test]
        public void SpecialRoomsAreWhole()
        {
            foreach (SpecialRoom room in SpecialRoom.All)
            {
                for (int y = 0; y < room.Height; y++)
                for (int x = 0; x < room.Width; x++)
                    if (room.At(x, y, 0) == Furniture.Upper) Assert.That(room.At(x, y - 1, 0), Is.EqualTo(Furniture.Coffin), room.Name);
                Assert.That(room.Width, Is.InRange(12, 19), room.Name);
                Assert.That(room.Height, Is.InRange(9, 14), room.Name);
                // A crowd gets everywhere: each free cell belongs to a free square of three by three.
                bool IsFree(int x, int y) => x >= 0 && y >= 0 && x < room.Width && y < room.Height && room.At(x, y, 0) == Furniture.None && !room.IsRock(x, y, 0);
                bool IsWide(int x, int y) => Enumerable.Range(0, 9).All(i => IsFree(x + i % 3 - 1, y + i / 3 - 1));
                for (int y = 0; y < room.Height; y++)
                for (int x = 0; x < room.Width; x++)
                    if (IsFree(x, y)) Assert.That(Enumerable.Range(0, 9).Any(i => IsWide(x + i % 3 - 1, y + i / 3 - 1)), $"{room.Name} is narrow at {x}, {y}");
                (int markX, int markY) = room.MarkedCell(0);
                Assert.That(room.At(markX, markY, 0), Is.EqualTo(Furniture.None), room.Name);
            }
        }

        [Test]
        public void EveryMapHasSpecialRoomsWithMostOfTheirThings()
        {
            var seen = new System.Collections.Generic.Dictionary<SpecialRoom, (int Planned, int Left)>();
            for (int seed = 0; seed < 300; seed++)
            {
                DungeonMap map = MapFor(seed);
                MapRoom[] rooms = map.Rooms.Where(r => r.Special != null).ToArray();
                Assert.That(rooms.Length, Is.InRange(1, 3), $"seed {seed}");
                foreach (MapRoom room in rooms)
                {
                    int planned = 0, left = 0;
                    for (int y = 0; y < room.Cells.Height; y++)
                    for (int x = 0; x < room.Cells.Width; x++)
                    {
                        if (room.Special.At(x, y, 0) != Furniture.None) planned++;
                        if (map.FurnitureAt(room.Cells.X + x, room.Cells.Y + y) != Furniture.None) left++;
                    }

(int planned, int left) sum = seen.TryGetValue(room.Special, out var before) ? before : default;
                    seen[room.Special] = (sum.planned + planned, sum.left + left);
                    Assert.That(left, Is.GreaterThan(0), $"{room.Special.Name}, seed {seed}\n{Draw(map)}");
                    Assert.That(map.IsOpenAt(room.Mark), room.Special.Name);
                }
            }

            Assert.That(seen.Keys, Is.EquivalentTo(SpecialRoom.All));
            foreach ((SpecialRoom room, (int planned, int left)) in seen)
            {
                Console.WriteLine($"{room.Name}: {(float)left / planned:P0}");
                Assert.That(left, Is.GreaterThan(planned * 0.5f), room.Name);
            }
        }

        [Test, Explicit("Counts how many plans are thrown away before one is good, and how large the maps are.")]
        public void GrowthReport()
        {
            for (int kind = 0; kind < 5; kind++)
            for (int rooms = 9; rooms <= 14; rooms++)
            {
                var config = new SimConfig();
                Dungeon.All[kind].ApplyTo(config);
                int most = 0, sum = 0, failed = 0, width = 0, height = 0;
                const int maps = 200;
                var watch = System.Diagnostics.Stopwatch.StartNew();
                for (int seed = 0; seed < maps; seed++)
                {
                    try
                    {
                        MapSketch sketch = MapGrower.Grow(config.Map, rooms, new SimRandom(seed * 131 + 7), out int attempts);
                        most = Math.Max(most, attempts);
                        sum += attempts;
                        width += sketch.Bounds.Width;
                        height += sketch.Bounds.Height;
                    }
                    catch (InvalidOperationException)
                    {
                        failed++;
                    }
                }

                TestContext.Out.WriteLine($"{(DungeonKind)kind} {rooms}: {sum / (float)maps:0.0} plans, {most} at most, {failed} failed, {width / maps} x {height / maps}, {watch.ElapsedMilliseconds / (float)maps:0.0} ms");
            }
        }
    }
}

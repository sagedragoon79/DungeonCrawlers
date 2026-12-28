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
        /// <summary>Every fifth seed has the same layout, and every seventh the same kind of rooms.</summary>
        private static DungeonMap MapFor(int seed, int roughness = 0) => new DungeonMap(new MapPlan
        {
            Roughness = roughness, Layouts = new[] { (MapLayout)(seed % 5) }, Shapes = new[] { (RoomShape)(seed % 7) }
        }, new SimRandom(seed * 7919 + 1));

        private static string Draw(DungeonMap map)
        {
            var text = new StringBuilder();
            for (int y = map.Height - 1; y >= 0; y--)
            {
                for (int x = 0; x < map.Width; x++)
                {
                    char c = map.IsOpen(x, y) ? '.' : '#';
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
                DungeonMap map = MapFor(seed, seed % 4);
                TestContext.Out.WriteLine($"{map.Layout}, {string.Join(" ", map.Rooms.Select(r => r.Shape))}\n{Draw(map)}");
            }
        }

        [Test]
        public void EveryRoomCanBeReached([Range(0, 60)] int seed)
        {
            DungeonMap map = MapFor(seed, seed % 4);
            var field = new FlowField(map);
            field.Lead(Vector2.Zero);
            foreach (MapRoom room in map.Rooms)
            {
                Vector2 middle = room.Middle;
                bool closed = room.Kind == RoomKind.Treasury || room.Kind == RoomKind.Secret;
                Assert.That(float.IsInfinity(field.DistanceFrom(middle)), Is.EqualTo(closed), $"{room.Kind} at {room.Cells.X} {room.Cells.Y} {room.Cells.Width} {room.Cells.Height}\n{Draw(map)}");
            }

            foreach (MapDoor door in map.Doors) map.Open(door);
            field.Lead(Vector2.Zero);
            int cutOff = map.Floor.Count(cell => float.IsInfinity(field.DistanceFrom(map.CentreOf(cell))));
            Assert.That(cutOff, Is.Zero, Draw(map));
        }

        [Test]
        public void HasALockedTreasuryASecretRoomAndHallwaysWithTraps([Range(0, 20)] int seed)
        {
            DungeonMap map = MapFor(seed);
            Assert.That(map.Rooms.Count, Is.InRange(7, 9));
            Assert.That(map.Rooms.Count(r => r.Kind == RoomKind.Chamber), Is.InRange(4, 6), "room for all that a run has to offer");
            Assert.That(map.Rooms.Count(r => r.Kind == RoomKind.Treasury), Is.EqualTo(1));
            Assert.That(map.Rooms.Count(r => r.Kind == RoomKind.Secret), Is.EqualTo(1));
            Assert.That(map.Doors.Count(d => !d.IsSecret), Is.EqualTo(1));
            Assert.That(map.Doors.Count(d => d.IsSecret), Is.InRange(4, 8));
            Assert.That(map.Gates.Count, Is.EqualTo(2));
            Assert.That(map.TrapSpots.Count, Is.GreaterThanOrEqualTo(5));
            Assert.That(map.TrapSpots.All(map.IsOpenAt));
        }

        [Test]
        public void WallsPushEveryoneOut()
        {
            var random = new SimRandom(5);
            for (int seed = 0; seed < 20; seed++)
            {
                DungeonMap map = MapFor(seed, seed % 4);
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
            DungeonMap map = MapFor(seed, seed % 4);
            var field = new FlowField(map);
            field.Lead(Vector2.Zero);
            foreach (MapRoom room in map.Rooms.Where(r => r.Kind == RoomKind.Chamber))
            foreach (float radius in new[] { 0.35f, 1.1f })
            {
                Vector2 at = room.Middle;
                float steps = 0f;
                while (at.Length() > 1.5f && steps < 100f)
                {
                    at = map.PushOutOfWalls(at + field.Toward(at, radius) * 0.05f, radius);
                    steps += 0.05f;
                }

                Assert.That(steps, Is.LessThan(100f), $"{room.Kind} stuck at {at}\n{Draw(map)}");
            }
        }
    }
}

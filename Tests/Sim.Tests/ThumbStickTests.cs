using System;
using System.Numerics;
using DungeonCrawlers.Game;
using NUnit.Framework;

namespace DungeonCrawlers.Tests
{
    [Parallelizable(ParallelScope.All)]
    public class ThumbStickTests
    {
        private const float Radius = 140f;
        private static readonly Vector2 Screen = new Vector2(2400f, 1080f);

        private static Vector2 Push(ThumbStick stick) => (stick.Knob - stick.Centre) / Radius;

        private static ThumbStick Slide(Vector2 from, params Vector2[] stops)
        {
            var stick = new ThumbStick();
            stick.Press(from, Radius, Screen);
            foreach (Vector2 to in stops)
            {
                for (int i = 1; i <= 30; i++) stick.Drag(Vector2.Lerp(from, to, i / 30f), Radius, Screen);
                from = to;
            }
            return stick;
        }

        private static void AssertClose(Vector2 actual, Vector2 expected) =>
            Assert.That(Vector2.Distance(actual, expected), Is.LessThan(0.01f), $"{actual} is not {expected}");

        // The last one lands so close to the edge that there is less than a radius left to slide.
        [TestCase(500f, 500f, 0f, 500f, -1f, 0f)]
        [TestCase(500f, 500f, 40f, 500f, -1f, 0f)]
        [TestCase(500f, 500f, 500f, 0f, 0f, -1f)]
        [TestCase(500f, 500f, 500f, 1080f, 0f, 1f)]
        [TestCase(60f, 500f, 0f, 500f, -1f, 0f)]
        public void SlidingToAnEdgeKeepsFullSpeed(float x, float y, float toX, float toY, float pushX, float pushY)
        {
            AssertClose(Push(Slide(new Vector2(x, y), new Vector2(toX, toY))), new Vector2(pushX, pushY));
        }

        [TestCase(0f, 0f)]
        [TestCase(0f, 1080f)]
        public void SlidingIntoACornerKeepsFullSpeed(float x, float y)
        {
            Vector2 push = Push(Slide(new Vector2(500f, 500f), new Vector2(x, y)));
            Assert.That(push.Length(), Is.EqualTo(1f).Within(0.001f));
            Assert.That(push.X, Is.LessThan(-0.6f));
            Assert.That(Math.Abs(push.Y), Is.GreaterThan(0.6f));
        }

        [Test]
        public void SlidingAlongAnEdgeStillPushesTowardIt()
        {
            Vector2 push = Push(Slide(new Vector2(500f, 300f), new Vector2(20f, 300f), new Vector2(20f, 800f)));
            Assert.That(push.Length(), Is.EqualTo(1f).Within(0.001f));
            Assert.That(push.X, Is.LessThan(-0.6f));
            Assert.That(push.Y, Is.GreaterThan(0.3f));
        }

        [TestCase(20f, 600f)]
        [TestCase(600f, 20f)]
        [TestCase(20f, 20f)]
        public void ARestingThumbKeepsItsDirection(float x, float y)
        {
            ThumbStick stick = Slide(new Vector2(500f, 500f), new Vector2(x, y));
            Vector2 before = Push(stick);
            for (int i = 0; i < 600; i++) stick.Drag(new Vector2(x, y), Radius, Screen);
            AssertClose(Push(stick), before);
        }

        [Test]
        public void AwayFromTheEdgesTheBaseStartsUnderTheThumbAndFollowsIt()
        {
            AssertClose(Push(Slide(new Vector2(500f, 500f))), Vector2.Zero);
            ThumbStick stick = Slide(new Vector2(500f, 500f), new Vector2(900f, 500f));
            AssertClose(stick.Knob, new Vector2(900f, 500f));
            AssertClose(stick.Centre, new Vector2(900f - Radius, 500f));
        }
    }
}

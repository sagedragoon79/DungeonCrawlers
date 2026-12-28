using System.Collections.Generic;
using UnityEngine;

namespace DungeonCrawlers.Game
{
    /// <summary>Finds a spot near the party for a pointer that would otherwise sit behind a bar, message or button.</summary>
    public static class PointerPlacement
    {
        private const float NearestToParty = 2f;
        private const float FurthestFromParty = 4.4f;
        private const float DistanceStep = 0.4f;
        private const int DegreesStep = 5;

        /// <summary>How much a pointer rather stays where it is than moves to an equally good spot.</summary>
        private const float Patience = 0.5f;

        /// <summary>A round badge with an arrow beside it.</summary>
        public readonly struct Shape
        {
            public readonly float Radius;
            public readonly float ArrowDistance;
            public readonly float ArrowRadius;

            public Shape(float radius, float arrowDistance, float arrowRadius)
            {
                Radius = radius;
                ArrowDistance = arrowDistance;
                ArrowRadius = arrowRadius;
            }
        }

        /// <summary>All positions are measured from the party.</summary>
        /// <param name="wanted">Where the badge goes if nothing is in the way.</param>
        /// <param name="direction">Where its arrow points, with a length of 1.</param>
        /// <param name="last">Where the badge is now, or null if it was hidden.</param>
        /// <param name="screen">What the camera shows.</param>
        /// <param name="covered">The parts of the screen that other things are drawn over.</param>
        /// <param name="other">Another badge to stay clear of.</param>
        /// <returns>The nearest free spot, or null if there is none.</returns>
        public static Vector2? Find(Vector2 wanted, Vector2 direction, Shape shape, Vector2? last, Rect screen,
            List<Rect> covered, (Vector2 Position, Shape Shape)? other)
        {
            if (IsFree(wanted, direction, shape, screen, covered, other)) return wanted;
            Vector2? best = null;
            float bestCost = float.MaxValue;
            for (int degrees = 0; degrees < 360; degrees += DegreesStep)
            {
                var side = new Vector2(Mathf.Cos(degrees * Mathf.Deg2Rad), Mathf.Sin(degrees * Mathf.Deg2Rad));
                for (float distance = NearestToParty; distance <= FurthestFromParty + 0.01f; distance += DistanceStep)
                {
                    Vector2 spot = side * distance;
                    float cost = (spot - wanted).sqrMagnitude;
                    if (last is Vector2 now) cost += Patience * (spot - now).sqrMagnitude;
                    if (cost >= bestCost || !IsFree(spot, direction, shape, screen, covered, other)) continue;
                    best = spot;
                    bestCost = cost;
                }
            }

            return best;
        }

        /// <summary>The badges themselves, whatever their arrows do.</summary>
        public static bool Overlap(Vector2 spot, Shape shape, (Vector2 Position, Shape Shape) other)
        {
            float apart = shape.Radius + other.Shape.Radius;
            return (spot - other.Position).sqrMagnitude < apart * apart;
        }

        private static bool IsFree(Vector2 spot, Vector2 direction, Shape shape, Rect screen, List<Rect> covered,
            (Vector2 Position, Shape Shape)? other)
        {
            Vector2 arrow = spot + direction * shape.ArrowDistance;
            if (!IsInside(spot, shape.Radius, screen) || !IsInside(arrow, shape.ArrowRadius, screen)) return false;
            if (other is (Vector2 position, Shape otherShape))
            {
                float apart = Mathf.Max(shape.ArrowDistance + shape.ArrowRadius + otherShape.Radius,
                    otherShape.ArrowDistance + otherShape.ArrowRadius + shape.Radius);
                if ((spot - position).sqrMagnitude < apart * apart) return false;
            }

            // By index, because this runs many times each frame and must not create garbage.
            for (int i = 0; i < covered.Count; i++)
                if (Touches(spot, shape.Radius, covered[i]) || Touches(arrow, shape.ArrowRadius, covered[i])) return false;
            return true;
        }

        private static bool IsInside(Vector2 centre, float radius, Rect area) =>
            centre.x - radius >= area.xMin && centre.x + radius <= area.xMax &&
            centre.y - radius >= area.yMin && centre.y + radius <= area.yMax;

        private static bool Touches(Vector2 centre, float radius, Rect area)
        {
            float x = centre.x - Mathf.Clamp(centre.x, area.xMin, area.xMax);
            float y = centre.y - Mathf.Clamp(centre.y, area.yMin, area.yMax);
            return x * x + y * y < radius * radius;
        }
    }
}

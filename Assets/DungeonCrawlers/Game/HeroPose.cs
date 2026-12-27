using System;
using UnityEngine;

namespace DungeonCrawlers.Game
{
    /// <summary>Which of the eight directions a hero looks in, and which step of the walk they are at.</summary>
    public sealed class HeroPose
    {
        private const int Directions = 8;
        private const float DegreesPerDirection = 360f / Directions;

        /// <summary>A hero only turns once they are this far past the halfway line, so they never flicker between two views.</summary>
        private const float TurnMargin = 8f;

        private const float WalkingSpeed = 0.6f;
        private const float StepsPerSecond = 8f;

        /// <summary>How quickly the drawn motion follows the real one, which jitters while heroes jostle for their place.</summary>
        private const float Smoothing = 14f;

        /// <summary>Standing, one foot, standing, the other foot.</summary>
        private static readonly int[] Walk = { 0, 1, 0, 2 };

        private Vector2 _motion;
        private float _walked;

        /// <summary>From 0 to 7: down, down right, right and on around. The sprite sheet uses the same order.</summary>
        public int Direction { get; private set; }

        /// <summary>The last side they faced, for drawings that only have a side view.</summary>
        public bool FacesLeft { get; private set; }

        /// <summary>From 0 to 3.</summary>
        public int Step => (int)_walked % Walk.Length;

        /// <summary>Where the sprite stands in a row of eight directions with three frames each.</summary>
        public int Frame => Direction * 3 + Walk[Step];

        /// <param name="velocity">In units per second.</param>
        /// <param name="target">From a standing hero to the enemy they fight, or zero.</param>
        /// <param name="seconds">Time that passed in the fight. Zero while it is paused.</param>
        public void Update(Vector2 velocity, Vector2 target, float seconds)
        {
            if (seconds <= 0f) return;
            _motion = Vector2.Lerp(_motion, velocity, 1f - Mathf.Exp(-Smoothing * seconds));
            if (_motion.magnitude > WalkingSpeed)
            {
                _walked = (_walked + StepsPerSecond * seconds) % Walk.Length;
                Face(_motion);
                return;
            }

            _walked = 0f;
            if (target != Vector2.zero) Face(target);
        }

        private void Face(Vector2 way)
        {
            if (Mathf.Abs(way.x) > 0.1f) FacesLeft = way.x < 0f;
            // Down is zero, and angles grow counter-clockwise like the order of the sprites.
            float angle = Mathf.Atan2(way.y, way.x) * Mathf.Rad2Deg + 90f;
            if (Mathf.Abs(Mathf.DeltaAngle(angle, Direction * DegreesPerDirection)) < DegreesPerDirection * 0.5f + TurnMargin) return;
            Direction = (Mathf.RoundToInt(angle / DegreesPerDirection) + Directions) % Directions;
        }
    }
}

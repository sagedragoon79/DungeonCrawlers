using System;
using System.Numerics;

namespace DungeonCrawlers.Sim
{
    // Scoot: a short burst of speed for the whole party, to get out of a marked area.
    public sealed partial class CombatSim
    {
        private float _scootRequest;

        /// <summary>Seconds of the burst that are left.</summary>
        public float ScootTime { get; private set; }

        /// <summary>Seconds until the party can scoot again.</summary>
        public float ScootWait { get; private set; }

        /// <summary>How often the party has scooted.</summary>
        public int Scoots { get; private set; }

        public bool ScootReady => ScootWait <= 0f;
        public bool IsScooting => ScootTime > 0f;

        private float ScootSpeed => IsScooting ? Config.ScootSpeed : 1f;

        /// <summary>
        /// Speeds the party up on the next step, if it is ready. A party that stands still has a moment to start
        /// walking, and otherwise loses nothing.
        /// </summary>
        public void RequestScoot()
        {
            if (!IsOver && !IsChoosing && ScootReady) _scootRequest = Config.ScootPatience;
        }

        /// <summary>Call once it is known whether the party walks.</summary>
        /// <param name="move">Where the player steers.</param>
        private void UpdateScoot(Vector2 move)
        {
            ScootTime = MathF.Max(0f, ScootTime - StepSeconds);
            ScootWait = MathF.Max(0f, ScootWait - StepSeconds);
            if (_scootRequest <= 0f) return;
            _scootRequest -= StepSeconds;
            if (!_isWalking) return;
            _scootRequest = 0f;
            ScootTime = Config.ScootSeconds;
            ScootWait = Config.ScootCooldown;
            Scoots++;
            Emit(SimEventType.Scooted, PartyPosition, Vector2.Normalize(move), 1f, 0);
        }
    }
}

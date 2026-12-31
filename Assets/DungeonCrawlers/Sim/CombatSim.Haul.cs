using System;
using System.Numerics;

namespace DungeonCrawlers.Sim
{
    // The more the party carries, the more monsters come for it.
    public sealed partial class CombatSim
    {
        /// <summary>The crowd grows many times in a long run. It is only news the first time, and then every few levels.</summary>
        private const int LevelsPerNews = 3;

        private float _foundWorth;

        /// <summary>
        /// Everything picked up in this run, the sack included, in gold of the first depth. Stays the same at every depth,
        /// where gold counts for more.
        /// </summary>
        public float Haul => (Gold + Sack) / Config.GoldScale + _foundWorth;

        /// <summary>How many times the haul has drawn a bigger crowd. Never goes down, whatever happens to the value of gold.</summary>
        public int HaulLevel { get; private set; }

        /// <summary>The share of enemies that come on top because of the haul.</summary>
        public float Crowd => HaulLevel * Config.CrowdPerHaulLevel;

        private void WeighHaul()
        {
            int level = Math.Min(Config.MaxHaulLevel, (int)((Haul - Config.SmallHaul) / Config.HaulPerLevel));
            if (level <= HaulLevel) return;
            bool isNews = HaulLevel == 0 || level / LevelsPerNews > HaulLevel / LevelsPerNews;
            HaulLevel = level;
            if (isNews) Emit(SimEventType.CrowdGrew, PartyPosition, Vector2.Zero, 0f, level);
        }
    }
}

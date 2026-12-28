using DungeonCrawlers.Sim;
using UnityEngine;

namespace DungeonCrawlers.Game
{
    /// <summary>What the player reads during a boss fight.</summary>
    public static class BossInfo
    {
        /// <summary>For a boss that hardly anything hurts.</summary>
        public static readonly Color Shielded = new Color(0.35f, 0.75f, 0.85f);

        /// <summary>Said once, when the boss starts to use the move that only it has.</summary>
        public static string DescribeChange(Dungeon dungeon)
        {
            switch (dungeon.Kind)
            {
                case DungeonKind.Crypt: return "Bones break through the floor in rings!";
                case DungeonKind.Caverns: return "She lays eggs. Smash them before they hatch!";
                case DungeonKind.Forge: return "Fire runs out in lines. Strike while it cools!";
                case DungeonKind.Marsh: return "She dives into the bog. Keep moving!";
                default: return "Soul lanterns shield him. Break them!";
            }
        }

        /// <summary>Where the face is in the boss's picture: 0 is the bottom, 1 the top.</summary>
        public static float FaceHeight(Dungeon dungeon) => dungeon.Kind == DungeonKind.Caverns ? 0.06f : 1f;

        /// <summary>The boss's name, or what to do about it right now.</summary>
        public static string Title(CombatSim sim)
        {
            Dungeon dungeon = sim.Config.Dungeon;
            if (sim.LanternCount > 0) return $"Break the lanterns! {sim.LanternCount} left";
            switch (sim.BossAction)
            {
                case BossAction.Dazed: return dungeon.Kind == DungeonKind.Forge && sim.BossHasChanged ? "It is worn out. Strike now!" : "Dazed! Strike now!";
                case BossAction.Dive: return $"{dungeon.BossName} hunts below!";
                case BossAction.Surface: return "Get away from there!";
            }

            foreach (Enemy enemy in sim.Enemies)
                if (enemy.Type == EnemyType.Egg) return "Smash the eggs!";
            return dungeon.BossName;
        }
    }
}

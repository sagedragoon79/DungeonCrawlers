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
        public static string DescribeChange(BossType boss)
        {
            switch (boss)
            {
                case BossType.BoneKing: return "Bones break through the floor in rings!";
                case BossType.Broodmother: return "She lays eggs. Smash them before they hatch!";
                case BossType.CinderGolem: return "Fire runs out in lines. Strike while it cools!";
                case BossType.MireQueen: return "She dives into the bog. Keep moving!";
                case BossType.HeadlessRider: return "Three rides in a row, and the ground burns behind!";
                case BossType.NightShrieker: return "Its scream leaves one gap. Stay in it!";
                case BossType.EmberDrake: return "It breathes fire across the hall. Get behind it!";
                case BossType.HungryBloom: return "It draws you in. Run the other way!";
                case BossType.FallenSeraph: return "Light falls on every other square. Step aside!";
                default: return "Soul lanterns shield him. Break them!";
            }
        }

        /// <summary>Where the face is in the boss's picture: 0 is the bottom, 1 the top.</summary>
        public static float FaceHeight(BossType boss) => boss == BossType.Broodmother ? 0.06f : 1f;

        /// <summary>Its strongest attack tires it.</summary>
        private static bool Rests(BossType boss) => boss == BossType.CinderGolem || boss == BossType.EmberDrake || boss == BossType.HeadlessRider;

        /// <summary>The boss's name, or what to do about it right now.</summary>
        public static string Title(CombatSim sim)
        {
            DungeonBoss boss = sim.Config.BossHere;
            if (sim.LanternCount > 0) return $"Break the lanterns! {sim.LanternCount} left";
            switch (sim.BossAction)
            {
                case BossAction.Dazed: return Rests(boss.Type) && sim.BossHasChanged ? "It is worn out. Strike now!" : "Dazed! Strike now!";
                case BossAction.Dive: return $"{boss.Name} hunts below!";
                case BossAction.Surface: return "Get away from there!";
                case BossAction.Shriek: return "Get into the gap!";
                case BossAction.Breathes: return "Get behind it!";
                case BossAction.Gulp: return "Run! It draws you in!";
                case BossAction.Judges: return "Keep to the dark squares!";
            }

            foreach (Enemy enemy in sim.Enemies)
                if (enemy.Type == EnemyType.Egg) return "Smash the eggs!";
            return boss.Name;
        }
    }
}

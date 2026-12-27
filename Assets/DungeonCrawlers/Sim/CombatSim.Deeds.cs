using System;

namespace DungeonCrawlers.Sim
{
    // What the party has done in this run, for the quests. None of it changes the fight.
    public sealed partial class CombatSim
    {
        private readonly int[] _bossesOf = new int[Enum.GetValues(typeof(DungeonKind)).Length];

        public int HeroesFallen { get; private set; }
        public int UndeadSlain { get; private set; }
        public int ChampionsSlain { get; private set; }

        /// <summary>Bosses beaten in Snake, from the moment they arrived until they fell.</summary>
        public int BossesBeatenInSnake { get; private set; }

        /// <summary>The boss of this floor has seen another formation than Snake.</summary>
        public bool LeftSnake { get; private set; }

        /// <summary>How often this dungeon's boss was beaten in this run, on any floor.</summary>
        public int BossesBeatenOf(DungeonKind dungeon) => _bossesOf[(int)dungeon];

        private void Remember(in Enemy dead)
        {
            if (Config.StatsFor(dead.Type).IsUndead) UndeadSlain++;
            if (dead.Trait != ChampionTrait.None) ChampionsSlain++;
            if (dead.Type != EnemyType.Boss) return;
            _bossesOf[(int)Config.Dungeon.Kind]++;
            if (!LeftSnake && Formation == Formation.Snake) BossesBeatenInSnake++;
        }

        private void WatchBossFight()
        {
            if (!_bossArrived) LeftSnake = false;
            else if (!IsEscaping && Formation != Formation.Snake) LeftSnake = true;
        }
    }
}

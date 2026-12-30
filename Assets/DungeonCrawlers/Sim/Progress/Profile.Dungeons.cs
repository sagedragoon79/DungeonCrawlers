using System;
using System.Linq;

namespace DungeonCrawlers.Sim
{
    // Which dungeons are open, and how deep the party may start in each.
    public sealed partial class Profile
    {
        /// <summary>Where the next run goes.</summary>
        public Dungeon ChosenDungeon => Dungeon.All.First(d => d.Kind.ToString() == Data.ChosenDungeon);

        public bool IsOpen(Dungeon dungeon) => OpenIn(dungeon) > 0;

        /// <summary>The deepest depth the party may enter in a dungeon, 0 if it is locked. Nobody has to start over in a new one.</summary>
        public int DeepestIn(Dungeon dungeon) => IsOpen(dungeon) ? Math.Max(OpenIn(dungeon), Data.DeepestDepth - Depths.HeadStart) : 0;

        /// <summary>The next one to open, or null.</summary>
        public Dungeon NextLocked => Dungeon.All.FirstOrDefault(d => !IsOpen(d));

        /// <summary>Beating its boss deep enough opens <see cref="NextLocked"/>.</summary>
        public Dungeon NewestDungeon => Dungeon.All.Last(IsOpen);

        private int OpenIn(Dungeon dungeon) => Data.DungeonDepths[(int)dungeon.Kind];

        public void ChooseDungeon(Dungeon dungeon)
        {
            if (!IsOpen(dungeon)) return;
            // Whoever plays as deep as possible wants the same in the next one.
            bool isAsDeepAsItGoes = Data.ChosenDepth >= DeepestIn(ChosenDungeon);
            Data.ChosenDungeon = dungeon.Kind.ToString();
            Data.ChosenDepth = isAsDeepAsItGoes ? DeepestIn(dungeon) : Math.Min(Data.ChosenDepth, DeepestIn(dungeon));
        }

        public void ChangeDepth(int change) =>
            Data.ChosenDepth = Math.Clamp(Data.ChosenDepth + change, 1, DeepestIn(ChosenDungeon));

        private void OpenDungeons()
        {
            // In old saves the dungeons took turns, one for each depth, so the party has been in as many as it is deep.
            bool isOld = Data.DungeonDepths.Count == 0;
            if (isOld) Data.ChosenDungeon = Dungeon.All[(Data.ChosenDepth - 1) % Dungeon.All.Count].Kind.ToString();
            for (int i = Data.DungeonDepths.Count; i < Dungeon.All.Count; i++) Data.DungeonDepths.Add(isOld && i < Data.DeepestDepth ? Data.DeepestDepth : 0);
            for (int i = 0; i < Data.DungeonDepths.Count; i++)
                Data.DungeonDepths[i] = Math.Clamp(Data.DungeonDepths[i], i == 0 || Depths.OpensNext == 0 ? 1 : 0, Depths.Max);
            Data.DeepestDepth = Math.Max(Data.DeepestDepth, Data.DungeonDepths.Max());
            if (!Dungeon.All.Any(d => d.Kind.ToString() == Data.ChosenDungeon && IsOpen(d))) Data.ChosenDungeon = Dungeon.All[0].Kind.ToString();
            ChangeDepth(0);
        }

        private void KeepDepth(CombatSim run)
        {
            Dungeon dungeon = run.Config.Dungeon;
            int next = Math.Min(run.Config.Depth + 1, Depths.Max);
            if (dungeon == NewestDungeon && run.Config.Depth >= Depths.OpensNext && NextLocked is Dungeon locked)
                Data.DungeonDepths[(int)locked.Kind] = 1;
            Data.DungeonDepths[(int)dungeon.Kind] = Math.Max(OpenIn(dungeon), next);
            Data.DeepestDepth = Math.Max(Data.DeepestDepth, next);
        }
    }
}

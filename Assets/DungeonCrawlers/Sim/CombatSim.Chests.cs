using System;
using System.Numerics;

namespace DungeonCrawlers.Sim
{
    // Chests that are not what they seem: some have a trap, and some have teeth.
    public sealed partial class CombatSim
    {
        /// <summary>Separate, so these do not change the treasure or the map.</summary>
        private readonly SimRandom _secretRandom;

        /// <summary>Also part of <see cref="TrapsDisarmed"/>.</summary>
        public int ChestTrapsDisarmed { get; private set; }

        public int ChestTrapsSprung { get; private set; }
        public int MimicsMet { get; private set; }

        private Chest NewChest(ChestStats stats, Vector2 position)
        {
            // Always two rolls, so changing one chance does not change what the next chest is.
            bool isMimic = _secretRandom.Next() < Config.MimicChance && !stats.IsGolden;
            bool isTrapped = _secretRandom.Next() < Config.ChestTrapChance;
            return new Chest(stats, position, isMimic ? ChestSecret.Mimic : isTrapped ? ChestSecret.Trap : ChestSecret.None);
        }

        /// <summary>Time in sight of the chest counts, so a careful party can wait before it touches the lock.</summary>
        private void LookForTrap(Chest chest)
        {
            if (chest.Secret != ChestSecret.Trap || chest.TrapIsFound || chest.IsOpen) return;
            if (Vector2.Distance(chest.Position, PartyPosition) > Sight || !Sees(PartyPosition, chest.Position)) return;
            chest.SeenFor += StepSeconds;
            if (chest.SeenFor < (Scouting > 0 ? Config.ChestTrapScoutSeconds : Config.ChestTrapSeconds)) return;
            chest.TrapIsFound = true;
            Emit(SimEventType.ChestTrapFound, chest.Position, Vector2.Zero, Config.ChestBlastRadius, _chests.IndexOf(chest));
        }

        private void DisarmChest(Chest chest)
        {
            if (chest.IsOpen || Vector2.Distance(chest.Position, PartyPosition) > Config.ChestRadius) return;
            chest.DisarmProgress += (1f + Config.DisarmPerScouting * Scouting) / Config.ChestDisarmSeconds * StepSeconds;
            if (chest.DisarmProgress < 1f) return;
            chest.DisarmProgress = 1f;
            chest.TrapIsDisarmed = true;
            TrapsDisarmed++;
            ChestTrapsDisarmed++;
            Emit(SimEventType.ChestTrapDisarmed, chest.Position, Vector2.Zero, Config.ChestBlastRadius, _chests.IndexOf(chest));
        }

        private void SpringChest(Chest chest)
        {
            float damage = Config.ChestBlastDamage * (1f + Config.EnemyDamageGrowthPerWave * (Wave - 1));
            AddEruption(chest.Position, Config.ChestBlastRadius, damage, Config.ChestBlastWarning, HurtBy.ChestTrap, DamageKind.Fire);
            ChestTrapsSprung++;
            Emit(SimEventType.ChestTrapSprung, chest.Position, Vector2.Zero, Config.ChestBlastRadius, _chests.IndexOf(chest));
        }

        private void WakeMimic(Chest chest)
        {
            // In a full room it waits for its chance.
            if (chest.IsOpen || EnemyCount == _enemies.Length) return;
            chest.IsOpen = true;
            AddEnemy(EnemyType.Mimic, chest.Position);
            ref Enemy mimic = ref _enemies[EnemyCount - 1];
            chest.MimicId = mimic.Id;
            MimicsMet++;
            // It attacks at once, but like any lunge this one can be dodged.
            mimic.Action = EnemyAction.WindUp;
            mimic.ActionTime = Config.WindUpSeconds;
            mimic.DashDirection = DirectionTo(mimic.Position, Heroes[ChooseTarget(mimic.Position)].Position);
            Emit(SimEventType.MimicWoke, chest.Position, Vector2.Zero, Config.ChestRadius, _chests.IndexOf(chest));
        }

        /// <summary>Everything it has swallowed spills out, which is worth more than an ordinary chest.</summary>
        private void SplitMimic(in Enemy dead)
        {
            int id = dead.Id;
            Chest chest = _chests.Find(c => c.MimicId == id);
            if (chest == null) return;
            ChestsOpened++;
            Emit(SimEventType.ChestOpened, dead.Position, Vector2.Zero, 2f, _chests.IndexOf(chest));
            Scatter(chest.Stats.Coins + Config.MimicCoins, chest.Stats.Boosts, dead.Position);
            DropItem(dead.Position, Rarity.Rare);
        }
    }
}

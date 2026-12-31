using DungeonCrawlers.Sim;
using UnityEngine;

namespace DungeonCrawlers.Game
{
    /// <summary>How the surprises of a run are announced and coloured on screen.</summary>
    public static class SurpriseInfo
    {
        private static readonly Color Goblin = new Color(0.5f, 0.85f, 0.35f);
        private static readonly Color Soul = new Color(0.45f, 0.85f, 1f);
        private static readonly Color Stone = new Color(1f, 0.75f, 0.35f);
        private static readonly Color Torch = new Color(1f, 0.65f, 0.25f);
        private static readonly Color Eye = new Color(1f, 0.4f, 0.35f);

        public static Color ColorOf(SurpriseKind kind)
        {
            switch (kind)
            {
                case SurpriseKind.TreasureGoblin: return Goblin;
                case SurpriseKind.RestlessSouls: return Soul;
                case SurpriseKind.CrackedWall: return Stone;
                case SurpriseKind.LightsOut: return Torch;
                default: return Eye;
            }
        }

        public static Sprite IconOf(SurpriseKind kind, GameArt art)
        {
            switch (kind)
            {
                case SurpriseKind.TreasureGoblin: return art.Enemies[(int)EnemyType.Goblin][0];
                case SurpriseKind.RestlessSouls: return art.Soul;
                case SurpriseKind.CrackedWall: return art.Rubble;
                case SurpriseKind.LightsOut: return art.Torch;
                default: return art.WakingEye;
            }
        }

        // The banner has room for about 46 letters.
        public static string Announce(SurpriseKind kind)
        {
            switch (kind)
            {
                case SurpriseKind.TreasureGoblin: return "A goblin is after your chest!";
                case SurpriseKind.RestlessSouls: return "Restless souls! Reach them before they rise!";
                case SurpriseKind.CrackedWall: return "A cracked wall! Something lies behind it.";
                case SurpriseKind.LightsOut: return "Darkness falls! Braziers feed your torch.";
                default: return "The dungeon stirs. It feels you fighting.";
            }
        }

        /// <summary>What the bar at the top shows while there is no boss. The text is null when there is nothing to show.</summary>
        public static (string Text, float Filled, Color Color) Status(CombatSim sim)
        {
            if (sim.VaultIsFalling && sim.PartyIsInVault)
                return ("The vault is caving in! Get out!", 1f, Eye);
            if (sim.WallIsTooSolid)
                return ("Needs a Dwarf, Paladin, Fighter, Barbarian or bear Druid", 1f, Stone);
            if (sim.GoblinFlees)
                return (sim.Loot != null ? "Catch the goblin with your chest!" : "Catch the goblin!", sim.GoblinTime / sim.Config.GoblinSeconds, Goblin);
            if (sim.IsDark) return ("Your torch", sim.LightRadius / sim.Config.TorchLight, Torch);
            if (sim.SoulTime > 0f || sim.Souls.Count > 0)
                return ("Souls laid to rest", sim.SoulsFreed % sim.Config.SoulsPerBoost / (float)sim.Config.SoulsPerBoost, Soul);
            return sim.IsWaking ? ("The dungeon is waking", sim.Unrest, Eye) : (null, 0f, Eye);
        }
    }
}

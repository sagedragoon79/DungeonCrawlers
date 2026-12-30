using DungeonCrawlers.Sim;
using UnityEngine;

namespace DungeonCrawlers.Game
{
    /// <summary>How doors, keys and traps are announced and coloured on screen.</summary>
    public static class MapInfo
    {
        public static readonly Color Secret = new Color(0.8f, 0.6f, 1f);
        public static readonly Color Armed = new Color(1f, 0.35f, 0.25f);

        public static readonly Color Spring = new Color(0.35f, 0.85f, 1f);

        /// <summary>A trap that now works for the party.</summary>
        public static readonly Color Rebuilt = new Color(0.4f, 1f, 0.5f);

        /// <summary>The same for two gates that belong together.</summary>
        public static Color PortalColor(int index) => PortalColors[index / 2 % PortalColors.Length];

        private static readonly Color[] PortalColors =
        {
            new Color(0.78f, 0.5f, 1f), new Color(1f, 0.8f, 0.3f), new Color(0.45f, 0.95f, 0.5f), new Color(1f, 0.6f, 0.8f)
        };

        public static Color ColorOf(TrapKind kind)
        {
            switch (kind)
            {
                case TrapKind.Webs: return new Color(0.9f, 0.9f, 1f);
                case TrapKind.Flames: return new Color(1f, 0.55f, 0.15f);
                case TrapKind.Spores: return new Color(0.55f, 0.85f, 0.25f);
                case TrapKind.Frost: return new Color(0.55f, 0.85f, 1f);
                default: return new Color(0.8f, 0.82f, 0.88f);
            }
        }

        /// <summary>Where the party has to walk for a lock. Nobody can stand inside a door or a wall, only in front of it.</summary>
        public static System.Numerics.Vector2 InFrontOf(Locked target, CombatSim sim)
        {
            if (target is CrackedWall wall) return wall.Position - new System.Numerics.Vector2(wall.Side * 1.5f, 0f);
            if (!(target is MapDoor door)) return target.Position;
            System.Numerics.Vector2 axis = door.IsSideways ? System.Numerics.Vector2.UnitX : System.Numerics.Vector2.UnitY;
            System.Numerics.Vector2 one = door.Position + axis * 1.5f, other = door.Position - axis * 1.5f;
            return sim.WalkTo(one) <= sim.WalkTo(other) ? one : other;
        }

        /// <summary>The first standing hero who has an eye for traps and hidden doors, or -1.</summary>
        public static int ScoutOf(CombatSim sim)
        {
            for (int i = 0; i < sim.Heroes.Length; i++)
                if (!sim.Heroes[i].IsDown && sim.Heroes[i].Stats.Scouting > 0) return i;
            return -1;
        }
    }
}

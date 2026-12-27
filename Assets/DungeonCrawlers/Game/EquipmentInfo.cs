using System.Collections.Generic;
using System.Linq;
using DungeonCrawlers.Sim;
using UnityEngine;

namespace DungeonCrawlers.Game
{
    /// <summary>How runes and trinkets are coloured and explained on screen.</summary>
    public static class EquipmentInfo
    {
        private static readonly Formation[] Formations = { Formation.Diamond, Formation.Square, Formation.Snake };

        public static Color ColorOf(RuneKind kind)
        {
            switch (kind)
            {
                case RuneKind.Bone: return new Color(0.92f, 0.83f, 0.67f);
                case RuneKind.Webs: return new Color(0.9f, 0.93f, 1f);
                case RuneKind.Embers: return new Color(1f, 0.6f, 0.25f);
                case RuneKind.Leeches: return new Color(1f, 0.45f, 0.5f);
                case RuneKind.Echoes: return new Color(0.35f, 0.85f, 1f);
                default: return new Color(0.5f, 0.9f, 0.45f);
            }
        }

        /// <summary>One line with the rune stones of a run. Empty if there are none.</summary>
        public static string Summary(IReadOnlyList<Rune> stones) => stones.Count == 0 ? ""
            : "Runes: " + string.Join(", ", stones.GroupBy(r => r.Kind).Select(g => g.Count() == 1 ? $"{g.Key}" : $"{g.Key} x{g.Count()}"));

        /// <summary>Tells the player in which formations a trinket works, from the place its hero has in the party.</summary>
        /// <param name="slot">The hero's place in the party, or -1 for someone who stays in town.</param>
        public static string WhereItWorks(Trinket trinket, int slot)
        {
            if (slot < 0) return "This hero is not in the party now.";
            var config = new SimConfig();
            string[] names = Formations.Where(f => trinket.WorksIn(config, f, slot)).Select(f => f.ToString()).ToArray();
            return names.Length == 0 ? $"{trinket.Name}: never works from this hero's place." : $"{trinket.Name}: works in {string.Join(" and ", names)}.";
        }
    }
}

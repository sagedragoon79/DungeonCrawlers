using DungeonCrawlers.Sim;
using UnityEngine;

namespace DungeonCrawlers.Game
{
    // The names of items as the party picks them up.
    public sealed partial class Hud
    {
        /// <summary>How good the item is whose name can still be read.</summary>
        private Rarity _namedItem;
        private float _namedItemAt = float.NegativeInfinity;

        /// <returns>False if the event is about something else.</returns>
        private bool ReadItemEvent(CombatSim sim, in SimEvent simEvent)
        {
            if (simEvent.Type != SimEventType.ItemTaken) return false;
            Item item = sim.FoundItems[simEvent.Subject];
            if (item.ItemSet != null)
            {
                ShowBanner(_kit.Art.Items[item.Base], ItemInfo.ColorOf(item.Quality), $"{item.ItemSet.Class} set: {item.Name}!");
                return true;
            }

            if (item.Quality == Rarity.Legendary)
            {
                ShowBanner(_kit.Art.Items[item.Base], ItemInfo.ColorOf(item.Quality), $"Legendary {item.Kind.Name.ToLowerInvariant()}: {item.Name}!");
                return true;
            }

            // A chest and a champion may drop theirs together. The better one stays readable.
            if (Time.time - _namedItemAt < CalloutSeconds && Time.time >= _namedItemAt && item.Quality < _namedItem) return true;
            _namedItem = item.Quality;
            _namedItemAt = Time.time;
            _pickupCallout.Label.color = ItemInfo.ColorOf(item.Quality);
            Show(_pickupCallout, item.Name, simEvent.Position.ToUnity() + Vector2.up);
            return true;
        }
    }
}

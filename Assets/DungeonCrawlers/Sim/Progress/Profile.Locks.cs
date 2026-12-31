namespace DungeonCrawlers.Sim
{
    // Locked places on a hero. Nothing gets in there on its own, except a stronger copy of what is worn.
    public sealed partial class Profile
    {
        public static bool IsSlotLocked(HeroProgress hero, ItemSlot place) => hero.LockedSlots.Contains(place.ToString());

        /// <summary>Locks a place or unlocks it, whatever is worn there. The player can still change it by hand.</summary>
        public static void SwitchSlotLock(HeroProgress hero, ItemSlot place)
        {
            if (!hero.LockedSlots.Remove(place.ToString())) hero.LockedSlots.Add(place.ToString());
        }

        /// <summary>Whether there can be a stronger copy of an item: only set pieces and legendary items are ever found twice.</summary>
        public static bool HasCopies(Item item) => item.ItemSet != null || item.LegendaryPower != null;

        private static bool IsCopy(Item item, Item of) =>
            HasCopies(of) && item.Base == of.Base && item.ItemSet == of.ItemSet && item.LegendaryPower == of.LegendaryPower;

        /// <summary>Whether a lock lets an item into a place by itself.</summary>
        /// <param name="now">What is worn there, or null.</param>
        /// <param name="item">Null to leave the place empty.</param>
        private static bool LetsIn(HeroProgress hero, ItemSlot place, Item now, Item item) =>
            !IsSlotLocked(hero, place) || item == now || item != null && now != null && IsCopy(item, now);
    }
}

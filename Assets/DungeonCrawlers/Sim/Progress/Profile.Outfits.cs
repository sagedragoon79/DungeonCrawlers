using System;
using System.Collections.Generic;
using System.Linq;

namespace DungeonCrawlers.Sim
{
    /// <summary>What a hero wears for one kind of run.</summary>
    [Serializable]
    public sealed class Outfit
    {
        /// <summary>Whether the hero has ever switched away from it. Until then it is a copy of the one before.</summary>
        public bool IsSaved;

        /// <summary>For each <see cref="ItemSlot"/>, the <see cref="Item.Serial"/> of what is worn there, or 0.</summary>
        public List<int> Items = new List<int>();
        public string Trinket = "";
        public string SecondTrinket = "";
        public List<string> Runes = new List<string>();
    }

    // Outfits: every hero has three, and changes between them with one press.
    public sealed partial class Profile
    {
        public const int OutfitCount = 3;

        /// <summary>Which outfit the hero wears, from 0.</summary>
        public static int OutfitNumber(HeroProgress hero) => Math.Clamp(hero.Outfit, 0, OutfitCount - 1);

        /// <summary>Puts an outfit on. The one that comes off stays as it is now. A new one starts as a copy of it.</summary>
        public bool ChangeOutfit(HeroProgress hero, int number)
        {
            if (number < 0 || number >= OutfitCount || number == OutfitNumber(hero)) return false;
            while (hero.Outfits.Count < OutfitCount) hero.Outfits.Add(new Outfit());
            SaveOutfit(hero, hero.Outfits[OutfitNumber(hero)]);
            hero.Outfit = number;
            Outfit wanted = hero.Outfits[number];
            if (!wanted.IsSaved) return true;

            var items = new Item[AllSlots.Length];
            int SerialIn(ItemSlot place) => (int)place < wanted.Items.Count ? wanted.Items[(int)place] : 0;
            foreach (ItemSlot place in AllSlots)
                if (SerialIn(place) != 0) items[(int)place] = hero.Items.Concat(Data.Bag).FirstOrDefault(i => i.Serial == SerialIn(place) && i.Kind != null);
            // Where something has been sold since, the hero keeps what they wear.
            foreach (ItemSlot place in AllSlots)
            {
                if (SerialIn(place) == 0 || items[(int)place] != null) continue;
                Item now = WornBy(hero, place);
                if (!items.Contains(now)) items[(int)place] = now;
            }

            Item weapon = items[(int)ItemSlot.Weapon], other = items[(int)ItemSlot.Offhand];
            if (other != null && (weapon == null || weapon.Kind.IsTwoHanded || !GoTogether(weapon, other))) items[(int)ItemSlot.Offhand] = null;
            foreach (ItemSlot place in AllSlots) TakeOff(hero, place);
            foreach (ItemSlot place in AllSlots)
                if (items[(int)place] != null) PutOn(hero, items[(int)place], place);
            hero.Trinket = wanted.Trinket;
            hero.SecondTrinket = wanted.SecondTrinket;
            hero.SetRunes = wanted.Runes.ToList();
            return true;
        }

        private void SaveOutfit(HeroProgress hero, Outfit outfit)
        {
            Item[] worn = OutfitOf(hero);
            foreach (Item item in worn)
                if (item != null && item.Serial == 0) item.Serial = ++Data.LastSerial;
            outfit.IsSaved = true;
            outfit.Items = worn.Select(i => i?.Serial ?? 0).ToList();
            outfit.Trinket = hero.Trinket;
            outfit.SecondTrinket = hero.SecondTrinket;
            outfit.Runes = hero.SetRunes.ToList();
        }

        /// <summary>The outfits an item is part of, from 1, apart from the one the hero wears now.</summary>
        public static IEnumerable<int> OutfitsWith(HeroProgress hero, Item item)
        {
            for (int i = 0; i < hero.Outfits.Count; i++)
                if (item.Serial != 0 && i != OutfitNumber(hero) && hero.Outfits[i].Items.Contains(item.Serial)) yield return i + 1;
        }

        private HashSet<int> InOutfits
        {
            get
            {
                var kept = new HashSet<int>(Known.SelectMany(h => h.Outfits).SelectMany(o => o.Items));
                kept.Remove(0);
                return kept;
            }
        }

        private void PutOn(HeroProgress hero, Item item, ItemSlot place)
        {
            Data.Bag.Remove(item);
            if (!hero.Items.Contains(item)) hero.Items.Add(item);
            item.Place = place == item.Slot ? "" : place.ToString();
            item.BoundTo = KeyOf(hero);
            item.IsNew = false;
        }
    }
}

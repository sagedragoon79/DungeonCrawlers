using System;
using System.Collections.Generic;
using System.Linq;

namespace DungeonCrawlers.Sim
{
    /// <summary>Makes random items.</summary>
    public static class ItemRoller
    {
        /// <summary>How often each rarity comes up without any luck, out of 1. The rest is common.</summary>
        private const float LegendaryChance = 0.015f;
        private const float RareChance = 0.22f;
        private const float MagicChance = 0.5f;

        /// <summary>Most items suit someone in the party.</summary>
        private const float PartyShare = 0.85f;

        private static readonly HeroClass[] AllClasses = (HeroClass[])Enum.GetValues(typeof(HeroClass));

        private static readonly string[] FirstWords =
        {
            "Doom", "Grim", "Raven", "Storm", "Blood", "Ghoul", "Dread", "Ember", "Bone", "Wyrm", "Shadow", "Dusk", "Skull", "Viper", "Iron", "Rune"
        };

        private static readonly string[][] LastWords =
        {
            new[] { "Bite", "Song", "Scar", "Reach", "Wrath", "Call", "Bane", "Fury", "Sting", "Verdict" },
            new[] { "Shell", "Guard", "Hide", "Mantle", "Ward", "Shroud", "Keep", "Carapace" },
            new[] { "Eye", "Knot", "Heart", "Whisper", "Loop", "Star", "Tear", "Spark" }
        };

        /// <param name="atLeast">The lowest rarity it can have.</param>
        /// <param name="luck">1 is normal. At 2, rare and legendary items come up twice as often.</param>
        public static Item Drop(SimRandom random, int level, IReadOnlyList<HeroClass> party, Rarity atLeast, float luck)
        {
            IReadOnlyList<HeroClass> wearers = random.Next() < PartyShare ? party : AllClasses;
            HeroClass wearer = Pick(random, wearers);
            return Make(random, level, wearer, (ItemSlot)(int)(random.Next() * 3f), RollRarity(random, atLeast, luck));
        }

        /// <summary>A better rarity also replaces what would have been a worse one, so a sure rare still can be legendary.</summary>
        public static Rarity RollRarity(SimRandom random, Rarity atLeast, float luck)
        {
            float roll = random.Next(), legendary = LegendaryChance * luck, rare = RareChance * luck;
            // Where nothing plain can come up, legendary items do so more often.
            if (atLeast == Rarity.Rare) legendary *= 3f;
            Rarity rarity = roll < legendary ? Rarity.Legendary
                : roll < legendary + rare ? Rarity.Rare
                : roll < legendary + rare + MagicChance ? Rarity.Magic : Rarity.Common;
            return rarity > atLeast ? rarity : atLeast;
        }

        /// <summary>A piece of the set of someone in the party.</summary>
        public static Item DropSetPiece(SimRandom random, int level, IReadOnlyList<HeroClass> party) =>
            Make(random, level, Pick(random, party), (ItemSlot)(int)(random.Next() * 3f), Rarity.Set);

        /// <summary>An item that a hero of this class can wear.</summary>
        public static Item Make(SimRandom random, int level, HeroClass wearer, ItemSlot slot, Rarity rarity)
        {
            ItemSet set = rarity == Rarity.Set ? ItemSet.For(wearer) : null;
            ItemBase kind = set?.PieceKind(slot) ?? Pick(random, ItemBase.For(wearer, slot));
            var item = new Item
            {
                Base = kind.Id, Rarity = rarity.ToString(), Level = level, Main = Item.MainAt(slot, level),
                Implicit = kind.Implicit.Roll(level, 0f), IsNew = true
            };
            int count = rarity == Rarity.Common ? 0 : rarity == Rarity.Magic ? 1 + Chance(random, 0.5f) : 3 + Chance(random, 0.4f);
            for (int i = 0; i < count; i++) item.Affixes.Add(RollAffix(random, item, wearer));
            if (slot == ItemSlot.Weapon)
                item.Sockets = rarity >= Rarity.Legendary ? 3 : rarity == Rarity.Rare ? 2 + Chance(random, 0.3f) : 1 + (rarity == Rarity.Magic ? Chance(random, 0.4f) : 0);
            if (rarity == Rarity.Legendary) item.Power = Pick(random, LegendaryPower.All.Where(p => p.Slot == slot).ToArray()).Id;
            if (set != null) item.Set = set.Id;
            item.Temper();
            item.Name = set?.PieceName(slot) ?? NameFor(random, item);
            return item;
        }

        /// <summary>A bonus the item does not have yet.</summary>
        /// <param name="wearer">Someone who should have a use for it, or null for anyone.</param>
        internal static Rank RollAffix(SimRandom random, Item item, HeroClass? wearer)
        {
            Affix affix = Pick(random, Affix.All.Where(a => a.FitsIn(item.Slot) && (wearer == null || a.IsFor(wearer.Value)) &&
                                                            item.Affixes.All(have => have.Id != a.Id)).ToArray());
            int value = affix.Roll(item.Level, random.Next());
            // A new item gets better numbers all at once, when it is finished.
            return new Rank { Id = affix.Id, Value = item.IsTempered ? item.Strengthen(value) : value };
        }

        private static string NameFor(SimRandom random, Item item)
        {
            string kind = item.Kind.Name;
            Affix[] affixes = item.KnownAffixes.Select(a => a.Affix).ToArray();
            switch (item.Quality)
            {
                case Rarity.Common:
                    return (item.Level < 6 ? "Old " : item.Level < 14 ? "Plain " : item.Level < 22 ? "Fine " : "Superb ") + kind;
                case Rarity.Magic:
                    if (affixes.Length > 1) return $"{affixes[0].Prefix} {kind} of {affixes[1].Suffix}";
                    return random.Next() < 0.5f ? $"{affixes[0].Prefix} {kind}" : $"{kind} of {affixes[0].Suffix}";
                case Rarity.Rare:
                    return $"{Pick(random, FirstWords)} {Pick(random, LastWords[(int)item.Slot])}";
                default:
                    return item.LegendaryPower.Name;
            }
        }

        private static int Chance(SimRandom random, float chance) => random.Next() < chance ? 1 : 0;

        private static T Pick<T>(SimRandom random, IReadOnlyList<T> from) => from[(int)(random.Next() * from.Count)];
    }
}

using System;
using System.Collections.Generic;
using System.Linq;

namespace DungeonCrawlers.Sim
{
    /// <summary>A place where a hero of the party wears nothing yet, or something from much higher up.</summary>
    public readonly struct GearWish
    {
        public readonly HeroClass Class;
        public readonly ItemSlot Place;

        public GearWish(HeroClass heroClass, ItemSlot place)
        {
            Class = heroClass;
            Place = place;
        }
    }

    /// <summary>Makes random items.</summary>
    public static class ItemRoller
    {
        /// <summary>How often each rarity comes up without any luck, out of 1. The rest is common.</summary>
        private const float LegendaryChance = 0.015f;
        private const float RareChance = 0.22f;
        private const float MagicChance = 0.5f;

        /// <summary>Most items suit someone in the party.</summary>
        private const float PartyShare = 0.85f;

        /// <summary>How often a drop is what someone in the party still misses.</summary>
        private const float WishShare = 0.5f;

        /// <summary>How often a weapon has the element of the dungeon it is found in.</summary>
        private const float HomeElementShare = 0.4f;

        /// <summary>Rings are the plain choice, so they are as common as this share of what fits their place.</summary>
        private const float RingShare = 0.45f;

        /// <summary>How many of the set pieces are for a role, and how many of the rest are for a prestige class if there can be any.</summary>
        private const float RoleSetShare = 0.35f;
        private const float PrestigeSetShare = 0.6f;

        /// <summary>Sets for prestige classes do not come up before this item level.</summary>
        public const int PrestigeSetLevel = 14;

        private static readonly HeroRole[] Roles = (HeroRole[])Enum.GetValues(typeof(HeroRole));

        private static readonly HeroClass[] AllClasses = (HeroClass[])Enum.GetValues(typeof(HeroClass));

        private static readonly DamageKind[] Elements = { DamageKind.Fire, DamageKind.Frost, DamageKind.Poison, DamageKind.Shadow, DamageKind.Holy };

        private static readonly string[] FirstWords =
        {
            "Doom", "Grim", "Raven", "Storm", "Blood", "Ghoul", "Dread", "Ember", "Bone", "Wyrm", "Shadow", "Dusk", "Skull", "Viper", "Iron", "Rune"
        };

        /// <summary>In the order of <see cref="ItemSlot"/>.</summary>
        private static readonly string[][] LastWords =
        {
            new[] { "Bite", "Song", "Scar", "Reach", "Wrath", "Call", "Bane", "Fury", "Sting", "Verdict" },
            new[] { "Ward", "Promise", "Answer", "Secret", "Oath", "Refuge" },
            new[] { "Crown", "Brow", "Gaze", "Visor", "Crest", "Halo" },
            new[] { "Shell", "Guard", "Hide", "Mantle", "Ward", "Keep", "Carapace" },
            new[] { "Stride", "March", "Plates", "Stance", "Legs", "Root" },
            new[] { "Grip", "Grasp", "Touch", "Fist", "Claw", "Knuckles" },
            new[] { "Step", "Trail", "Tread", "Dance", "Path", "Spur" },
            new[] { "Buckle", "Cord", "Strap", "Girdle", "Coil" },
            new[] { "Shroud", "Cloak", "Wing", "Veil", "Drape" },
            new[] { "Chain", "Collar", "Choker", "Vow", "Breath" },
            new[] { "Eye", "Knot", "Heart", "Whisper", "Loop", "Star", "Tear", "Spark" }
        };

        /// <summary>What a run drops: where it takes place, for whom, and what they need.</summary>
        public sealed class Source
        {
            public int Level = 1;
            public Dungeon Dungeon = Dungeon.Crypt;
            public IReadOnlyList<HeroClass> Party = AllClasses;

            /// <summary>The prestige classes of each of them, in the same order. Empty when nobody has one.</summary>
            public IReadOnlyList<IReadOnlyList<PrestigeClass>> Prestiges = Array.Empty<IReadOnlyList<PrestigeClass>>();

            /// <summary>1 is normal. At 2, rare and legendary items come up twice as often.</summary>
            public float Luck = 1f;

            /// <summary>Whatever drops for one of these is taken off the list.</summary>
            public List<GearWish> Wishes = new List<GearWish>();
        }

        /// <param name="atLeast">The lowest rarity it can have.</param>
        public static Item Drop(SimRandom random, Source source, Rarity atLeast)
        {
            Rarity rarity = RollRarity(random, atLeast, source.Luck);
            GearWish[] wishes = source.Wishes.Where(w => ItemBase.FirstDepth(w.Place) <= source.Level).ToArray();
            if (wishes.Length > 0 && random.Next() < WishShare)
            {
                GearWish wish = Pick(random, wishes);
                source.Wishes.Remove(wish);
                return Make(random, source.Level, wish.Class, wish.Place, rarity, source.Dungeon);
            }

            HeroClass wearer = Pick(random, random.Next() < PartyShare ? source.Party : AllClasses);
            return Make(random, source.Level, wearer, Pick(random, PlacesAt(source.Level)), rarity, source.Dungeon);
        }

        /// <summary>The places that items of a level can be for. Both places for charms count, because heroes need two.</summary>
        public static IReadOnlyList<ItemSlot> PlacesAt(int level) =>
            ((ItemSlot[])Enum.GetValues(typeof(ItemSlot))).Where(s => ItemBase.FirstDepth(s) <= level).ToArray();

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

        /// <summary>A piece of a set that someone in the party can use.</summary>
        public static Item DropSetPiece(SimRandom random, Source source)
        {
            int index = Math.Min(source.Party.Count - 1, (int)(random.Next() * source.Party.Count));
            HeroClass wearer = source.Party[index];
            IReadOnlyList<PrestigeClass> prestiges = index < source.Prestiges.Count ? source.Prestiges[index] : Array.Empty<PrestigeClass>();
            ItemSet set = random.Next() < RoleSetShare ? ItemSet.For(Pick(random, Roles))
                : source.Level >= PrestigeSetLevel && prestiges.Count > 0 && random.Next() < PrestigeSetShare ? ItemSet.For(Pick(random, prestiges))
                : ItemSet.For(wearer);
            return MakePiece(random, source.Level, wearer, set, Pick(random, set.Places));
        }

        public static Item MakePiece(SimRandom random, int level, HeroClass wearer, ItemSet set, ItemSlot place) =>
            Make(random, level, wearer, place, Rarity.Set, null, set);

        /// <summary>The one ring there is only one of.</summary>
        public static Item MakeUnoLoop(int level) => new Item
        {
            Base = ItemBase.UnoLoop, Name = "Uno Loop", Rarity = nameof(Rarity.Common), Level = level, Own = Affix.AllStats.Id, Implicit = 1, IsNew = true
        };

        /// <summary>An item that a hero of this class can wear in this place.</summary>
        /// <param name="dungeon">Where it is found, or null.</param>
        /// <param name="set">What a set piece belongs to. Left out, it is the set of the class.</param>
        public static Item Make(SimRandom random, int level, HeroClass wearer, ItemSlot place, Rarity rarity, Dungeon dungeon = null, ItemSet set = null)
        {
            if (rarity == Rarity.Set) set ??= ItemSet.For(wearer);
            ItemBase kind = set?.PieceKind(place) ?? PickKind(random, wearer, place, dungeon);
            // Nothing legendary to be had here yet.
            if (rarity == Rarity.Legendary && !LegendaryPower.All.Any(p => p.IsFor(kind))) rarity = Rarity.Rare;
            if (rarity == Rarity.Common && kind.IsWild) rarity = Rarity.Magic;
            var item = new Item { Base = kind.Id, Rarity = rarity.ToString(), Level = level, IsNew = true };
            item.Main = item.Strengthen(Item.MainAt(kind, level));
            if (kind.ArmorShare > 0f) item.Armor = item.Strengthen(Affix.Armor.Roll(level, 0.7f, kind.ArmorShare));
            Affix own = Pick(random, kind.Own);
            item.Own = own.Id;
            // The effect of a charm is all there is to it, so a better one does more.
            item.Implicit = item.Strengthen(own.Roll(level, kind.IsWild ? rarity == Rarity.Magic ? 0f : 0.6f : 0.4f, kind.OwnShare));
            for (int i = 0; i < BonusCount(rarity); i++) item.Affixes.Add(RollAffix(random, item, wearer));
            if (kind.Slot == ItemSlot.Weapon)
            {
                item.Sockets = rarity == Rarity.Legendary ? 3 : (int)rarity;
                if (rarity >= Rarity.Rare)
                {
                    item.Element = (dungeon != null && random.Next() < HomeElementShare ? dungeon.Element : Pick(random, Elements)).ToString();
                    item.ElementDamage = item.Strengthen((int)MathF.Round(random.Range(12f, 18f) * (rarity == Rarity.Legendary ? 1.35f : 1f)));
                }
            }

            if (rarity == Rarity.Legendary) item.Power = Pick(random, LegendaryPower.All.Where(p => p.IsFor(kind)).ToArray()).Id;
            if (set != null) item.Set = set.Id;
            item.Name = set?.PieceName(place) ?? NameFor(random, item);
            return item;
        }

        /// <summary>How many bonuses items of a rarity have besides those of their kind.</summary>
        public static int BonusCount(Rarity rarity) => rarity switch
        {
            Rarity.Common => 0,
            Rarity.Magic => 1,
            Rarity.Legendary => 3,
            _ => 2
        };

        private static ItemBase PickKind(SimRandom random, HeroClass wearer, ItemSlot place, Dungeon dungeon)
        {
            IReadOnlyList<ItemBase> kinds = ItemBase.For(wearer, place);
            if (kinds.Any(k => k.IsWild) && random.Next() < RingShare) return ItemBase.Find(ItemBase.Ring);
            // The Broodmother's webs are what one learns to walk through down there.
            if (place == ItemSlot.Boots && dungeon?.Kind == DungeonKind.Caverns && random.Next() < HomeElementShare) return ItemBase.Find("cleats");
            return Pick(random, kinds);
        }

        /// <summary>A bonus the item does not have yet. One that can have no other gets a new number for one of its own.</summary>
        /// <param name="wearer">Someone who should have a use for it.</param>
        /// <param name="instead">Index of the bonus that makes room for it, or -1.</param>
        internal static Rank RollAffix(SimRandom random, Item item, HeroClass wearer, int instead = -1)
        {
            ItemBase kind = item.Kind;
            Affix[] free = kind.Bonuses.Where(a => a.IsFor(wearer) && item.Affixes.All(have => have.Id != a.Id)).ToArray();
            Affix affix = free.Length == 0 ? Affix.Find(item.Affixes[instead].Id) : Pick(random, free);
            return new Rank { Id = affix.Id, Value = item.Strengthen(affix.Roll(item.Level, random.Next(), kind.BonusShare)) };
        }

        private static string NameFor(SimRandom random, Item item)
        {
            string kind = item.Kind.Name;
            switch (item.Quality)
            {
                case Rarity.Common:
                    return (item.Level < 6 ? "Old " : item.Level < 14 ? "Plain " : item.Level < 22 ? "Fine " : "Superb ") + kind;
                case Rarity.Magic:
                    Affix affix = item.KnownAffixes.First().Affix;
                    return random.Next() < 0.5f ? $"{affix.Prefix} {kind}" : $"{kind} of {affix.Suffix}";
                case Rarity.Rare:
                    // Nobody could tell from a grim name what a charm does.
                    return $"{Pick(random, FirstWords)} {(item.Kind.IsWild ? kind : Pick(random, LastWords[(int)item.Slot]))}";
                default:
                    return item.Kind.IsWild ? $"{item.LegendaryPower.Name}, a {kind}" : item.LegendaryPower.Name;
            }
        }

        private static T Pick<T>(SimRandom random, IReadOnlyList<T> from) => from[(int)(random.Next() * from.Count)];
    }
}

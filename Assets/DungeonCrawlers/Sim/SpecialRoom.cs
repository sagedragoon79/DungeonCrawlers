using System.Collections.Generic;
using System.Linq;

namespace DungeonCrawlers.Sim
{
    /// <summary>Stands or lies in a cell. Nobody walks there, but everyone sees and shoots across.</summary>
    public enum Furniture : byte
    {
        None,

        /// <summary>The upper half of the piece in the cell below.</summary>
        Upper,
        Shelf,
        Rack,
        Bars,
        Table,
        Barrel,
        Crate,
        Pew,
        Coffin,
        Bones,
        Cocoon,
        Crystal,
        Anvil,
        Coal,
        Mushroom,
        Statue,
        Candle,
        Pit,
        Lava,
        Water,

        /// <summary>Only on maps drawn by hand, where the party can cut it.</summary>
        Web
    }

    /// <summary>What a run puts into a special room before it fills the others.</summary>
    public enum RoomContent
    {
        Nothing,
        Chest,
        Shrine,
        Spring,
        Captive
    }

    /// <summary>A room drawn by hand. A few of them stand between the random rooms of a map.</summary>
    public sealed class SpecialRoom
    {
        /// <summary>The place for what the room holds.</summary>
        private const char Mark = '*';

        private static readonly Dictionary<char, Furniture> Letters = new Dictionary<char, Furniture>
        {
            [':'] = Furniture.Upper, ['S'] = Furniture.Shelf, ['R'] = Furniture.Rack, ['I'] = Furniture.Bars, ['T'] = Furniture.Table,
            ['B'] = Furniture.Barrel, ['X'] = Furniture.Crate, ['P'] = Furniture.Pew, ['C'] = Furniture.Coffin, ['o'] = Furniture.Bones,
            ['W'] = Furniture.Cocoon, ['Y'] = Furniture.Crystal, ['A'] = Furniture.Anvil, ['c'] = Furniture.Coal, ['M'] = Furniture.Mushroom,
            ['G'] = Furniture.Statue, ['i'] = Furniture.Candle, ['v'] = Furniture.Pit, ['l'] = Furniture.Lava, ['w'] = Furniture.Water
        };

        public readonly string Name;
        public readonly RoomContent Holds;

        /// <summary>The only dungeon with this room, or null if it fits everywhere.</summary>
        public readonly DungeonKind? Dungeon;
        private readonly string[] _rows;

        private SpecialRoom(string name, DungeonKind? dungeon, RoomContent holds, params string[] rows)
        {
            Name = name;
            Dungeon = dungeon;
            Holds = holds;
            _rows = rows;
        }

        public int Width => _rows[0].Length;
        public int Height => _rows.Length;

        /// <summary>The number of ways it can stand: as drawn, left and right swapped, and both of them upside down.</summary>
        public int Turns => _rows.Any(r => r.Contains(':')) ? 2 : 4;

        /// <summary>Counted from the lower left corner.</summary>
        private char LetterAt(int x, int y, int turn) => _rows[turn / 2 == 0 ? Height - 1 - y : y][turn % 2 == 0 ? x : Width - 1 - x];
        public bool IsRock(int x, int y, int turn) => LetterAt(x, y, turn) == '#';
        public Furniture At(int x, int y, int turn) => PieceFor(LetterAt(x, y, turn));
        internal static Furniture PieceFor(char letter) => Letters.TryGetValue(letter, out Furniture piece) ? piece : Furniture.None;

        /// <summary>The cell for what the room holds.</summary>
        public (int X, int Y) MarkedCell(int turn)
        {
            for (int y = 0; y < Height; y++)
            for (int x = 0; x < Width; x++)
                if (LetterAt(x, y, turn) == Mark) return (x, y);
            throw new System.InvalidOperationException($"{Name} has no {Mark}.");
        }

        public static SpecialRoom[] For(DungeonKind dungeon) => All.Where(r => r.Dungeon == null || r.Dungeon == dungeon).ToArray();

        // Three free cells between two pieces, or a crowd and a boss could not follow the party. Where a hallway comes
        // in, the pieces in its way are left out.
        public static readonly IReadOnlyList<SpecialRoom> All = new[]
        {
            new SpecialRoom("The Old Armory", null, RoomContent.Chest,
                "RRRRRRRRRRRRRR",
                "R............R",
                "R............R",
                "R............R",
                "R.....*......R",
                "R............R",
                "R............R",
                "R............R",
                "BRRRR....RRRRB"),
            new SpecialRoom("The Forgotten Library", null, RoomContent.Shrine,
                "SSSSS...SSSSSS",
                "..............",
                "..............",
                "..............",
                "SSSS......SSSS",
                "......*.......",
                "..............",
                "..............",
                "SSSSS...SSSSST"),
            new SpecialRoom("The Prison", null, RoomContent.Captive,
                "o...I....I...o",
                "....I....I....",
                "....I....I....",
                "..............",
                "......*.......",
                "..............",
                "..............",
                "....I....I....",
                "....I....I....",
                "...oI....Io..."),
            new SpecialRoom("The Collapsed Floor", null, RoomContent.Chest,
                "................",
                "................",
                "................",
                "...vvv....vvv...",
                "...vvvv...vvv...",
                "...vvvv...vvv...",
                "................",
                ".......*........",
                "................",
                "...vvv...vvvv...",
                "...vvv...vvvv...",
                "................",
                "................",
                "................"),
            new SpecialRoom("The Feast Hall", null, RoomContent.Nothing,
                "B...............B",
                ".................",
                ".................",
                "...TTTT...TTTT...",
                ".................",
                "........*........",
                ".................",
                "...TTTT...TTTT...",
                ".................",
                ".................",
                "X...............B"),
            new SpecialRoom("The Storeroom", null, RoomContent.Chest,
                "XX....BB....XX",
                "X............X",
                "..............",
                "..............",
                "....XB...X....",
                "....X...*.....",
                "..............",
                "..............",
                "B............X",
                "BB...XXB....XX"),
            new SpecialRoom("The Well Room", null, RoomContent.Spring,
                "G...........G",
                ".............",
                ".............",
                ".............",
                "......*......",
                ".............",
                ".............",
                ".............",
                "G...........G"),
            new SpecialRoom("The Chapel", null, RoomContent.Shrine,
                "i.....*......i",
                "..............",
                "..............",
                "..............",
                "PPPP......PPPP",
                "..............",
                "..............",
                "..............",
                "PPPP......PPPP"),

            new SpecialRoom("The Ossuary", DungeonKind.Crypt, RoomContent.Chest,
                "oooo......oooo",
                "o............o",
                "..............",
                "..............",
                "......oo......",
                "......oo......",
                "..............",
                "..............",
                "o......*.....o",
                "ooo........ooo"),
            new SpecialRoom("The Embalmers' Room", DungeonKind.Crypt, RoomContent.Nothing,
                "SSS........SSS",
                "..............",
                "..............",
                "..............",
                "...TT....TT...",
                "..............",
                ".......*......",
                "..............",
                "BB..........iB"),
            new SpecialRoom("The Family Tomb", DungeonKind.Crypt, RoomContent.Chest,
                "i.............i",
                "...............",
                "...............",
                "...:...:...:...",
                "...C...C...C...",
                "...............",
                "...............",
                "...............",
                "i......*......i"),

            new SpecialRoom("The Larder", DungeonKind.Caverns, RoomContent.Captive,
                "WW.........WWW",
                "W............W",
                "..............",
                ".....W........",
                "..............",
                "..............",
                "........W.....",
                "....*.........",
                "W............W",
                "WW..........WW"),
            new SpecialRoom("The Crystal Grotto", DungeonKind.Caverns, RoomContent.Spring,
                "YY........YYYY",
                "Y............Y",
                "..............",
                "....Y.........",
                "..............",
                ".......*......",
                "..............",
                ".........Y....",
                "..............",
                "Y.............",
                "YY..........YY"),
            new SpecialRoom("The Sinkhole", DungeonKind.Caverns, RoomContent.Nothing,
                "................",
                "................",
                "................",
                "......vvvv......",
                ".....vvvvvv.....",
                "....vvvvvvvv....",
                "....vvvvvvvv....",
                ".....vvvvvv.....",
                ".......vvv......",
                ".......*........",
                "................",
                "................"),

            new SpecialRoom("The Smeltery", DungeonKind.Forge, RoomContent.Nothing,
                "...................",
                "...................",
                "...................",
                "...lllll...lllll...",
                "...lllll...lllll...",
                "...................",
                ".........*.........",
                "...................",
                "...lllll...lllll...",
                "...lllll...lllll...",
                "...................",
                "...................",
                "..................."),
            new SpecialRoom("The Foundry", DungeonKind.Forge, RoomContent.Chest,
                "RR............RR",
                "................",
                "................",
                "...A.......A....",
                "................",
                "................",
                ".......*........",
                "................",
                "...A.......A....",
                "................",
                "................",
                "cc............cc"),
            new SpecialRoom("The Coal Cellar", DungeonKind.Forge, RoomContent.Nothing,
                "ccc........cccc",
                "cc...........cc",
                "c..............",
                "...............",
                "......cc.......",
                "......cc.......",
                "...............",
                ".......*.......",
                "cc............c",
                "ccc.........ccc"),

            new SpecialRoom("The Mushroom Ring", DungeonKind.Marsh, RoomContent.Shrine,
                ".................",
                ".................",
                ".................",
                "......M...M......",
                ".................",
                ".................",
                "...M....*....M...",
                ".................",
                ".................",
                "......M...M......",
                ".................",
                ".................",
                "................."),
            new SpecialRoom("The Boathouse", DungeonKind.Marsh, RoomContent.Chest,
                "BB...........XX",
                "...............",
                "...............",
                "...wwwwwww.....",
                "...wwwwwww.....",
                "...wwwwwww..*..",
                "...............",
                "...............",
                "...............",
                "XX..........BBX"),
            new SpecialRoom("The Witch's Garden", DungeonKind.Marsh, RoomContent.Spring,
                "MM.........MMMM",
                "M.............M",
                "...............",
                "...............",
                "...ww.....ww...",
                "...ww.....ww...",
                ".......*.......",
                "...............",
                "...............",
                "M..............",
                "MMM.........MMM"),

            new SpecialRoom("The Frozen Choir", DungeonKind.Sanctum, RoomContent.Shrine,
                "i......*......i",
                "...............",
                "...............",
                "...............",
                "...G...G...G...",
                "...............",
                "...............",
                "...............",
                "...G...G...G...",
                "...............",
                "...............",
                "..............."),
            new SpecialRoom("The Hall of Candles", DungeonKind.Sanctum, RoomContent.Nothing,
                "ii.............ii",
                "i...............i",
                "........*........",
                ".................",
                "....i...i...i....",
                ".................",
                ".................",
                "i...............i",
                "ii.............ii"),
            new SpecialRoom("The Reflecting Pool", DungeonKind.Sanctum, RoomContent.Chest,
                "G............G",
                "..............",
                "..............",
                "....wwwwww....",
                "....wwwwww....",
                "....wwwwww....",
                "..............",
                "......*.......",
                "..............",
                "G............G")
        };
    }
}

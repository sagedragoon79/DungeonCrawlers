using UnityEngine;

namespace DungeonCrawlers.Game
{
    /// <summary>Placeholder pictures for the places in town.</summary>
    public sealed class TownArt
    {
        private const int Size = 16;

        public readonly Sprite Gate = Paint(GateRows);
        public readonly Sprite Blacksmith = Paint(AnvilRows);
        public readonly Sprite TrainingHall = Paint(TargetRows);
        public readonly Sprite GuildHall = Paint(BannerRows);
        public readonly Sprite Tavern = Paint(MugRows);

        private static Sprite Paint(string[] rows)
        {
            var texture = new Texture2D(Size, Size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, name = "Town picture"
            };
            for (int y = 0; y < Size; y++)
            for (int x = 0; x < Size; x++)
                texture.SetPixel(x, y, PaletteColor(rows[Size - 1 - y][x]));
            texture.Apply(false, true);
            return Sprite.Create(texture, new Rect(0f, 0f, Size, Size), new Vector2(0.5f, 0.5f), Size);
        }

        private static Color PaletteColor(char key)
        {
            switch (key)
            {
                case 'k': return new Color(0.09f, 0.08f, 0.12f); // outline
                case 's': return new Color(0.52f, 0.5f, 0.6f); // stone
                case 'd': return new Color(0.36f, 0.34f, 0.44f); // dark stone
                case 'm': return new Color(0.72f, 0.77f, 0.85f); // metal
                case 'n': return new Color(0.5f, 0.33f, 0.2f); // wood
                case 'o': return new Color(1f, 0.55f, 0.2f); // fire
                case 'y': return new Color(1f, 0.82f, 0.3f); // gold
                case 'r': return new Color(0.8f, 0.25f, 0.25f); // red
                case 'w': return new Color(0.97f, 0.95f, 0.9f); // white
                case 'p': return new Color(0.3f, 0.12f, 0.42f); // darkness behind the gate
                default: return Color.clear;
            }
        }

        private static readonly string[] GateRows =
        {
            "................",
            "....kkkkkkkk....",
            "...kssdssdssk...",
            "..ksdkkkkkksdk..",
            ".kssk......kssk.",
            ".ksdkpppppppdsk.",
            "kssskpppppppkssk",
            "ksdkppppppppkdsk",
            "ksskppwppwppkssk",
            "kdskppppppppksdk",
            "ksskppppppppkssk",
            "ksdkppppppppkdsk",
            "ksskppppppppkssk",
            "kdskppppppppksdk",
            "kssksssssssskssk",
            "kkkkkkkkkkkkkkkk"
        };

        private static readonly string[] AnvilRows =
        {
            "..........o.....",
            "......y.....y...",
            "...nn....o......",
            "...nnmm...y.....",
            "....mmmm........",
            ".....mm.nn......",
            ".........nn.....",
            ".kkkkkkkkkkkkk..",
            "kmmmmmmmmmmmmmk.",
            ".kdmmmmmmmmmmk..",
            "..kkkdmmmmkkk...",
            ".....kdmmk......",
            ".....kdmmk......",
            "...kkddmmmkk....",
            "...kdddmmmmk....",
            "...kkkkkkkkk...."
        };

        private static readonly string[] TargetRows =
        {
            "................",
            ".....kkkkkk.....",
            "...kkrrrrrrkk...",
            "..krrwwwwwwrrk..",
            "..krwwrrrrwwrk..",
            ".krwwrwwwwrwwrk.",
            ".krwrwwyywwrwrk.",
            ".krwrwyyyymmmmmm",
            ".krwrwwyywwrwrk.",
            ".krwwrwwwwrwwrk.",
            "..krwwrrrrwwrk..",
            "..krrwwwwwwrrk..",
            "...kkrrrrrrkk...",
            "....nkkkkkkn....",
            "...nn......nn...",
            "...n........n..."
        };

        private static readonly string[] MugRows =
        {
            "................",
            "...kkkk.kkk.....",
            "..kwwwwkwwwk....",
            ".kwwwwwwwwwwk...",
            ".kwwwwwwwwwwkk..",
            ".kkwwkkwwwkkmmk.",
            ".knkkyykkkynkkmk",
            ".knyyynyyyynk.mk",
            ".kmmmmmmmmmmk.mk",
            ".knyyynyyyynk.mk",
            ".knyyynyyyynk.mk",
            ".knyyynyyyynkkmk",
            ".kmmmmmmmmmmkmk.",
            ".knyyynyyyynkk..",
            "..knnnnnnnnk....",
            "...kkkkkkkk....."
        };

        private static readonly string[] BannerRows =
        {
            ".......yy.......",
            ".nnnnnnnnnnnnnn.",
            "..krrrrrrrrrrk..",
            "..krrrrrrrrrrk..",
            "..krrryrryrrrk..",
            "..krryyyyyyrrk..",
            "..krryyyyyyrrk..",
            "..krrryyyyrrrk..",
            "..krrrryyrrrrk..",
            "..krrryyyyrrrk..",
            "..krrrrrrrrrrk..",
            "..krrrrrrrrrrk..",
            "..krrrrkkrrrrk..",
            "..krrkk..kkrrk..",
            "..kkk......kkk..",
            "................"
        };
    }
}

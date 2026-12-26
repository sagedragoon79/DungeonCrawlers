using System;
using System.Collections.Generic;
using System.Linq;
using DungeonCrawlers.Sim;

namespace DungeonCrawlers.Game
{
    /// <summary>
    /// Turns the drawing of a class into one of its races: skin, ears, horns, beards and height. Works on rows of
    /// palette letters, so there is one drawing per class instead of eight.
    /// </summary>
    public static class RaceLook
    {
        private const char Empty = '.';
        private const char Skin = 's';

        /// <summary>The row with the eyes, indexed by <see cref="HeroClass"/>.</summary>
        private static readonly int[] EyeRows = { 3, 4, 6, 5, 5, 5, 5, 3, 5, 6 };

        private static readonly Dictionary<Race, char> SkinColours = new Dictionary<Race, char>
        {
            [Race.Elf] = '1', [Race.Dwarf] = '2', [Race.Halfling] = Skin, [Race.Orc] = '3', [Race.Gnome] = '4',
            [Race.Dragonkin] = '5', [Race.Fiendkin] = '6', [Race.Human] = Skin
        };

        public static string[] Draw(string[] rows, HeroClass heroClass, Race race)
        {
            char skin = SkinColours[race];
            char[][] image = rows.Select(r => r.Replace(Skin, skin).ToCharArray()).ToArray();
            int eyes = EyeRows[(int)heroClass];
            // The head is narrower than some hats and hoods, so its sides are found in the row itself.
            int left = Array.FindIndex(image[eyes], 2, c => c != Empty), right = Array.FindLastIndex(image[eyes], 9, c => c != Empty);

            void Dot(int row, int fromSide, char colour, bool overDrawing = false)
            {
                Set(row, left + fromSide);
                Set(row, right - fromSide);

                void Set(int y, int x)
                {
                    if (y < 0 || x < 0 || x >= image[y].Length || (!overDrawing && image[y][x] != Empty)) return;
                    image[y][x] = colour;
                }
            }

            if (race == Race.Elf)
            {
                Dot(eyes, -1, skin);
                Dot(eyes - 1, -1, skin);
                Dot(eyes - 1, -2, skin);
            }
            else if (race == Race.Orc)
            {
                Dot(eyes, -1, skin);
                Dot(eyes + 1, 2, 'w', true);
            }
            else if (race == Race.Fiendkin)
            {
                Dot(eyes - 1, -1, '8');
                Dot(eyes - 2, -1, '8');
                Dot(eyes - 3, -1, '8');
                Dot(eyes - 3, 0, '8');
            }
            else if (race == Race.Dragonkin)
            {
                Dot(eyes - 1, -1, skin);
                Dot(eyes, -1, '9');
                Dot(eyes + 1, 3, '9', true);
                Dot(eyes - 3, -1, '9');
            }
            else if (race == Race.Dwarf)
            {
                for (int side = 1; side <= 3; side++) Dot(eyes + 1, side, '7', true);
                Dot(eyes + 2, 2, '7', true);
                Dot(eyes + 2, 3, '7', true);
                Dot(eyes + 3, 3, '7', true);
            }
            else if (race == Race.Gnome)
            {
                Dot(eyes, -1, skin);
                Dot(eyes, -2, skin);
                for (int side = 2; side <= 3; side++) Dot(eyes + 1, side, 'w', true);
            }
            else if (race == Race.Halfling)
            {
                Dot(eyes, -1, '7');
                Dot(eyes - 1, -1, '7');
                Dot(eyes + 1, 0, '7', true);
            }

            var drawn = image.Select(r => new string(r)).ToList();
            if (race == Race.Dwarf || race == Race.Gnome || race == Race.Halfling)
            {
                // Shorter by one row of the body, with the feet still on the ground.
                drawn.RemoveAt(9);
                drawn.Insert(0, new string(Empty, rows[0].Length));
            }

            return drawn.ToArray();
        }
    }
}

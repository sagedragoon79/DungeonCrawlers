using System;
using System.Collections.Generic;
using DungeonCrawlers.Sim;
using UnityEngine;

namespace DungeonCrawlers.Game
{
    /// <summary>
    /// Every sprite the prototype needs, painted in code into one texture so the whole room draws in
    /// few batches. Real art replaces this in milestone 3.
    /// </summary>
    public sealed class PlaceholderArt
    {
        private const int AtlasSize = 512;
        private const int CharacterSize = 12;
        private const int ShapeSize = 64;

        private readonly Dictionary<(HeroClass, Race), Sprite> _heroes = new Dictionary<(HeroClass, Race), Sprite>();

        /// <summary>Indexed by <see cref="Sim.EnemyType"/>.</summary>
        public readonly Sprite[] Enemies;

        /// <summary>Indexed by <see cref="Sim.DungeonKind"/>.</summary>
        public readonly Sprite[] Bosses;

        /// <summary>Indexed by <see cref="Sim.DungeonKind"/>.</summary>
        public readonly Sprite[] Floors;

        /// <summary>Indexed by <see cref="Sim.CompanionType"/>.</summary>
        public readonly Sprite[] Companions;

        /// <summary>What a Druid looks like as a Shapeshifter.</summary>
        public readonly Sprite Bear;

        /// <summary>Indexed by <see cref="Sim.PickupType"/>.</summary>
        public readonly Sprite[] Pickups;

        public readonly Sprite Chest;
        public readonly Sprite GoldenChest;
        public readonly Sprite OpenChest;

        /// <summary>Drawn over the captive, who shows between the bars.</summary>
        public readonly Sprite Cage;
        public readonly Sprite OpenCage;
        public readonly Sprite Square;
        public readonly Sprite Circle;
        public readonly Sprite Ring;
        public readonly Sprite Sweep;

        /// <summary>A cone one unit long, as wide as the fan of shots it warns about.</summary>
        public readonly Sprite Cone;
        public readonly Sprite Arrow;
        public readonly Sprite Note;

        private readonly Texture2D _atlas;
        private int _x;
        private int _y;
        private int _rowHeight;

        public PlaceholderArt(float sweepDegrees, float coneDegrees)
        {
            _atlas = new Texture2D(AtlasSize, AtlasSize, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
                name = "Placeholder atlas"
            };
            _atlas.SetPixels32(new Color32[AtlasSize * AtlasSize]);

            // Shapes come first because they are tallest, which wastes the least space.
            Circle = Shape((x, y) => x * x + y * y <= 1f);
            Ring = Shape((x, y) => x * x + y * y <= 1f && x * x + y * y >= 0.8f);
            float halfSweep = sweepDegrees * 0.5f * Mathf.Deg2Rad;
            Sweep = Shape((x, y) =>
            {
                float distance = x * x + y * y;
                return distance <= 1f && distance >= 0.3f && Mathf.Abs(Mathf.Atan2(y, x)) <= halfSweep;
            });
            float halfCone = coneDegrees * 0.5f * Mathf.Deg2Rad;
            Cone = Shape((x, y) => x * x + y * y <= 1f && Mathf.Abs(Mathf.Atan2(y, x)) <= halfCone);
            // In the order of HeroClass.
            string[][] heroes = { Paladin, Ranger, Wizard, Cleric, Rogue, Druid, Warlock, Barbarian, Fighter, Bard };
            foreach (Race race in Race.All)
                for (int i = 0; i < heroes.Length; i++)
                    _heroes[((HeroClass)i, race)] = Character(RaceLook.Draw(heroes[i], (HeroClass)i, race));
            Sprite slime = Character(Slime);
            Enemies = new[]
            {
                Character(Bones), Character(Bat), Character(Archer), slime, slime, Character(Brute),
                Character(Spiderling), Character(Webspinner), Character(Imp), Character(Ember), Character(Boar),
                Character(Sporecap), Character(Shaman), Character(Shieldbearer), Character(Wraith), Character(Necromancer)
            };
            Bosses = new[]
            {
                Character(BoneKing), Character(Broodmother), Character(CinderGolem), Character(MireQueen), Character(PaleLich)
            };
            Companions = new[] { Character(Wolf), Character(Servant) };
            Bear = Character(BearShape);
            Pickups = new[]
            {
                Character(CoinsShape), Character(PotionShape), Character(MightShape), Character(HasteShape),
                Character(ShieldShape), Character(MagnetShape), Character(HourglassShape)
            };
            Chest = Character(ChestShape);
            GoldenChest = Character(GoldenChestShape);
            OpenChest = Character(OpenChestShape);
            Cage = Character(CageShape);
            OpenCage = Character(OpenCageShape);
            Square = Paint(4, 4, 4f, (x, y) => Color.white);
            Arrow = Paint(8, 2, 14f, (x, y) => x >= 6 ? Color.white : new Color(0.75f, 0.6f, 0.4f));
            Note = Paint(5, 7, 14f, (x, y) =>
                (x == 2 && y >= 1) || (y <= 1 && x <= 2) || (y >= 5 && x >= 2) ? Color.white : Color.clear);
            Floors = new[]
            {
                // Bricks, rough rock, metal plates, puddles and a chessboard.
                Tile(new Color(0.17f, 0.16f, 0.21f), new Color(0.13f, 0.12f, 0.17f),
                    (x, y) => x == 0 || y == 0 || (y < 8 ? x == 8 : x == 4) || y == 8),
                Tile(new Color(0.16f, 0.17f, 0.16f), new Color(0.12f, 0.13f, 0.13f), (x, y) => (x * 7 + y * 11 + x * y) % 13 < 3),
                Tile(new Color(0.2f, 0.15f, 0.14f), new Color(0.14f, 0.1f, 0.1f),
                    (x, y) => x == 0 || y == 0 || ((x == 2 || x == 14) && (y == 2 || y == 14))),
                Tile(new Color(0.14f, 0.18f, 0.13f), new Color(0.1f, 0.14f, 0.13f),
                    (x, y) => (x - 5) * (x - 5) + (y - 6) * (y - 6) * 3 < 16 || (x - 12) * (x - 12) + (y - 12) * (y - 12) * 2 < 6),
                Tile(new Color(0.2f, 0.2f, 0.26f), new Color(0.15f, 0.15f, 0.21f), (x, y) => x < 8 == y < 8)
            };

            _atlas.Apply(false, true);
        }

        /// <param name="race">Null for a hero without one, who looks human.</param>
        public Sprite Hero(HeroClass heroClass, Race race) => _heroes[(heroClass, race ?? Race.Human)];

        /// <summary>A shape one unit in radius, tested on coordinates from -1 to 1.</summary>
        private Sprite Shape(Func<float, float, bool> inside) =>
            Paint(ShapeSize, ShapeSize, ShapeSize * 0.5f, (x, y) =>
            {
                float half = ShapeSize * 0.5f;
                return inside((x + 0.5f - half) / half, (y + 0.5f - half) / half) ? Color.white : Color.clear;
            });

        /// <summary>A piece of floor two units wide that repeats.</summary>
        private Sprite Tile(Color main, Color mark, Func<int, int, bool> isMarked) =>
            Paint(16, 16, 8f, (x, y) => isMarked(x, y) ? mark : main);

        private Sprite Character(string[] rows) =>
            Paint(CharacterSize, CharacterSize, 12f, (x, y) => PaletteColor(rows[CharacterSize - 1 - y][x]));

        private Sprite Paint(int width, int height, float pixelsPerUnit, Func<int, int, Color> pixel)
        {
            if (_x + width + 2 > AtlasSize)
            {
                _x = 0;
                _y += _rowHeight;
                _rowHeight = 0;
            }

            if (_y + height + 2 > AtlasSize) throw new InvalidOperationException("The placeholder atlas is full.");
            _rowHeight = Mathf.Max(_rowHeight, height + 2);

            // A border of repeated edge pixels stops thin gaps showing where floor tiles meet.
            for (int y = -1; y <= height; y++)
            for (int x = -1; x <= width; x++)
                _atlas.SetPixel(_x + 1 + x, _y + 1 + y, pixel(Mathf.Clamp(x, 0, width - 1), Mathf.Clamp(y, 0, height - 1)));

            var rect = new Rect(_x + 1, _y + 1, width, height);
            _x += width + 2;
            return Sprite.Create(_atlas, rect, new Vector2(0.5f, 0.5f), pixelsPerUnit, 0, SpriteMeshType.FullRect);
        }

        private static Color PaletteColor(char key)
        {
            switch (key)
            {
                case 'k': return new Color(0.09f, 0.08f, 0.12f); // outline
                case 's': return new Color(0.96f, 0.78f, 0.62f); // skin
                case 'm': return new Color(0.72f, 0.77f, 0.85f); // metal
                case 'd': return new Color(0.45f, 0.5f, 0.6f); // dark metal
                case 'b': return new Color(0.25f, 0.5f, 0.95f); // paladin blue
                case 'g': return new Color(0.3f, 0.75f, 0.35f); // ranger green
                case 'n': return new Color(0.5f, 0.33f, 0.2f); // leather
                case 'p': return new Color(0.65f, 0.35f, 0.9f); // wizard purple
                case 'y': return new Color(1f, 0.82f, 0.3f); // gold
                case 'w': return new Color(0.97f, 0.95f, 0.9f); // cleric white
                case 'o': return new Color(0.72f, 0.69f, 0.62f); // bone
                case 'r': return new Color(0.75f, 0.2f, 0.2f); // glowing eyes
                case 'v': return new Color(0.45f, 0.3f, 0.55f); // bat wing
                case 'l': return new Color(0.45f, 0.85f, 0.4f); // slime
                case 'h': return new Color(0.75f, 1f, 0.65f); // slime shine
                case 't': return new Color(0.5f, 0.6f, 0.35f); // brute hide
                case 'a': return new Color(0.3f, 0.3f, 0.4f); // rogue cloak
                case 'e': return new Color(0.6f, 0.68f, 0.25f); // druid moss
                case 'c': return new Color(0.5f, 0.12f, 0.35f); // warlock robe
                case 'f': return new Color(1f, 0.35f, 0.8f); // fel glow
                case 'i': return new Color(0.85f, 0.4f, 0.15f); // red hair
                case 'j': return new Color(0.9f, 0.55f, 0.2f); // fighter orange
                case 'q': return new Color(0.55f, 0.57f, 0.62f); // wolf fur
                case 'z': return new Color(0.2f, 0.65f, 0.65f); // bard teal
                case '1': return new Color(1f, 0.88f, 0.78f); // elf skin
                case '2': return new Color(0.9f, 0.62f, 0.48f); // dwarf skin
                case '3': return new Color(0.45f, 0.68f, 0.35f); // orc skin
                case '4': return new Color(0.85f, 0.65f, 0.45f); // gnome skin
                case '5': return new Color(0.25f, 0.7f, 0.75f); // dragonkin scales
                case '6': return new Color(0.85f, 0.3f, 0.32f); // fiendkin skin
                case '7': return new Color(0.62f, 0.32f, 0.14f); // beard and curls
                case '8': return new Color(0.9f, 0.85f, 0.72f); // horn
                case '9': return new Color(1f, 0.75f, 0.35f); // dragonkin crest
                default: return Color.clear;
            }
        }

        private static readonly string[] Paladin =
        {
            "....kyyk....",
            "...kmmmmk...",
            "..kmmmmmmk..",
            "..kykkkkyk..",
            "..kmmmmmmk..",
            "...kmmmmk...",
            ".kkkbyybkkk.",
            "kmmkyyyykmmk",
            "kyykbyybkddk",
            ".kkkbyybkkk.",
            "...kddkddk..",
            "...kkkkkkk.."
        };

        private static readonly string[] Ranger =
        {
            "....kkkk....",
            "...kggggk...",
            "..kggggggk..",
            "..kgssssgk..",
            "..kgksskgk..",
            "...kssssk...",
            "..kkggggkkn.",
            ".kgkggggksn.",
            ".kskgnngk.n.",
            "..kkggggk.n.",
            "...knkknk...",
            "...kkkkkk..."
        };

        private static readonly string[] Wizard =
        {
            ".....kk.....",
            "....kppk....",
            "...kppppk...",
            "..kpyppypk..",
            ".kkkkkkkkkk.",
            "...kssssk...",
            "...kksskkyk.",
            "..kppppppnk.",
            ".kspppppksk.",
            "..kpyyppknk.",
            "..kppppppnk.",
            "..kkkkkkkkk."
        };

        private static readonly string[] Cleric =
        {
            "....yyyy....",
            "............",
            "....kkkk....",
            "...kwwwwk...",
            "..kwsssswk..",
            "..kwksskwk..",
            "...kssssk...",
            "..kwwyywwk..",
            ".kswyyyywsk.",
            "..kwwyywwk..",
            "..kwwwwwwk..",
            "..kkkkkkkk.."
        };

        private static readonly string[] Rogue =
        {
            "............",
            "....kkkk....",
            "...kaaaak...",
            "..kaaaaaak..",
            "..kakkkkak..",
            "..kaskksak..",
            "...kaaaak...",
            ".kkkaaaakkk.",
            "mksaannaaskm",
            "mkkkaaaakkkm",
            "...kaakak...",
            "...kkkkkk..."
        };

        private static readonly string[] Druid =
        {
            ".n.kkkkkk.n.",
            ".nnkeeeeknn.",
            "..keeeeeek..",
            "..kessssek..",
            "..keksskek..",
            "...kssssk...",
            "..kknnnnkkn.",
            ".kekeeeekln.",
            ".kskennek.n.",
            "..kkeeeek.n.",
            "...keeeek...",
            "...kkkkkk..."
        };

        private static readonly string[] Warlock =
        {
            "..k......k..",
            "..kkkkkkkk..",
            "...kcccck...",
            "..kcccccck..",
            "..kckkkkck..",
            "..kcfkkfck..",
            "...kcccck.f.",
            "..kccffcckkf",
            ".kskccccksk.",
            "..kccffcck..",
            "..kcccccck..",
            "..kkkkkkkk.."
        };

        private static readonly string[] Barbarian =
        {
            "...kkkkkk...",
            "..kiiiiiik..",
            "..kissssik.m",
            "..kskssksk.m",
            "..kiiiiiikmm",
            "...kiiiik.nm",
            ".kkkssssk.n.",
            "kssksnnskkn.",
            "ksskssssksn.",
            ".kkknnnnk.n.",
            "...kskksk...",
            "...kkkkkk..."
        };

        private static readonly string[] Fighter =
        {
            "....kjjk....",
            "...kddddk...",
            "..kddddddk..",
            "..kdsssdk...",
            "..kdsksdk..m",
            "...kssssk..m",
            "..kkjjjjkk.m",
            ".kdkjddjkdkn",
            ".kdkjjjjksn.",
            "..kkjddjk...",
            "...kddkdk...",
            "...kkkkkk..."
        };

        private static readonly string[] Bard =
        {
            "..r.........",
            ".rrkkkkkkk..",
            "..kzzzzzzzk.",
            ".kkkkkkkkk..",
            "..knsssnk...",
            "..kksksks...",
            "...kssssk...",
            "..kkzyyzkk..",
            ".kzkzzzknnk.",
            ".kskmmmnynk.",
            "..kkzzkknnk.",
            "...kkkkkk..."
        };

        private static readonly string[] CageShape =
        {
            ".....kk.....",
            "....kddk....",
            ".kkkkkkkkkk.",
            "kmddddddddmk",
            "kmk.k..k.kmk",
            "kmk.d..d.kmk",
            "kmk.d..d.kmk",
            "kmk.d..d.kmk",
            "kmk.d..d.kyk",
            "kmk.d..d.kmk",
            "kmddddddddmk",
            "kkkkkkkkkkkk"
        };

        private static readonly string[] OpenCageShape =
        {
            ".....kk.....",
            "....kddk....",
            ".kkkkkkkkkk.",
            "kmddddddddmk",
            "kmk......kmk",
            "kmk......kdd",
            "kmk......kdd",
            "kmk......kdy",
            "kmk......kdd",
            "kmk......kdd",
            "kmddddddddmk",
            "kkkkkkkkkkkk"
        };

        private static readonly string[] Wolf =
        {
            "............",
            "............",
            "........k.k.",
            ".......kqkqk",
            "k......kqqqk",
            "qk.kkkkqqkqk",
            "kqkqqqqqqqqq",
            ".kqqqqqqqwwk",
            "..kqqqqqqkk.",
            "..kqkqkqkqk.",
            "..kqkqkqkqk.",
            "..kk.kk.kk.."
        };

        private static readonly string[] Servant =
        {
            "............",
            "...kkkkk....",
            "..kooooook..",
            "..kfkookfk..",
            "..kooooook..",
            "...kokokk.m.",
            "..kkooookkm.",
            ".kokkookkom.",
            ".kk.kook.nn.",
            "...kooook...",
            "...kokkok...",
            "...kk..kk..."
        };

        private static readonly string[] BearShape =
        {
            "............",
            "..kk....kk..",
            ".knnkkkknnk.",
            ".knnnnnnnnk.",
            ".knknnnnknk.",
            ".knnnwwnnnk.",
            ".kknnkknnkk.",
            "knnknnnnknnk",
            "knnnnnnnnnnk",
            "kwknnnnnnkwk",
            ".kknnkknnkk.",
            "..kkk..kkk.."
        };

        private static readonly string[] Bones =
        {
            "...kkkkkk...",
            "..kooooook..",
            "..kooooook..",
            "..krkookrk..",
            "..kooooook..",
            "...kokokk...",
            "..kkooookk..",
            ".kokkookkok.",
            ".kk.kook.kk.",
            "...kooook...",
            "...kokkok...",
            "...kk..kk..."
        };

        private static readonly string[] Bat =
        {
            "............",
            "............",
            ".k........k.",
            "kvk......kvk",
            "kvvkkkkkkvvk",
            "kvvvkvvkvvvk",
            "kvvvvvvvvvvk",
            "kvkvrvvrvkvk",
            ".k.kvvvvk.k.",
            "...kvwwvk...",
            "....kkkk....",
            "............"
        };

        private static readonly string[] Archer =
        {
            "...kkkkkk...",
            "..kggggggk..",
            ".kggooooggk.",
            ".kgkrookrgk.",
            "..kgooooggk.",
            "...kokokk...",
            "..kkooookkn.",
            ".kokkookkon.",
            ".kk.kook.kn.",
            "...kooook.n.",
            "...kokkokn..",
            "...kk..kk..."
        };

        private static readonly string[] Slime =
        {
            "............",
            "............",
            "............",
            "....kkkk....",
            "..kkllllkk..",
            ".kllhhllllk.",
            ".klhhlllllk.",
            "kllllllllllk",
            "kllkkllkkllk",
            "kllkkllkkllk",
            "kllllllllllk",
            ".kkkkkkkkkk."
        };

        private static readonly string[] Brute =
        {
            "...kkkkkk...",
            "..kttttttk..",
            "..krttttrk..",
            "..kttttttk..",
            ".kkwtkktwkk.",
            "ktttkkkktttk",
            "kttttttttttk",
            "kttkttttkttk",
            "kttknnnnkttk",
            ".kkknnnnkkk.",
            "..ktttkttk..",
            "..kkkkkkkk.."
        };

        private static readonly string[] BoneKing =
        {
            "..y..yy..y..",
            "..yyyyyyyy..",
            "..kooooook..",
            ".kooooooook.",
            ".korrkkrrok.",
            ".kooooooook.",
            "..kkokokkk..",
            ".kppkkkkppk.",
            "kppppyyppppk",
            "kopppyypppok",
            ".kppppppppk.",
            ".kkkkkkkkkk."
        };

        private static readonly string[] Spiderling =
        {
            "............",
            "............",
            "............",
            ".k..k..k..k.",
            "..k.kkkk.k..",
            ".k.kaaaak.k.",
            "k.kaaaaaak.k",
            ".kkarraraak.",
            "k.kaaaaaak.k",
            ".k.kkkkkk.k.",
            "k..k....k..k",
            "............"
        };

        private static readonly string[] Webspinner =
        {
            "...kkkkkk...",
            "..kvvvvvvk..",
            ".kvvwvvwvvk.",
            "kkvvvwwvvvkk",
            "k.kvwvvwvk.k",
            "kkkvvvvvvkkk",
            "k.kkvvvvkk.k",
            ".kkrvrrvrkk.",
            "kk.kvvvvk.kk",
            "k.k.kwwk.k.k",
            "k.k..kk..k.k",
            "..k......k.."
        };

        private static readonly string[] Imp =
        {
            ".k........k.",
            ".kk.kkkk.kk.",
            ".kikrrrrkik.",
            "..krrrrrrk..",
            "..krykkyrk..",
            "..krrrrrrk..",
            "...kywwyk...",
            ".kkkrrrrkkk.",
            "krkrriirrkrk",
            ".k.krrrrk.ky",
            "...krkkrk.yj",
            "...kk..kk..j"
        };

        private static readonly string[] Ember =
        {
            ".....y......",
            "....yjy..y..",
            "..y.jijy....",
            "...yjiijy...",
            "..kjiiiijk..",
            ".kjiyyyyijk.",
            ".kiyykkyyik.",
            ".kiykyykyik.",
            ".kjiyyyyijk.",
            "..kjiiiijk..",
            "...kkjjkk...",
            ".....kk....."
        };

        private static readonly string[] Boar =
        {
            "............",
            "............",
            "..kk....kk..",
            ".knnkkkknnk.",
            ".knnnnnnnnk.",
            "knnnnnnnnnnk",
            "knkrnnnnrknk",
            "knnnnssnnnnk",
            ".kwnskksnwk.",
            ".kwknssnkwk.",
            "..kknkknkk..",
            "...kk..kk..."
        };

        private static readonly string[] Sporecap =
        {
            "....kkkk....",
            "..kkccccckk.",
            ".kccwwcccwck",
            "kcccwwcccccc",
            "kwccccccwwck",
            "kccccwcccwck",
            ".kkkkkkkkkk.",
            "...kooook...",
            "..kokookok..",
            "..koooooek..",
            "..kkooeekk..",
            "....kkkk...."
        };

        private static readonly string[] Shaman =
        {
            "..k..kk..k..",
            ".kykkeekkyk.",
            "..kkeeeekk..",
            "..kettttek..",
            "..ktrttrtk.l",
            "...kttttk.lh",
            "..kkeeeekkkl",
            ".ktkeyyektnk",
            ".kk.keeek.n.",
            "...keeeek.n.",
            "...kekkek.n.",
            "...kk..kk..."
        };

        private static readonly string[] Shieldbearer =
        {
            "...kkkkkk...",
            "..kddddddk..",
            "..kdkkkkdk..",
            "..krkookrk..",
            "..kooooook..",
            ".kkkkkkkkk..",
            "kmmmmdmmmmk.",
            "kmyymdmyymk.",
            "kmmmydymmmkm",
            ".kmmydymmk.m",
            "..kmmdmmk.n.",
            "...kkkkk...."
        };

        private static readonly string[] Wraith =
        {
            "....kkkk....",
            "...kqqqqk...",
            "..kqqqqqqk..",
            "..kqkkkkqk..",
            ".kqkfkkfkqk.",
            ".kqkkkkkkqk.",
            "kqqqkkkkqqqk",
            "kqqqqqqqqqqk",
            ".kqqqqqqqqk.",
            "..kqqqqqqk..",
            "..kqk.kqk...",
            "...k...k...."
        };

        private static readonly string[] Necromancer =
        {
            "...kkkkkk...",
            "..kaaaaaak.l",
            ".kaaooooaakh",
            ".kaokookoakl",
            ".kaoooooak.n",
            "..kaokokak.n",
            ".kkaakkaakkn",
            "kaaaapaaaaon",
            "kakaappaakkn",
            ".k.kapak..kn",
            "..kaaaaaak.n",
            "..kkkkkkkk.."
        };

        private static readonly string[] Broodmother =
        {
            "k...kkkk...k",
            ".k.kvvvvk.k.",
            ".kkvvrrvvkk.",
            "..kvrvvrvk..",
            "kkkvvrrvvkkk",
            "k.kvvvvvvk.k",
            ".kkkvvvvkkk.",
            "k.kvyvvyvk.k",
            "kkkrvyyvrkkk",
            ".k.kvvvvk.k.",
            ".k.kwkkwk.k.",
            "k...k..k...k"
        };

        private static readonly string[] CinderGolem =
        {
            "...kkkkkk...",
            "..kddddddk..",
            "..kyjddjyk..",
            ".kkddddddkk.",
            "kddkdjjdkddk",
            "kdjddyyddjdk",
            "kddkjyyjkddk",
            "kdjkdjjdkjdk",
            "kjykddddkyjk",
            ".kkkdjjdkkk.",
            "..kdjkkjdk..",
            "..kkkkkkkk.."
        };

        private static readonly string[] MireQueen =
        {
            "...y.yy.y...",
            "..kyyyyyyk..",
            ".kwkeeeekwk.",
            ".kkkeeeekkk.",
            ".keeeeeeeek.",
            "keeeeeeeeeek",
            "kekkkkkkkkek",
            "kelcccccclek",
            "kellllllllek",
            ".kellllllek.",
            "kekkllllkkek",
            "kkkkkkkkkkkk"
        };

        private static readonly string[] PaleLich =
        {
            "...y.yy.y...",
            "...yffffy...",
            "..kooooook..",
            "..kfkookfk..",
            "..kooooook..",
            "...kokokk..f",
            "..kwwkkwwkkf",
            ".kwwwffwwwon",
            "kowwwffwwwkn",
            ".kkwwwwwwk.n",
            "..kwwqqwwk.n",
            "..kkkkkkkk.."
        };

        private static readonly string[] ChestShape =
        {
            "............",
            "............",
            ".kkkkkkkkkk.",
            "knnnnnnnnnnk",
            "knnnnnnnnnnk",
            "kddddyyddddk",
            "knnnnykynnnk",
            "knnnnyyynnnk",
            "knnnnnnnnnnk",
            "knnnnnnnnnnk",
            "kkkkkkkkkkkk",
            "............"
        };

        private static readonly string[] GoldenChestShape =
        {
            "............",
            "............",
            ".kkkkkkkkkk.",
            "kywyyyyyyyyk",
            "kyyyyyyyyyyk",
            "knnnnmmnnnnk",
            "kyyyymkmyyyk",
            "kyyyymmmyyyk",
            "kyyyyyyyyyyk",
            "kyyyyyyyyyyk",
            "kkkkkkkkkkkk",
            "............"
        };

        private static readonly string[] OpenChestShape =
        {
            ".kkkkkkkkkk.",
            "knnnnnnnnnnk",
            "knkkkkkkkknk",
            "kkkkkkkkkkkk",
            "kakkkkkkkkak",
            "kddddddddddk",
            "knnnnnnnnnnk",
            "knnnnnnnnnnk",
            "knnnnnnnnnnk",
            "knnnnnnnnnnk",
            "kkkkkkkkkkkk",
            "............"
        };

        private static readonly string[] CoinsShape =
        {
            "............",
            "............",
            "............",
            ".....kkk....",
            "....kywyk...",
            "....kyyyk...",
            "..kkkyyykk..",
            ".kywykkkywk.",
            ".kyyykkyyyk.",
            ".kyyykkyyyk.",
            "..kkk..kkk..",
            "............"
        };

        private static readonly string[] PotionShape =
        {
            "....kkkk....",
            "....knnk....",
            "....kmmk....",
            "....kmmk....",
            "...kmmmmk...",
            "..khlllllk..",
            ".khlllllllk.",
            ".khlllllllk.",
            ".klllllllgk.",
            "..klllllgk..",
            "...kkkkkk...",
            "............"
        };

        private static readonly string[] MightShape =
        {
            ".........kk.",
            "........kmmk",
            ".......kmmk.",
            "......kmmk..",
            ".....kmmk...",
            "....kmmk....",
            ".kkkmmk.....",
            ".krrmk......",
            "..krrk......",
            ".knkrrk.....",
            "knk.kkk.....",
            ".k.........."
        };

        private static readonly string[] HasteShape =
        {
            "......kkkk..",
            ".....kyyyk..",
            "....kyyyk...",
            "...kyyyk....",
            "..kyyykkkk..",
            ".kyyyyyyyk..",
            ".kkkkyyyk...",
            "...kyyyk....",
            "..kyyyk.....",
            "..kyyk......",
            ".kyyk.......",
            ".kkk........"
        };

        private static readonly string[] ShieldShape =
        {
            "............",
            ".kkkkkkkkkk.",
            ".kmmmmmmmmk.",
            ".kmbbbwbbmk.",
            ".kmbbbwbbmk.",
            ".kmwwwwwwmk.",
            ".kmbbbwbbmk.",
            ".kmbbbwbbmk.",
            "..kmbbwbmk..",
            "...kmbbmk...",
            "....kmmk....",
            ".....kk....."
        };

        private static readonly string[] MagnetShape =
        {
            "............",
            ".kkkk..kkkk.",
            ".kmmk..kmmk.",
            ".kmmk..kmmk.",
            ".krrk..krrk.",
            ".krrk..krrk.",
            ".krrk..krrk.",
            ".krrrkkrrrk.",
            ".krrrrrrrrk.",
            "..krrrrrrk..",
            "...kkkkkk...",
            "............"
        };

        private static readonly string[] HourglassShape =
        {
            ".kkkkkkkkkk.",
            ".knnnnnnnnk.",
            "..kmmmmmmk..",
            "..kmppppmk..",
            "...kmppmk...",
            "....kppk....",
            "....kmpk....",
            "...kmpmmk...",
            "..kmmppmmk..",
            "..kmppppmk..",
            ".knnnnnnnnk.",
            ".kkkkkkkkkk."
        };
    }
}

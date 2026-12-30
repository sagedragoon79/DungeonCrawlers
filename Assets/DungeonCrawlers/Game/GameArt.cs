using System;
using System.Collections.Generic;
using System.Linq;
using DungeonCrawlers.Sim;
using UnityEngine;

namespace DungeonCrawlers.Game
{
    /// <summary>
    /// Every sprite of the game. The pictures come from the <see cref="SpriteSheet"/>. The plain shapes for effects and
    /// bars are painted here, because some depend on the numbers of the game.
    /// </summary>
    public sealed class GameArt
    {
        private const int AtlasWidth = 2048;
        private const int AtlasHeight = 2048;

        /// <summary>
        /// Shapes are painted for each of these radii, in units. <see cref="Fit"/> picks the closest one, so that a big
        /// ring doesn't get bigger pixels than the characters.
        /// </summary>
        private static readonly int[] ShapeRadii = { 1, 2, 3, 4, 6 };

        private readonly SpriteSheet _sheet = new SpriteSheet("sprites");
        private readonly SpriteSheet _puzzleSheet = new SpriteSheet("puzzles");
        private readonly SpriteSheet _roomSheet = new SpriteSheet("rooms");
        private readonly SpriteSheet _placeSheet = new SpriteSheet("places");
        private readonly SpriteSheet _bossSheet = new SpriteSheet("bosses");
        private readonly SpriteSheet _itemSheet = new SpriteSheet("items");

        /// <summary>Everything that flashes, burns and bursts.</summary>
        public readonly EffectArt Effects = new EffectArt();

        /// <summary>What enemies throw, and the marks on the floor that warn of it.</summary>
        public readonly AttackArt Attacks = new AttackArt();

        /// <summary>Four walking frames each, indexed by <see cref="Sim.EnemyType"/>. The boss has its own list.</summary>
        public readonly Sprite[][] Enemies;

        /// <summary>With closed eyes. Null for those who never lie around a key.</summary>
        public readonly Sprite[] SleepingEnemies;

        /// <summary>Four frames each, indexed by <see cref="Sim.BossType"/>.</summary>
        public readonly Sprite[][] Bosses;

        /// <summary>Four walking frames each, facing right, indexed by <see cref="Sim.CompanionType"/>.</summary>
        public readonly Sprite[][] Companions;

        /// <summary>What a Druid looks like as a Shapeshifter: four walking frames, facing right.</summary>
        public readonly Sprite[] Bear;

        /// <summary>Floors and walls repeat. Indexed by <see cref="Sim.DungeonKind"/> and <see cref="Sim.Depths.LookOf"/>.</summary>
        public readonly Sprite[][] Floors;
        public readonly Sprite[][] Walls;

        /// <summary>Walls seen from above, and the light line along their edge.</summary>
        public readonly Sprite[][] WallTops;
        public readonly Color[][] RimColors =
        {
            Colors(0x5a6988, 0x5a6988, 0x3e8948, 0xb86f50, 0x733e39), Colors(0x5a6988, 0x3e8948, 0x124e89, 0x5a6988, 0x68386c),
            Colors(0x733e39, 0x5a6988, 0xbe4a2f, 0x5a6988, 0x124e89), Colors(0x3e8948, 0x733e39, 0x68386c, 0x3a4466, 0x733e39),
            Colors(0x8b9bb4, 0x8b9bb4, 0x0099db, 0x5a6988, 0xe4a672)
        };

        /// <summary>Lies on the floor and does nothing. Dungeon, look, and three of each kind.</summary>
        public readonly Sprite[][][] Decals;

        /// <summary>Hang on the walls. Dungeon, then frames.</summary>
        public readonly Sprite[][] WallLamps;
        public readonly Color[] LampGlows = Colors(0xfeae34, 0x2ce8f5, 0xf77622, 0x63c74d, 0x2ce8f5);

        /// <summary>Planks for locked doors. Repeats, because hallways differ in width.</summary>
        public readonly Sprite DoorLeaf;
        public readonly Sprite Padlock;

        /// <summary>All that shows of a hidden door.</summary>
        public readonly Sprite WallCrack;
        public readonly Sprite Key;

        /// <summary>The sill of an open gate, its bars across a hallway that leads up, the bars seen from the end, and what a boss leaves.</summary>
        public readonly Sprite GateSlot;
        public readonly Sprite GateBars;
        public readonly Sprite GateSide;
        public readonly Sprite GateBroken;

        /// <summary>Full, and empty.</summary>
        public readonly Sprite[] Spring;

        /// <summary>Up and down.</summary>
        public readonly Sprite[] Plate;

        /// <summary>In the middle of the singing stones: dull and shining. The stones themselves are the same.</summary>
        public readonly Sprite[] Slab;
        public readonly Sprite[][] SongStones;

        /// <summary>Leaning like a backslash and like a slash.</summary>
        public readonly Sprite[] Mirror;
        public readonly Sprite Lamp;

        /// <summary>Dark, and full of light.</summary>
        public readonly Sprite[] Crystal;

        /// <summary>Asleep, talking, and silent for good.</summary>
        public readonly Sprite[] StoneFace;
        public readonly Sprite PuzzleMark;

        /// <summary>What stands in special rooms, indexed by <see cref="Sim.Furniture"/>. Nothing for its first two values.</summary>
        public readonly Sprite[][] Furniture;

        /// <summary>Upper left, upper right, lower left and lower right, for whatever lies in the floor.</summary>
        public readonly Sprite[][] ShoreCorners;

        /// <summary>Shut and open.</summary>
        public readonly Sprite[] Tomb;

        /// <summary>The mouth of a bellows, dark and glowing.</summary>
        public readonly Sprite[] Vent;

        /// <summary>What can be used on maps drawn by hand, indexed by <see cref="DeviceKind"/>. Nothing for braziers, which have a picture already.</summary>
        public readonly Sprite[][] Devices;
        public readonly Sprite[] Boulder;
        public readonly Sprite[] Crest;
        public readonly Sprite CannonBall;

        /// <summary>Waiting and about to fire. Points up.</summary>
        public readonly Sprite[] Cannon;
        public readonly Sprite[] Portal;

        /// <summary>Four frames to the right, then up, left and down.</summary>
        public readonly Sprite[] Belt;
        public readonly Sprite[] River;
        public readonly Sprite Ice;
        public readonly Sprite Sun;
        /// <summary>One for each way to have a rim on some of the four sides, and one for each corner that turns inwards.</summary>
        public readonly Sprite[] Banks, BankCorners;

        /// <summary>Over the heads of sleeping monsters.</summary>
        public readonly Sprite Sleep;

        /// <summary>Waiting and going off, indexed by <see cref="Sim.TrapKind"/>.</summary>
        public readonly Sprite[][] Traps;

        /// <summary>Indexed by <see cref="Sim.PickupType"/>.</summary>
        public readonly Sprite[] Pickups;

        public readonly Sprite Chest;
        public readonly Sprite GoldenChest;
        public readonly Sprite OpenChest;
        public readonly Sprite TrappedChest;
        public readonly Sprite TrappedGoldenChest;

        /// <summary>Drawn over the captive, who shows between the bars.</summary>
        public readonly Sprite Cage;
        public readonly Sprite OpenCage;

        public readonly Sprite Altar;
        public readonly Sprite SpentAltar;
        public readonly Sprite Idol;
        public readonly Sprite SpentIdol;

        /// <summary>Indexed by <see cref="Sim.BlessingKind"/>.</summary>
        public readonly Sprite[] Blessings;

        /// <summary>Indexed by <see cref="Sim.RuneKind"/>.</summary>
        public readonly Sprite[] Runes;

        /// <summary>In the order of <see cref="Sim.RunRule.All"/>.</summary>
        private readonly Sprite[] _rules;

        /// <summary>Indexed by <see cref="Sim.TrinketKind"/>.</summary>
        public readonly Sprite[] Trinkets;

        /// <summary>By the id of the <see cref="Sim.ItemBase"/>.</summary>
        public readonly IReadOnlyDictionary<string, Sprite> Items;

        /// <summary>What a Frog Totem makes of an enemy, in the middle of a hop.</summary>
        public readonly Sprite[] Frog;

        public readonly Sprite Gem;
        public readonly Sprite BigGem;
        public readonly Sprite Arrow;

        /// <summary>White, to be coloured in.</summary>
        public readonly Sprite Note;
        public readonly Sprite Pointer;

        /// <summary>The way out of a dungeon, once its boss is dead.</summary>
        public readonly Sprite Gate;

        /// <summary>The gate drawn small, for pointers and news.</summary>
        public readonly Sprite GateIcon;
        public readonly Sprite Hoard;

        /// <summary>Four frames of a goblin with a chest over its head.</summary>
        public readonly Sprite[] GoblinLoot;
        public readonly Sprite Soul;
        public readonly Sprite Totem;
        public readonly Sprite Hammer;

        /// <summary>Dives to the lower right.</summary>
        public readonly Sprite Falcon;

        /// <summary>In the right wall, with its middle on the face of the wall.</summary>
        public readonly Sprite CrackedWall;
        public readonly Sprite Rubble;
        public readonly Sprite Torch;
        public readonly Sprite Brazier;
        public readonly Sprite WakingEye;

        /// <summary>A white square with a round hole one unit in radius, which gets clearer towards the middle.</summary>
        public readonly Sprite Darkness;

        public readonly Sprite TownGate;
        public readonly Sprite Blacksmith;
        public readonly Sprite TrainingHall;
        public readonly Sprite GuildHall;
        public readonly Sprite Tavern;
        public readonly Sprite QuestBoard;
        public readonly Sprite FortuneTeller;
        public readonly Sprite Temple;
        public readonly Sprite FallingStar;

        public readonly Sprite Square;

        /// <summary>One unit in radius, like the three below. Draw them with <see cref="Fit"/>.</summary>
        public readonly Sprite Circle;
        public readonly Sprite Ring;
        public readonly Sprite Sweep;

        /// <summary>A cone one unit long, as wide as the fan of shots it warns about.</summary>
        public readonly Sprite Cone;

        /// <summary>Half a circle, for the scythe of the Gravewarden.</summary>
        public readonly Sprite Half;

        /// <summary>The outlines of <see cref="Cone"/> and <see cref="Half"/>.</summary>
        public readonly Sprite ConeEdge;
        public readonly Sprite HalfEdge;

        /// <summary>The light of a lamp on a wall, brighter in the middle. One unit in radius.</summary>
        public readonly Sprite Glow;
        public const float GlowReach = 2.4f;

        /// <summary>Indexed by <see cref="Sim.ShotStyle"/>.</summary>
        private readonly Sprite[] _shots;

        private static readonly int[] PillarRadii = { 22, 26, 30, 34, 38, 42 };

        private readonly Dictionary<Sprite, Sprite[]> _shapes = new Dictionary<Sprite, Sprite[]>();
        private readonly Texture2D _atlas;
        private readonly Color32[] _pixels;
        private int _x;
        private int _y;
        private int _rowHeight;

        /// <summary>The fortune card of an omen, the face of a god or the seal of an oath.</summary>
        public Sprite Of(RunRule rule) => _rules[RunRule.All.TakeWhile(r => r != rule).Count()];

        /// <summary>The first look of a dungeon is on the main sheet, the others are on a sheet of their own.</summary>
        private Sprite[][] Stones(string part) => Names<DungeonKind>().Select(n => Enumerable.Range(0, Depths.Looks)
            .Select(i => i == 0 ? _sheet.One(part + n) : _placeSheet.One($"{part}{n}/{i}")).ToArray()).ToArray();

        private static Color[] Colors(params int[] codes) =>
            codes.Select(c => (Color)new Color32((byte)(c >> 16), (byte)(c >> 8), (byte)c, 0xff)).ToArray();

        public GameArt(float sweepDegrees, float coneDegrees)
        {
            Enemies = Names<EnemyType>().Where(n => n != nameof(EnemyType.Boss)).Select(n => _sheet.Frames("Enemy/" + n)).ToArray();
            SleepingEnemies = Names<EnemyType>().Select(n => _sheet.Has("Asleep/" + n) ? _sheet.One("Asleep/" + n) : null).ToArray();
            Bosses = Names<BossType>().Select(n => _bossSheet.Frames(n)).ToArray();
            Companions = Names<CompanionType>().Select(n => _sheet.Frames((n == nameof(CompanionType.Mimic) ? "Enemy/" : "Companion/") + n)).ToArray();
            Bear = _sheet.Frames("Bear");
            Floors = Stones("Floor/");
            Walls = Stones("Wall/");
            WallTops = Stones("WallTop/");
            Decals = Names<DungeonKind>().Select(n => Enumerable.Range(0, Depths.Looks).Select(i => _placeSheet.Frames($"Decal/{n}/{i}")).ToArray()).ToArray();
            WallLamps = Names<DungeonKind>().Select(n => _placeSheet.Frames("Lamp/" + n)).ToArray();
            DoorLeaf = _sheet.One("DoorLeaf");
            Padlock = _sheet.One("Padlock");
            WallCrack = _sheet.One("WallCrack");
            Key = _sheet.One("Key");
            GateSlot = _sheet.One("GateSlot");
            GateBars = _sheet.One("GateBars");
            GateSide = _sheet.One("GateSide");
            GateBroken = _sheet.One("GateBroken");
            Spring = _sheet.Frames("Spring");
            Plate = _puzzleSheet.Frames("Plate");
            Slab = _puzzleSheet.Frames("Slab");
            SongStones = Enumerable.Range(0, StonePuzzle.StoneCount).Select(i => _puzzleSheet.Frames("Song/" + i)).ToArray();
            Mirror = _puzzleSheet.Frames("Mirror");
            Lamp = _puzzleSheet.One("Lamp");
            Crystal = _puzzleSheet.Frames("Crystal");
            StoneFace = _puzzleSheet.Frames("Face");
            PuzzleMark = _puzzleSheet.One("PuzzleMark");
            Furniture = Names<Furniture>().Select((n, i) => i > (int)Sim.Furniture.Upper ? _roomSheet.Frames(n) : null).ToArray();
            ShoreCorners = Names<Furniture>().Select((n, i) => i >= (int)Sim.Furniture.Pit && i <= (int)Sim.Furniture.Water ? _roomSheet.Frames("Corner/" + n) : null).ToArray();
            Tomb = _roomSheet.Frames("Tomb");
            Vent = _roomSheet.Frames("Vent");
            Devices = new[] { "Seal", "Clutch", "Choir", "Lever", "Sluice" }.Select(n => _roomSheet.Frames("Use/" + n)).ToArray();
            Boulder = _roomSheet.Frames("Use/Boulder");
            Crest = _roomSheet.Frames("Use/Crest");
            CannonBall = _roomSheet.One("Use/Ball");
            Cannon = _roomSheet.Frames("Use/Muzzle");
            Portal = _roomSheet.Frames("Use/Portal");
            Belt = _roomSheet.Frames("Use/Belt");
            River = _roomSheet.Frames("Use/River");
            Ice = _roomSheet.One("Use/Ice");
            Sun = _roomSheet.One("Use/Sun");
            Banks = _roomSheet.Frames("Use/Bank");
            BankCorners = _roomSheet.Frames("Use/BankCorner");
            Sleep = _sheet.One("Sleep");
            Traps = Names<TrapKind>().Select(n => _sheet.Frames("Trap/" + n)).ToArray();
            Pickups = Names<PickupType>().Select(n => _sheet.One("Pickup/" + n)).ToArray();
            _shots = Names<ShotStyle>().Select(_sheet.One).ToArray();
            Chest = _sheet.One("Chest");
            GoldenChest = _sheet.One("GoldenChest");
            OpenChest = _sheet.One("OpenChest");
            TrappedChest = _sheet.One("TrappedChest");
            TrappedGoldenChest = _sheet.One("TrappedGoldenChest");
            Cage = _sheet.One("Cage");
            OpenCage = _sheet.One("OpenCage");
            Altar = _sheet.One("Altar");
            SpentAltar = _sheet.One("SpentAltar");
            Idol = _sheet.One("Idol");
            SpentIdol = _sheet.One("SpentIdol");
            Blessings = Names<BlessingKind>().Select(n => _sheet.One("Blessing/" + n)).ToArray();
            Runes = Names<RuneKind>().Select(n => _sheet.One("Rune/" + n)).ToArray();
            Trinkets = Names<TrinketKind>().Select(n => _sheet.One("Trinket/" + n)).ToArray();
            Items = ItemBase.All.ToDictionary(b => b.Id, b => _itemSheet.One(b.Id));
            Frog = _itemSheet.Frames("Frog");
            _rules = RunRule.All.Select(r => _sheet.One("Rule/" + r.Id)).ToArray();
            Gem = _sheet.One("Gem");
            BigGem = _sheet.One("BigGem");
            Arrow = _sheet.One("Arrow");
            Note = _sheet.One("Note");
            Pointer = _sheet.One("Pointer");
            Gate = _sheet.One("Gate");
            GateIcon = _sheet.One("GateIcon");
            Hoard = _sheet.One("Hoard");
            GoblinLoot = _sheet.Frames("GoblinLoot");
            Soul = _sheet.One("Soul");
            Totem = _sheet.One("Totem");
            Hammer = _sheet.One("Hammer");
            Falcon = _sheet.One("Falcon");
            CrackedWall = _sheet.One("CrackedWall");
            Rubble = _sheet.One("Rubble");
            Torch = _sheet.One("Torch");
            Brazier = _sheet.One("Brazier");
            WakingEye = _sheet.One("WakingEye");
            Darkness = PaintRound("Darkness", 6f, d => d >= 1f ? (byte)255 : d >= 0.88f ? (byte)170 : d >= 0.76f ? (byte)80 : (byte)0);
            Glow = PaintRound("Glow", GlowReach, d => d >= 1f ? (byte)0 : (byte)(255f * (1f - d) * (1f - d)));
            TownGate = _sheet.One("TownGate");
            Blacksmith = _sheet.One("TownAnvil");
            TrainingHall = _sheet.One("TownTarget");
            GuildHall = _sheet.One("TownBanner");
            Tavern = _sheet.One("TownMug");
            QuestBoard = _sheet.One("TownBoard");
            FortuneTeller = _sheet.One("TownFortune");
            Temple = _sheet.One("TownTemple");
            FallingStar = _sheet.One("FallingStar");

            _atlas = new Texture2D(AtlasWidth, AtlasHeight, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
                name = "Shapes"
            };
            _pixels = new Color32[AtlasWidth * AtlasHeight];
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
            Half = Shape((x, y) => x * x + y * y <= 1f && x >= 0f);
            // Thinner than the ring, because these shapes are drawn large.
            const float inner = 0.92f;
            float thick = 1f - Mathf.Sqrt(inner);
            HalfEdge = Shape((x, y) => x * x + y * y <= 1f && x >= 0f && (x * x + y * y >= inner || x <= thick));
            ConeEdge = Shape((x, y) =>
            {
                float distance = x * x + y * y, toSide = halfCone - Mathf.Abs(Mathf.Atan2(y, x));
                return distance <= 1f && toSide >= 0f && (distance >= inner || Mathf.Sqrt(distance) * Mathf.Sin(toSide) <= thick);
            });
            Square = Paint(4, 4f, (x, y) => true);
            _atlas.SetPixels32(_pixels);
            _pixels = null;
            _atlas.Apply(false, true);
        }

        private static Sprite PaintRound(string name, float reach, Func<float, byte> alphaAt)
        {
            // As many pixels as it covers on the floor, so it matches the rest of the art.
            int half = Mathf.RoundToInt(reach * SpriteSheet.PixelsPerUnit);
            var texture = new Texture2D(half * 2, half * 2, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, name = name
            };
            var pixels = new Color32[half * half * 4];
            for (int i = 0; i < pixels.Length; i++)
            {
                float x = (i % (half * 2) + 0.5f - half) / half, y = (i / (half * 2) + 0.5f - half) / half;
                float distance = Mathf.Sqrt(x * x + y * y);
                byte alpha = alphaAt(distance);
                pixels[i] = new Color32(255, 255, 255, alpha);
            }

            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return Sprite.Create(texture, new Rect(0f, 0f, half * 2, half * 2), new Vector2(0.5f, 0.5f), half, 0, SpriteMeshType.FullRect);
        }

        private static IEnumerable<string> Names<T>() where T : Enum => Enum.GetNames(typeof(T));

        /// <summary>The hero looking at the player, for portraits.</summary>
        /// <param name="race">Null for a hero without one, who looks human.</param>
        public Sprite Hero(HeroClass heroClass, Race race) => HeroFrames(heroClass, race)[0];

        /// <summary>Eight directions of three frames each, in the order of <see cref="HeroPose.Frame"/>.</summary>
        public Sprite[] HeroFrames(HeroClass heroClass, Race race) => _sheet.Frames($"Hero/{heroClass}/{(race ?? Race.Human).Id}");

        /// <summary>Shots point right.</summary>
        public Sprite Shot(ShotStyle style) => _shots[(int)style];

        /// <summary>The drawing whose size comes closest, because stretching one would give it bigger pixels than its surroundings.</summary>
        public Sprite Pillar(DungeonKind kind, float radius)
        {
            float pixels = radius * SpriteSheet.PixelsPerUnit;
            int nearest = PillarRadii.OrderBy(r => Mathf.Abs(r - pixels)).First();
            return _sheet.One($"Pillar/{kind}/{nearest}");
        }

        /// <summary>The version of a shape whose pixels come closest to the size of all others at this radius.</summary>
        /// <returns>The sprite itself if it isn't a shape.</returns>
        public Sprite Fit(Sprite sprite, float radius)
        {
            if (!_shapes.TryGetValue(sprite, out Sprite[] sizes)) return sprite;
            int best = 0;
            while (best < sizes.Length - 1 && radius * 2f > ShapeRadii[best] + ShapeRadii[best + 1]) best++;
            return sizes[best];
        }

        /// <summary>A shape one unit in radius, tested on coordinates from -1 to 1.</summary>
        private Sprite Shape(Func<float, float, bool> inside)
        {
            var sizes = new Sprite[ShapeRadii.Length];
            // Big ones first, because that fills the rows of the texture better.
            for (int i = sizes.Length - 1; i >= 0; i--)
            {
                float half = ShapeRadii[i] * SpriteSheet.PixelsPerUnit;
                sizes[i] = Paint((int)half * 2, half, (x, y) => inside((x + 0.5f - half) / half, (y + 0.5f - half) / half));
            }

            _shapes[sizes[0]] = sizes;
            return sizes[0];
        }

        private Sprite Paint(int size, float pixelsPerUnit, Func<int, int, bool> isWhite)
        {
            if (_x + size + 2 > AtlasWidth)
            {
                _x = 0;
                _y += _rowHeight;
                _rowHeight = 0;
            }

            // A border of repeated edge pixels keeps the neighbours from showing.
            for (int y = -1; y <= size; y++)
            for (int x = -1; x <= size; x++)
                if (isWhite(Mathf.Clamp(x, 0, size - 1), Mathf.Clamp(y, 0, size - 1)))
                    _pixels[(_y + 1 + y) * AtlasWidth + _x + 1 + x] = new Color32(255, 255, 255, 255);

            var rect = new Rect(_x + 1, _y + 1, size, size);
            _x += size + 2;
            _rowHeight = Mathf.Max(_rowHeight, size + 2);
            return Sprite.Create(_atlas, rect, new Vector2(0.5f, 0.5f), pixelsPerUnit, 0, SpriteMeshType.FullRect);
        }
    }
}

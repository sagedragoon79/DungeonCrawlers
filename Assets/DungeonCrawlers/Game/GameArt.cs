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
        private const int AtlasSize = 512;
        private const int ShapeSize = 64;

        private readonly SpriteSheet _sheet = new SpriteSheet();

        /// <summary>Four walking frames each, indexed by <see cref="Sim.EnemyType"/>. The boss has its own list.</summary>
        public readonly Sprite[][] Enemies;

        /// <summary>Four frames each, indexed by <see cref="Sim.DungeonKind"/>.</summary>
        public readonly Sprite[][] Bosses;

        /// <summary>Four walking frames each, facing right, indexed by <see cref="Sim.CompanionType"/>.</summary>
        public readonly Sprite[][] Companions;

        /// <summary>What a Druid looks like as a Shapeshifter: four walking frames, facing right.</summary>
        public readonly Sprite[] Bear;

        /// <summary>Floors and walls repeat. Both are indexed by <see cref="Sim.DungeonKind"/>.</summary>
        public readonly Sprite[] Floors;
        public readonly Sprite[] Walls;

        /// <summary>Indexed by <see cref="Sim.PickupType"/>.</summary>
        public readonly Sprite[] Pickups;

        public readonly Sprite Chest;
        public readonly Sprite GoldenChest;
        public readonly Sprite OpenChest;

        /// <summary>Drawn over the captive, who shows between the bars.</summary>
        public readonly Sprite Cage;
        public readonly Sprite OpenCage;

        public readonly Sprite Gem;
        public readonly Sprite BigGem;
        public readonly Sprite Arrow;
        public readonly Sprite EnemyShot;
        public readonly Sprite WebShot;

        /// <summary>White, to be coloured in.</summary>
        public readonly Sprite Note;
        public readonly Sprite Pointer;

        public readonly Sprite TownGate;
        public readonly Sprite Blacksmith;
        public readonly Sprite TrainingHall;
        public readonly Sprite GuildHall;
        public readonly Sprite Tavern;

        public readonly Sprite Square;
        public readonly Sprite Circle;
        public readonly Sprite Ring;
        public readonly Sprite Sweep;

        /// <summary>A cone one unit long, as wide as the fan of shots it warns about.</summary>
        public readonly Sprite Cone;

        /// <summary>Indexed by <see cref="Sim.ShotStyle"/>.</summary>
        private readonly Sprite[] _shots;

        private static readonly int[] PillarRadii = { 22, 26, 30, 34, 38, 42 };

        private readonly Texture2D _atlas;
        private int _x;

        public GameArt(float sweepDegrees, float coneDegrees)
        {
            Enemies = Names<EnemyType>().Where(n => n != nameof(EnemyType.Boss)).Select(n => _sheet.Frames("Enemy/" + n)).ToArray();
            Bosses = Names<DungeonKind>().Select(n => _sheet.Frames("Boss/" + n)).ToArray();
            Companions = Names<CompanionType>().Select(n => _sheet.Frames("Companion/" + n)).ToArray();
            Bear = _sheet.Frames("Bear");
            Floors = Names<DungeonKind>().Select(n => _sheet.One("Floor/" + n)).ToArray();
            Walls = Names<DungeonKind>().Select(n => _sheet.One("Wall/" + n)).ToArray();
            Pickups = Names<PickupType>().Select(n => _sheet.One("Pickup/" + n)).ToArray();
            _shots = Names<ShotStyle>().Select(_sheet.One).ToArray();
            Chest = _sheet.One("Chest");
            GoldenChest = _sheet.One("GoldenChest");
            OpenChest = _sheet.One("OpenChest");
            Cage = _sheet.One("Cage");
            OpenCage = _sheet.One("OpenCage");
            Gem = _sheet.One("Gem");
            BigGem = _sheet.One("BigGem");
            Arrow = _sheet.One("Arrow");
            EnemyShot = _sheet.One("EnemyShot");
            WebShot = _sheet.One("WebShot");
            Note = _sheet.One("Note");
            Pointer = _sheet.One("Pointer");
            TownGate = _sheet.One("TownGate");
            Blacksmith = _sheet.One("TownAnvil");
            TrainingHall = _sheet.One("TownTarget");
            GuildHall = _sheet.One("TownBanner");
            Tavern = _sheet.One("TownMug");

            _atlas = new Texture2D(AtlasSize, ShapeSize + 2, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
                name = "Shapes"
            };
            _atlas.SetPixels32(new Color32[_atlas.width * _atlas.height]);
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
            Square = Paint(4, 4f, (x, y) => Color.white);
            _atlas.Apply(false, true);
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

        /// <summary>A shape one unit in radius, tested on coordinates from -1 to 1.</summary>
        private Sprite Shape(Func<float, float, bool> inside) =>
            Paint(ShapeSize, ShapeSize * 0.5f, (x, y) =>
            {
                float half = ShapeSize * 0.5f;
                return inside((x + 0.5f - half) / half, (y + 0.5f - half) / half) ? Color.white : Color.clear;
            });

        private Sprite Paint(int size, float pixelsPerUnit, Func<int, int, Color> pixel)
        {
            // A border of repeated edge pixels keeps the neighbours from showing.
            for (int y = -1; y <= size; y++)
            for (int x = -1; x <= size; x++)
                _atlas.SetPixel(_x + 1 + x, 1 + y, pixel(Mathf.Clamp(x, 0, size - 1), Mathf.Clamp(y, 0, size - 1)));

            var rect = new Rect(_x + 1, 1, size, size);
            _x += size + 2;
            return Sprite.Create(_atlas, rect, new Vector2(0.5f, 0.5f), pixelsPerUnit, 0, SpriteMeshType.FullRect);
        }
    }
}

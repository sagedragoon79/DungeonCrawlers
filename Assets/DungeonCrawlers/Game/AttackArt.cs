using System.Linq;
using DungeonCrawlers.Sim;
using UnityEngine;

namespace DungeonCrawlers.Game
{
    /// <summary>The attacks of enemies, as Art/attacks.py draws them. Every array holds the frames of one animation.</summary>
    public sealed class AttackArt
    {
        /// <summary>A drawing this much off its radius, in units, still marks the right area. That is half a pixel.</summary>
        private const float Tolerance = 0.5f / SpriteSheet.PixelsPerUnit;

        private readonly SpriteSheet _sheet = new SpriteSheet("attacks");
        private readonly Sprite[][] _bossShots;
        private readonly (float Radius, Sprite[] Frames)[] _edges;
        private readonly (float Radius, Sprite[] Frames)[] _cracks;
        private readonly (float Radius, Sprite[] Frames)[] _ripples;

        // Shots fly to the right.
        public readonly Sprite[] Arrow;
        public readonly Sprite[] Web;

        // Arrowheads along the way of a charge, grey. They point to the right and repeat to any length.
        public readonly Sprite[] Lane;
        public readonly Sprite[] DashLane;

        /// <summary>A pool of poison, as big as <see cref="SimConfig.PoolRadius"/>.</summary>
        public readonly Sprite[] Pool;

        /// <summary>Where claws or a blade hit a hero. Grey, to be coloured in.</summary>
        public readonly Sprite[] Swipe;

        // These fall from above.
        public readonly Sprite[] Boulder;
        public readonly Sprite[] Fireball;

        public AttackArt()
        {
            Arrow = _sheet.Frames("EnemyShot/Arrow");
            Web = _sheet.Frames("EnemyShot/Web");
            _bossShots = new Sprite[DungeonBoss.All.Count][];
            _bossShots[(int)BossType.BoneKing] = _sheet.Frames("EnemyShot/Bone");
            _bossShots[(int)BossType.Broodmother] = Web;
            _bossShots[(int)BossType.CinderGolem] = _sheet.Frames("EnemyShot/Ember");
            _bossShots[(int)BossType.MireQueen] = _sheet.Frames("EnemyShot/Bog");
            _bossShots[(int)BossType.PaleLich] = _sheet.Frames("EnemyShot/Soul");
            _bossShots[(int)BossType.HeadlessRider] = _sheet.Frames("EnemyShot/Bone");
            _bossShots[(int)BossType.NightShrieker] = _sheet.Frames("EnemyShot/Scream");
            _bossShots[(int)BossType.EmberDrake] = _sheet.Frames("EnemyShot/Ember");
            _bossShots[(int)BossType.HungryBloom] = _sheet.Frames("EnemyShot/Bog");
            _bossShots[(int)BossType.FallenSeraph] = _sheet.Frames("EnemyShot/Light");
            // Radii in hundredths of a unit. A new kind of danger needs its own in Art/attacks.py.
            _edges = Load("Edge/", 95, 100, 130, 160, 180, 220, 230, 250, 300);
            _cracks = Load("Cracks/", 95, 100, 130, 160, 180);
            _ripples = Load("Ripple/", 130, 230);
            Lane = _sheet.Frames("Lane");
            DashLane = _sheet.Frames("DashLane");
            Pool = _sheet.Frames("Pool");
            Swipe = _sheet.Frames("Swipe");
            Boulder = _sheet.Frames("Boulder");
            Fireball = _sheet.Frames("Falling");
        }

        /// <summary>What ordinary enemies shoot.</summary>
        public Sprite[] ShotOf(DamageKind kind) => kind switch
        {
            DamageKind.Fire => _bossShots[(int)BossType.CinderGolem],
            DamageKind.Poison => _bossShots[(int)BossType.MireQueen],
            DamageKind.Shadow => _bossShots[(int)BossType.PaleLich],
            DamageKind.Holy => _bossShots[(int)BossType.FallenSeraph],
            _ => Arrow
        };

        public Sprite[] BossShot(BossType kind) => _bossShots[(int)kind];

        /// <summary>The outline of a dangerous circle, grey, or null if none was drawn for this radius.</summary>
        public Sprite Edge(float radius) => For(_edges, radius)?[0];

        /// <summary>The floor breaks open, grey, or null if this was not drawn for this radius.</summary>
        public Sprite[] Cracks(float radius) => For(_cracks, radius);

        /// <summary>Rings on mud with something below it, grey, or null if this was not drawn for this radius.</summary>
        public Sprite[] Ripple(float radius) => For(_ripples, radius);

        private (float Radius, Sprite[] Frames)[] Load(string name, params int[] sizes) =>
            sizes.Select(size => (size / 100f, _sheet.Frames(name + size))).ToArray();

        private static Sprite[] For((float Radius, Sprite[] Frames)[] drawings, float radius)
        {
            foreach ((float drawn, Sprite[] frames) in drawings)
                if (Mathf.Abs(drawn - radius) < Tolerance) return frames;
            return null;
        }
    }
}

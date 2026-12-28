using System;
using System.Linq;
using UnityEngine;

namespace DungeonCrawlers.Game
{
    /// <summary>What an effect is made of. Each has its own colours in Art/effects.py.</summary>
    public enum Element
    {
        Fire,
        Frost,
        Storm,
        Arcane,
        Shadow,
        Holy,
        Nature,
        Blood,
        Smoke,
        Dust,
        Bone,

        /// <summary>Grey, to be coloured in.</summary>
        Light
    }

    /// <summary>The animations that Art/effects.py draws. Every array holds the frames of one of them.</summary>
    public sealed class EffectArt
    {
        /// <summary>Radii of the drawn rings and sword swings, in hundredths of a unit.</summary>
        private static readonly int[] WaveSizes = { 50, 75, 100, 125, 150, 175, 200, 225, 250, 275, 300, 350, 400, 500, 600 };
        private static readonly int[] SlashSizes = { 200, 250, 300, 350 };

        private readonly SpriteSheet _sheet = new SpriteSheet("effects");
        private readonly Sprite[][] _bursts;
        private readonly Sprite[][] _puffs;
        private readonly Sprite[][] _sparks;
        private readonly Sprite[][] _waves;
        private readonly Sprite[][] _slashes;

        // These stand on the floor.
        public readonly Sprite[] Flame;
        public readonly Sprite[] ShadowFlame;
        public readonly Sprite[] HolyFlame;
        public readonly Sprite[] IceSpike;
        public readonly Sprite[] StoneSpike;
        public readonly Sprite[] BoneSpike;
        public readonly Sprite[] ThornSpike;
        public readonly Sprite[] LavaSpike;
        public readonly Sprite[] Vine;

        /// <summary>Four shapes of the same stretch of lightning. Repeats to any length, like the rays.</summary>
        public readonly Sprite[] Bolt;

        /// <summary>For healing.</summary>
        public readonly Sprite[] Plus;

        /// <summary>Grey, for heroes who just got stronger.</summary>
        public readonly Sprite[] Chevron;

        // Splinters that tumble as they fly.
        public readonly Sprite[] IceShard;
        public readonly Sprite[] StoneShard;
        public readonly Sprite[] BoneShard;
        public readonly Sprite[] Leaf;
        public readonly Sprite[] BloodDrop;

        public readonly Sprite[] Hit;
        public readonly Sprite[] ShadowCut;
        public readonly Sprite[] BloodCut;

        /// <summary>Grey, to be coloured in.</summary>
        public readonly Sprite[] LightCut;
        public readonly Sprite[] Claw;
        public readonly Sprite[] Skull;
        public readonly Sprite[] Shield;

        // These look to the right.
        public readonly Sprite[] Axe;
        public readonly Sprite[] LongHand;
        public readonly Sprite[] ShortHand;
        public readonly Sprite[] Bee;
        public readonly Sprite[] Snake;

        /// <summary>Climbs out of the floor.</summary>
        public readonly Sprite[] Demon;

        public EffectArt()
        {
            string[] elements = Enum.GetNames(typeof(Element));
            _bursts = elements.Select(e => _sheet.Frames("Burst/" + e)).ToArray();
            _puffs = elements.Select(e => _sheet.Frames("Puff/" + e)).ToArray();
            _sparks = elements.Select(e => _sheet.Frames("Spark/" + e)).ToArray();
            _waves = WaveSizes.Select(s => _sheet.Frames("Wave/" + s)).ToArray();
            _slashes = SlashSizes.Select(s => _sheet.Frames("Slash/" + s)).ToArray();
            Flame = _sheet.Frames("Flame/Fire");
            ShadowFlame = _sheet.Frames("Flame/Shadow");
            HolyFlame = _sheet.Frames("Flame/Holy");
            IceSpike = _sheet.Frames("Spike/Ice");
            StoneSpike = _sheet.Frames("Spike/Stone");
            BoneSpike = _sheet.Frames("Spike/Bone");
            ThornSpike = _sheet.Frames("Spike/Thorn");
            LavaSpike = _sheet.Frames("Spike/Lava");
            Vine = _sheet.Frames("Vine");
            Bolt = _sheet.Frames("Bolt");
            Plus = _sheet.Frames("Plus");
            Chevron = _sheet.Frames("Chevron");
            IceShard = _sheet.Frames("Shard/Ice");
            StoneShard = _sheet.Frames("Shard/Stone");
            BoneShard = _sheet.Frames("Shard/Bone");
            Leaf = _sheet.Frames("Shard/Leaf");
            BloodDrop = _sheet.Frames("Shard/Blood");
            Hit = _sheet.Frames("Hit");
            ShadowCut = _sheet.Frames("Cut/Shadow");
            BloodCut = _sheet.Frames("Cut/Blood");
            LightCut = _sheet.Frames("Cut/Light");
            Axe = _sheet.Frames("Axe");
            LongHand = _sheet.Frames("Hand/Long");
            ShortHand = _sheet.Frames("Hand/Short");
            Bee = _sheet.Frames("Bee");
            Snake = _sheet.Frames("Snake");
            Claw = _sheet.Frames("Claw");
            Skull = _sheet.Frames("Skull");
            Shield = _sheet.Frames("Shield");
            Demon = _sheet.Frames("Demon");
        }

        /// <summary>A blast about 1.5 units wide.</summary>
        public Sprite[] Burst(Element element) => _bursts[(int)element];

        /// <summary>A small burst, about half a unit wide.</summary>
        public Sprite[] Puff(Element element) => _puffs[(int)element];

        /// <summary>A twinkling star.</summary>
        public Sprite[] Spark(Element element) => _sparks[(int)element];

        /// <summary>A stretch of light that starts wide and thins out. Only some elements have one.</summary>
        public Sprite[] Ray(Element element) => _sheet.Frames("Ray/" + element);

        /// <summary>A thin ray, for blows that go from one to the next.</summary>
        public Sprite[] Streak(Element element) => _sheet.Frames("Streak/" + element);

        /// <summary>The round end of a ray, which points to the right.</summary>
        public Sprite[] Tip(Element element) => _sheet.Frames("Tip/" + element);

        /// <summary>A ray about two units wide.</summary>
        public Sprite[] Beam(Element element) => _sheet.Frames("Beam/" + element);

        public Sprite[] BeamTip(Element element) => _sheet.Frames("BeamTip/" + element);

        public Sprite[] StreakTip(Element element) => _sheet.Frames("StreakTip/" + element);

        /// <summary>The front of a shock wave. Grey, to be coloured in.</summary>
        /// <param name="scale">One, unless the ring has to be bigger than any that was drawn.</param>
        /// <param name="drawnRadius">How big the ring then is, which can differ a little from what was asked for.</param>
        public Sprite Wave(float radius, out float scale, out float drawnRadius) => Closest(_waves, WaveSizes, radius, out scale, out drawnRadius)[0];

        /// <summary>The swing of a blade to the right, seen from the one who swings it. Grey, to be coloured in.</summary>
        public Sprite[] Slash(float radius, out float scale) => Closest(_slashes, SlashSizes, radius, out scale, out _);

        /// <summary>
        /// The drawing whose size comes closest. Only what is bigger than all of them is stretched, because that gives a
        /// picture bigger pixels than its surroundings.
        /// </summary>
        private static Sprite[] Closest(Sprite[][] drawings, int[] sizes, float radius, out float scale, out float drawnRadius)
        {
            int best = 0;
            while (best < sizes.Length - 1 && radius * 200f > sizes[best] + sizes[best + 1]) best++;
            float drawn = sizes[best] / 100f;
            scale = Mathf.Max(1f, radius / sizes[sizes.Length - 1] * 100f);
            drawnRadius = drawn * scale;
            return drawings[best];
        }
    }
}

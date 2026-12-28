using System;

namespace DungeonCrawlers.Game
{
    /// <summary>
    /// Decides which sounds are heard, because hundreds of enemies can be hit at once. Has no Unity code, so the tests can run it.
    /// </summary>
    public sealed class SoundMixer
    {
        /// <summary>Sounds at the same time.</summary>
        public const int Voices = 20;

        /// <summary>Small sounds leave the other voices to what matters more.</summary>
        public const int SmallVoices = 8;

        /// <summary>What a warning leaves of everything else.</summary>
        private const float DuckedShare = 0.4f;
        private const float DuckSeconds = 0.8f;
        private const float RecoverSeconds = 0.5f;

        /// <summary>Everything on screen is this close to the party.</summary>
        private const float Nearby = 9f;

        /// <summary>From here on, distance makes no difference.</summary>
        private const float FarAway = 22f;
        private const float FarShare = 0.2f;

        /// <summary>Gems picked up one after the other climb this scale, in half tones.</summary>
        private static readonly int[] GemScale = { 0, 2, 4, 7, 9, 12, 14, 16, 19, 21, 24 };
        private const float GemRunSeconds = 0.4f;

        private struct Voice
        {
            public SoundKind Kind;
            public SoundRank Rank;
            public float Ends;
        }

        /// <summary>What the player has to do with a sound that may be heard.</summary>
        public readonly struct Order
        {
            public readonly int Voice;
            public readonly float Volume;
            public readonly float Pitch;

            public Order(int voice, float volume, float pitch)
            {
                Voice = voice;
                Volume = volume;
                Pitch = pitch;
            }
        }

        private readonly Voice[] _voices = new Voice[Voices];
        private readonly float[] _nextStart = new float[Enum.GetValues(typeof(SoundKind)).Length];
        private readonly Random _random;
        private float _duckedUntil = float.NegativeInfinity;
        private float _lastGem = float.NegativeInfinity;
        private int _gemsInRun;

        public SoundMixer(int seed)
        {
            _random = new Random(seed);
        }

        /// <param name="now">Seconds, never less than at the call before.</param>
        /// <param name="length">Seconds the sound lasts at its normal pitch.</param>
        /// <param name="distance">How far from the party it happens.</param>
        /// <returns>False if the sound is not to be heard.</returns>
        public bool TryPlay(SoundKind kind, float now, float length, float distance, out Order order)
        {
            order = default;
            SoundTraits traits = SoundTraits.Of(kind);
            if (kind == SoundKind.None || now < _nextStart[(int)kind]) return false;
            int voice = FindVoice(kind, traits, now);
            if (voice < 0) return false;

            float volume = traits.Volume;
            if (traits.Rank == SoundRank.Small) volume /= (float)Math.Sqrt(1f + 0.2f * CountSmall(now));
            if (traits.Rank < SoundRank.Big) volume *= Duck(now);
            if (traits.Rank != SoundRank.Warning) volume *= Nearness(distance);

            float pitch = PitchOf(kind, traits.Rank, now);
            _nextStart[(int)kind] = now + traits.Gap;
            _voices[voice] = new Voice { Kind = kind, Rank = traits.Rank, Ends = now + length / pitch };
            if (traits.Rank == SoundRank.Warning) _duckedUntil = now + DuckSeconds;
            order = new Order(voice, volume, pitch);
            return true;
        }

        /// <summary>From <see cref="DuckedShare"/> during a warning to 1. The music follows it too.</summary>
        public float Duck(float now)
        {
            float passed = now - _duckedUntil;
            if (passed <= 0f) return DuckedShare;
            return passed >= RecoverSeconds ? 1f : DuckedShare + (1f - DuckedShare) * passed / RecoverSeconds;
        }

        private int FindVoice(SoundKind kind, in SoundTraits traits, float now)
        {
            int free = -1, weakest = -1, same = 0, small = 0;
            for (int i = 0; i < Voices; i++)
            {
                Voice voice = _voices[i];
                if (voice.Ends <= now)
                {
                    free = i;
                    continue;
                }

                if (voice.Kind == kind) same++;
                if (voice.Rank == SoundRank.Small) small++;
                if (voice.Rank < traits.Rank && (weakest < 0 || IsWeaker(voice, _voices[weakest]))) weakest = i;
            }

            if (same >= traits.Most || traits.Rank == SoundRank.Small && small >= SmallVoices) return -1;
            return free >= 0 ? free : weakest;
        }

        private static bool IsWeaker(in Voice voice, in Voice other) =>
            voice.Rank != other.Rank ? voice.Rank < other.Rank : voice.Ends < other.Ends;

        private int CountSmall(float now)
        {
            int count = 0;
            foreach (Voice voice in _voices)
                if (voice.Ends > now && voice.Rank == SoundRank.Small) count++;
            return count;
        }

        private static float Nearness(float distance)
        {
            float share = Math.Clamp((distance - Nearby) / (FarAway - Nearby), 0f, 1f);
            return 1f - (1f - FarShare) * share;
        }

        /// <summary>The same sound over and over wears the ear out, so it is never quite the same. Tunes and signals are.</summary>
        private float PitchOf(SoundKind kind, SoundRank rank, float now)
        {
            if (kind == SoundKind.Gem)
            {
                _gemsInRun = now - _lastGem > GemRunSeconds ? 0 : Math.Min(_gemsInRun + 1, GemScale.Length - 1);
                _lastGem = now;
                return (float)Math.Pow(2.0, GemScale[_gemsInRun] / 12.0);
            }

            float spread = rank == SoundRank.Small ? 0.09f : rank == SoundRank.Normal && kind != SoundKind.Click ? 0.04f : 0f;
            return 1f + spread * (2f * (float)_random.NextDouble() - 1f);
        }
    }
}

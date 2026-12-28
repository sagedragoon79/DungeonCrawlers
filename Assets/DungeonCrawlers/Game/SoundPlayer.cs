using System;
using System.Collections.Generic;
using DungeonCrawlers.Sim;
using UnityEngine;

namespace DungeonCrawlers.Game
{
    /// <summary>Plays the sounds of fights and menus, and remembers how loud the player wants them.</summary>
    public sealed class SoundPlayer : MonoBehaviour
    {
        public const string Folder = "Sounds";
        public const int MaxVolume = 10;
        private const int DefaultVolume = 6;
        private const string VolumeKey = "sounds.volume";

        /// <summary>Something this far to the side of the party is heard fully from that side.</summary>
        private const float SideDistance = 14f;

        /// <summary>Less than everything, because on a phone one speaker may be covered by a hand.</summary>
        private const float MostPan = 0.6f;

        private readonly AudioSource[] _sources = new AudioSource[SoundMixer.Voices];
        private readonly Dictionary<SoundKind, List<AudioClip>> _clips = new Dictionary<SoundKind, List<AudioClip>>();
        private readonly Dictionary<SoundKind, int> _turns = new Dictionary<SoundKind, int>();
        private SoundMixer _mixer;
        private bool _remembers;
        private int _volume;

        /// <summary>From 0, which is off, to <see cref="MaxVolume"/>.</summary>
        public int Volume
        {
            get => _volume;
            set
            {
                _volume = Mathf.Clamp(value, 0, MaxVolume);
                if (!_remembers) return;
                PlayerPrefs.SetInt(VolumeKey, _volume);
                PlayerPrefs.Save();
            }
        }

        /// <summary>What a warning leaves of the music, from 0 to 1.</summary>
        public float MusicShare => _volume == 0 ? 1f : _mixer.Duck(Time.unscaledTime);

        /// <param name="isDemo">The demo makes no sound and leaves the player's settings alone.</param>
        public void Build(bool isDemo)
        {
            _mixer = new SoundMixer(Environment.TickCount);
            for (int i = 0; i < _sources.Length; i++)
            {
                AudioSource source = gameObject.AddComponent<AudioSource>();
                source.playOnAwake = false;
                source.spatialBlend = 0f;
                source.mute = isDemo;
                _sources[i] = source;
            }

            foreach (AudioClip clip in Resources.LoadAll<AudioClip>(Folder))
            {
                if (!Enum.TryParse(clip.name.Split(' ')[0], out SoundKind kind))
                {
                    Debug.LogError($"No sound is called {clip.name}.");
                    continue;
                }

                if (!_clips.TryGetValue(kind, out List<AudioClip> clips)) _clips[kind] = clips = new List<AudioClip>();
                clips.Add(clip);
            }

            Volume = isDemo ? DefaultVolume : PlayerPrefs.GetInt(VolumeKey, DefaultVolume);
            _remembers = !isDemo;
        }

        /// <summary>Call after each simulation step, because events only last one step.</summary>
        public void ReadEvents(CombatSim sim)
        {
            if (_volume == 0) return;
            foreach (SimEvent simEvent in sim.Events)
            {
                SoundKind kind = SoundMap.Of(sim, simEvent);
                if (kind == SoundKind.None) continue;
                Vector2 offset = (simEvent.Position - sim.PartyPosition).ToUnity();
                Play(kind, offset.magnitude, Mathf.Clamp(offset.x / SideDistance, -1f, 1f) * MostPan);
            }
        }

        /// <summary>For menus and everything else that happens nowhere in particular.</summary>
        public void Play(SoundKind kind) => Play(kind, 0f, 0f);

        private void Play(SoundKind kind, float distance, float pan)
        {
            if (_volume == 0 || !_clips.TryGetValue(kind, out List<AudioClip> clips)) return;
            _turns.TryGetValue(kind, out int turn);
            AudioClip clip = clips[turn % clips.Count];
            if (!_mixer.TryPlay(kind, Time.unscaledTime, clip.length, distance, out SoundMixer.Order order)) return;

            _turns[kind] = turn + 1;
            AudioSource source = _sources[order.Voice];
            // Ears hear the square as an even scale.
            float share = (float)_volume / MaxVolume;
            source.clip = clip;
            source.volume = order.Volume * share * share;
            source.pitch = order.Pitch;
            source.panStereo = pan;
            source.Play();
        }
    }
}

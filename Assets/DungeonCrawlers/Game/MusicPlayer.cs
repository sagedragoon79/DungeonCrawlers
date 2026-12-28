using System;
using UnityEngine;

namespace DungeonCrawlers.Game
{
    /// <summary>Plays one song after another, in the menus and in the dungeon, and remembers what the player likes.</summary>
    public sealed class MusicPlayer : MonoBehaviour
    {
        public const int MaxVolume = 10;
        private const int DefaultVolume = 5;
        private const string VolumeKey = "music.volume";
        private const string GenreKey = "music.genre";

        /// <summary>A song that does not start within this time is skipped. Loading one takes a moment.</summary>
        private const float SecondsToStart = 3f;

        private AudioSource _source;
        private bool _remembers;
        private int _volume;
        private float _checkAt;

        public event Action SongStarted;

        /// <summary>The music steps back while they warn of something.</summary>
        public SoundPlayer Sounds { private get; set; }

        public Playlist Playlist { get; private set; }

        /// <summary>From 0, which is off, to <see cref="MaxVolume"/>.</summary>
        public int Volume
        {
            get => _volume;
            set
            {
                bool wasOff = _volume == 0;
                _volume = Mathf.Clamp(value, 0, MaxVolume);
                // A song that nobody hears would only use the battery.
                if (_volume == 0) _source.Pause();
                else if (wasOff) Unpause();
                Remember();
            }
        }

        /// <summary>Null plays every genre. The current song only stops if it does not belong to the new choice.</summary>
        public string Genre
        {
            get => Playlist.Genre;
            set
            {
                Playlist.Genre = value;
                Remember();
                if (Playlist.Genre != null && Playlist.Current?.Genre != Playlist.Genre) Next();
            }
        }

        /// <param name="isDemo">The demo makes no sound and leaves the player's settings alone.</param>
        public void Build(bool isDemo)
        {
            _source = gameObject.AddComponent<AudioSource>();
            _source.playOnAwake = false;
            _source.spatialBlend = 0f;
            _source.priority = 0;
            _source.mute = isDemo;

            var list = Resources.Load<TextAsset>("Music/songs");
            Playlist = new Playlist(list != null ? list.text : "", Environment.TickCount);
            if (!isDemo) Playlist.Genre = PlayerPrefs.GetString(GenreKey, "");
            Volume = isDemo ? DefaultVolume : PlayerPrefs.GetInt(VolumeKey, DefaultVolume);
            _remembers = !isDemo;
        }

        public void Next() => StartSong(Playlist.Next());

        public void Play(Playlist.Song song)
        {
            Playlist.Play(song);
            StartSong(song);
        }

        private void Update()
        {
            // Ears hear the square as an even scale.
            float share = (float)_volume / MaxVolume;
            _source.volume = share * share * Sounds.MusicShare;
            if (_volume > 0 && !_source.isPlaying && Time.unscaledTime >= _checkAt) Next();
        }

        private void StartSong(Playlist.Song song)
        {
            _checkAt = Time.unscaledTime + SecondsToStart;
            _source.Stop();
            AudioClip old = _source.clip;
            AudioClip clip = song == null ? null : Resources.Load<AudioClip>(song.Path);
            _source.clip = clip;
            // Only one song at a time stays in memory. With a single song, both are the same.
            if (old != null && old != clip) Resources.UnloadAsset(old);
            if (song == null) return;
            if (clip == null) Debug.LogError($"The song {song.Path} is missing.");
            else
            {
                // Songs are not loaded together with their clip, see MusicImport. Playing waits until this is done.
                clip.LoadAudioData();
                if (_volume > 0) _source.Play();
            }

            SongStarted?.Invoke();
        }

        private void Unpause()
        {
            if (_source.clip == null) return;
            _checkAt = Time.unscaledTime + SecondsToStart;
            _source.UnPause();
            // A song that was chosen while the music was off has never started.
            if (!_source.isPlaying) _source.Play();
        }

        private void Remember()
        {
            if (!_remembers) return;
            PlayerPrefs.SetInt(VolumeKey, _volume);
            PlayerPrefs.SetString(GenreKey, Playlist.Genre ?? "");
            PlayerPrefs.Save();
        }
    }
}

using System;
using System.Collections.Generic;
using System.Linq;

namespace DungeonCrawlers.Game
{
    /// <summary>
    /// All songs, and the order they play in: shuffled, and each one once before any comes back.
    /// Has no Unity code, so the tests can run it.
    /// </summary>
    public sealed class Playlist
    {
        public sealed class Song
        {
            public Song(string genre, string title)
            {
                Genre = genre;
                Title = title;
            }

            public string Genre { get; }
            public string Title { get; }

            /// <summary>Where the song is inside a Resources folder.</summary>
            public string Path => $"Music/{Genre}/{Title}";
        }

        /// <summary>As many as fit on the music screen.</summary>
        public const int MaxGenres = 9;

        private readonly Random _random;

        /// <summary>Songs of the chosen genre that are still to come in this round.</summary>
        private readonly List<Song> _waiting = new List<Song>();
        private string _genre;

        /// <param name="list">One song per line, as "genre/title".</param>
        public Playlist(string list, int seed)
        {
            _random = new Random(seed);
            Songs = list.Split('\n').Select(line => line.Trim()).Where(line => line.Length > 0).Select(Read).ToArray();
            Genres = Songs.Select(song => song.Genre).Distinct().ToArray();
        }

        public IReadOnlyList<Song> Songs { get; }

        /// <summary>In the order of the list.</summary>
        public IReadOnlyList<string> Genres { get; }

        /// <summary>The song played last, or null at the start.</summary>
        public Song Current { get; private set; }

        /// <summary>Null means every genre. So does one that no longer exists, which an old setting can name.</summary>
        public string Genre
        {
            get => _genre;
            set
            {
                _genre = Genres.Contains(value) ? value : null;
                _waiting.Clear();
            }
        }

        public IEnumerable<Song> ChosenSongs => Songs.Where(song => _genre == null || song.Genre == _genre);

        /// <summary>Whether <see cref="Next"/> would play something else.</summary>
        public bool HasOthers => ChosenSongs.Any(song => song != Current);

        /// <summary>Moves on to the next song. Returns null if there are no songs at all.</summary>
        public Song Next()
        {
            if (_waiting.Count == 0) _waiting.AddRange(ChosenSongs);
            if (_waiting.Count == 0) return null;

            // Only a new round can offer the song that has just ended.
            Song[] fresh = _waiting.Where(song => song != Current).ToArray();
            if (fresh.Length == 0) fresh = _waiting.ToArray();
            Play(fresh[_random.Next(fresh.Length)]);
            return Current;
        }

        /// <summary>Jumps to one song. The shuffle goes on after it.</summary>
        public void Play(Song song)
        {
            Current = song;
            if (_waiting.Count == 0) _waiting.AddRange(ChosenSongs);
            _waiting.Remove(song);
        }

        private static Song Read(string line)
        {
            int slash = line.IndexOf('/');
            if (slash < 1 || slash == line.Length - 1) throw new FormatException($"\"{line}\" is not a genre and a title.");
            return new Song(line.Substring(0, slash), line.Substring(slash + 1));
        }
    }
}

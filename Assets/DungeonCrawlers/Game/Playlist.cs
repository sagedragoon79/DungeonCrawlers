using System;
using System.Collections.Generic;
using System.Linq;

namespace DungeonCrawlers.Game
{
    /// <summary>What happens in the game, as far as the music cares.</summary>
    public enum Moment
    {
        Normal,
        Boss,
        Escape
    }

    /// <summary>
    /// All songs, and the order they play in: shuffled, and each one once before any comes back. A genre can have
    /// songs of its own for boss fights and escapes.
    /// Has no Unity code, so the tests can run it.
    /// </summary>
    public sealed class Playlist
    {
        public sealed class Song
        {
            public Song(string genre, Moment moment, string title)
            {
                Genre = genre;
                Moment = moment;
                Title = title;
            }

            public string Genre { get; }
            public string Title { get; }
            public Moment Moment { get; }

            /// <summary>Where the song is inside a Resources folder.</summary>
            public string Path => Moment == Moment.Normal ? $"Music/{Genre}/{Title}" : $"Music/{Genre}/{Moment}/{Title}";
        }

        /// <summary>As many as fit on the music screen.</summary>
        public const int MaxGenres = 9;

        private readonly Random _random;

        /// <summary>Ordinary songs of the chosen genre that are still to come in this round.</summary>
        private readonly List<Song> _waiting = new List<Song>();
        private string _genre;
        private Moment _moment;

        /// <param name="list">One song per line, as "genre/title", "genre/Boss/title" or "genre/Escape/title".</param>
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

        /// <summary>
        /// The songs that play when nothing special happens. A genre with only boss or escape songs plays those,
        /// because silence would be worse.
        /// </summary>
        private Song[] OrdinarySongs
        {
            get
            {
                Song[] chosen = ChosenSongs.ToArray();
                Song[] ordinary = chosen.Where(song => song.Moment == Moment.Normal).ToArray();
                return ordinary.Length > 0 ? ordinary : chosen;
            }
        }

        /// <summary>
        /// The chosen songs made for this moment. With all genres mixed, the genre that is playing comes first, so
        /// the style only changes if it has none.
        /// </summary>
        private Song[] SpecialSongs
        {
            get
            {
                if (_moment == Moment.Normal) return Array.Empty<Song>();
                Song[] made = ChosenSongs.Where(song => song.Moment == _moment).ToArray();
                Song[] alike = made.Where(song => song.Genre == Current?.Genre).ToArray();
                return alike.Length > 0 ? alike : made;
            }
        }

        /// <summary>Changes the moment. Returns whether the current song has to make way for another.</summary>
        public bool Enter(Moment moment)
        {
            if (moment == _moment) return false;
            _moment = moment;
            if (Current == null) return false;
            Song[] special = SpecialSongs;
            return !(special.Length > 0 ? special : OrdinarySongs).Contains(Current);
        }

        /// <summary>
        /// Whether the current song goes on when its time is up: a boss song lasts as long as the boss, and a genre
        /// with one song has nothing else to play.
        /// </summary>
        public bool StaysOn => SpecialSongs.Contains(Current) || OrdinarySongs.All(song => song == Current);

        /// <summary>Moves on to the next song. Returns null if there are no songs at all.</summary>
        public Song Next()
        {
            // Skipping the only song for this moment leads back to the ordinary ones.
            Song[] special = SpecialSongs.Where(song => song != Current).ToArray();
            if (special.Length > 0) return Current = special[_random.Next(special.Length)];

            if (_waiting.Count == 0) _waiting.AddRange(OrdinarySongs);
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
            if (_waiting.Count == 0) _waiting.AddRange(OrdinarySongs);
            _waiting.Remove(song);
        }

        private static Song Read(string line)
        {
            string[] parts = line.Split('/');
            var moment = Moment.Normal;
            bool isRight = parts.All(part => part.Length > 0) &&
                           (parts.Length == 2 || (parts.Length == 3 && Enum.TryParse(parts[1], out moment)));
            if (!isRight) throw new FormatException($"\"{line}\" is not a genre and a title.");
            return new Song(parts[0], moment, parts[parts.Length - 1]);
        }
    }
}

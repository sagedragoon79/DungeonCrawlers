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
    /// songs of its own for boss fights and escapes, and players switch genres and songs on and off.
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

        /// <summary>Ordinary songs that are still to come in this round.</summary>
        private readonly List<Song> _waiting = new List<Song>();

        /// <summary>Names of genres and paths of songs. A song plays if neither it nor its genre is in here.</summary>
        private readonly HashSet<string> _off = new HashSet<string>();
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

        /// <summary>What is switched off, as text to be kept. New songs start switched on, unless their genre is off.</summary>
        public string Off
        {
            get => string.Join("\n", _off);
            set
            {
                _off.Clear();
                _off.UnionWith(value.Split('\n').Where(name => name.Length > 0));
                _waiting.Clear();
            }
        }

        public bool IsOn(string genre) => !_off.Contains(genre);

        public bool IsOn(Song song) => IsOn(song.Genre) && !_off.Contains(song.Path);

        public bool IsEverythingOn => Songs.All(IsOn);

        public IEnumerable<Song> SongsOf(string genre) => Songs.Where(song => song.Genre == genre);

        /// <summary>A genre remembers which of its songs were off, for when it is switched on again.</summary>
        public void Switch(string genre) => Change(() =>
        {
            if (IsOn(genre)) _off.Add(genre);
            else SwitchOn(genre);
        });

        public void Switch(Song song) => Change(() =>
        {
            if (IsOn(song))
            {
                _off.Add(song.Path);
                // The last one takes its genre with it, so what the switches show stays true.
                if (!SongsOf(song.Genre).Any(IsOn)) _off.Add(song.Genre);
            }
            else if (IsOn(song.Genre)) _off.Remove(song.Path);
            else
            {
                // All songs of a genre that is off look switched off, so only this one may come on.
                _off.Remove(song.Genre);
                foreach (Song other in SongsOf(song.Genre)) _off.Add(other.Path);
                _off.Remove(song.Path);
            }
        });

        /// <summary>Switches everything on, or everything off if it was all on.</summary>
        public void SwitchAll() => Change(() =>
        {
            bool turnOff = IsEverythingOn;
            _off.Clear();
            if (turnOff) _off.UnionWith(Genres);
        });

        private void SwitchOn(string genre)
        {
            _off.Remove(genre);
            if (SongsOf(genre).Any(IsOn)) return;
            foreach (Song song in SongsOf(genre)) _off.Remove(song.Path);
        }

        /// <summary>Keeps the round going: songs that were switched off leave it, and new ones join.</summary>
        private void Change(Action change)
        {
            Song[] before = OrdinarySongs;
            change();
            Song[] after = OrdinarySongs;
            _waiting.RemoveAll(song => !after.Contains(song));
            // An empty round is about to start again with all of them.
            if (_waiting.Count > 0) _waiting.AddRange(after.Except(before));
        }

        /// <summary>
        /// The songs that play when nothing special happens. If only boss or escape songs are on, those play,
        /// because silence would be worse.
        /// </summary>
        private Song[] OrdinarySongs
        {
            get
            {
                Song[] chosen = Songs.Where(IsOn).ToArray();
                Song[] ordinary = chosen.Where(song => song.Moment == Moment.Normal).ToArray();
                return ordinary.Length > 0 ? ordinary : chosen;
            }
        }

        /// <summary>
        /// The songs made for this moment. The genre that is playing comes first, so the style only changes if it
        /// has none.
        /// </summary>
        private Song[] SpecialSongs
        {
            get
            {
                if (_moment == Moment.Normal) return Array.Empty<Song>();
                Song[] made = Songs.Where(song => song.Moment == _moment && IsOn(song)).ToArray();
                Song[] alike = made.Where(song => song.Genre == Current?.Genre).ToArray();
                return alike.Length > 0 ? alike : made;
            }
        }

        /// <summary>Changes the moment. Returns whether the current song has to make way for another.</summary>
        public bool Enter(Moment moment)
        {
            if (moment == _moment) return false;
            _moment = moment;
            return Current != null && !SuitsMoment;
        }

        /// <summary>Whether the current song is one that could be picked now.</summary>
        public bool SuitsMoment
        {
            get
            {
                Song[] special = SpecialSongs;
                return (special.Length > 0 ? special : OrdinarySongs).Contains(Current);
            }
        }

        /// <summary>
        /// Whether the current song goes on when its time is up: a boss song lasts as long as the boss, and with
        /// one song switched on there is nothing else to play.
        /// </summary>
        public bool StaysOn => SpecialSongs.Contains(Current) || OrdinarySongs.All(song => song == Current);

        /// <summary>Moves on to the next song. Returns null if no song is switched on.</summary>
        public Song Next()
        {
            // Skipping the only song for this moment leads back to the ordinary ones.
            Song[] special = SpecialSongs.Where(song => song != Current).ToArray();
            if (special.Length > 0) return Current = special[_random.Next(special.Length)];

            if (_waiting.Count == 0) _waiting.AddRange(OrdinarySongs);
            if (_waiting.Count == 0) return Current = null;

            // Only a new round can offer the song that has just ended.
            Song[] fresh = _waiting.Where(song => song != Current).ToArray();
            if (fresh.Length == 0) fresh = _waiting.ToArray();
            Play(fresh[_random.Next(fresh.Length)]);
            return Current;
        }

        /// <summary>Jumps to one song, even one that is switched off. The shuffle goes on after it.</summary>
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

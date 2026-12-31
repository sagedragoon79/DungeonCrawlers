using System;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using DungeonCrawlers.Game;
using NUnit.Framework;

namespace DungeonCrawlers.Tests
{
    [Parallelizable(ParallelScope.All)]
    public class PlaylistTests
    {
        private const string List = "Folk/One\r\nFolk/Two\nFolk/Three\nMetal/Four\n\n";

        private static string MusicFolder([CallerFilePath] string here = "") =>
            Path.Combine(Path.GetDirectoryName(here), "../../Assets/DungeonCrawlers/Resources/Music");

        /// <summary>All other genres are switched off.</summary>
        private static Playlist Only(string genre, string list)
        {
            var playlist = new Playlist(list, 1);
            foreach (string other in playlist.Genres.Where(g => g != genre)) playlist.Switch(other);
            return playlist;
        }

        private static string[] TitlesOn(Playlist playlist) => playlist.Songs.Where(playlist.IsOn).Select(s => s.Title).ToArray();

        /// <summary>The titles of so many next songs, each named once.</summary>
        private static string[] Hear(Playlist playlist, int count) =>
            Enumerable.Range(0, count).Select(_ => playlist.Next()?.Title).Distinct().ToArray();

        [Test]
        public void EverySongPlaysOnceBeforeAnyComesBack()
        {
            for (int seed = 0; seed < 50; seed++)
            {
                var playlist = new Playlist(List, seed);
                Playlist.Song last = null;
                for (int round = 0; round < 5; round++)
                {
                    Playlist.Song[] played = playlist.Songs.Select(_ => playlist.Next()).ToArray();
                    Assert.That(played, Is.EquivalentTo(playlist.Songs));
                    Assert.That(played[0], Is.Not.SameAs(last), "the same song twice in a row");
                    last = played[played.Length - 1];
                }
            }
        }

        [Test]
        public void AGenrePlaysOnlyItsOwnSongs()
        {
            var playlist = Only("Folk", List);
            for (int i = 0; i < 20; i++) Assert.That(playlist.Next().Genre, Is.EqualTo("Folk"));
            playlist.Switch("Metal");
            playlist.Switch("Folk");
            Assert.That(playlist.Next().Title, Is.EqualTo("Four"));
            Assert.That(playlist.Next().Title, Is.EqualTo("Four"), "a genre with one song repeats it");
        }

        [Test]
        public void AChosenSongDoesNotComeBackInTheSameRound()
        {
            var playlist = Only("Folk", List);
            playlist.Play(playlist.Songs[1]);
            Assert.That(playlist.Current.Title, Is.EqualTo("Two"));
            Assert.That(new[] { playlist.Next().Title, playlist.Next().Title }, Is.EquivalentTo(new[] { "One", "Three" }));
        }

        [Test]
        public void ASongStaysOnlyIfThereIsNothingElseToPlay()
        {
            var playlist = Only("Folk", List);
            playlist.Next();
            Assert.That(playlist.StaysOn, Is.False);
            playlist.Switch("Metal");
            playlist.Switch("Folk");
            Assert.That(playlist.StaysOn, Is.False, "a song of the old genre is still playing");
            playlist.Next();
            Assert.That(playlist.StaysOn, Is.True);
        }

        private const string Special = "Folk/One\nFolk/Two\nFolk/Boss/Ogre\nFolk/Escape/Run\nMetal/Four\nMetal/Boss/Dragon\nPop/Five\nDub/Boss/Drop";

        [Test]
        public void BossAndEscapeSongsPlayOnlyInTheirMoment()
        {
            var playlist = Only("Folk", Special);
            for (int run = 0; run < 5; run++)
            {
                for (int i = 0; i < 5; i++) Assert.That(playlist.Next().Moment, Is.EqualTo(Moment.Normal));
                Assert.That(playlist.Enter(Moment.Boss), Is.True);
                Assert.That(playlist.Next().Title, Is.EqualTo("Ogre"));
                Assert.That(playlist.StaysOn, Is.True, "it lasts as long as the boss");
                Assert.That(playlist.Enter(Moment.Boss), Is.False, "nothing changed");
                Assert.That(playlist.Enter(Moment.Escape), Is.True);
                Assert.That(playlist.Next().Title, Is.EqualTo("Run"));
                Assert.That(playlist.Enter(Moment.Normal), Is.True);
            }
        }

        [Test]
        public void AGenreWithoutABossSongPlaysOn()
        {
            var playlist = Only("Pop", Special);
            playlist.Next();
            Assert.That(playlist.Enter(Moment.Boss), Is.False);
            Assert.That(playlist.Enter(Moment.Normal), Is.False);
        }

        [Test]
        public void ABossSongMakesWayForOrdinaryOnesInAnEscapeWithoutItsOwn()
        {
            var playlist = Only("Metal", Special);
            playlist.Next();
            playlist.Enter(Moment.Boss);
            Assert.That(playlist.Next().Title, Is.EqualTo("Dragon"));
            Assert.That(playlist.Enter(Moment.Escape), Is.True);
            Assert.That(playlist.Next().Title, Is.EqualTo("Four"));
        }

        [TestCase(0, "Ogre")]
        [TestCase(4, "Dragon")]
        public void MixedGenresKeepTheStyleOfTheCurrentSong(int song, string boss)
        {
            var playlist = new Playlist(Special, 1);
            playlist.Play(playlist.Songs[song]);
            playlist.Enter(Moment.Boss);
            Assert.That(playlist.Next().Title, Is.EqualTo(boss));
        }

        [Test]
        public void MixedGenresBorrowABossSongIfTheCurrentGenreHasNone()
        {
            var playlist = new Playlist(Special, 1);
            playlist.Play(playlist.Songs[6]);
            Assert.That(playlist.Enter(Moment.Boss), Is.True);
            Assert.That(playlist.Next().Moment, Is.EqualTo(Moment.Boss));
        }

        [Test]
        public void AGenreWithOnlyABossSongPlaysItAlways()
        {
            var playlist = Only("Dub", Special);
            Assert.That(playlist.Next().Title, Is.EqualTo("Drop"));
            Assert.That(playlist.Enter(Moment.Boss), Is.False);
            Assert.That(playlist.Enter(Moment.Normal), Is.False);
        }

        [Test]
        public void SkippingTheOnlyBossSongPlaysAnOrdinaryOne()
        {
            var playlist = Only("Folk", Special);
            playlist.Next();
            playlist.Enter(Moment.Boss);
            playlist.Next();
            Assert.That(playlist.Next().Moment, Is.EqualTo(Moment.Normal));
        }

        [Test]
        public void ASongThatIsOffNeverPlaysByItself()
        {
            var playlist = new Playlist(List, 1);
            playlist.Switch(playlist.Songs[1]);
            Assert.That(Hear(playlist, 30), Is.EquivalentTo(new[] { "One", "Three", "Four" }));
            playlist.Play(playlist.Songs[1]);
            Assert.That(playlist.Current.Title, Is.EqualTo("Two"), "pressing it still plays it");
            Assert.That(playlist.StaysOn, Is.False);
            Assert.That(TitlesOn(playlist), Does.Not.Contain("Two"));
        }

        [Test]
        public void ABossSongThatIsOffIsNotUsed()
        {
            Playlist playlist = Only("Folk", Special);
            playlist.Switch(playlist.Songs[2]);
            playlist.Next();
            Assert.That(playlist.Enter(Moment.Boss), Is.False);
            Assert.That(playlist.Enter(Moment.Escape), Is.True);
        }

        [Test]
        public void SwitchingInTheMiddleOfARoundKeepsTheRest()
        {
            var playlist = new Playlist(List, 1);
            Playlist.Song first = playlist.Next();
            Playlist.Song off = playlist.Songs.First(s => s != first);
            playlist.Switch(off);
            playlist.Switch(off);
            Assert.That(Hear(playlist, 3), Is.EquivalentTo(playlist.Songs.Where(s => s != first).Select(s => s.Title)));
        }

        [Test]
        public void AGenreRemembersWhichOfItsSongsWereOff()
        {
            var playlist = new Playlist(List, 1);
            playlist.Switch(playlist.Songs[0]);
            playlist.Switch("Folk");
            Assert.That(TitlesOn(playlist), Is.EqualTo(new[] { "Four" }));
            playlist.Switch("Folk");
            Assert.That(TitlesOn(playlist), Is.EqualTo(new[] { "Two", "Three", "Four" }));
        }

        [Test]
        public void TheLastSongTakesItsGenreWithIt()
        {
            var playlist = new Playlist(List, 1);
            foreach (Playlist.Song song in playlist.SongsOf("Folk")) playlist.Switch(song);
            Assert.That(playlist.IsOn("Folk"), Is.False);
            playlist.Switch("Folk");
            Assert.That(playlist.IsEverythingOn, Is.True, "a genre that is on has something to play");
        }

        [Test]
        public void OneSongOfAGenreThatIsOffCanComeOnAlone()
        {
            Playlist playlist = Only("Metal", List);
            playlist.Switch(playlist.Songs[1]);
            Assert.That(playlist.IsOn("Folk"), Is.True);
            Assert.That(TitlesOn(playlist), Is.EqualTo(new[] { "Two", "Four" }));
        }

        [Test]
        public void WithEverythingOffItIsSilent()
        {
            var playlist = new Playlist(List, 1);
            playlist.Next();
            playlist.SwitchAll();
            Assert.That(playlist.Next(), Is.Null);
            Assert.That(playlist.Current, Is.Null);
            playlist.SwitchAll();
            Assert.That(playlist.IsEverythingOn, Is.True);
            Assert.That(playlist.Next(), Is.Not.Null);
        }

        [Test]
        public void SwitchesAreKept()
        {
            var playlist = new Playlist(List, 1);
            playlist.Switch("Metal");
            playlist.Switch(playlist.Songs[0]);
            var later = new Playlist(List + "Folk/New\nPop/Newer", 1) { Off = playlist.Off };
            Assert.That(TitlesOn(later), Is.EqualTo(new[] { "Two", "Three", "New", "Newer" }), "new songs start switched on");
        }

        [TestCase("")]
        [TestCase("Polka\nMusic/Folk/Gone")]
        public void UnknownNamesSwitchNothingOff(string off) =>
            Assert.That(new Playlist(List, 1) { Off = off }.IsEverythingOn, Is.True);

        [Test]
        public void AnyMixOfSwitchesStaysTrue()
        {
            var random = new Random(1);
            var playlist = new Playlist(Special, 1);
            for (int i = 0; i < 2000; i++)
            {
                if (random.Next(20) == 0) playlist.SwitchAll();
                else if (random.Next(2) == 0) playlist.Switch(playlist.Genres[random.Next(playlist.Genres.Count)]);
                else playlist.Switch(playlist.Songs[random.Next(playlist.Songs.Count)]);
                playlist.Enter((Moment)random.Next(3));
                foreach (string genre in playlist.Genres)
                    Assert.That(playlist.IsOn(genre), Is.EqualTo(playlist.SongsOf(genre).Any(playlist.IsOn)), genre);
                Playlist.Song next = playlist.Next();
                Assert.That(next == null ? !playlist.Songs.Any(playlist.IsOn) : playlist.IsOn(next), Is.True);
            }
        }

        [Test]
        public void WithoutSongsNothingPlays() => Assert.That(new Playlist("", 1).Next(), Is.Null);

        [TestCase("Lonely")]
        [TestCase("Folk/Bos/Typo")]
        [TestCase("Folk/")]
        public void AWrongLineIsRefused(string line) => Assert.Throws<FormatException>(() => new Playlist(line, 1));

        [Test]
        public void TheListNamesEverySongInTheGame()
        {
            string folder = MusicFolder();
            var playlist = new Playlist(File.ReadAllText(Path.Combine(folder, "songs.txt")), 1);
            string[] files = Directory.GetFiles(folder, "*.ogg", SearchOption.AllDirectories)
                .Select(f => "Music/" + Path.ChangeExtension(Path.GetRelativePath(folder, f), null).Replace('\\', '/')).ToArray();
            Assert.That(playlist.Songs.Select(s => s.Path), Is.EquivalentTo(files), "run Music/add_song.py to write the list again");
            Assert.That(playlist.Genres.Count, Is.LessThanOrEqualTo(Playlist.MaxGenres), "the music screen has no room for more");
        }
    }
}

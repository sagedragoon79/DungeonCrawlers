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
            var playlist = new Playlist(List, 1) { Genre = "Folk" };
            for (int i = 0; i < 20; i++) Assert.That(playlist.Next().Genre, Is.EqualTo("Folk"));
            playlist.Genre = "Metal";
            Assert.That(playlist.Next().Title, Is.EqualTo("Four"));
            Assert.That(playlist.Next().Title, Is.EqualTo("Four"), "a genre with one song repeats it");
        }

        [Test]
        public void AChosenSongDoesNotComeBackInTheSameRound()
        {
            var playlist = new Playlist(List, 1) { Genre = "Folk" };
            playlist.Play(playlist.Songs[1]);
            Assert.That(playlist.Current.Title, Is.EqualTo("Two"));
            Assert.That(new[] { playlist.Next().Title, playlist.Next().Title }, Is.EquivalentTo(new[] { "One", "Three" }));
        }

        [Test]
        public void ASongStaysOnlyIfThereIsNothingElseToPlay()
        {
            var playlist = new Playlist(List, 1) { Genre = "Folk" };
            playlist.Next();
            Assert.That(playlist.StaysOn, Is.False);
            playlist.Genre = "Metal";
            Assert.That(playlist.StaysOn, Is.False, "a song of the old genre is still playing");
            playlist.Next();
            Assert.That(playlist.StaysOn, Is.True);
        }

        private const string Special = "Folk/One\nFolk/Two\nFolk/Boss/Ogre\nFolk/Escape/Run\nMetal/Four\nMetal/Boss/Dragon\nPop/Five\nDub/Boss/Drop";

        [Test]
        public void BossAndEscapeSongsPlayOnlyInTheirMoment()
        {
            var playlist = new Playlist(Special, 1) { Genre = "Folk" };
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
            var playlist = new Playlist(Special, 1) { Genre = "Pop" };
            playlist.Next();
            Assert.That(playlist.Enter(Moment.Boss), Is.False);
            Assert.That(playlist.Enter(Moment.Normal), Is.False);
        }

        [Test]
        public void ABossSongMakesWayForOrdinaryOnesInAnEscapeWithoutItsOwn()
        {
            var playlist = new Playlist(Special, 1) { Genre = "Metal" };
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
            var playlist = new Playlist(Special, 1) { Genre = "Dub" };
            Assert.That(playlist.Next().Title, Is.EqualTo("Drop"));
            Assert.That(playlist.Enter(Moment.Boss), Is.False);
            Assert.That(playlist.Enter(Moment.Normal), Is.False);
        }

        [Test]
        public void SkippingTheOnlyBossSongPlaysAnOrdinaryOne()
        {
            var playlist = new Playlist(Special, 1) { Genre = "Folk" };
            playlist.Next();
            playlist.Enter(Moment.Boss);
            playlist.Next();
            Assert.That(playlist.Next().Moment, Is.EqualTo(Moment.Normal));
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("Polka")]
        public void AnUnknownGenreMeansAllOfThem(string genre)
        {
            var playlist = new Playlist(List, 1) { Genre = genre };
            Assert.That(playlist.Genre, Is.Null);
            Assert.That(playlist.ChosenSongs.Count(), Is.EqualTo(4));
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

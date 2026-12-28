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
        public void KnowsWhetherThereIsAnotherSongToPlay()
        {
            var playlist = new Playlist(List, 1) { Genre = "Folk" };
            playlist.Next();
            Assert.That(playlist.HasOthers, Is.True);
            playlist.Genre = "Metal";
            Assert.That(playlist.HasOthers, Is.True, "a song of the old genre is still playing");
            playlist.Next();
            Assert.That(playlist.HasOthers, Is.False);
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

        [Test]
        public void ALineWithoutAGenreIsRefused() => Assert.Throws<FormatException>(() => new Playlist("Lonely", 1));

        [Test]
        public void TheListNamesEverySongInTheGame()
        {
            string folder = MusicFolder();
            var playlist = new Playlist(File.ReadAllText(Path.Combine(folder, "songs.txt")), 1);
            string[] files = Directory.GetFiles(folder, "*.ogg", SearchOption.AllDirectories)
                .Select(f => $"Music/{Path.GetFileName(Path.GetDirectoryName(f))}/{Path.GetFileNameWithoutExtension(f)}").ToArray();
            Assert.That(playlist.Songs.Select(s => s.Path), Is.EquivalentTo(files), "run Music/add_song.py to write the list again");
            Assert.That(playlist.Genres.Count, Is.LessThanOrEqualTo(Playlist.MaxGenres), "the music screen has no room for more");
        }
    }
}

using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace DungeonCrawlers.Game
{
    // The music screen: which genre plays, which song, and how loud. The main menu and the pause menu open it.
    public sealed partial class Menus
    {
        private const int SongRows = 12;

        /// <summary>The first button plays every genre.</summary>
        private const int GenreButtons = Playlist.MaxGenres + 1;

        private readonly Text[] _genres = new Text[GenreButtons];
        private readonly Text[] _songs = new Text[SongRows];
        private GameObject _musicScreen;
        private Text _songPlaying;
        private Text _songPage;
        private Text _volume;
        private Button _songsBack;
        private Button _songsOn;
        private Button _firstGenre;
        private MusicPlayer _music;
        private Playlist.Song[] _songList;
        private Action _leaveMusic;

        public MusicPlayer Music
        {
            set
            {
                _music = value;
                _music.SongStarted += () =>
                {
                    if (_open == _musicScreen) RefreshMusic();
                };
            }
        }

        /// <summary>Opens the music screen from the main menu.</summary>
        public void ShowMusic() => ShowMusic(() => Open(_mainScreen, _play, 0f));

        private void ShowMusic(Action leave)
        {
            _leaveMusic = leave;
            Show(_musicScreen, _firstGenre);
        }

        private void BuildMusicScreen()
        {
            _musicScreen = Screen("Music screen", 1f);
            Heading(_musicScreen, 40, -28f).text = "Music";
            SmallButton(_musicScreen.transform, TopLeft, "Back", new Vector2(24f, -20f), new Vector2(150f, 60f), () => _leaveMusic());
            _songPlaying = Heading(_musicScreen, 24, -84f);
            _songPlaying.color = UiKit.Gold;

            for (int i = 0; i < GenreButtons; i++)
            {
                int index = i;
                Button button = SmallButton(_musicScreen.transform, Top, "", new Vector2((i % 5 - 2) * 216f, -126f - i / 5 * 66f),
                    new Vector2(208f, 58f), () => ChooseGenre(index));
                _genres[i] = button.GetComponentInChildren<Text>();
                if (i == 0) _firstGenre = button;
            }

            for (int i = 0; i < SongRows; i++)
            {
                int index = i;
                Button button = SmallButton(_musicScreen.transform, Top, "", new Vector2(i % 2 == 0 ? -272f : 272f, -272f - i / 2 * 56f),
                    new Vector2(534f, 50f), () => PlaySong(index));
                _songs[i] = button.GetComponentInChildren<Text>();
            }

            _songsBack = SmallButton(_musicScreen.transform, Top, "<", new Vector2(-588f, -272f), new Vector2(72f, 330f), () => TurnSongPage(-1));
            _songsOn = SmallButton(_musicScreen.transform, Top, ">", new Vector2(588f, -272f), new Vector2(72f, 330f), () => TurnSongPage(1));
            _songPage = _kit.Label(_musicScreen.transform, 22, TextAnchor.MiddleCenter);
            _songPage.color = UiKit.Muted;
            UiKit.Place(_songPage.rectTransform, Bottom, new Vector2(60f, 14f), new Vector2(200f, 72f));

            SmallButton(_musicScreen.transform, Bottom, "-", new Vector2(-494f, 14f), new Vector2(90f, 72f), () => ChangeVolume(-1));
            _volume = _kit.Label(_musicScreen.transform, 26, TextAnchor.MiddleCenter);
            UiKit.Place(_volume.rectTransform, Bottom, new Vector2(-332f, 14f), new Vector2(220f, 72f));
            SmallButton(_musicScreen.transform, Bottom, "+", new Vector2(-170f, 14f), new Vector2(90f, 72f), () => ChangeVolume(1));
            SmallButton(_musicScreen.transform, Bottom, "Next song", new Vector2(389f, 14f), new Vector2(300f, 72f), () => _music.Next());
        }

        private void ChooseGenre(int button)
        {
            _page = 0;
            _music.Genre = button == 0 ? null : _music.Playlist.Genres[button - 1];
            RefreshTown();
        }

        private void PlaySong(int row)
        {
            int index = _page * SongRows + row;
            if (index < _songList.Length) _music.Play(_songList[index]);
        }

        private void ChangeVolume(int change)
        {
            _music.Volume += change;
            RefreshTown();
        }

        private int SongPages => Mathf.Max(1, (_songList.Length + SongRows - 1) / SongRows);

        private void TurnSongPage(int change)
        {
            _page = (_page + change + SongPages) % SongPages;
            RefreshTown();
        }

        private void RefreshMusic()
        {
            Playlist playlist = _music.Playlist;
            _songList = playlist.ChosenSongs.ToArray();
            _songPlaying.text = _music.Volume == 0 ? "Music is off" : playlist.Current == null ? "" : $"Now playing: {playlist.Current.Title}";
            _volume.text = _music.Volume == 0 ? "Off" : $"Volume {_music.Volume * 100 / MusicPlayer.MaxVolume}%";

            for (int i = 0; i < _genres.Length; i++)
            {
                bool isUsed = i <= playlist.Genres.Count;
                _genres[i].transform.parent.gameObject.SetActive(isUsed);
                if (!isUsed) continue;
                string genre = i == 0 ? null : playlist.Genres[i - 1];
                _genres[i].text = genre ?? "All genres";
                _genres[i].color = genre == playlist.Genre ? UiKit.Gold : Color.white;
            }

            for (int i = 0; i < _songs.Length; i++)
            {
                int index = _page * SongRows + i;
                bool isUsed = index < _songList.Length;
                _songs[i].transform.parent.gameObject.SetActive(isUsed);
                if (!isUsed) continue;
                Playlist.Song song = _songList[index];
                string made = song.Moment == Moment.Boss ? "boss fight" : song.Moment == Moment.Escape ? "escape" : "";
                string note = string.Join(", ", new[] { playlist.Genre == null ? song.Genre : "", made }.Where(t => t != ""));
                _songs[i].text = note == "" ? song.Title : $"{song.Title}  <size=20><color=#ccc7e0>{note}</color></size>";
                _songs[i].color = song == playlist.Current ? UiKit.Gold : Color.white;
            }

            bool hasPages = SongPages > 1;
            _songsBack.gameObject.SetActive(hasPages);
            _songsOn.gameObject.SetActive(hasPages);
            _songPage.text = hasPages ? $"Page {_page + 1} of {SongPages}" : "";
        }
    }
}

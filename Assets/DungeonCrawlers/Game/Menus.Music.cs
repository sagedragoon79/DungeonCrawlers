using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace DungeonCrawlers.Game
{
    // The sound screen: which genres and songs are on, and how loud music and sounds are. The main menu and the pause menu open it.
    public sealed partial class Menus
    {
        private const int SongRows = 12;

        /// <summary>The first one is for all genres.</summary>
        private const int GenreButtons = Playlist.MaxGenres + 1;

        /// <summary>A name to press, and beside it a switch with a tick while it is on.</summary>
        private sealed class Switched
        {
            public GameObject Holder;
            public Text Name;
            public Button Button;
            public Button Switch;
            public Image Tick;
        }

        private readonly Switched[] _genres = new Switched[GenreButtons];
        private readonly Switched[] _songs = new Switched[SongRows];

        /// <summary>The genre whose songs are listed, or null for all songs.</summary>
        private string _listedGenre;
        private GameObject _musicScreen;
        private Text _songPlaying;
        private Text _songPage;
        private Text _volume;
        private Text _soundVolume;
        private Button _songsBack;
        private Button _songsOn;
        private MusicPlayer _music;
        private SoundPlayer _sounds;

        /// <summary>A button makes its click only if it caused no other sound.</summary>
        private int _soundFrame = -1;
        private Playlist.Song[] _songList;
        private Action _leaveMusic;

        public MusicPlayer Music
        {
            set
            {
                _music = value;
                _music.Changed += () =>
                {
                    if (_open == _musicScreen) RefreshMusic();
                };
            }
        }

        public SoundPlayer Sounds
        {
            set
            {
                _sounds = value;
                _kit.Pressed += () =>
                {
                    if (_soundFrame != Time.frameCount) _sounds.Play(SoundKind.Click);
                };
            }
        }

        private void PlaySound(SoundKind kind)
        {
            _sounds.Play(kind);
            _soundFrame = Time.frameCount;
        }

        /// <summary>Opens the sound screen from the main menu.</summary>
        public void ShowMusic() => ShowMusic(ShowMain);

        private void ShowMusic(Action leave)
        {
            _leaveMusic = leave;
            Show(_musicScreen, _genres[0].Button);
        }

        private void BuildMusicScreen()
        {
            _musicScreen = Room("Music screen", "Sound", false);
            BackButton(_musicScreen, () => _leaveMusic());
            AddTipHint(_musicScreen);
            _songPlaying = Heading(_musicScreen, 24, -90f);
            _songPlaying.color = UiKit.Gold;

            for (int i = 0; i < GenreButtons; i++)
            {
                int index = i;
                _genres[i] = AddSwitched(new Vector2((i % 5 - 2) * 216f, -126f - i / 5 * 66f), new Vector2(208f, 58f),
                    () => ListGenre(index), () => SwitchGenre(index), () => TellGenreSwitch(index));
            }

            for (int i = 0; i < SongRows; i++)
            {
                int index = i;
                _songs[i] = AddSwitched(new Vector2(i % 2 == 0 ? -272f : 272f, -272f - i / 2 * 56f), new Vector2(534f, 50f),
                    () => PlaySong(index), () => SwitchSong(index), () => TellSongSwitch(index));
            }

            _songsBack = IconButton(_musicScreen.transform, Top, "Left", new Vector2(-588f, -272f), new Vector2(72f, 330f), () => TurnSongPage(-1));
            _songsOn = IconButton(_musicScreen.transform, Top, "Right", new Vector2(588f, -272f), new Vector2(72f, 330f), () => TurnSongPage(1));
            _songPage = _kit.Label(_musicScreen.transform, 22, TextAnchor.MiddleCenter);
            _songPage.color = UiKit.Muted;
            UiKit.Place(_songPage.rectTransform, Top, new Vector2(588f, -236f), new Vector2(100f, 32f));

            _volume = AddVolume(-369f, change => _music.Volume += change);
            // Far enough apart that a thumb does not hit the wrong one.
            _soundVolume = AddVolume(71f, change => _sounds.Volume += change);
            SmallButton(_musicScreen.transform, Bottom, "Next song", new Vector2(439f, 14f), new Vector2(200f, 72f), () => _music.Next());
        }

        private Switched AddSwitched(Vector2 offset, Vector2 size, Action onName, Action onSwitch, Func<string> tip)
        {
            var holder = new GameObject("Switched", typeof(RectTransform));
            holder.transform.SetParent(_musicScreen.transform, false);
            UiKit.Place((RectTransform)holder.transform, Top, offset, size);
            const float gap = 4f;
            Button box = WithTip(SmallButton(holder.transform, TopLeft, "", Vector2.zero, Vector2.one * size.y, onSwitch), tip);
            // Without a tick, the empty frame still says that there is something to press.
            Image square = _kit.Frame(box.transform, "Square", _kit.Ui.Slot);
            square.raycastTarget = false;
            UiKit.Place(square.rectTransform, Vector2.one * 0.5f, new Vector2(0f, 1f), Vector2.one * 36f);
            Button name = SmallButton(holder.transform, TopRight, "", Vector2.zero, new Vector2(size.x - size.y - gap, size.y), onName);
            return new Switched
            {
                Holder = holder, Button = name, Name = name.GetComponentInChildren<Text>(),
                Switch = box, Tick = _kit.Icon(box.transform, "Check", Vector2.one * 0.5f, new Vector2(0f, 1f))
            };
        }

        /// <returns>The label between a button for less and one for more.</returns>
        private Text AddVolume(float x, Action<int> change)
        {
            AddVolumeButton("Minus", x - 135f, () => change(-1));
            AddVolumeButton("Plus", x + 135f, () => change(1));
            Text label = _kit.Label(_musicScreen.transform, 24, TextAnchor.MiddleCenter);
            UiKit.Place(label.rectTransform, Bottom, new Vector2(x, 14f), new Vector2(190f, 72f));
            return label;
        }

        private void AddVolumeButton(string icon, float x, Action onClick) =>
            IconButton(_musicScreen.transform, Bottom, icon, new Vector2(x, 14f), new Vector2(72f, 72f), () =>
            {
                onClick();
                RefreshTown();
            });

        private string GenreAt(int button) => button == 0 ? null : _music.Playlist.Genres[button - 1];

        private void ListGenre(int button)
        {
            _page = 0;
            _listedGenre = GenreAt(button);
            RefreshTown();
        }

        private void SwitchGenre(int button)
        {
            if (button == 0) _music.SwitchAll();
            else _music.Switch(GenreAt(button));
        }

        private void SwitchSong(int row) => _music.Switch(_songList[_page * SongRows + row]);

        private string TellGenreSwitch(int button)
        {
            Playlist playlist = _music.Playlist;
            string genre = GenreAt(button);
            if (genre == null) return playlist.IsEverythingOn ? "Everything can play. Press to switch all music off." : "Press to switch every genre and every song on.";
            return playlist.IsOn(genre) ? $"{genre} can play. Press to switch the whole genre off." : $"{genre} is off. Press to switch it on.";
        }

        private string TellSongSwitch(int row)
        {
            int index = _page * SongRows + row;
            if (index >= _songList.Length) return "";
            Playlist.Song song = _songList[index];
            return _music.Playlist.IsOn(song) ? $"{song.Title} can play. Press to switch it off." : $"{song.Title} is off. Press to switch it on.";
        }

        private void PlaySong(int row)
        {
            int index = _page * SongRows + row;
            if (index < _songList.Length) _music.Play(_songList[index]);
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
            _songList = (_listedGenre == null ? playlist.Songs : playlist.SongsOf(_listedGenre)).ToArray();
            _songPlaying.text = _music.Volume == 0 ? "Music is off"
                : !playlist.Songs.Any(playlist.IsOn) && playlist.Current == null ? "Every song is switched off"
                : playlist.Current == null ? "" : $"Now playing: {playlist.Current.Title}";
            _volume.text = _music.Volume == 0 ? "Music off" : $"Music {_music.Volume * 100 / MusicPlayer.MaxVolume}%";
            _soundVolume.text = _sounds.Volume == 0 ? "Effects off" : $"Effects {_sounds.Volume * 100 / SoundPlayer.MaxVolume}%";

            for (int i = 0; i < _genres.Length; i++)
            {
                bool isUsed = i <= playlist.Genres.Count;
                _genres[i].Holder.SetActive(isUsed);
                if (!isUsed) continue;
                string genre = GenreAt(i);
                _genres[i].Name.text = genre ?? "All songs";
                ShowTab(_genres[i].Name, genre == _listedGenre);
                ShowSwitch(_genres[i], genre == null ? playlist.IsEverythingOn : playlist.IsOn(genre));
            }

            for (int i = 0; i < _songs.Length; i++)
            {
                int index = _page * SongRows + i;
                bool isUsed = index < _songList.Length;
                _songs[i].Holder.SetActive(isUsed);
                if (!isUsed) continue;
                Playlist.Song song = _songList[index];
                bool isOn = playlist.IsOn(song);
                string made = song.Moment == Moment.Boss ? "boss fight" : song.Moment == Moment.Escape ? "boogie" : "";
                string note = string.Join(", ", new[] { _listedGenre == null ? song.Genre : "", made }.Where(t => t != ""));
                _songs[i].Name.text = note == "" ? song.Title : $"{song.Title}  <size=20><color=#ccc7e0>{note}</color></size>";
                _songs[i].Name.color = song == playlist.Current ? UiKit.Gold : isOn ? Color.white : UiKit.Muted;
                UiKit.Dress(_songs[i].Button, isOn ? _kit.Ui.Button : _kit.Ui.Tab);
                ShowSwitch(_songs[i], isOn);
            }

            bool hasPages = SongPages > 1;
            _songsBack.gameObject.SetActive(hasPages);
            _songsOn.gameObject.SetActive(hasPages);
            _songPage.text = hasPages ? $"{_page + 1} of {SongPages}" : "";
        }

        private void ShowSwitch(Switched switched, bool isOn)
        {
            switched.Tick.enabled = isOn;
            UiKit.Dress(switched.Switch, isOn ? _kit.Ui.Button : _kit.Ui.Tab);
        }
    }
}

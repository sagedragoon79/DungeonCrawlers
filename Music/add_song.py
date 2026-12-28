"""Puts a song into the game: python3 add_song.py song.wav Genre "Title"

Makes every song equally loud, cuts silence off its ends and shrinks it for phones. Then it writes the list of
songs again, so running it without arguments is enough after deleting or renaming one. Needs ffmpeg.
"""
import hashlib
import json
import pathlib
import re
import subprocess
import sys

ROOT = pathlib.Path(__file__).resolve().parent.parent
FOLDER = ROOT / "Assets/DungeonCrawlers/Resources/Music"
LOUDNESS = -16  # LUFS, the usual level for phones
PEAK = -1  # dB, leaves room for what compression adds
SILENCE = "silenceremove=start_periods=1:start_threshold=-60dB"
FADE_SECONDS = 0.5


def ffmpeg(*arguments):
    return subprocess.run(["ffmpeg", "-hide_banner", "-nostats", "-y", *arguments], check=True, capture_output=True, text=True).stderr


def convert(source, target):
    # Silence at the end is silence at the start of the reversed song, and the same goes for the fade.
    trim = f"{SILENCE},areverse,{SILENCE},afade=d={FADE_SECONDS},areverse"
    report = ffmpeg("-i", str(source), "-af", f"{trim},loudnorm=print_format=json", "-f", "null", "-")
    measured = json.loads(re.search(r"\{[^{}]*\}\s*$", report).group())
    # One fixed gain keeps the quiet and loud parts of a song as they were made.
    gain = min(LOUDNESS - float(measured["input_i"]), PEAK - float(measured["input_tp"]))
    target.parent.mkdir(parents=True, exist_ok=True)
    # No tags, because they can hold the prompt or the name of the person who made it.
    ffmpeg("-i", str(source), "-af", f"{trim},volume={gain}dB", "-ar", "44100", "-map_metadata", "-1", "-vn",
           "-c:a", "libvorbis", "-q:a", "5", str(target))


def write_meta(path):
    """Unity needs the same id for a file on every computer."""
    meta = path.with_name(path.name + ".meta")
    if meta.exists():
        return
    guid = hashlib.md5(path.relative_to(ROOT).as_posix().encode()).hexdigest()
    folder = "folderAsset: yes\n" if path.is_dir() else ""
    meta.write_text(f"fileFormatVersion: 2\nguid: {guid}\n{folder}")


def write_list():
    songs = sorted(FOLDER.glob("*/*.ogg"))
    songs_file = FOLDER / "songs.txt"
    songs_file.write_text("".join(f"{song.parent.name}/{song.stem}\n" for song in songs))
    for path in {FOLDER, songs_file, *songs, *(song.parent for song in songs)}:
        write_meta(path)
    print(f"{len(songs)} songs, {sum(song.stat().st_size for song in songs) / 1e6:.1f} MB")


if __name__ == "__main__":
    if len(sys.argv) == 4:
        convert(pathlib.Path(sys.argv[1]), FOLDER / sys.argv[2] / f"{sys.argv[3]}.ogg")
    elif len(sys.argv) != 1:
        sys.exit(__doc__)
    write_list()

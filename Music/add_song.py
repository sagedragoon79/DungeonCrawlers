"""Puts a song into the game: python3 add_song.py song.wav Genre "Title" [Boss or Escape]

The last word makes it the song that this genre plays during boss fights, or while the party escapes.

Keeps only a part that can repeat without a seam, makes every song equally loud and shrinks it for phones. Then
it writes the list of songs again, so running it without arguments is enough after deleting or renaming one.
Needs ffmpeg and NumPy.
"""
import hashlib
import json
import pathlib
import re
import subprocess
import sys

import numpy as np

import loop

ROOT = pathlib.Path(__file__).resolve().parent.parent
FOLDER = ROOT / "Assets/DungeonCrawlers/Resources/Music"
MOMENTS = "Boss", "Escape"
LOUDNESS = -16  # LUFS, the usual level for phones
PEAK = -1  # dB, leaves room for what compression adds
RAW = ["-f", "f32le", "-ar", str(loop.RATE), "-ac", "2"]


def ffmpeg(*arguments, sound=None):
    return subprocess.run(["ffmpeg", "-hide_banner", "-nostats", "-y", *arguments], check=True, capture_output=True, input=sound)


def convert(source, target):
    sound = np.frombuffer(ffmpeg("-i", str(source), *RAW, "-").stdout, np.float32).reshape(-1, 2)
    part, start = loop.cut(sound)
    print(f"{target.stem}: {len(part) / loop.RATE:.1f} seconds from {start:.1f}")
    part = part.astype("<f4").tobytes()

    report = ffmpeg(*RAW, "-i", "-", "-af", "loudnorm=print_format=json", "-f", "null", "-", sound=part).stderr.decode()
    measured = json.loads(re.search(r"\{[^{}]*\}\s*$", report).group())
    # One fixed gain keeps the quiet and loud parts of a song as they were made.
    gain = min(LOUDNESS - float(measured["input_i"]), PEAK - float(measured["input_tp"]))
    target.parent.mkdir(parents=True, exist_ok=True)
    # No tags, because they can hold the prompt or the name of the person who made it.
    ffmpeg(*RAW, "-i", "-", "-af", f"volume={gain}dB", "-map_metadata", "-1", "-c:a", "libvorbis", "-q:a", "5", str(target), sound=part)


def write_meta(path):
    """Unity needs the same id for a file on every computer."""
    meta = path.with_name(path.name + ".meta")
    if meta.exists():
        return
    guid = hashlib.md5(path.relative_to(ROOT).as_posix().encode()).hexdigest()
    folder = "folderAsset: yes\n" if path.is_dir() else ""
    meta.write_text(f"fileFormatVersion: 2\nguid: {guid}\n{folder}")


def write_list():
    songs = sorted(FOLDER.rglob("*.ogg"))
    songs_file = FOLDER / "songs.txt"
    songs_file.write_text("".join(f"{song.relative_to(FOLDER).with_suffix('').as_posix()}\n" for song in songs))
    folders = {folder for song in songs for folder in song.parents if folder.is_relative_to(FOLDER)}
    for path in {songs_file, *songs, *folders}:
        write_meta(path)
    print(f"{len(songs)} songs, {sum(song.stat().st_size for song in songs) / 1e6:.1f} MB")


if __name__ == "__main__":
    if len(sys.argv) == 4 or (len(sys.argv) == 5 and sys.argv[4] in MOMENTS):
        convert(pathlib.Path(sys.argv[1]), FOLDER.joinpath(sys.argv[2], *sys.argv[4:], f"{sys.argv[3]}.ogg"))
    elif len(sys.argv) != 1:
        sys.exit(__doc__)
    write_list()

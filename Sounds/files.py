"""Reads and writes the sound files of the game, for make_sounds.py and add_sound.py."""
import hashlib
import pathlib
import subprocess

import numpy as np
from scipy.signal import butter, sosfilt

ROOT = pathlib.Path(__file__).resolve().parent.parent
FOLDER = ROOT / "Assets/DungeonCrawlers/Resources/Sounds"
KINDS = ROOT / "Assets/DungeonCrawlers/Game/SoundKind.cs"
REPLACED = pathlib.Path(__file__).with_name("replaced.txt")
RATE = 44100
PEAK = 0.8
LOUDNESS = 0.2  # of the loudest twentieth of a second, so that the volumes in SoundTraits.cs can be compared
MOST_DRIVE = 2.5  # how far a sound may be pushed into its limit
SILENCE = 0.001
FADE_SECONDS = 0.02


def replaced():
    """Sounds that are recordings, which make_sounds.py leaves alone."""
    return set(REPLACED.read_text().split()) if REPLACED.exists() else set()


def remember_replaced(name):
    REPLACED.write_text("".join(f"{one}\n" for one in sorted(replaced() | {name})))


def forget_replaced(name):
    if name in replaced():
        REPLACED.write_text("".join(f"{one}\n" for one in sorted(replaced() - {name})))


def load(path):
    raw = subprocess.run(["ffmpeg", "-v", "error", "-i", str(path), "-ac", "1", "-ar", str(RATE), "-f", "f32le", "-"],
                         check=True, capture_output=True).stdout
    return np.frombuffer(raw, np.float32).astype(float)


def level(sound):
    """Cuts silence off the ends and makes every sound equally loud."""
    sound = sosfilt(butter(2, 30, "highpass", fs=RATE, output="sos"), sound)
    sound = sound / np.max(np.abs(sound))
    loud = np.nonzero(np.abs(sound) > SILENCE * 5)[0]
    sound = sound[loud[0]:loud[-1] + 1]
    size = min(int(FADE_SECONDS * RATE), len(sound))
    sound[-size:] *= np.linspace(1, 0, size)

    # Ears hardly hear deep notes, least of all from a phone, so those count for less.
    heard = sosfilt(butter(1, 300, "highpass", fs=RATE, output="sos"), sound)
    window = int(0.05 * RATE)
    power = np.convolve(heard ** 2, np.ones(window) / window)
    gain = LOUDNESS / np.sqrt(power.max())
    # Deep and short sounds would need more than there is room for. Rounding off their peaks makes some.
    gain = min(gain, MOST_DRIVE * PEAK / np.max(np.abs(sound)))
    return PEAK * np.tanh(gain * sound / PEAK)


def save(name, sounds):
    """Replaces all files of a sound. Several take turns in the game."""
    FOLDER.mkdir(parents=True, exist_ok=True)
    wanted = [f"{name} {i + 1}.ogg" if len(sounds) > 1 else f"{name}.ogg" for i in range(len(sounds))]
    for old in [*FOLDER.glob(f"{name}.ogg"), *FOLDER.glob(f"{name} *.ogg")]:
        if old.name not in wanted:
            old.unlink()
            old.with_name(old.name + ".meta").unlink(missing_ok=True)
    for file, sound in zip(wanted, sounds):
        # No tags, because a recording's can hold a prompt or a name. The fixed number keeps files from changing for nothing.
        subprocess.run(["ffmpeg", "-v", "error", "-y", "-f", "f32le", "-ar", str(RATE), "-ac", "1", "-i", "-", "-map_metadata", "-1",
                        "-fflags", "+bitexact", "-flags:a", "+bitexact", "-serial_offset", "1", "-c:a", "libvorbis", "-q:a", "4",
                        str(FOLDER / file)], input=level(np.asarray(sound, float)).astype(np.float32).tobytes(), check=True)


def finish():
    """Unity needs the same id for a file on every computer."""
    sounds = sorted(FOLDER.glob("*.ogg"))
    for path in [FOLDER, *sounds]:
        meta = path.with_name(path.name + ".meta")
        if not meta.exists():
            guid = hashlib.md5(path.relative_to(ROOT).as_posix().encode()).hexdigest()
            folder = "folderAsset: yes\n" if path.is_dir() else ""
            meta.write_text(f"fileFormatVersion: 2\nguid: {guid}\n{folder}")
    print(f"{len(sounds)} files, {sum(sound.stat().st_size for sound in sounds) / 1e6:.2f} MB")

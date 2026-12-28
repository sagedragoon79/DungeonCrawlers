"""Finds a part of a song that can repeat without anyone hearing where it starts over."""
import numpy as np
from numpy.lib.stride_tricks import sliding_window_view

RATE = 44100
STEP = 1024  # samples between two looks at the sound
LOOK = 4096  # samples per look
FINE = 64  # samples between two looks at the rhythm
LONG, SHORT = (38, 62), (25, 36)  # seconds, and short songs get a short loop
SHORT_SONG = 75
FADE = int(0.03 * RATE)


def looks(mono):
    """How strong each pitch range is over time, and how strong each of the twelve notes is."""
    frames = sliding_window_view(mono, LOOK)[::STEP]
    window = np.hanning(LOOK).astype(np.float32)
    spectrum = np.concatenate([np.abs(np.fft.rfft(frames[i:i + 512] * window)) for i in range(0, len(frames), 512)])
    pitch = np.fft.rfftfreq(LOOK, 1 / RATE)
    edges = np.searchsorted(pitch, np.geomspace(50, 12000, 49))
    bands = np.stack([np.log(1e-3 + spectrum[:, a:max(b, a + 1)].mean(1)) for a, b in zip(edges, edges[1:])], 1)
    bands = (bands - bands.mean(0)) / bands.std()

    heard = (pitch > 80) & (pitch < 4000)
    note = np.round(12 * np.log2(pitch[heard] / 440)).astype(int) % 12
    notes = np.stack([(spectrum[:, heard][:, note == i] ** 2).sum(1) for i in range(12)], 1)
    notes /= np.linalg.norm(notes, axis=1, keepdims=True) + 1e-9
    return bands.astype(np.float32), notes.astype(np.float32)


def hits(mono):
    """How suddenly the sound gets louder: drums and plucked strings."""
    level = np.log(1e-4 + np.sqrt((sliding_window_view(mono, 256)[::FINE] ** 2).mean(1)))
    return np.maximum(np.diff(level, prepend=level[0]), 0)


def candidates(bands, notes, lengths):
    """
    The best start for every possible length, the most alike first, as (difference, start, length) in steps.
    A difference of 1 is what two random places in the song have.
    """
    level = bands.mean(1)
    loud = np.where(np.convolve(level, np.ones(40) / 40, "same") > np.median(level) - 1)[0]
    both = np.concatenate([bands, notes * 3], 1)
    around = 2 * RATE // STEP
    first, second = np.random.default_rng(0).integers(0, len(both) - 2 * around, (2, 3000))
    usual = np.median([((both[a:a + 2 * around] - both[b:b + 2 * around]) ** 2).sum(1).mean() for a, b in zip(first, second)])
    found = []
    for length in range(lengths[0] * RATE // STEP, min(lengths[1] * RATE // STEP + 1, len(both) - 2 * around)):
        difference = ((both[:-length] - both[length:]) ** 2).sum(1)
        difference = np.convolve(difference, np.ones(2 * around) / (2 * around), "valid")
        start = np.arange(len(difference)) + around
        # The quiet end of a song stays out.
        fits = (start >= loud[0] + around) & (start + length <= loud[-1] - around)
        if fits.any():
            best = np.where(fits, difference, np.inf).argmin()
            found.append((difference[best] / usual, start[best], length))
    return sorted(found)[:15]


def line_up(rhythm, start, end):
    """Moves the end until the rhythm is the same as at the start, then both to just before a drum hit."""
    near = 2 * RATE // FINE
    a, b = start // FINE, end // FINE
    here = rhythm[a - near:a + near]
    shifts = range(-40, 41)
    alike = [np.dot(here, there) / (np.linalg.norm(here) * np.linalg.norm(there) + 1e-9)
             for there in (rhythm[b - near + k:b + near + k] for k in shifts)]
    shift = shifts[int(np.argmax(alike))]
    second = RATE // FINE
    shared = rhythm[a - second:a + second] * rhythm[b + shift - second:b + shift + second]
    move = (int(shared.argmax()) - second) * FINE - 256
    return max(alike), start + move, end + shift * FINE + move


def cut(sound):
    """Takes stereo samples and returns the part that repeats, with where it starts in seconds."""
    mono = sound.mean(1)
    bands, notes = looks(mono)
    found = candidates(bands, notes, SHORT if len(sound) < SHORT_SONG * RATE else LONG)
    if not found:
        raise SystemExit("The song is too short or too quiet for a loop.")

    rhythm = hits(mono)
    choices = []
    for difference, start, length in found:
        alike, a, b = line_up(rhythm, start * STEP + LOOK // 2, (start + length) * STEP + LOOK // 2)
        choices.append((difference - alike / 2, a, b))
    _, a, b = min(choices)
    loop = sound[a:b].copy()
    # The last moment blends into what comes before the start, so the jump back continues it.
    blend = np.linspace(0, 1, FADE)[:, None]
    loop[-FADE:] = sound[b - FADE:b] * (1 - blend) + sound[a - FADE:a] * blend
    return loop, a / RATE

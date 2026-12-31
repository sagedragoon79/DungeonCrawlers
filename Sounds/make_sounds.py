"""Makes the game's sounds from nothing: python3 make_sounds.py [Name ...]

Without names it makes all of them, except those that add_sound.py replaced with a recording. Every sound is a
function below, named like its entry in SoundKind.cs. One that takes a number is made several times, a little
different each time. Needs numpy, scipy and ffmpeg.
"""
import inspect
import sys

import numpy as np
from scipy.signal import butter, sosfilt

import files

RATE = files.RATE
VARIANTS = 3
rng = np.random.default_rng()


# Building blocks. Frequencies are in Hz, times in seconds.

def clock(seconds):
    return np.arange(int(seconds * RATE)) / RATE


def glide(start, end, seconds, bend=1.0):
    """A frequency that moves from start to end. A bend below 1 hurries at first, above 1 at the end."""
    t = clock(seconds) / seconds
    return start * (end / start) ** (t ** bend)


def tone(frequency, seconds, shape="sine"):
    frequency = np.broadcast_to(frequency, int(seconds * RATE))
    phase = np.cumsum(frequency) / RATE
    if shape == "sine":
        return np.sin(2 * np.pi * phase)
    # Sums of overtones below the limit of hearing, because plain corners would whistle.
    top = max(1, int(min(16000 / frequency.max(), 40)))
    if shape == "saw":
        return sum(np.sin(2 * np.pi * k * phase) / k for k in range(1, top + 1)) * 0.6
    if shape == "square":
        return sum(np.sin(2 * np.pi * k * phase) / k for k in range(1, top + 1, 2)) * 1.1
    return sum((-1) ** (k // 2) * np.sin(2 * np.pi * k * phase) / k ** 2 for k in range(1, top + 1, 2)) * 0.8


def noise(seconds):
    return rng.uniform(-1, 1, int(seconds * RATE))


def cut(sound, low=None, high=None, order=2):
    """Keeps what lies between two frequencies."""
    if low:
        sound = sosfilt(butter(order, low, "highpass", fs=RATE, output="sos"), sound)
    if high:
        sound = sosfilt(butter(order, high, "lowpass", fs=RATE, output="sos"), sound)
    return sound


def wind(start, end, seconds, width=0.5, bend=1.0):
    """Noise around a frequency that moves, for swings, gusts and flames."""
    centre = glide(start, end, seconds, bend)
    source = noise(seconds)
    out = np.zeros(len(source))
    low = band = 0.0
    damping = width * 2
    for i, f in enumerate(2 * np.sin(np.pi * np.minimum(centre, RATE / 7) / RATE)):
        low += f * band
        high = source[i] - low - damping * band
        band += f * high
        out[i] = band
    return out * damping


def fade(seconds, attack=0.003, hold=0.0, curve=5.0):
    """Swells for the attack, holds, then dies away."""
    t = clock(seconds)
    rise = np.minimum(t / max(attack, 1e-4), 1)
    fall = np.exp(-curve * np.maximum(t - attack - hold, 0) / max(seconds - attack - hold, 1e-3))
    return rise * fall


def swell(seconds, peak=0.4):
    """Comes and goes, loudest at this share of the time."""
    t = clock(seconds) / seconds
    return np.where(t < peak, np.sin(np.pi / 2 * t / peak) ** 2, np.cos(np.pi / 2 * (t - peak) / (1 - peak)) ** 2)


def mix(*parts):
    """Adds sounds up. Each is (start, volume, sound)."""
    out = np.zeros(max(int(start * RATE) + len(sound) for start, _, sound in parts))
    for start, volume, sound in parts:
        first = int(start * RATE)
        out[first:first + len(sound)] += volume * sound
    return out


def push(sound, amount):
    """Rounds off the peaks, which makes a sound fatter."""
    return np.tanh(sound * amount) / np.tanh(amount)


def room(sound, seconds=0.5, share=0.25, dark=3500):
    """The echo of a stone hall."""
    tail = cut(noise(seconds), 200, dark) * np.exp(-6 * clock(seconds) / seconds)
    tail /= np.sqrt(np.sum(tail ** 2))
    size = len(sound) + len(tail)
    echo = np.fft.irfft(np.fft.rfft(sound, 2 * size) * np.fft.rfft(tail, 2 * size))[:size]
    return mix((0, 1, sound), (0.012, share * 2, echo))


def bell(frequency, seconds, partials=((1, 1), (2.0, 0.5), (3.01, 0.25), (4.2, 0.12)), curve=5):
    """High partials die first, as they do in metal and glass."""
    return sum(share * tone(frequency * ratio, seconds) * fade(seconds, 0.002, curve=curve * (1 + 0.5 * n))
               for n, (ratio, share) in enumerate(partials))


METAL = ((1, 1), (1.51, 0.7), (2.33, 0.6), (3.17, 0.5), (4.63, 0.4), (6.1, 0.25))
GLASS = ((1, 1), (2.76, 0.5), (5.4, 0.3))


def pluck(frequency, seconds, bright=0.5):
    """A string: a burst of noise that goes round and round."""
    size = int(RATE / frequency)
    ring = cut(noise(size / RATE + 0.01), high=2000 + 9000 * bright)[:size]
    out = np.zeros(int(seconds * RATE))
    for i in range(0, len(out), size):
        part = out[i:i + size]
        part[:] = ring[:len(part)]
        ring = 0.996 * (ring * 0.5 + np.roll(ring, 1) * 0.5)
    return out * fade(seconds, 0.001, curve=3)


def horn(frequency, seconds, bright=1800):
    body = tone(frequency * (1 + 0.004 * np.sin(2 * np.pi * 5 * clock(seconds))), seconds, "saw")
    body += tone(frequency * 1.005, seconds, "saw")
    return cut(body, 80, bright) * swell(seconds, 0.25) ** 0.5 * 0.6


def thump(start, end, seconds, curve=6):
    """A blow. The overtones are what a phone's small speaker can play of it."""
    body = sum(share * tone(glide(start, end, seconds, 0.5) * ratio, seconds) for ratio, share in ((1, 1), (2, 0.4), (3, 0.3), (5, 0.15)))
    return body * fade(seconds, 0.002, curve=curve)


def crackle(seconds, per_second, low=1500, high=8000):
    """Single sparks at random moments."""
    out = np.zeros(int(seconds * RATE))
    for at in rng.uniform(0, seconds, int(seconds * per_second)):
        spark = noise(0.006) * fade(0.006, 0.0003)
        first = int(at * RATE)
        out[first:first + len(spark)] += spark[:len(out) - first] * rng.uniform(0.3, 1)
    return cut(out, low, high)


def chord(notes, seconds, step=0.0, make=bell, **options):
    """Notes in half tones above A4, together or one after another."""
    return mix(*((i * step, 1, make(440 * 2 ** (note / 12), seconds, **options)) for i, note in enumerate(notes)))


# Plain attacks and blows. They repeat all the time, so they are short and have no sharp edges.

def Sweep(n):
    return wind(500 + 120 * n, 1900 + 200 * n, 0.2, 0.35) * swell(0.2, 0.45)


def Arrow(n):
    string = tone(glide(330 + 25 * n, 150, 0.07), 0.07, "triangle") * fade(0.07)
    return mix((0, 0.8, string), (0.01, 0.7, wind(2600, 900, 0.14, 0.4) * fade(0.14, 0.01)))


def Throw(n):
    return mix((0, 1, wind(1500 + 200 * n, 3600, 0.13, 0.3) * swell(0.13, 0.35)),
               (0.01, 0.12, bell(2100 + 150 * n, 0.12, METAL)))


def FireShot(n):
    return mix((0, 1, wind(500 + 80 * n, 1500, 0.26, 0.6, 0.6) * fade(0.26, 0.02)), (0, 0.5, thump(220, 90, 0.14)),
               (0.02, 0.4, crackle(0.2, 60)))


def FrostShot(n):
    return mix((0, 0.5, bell(1750 + 130 * n, 0.2, GLASS)), (0, 0.6, wind(3800, 1800, 0.2, 0.5) * fade(0.2, 0.01)))


def ShadowShot(n):
    wobble = 1 + 0.12 * np.sin(2 * np.pi * 26 * clock(0.24))
    return mix((0, 0.8, cut(tone(glide(300 + 20 * n, 95, 0.24) * wobble, 0.24, "saw"), high=1100) * fade(0.24, 0.01)),
               (0, 0.4, wind(700, 300, 0.22) * fade(0.22, 0.02)))


def ArcaneShot(n):
    return mix((0, 0.8, tone(glide(620 + 60 * n, 1250, 0.17), 0.17, "triangle") * fade(0.17, 0.006)),
               (0.03, 0.35, bell(1480 + 90 * n, 0.18, GLASS)))


def Thorns(n):
    creak = tone(glide(150 + 15 * n, 260, 0.16), 0.16, "saw") * (0.5 + 0.5 * np.sin(2 * np.pi * 45 * clock(0.16)))
    return mix((0, 0.5, cut(creak, 200, 1500) * fade(0.16, 0.02)), (0, 0.8, crackle(0.18, 90, 900, 4500)))


def Pulse(n):
    return chord([-5, 2], 0.32, partials=((1, 1), (2, 0.25))) * fade(0.32, 0.03, curve=4)


def Zap(n):
    buzz = np.sign(tone(95 + 12 * n, 0.15)) * noise(0.15)
    return mix((0, 0.8, cut(buzz, 900, 7000) * fade(0.15, 0.001)), (0, 0.5, tone(glide(2600, 500, 0.08), 0.08, "square") * fade(0.08)))


def Note(n):
    return pluck(440 * 2 ** ([0, 4, 7][n] / 12), 0.4, 0.5)


def Blast(n):
    return mix((0, 0.8, thump(180 + 15 * n, 60, 0.2)), (0, 1.2, wind(1700 + 200 * n, 450, 0.26, 0.7, 0.5) * fade(0.26, 0.004)))


def Hit(n):
    return mix((0, 1, thump(230 + 30 * n, 95, 0.08)), (0, 1.2, cut(noise(0.05), 500, 3200) * fade(0.05, 0.001)))


def Crit(n):
    return mix((0, 0.9, thump(300, 80, 0.13)), (0, 0.7, cut(noise(0.07), 900, 6000) * fade(0.07, 0.001)),
               (0.005, 0.3, bell(1250 + 160 * n, 0.2, METAL)))


def Death(n):
    parts = [(0, 0.6, thump(190, 70, 0.1))]
    for i in range(4):
        parts.append((0.02 + i * 0.028, 1.3 - 0.2 * i, cut(noise(0.03), 700 + 250 * ((i * 2 + n) % 4), 3600) * fade(0.03, 0.001)))
    return mix(*parts)


def Shatter(n):
    parts = [(0, 0.6, cut(noise(0.08), 2500, 9000) * fade(0.08, 0.001))]
    parts += [(rng.uniform(0, 0.14), rng.uniform(0.15, 0.4), bell(rng.uniform(1900, 4800), 0.22, GLASS)) for _ in range(8)]
    return mix(*parts)


def Gem():
    return bell(880, 0.14, ((1, 1), (2, 0.35), (3, 0.1)))


# Abilities and team techniques.

def Fire(n):
    return room(mix((0, 1, push(thump(150, 42, 0.45), 2)), (0, 1.6, wind(1500 + 300 * n, 420, 0.6, 0.8, 0.5) * fade(0.6, 0.01, 0.1)),
                    (0.05, 1, crackle(0.5, 80))), share=0.12)


def Frost(n):
    ice = [(rng.uniform(0.02, 0.3), rng.uniform(0.1, 0.25), bell(rng.uniform(1500, 4200), 0.35, GLASS)) for _ in range(12)]
    return room(mix((0, 0.8, wind(4200, 900, 0.55, 0.6) * fade(0.55, 0.02)), (0, 0.5, thump(170, 70, 0.2)), *ice), share=0.12)


def Thunder(n):
    crack = cut(noise(0.12), 700, 9000) * fade(0.12, 0.0005)
    rumble = cut(noise(0.9), 35, 240) * fade(0.9, 0.02, curve=4) * (0.7 + 0.3 * np.sin(2 * np.pi * (9 + n) * clock(0.9)))
    return mix((0, 1, push(crack, 2)), (0.035 + 0.01 * n, 0.6, crack), (0.02, 3.5, rumble))


def Holy():
    return room(mix((0, 0.5, chord([3, 7, 10, 15], 0.8, 0.02)), (0, 0.4, wind(1400, 4500, 0.35, 0.6) * swell(0.35, 0.3)),
                    (0, 0.5, thump(200, 90, 0.2))), 0.7, 0.2)


def Nature(n):
    creak = cut(tone(glide(85, 190 + 20 * n, 0.4), 0.4, "saw") * (0.55 + 0.45 * np.sin(2 * np.pi * 27 * clock(0.4))), 120, 1300)
    return mix((0, 0.6, creak * swell(0.4, 0.3)), (0, 0.9, crackle(0.45, 130, 700, 4000)), (0, 0.6, thump(140, 60, 0.2)))


def Shadow(n):
    voice = sum(tone(glide(f, f * 0.6, 0.55), 0.55, "saw") for f in (110 + 6 * n, 116.5, 155))
    return room(mix((0, 0.5, cut(voice, 60, 800) * swell(0.55, 0.2)), (0, 0.6, wind(300, 1400, 0.45, 0.4) * swell(0.45, 0.7))), share=0.15)


def Arcane(n):
    return room(mix((0, 0.5, chord([0, 7, 14, 19], 0.35, 0.035, make=lambda f, s: tone(f, s, "triangle") * fade(s, 0.004))),
                    (0, 0.7, thump(260, 85, 0.25)), (0, 0.4, wind(900, 3800, 0.3) * swell(0.3, 0.3))), share=0.15)


def Slam(n):
    return mix((0, 1.2, push(thump(120 - 8 * n, 34, 0.45, 5), 2.2)), (0, 1.6, cut(noise(0.25), 250, 1800) * fade(0.25, 0.001)),
               (0.06, 1.2, crackle(0.35, 90, 300, 2500)))


def Blades(n):
    return mix(*((i * 0.055, 0.8, wind(1100 + 250 * i, 4200, 0.11, 0.3) * swell(0.11, 0.4)) for i in range(3)),
               (0.1, 0.25, bell(1750 + 140 * n, 0.3, METAL)))


def ArrowRain(n):
    parts = []
    for i in range(6):
        at = i * 0.045 + rng.uniform(0, 0.02)
        parts += [(at, 0.5, wind(3200, 1300, 0.12, 0.3) * swell(0.12, 0.6)), (at + 0.1, 0.5, thump(260 + 30 * (i % 3), 110, 0.06))]
    return mix(*parts)


def Falling(n):
    return mix((0, 0.5, wind(3600, 700, 0.3, 0.25) * clock(0.3) / 0.3), (0.27, 1.1, push(thump(140, 40, 0.4), 2)),
               (0.27, 1.4, wind(1500, 400, 0.4, 0.8) * fade(0.4, 0.002)))


def Smoke():
    return mix((0, 0.8, thump(240, 70, 0.12)), (0, 0.8, wind(2200, 500, 0.5, 0.8, 0.5) * fade(0.5, 0.01)))


def Bones(n):
    parts = [(0, 0.7, thump(160, 55, 0.2))]
    for i in range(9):
        f = rng.uniform(600, 1500)
        parts.append((0.02 + i * 0.035 + rng.uniform(0, 0.015), 0.5 - 0.03 * i, tone(f, 0.04, "triangle") * fade(0.04, 0.0005)))
    return mix(*parts)


def Music():
    return room(chord([-12, -5, 0, 4, 7], 0.8, 0.045, make=pluck), 0.5, 0.15)


def Heal():
    return room(chord([3, 7, 10, 15], 0.45, 0.06, partials=((1, 1), (2, 0.2))) * 0.6, 0.5, 0.2)


def Shield():
    return room(mix((0, 0.6, bell(410, 0.6, METAL)), (0, 0.8, thump(220, 90, 0.15)), (0, 0.4, cut(noise(0.03), 1500) * fade(0.03, 0.0005))), 0.4, 0.15)


def growl(pitch, seconds, rough=33):
    """A throat: a buzz through two hollows, torn by a flutter."""
    frequency = pitch * (1 + 0.25 * swell(seconds, 0.3)) * (1 + 0.03 * cut(noise(seconds), high=60) * 8)
    voice = tone(frequency, seconds, "saw") * (0.6 + 0.4 * np.sin(2 * np.pi * rough * clock(seconds)))
    voice += 0.5 * cut(noise(seconds), high=2500)
    return push(cut(voice, 250, 700) + 0.6 * cut(voice, 900, 1500) + 0.8 * cut(voice, high=220), 2) * swell(seconds, 0.25)


def Roar():
    return room(growl(95, 0.65), share=0.12)


def Horn():
    return room(mix((0, 0.8, horn(220, 0.22)), (0.17, 1, horn(330, 0.6))), 0.6, 0.2)


def Clock():
    ticks = [(i * 0.11, 0.9 - 0.18 * i, bell(1500 if i % 2 else 1150, 0.1, METAL)) for i in range(5)]
    return room(mix(*ticks, (0, 0.6, tone(glide(700, 60, 0.7), 0.7) * fade(0.7, 0.01, curve=3))), share=0.2)


# The party.

def Hurt(n):
    return mix((0, 1, thump(320 - 20 * n, 110, 0.13)), (0, 0.7, cut(tone(glide(420, 200, 0.12), 0.12, "saw"), high=1800) * fade(0.12)),
               (0, 0.4, cut(noise(0.05), 400, 2500) * fade(0.05)))


def Fallen():
    notes = mix(*((i * 0.14, 1, cut(tone(f, 0.4, "saw"), high=1300) * fade(0.4, 0.01)) for i, f in enumerate((392, 311, 233))))
    return room(mix((0, 1, notes), (0.28, 1, thump(110, 38, 0.5))), 0.7, 0.2)


def Revived():
    return room(mix((0, 0.6, chord([-2, 3, 7, 10, 15], 0.5, 0.07)), (0, 0.4, wind(600, 3500, 0.5) * swell(0.5, 0.7))), 0.7, 0.2)


def LevelUp():
    lead = chord([-2, 2, 5, 10], 0.35, 0.075, make=lambda f, s: tone(f, s, "square") * fade(s, 0.004) * 0.5)
    return room(mix((0, 0.7, lead), (0.225, 0.5, chord([10, 14, 17], 0.7))), 0.6, 0.18)


# Bosses. Warnings are unlike anything else: two rising notes in a rough voice.

def Scoot():
    """A quick rush of air that climbs, over four light steps."""
    air = wind(500, 3200, 0.45, 0.6) * swell(0.45, 0.3)
    steps = [(i * 0.07, 0.5, cut(noise(0.05), 300, 1800) * fade(0.05)) for i in range(4)]
    return mix((0, 0.9, air), (0, 0.3, tone(glide(260, 620, 0.22), 0.22) * fade(0.22)), *steps)


def BossArrives():
    drum = push(thump(85, 30, 0.7, 4), 2)
    low = mix(*((0, 0.5, horn(f, 1.5, 900)) for f in (73.4, 77.8, 110)))
    return room(mix((0, 1, drum), (0.45, 1, drum), (0.1, 1, low), (0.5, 0.8, growl(60, 1.1, 24))), 1.0, 0.25)


def BossWarns():
    def call(f):
        return cut(tone(f, 0.13, "saw") + tone(f * 1.414, 0.13, "saw"), 250, 4500) * fade(0.13, 0.004, 0.08, 4)
    return mix((0, 0.8, call(330)), (0.14, 1, call(466)), (0, 0.6, thump(120, 60, 0.25)))


def FloorWarns():
    shake = cut(noise(0.65), 40, 320) * (0.6 + 0.4 * np.sin(2 * np.pi * 17 * clock(0.65))) * swell(0.65, 0.6)
    crack = [(i * 0.13, 0.5 + 0.12 * i, cut(noise(0.05), 600, 3500) * fade(0.05, 0.0005)) for i in range(4)]
    return mix((0, 3, shake), *crack, (0, 0.5, tone(glide(230, 520, 0.6), 0.6, "triangle") * swell(0.6, 0.85)))


def ScytheWarns():
    scrape = cut(noise(0.55), 2200, 7000) * (0.6 + 0.4 * np.sin(2 * np.pi * glide(20, 60, 0.55) * clock(0.55))) * swell(0.55, 0.85)
    return room(mix((0, 0.7, scrape), (0, 0.7, tone(glide(480, 1150, 0.55), 0.55, "saw") * swell(0.55, 0.9) * 0.5),
                    (0.45, 0.5, bell(1300, 0.5, METAL))), 0.5, 0.2)


def BossCharges():
    steps = [(i * 0.09, 0.7, push(thump(110, 45, 0.12), 2)) for i in range(5)]
    return mix(*steps, (0, 0.8, wind(300, 1300, 0.55, 0.6) * swell(0.55, 0.5)), (0, 0.6, growl(85, 0.45)))


def BossShoots(n):
    return mix((0, 0.8, cut(tone(glide(520 + 30 * n, 160, 0.2), 0.2, "square"), high=2200) * fade(0.2)),
               (0, 0.6, wind(1800, 600, 0.2) * fade(0.2, 0.005)))


def BossRages():
    return room(mix((0, 1, growl(70, 1.0, 28)), (0, 0.6, thump(90, 32, 0.6))), 0.8, 0.2)


def BossDazed():
    birds = [(0.12 + i * 0.1, 0.35, tone(glide(1500, 2100, 0.07), 0.07) * swell(0.07)) for i in range(5)]
    return mix((0, 1.1, push(thump(130, 36, 0.4), 2)), (0, 0.8, cut(noise(0.15), 200, 2500) * fade(0.15, 0.001)), *birds)


def BossVanishes():
    return room(mix((0, 0.7, wind(300, 2600, 0.4, 0.4) * swell(0.4, 0.75)), (0, 0.5, tone(glide(700, 90, 0.4), 0.4, "triangle") * fade(0.4, 0.02))), share=0.2)


def BossFalls():
    blast = push(thump(110, 28, 1.0, 4), 2.5)
    debris = cut(noise(1.4), 50, 900) * fade(1.4, 0.05, 0.2, 4)
    return room(mix((0, 1, blast), (0.18, 0.8, blast), (0.1, 1, debris), (0.2, 0.5, crackle(1.2, 60, 300, 3000)),
                    (0.35, 0.45, chord([-9, -2, 3, 7], 1.1, 0.05))), 0.9, 0.2)


def Shriek(n):
    """A bat's scream: two voices that beat against each other and slide down."""
    top = 2300 + 160 * n
    voice = tone(glide(top, top * 0.62, 0.5, 1.6), 0.5, "saw") + tone(glide(top * 1.06, top * 0.6, 0.5, 1.6), 0.5, "saw")
    rough = voice * (0.65 + 0.35 * np.sin(2 * np.pi * 47 * clock(0.5)))
    return room(mix((0, 0.45, cut(rough, 700, 6500) * fade(0.5, 0.01, 0.2, 3)), (0, 0.5, wind(3800, 1500, 0.45) * fade(0.45, 0.01)), (0, 0.6, thump(150, 60, 0.2))), 0.5, 0.2)


def Inhale():
    """Air that is drawn in, faster and higher all the time."""
    pull = wind(180, 1500, 1.5, 0.5, 1.5) * swell(1.5, 0.9)
    throat = growl(62, 1.5, 19) * swell(1.5, 0.85)
    return mix((0, 1.1, pull), (0, 0.7, throat), (0, 0.45, tone(glide(140, 420, 1.5, 1.6), 1.5, "triangle") * swell(1.5, 0.9)))


def Bite():
    snap = [(at, 0.9, cut(noise(0.05), 900, 5000) * fade(0.05, 0.0005)) for at in (0, 0.035)]
    return mix(*snap, (0, 1, push(thump(150, 42, 0.3), 2)), (0.08, 0.5, cut(noise(0.25), 150, 900) * fade(0.25, 0.01)))


def WardenArrives():
    toll = bell(98, 1.8, ((1, 1), (2.02, 0.8), (2.4, 0.6), (3.0, 0.5), (4.1, 0.3), (5.4, 0.2)), 3)
    return room(mix((0, 1, toll), (0.75, 0.9, toll), (0.2, 0.5, wind(500, 180, 1.8, 0.3) * swell(1.8))), 1.0, 0.25)


def Scythe():
    return mix((0, 1.1, wind(500, 3400, 0.28, 0.25) * swell(0.28, 0.6)), (0.12, 0.45, bell(880, 0.5, METAL)), (0.15, 0.9, thump(130, 45, 0.3)))


def Eruption(n):
    return mix((0, 1.1, push(thump(130 - 10 * n, 38, 0.35), 2.2)), (0, 1.6, cut(noise(0.3), 300, 2400) * fade(0.3, 0.002)),
               (0.05, 1, crackle(0.25, 80, 400, 3000)))


def Hatch():
    squeal = tone(glide(900, 1700, 0.2) * (1 + 0.08 * np.sin(2 * np.pi * 38 * clock(0.2))), 0.2, "triangle") * swell(0.2)
    return mix((0, 0.9, crackle(0.15, 120, 700, 5000)), (0, 0.6, thump(260, 100, 0.08)), (0.1, 0.5, squeal))


# The dungeon.

def Discovery():
    return room(chord([3, 10], 0.45, 0.1, partials=((1, 1), (2, 0.3), (3, 0.1))) * 0.7, 0.5, 0.2)


def coin(f):
    return bell(f, 0.22, ((1, 1), (1.48, 0.6), (2.7, 0.35)))


def Coins(n):
    return mix(*((i * 0.045 + rng.uniform(0, 0.015), 0.6, coin(rng.uniform(2100, 3300))) for i in range(5)))


def Chest():
    creak = cut(tone(glide(120, 230, 0.35) * (1 + 0.05 * cut(noise(0.35), high=40) * 8), 0.35, "saw"), 300, 1800) * swell(0.35)
    return room(mix((0, 0.6, thump(230, 90, 0.09)), (0.03, 0.4, creak), (0.33, 0.6, chord([-2, 3, 7, 10, 15], 0.6, 0.06)),
                    *((0.45 + i * 0.05, 0.25, coin(rng.uniform(2100, 3300))) for i in range(6))), 0.6, 0.18)


def Pickup():
    return chord([3, 7, 10], 0.22, 0.05, make=lambda f, s: tone(f, s, "triangle") * fade(s, 0.004))


def Item():
    return mix((0, 0.6, bell(620, 0.3, METAL)), (0, 0.6, thump(240, 110, 0.07)), (0.09, 0.4, bell(820, 0.3, METAL)))


def RareItem():
    return room(mix((0, 0.8, chord([-2, 5, 10, 14, 17, 22], 0.9, 0.055)), (0, 0.4, wind(2000, 6000, 0.7, 0.4) * swell(0.7, 0.5))), 0.8, 0.22)


def Key():
    return mix(*((i * 0.07, 0.6, bell(f, 0.25, METAL)) for i, f in enumerate((1500, 1900, 1700))), (0.24, 0.5, chord([10, 15], 0.4, 0.08)))


def Door():
    grind = cut(noise(0.6), 90, 900) * (0.6 + 0.4 * np.sin(2 * np.pi * 21 * clock(0.6))) * swell(0.6, 0.5)
    return room(mix((0, 0.8, cut(noise(0.04), 800, 4000) * fade(0.04, 0.0005)), (0.05, 1.8, grind), (0.55, 1, thump(120, 45, 0.3))), 0.5, 0.2)


def Gate():
    chain = [(i * 0.045, 0.4, bell(rng.uniform(700, 1100), 0.09, METAL)) for i in range(7)]
    return room(mix(*chain, (0.32, 1, push(thump(140, 45, 0.35), 2)), (0.32, 0.6, bell(260, 0.6, METAL))), 0.5, 0.18)


def Smash(n):
    return mix((0, 1, push(thump(170, 50, 0.25), 2)), (0, 1.6, cut(noise(0.16), 400, 3500) * fade(0.16, 0.001)),
               (0.05, 1.2, crackle(0.3, 80, 500, 3500)))


def Trap():
    return mix((0, 0.7, bell(1050, 0.18, METAL)), (0.01, 0.8, cut(noise(0.04), 1200, 7000) * fade(0.04, 0.0005)), (0.03, 0.8, thump(190, 75, 0.14)))


def Disarm():
    return mix(*((at, 0.8, cut(noise(0.02), 1500, 6000) * fade(0.02, 0.0005) + 0.4 * tone(f, 0.02)) for at, f in ((0, 900), (0.09, 1200))),
               (0.17, 0.4, chord([5, 10], 0.3, 0.06)))


def Prayer():
    choir = sum(tone(440 * 2 ** (note / 12) * (1 + 0.005 * np.sin(2 * np.pi * (4.5 + i * 0.4) * clock(1.3))), 1.3, "triangle")
                for i, note in enumerate((-14, -7, -2, 2, 5)))
    return room(mix((0, 0.25, choir * swell(1.3, 0.35)), (0.1, 0.4, chord([10, 14, 17], 0.9, 0.09))), 0.9, 0.25)


def Curse():
    voices = sum(tone(glide(f, f * 0.8, 1.0), 1.0, "saw") for f in (98, 103.8, 138.6, 147))
    return room(mix((0, 0.35, cut(voices, 60, 900) * swell(1.0, 0.3)), (0, 0.6, bell(147, 1.1, METAL, 4))), 0.8, 0.2)


def Water():
    drops = [(i * 0.05 + rng.uniform(0, 0.03), 0.5, tone(glide(f, f * 1.9, 0.09, 1.5), 0.09) * swell(0.09, 0.2))
             for i, f in enumerate(rng.uniform(420, 1000, 10))]
    return room(mix(*drops, (0, 0.4, wind(900, 2200, 0.6, 0.6) * swell(0.6, 0.4))), 0.6, 0.2)


def Goblin():
    laugh = []
    for i, f in enumerate((620, 760, 690, 610, 540)):
        note = tone(glide(f, f * 0.75, 0.085), 0.085, "saw")
        laugh.append((i * 0.105, 1, (cut(note, 700, 1500) + 0.5 * cut(note, 2000, 3200)) * swell(0.085, 0.3)))
    return mix(*laugh)


def Soul():
    vibrato = 1 + 0.02 * np.sin(2 * np.pi * 7 * clock(0.5))
    return room(mix((0, 0.6, tone(glide(520, 880, 0.5) * vibrato, 0.5) * swell(0.5, 0.5)), (0, 0.3, wind(900, 1800, 0.5, 0.2) * swell(0.5))), 0.7, 0.3)


def Torch():
    return mix((0, 0.9, wind(350, 1300, 0.5, 0.7) * fade(0.5, 0.05)), (0.05, 0.6, crackle(0.5, 70)))


def Alarm():
    return room(mix((0, 0.7, horn(147, 0.6, 1100)), (0.3, 0.8, horn(139, 0.8, 1100)), (0, 0.7, thump(80, 35, 0.5))), 0.8, 0.22)


def Rune():
    return mix((0, 0.5, chord([5, 12], 0.35, 0.03, partials=GLASS)), (0, 0.4, thump(300, 140, 0.1)))


# Menus.

def Click():
    return mix((0, 0.8, tone(glide(720, 480, 0.035), 0.035, "triangle") * fade(0.035, 0.001)), (0, 0.2, cut(noise(0.01), 2000) * fade(0.01, 0.0005)))


def Choose():
    return room(chord([-2, 5, 10], 0.35, 0.05, partials=((1, 1), (2, 0.35), (3, 0.12))) * 0.7, 0.4, 0.15)


def Buy():
    return mix(*((i * 0.05, 0.6, coin(f)) for i, f in enumerate((2300, 2900, 2600))), (0.13, 0.6, thump(200, 100, 0.08)), (0.15, 0.35, coin(3400)))


def chime(note):
    """A singing stone: a bell with a hum below it, so a small speaker still tells the five apart."""
    pitch = 440 * 2 ** (note / 12)
    return room(mix((0, 0.9, bell(pitch, 1.0, curve=4)), (0, 0.35, tone(pitch / 2, 0.7, "triangle") * fade(0.7, 0.01)), (0, 0.2, bell(pitch * 2, 0.5, GLASS))), 0.7, 0.2)


def Chime1():
    return chime(-5)


def Chime2():
    return chime(0)


def Chime3():
    return chime(3)


def Chime4():
    return chime(7)


def Chime5():
    return chime(12)


def Solved():
    """The five stones run upwards into a chord, while something heavy rises from the floor."""
    run = [(i * 0.08, 0.5, bell(440 * 2 ** (note / 12), 0.8)) for i, note in enumerate((-5, 0, 3, 7, 12))]
    return room(mix(*run, (0.42, 0.7, chord([0, 7, 12, 16, 19], 1.2, 0.03)), (0.4, 0.6, thump(110, 45, 0.4))), 1.0, 0.22)


def Technique():
    brass = mix(*((at, 0.7, horn(440 * 2 ** (note / 12), length, 2600)) for at, note, length in ((0, -14, 0.2), (0.14, -7, 0.2), (0.28, -2, 0.9), (0.28, 2, 0.9))))
    return room(mix((0, 0.9, brass), (0.28, 0.5, chord([10, 14, 17, 22], 0.9, 0.04)), (0.28, 0.7, thump(120, 45, 0.4))), 0.8, 0.2)


def Victory():
    tune = ((0, 0.16, (-14, -2)), (0.15, 0.16, (-14, -2)), (0.3, 0.16, (-14, -2)), (0.45, 0.4, (-10, 2)), (0.8, 0.25, (-12, 0)), (1.0, 1.3, (-9, -2, 3, 7)))
    brass = [(at, 0.5, horn(440 * 2 ** (note / 12), length, 2400)) for at, length, notes in tune for note in notes]
    return room(mix(*brass, (1.0, 0.4, chord([15, 19, 22], 1.0, 0.05)), (1.0, 0.8, thump(110, 40, 0.5))), 1.0, 0.22)


def Defeat():
    tune = ((0, 0.45, (-9, -14)), (0.4, 0.45, (-10, -14)), (0.8, 1.6, (-14, -21, -18)))
    brass = [(at, 0.5, horn(440 * 2 ** (note / 12), length, 900)) for at, length, notes in tune for note in notes]
    return room(mix(*brass, (0.8, 0.8, thump(80, 30, 0.8))), 1.1, 0.25)


RECIPES = {name: made for name, made in list(globals().items()) if name[0].isupper() and inspect.isfunction(made)}

if __name__ == "__main__":
    unknown = set(sys.argv[1:]) - set(RECIPES)
    if unknown:
        sys.exit(f"There is no recipe for {', '.join(sorted(unknown))}.")
    replaced = files.replaced()
    for name in sys.argv[1:] or [name for name in RECIPES if name not in replaced]:
        recipe = RECIPES[name]
        rounds = [(n,) for n in range(VARIANTS)] if inspect.signature(recipe).parameters else [()]
        sounds = []
        for turn in rounds:
            # Chance starts from the same place each time, so a sound only changes when its recipe does.
            rng = np.random.default_rng([ord(letter) for letter in name] + [len(sounds)])
            sounds.append(recipe(*turn))
        files.save(name, sounds)
        files.forget_replaced(name)
    files.finish()

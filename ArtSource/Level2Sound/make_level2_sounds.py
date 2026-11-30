"""Cuts and builds the one-off sounds of level 2, the dormitory, from the CC0 recordings in Sources.

Clips are cut like ArtSource/Level1Sound: a source, a rough start and a length; the clip starts 10 ms
before the loudness first reaches a quarter of its peak after that start, then it is filtered, faded and
leveled so its loudest 50 ms sits at the sound's level. Some sounds are layers of such cuts, each placed
at its own offset in seconds and leveled on its own first, so a quiet layer stays quiet next to a loud one;
a rate below 1 slows a layer down, lower and heavier.

- DormEntranceDoor: the dormitory's front door pushed open after the lock pick, its latch knocking and an
  old wooden creak. The lock pick itself is Level1_LockPick, reused.
- StairsUp, StairsDown: steps in a stairwell under the black screen, given a longer stairwell tail.
- Room207DoorEnter: Room 207's door opening in the cutscene into the room, a long hinge creak.
- Room207DoorLeave: the same door opened with F to leave, another creak of the same hinge.
- BackDoor: the back door's bolt slid back, the door pushed open, then the wind of the yard behind the
  building rising and settling, made from the game's own DayWind loop so it hands over to it.
- DrawerOpen, DrawerClose: the desk drawer pulled further open and pushed back.
- MapPickUp, MapFlip, MapPutDown: the thin paper of the old work ticket, taken out, turned over, laid down.

The sources are decoded with ffmpeg, so ffmpeg must be on PATH.

Usage: python make_level2_sounds.py <output folder> [preview folder]
With a preview folder, it also writes each sound's clips one after another there for listening.
"""
import pathlib
import subprocess
import sys

import numpy as np
from scipy.io import wavfile
from scipy.ndimage import minimum_filter1d
from scipy.signal import butter, fftconvolve, resample_poly, sosfilt

RATE = 48000
HERE = pathlib.Path(__file__).parent
SOURCES = HERE / "Sources"
DAY_WIND = HERE.parent.parent / "Assets" / "Art Resources" / "Audio" / "DayWind.wav"
HIGHPASS = 60
LOWPASS = 12000
CREST = 14
PEAK_LIMIT = 10 ** (-1 / 20)
PREVIEW_GAP = 0.8

BIG_DOOR = "214307__lazymonk.mp3"
HINGE = "218321__splicesound.mp3"
STAIRWELL = "365412__rutgermuller.mp3"
BOLT = "391794__alexbuk.mp3"
PAPER = "265020__sethlind.mp3"
DRAWER = "552153__quantumriver.mp3"
WIND = "DayWind"


def layer(source, start, length, offset=0.0, level=0.0, rate=1.0, onset=True):
    """One layer: a cut of the source placed offset seconds in, its loudest 50 ms at level dB under the sound's.
    With onset False the cut starts exactly at start, for a quiet slide that the onset search would skip."""
    return (source, start, length, offset, level, rate, onset)


def plain(source, start, length, rate=1.0, onset=True):
    return [layer(source, start, length, rate=rate, onset=onset)]


# Each sound: its clips, each a list of layers, the level of its loudest 50 ms in dBFS, and whether it
# gets the stairwell tail.
SOUNDS = {
    # The door's knock as the latch gives at 7.7 s, its rattle, then the creak at 10 s as it swings.
    "DormEntranceDoor": dict(clips=[[layer(BIG_DOOR, 7.65, 1.2, rate=0.9),
                                     layer(BIG_DOOR, 9.90, 1.4, offset=1.0, level=-4, rate=0.85)]], level=-16),
    # The quieter, farther steps at the start of the recording going up, the nearer ones coming down.
    "StairsUp": dict(clips=[plain(STAIRWELL, 1.75, 7.4)], level=-24, stairwell=True),
    "StairsDown": dict(clips=[plain(STAIRWELL, 10.30, 7.3)], level=-24, stairwell=True),
    # Long creaks of the hinge as the door swings: 16.5 s rising and falling, 6.7 s falling.
    "Room207DoorEnter": dict(clips=[plain(HINGE, 16.50, 2.7, rate=0.9)], level=-22, stairwell=True),
    "Room207DoorLeave": dict(clips=[plain(HINGE, 6.70, 3.0, rate=0.9)], level=-18),
    # The slow slide from 23 s ending in a clunk, a short rising creak of the hinge slowed into a heavier door,
    # then the wind outside.
    "BackDoor": dict(clips=[[layer(BOLT, 22.95, 1.4, rate=0.9, onset=False),
                             layer(HINGE, 22.30, 0.9, offset=1.7, level=-3, rate=0.75),
                             layer(WIND, 20.0, 9.0, offset=2.2, level=-8)]], level=-18),
    "DrawerOpen": dict(clips=[plain(DRAWER, 0.30, 1.2)], level=-24),
    "DrawerClose": dict(clips=[plain(DRAWER, 1.80, 1.6)], level=-22),
    "MapPickUp": dict(clips=[plain(PAPER, 0.35, 0.6)], level=-26),
    "MapFlip": dict(clips=[plain(PAPER, 2.78, 0.4, onset=False), plain(PAPER, 5.15, 0.45), plain(PAPER, 6.85, 0.45)],
                    level=-28),
    "MapPutDown": dict(clips=[plain(PAPER, 12.05, 0.5)], level=-28),
}

# The wind rises over WIND_RISE seconds, holds, then settles back to WIND_SETTLE of its height, where
# DayWind carries on.
WIND_RISE = 1.2
WIND_HOLD = 1.5
WIND_SETTLE = 0.25

STAIRWELL_SECONDS = 1.6
STAIRWELL_WET = 0.3


def load(path):
    raw = subprocess.run(
        ["ffmpeg", "-v", "error", "-i", str(path), "-f", "f32le", "-ac", "1", "-ar", str(RATE), "-"],
        capture_output=True, check=True).stdout
    return np.frombuffer(raw, np.float32).astype(np.float64)


def lowpassed(x, hz):
    return sosfilt(butter(2, hz, "lowpass", fs=RATE, output="sos"), x)


def filtered(x):
    return lowpassed(sosfilt(butter(2, HIGHPASS, "highpass", fs=RATE, output="sos"), x), LOWPASS)


def cut(x, start, length):
    """From 10 ms before the first window at a quarter of the peak after the rough start."""
    window = int(0.01 * RATE)
    begin = int(start * RATE)
    search = x[begin:begin + int((length + 0.3) * RATE)]
    envelope = np.sqrt(np.convolve(search ** 2, np.ones(window) / window, "same"))
    begin += max(0, int(np.argmax(envelope > envelope.max() * 0.25)) - window)
    return x[begin:begin + int(length * RATE)].copy()


def faded(x, tail=0.3, fade_in=0.002):
    fade_in = int(fade_in * RATE)
    x[:fade_in] *= np.linspace(0, 1, fade_in)
    fade_out = max(int(0.02 * RATE), int(len(x) * tail))
    x[-fade_out:] *= np.cos(np.linspace(0, np.pi / 2, fade_out)) ** 2
    return x


def slowed(x, rate):
    """Plays the clip at rate times its speed; below 1 it is longer and lower."""
    if rate == 1:
        return x
    up = 100
    return resample_poly(x, int(round(up / rate)), up)


def tamed(x, level):
    """Pulls peaks down to CREST dB above the level, easing the gain over a few milliseconds."""
    ceiling = 10 ** ((level + CREST) / 20)
    window = int(0.003 * RATE)
    needed = minimum_filter1d(np.minimum(1, ceiling / np.maximum(np.abs(x), 1e-9)), window)
    return x * np.convolve(needed, np.ones(window) / window, "same")


def loudest(x):
    window = int(0.05 * RATE)
    return np.sqrt(np.convolve(x ** 2, np.ones(window) / window, "valid")).max()


def leveled(x, level):
    x = tamed(x * 10 ** (level / 20) / loudest(x), level)
    peak = np.abs(x).max()
    return x * (PEAK_LIMIT / peak) if peak > PEAK_LIMIT else x


def wind(x, start, length):
    """A stretch of the DayWind loop that swells and settles, instead of a cut at an onset."""
    part = x[int(start * RATE):int((start + length) * RATE)].copy()
    t = np.arange(len(part)) / RATE
    rise = np.clip(t / WIND_RISE, 0, 1) ** 2
    settle = WIND_SETTLE + (1 - WIND_SETTLE) * np.exp(-np.maximum(t - WIND_RISE - WIND_HOLD, 0) / 1.5)
    return faded(part * rise * settle, tail=0.35)


def in_stairwell(x):
    """Adds a dark, decaying tail, made from seeded noise so every run gives the same clip."""
    n = int(STAIRWELL_SECONDS * RATE)
    noise = np.random.default_rng(11).standard_normal(n) * np.exp(-6.9 * np.arange(n) / n)
    wet = np.pad(fftconvolve(x, lowpassed(noise, 3000)), (0, 1))
    wet *= np.abs(x).max() / max(np.abs(wet).max(), 1e-9)
    return np.pad(x, (0, n)) + STAIRWELL_WET * wet


def main():
    out = pathlib.Path(sys.argv[1])
    preview = pathlib.Path(sys.argv[2]) if len(sys.argv) > 2 else None
    out.mkdir(parents=True, exist_ok=True)

    decoded = {}

    def source(name):
        if name not in decoded:
            if name == WIND:
                rate, x = wavfile.read(DAY_WIND)
                x = x.astype(np.float64) / 32768
                decoded[name] = filtered(x.mean(axis=1) if x.ndim > 1 else x)
                assert rate == RATE, f"DayWind is {rate} Hz"
            else:
                decoded[name] = filtered(load(SOURCES / name))
        return decoded[name]

    for name, sound in SOUNDS.items():
        clips = []
        for layers in sound["clips"]:
            parts = []
            for file, start, length, offset, level, rate, onset in layers:
                if file == WIND:
                    part = wind(source(file), start, length)
                else:
                    x = source(file)
                    part = cut(x, start, length) if onset else x[int(start * RATE):int((start + length) * RATE)].copy()
                    part = slowed(faded(part, fade_in=0.002 if onset else 0.01), rate)
                parts.append((int(offset * RATE), part * 10 ** (level / 20) / loudest(part)))
            clip = np.zeros(max(at + len(part) for at, part in parts))
            for at, part in parts:
                clip[at:at + len(part)] += part
            if sound.get("stairwell"):
                clip = faded(in_stairwell(faded(clip, tail=0.15, fade_in=0.3)), tail=0.2)
            clips.append(leveled(faded(clip, tail=0.15), sound["level"]))

        for i, clip in enumerate(clips, start=1):
            wavfile.write(out / f"Level2_{name}_{i:02d}.wav", RATE, (clip * 32767).astype(np.int16))
        print(f"{name}: {len(clips)} clips, {max(len(c) for c in clips) / RATE:.2f} s")

        if preview:
            preview.mkdir(parents=True, exist_ok=True)
            gap = np.zeros(int(PREVIEW_GAP * RATE))
            row = np.concatenate([np.concatenate([clip, gap]) for clip in clips])
            wavfile.write(preview / f"Preview_{name}.wav", RATE, (row * 32767).astype(np.int16))


if __name__ == "__main__":
    main()

"""Cuts and builds the one-off sounds of level 1, the factory gate, from the CC0 recordings in Sources.

Simple clips are cut like ArtSource/CameraSound: a source, a rough start and a length; the clip starts
10 ms before the loudness first reaches a quarter of its peak after that start, then it is filtered,
faded and leveled so its loudest 50 ms sits at the sound's level. A few sounds are layers of such cuts,
each placed at its own offset in seconds, and some layers are slowed down (rate below 1), which lowers
their pitch and makes old iron sound heavier:

- LockPick: two scrapes of a hair clip in a lock, then the bolt springing back. Reused for the dormitory.
- GuardhouseDoor: one long creak of an old door, as long as the door's swing.
- ChainCut: the snap of the bolt cutter, the chain falling on concrete, then the padlock landing.
- GateLeft, GateRight: one creak per gate leaf, each a rusty gate squealing over a deep metal groan,
  made from different parts so the two leaves do not sound alike.
- StorageBox: the motorcycle's metal box opening and, after the things are taken out, closing.

The script prints when the bolt springs back and when the chain lands, which the SwingDoor delays in the
scene follow. The sources are decoded with ffmpeg, so ffmpeg must be on PATH.

Usage: python make_level1_sounds.py <output folder> [preview folder]
With a preview folder, it also writes each sound's clips one after another there for listening.
"""
import pathlib
import subprocess
import sys

import numpy as np
from scipy.io import wavfile
from scipy.ndimage import minimum_filter1d
from scipy.signal import butter, resample_poly, sosfilt

RATE = 48000
SOURCES = pathlib.Path(__file__).parent / "Sources"
HIGHPASS = 60
LOWPASS = 12000
CREST = 14
PEAK_LIMIT = 10 ** (-1 / 20)
PREVIEW_GAP = 0.8

CHAIN_FENCE = "345070__metrostock99.mp3"
RUSTY_GATE = "394673__ihitokage.mp3"
METAL_CREAK = "238289__loafdv.mp3"
DOOR = "393800__howardv.mp3"
PICKING = "595660__savreese.mp3"
UNLOCK = "160215__qubodup.mp3"
BOLT_CUTTER = "516591__jameswrowles.mp3"
CHAIN_CONCRETE = "263619__zaneclampett.mp3"
TOOLBOX = "532137__j1987.mp3"
BOOK = "584867__kawgrim.mp3"
BOOK_DROP = "836521__valerie-vivegnis.mp3"
METAL_CHEST = "570484__nox_sound.mp3"


def plain(source, start, length):
    """One layer: (source, rough start, length, offset, gain, rate), offset and length in seconds."""
    return [(source, start, length, 0.0, 1.0, 1.0)]


# Each sound: its clips, each a list of layers, and the level of its loudest 50 ms in dBFS.
SOUNDS = {
    # The chain on the locked gate knocking in the wind, quiet and now and then.
    "ChainRattle": dict(clips=[plain(CHAIN_FENCE, 0.22, 0.9), plain(CHAIN_FENCE, 1.90, 0.65),
                               plain(CHAIN_FENCE, 2.78, 0.9)], level=-24),
    "StorageBox": dict(clips=[[(METAL_CHEST, 0.08, 0.6, 0.0, 1.0, 1.0),
                               (METAL_CHEST, 6.18, 0.6, 1.3, 0.8, 1.0)]], level=-18),
    "LockPick": dict(clips=[[(PICKING, 8.10, 0.95, 0.0, 1.0, 1.0),
                             (UNLOCK, 0.0, 0.8, 0.9, 0.7, 1.0)]], level=-20),
    # The opening creak at 4.8 s; the ones at 6.4 s and 8.2 s end in the door slamming shut.
    "GuardhouseDoor": dict(clips=[[(DOOR, 4.78, 1.1, 0.0, 1.0, 0.8)]], level=-16),
    "LogbookPickUp": dict(clips=[plain(BOOK, 0.74, 1.1)], level=-26),
    "LogbookPutDown": dict(clips=[plain(BOOK_DROP, 1.10, 0.6)], level=-28),
    "BoltCutterPickUp": dict(clips=[plain(TOOLBOX, 8.92, 1.0)], level=-22),
    "ChainCut": dict(clips=[[(BOLT_CUTTER, 0.0, 0.9, 0.0, 1.0, 1.0),
                             (CHAIN_CONCRETE, 4.30, 1.2, 0.3, 0.6, 1.0),
                             (CHAIN_CONCRETE, 8.82, 0.5, 0.6, 0.5, 1.0)]], level=-10),
    "GateLeft": dict(clips=[[(RUSTY_GATE, 4.74, 3.0, 0.0, 1.0, 0.85),
                             (METAL_CREAK, 0.0, 3.1, 0.2, 0.7, 0.85)]], level=-12),
    # The gate rattling as it starts to move, then the same squeal as the left leaf in another order and
    # lower; the shrill squeal after 7.9 s in the recording is left out.
    "GateRight": dict(clips=[[(RUSTY_GATE, 0.76, 0.9, 0.0, 0.5, 0.9),
                              (RUSTY_GATE, 6.45, 1.3, 0.3, 1.0, 0.75),
                              (RUSTY_GATE, 4.80, 1.5, 1.9, 0.9, 0.75),
                              (METAL_CREAK, 0.0, 3.1, 0.1, 0.7, 0.75)]], level=-13),
}


def load(path):
    raw = subprocess.run(
        ["ffmpeg", "-v", "error", "-i", str(path), "-f", "f32le", "-ac", "1", "-ar", str(RATE), "-"],
        capture_output=True, check=True).stdout
    return np.frombuffer(raw, np.float32).astype(np.float64)


def filtered(x):
    x = sosfilt(butter(2, HIGHPASS, "highpass", fs=RATE, output="sos"), x)
    return sosfilt(butter(2, LOWPASS, "lowpass", fs=RATE, output="sos"), x)


def cut(x, start, length):
    """From 10 ms before the first window at a quarter of the peak after the rough start."""
    window = int(0.01 * RATE)
    begin = int(start * RATE)
    search = x[begin:begin + int((length + 0.3) * RATE)]
    envelope = np.sqrt(np.convolve(search ** 2, np.ones(window) / window, "same"))
    begin += max(0, int(np.argmax(envelope > envelope.max() * 0.25)) - window)
    return x[begin:begin + int(length * RATE)].copy()


def faded(x, tail=0.3):
    fade_in = int(0.002 * RATE)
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


def leveled(x, level):
    window = int(0.05 * RATE)
    loudest = np.sqrt(np.convolve(x ** 2, np.ones(window) / window, "valid")).max()
    x = tamed(x * 10 ** (level / 20) / loudest, level)
    peak = np.abs(x).max()
    return x * (PEAK_LIMIT / peak) if peak > PEAK_LIMIT else x


def peak_time(x):
    window = int(0.01 * RATE)
    return np.argmax(np.convolve(x ** 2, np.ones(window), "same")) / RATE


def main():
    out = pathlib.Path(sys.argv[1])
    preview = pathlib.Path(sys.argv[2]) if len(sys.argv) > 2 else None
    out.mkdir(parents=True, exist_ok=True)

    decoded = {}

    def source(name):
        if name not in decoded:
            decoded[name] = filtered(load(SOURCES / name))
        return decoded[name]

    for name, sound in SOUNDS.items():
        clips = []
        for layers in sound["clips"]:
            parts = []
            for file, start, length, offset, gain, rate in layers:
                part = slowed(faded(cut(source(file), start, length)), rate)
                part = gain * part / np.abs(part).max()
                parts.append((int(offset * RATE), part))
                if (name, file) in (("LockPick", UNLOCK), ("ChainCut", BOLT_CUTTER)):
                    print(f"  {name}: {file} peaks at {offset + peak_time(part):.2f} s")
            clip = np.zeros(max(at + len(part) for at, part in parts))
            for at, part in parts:
                clip[at:at + len(part)] += part
            clips.append(leveled(faded(clip, tail=0.15), sound["level"]))

        for i, clip in enumerate(clips, start=1):
            wavfile.write(out / f"Level1_{name}_{i:02d}.wav", RATE, (clip * 32767).astype(np.int16))
        print(f"{name}: {len(clips)} clips, {max(len(c) for c in clips) / RATE:.2f} s")

        if preview:
            preview.mkdir(parents=True, exist_ok=True)
            gap = np.zeros(int(PREVIEW_GAP * RATE))
            row = np.concatenate([np.concatenate([clip, gap]) for clip in clips])
            wavfile.write(preview / f"Preview_{name}.wav", RATE, (row * 32767).astype(np.int16))


if __name__ == "__main__":
    main()

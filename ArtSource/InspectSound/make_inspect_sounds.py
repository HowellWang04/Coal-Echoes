"""Cuts the handling recordings into the pick up and put back clips InspectSoundPlayer plays, one pair per InspectMaterial.

Each clip is picked by hand: a source file, a rough start and a length. The clip starts 10 ms
before the loudness first reaches a quarter of its peak after that rough start. Every clip is
filtered, faded, leveled so its loudest 50 ms sits at its family's target, and has peaks more
than CREST dB above that pulled down, the same treatment as ArtSource/CameraSound.

Paper has no clips here: InspectSoundPlayer uses the UI's PaperSlide and PaperDrop for it.

The sources are decoded with ffmpeg, so ffmpeg must be on PATH.

Usage: python make_inspect_sounds.py <output folder> [preview folder]
With a preview folder, it also writes each family's clips one after another there for listening.
"""
import pathlib
import subprocess
import sys

import numpy as np
from scipy.io import wavfile
from scipy.ndimage import minimum_filter1d
from scipy.signal import butter, sosfilt

RATE = 48000
SOURCES = pathlib.Path(__file__).parent / "Sources"
HIGHPASS = 80
CREST = 14
PEAK_LIMIT = 10 ** (-1 / 20)
PREVIEW_GAP = 0.8

CAN = "738951__Sadiquecat.mp3"        # a WD-40 can picked up from and set down on a small wooden table
FIGURINE = "688725__CheesyKirah.mp3"  # a small metal figurine set down on a wooden desk
PLIERS = "646072__JChau067.mp3"       # pliers turned over in the hand
WRENCH = "198299__klankbeeld.mp3"     # a pipe wrench handled, its jaw rattling
HAMMER = "460467__cupido-1.mp3"       # a hammer put down; the first takes are on a wooden floor

# Clips as (source, rough start in seconds), plus the family's clip length in seconds, level of the
# loudest 50 ms in dBFS and low pass in Hz.
FAMILIES = {
    # The Oil Can: the light lifts of the can off the table, then the fuller knocks of setting it down.
    "Can_PickUp": dict(clips=[(CAN, 1.50), (CAN, 3.40), (CAN, 6.06), (CAN, 8.96)],
                       length=0.4, level=-36, lowpass=7000),
    "Can_PutDown": dict(clips=[(CAN, 2.46), (CAN, 7.36), (CAN, 10.28), (CAN, 20.0)],
                        length=0.45, level=-31, lowpass=7000),
    # The Bolt Cutter: the wrench's jaw rattling in the hand, then the hammer laid on a wooden floor,
    # darkened so the long cutter sounds heavier than the hammer.
    "HeavyMetal_PickUp": dict(clips=[(WRENCH, 0.80), (WRENCH, 3.34), (WRENCH, 4.42), (WRENCH, 11.36)],
                              length=0.35, level=-35, lowpass=6000),
    "HeavyMetal_PutDown": dict(clips=[(HAMMER, 1.56), (HAMMER, 3.56), (HAMMER, 5.36), (HAMMER, 9.68)],
                               length=0.5, level=-30, lowpass=4000),
    # The Lock Pick: the small clicks of pliers in the hand, then the small figurine set on the desk.
    "LightMetal_PickUp": dict(clips=[(PLIERS, 4.44), (PLIERS, 9.08), (PLIERS, 15.64), (PLIERS, 17.88)],
                              length=0.3, level=-38, lowpass=9000),
    "LightMetal_PutDown": dict(clips=[(FIGURINE, 1.32), (FIGURINE, 4.20), (FIGURINE, 5.00), (FIGURINE, 6.32)],
                               length=0.35, level=-34, lowpass=9000),
}


def load(path):
    raw = subprocess.run(
        ["ffmpeg", "-v", "error", "-i", str(path), "-f", "f32le", "-ac", "1", "-ar", str(RATE), "-"],
        capture_output=True, check=True).stdout
    return np.frombuffer(raw, np.float32).astype(np.float64)


def filtered(x, lowpass):
    x = sosfilt(butter(2, HIGHPASS, "highpass", fs=RATE, output="sos"), x)
    return sosfilt(butter(2, lowpass, "lowpass", fs=RATE, output="sos"), x)


def cut(x, start, length):
    """From 10 ms before the first window at a quarter of the peak after the rough start."""
    window = int(0.01 * RATE)
    begin = int(start * RATE)
    search = x[begin:begin + int((length + 0.3) * RATE)]
    envelope = np.sqrt(np.convolve(search ** 2, np.ones(window) / window, "same"))
    begin += max(0, int(np.argmax(envelope > envelope.max() * 0.25)) - window)
    return x[begin:begin + int(length * RATE)].copy()


def faded(x, tail=0.4):
    fade_in = int(0.002 * RATE)
    x[:fade_in] *= np.linspace(0, 1, fade_in)
    fade_out = max(int(0.02 * RATE), int(len(x) * tail))
    x[-fade_out:] *= np.cos(np.linspace(0, np.pi / 2, fade_out)) ** 2
    return x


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


def main():
    out = pathlib.Path(sys.argv[1])
    preview = pathlib.Path(sys.argv[2]) if len(sys.argv) > 2 else None
    out.mkdir(parents=True, exist_ok=True)

    decoded = {}
    for name, family in FAMILIES.items():
        clips = []
        for file, start in family["clips"]:
            if file not in decoded:
                decoded[file] = load(SOURCES / file)
            x = filtered(decoded[file], family["lowpass"])
            clips.append(leveled(faded(cut(x, start, family["length"])), family["level"]))

        for i, clip in enumerate(clips, start=1):
            wavfile.write(out / f"Inspect_{name}_{i:02d}.wav", RATE, (clip * 32767).astype(np.int16))
        print(f"{name}: {len(clips)} clips, {family['length']:.2f} s")

        if preview:
            preview.mkdir(parents=True, exist_ok=True)
            gap = np.zeros(int(PREVIEW_GAP * RATE))
            row = np.concatenate([np.concatenate([clip, gap]) for clip in clips])
            wavfile.write(preview / f"Preview_{name}.wav", RATE, (row * 32767).astype(np.int16))


if __name__ == "__main__":
    main()

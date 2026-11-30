"""Cuts the footstep recordings into clean single steps, one set per ground surface.

A source file can hold one step or a whole walk. Steps are found where the 10 ms loudness
crosses a threshold, each runs until just before the next one or the surface's longest
length, and fades out. A long walk keeps the steps closest to its median loudness, so the
odd stomp or scuff is left out. Every step is leveled so its loudest 50 ms sits at the
surface's target. The sources are decoded with ffmpeg, so ffmpeg must be on PATH.

Usage: python make_footsteps.py <output folder> [preview folder]
With a preview folder, it also writes one walk per surface there for listening.
"""
import pathlib
import subprocess
import sys

import numpy as np
from scipy.io import wavfile
from scipy.signal import butter, sosfilt

RATE = 48000
SOURCES = pathlib.Path(__file__).parent / "Sources"
HIGHPASS = 80
PEAK_LIMIT = 10 ** (-1 / 20)
MIN_STEP_GAP = 0.28
PREVIEW_STEP = 0.35

# Sources, how many steps to keep (None keeps all), low-pass in Hz, longest step in seconds and
# level of the loudest 50 ms in dBFS.
SURFACES = {
    # Dry dirt and gravel: terrain, dirt roads and the sand-buried foothill station.
    "Dirt": dict(files="Sonniss/PMSFX/*.wav", count=16, lowpass=None, length=0.5, level=-20),
    # Deep loose sand on the dunes and yard piles, duller and quieter than the dirt.
    "SoftSand": dict(files="Fantozzi/*.flac", count=None, lowpass=5000, length=0.35, level=-24),
    # Guardhouse, room 207, dormitory, paving and the summit station foundation.
    "Concrete": dict(files="Sonniss/Tovusound/*.wav", count=12, lowpass=None, length=0.3, level=-18),
    # Summit boardwalk.
    "Wood": dict(files="Sonniss/Levan/*.wav", count=None, lowpass=None, length=0.45, level=-16),
}


def load(path):
    raw = subprocess.run(
        ["ffmpeg", "-v", "error", "-i", str(path), "-f", "f32le", "-ac", "1", "-ar", str(RATE), "-"],
        capture_output=True, check=True).stdout
    return np.frombuffer(raw, np.float32).astype(np.float64)


def filtered(x, surface):
    x = sosfilt(butter(2, HIGHPASS, "highpass", fs=RATE, output="sos"), x)
    if surface["lowpass"]:
        x = sosfilt(butter(2, surface["lowpass"], "lowpass", fs=RATE, output="sos"), x)
    return x


def split(x, length):
    """Steps start 10 ms before the loudness crosses 18% of the recording's near-peak level."""
    window = int(0.01 * RATE)
    envelope = np.sqrt(np.convolve(x ** 2, np.ones(window) / window, "same"))
    above = envelope > np.percentile(envelope, 99.5) * 0.18
    onsets, i = [], 0
    while i < len(x):
        if above[i]:
            onsets.append(i)
            i += int(MIN_STEP_GAP * RATE)
        else:
            i += 1

    steps = []
    for k, onset in enumerate(onsets):
        start = max(0, onset - window)
        end = min(len(x), start + int(length * RATE))
        if k + 1 < len(onsets):
            end = min(end, onsets[k + 1] - window)
        if end - start > int(0.08 * RATE):
            steps.append(x[start:end].copy())
    return steps


def typical(steps, count):
    """The steps closest to the median loudness, in recording order."""
    if count is None or len(steps) <= count:
        return steps
    loudness = np.log([np.sqrt(np.mean(s[:int(0.1 * RATE)] ** 2)) for s in steps])
    keep = sorted(np.argsort(np.abs(loudness - np.median(loudness)))[:count])
    return [steps[i] for i in keep]


def faded(x):
    fade_in = int(0.002 * RATE)
    x[:fade_in] *= np.linspace(0, 1, fade_in)
    fade_out = max(int(0.02 * RATE), int(len(x) * 0.3))
    x[-fade_out:] *= np.cos(np.linspace(0, np.pi / 2, fade_out)) ** 2
    return x


def leveled(x, level):
    window = int(0.05 * RATE)
    padded = np.pad(x, (0, max(0, window - len(x))))
    loudest = np.sqrt(np.convolve(padded ** 2, np.ones(window) / window, "valid")).max()
    x = x * 10 ** (level / 20) / loudest
    peak = np.abs(x).max()
    return x * (PEAK_LIMIT / peak) if peak > PEAK_LIMIT else x


def main():
    out = pathlib.Path(sys.argv[1])
    preview = pathlib.Path(sys.argv[2]) if len(sys.argv) > 2 else None
    out.mkdir(parents=True, exist_ok=True)

    for name, surface in SURFACES.items():
        steps = []
        for path in sorted(SOURCES.glob(surface["files"])):
            steps += split(filtered(load(path), surface), surface["length"])
        steps = [leveled(faded(s), surface["level"]) for s in typical(steps, surface["count"])]

        for i, step in enumerate(steps, start=1):
            wavfile.write(out / f"Footstep_{name}_{i:02d}.wav", RATE, (step * 32767).astype(np.int16))
        print(f"{name}: {len(steps)} steps, {min(len(s) for s in steps) / RATE:.2f} to "
              f"{max(len(s) for s in steps) / RATE:.2f} s")

        if preview:
            preview.mkdir(parents=True, exist_ok=True)
            spacing = int(PREVIEW_STEP * RATE)
            walk = np.zeros(spacing * 12 + RATE)
            for k in range(12):
                step = steps[k % len(steps)]
                walk[k * spacing:k * spacing + len(step)] += step
            wavfile.write(preview / f"Walk_{name}.wav", RATE, (np.clip(walk, -1, 1) * 32767).astype(np.int16))


if __name__ == "__main__":
    main()

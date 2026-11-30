"""Cuts the camera, flash and glass recordings into the clips CameraSoundPlayer plays, one set per CameraSound.

Each clip is picked by hand: a source file, a rough start and a length. The clip starts 10 ms
before the loudness first reaches a quarter of its peak after that rough start. Every clip is
filtered, faded, leveled so its loudest 50 ms sits at its family's target, and has peaks more
than CREST dB above that pulled down, the same treatment as ArtSource/UISound.

The echo sound is built rather than cut: EchoReady is the glass ding with a short room tail.

The sources are decoded with ffmpeg, so ffmpeg must be on PATH.

Usage: python make_camera_sounds.py <output folder> [preview folder]
With a preview folder, it also writes each family's clips one after another there for listening.
"""
import pathlib
import subprocess
import sys

import numpy as np
from scipy.io import wavfile
from scipy.ndimage import minimum_filter1d
from scipy.signal import butter, fftconvolve, sosfilt

RATE = 48000
SOURCES = pathlib.Path(__file__).parent / "Sources"
HIGHPASS = 100
LOWPASS = 8000
CREST = 14
PEAK_LIMIT = 10 ** (-1 / 20)
PREVIEW_GAP = 0.8

HANDLING = "Camera/516487__khenshom.mp3"
SHUTTER = "Camera/516486__khenshom.mp3"
SPEEDS = "Camera/516489__khenshom.mp3"
APERTURE = "Camera/516482__khenshom.mp3"
TIMER = "Camera/516483__khenshom.mp3"
FLASH = "Flash/125326__adeluc4.mp3"
GLASS = "Glass/193823__jhumbucker.mp3"

# Clips as (source, rough start in seconds), plus the family's clip length in seconds and level of
# the loudest 50 ms in dBFS.
FAMILIES = {
    # Raising the camera to the eye or putting it away: body and strap moving in the hand.
    "Handle": dict(clips=[(HANDLING, 1.77), (HANDLING, 10.47), (HANDLING, 12.60), (HANDLING, 16.18), (HANDLING, 24.71)],
                   length=0.45, level=-34),
    # Switching between handheld and fullscreen: a shorter, lighter touch of the same handling.
    "ViewSwitch": dict(clips=[(HANDLING, 5.31), (HANDLING, 1.77), (HANDLING, 12.60), (HANDLING, 16.18)],
                       length=0.2, level=-40),
    # The shutter firing: the three fastest speeds and two plain releases.
    "Shutter": dict(clips=[(SPEEDS, 1.95), (SPEEDS, 6.47), (SPEEDS, 10.66), (SHUTTER, 3.77), (SHUTTER, 16.23)],
                    length=0.35, level=-22),
    # The flash firing, with the first moment of its recharge whine.
    "Flash": dict(clips=[(FLASH, 0.96), (FLASH, 4.54), (FLASH, 7.24)],
                  length=0.6, level=-32),
    # Turning the flash on or off: the small lever of the self-timer.
    "FlashSwitch": dict(clips=[(TIMER, 3.05), (TIMER, 3.40), (TIMER, 4.71), (TIMER, 5.69)],
                        length=0.12, level=-34),
    # One detent of a setting slider: the aperture ring's clicks.
    "Dial": dict(clips=[(APERTURE, 2.39), (APERTURE, 3.26), (APERTURE, 3.73), (APERTURE, 7.66), (APERTURE, 12.68)],
                 length=0.06, level=-40),
    # Tabs, grid and reset in the settings: the film lever clicking home.
    "Button": dict(clips=[(SPEEDS, 0.95), (SPEEDS, 5.39), (SPEEDS, 9.48), (SPEEDS, 13.27), (SPEEDS, 22.75)],
                   length=0.06, level=-36),
}

DING = (GLASS, 7.29)
DING_LENGTH = 1.6
ECHO_READY_LEVEL = -34
ROOM_SECONDS = 1.2
ROOM_WET = 0.35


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


def faded(x, tail=0.3):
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


def in_room(x):
    """Adds a dark, decaying tail, made from seeded noise so every run gives the same clip."""
    n = int(ROOM_SECONDS * RATE)
    noise = np.random.default_rng(7).standard_normal(n) * np.exp(-6.9 * np.arange(n) / n)
    impulse = lowpassed(noise, 4000)
    wet = np.pad(fftconvolve(x, impulse), (0, 1))
    wet *= np.abs(x).max() / max(np.abs(wet).max(), 1e-9)
    return np.pad(x, (0, n)) + ROOM_WET * wet


def main():
    out = pathlib.Path(sys.argv[1])
    preview = pathlib.Path(sys.argv[2]) if len(sys.argv) > 2 else None
    out.mkdir(parents=True, exist_ok=True)

    decoded = {}

    def source(name):
        if name not in decoded:
            decoded[name] = filtered(load(SOURCES / name))
        return decoded[name]

    sets = {}
    for name, family in FAMILIES.items():
        sets[name] = [leveled(faded(cut(source(file), start, family["length"])), family["level"])
                      for file, start in family["clips"]]

    ding = faded(cut(source(DING[0]), DING[1], DING_LENGTH), tail=0.5)
    sets["EchoReady"] = [leveled(faded(in_room(ding), tail=0.4), ECHO_READY_LEVEL)]

    for name, clips in sets.items():
        for i, clip in enumerate(clips, start=1):
            wavfile.write(out / f"Camera_{name}_{i:02d}.wav", RATE, (clip * 32767).astype(np.int16))
        print(f"{name}: {len(clips)} clips, {max(len(c) for c in clips) / RATE:.2f} s")

        if preview:
            preview.mkdir(parents=True, exist_ok=True)
            gap = np.zeros(int(PREVIEW_GAP * RATE))
            row = np.concatenate([np.concatenate([clip, gap]) for clip in clips])
            wavfile.write(preview / f"Preview_{name}.wav", RATE, (row * 32767).astype(np.int16))


if __name__ == "__main__":
    main()

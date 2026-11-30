"""Mixes the daytime wind loop: a steady desert wind under wind-blown sand, as one seamless stereo loop.

The same loop plays outside the gate, in the factory and indoors; DayWind tells them apart with volume
and a low-pass, so the sand's hiss is what fades with distance and walls. Each recording is cut past its
own fade in and out, the sand is set SAND_DB under the wind, the tail is cross-faded over the head with
equal power, rumble below HIGHPASS is removed and the loop is leveled to the night wind's LEVEL.
The sources are decoded with ffmpeg, so ffmpeg must be on PATH.

Usage: python make_day_wind.py <output wav>
"""
import subprocess
import sys
from pathlib import Path

import numpy as np
from scipy.io import wavfile
from scipy.signal import butter, sosfilt

RATE = 48000
SOURCES = Path(__file__).parent / "Sources"
WIND = SOURCES / "718973__clement.bernardeau.mp3"
SAND = SOURCES / "825860__vrymaa.mp3"
WIND_START = 8  # seconds; the recording fades in over its first few
SAND_START = 2
LENGTH = 124  # seconds before the fade is taken off; both recordings run past it
SAND_DB = -6
HIGHPASS = 40
FADE_SECONDS = 4
LEVEL = -20.5  # RMS in dBFS, the same as NightWind.wav
PEAK_LIMIT = 10 ** (-1 / 20)


def decode(path, start):
    command = ["ffmpeg", "-v", "error", "-ss", str(start), "-t", str(LENGTH), "-i", str(path),
               "-f", "f32le", "-ac", "2", "-ar", str(RATE), "-"]
    data = subprocess.run(command, capture_output=True, check=True).stdout
    audio = np.frombuffer(data, dtype=np.float32).reshape(-1, 2).astype(np.float64)
    return audio[:LENGTH * RATE]


def rms(audio):
    return np.sqrt(np.mean(audio ** 2))


def make_loop(audio):
    fade = FADE_SECONDS * RATE
    t = np.linspace(0, 1, fade, endpoint=False)[:, np.newaxis]
    loop = audio[:-fade].copy()
    loop[:fade] = audio[:fade] * np.sqrt(t) + audio[-fade:] * np.sqrt(1 - t)
    return loop


def main():
    if len(sys.argv) != 2:
        sys.exit(__doc__)

    wind = decode(WIND, WIND_START)
    sand = decode(SAND, SAND_START)
    sand *= rms(wind) / rms(sand) * 10 ** (SAND_DB / 20)
    audio = sosfilt(butter(4, HIGHPASS, "highpass", fs=RATE, output="sos"), wind + sand, axis=0)
    loop = make_loop(audio)

    gain = min(10 ** (LEVEL / 20) / rms(loop), PEAK_LIMIT / np.abs(loop).max())
    loop *= gain

    wavfile.write(sys.argv[1], RATE, (loop * 32767).astype(np.int16))
    print(f"{len(loop) / RATE:.1f} s, RMS {20 * np.log10(rms(loop)):.1f} dBFS, "
          f"peak {20 * np.log10(np.abs(loop).max()):.1f} dBFS")


if __name__ == "__main__":
    main()

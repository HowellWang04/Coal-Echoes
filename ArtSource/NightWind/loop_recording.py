"""Turns a wind recording into the seamless stereo loop the moonlit night plays.

The recording's tail is cross-faded over its head, with equal power because wind at two
moments is uncorrelated, so the loop is as long as the recording less one fade. Rumble below
HIGHPASS is removed and the whole loop is leveled to LEVEL, keeping the AudioSource's volume
meaningful when the source changes. The source is decoded with ffmpeg, so ffmpeg must be on PATH.

Usage: python loop_recording.py <recording> <output wav>
"""
import subprocess
import sys

import numpy as np
from scipy.io import wavfile
from scipy.signal import butter, sosfilt

RATE = 48000
HIGHPASS = 40
FADE_SECONDS = 4
LEVEL = -20.5  # RMS in dBFS
PEAK_LIMIT = 10 ** (-1 / 20)


def decode(path):
    command = ["ffmpeg", "-v", "error", "-i", path, "-f", "f32le", "-ac", "2", "-ar", str(RATE), "-"]
    data = subprocess.run(command, capture_output=True, check=True).stdout
    return np.frombuffer(data, dtype=np.float32).reshape(-1, 2).astype(np.float64)


def make_loop(audio):
    fade = FADE_SECONDS * RATE
    t = np.linspace(0, 1, fade, endpoint=False)[:, np.newaxis]
    loop = audio[:-fade].copy()
    loop[:fade] = audio[:fade] * np.sqrt(t) + audio[-fade:] * np.sqrt(1 - t)
    return loop


def main():
    if len(sys.argv) != 3:
        sys.exit(__doc__)

    audio = sosfilt(butter(4, HIGHPASS, "highpass", fs=RATE, output="sos"), decode(sys.argv[1]), axis=0)
    loop = make_loop(audio)

    rms = np.sqrt(np.mean(loop ** 2))
    gain = min(10 ** (LEVEL / 20) / rms, PEAK_LIMIT / np.abs(loop).max())
    loop *= gain

    wavfile.write(sys.argv[2], RATE, (loop * 32767).astype(np.int16))
    print(f"{len(loop) / RATE:.1f} s, RMS {20 * np.log10(np.sqrt(np.mean(loop ** 2))):.1f} dBFS, "
          f"peak {20 * np.log10(np.abs(loop).max()):.1f} dBFS")


if __name__ == "__main__":
    main()

"""Cuts and mixes the Freesound recordings in Sources/ into the cableway's clips for CablewaySound.

Loops are cross-faded tail over head with equal power, as ArtSource/NightWind/loop_recording.py does,
and leveled by RMS. One-shots are cut by hand (a source, a start and an end in seconds), layered where
a moment needs more than one recording, faded, and leveled so their loudest 50 ms sits at a target.
The sources are decoded with ffmpeg, so ffmpeg must be on PATH.

Usage: python make_cableway_sounds.py <output folder> [preview file]
With a preview file, it also writes the clips one after another there for listening.
"""
import pathlib
import subprocess
import sys

import numpy as np
from scipy.io import wavfile
from scipy.ndimage import uniform_filter1d
from scipy.signal import butter, sosfilt

RATE = 48000
SOURCES = pathlib.Path(__file__).parent / "Sources"
PEAK_LIMIT = 10 ** (-1 / 20)
PREVIEW_GAP = 1.0

CREAK = "207993__unfa.mp3"          # rusty metal creaking, with quiet gaps
CHAIRLIFT = "263134__dmartinp.mp3"  # riding a chairlift
POWER = "360376__dsebeste.mp3"      # a machine powering up and down, three takes
THUD = "445775__DDT197.mp3"         # three heavy metal thuds
TOWER_A = "519459__andriiperevodchyk.mp3"  # a chairlift passing over a tower's rollers
TOWER_B = "592378__cribbler.mp3"    # riding a ski lift, rollers at the start
WIRES = "862594__soundandmelodies.mp3"     # wires whistling in the wind


def decode(name):
    command = ["ffmpeg", "-v", "error", "-i", str(SOURCES / name), "-f", "f32le", "-ac", "2", "-ar", str(RATE), "-"]
    data = subprocess.run(command, capture_output=True, check=True).stdout
    return np.frombuffer(data, dtype=np.float32).reshape(-1, 2).astype(np.float64)


def cut(name, start, end):
    audio = decode(name)
    return audio[int(start * RATE):int(end * RATE)].copy()


def band(audio, low=None, high=None):
    if low:
        audio = sosfilt(butter(4, low, "highpass", fs=RATE, output="sos"), audio, axis=0)
    if high:
        audio = sosfilt(butter(4, high, "lowpass", fs=RATE, output="sos"), audio, axis=0)
    return audio


def fade(audio, fade_in, fade_out):
    audio = audio.copy()
    n_in, n_out = int(fade_in * RATE), int(fade_out * RATE)
    if n_in:
        audio[:n_in] *= np.linspace(0, 1, n_in)[:, np.newaxis]
    if n_out:
        audio[-n_out:] *= np.linspace(1, 0, n_out)[:, np.newaxis]
    return audio


def mono(audio):
    return np.repeat(audio.mean(axis=1, keepdims=True), 2, axis=1)


def loop(audio, fade_seconds):
    n = int(fade_seconds * RATE)
    t = np.linspace(0, 1, n, endpoint=False)[:, np.newaxis]
    out = audio[:-n].copy()
    out[:n] = audio[:n] * np.sqrt(t) + audio[-n:] * np.sqrt(1 - t)
    return out


def mix(base, layer, at, gain_db):
    start = int(at * RATE)
    end = min(len(base), start + len(layer))
    base = base.copy()
    base[start:end] += layer[:end - start] * 10 ** (gain_db / 20)
    return base


def peak_50ms(audio):
    return np.sqrt(uniform_filter1d((audio ** 2).mean(axis=1), int(0.05 * RATE)).max())


def level_rms(audio, db):
    gain = min(10 ** (db / 20) / np.sqrt(np.mean(audio ** 2)), PEAK_LIMIT / np.abs(audio).max())
    return audio * gain


def level_peak(audio, db):
    gain = min(10 ** (db / 20) / peak_50ms(audio), PEAK_LIMIT / np.abs(audio).max())
    return audio * gain


def build():
    clips = {}

    # The bucket hanging still at the lower station, creaking as the wind sways it. Played in 3D there.
    creak = band(cut(CREAK, 0, 55.6), 200, 6000)
    clips["Cableway_BucketIdle"] = mono(level_peak(loop(creak, 2), -14))

    # The cableway starting: the drive winding up, with the rope and old ironwork creaking under the load.
    start = fade(band(cut(POWER, 28.0, 44.0), 40), 0.3, 4.0)
    start = mix(start, fade(band(cut(CREAK, 41.0, 46.0), 200, 6000), 0.05, 1.0), 2.0, -2)
    start = mix(start, fade(band(cut(THUD, 2.40, 3.40), 60), 0.005, 0.4), 1.2, -10)
    clips["Cableway_Start"] = mono(level_peak(start, -6))

    # Stepping into the bucket's sheet-iron floor.
    climb = fade(band(cut(THUD, 4.40, 5.60), 60, 9000), 0.005, 0.5)
    clips["Cableway_BucketClimb"] = mono(level_peak(climb, -8))

    # Riding up: the grip running on the rope with the bucket creaking as it sways. The wind is the day wind's.
    ride = band(cut(CHAIRLIFT, 18.0, 36.0), 60)
    ride = level_rms(ride, -24) + mono(level_rms(band(cut(CREAK, 10.0, 28.0), 200, 6000), -36))
    clips["Cableway_BucketRide"] = level_rms(loop(ride, 3), -22)

    # The grip running over a tower's rollers, two takes.
    clips["Cableway_TowerPass_01"] = mono(level_peak(fade(band(cut(TOWER_A, 7.9, 11.2), 80), 0.2, 0.5), -10))
    clips["Cableway_TowerPass_02"] = mono(level_peak(fade(band(cut(TOWER_B, 0.3, 5.0), 80), 0.2, 0.6), -10))

    # The cableway stopping at the summit: the drive running down, the bucket jolting and swinging still.
    stop = fade(band(cut(POWER, 71.0, 85.0), 40), 0.05, 3.0)
    stop = mix(stop, fade(band(cut(THUD, 0.40, 1.40), 60), 0.005, 0.4), 0.15, -6)
    stop = mix(stop, fade(band(cut(CREAK, 4.0, 7.0), 200, 6000), 0.05, 0.8), 0.3, -1)
    clips["Cableway_Stop"] = mono(level_peak(stop, -6))

    # The night wind whistling thin in the ropes, under the night wind.
    wires = band(cut(WIRES, 1.0, 55.0), 500)
    clips["Cableway_CableWhistle"] = level_rms(loop(wires, 4), -24)
    return clips


def main():
    if len(sys.argv) not in (2, 3):
        sys.exit(__doc__)

    out = pathlib.Path(sys.argv[1])
    out.mkdir(parents=True, exist_ok=True)
    clips = build()
    for name, audio in clips.items():
        wavfile.write(out / f"{name}.wav", RATE, (audio * 32767).astype(np.int16))
        rms = 20 * np.log10(np.sqrt(np.mean(audio ** 2)))
        print(f"{name}: {len(audio) / RATE:.1f} s, RMS {rms:.1f} dBFS, peak {20 * np.log10(np.abs(audio).max()):.1f} dBFS")

    if len(sys.argv) == 3:
        gap = np.zeros((int(PREVIEW_GAP * RATE), 2))
        parts = []
        for audio in clips.values():
            parts += [audio[:int(12 * RATE)], gap]
        wavfile.write(sys.argv[2], RATE, (np.concatenate(parts) * 32767).astype(np.int16))


if __name__ == "__main__":
    main()

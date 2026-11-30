"""Looks for bird calls in recordings: short, clearly pitched sounds between 2.5 and 8 kHz.

Each frequency bin is measured against its own median over the whole recording, so a steady machine
whine or the band's usual hiss is the background. A frame counts as tonal when its strongest rise over
that background in the band is at least RISE dB, the bin also stands NARROW dB above its neighbours in
the same frame (a pitch, not a broadband knock), and it is no more than FLOOR dB under the loudest
frame there. Runs of tonal frames that hold their pitch within a few bins and last between MIN_MS and
MAX_MS are reported as calls with their time and pitch. The audio is decoded with ffmpeg, so ffmpeg
must be on PATH.

Usage: python check_birds.py <audio> [<audio> ...] [--start s --length s]
"""
import argparse
import subprocess

import numpy as np
from scipy.signal import stft

RATE = 48000
BAND = (2500, 8000)
RISE = 15  # dB over the bin's own median across the recording
NARROW = 12  # dB over the median of the bins within NEIGHBOURS either side, in the same frame
NEIGHBOURS = 12
FLOOR = 40  # dB under the loudest band peak in the recording
MIN_MS, MAX_MS = 30, 1500
PITCH_DRIFT = 4  # bins a call may move between neighbouring frames


def decode(path, start, length):
    command = ["ffmpeg", "-v", "error", "-ss", str(start)]
    if length:
        command += ["-t", str(length)]
    command += ["-i", path, "-f", "f32le", "-ac", "1", "-ar", str(RATE), "-"]
    return np.frombuffer(subprocess.run(command, capture_output=True, check=True).stdout, dtype=np.float32)


def calls(audio):
    freqs, times, spectrum = stft(audio, RATE, nperseg=2048, noverlap=1536)
    band = (freqs >= BAND[0]) & (freqs <= BAND[1])
    level = 20 * np.log10(np.abs(spectrum[band]) + 1e-12)
    rise = level - np.median(level, axis=1, keepdims=True)
    peak_bin = rise.argmax(axis=0)
    columns = np.arange(level.shape[1])
    peak = level[peak_bin, columns]
    neighbours = np.array([np.median(level[max(0, b - NEIGHBOURS):b + NEIGHBOURS + 1, i])
                           for i, b in enumerate(peak_bin)])
    tonal = ((rise[peak_bin, columns] >= RISE) & (peak - neighbours >= NARROW)
             & (peak > peak.max() - FLOOR))

    found, run = [], []
    for i, is_tonal in enumerate(tonal):
        if is_tonal and (not run or abs(int(peak_bin[i]) - int(peak_bin[run[-1]])) <= PITCH_DRIFT):
            run.append(i)
            continue
        found += judge(run, times, freqs[band], peak_bin)
        run = [i] if is_tonal else []
    return found + judge(run, times, freqs[band], peak_bin)


def judge(run, times, freqs, peak_bin):
    if not run:
        return []
    duration = (times[run[-1]] - times[run[0]]) * 1000 + 2048 / RATE * 1000 * 0.25
    if not MIN_MS <= duration <= MAX_MS:
        return []
    return [(times[run[0]], duration, freqs[int(np.median(peak_bin[run]))])]


def main():
    parser = argparse.ArgumentParser(usage=__doc__)
    parser.add_argument("paths", nargs="+")
    parser.add_argument("--start", type=float, default=0)
    parser.add_argument("--length", type=float, default=0)
    args = parser.parse_args()
    for path in args.paths:
        found = calls(decode(path, args.start, args.length))
        print(f"{path}: {len(found)} call(s)")
        for time, duration, pitch in found:
            print(f"  {args.start + time:7.2f} s  {duration:5.0f} ms  {pitch:5.0f} Hz")


if __name__ == "__main__":
    main()

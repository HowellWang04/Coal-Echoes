"""Cuts the paper and pencil recordings into the clips UISoundPlayer plays, one set per UISound.

Each clip is picked by hand: a source file, a rough start and a length. The clip starts 10 ms
before the loudness first reaches a quarter of its peak after that rough start, so the start
times only need to be close. Every clip gets the same filtering, a short fade-in and a cosine
fade-out, and is leveled so its loudest 50 ms sits at its family's target. Peaks more than
CREST dB above that are pulled down with a short gain dip, so a page snap or a stamp hit stays
soft instead of clicking. TaskDone is built rather than cut: a pencil tick, a short stroke down and, after a moment, a longer
stroke up, a little louder than a single line. TapeStick is built too: a short brush of paper as the
strip is laid down, then a muffled press as a finger smooths it flat. The sources are decoded with ffmpeg, so ffmpeg must be on PATH.

Usage: python make_ui_sounds.py <output folder> [preview folder]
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
HIGHPASS = 100
PENCIL_HIGHPASS = 400
LOWPASS = 7000
CREST = 12
PEAK_LIMIT = 10 ** (-1 / 20)
PREVIEW_GAP = 0.6

PENCIL = "Pencil/530190__khenshom.mp3"
TURN = "Turn/271459__bdunis4.mp3"
SLIDE = "Slide/46631__123jorre456.mp3"
DROP = "Drop/464900__DoctorBambi.mp3"
STAMP = "Stamp/160879__frank_the_noise.mp3"

# Clips as (source, rough start in seconds), plus the family's clip length in seconds, level of
# the loudest 50 ms in dBFS, high-pass and low-pass in Hz (None keeps the defaults) and whether
# the clip is cut at the first onset. The pencil recording has a low rumble under the writing,
# so the pencil families cut higher.
FAMILIES = {
    # Pencil point on paper: button hover, a new hint, typing in the scrapbook.
    "PencilTap": dict(clips=[(PENCIL, 2.83), (PENCIL, 44.16), (PENCIL, 45.99), (PENCIL, 78.29)],
                      length=0.08, level=-36, highpass=PENCIL_HIGHPASS, lowpass=None, onset=True),
    # One short line: button click, ticking a task, picking something up.
    "PencilStroke": dict(clips=[(PENCIL, 31.00), (PENCIL, 33.79), (PENCIL, 65.51), (PENCIL, 73.57), (PENCIL, 79.51)],
                         length=0.2, level=-32, highpass=PENCIL_HIGHPASS, lowpass=None, onset=True),
    # About a second of steady writing: a chapter title line, and looped while a hold prompt fills.
    "PencilLong": dict(clips=[(PENCIL, 36.60), (PENCIL, 60.60)],
                       length=1.2, level=-34, highpass=PENCIL_HIGHPASS, lowpass=None, onset=False),
    # Turning a notebook page: switching tabs and turning diary or scrapbook pages.
    "PaperTurn": dict(clips=[(TURN, 5.50), (TURN, 15.76), (TURN, 19.64), (TURN, 23.29), (TURN, 26.44)],
                      length=0.8, level=-30, highpass=None, lowpass=None, onset=True),
    # A sheet sliding on a desk: opening the panel, picking up, cutscene pages, the newspaper.
    "PaperSlide": dict(clips=[(SLIDE, 0.15), (SLIDE, 1.91), (SLIDE, 8.45), (SLIDE, 11.74), (SLIDE, 13.63)],
                       length=0.45, level=-32, highpass=None, lowpass=None, onset=True),
    # A sheet landing: closing the panel, putting something down in the scrapbook.
    "PaperDrop": dict(clips=[(DROP, 138.64), (DROP, 144.64), (DROP, 205.35), (DROP, 210.46), (DROP, 214.81)],
                      length=0.6, level=-32, highpass=None, lowpass=None, onset=True),
    # A finger pressing paper, muffled: a locked tab, a greyed-out button, a sticker that won't fit.
    "Press": dict(clips=[(STAMP, 5.29), (STAMP, 10.65), (STAMP, 23.39), (STAMP, 39.13), (STAMP, 63.96)],
                  length=0.15, level=-36, highpass=None, lowpass=1500, onset=True),
    # A rubber stamp landing hard: the ECHO stamp.
    "Stamp": dict(clips=[(STAMP, 45.97), (STAMP, 57.58), (STAMP, 81.42), (STAMP, 93.00), (STAMP, 103.96)],
                  length=0.35, level=-24, highpass=None, lowpass=None, onset=True),
}

# A finished hint: pairs of PencilStroke starts for the tick's two strokes, their lengths, the pause
# between them where the pencil turns, and the level of the loudest 50 ms.
TICKS = [((PENCIL, 31.00), (PENCIL, 65.51)), ((PENCIL, 33.79), (PENCIL, 73.57)), ((PENCIL, 79.51), (PENCIL, 31.00))]
TICK_DOWN = 0.07
TICK_UP = 0.2
TICK_TURN = 0.05
TICK_LEVEL = -30

# Tape pressed onto a note: pairs of a PaperSlide start for the strip laid down and a Press start for the
# finger smoothing it, their lengths, how soon the press follows, and the level of the loudest 50 ms.
TAPES = [((SLIDE, 0.15), (STAMP, 5.29)), ((SLIDE, 1.91), (STAMP, 10.65)), ((SLIDE, 8.45), (STAMP, 23.39))]
TAPE_LAY = 0.1
TAPE_PRESS = 0.15
TAPE_PRESS_AFTER = 0.05
TAPE_LEVEL = -33


def load(path):
    raw = subprocess.run(
        ["ffmpeg", "-v", "error", "-i", str(path), "-f", "f32le", "-ac", "1", "-ar", str(RATE), "-"],
        capture_output=True, check=True).stdout
    return np.frombuffer(raw, np.float32).astype(np.float64)


def filtered(x, highpass, lowpass):
    x = sosfilt(butter(2, highpass or HIGHPASS, "highpass", fs=RATE, output="sos"), x)
    x = sosfilt(butter(2, lowpass or LOWPASS, "lowpass", fs=RATE, output="sos"), x)
    return x


def cut(x, start, length, onset):
    """From the rough start, or from 10 ms before the first window at a quarter of the peak."""
    window = int(0.01 * RATE)
    begin = int(start * RATE)
    if onset:
        search = x[begin:begin + int((length + 0.3) * RATE)]
        envelope = np.sqrt(np.convolve(search ** 2, np.ones(window) / window, "same"))
        begin += max(0, int(np.argmax(envelope > envelope.max() * 0.25)) - window)
    return x[begin:begin + int(length * RATE)].copy()


def faded(x, onset):
    fade_in = int((0.002 if onset else 0.015) * RATE)
    x[:fade_in] *= np.linspace(0, 1, fade_in)
    fade_out = max(int(0.02 * RATE), int(len(x) * (0.3 if onset else 0.08)))
    x[-fade_out:] *= np.cos(np.linspace(0, np.pi / 2, fade_out)) ** 2
    return x


def leveled(x, level):
    window = int(0.05 * RATE)
    loudest = np.sqrt(np.convolve(x ** 2, np.ones(window) / window, "valid")).max()
    x = x * 10 ** (level / 20) / loudest
    x = tamed(x, level)
    peak = np.abs(x).max()
    return x * (PEAK_LIMIT / peak) if peak > PEAK_LIMIT else x


def tamed(x, level):
    """Pulls peaks down to CREST dB above the level, easing the gain over a few milliseconds."""
    ceiling = 10 ** ((level + CREST) / 20)
    window = int(0.003 * RATE)
    needed = minimum_filter1d(np.minimum(1, ceiling / np.maximum(np.abs(x), 1e-9)), window)
    return x * np.convolve(needed, np.ones(window) / window, "same")


def tick(x, down_start, up_start):
    """The down stroke a little softer than the longer up stroke, with the turn between."""
    down = faded(cut(x, down_start, TICK_DOWN, True), True)
    up = faded(cut(x, up_start, TICK_UP, True), True)
    turn = int(TICK_TURN * RATE)
    out = np.zeros(len(down) + turn + len(up))
    out[:len(down)] += 0.7 * down / np.abs(down).max()
    out[len(down) + turn:] += up / np.abs(up).max()
    return leveled(out, TICK_LEVEL)


def tape(slide, press, lay_start, press_start):
    """The strip's brush, softer, with the press landing over its tail."""
    lay = faded(cut(slide, lay_start, TAPE_LAY, True), True)
    smooth = faded(cut(press, press_start, TAPE_PRESS, True), True)
    after = int(TAPE_PRESS_AFTER * RATE)
    out = np.zeros(after + len(smooth))
    out[:len(lay)] += 0.5 * lay / np.abs(lay).max()
    out[after:] += smooth / np.abs(smooth).max()
    return leveled(out, TAPE_LEVEL)


def write(out, preview, name, clips):
    for i, clip in enumerate(clips, start=1):
        wavfile.write(out / f"UI_{name}_{i:02d}.wav", RATE, (clip * 32767).astype(np.int16))
    print(f"{name}: {len(clips)} clips, {max(len(c) for c in clips) / RATE:.2f} s")

    if preview:
        preview.mkdir(parents=True, exist_ok=True)
        gap = np.zeros(int(PREVIEW_GAP * RATE))
        row = np.concatenate([np.concatenate([clip, gap]) for clip in clips])
        wavfile.write(preview / f"Preview_{name}.wav", RATE, (row * 32767).astype(np.int16))


def main():
    out = pathlib.Path(sys.argv[1])
    preview = pathlib.Path(sys.argv[2]) if len(sys.argv) > 2 else None
    out.mkdir(parents=True, exist_ok=True)

    decoded = {}
    for name, family in FAMILIES.items():
        clips = []
        for source, start in family["clips"]:
            key = (source, family["highpass"], family["lowpass"])
            if key not in decoded:
                decoded[key] = filtered(load(SOURCES / source), family["highpass"], family["lowpass"])
            clip = cut(decoded[key], start, family["length"], family["onset"])
            clips.append(leveled(faded(clip, family["onset"]), family["level"]))
        write(out, preview, name, clips)

    pencil = decoded[(PENCIL, PENCIL_HIGHPASS, None)]
    write(out, preview, "TaskDone", [tick(pencil, down[1], up[1]) for down, up in TICKS])
    slide = decoded[(SLIDE, None, None)]
    press = decoded[(STAMP, None, FAMILIES["Press"]["lowpass"])]
    write(out, preview, "TapeStick", [tape(slide, press, lay[1], smooth[1]) for lay, smooth in TAPES])


if __name__ == "__main__":
    main()

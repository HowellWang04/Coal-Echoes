"""Renders a listening preview of the menu and opening sound, the way MenuAmbience plays it.

The timeline follows the game: the menu with the plant at work, the click on Start New Game, the time-lapse
while the photo fills the screen, the high wind while the opening text is read, the cross-fade to the
level's wind as the camera comes down to the gate, and the gate itself. Volumes, cutoffs, eases and
durations copy the scene (Menu Ambience, NewspaperMenuUI, OpeningSequenceUI); the level's wind is held at
an average gust, since its real gusts wander. The UI paper sounds and any music are left out.

Usage: python render_preview.py <output mp3>
"""
import subprocess
import sys
from pathlib import Path

import numpy as np
from scipy.io import wavfile
from scipy.signal import butter, sosfilt, sosfilt_zi

RATE = 48000
AUDIO = Path(__file__).resolve().parents[2] / "Assets" / "Art Resources" / "Audio"
BLOCK = 480  # samples per step of the moving low-pass, 10 ms

# Menu Ambience
FACTORY_VOLUME, SKY_VOLUME = 0.18, 0.31
MENU_FADE_IN = 2
FACTORY_CUTOFF, FACTORY_FAR_CUTOFF = 5000, 300
WIND_START_CUTOFF, WIND_CUTOFF = 800, 12000
LANDING = 3
# Day Wind outside the gate: AudioSource volume, gate share, an average gust share and cutoff.
DAY_VOLUME = 0.6 * 0.7 * 0.7
DAY_CUTOFF = 3500

# Timeline in seconds
MENU = 8  # time on the menu before the click
TIME_LAPSE = 0.8 + 1.8 + 1.4  # zoomDelay + zoomDuration + revealDuration
SKY = 0.6 + 1.5 + 10  # year fade, tilt to the sky, roughly two paragraphs read
GATE = 7  # after the cross-fade starts: the descent, the chapter title, control returned


def load(name):
    rate, data = wavfile.read(AUDIO / name)
    assert rate == RATE
    return data.astype(np.float64) / 32768


def looped(audio, length, start=0):
    index = (start + np.arange(length)) % len(audio)
    return audio[index]


def in_sine(t):
    return 1 - np.cos(t * np.pi / 2)


def out_sine(t):
    return np.sin(t * np.pi / 2)


def moving_lowpass(audio, cutoffs):
    """Low-passes block by block, carrying the filter state so the moving cutoff does not click."""
    out = np.empty_like(audio)
    zi = None
    for i in range(0, len(audio), BLOCK):
        cutoff = min(cutoffs[i], RATE / 2 * 0.95)
        sos = butter(2, cutoff, "lowpass", fs=RATE, output="sos")
        if zi is None:
            zi = sosfilt_zi(sos)[:, :, np.newaxis] * audio[0]
        out[i:i + BLOCK], zi = sosfilt(sos, audio[i:i + BLOCK], axis=0, zi=zi)
    return out


def main():
    if len(sys.argv) != 2:
        sys.exit(__doc__)

    times = [MENU, TIME_LAPSE, SKY, GATE]
    total = int(sum(times) * RATE)
    t = np.arange(total) / RATE
    click, sky, land = MENU, MENU + TIME_LAPSE, MENU + TIME_LAPSE + SKY

    lapse = np.clip((t - click) / TIME_LAPSE, 0, 1)
    landing = np.clip((t - land) / LANDING, 0, 1)
    fade_out, fade_in = np.cos(landing * np.pi / 2), np.sin(landing * np.pi / 2)

    factory_level = np.clip(t / MENU_FADE_IN, 0, 1) * (1 - in_sine(lapse))
    factory_cutoff = FACTORY_CUTOFF * (FACTORY_FAR_CUTOFF / FACTORY_CUTOFF) ** out_sine(lapse)
    wind_level = lapse ** 2 * fade_out
    wind_cutoff = WIND_START_CUTOFF * (WIND_CUTOFF / WIND_START_CUTOFF) ** lapse ** 2

    factory = moving_lowpass(looped(load("Menu/MenuFactory.wav"), total), factory_cutoff)
    wind = moving_lowpass(looped(load("Menu/SkyWind.wav"), total, -int(click * RATE)), wind_cutoff)
    day = sosfilt(butter(2, DAY_CUTOFF, "lowpass", fs=RATE, output="sos"), looped(load("DayWind.wav"), total), axis=0)

    mix = (factory * (FACTORY_VOLUME * factory_level)[:, None] + wind * (SKY_VOLUME * wind_level)[:, None]
           + day * (DAY_VOLUME * fade_in)[:, None])
    mix[-RATE:] *= np.linspace(1, 0, RATE)[:, None]  # end the preview without a cut

    command = ["ffmpeg", "-v", "error", "-y", "-f", "f32le", "-ac", "2", "-ar", str(RATE), "-i", "-",
               "-b:a", "192k", sys.argv[1]]
    subprocess.run(command, input=mix.astype(np.float32).tobytes(), check=True)
    print(f"{total / RATE:.1f} s: menu 0-{click:.0f} s, time-lapse {click:.0f}-{sky:.0f} s, "
          f"sky {sky:.0f}-{land:.1f} s, cross-fade to the gate {land:.1f}-{land + LANDING:.1f} s")


if __name__ == "__main__":
    main()

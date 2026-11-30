"""Mixes the two loops of the menu and the opening, each a seamless stereo loop.

MenuFactory.wav is the washery at work in 1980, heard from far off: a conveyor belt, the rumble of a
machine hall, an assembly line and a conveyor with workers, all recorded indoors so no birds or other
outdoor life come through, each cut to the same length, set to its share of the mix in RMS, and dulled
for distance; check_birds.py should find no call in it. A far clank in the assembly line stands well
over the rest, so the factory loop's peaks are held down to reach LEVEL instead of the loop turning quiet. SkyWind.wav is the high, empty wind
the camera looks into, the bird-free start of a gusty mountain wind with its loudest and quietest
stretches drawn closer together.
Both have their tail cross-faded over the head with equal power, rumble below HIGHPASS removed, and are
leveled to the other winds' LEVEL. The sources are decoded with ffmpeg, so ffmpeg must be on PATH.

Usage: python make_menu_sound.py <output folder>
"""
import subprocess
import sys
from pathlib import Path

import numpy as np
from scipy.io import wavfile
from scipy.ndimage import maximum_filter1d, uniform_filter1d
from scipy.signal import butter, sosfilt

RATE = 48000
SOURCES = Path(__file__).parent / "Sources"
FADE_SECONDS = 4
HIGHPASS = 40
LEVEL = -20.5  # RMS in dBFS, the same as DayWind.wav and NightWind.wav
PEAK_LIMIT = 10 ** (-1 / 20)

FACTORY_LENGTH = 60  # seconds before the fade is taken off; the shortest recording is just past it
# Recording, start in seconds, level in dB against the conveyor, pan (-1 left .. 1 right; stereo
# recordings ignore it), and a low-pass in Hz that pushes it farther off (None to leave it).
FACTORY_LAYERS = [
    ("519027__Kinoton.mp3", 2, 0, 0, None),  # industrial conveyor belt, the steady body
    ("870510__CHallSmith.mp3", 10, -5, 0.3, None),  # machine hall rumble, the low weight
    ("463999__Garuda1982.mp3", 0.5, -6, 0, 2500),  # assembly line, the busy middle
    ("482781__craigsmith.mp3", 1, -7, -0.4, 2500),  # conveyor with workers, the clatter
]

SKY_WIND = "454092__kyles.mp3"
SKY_LENGTH = 54  # seconds; from about 56 s on a bird calls at 4.2 kHz, so only the start is used
SKY_HIGHPASS = 150  # keeps the high wind thin and apart from the body of the level's wind
EVEN_OUT = 0.7  # share of each gust's departure from the average that is taken off
EVEN_WINDOW = 4  # seconds


def decode(name, start=0, length=None):
    command = ["ffmpeg", "-v", "error", "-ss", str(start)]
    if length:
        command += ["-t", str(length)]
    command += ["-i", str(SOURCES / name), "-f", "f32le", "-ac", "2", "-ar", str(RATE), "-"]
    data = subprocess.run(command, capture_output=True, check=True).stdout
    return np.frombuffer(data, dtype=np.float32).reshape(-1, 2).astype(np.float64)


def rms(audio):
    return np.sqrt(np.mean(audio ** 2))


def filtered(audio, kind, cutoff):
    return sosfilt(butter(4, cutoff, kind, fs=RATE, output="sos"), audio, axis=0)


def make_loop(audio):
    fade = FADE_SECONDS * RATE
    t = np.linspace(0, 1, fade, endpoint=False)[:, np.newaxis]
    loop = audio[:-fade].copy()
    loop[:fade] = audio[:fade] * np.sqrt(t) + audio[-fade:] * np.sqrt(1 - t)
    return loop


def level(loop):
    return loop * min(10 ** (LEVEL / 20) / rms(loop), PEAK_LIMIT / np.abs(loop).max())


def limited(loop):
    """Brings the loop to LEVEL and holds down whatever then rises past PEAK_LIMIT, over a few ms."""
    loop = loop * 10 ** (LEVEL / 20) / rms(loop)
    hold = int(0.03 * RATE)
    envelope = uniform_filter1d(maximum_filter1d(np.abs(loop).max(axis=1), 2 * hold), hold)
    return level(loop * np.minimum(1, PEAK_LIMIT / envelope)[:, np.newaxis])


def factory():
    length = FACTORY_LENGTH * RATE
    mix = np.zeros((length, 2))
    reference = None
    for name, start, db, pan, lowpass in FACTORY_LAYERS:
        audio = decode(name, start, FACTORY_LENGTH)[:length]
        if np.allclose(audio[:, 0], audio[:, 1]):
            angle = (pan + 1) * np.pi / 4
            audio = audio[:, :1] * [np.cos(angle), np.sin(angle)] * np.sqrt(2)
        if lowpass:
            audio = filtered(audio, "lowpass", lowpass)
        if reference is None:
            reference = rms(audio)
        mix += audio * reference / rms(audio) * 10 ** (db / 20)
    return limited(make_loop(filtered(mix, "highpass", HIGHPASS)))


def sky_wind():
    audio = filtered(decode(SKY_WIND, 0, SKY_LENGTH), "highpass", SKY_HIGHPASS)
    # A slow gain that takes EVEN_OUT (in dB) off how far each stretch strays from the average loudness.
    power = uniform_filter1d((audio ** 2).mean(axis=1), EVEN_WINDOW * RATE, mode="nearest")
    gain = (power / power.mean()) ** (-EVEN_OUT / 2)
    return level(make_loop(audio * gain[:, np.newaxis]))


def write(path, loop):
    wavfile.write(path, RATE, (loop * 32767).astype(np.int16))
    print(f"{path.name}: {len(loop) / RATE:.1f} s, RMS {20 * np.log10(rms(loop)):.1f} dBFS, "
          f"peak {20 * np.log10(np.abs(loop).max()):.1f} dBFS")


def main():
    if len(sys.argv) != 2:
        sys.exit(__doc__)

    folder = Path(sys.argv[1])
    write(folder / "MenuFactory.wav", factory())
    write(folder / "SkyWind.wav", sky_wind())


if __name__ == "__main__":
    main()

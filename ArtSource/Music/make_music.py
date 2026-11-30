"""Cuts, levels and exports the game's music from the Freesound previews in Sources/.

Each piece is optionally trimmed, given fades, brought to the same RMS as the wind loops (-20.5 dBFS) with peaks
held under -1 dBFS, and written as Ogg Vorbis to Assets/Art Resources/Audio/Music/. Equal loudness means the
volumes on MusicCues compare directly with the wind's AudioSource volume.
Usage: python make_music.py   (needs numpy and ffmpeg on PATH)
"""
import pathlib, subprocess
import numpy as np

HERE = pathlib.Path(__file__).resolve().parent
OUT = HERE.parents[1] / "Assets" / "Art Resources" / "Audio" / "Music"
SR = 44100
TARGET_RMS_DB = -20.5
PEAK_DB = -1.0

# name: (source, start s, end s or None, fade in s, fade out s)
PIECES = {
    "Music_Menu": ("261608__txirimiri.mp3", 0, None, 0, 0),        # starts and ends in silence, so it loops with a rest
    "Music_Gate": ("504540__andrewkn.mp3", 10, 62, 2, 14),     # the swell out of the quiet opening
    "Music_RideUp": ("447511__andrewkn.mp3", 0, None, 0, 0),
    "Music_Ending": ("455855__andrewkn.mp3", 0, None, 0, 0),
}


def load(path):
    raw = subprocess.run(["ffmpeg", "-v", "quiet", "-i", str(path), "-ac", "2", "-ar", str(SR), "-f", "f32le", "-"],
                         capture_output=True, check=True).stdout
    return np.frombuffer(raw, np.float32).reshape(-1, 2).copy()


def main():
    OUT.mkdir(parents=True, exist_ok=True)
    for name, (src, start, end, fade_in, fade_out) in PIECES.items():
        x = load(HERE / "Sources" / src)
        x = x[int(start * SR):None if end is None else int(end * SR)]
        if fade_in:
            n = int(fade_in * SR)
            x[:n] *= np.sin(np.linspace(0, np.pi / 2, n))[:, None] ** 2
        if fade_out:
            n = int(fade_out * SR)
            x[-n:] *= np.cos(np.linspace(0, np.pi / 2, n))[:, None] ** 2
        rms = np.sqrt(np.mean(x ** 2))
        gain = 10 ** (TARGET_RMS_DB / 20) / rms
        gain = min(gain, 10 ** (PEAK_DB / 20) / np.abs(x).max())
        x *= gain
        out = OUT / f"{name}.ogg"
        subprocess.run(["ffmpeg", "-v", "error", "-y", "-f", "f32le", "-ar", str(SR), "-ac", "2", "-i", "-",
                        "-c:a", "libvorbis", "-q:a", "6", str(out)], input=x.astype(np.float32).tobytes(), check=True)
        print(f"{name}: {len(x) / SR:.0f}s, gain {20 * np.log10(gain):+.1f} dB, "
              f"rms {20 * np.log10(np.sqrt(np.mean(x ** 2))):.1f} dBFS -> {out.name}")


if __name__ == "__main__":
    main()

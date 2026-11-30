"""Dusty glass textures for the guardhouse window panes.

Writes two tileable 1024 PNGs to the Unity WindowGlass folder:
  GH_WindowGlass_BaseColor.png  RGB dust tint over the glass colour, A opacity (clean glass ~0.12, thick dust ~0.62)
  GH_WindowGlass_HDRP_Mask.png  R metallic 0, G AO 1, B detail 0, A smoothness (clean 0.90, thick dust 0.35)
The pane UVs in the glb are 0.55 x the window-local position, so one tile covers 1.82 m of window and each
pane samples a different patch. Run from anywhere: python make_window_glass.py
"""
import numpy as np
from pathlib import Path
from PIL import Image

ROOT = Path(__file__).resolve().parents[3]
OUT = ROOT / 'Assets/Art Resources/Environment/Gate Area/Guardhouse_Rebuilt/WindowGlass'
SIZE = 1024

GLASS = np.array([.05, .062, .058])
DUST = np.array([.58, .52, .43])


def fractal(seed, beta, stretch_y=1.0):
    """Periodic fractal noise by spectral filtering, normalised to zero mean, unit deviation.
    stretch_y > 1 attenuates vertical frequencies harder, giving vertical streaks."""
    rng = np.random.default_rng(seed)
    spectrum = np.fft.fft2(rng.standard_normal((SIZE, SIZE)))
    fy = np.fft.fftfreq(SIZE)[:, None] * stretch_y
    fx = np.fft.fftfreq(SIZE)[None, :]
    radius = np.sqrt(fx * fx + fy * fy)
    radius[0, 0] = 1
    filt = radius ** -beta
    filt[0, 0] = 0
    field = np.real(np.fft.ifft2(spectrum * filt))
    return (field - field.mean()) / field.std()


def unit(field, lo=-2.0, hi=2.0):
    t = np.clip((field - lo) / (hi - lo), 0, 1)
    return t * t * (3 - 2 * t)


# Dust film: broad unevenness, finer mottling, a few vertical wash streaks where dew ran, sand specks.
film = .30 + .30 * unit(fractal(11, 2.3))
mottle = .12 * (unit(fractal(12, 1.6)) - .5)
streak_mask = unit(fractal(13, 2.6), -0.3, 1.8)
streaks = .16 * unit(fractal(14, 1.4, stretch_y=14), 0.4, 2.4) * streak_mask
rng = np.random.default_rng(15)
specks = (rng.random((SIZE, SIZE)) > .9988).astype(np.float32)
specks = np.maximum.reduce([specks, np.roll(specks, 1, 0), np.roll(specks, 1, 1), np.roll(specks, (1, 1), (0, 1))])
dust = np.clip(film + mottle - streaks + .35 * specks, 0, 1)

rgb = GLASS * (1 - dust[:, :, None]) + DUST * dust[:, :, None]
alpha = .12 + .50 * dust ** 1.3
smooth = .90 - .55 * dust


def srgb(linear):
    linear = np.clip(linear, 0, 1)
    return np.where(linear <= .0031308, linear * 12.92, 1.055 * linear ** (1 / 2.4) - .055)


def save(name, rgba):
    OUT.mkdir(parents=True, exist_ok=True)
    Image.fromarray((np.clip(rgba, 0, 1) * 255 + .5).astype(np.uint8), 'RGBA').save(OUT / name)


save('GH_WindowGlass_BaseColor.png', np.dstack((srgb(rgb), alpha)))
save('GH_WindowGlass_HDRP_Mask.png', np.dstack((np.zeros_like(dust), np.ones_like(dust), np.zeros_like(dust), smooth)))
print('dust mean %.2f  alpha mean %.2f  smoothness mean %.2f' % (dust.mean(), alpha.mean(), smooth.mean()))

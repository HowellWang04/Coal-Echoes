"""Make the station shell's steel maps tile, for the headframe's long members.

The shell's textures are baked for its own UVs and their edges do not meet. Each map is cross-faded with a copy of
itself rolled half a tile, which puts the seamless middle of the texture on the edges. Run from the repository root.
"""
from pathlib import Path

import numpy as np
from PIL import Image

SOURCE = Path('Assets/Art Resources/Environment/Cableway/CablewayStationShell/Textures')
TARGET = Path('Assets/Art Resources/Environment/MineHeadframe/Textures')
FADE = 256  # pixels
TARGET.mkdir(parents=True, exist_ok=True)


def ramp(n):
    t = np.clip(np.minimum(np.arange(n), n - 1 - np.arange(n)) / FADE, 0, 1)
    return t * t * (3 - 2 * t)


for name in ('BaseColor', 'Normal', 'HDRP_Mask'):
    source = Image.open(SOURCE / f'Station_Steel_{name}.png')
    mode = 'RGBA' if name == 'HDRP_Mask' else 'RGB'
    pixels = np.asarray(source.convert(mode), dtype=np.float64) / 255
    h, w = pixels.shape[:2]
    alpha = np.outer(ramp(h), ramp(w))[..., None]
    result = pixels * alpha + np.roll(pixels, (h // 2, w // 2), axis=(0, 1)) * (1 - alpha)
    if name == 'Normal':
        n = result * 2 - 1
        n /= np.linalg.norm(n, axis=2, keepdims=True)
        result = (n + 1) / 2
    Image.fromarray((result * 255 + 0.5).astype(np.uint8), mode).save(TARGET / f'MineHeadframe_Steel_{name}.png')
    print(name, w, h, flush=True)

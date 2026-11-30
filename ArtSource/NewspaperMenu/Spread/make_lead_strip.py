# Bakes the worn ink band behind the left page's section labels (Spread/LeadStrip).
# Letterpress on newsprint: uneven ink density, horizontal roller streaks, specks where the
# paper did not take ink, a few thin worn patches and slightly ragged edges.
# Ink colour is baked in; the Image colour stays white. Fixed seed, so reruns give the same band.
# Usage: python -I make_lead_strip.py <project root>
import sys
import numpy as np
from PIL import Image

ROOT = sys.argv[1]
OUT = f"{ROOT}/Assets/Art Resources/UI/NewspaperMenu/SpreadPreview/LeadStrip_Aged.png"
W, H = 2580, 72          # 3x the band's 860 x 24 reference size
INK_DARK = np.array([0.075, 0.064, 0.050])   # same ink as the header rules
INK_LIGHT = np.array([0.20, 0.185, 0.16])
rng = np.random.default_rng(1980)


def value_noise(cell_w, cell_h):
    gw, gh = W // cell_w + 2, H // cell_h + 2
    grid = Image.fromarray((rng.random((gh, gw)) * 255).astype(np.uint8))
    up = grid.resize(((gw - 1) * cell_w, (gh - 1) * cell_h), Image.BICUBIC)
    return np.asarray(up, dtype=np.float32)[:H, :W] / 255.0


def fbm(octaves):
    total = np.zeros((H, W), np.float32)
    weight = 0.0
    for cw, ch, amp in octaves:
        total += value_noise(cw, ch) * amp
        weight += amp
    return total / weight


# Ink density: broad mottling, roller streaks that run the length of the band, fine grain.
mottle = fbm([(220, 48, 1.0), (90, 24, 0.6), (30, 10, 0.35)])
rows = np.asarray(Image.fromarray((rng.random((H // 3, 1)) * 255).astype(np.uint8)).resize((1, H), Image.BICUBIC),
                  dtype=np.float32)[:, 0] / 255.0
streak_along = fbm([(400, 72, 1.0), (120, 72, 0.5)])
streaks = (rows[:, None] - 0.5) * 0.16 * streak_along
grain = rng.random((H, W)).astype(np.float32)

density = 0.97 + (mottle - 0.5) * 0.12 + streaks * 0.8 + (grain - 0.5) * 0.05
lightness = np.clip((0.5 - mottle) * 1.1 + (grain - 0.5) * 0.2, 0.0, 1.0)

# A few thin, worn patches, where the band was rubbed or the ink ran short.
yy, xx = np.mgrid[0:H, 0:W].astype(np.float32)
edge_wobble = fbm([(40, 12, 1.0), (14, 6, 0.5)])
for _ in range(4):
    cx, cy = rng.uniform(0, W), rng.uniform(0, H)
    rx, ry = rng.uniform(60, 220), rng.uniform(14, 40)
    d = ((xx - cx) / rx) ** 2 + ((yy - cy) / ry) ** 2 + (edge_wobble - 0.5) * 0.8
    worn = np.clip(1.0 - d, 0.0, 1.0)
    density -= worn * rng.uniform(0.08, 0.2)
    lightness = np.maximum(lightness, worn * 0.6)

# Specks of paper showing through, more of them where the ink is already thin.
speck = np.ones((H, W), np.float32)
for _ in range(360):
    x, y = rng.uniform(0, W), rng.uniform(0, H)
    if mottle[int(y), int(x)] > 0.62 and rng.random() < 0.5:
        continue
    r = rng.choice([0.6, 0.9, 1.3, 1.8], p=[0.5, 0.3, 0.15, 0.05])
    x0, x1 = int(max(0, x - r - 1)), int(min(W, x + r + 2))
    y0, y1 = int(max(0, y - r - 1)), int(min(H, y + r + 2))
    d = np.hypot(xx[y0:y1, x0:x1] - x, yy[y0:y1, x0:x1] - y)
    speck[y0:y1, x0:x1] = np.minimum(speck[y0:y1, x0:x1], np.clip((d - r * 0.4) / (r * 0.8), rng.uniform(0.4, 0.75), 1.0))
# Short paper fibres.
for _ in range(10):
    x, y = rng.uniform(0, W), rng.uniform(0, H)
    length, angle = rng.uniform(6, 22), rng.uniform(-0.6, 0.6)
    for t in np.linspace(0, length, int(length * 2)):
        px, py = int(x + np.cos(angle) * t), int(y + np.sin(angle) * t)
        if 0 <= px < W and 0 <= py < H:
            speck[py, px] = min(speck[py, px], 0.8)

# Ragged edges: each column's top and bottom edge wanders by about a pixel at screen size.
edge_noise_top = fbm([(18, 72, 1.0), (6, 72, 0.6)])[0]
edge_noise_bottom = fbm([(18, 72, 1.0), (6, 72, 0.6)])[0]
top = 0.6 + edge_noise_top * 1.6
bottom = H - 0.6 - edge_noise_bottom * 1.6
edge = np.clip(np.minimum(yy - top[None, :], bottom[None, :] - yy), 0.0, 1.0)
end_noise = fbm([(72, 6, 1.0), (72, 3, 0.6)])[:, 0]
left = 0.6 + end_noise * 2.0
right = W - 0.6 - end_noise[::-1] * 2.0
edge *= np.clip(np.minimum(xx - left[:, None], right[:, None] - xx), 0.0, 1.0)

alpha = np.clip(density, 0.0, 1.0) * speck * edge
rgb = INK_DARK[None, None, :] * (1 - lightness[..., None]) + INK_LIGHT[None, None, :] * lightness[..., None]
rgba = np.concatenate([rgb, alpha[..., None]], axis=2)
Image.fromarray((np.clip(rgba, 0, 1) * 255 + 0.5).astype(np.uint8), "RGBA").save(OUT)
print(OUT, W, H, f"alpha mean {alpha.mean():.3f}")

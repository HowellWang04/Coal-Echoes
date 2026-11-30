"""Pencil scribble for the hint popup's completion box.

Writes HintBox_Scribble.png into Assets/Art Resources/UI/Hint Popup/. Alpha is the scribble; red is the
moment the pencil reaches each pixel, 0 at the first stroke in the top left corner and 1 at the end of the
last one in the bottom right. The mark's shader (HintMarkScribble.shader) shows the pixels whose red is
below _Progress, so the box fills in stroke by stroke. Also writes the drawing frames into Previews/.

    python build_scribble_mark.py
"""
from pathlib import Path

import numpy as np
from PIL import Image

ROOT = Path(__file__).resolve().parents[2]
OUT_PATH = ROOT / "Assets/Art Resources/UI/Hint Popup/HintBox_Scribble.png"
BOX_PATH = ROOT / "Assets/Art Resources/UI/Hint Popup/HintBox_Unfinished.png"
PREVIEW_PATH = Path(__file__).resolve().parent / "Previews/HintBox_Scribble_Frames.png"

SIZE = 256           # Same framing as the 64 px box sprite, four times larger.
CENTER = 128.0
HALF = 76.0          # The turns sit on this square; with the pencil's width they just reach the box
                     # outline's inner edge, 88 from the center.
LEGS = 8             # Strokes from one side to the other.
WIDTH = 22.0         # Pencil width in sheet pixels, about 2 px on screen at the row's 22 px box.
AA = 1.5
SEED = 11

WARM_WHITE = (232, 223, 205)
SHADOW = (41, 39, 36, 153)
ON_SCREEN = 22       # Box size in the hint row.
EDGE_SOFTNESS = 0.01  # Same as the material's _EdgeSoftness.


def chaikin(points, iterations):
    for _ in range(iterations):
        p = np.asarray(points)
        q = 0.75 * p[:-1] + 0.25 * p[1:]
        r = 0.25 * p[:-1] + 0.75 * p[1:]
        points = np.vstack([p[:1], np.column_stack([q, r]).reshape(-1, 2), p[-1:]])
    return points


def scribble_path(rng):
    # u runs along the diagonal from the top left to the bottom right, a across it towards the top right.
    d = np.array([1.0, 1.0]) / np.sqrt(2)
    a = np.array([1.0, -1.0]) / np.sqrt(2)
    reach = np.sqrt(2) * HALF
    span = reach * 0.9
    turns = []
    for i in range(LEGS + 1):
        u = -span + 2 * span * i / LEGS + rng.uniform(-0.12, 0.12) * span / LEGS
        side = 1 if i % 2 == 0 else -1
        across = (reach - abs(u)) * rng.uniform(0.92, 1.04)
        turns.append(CENTER + u * d + side * across * a)

    # Each stroke bows a little; the turns are rounded off only slightly so they still reach the sides.
    coarse = [turns[0]]
    for start, end in zip(turns[:-1], turns[1:]):
        bow = d * rng.uniform(-6, 6)
        for k in np.linspace(0, 1, 13)[1:]:
            coarse.append((1 - k) ** 2 * start + 2 * k * (1 - k) * ((start + end) / 2 + bow) + k ** 2 * end)
    smooth = chaikin(coarse, 3)

    # Even 0.5 px steps so the stroke order follows the length drawn.
    steps = np.linalg.norm(np.diff(smooth, axis=0), axis=1)
    length = np.concatenate([[0], np.cumsum(steps)])
    s = np.arange(0, length[-1], 0.5)
    path = np.column_stack([np.interp(s, length, smooth[:, 0]), np.interp(s, length, smooth[:, 1])])
    return path, s / length[-1]


def rasterize(path, t, rng):
    # Pencil pressure: a little uneven, lighter where the stroke starts and lifts off.
    wobble = np.interp(t, np.linspace(0, 1, 24), rng.uniform(0.88, 1.0, 24))
    taper = np.minimum(1, np.minimum(t / 0.04, (1 - t) / 0.06)) * 0.35 + 0.65
    radius = WIDTH / 2 * wobble * taper

    ys, xs = np.mgrid[0:SIZE, 0:SIZE] + 0.5
    pixels = np.column_stack([xs.ravel(), ys.ravel()])
    coverage = np.zeros(len(pixels))
    first = np.full(len(pixels), np.inf)
    nearest_dist = np.full(len(pixels), np.inf)
    nearest_t = np.zeros(len(pixels))

    a, b, ta, tb = path[:-1], path[1:], t[:-1], t[1:]
    for chunk in range(0, len(a), 96):
        part = slice(chunk, chunk + 96)
        seg = b[part] - a[part]
        rel = pixels[:, None, :] - a[part][None]
        k = np.clip((rel * seg).sum(-1) / np.maximum((seg * seg).sum(-1), 1e-9), 0, 1)
        dist = np.linalg.norm(rel - k[..., None] * seg, axis=-1)
        seg_t = ta[part][None] + k * (tb[part] - ta[part])[None]
        seg_r = radius[:-1][part][None]

        cov = np.clip((seg_r - dist) / AA + 0.5, 0, 1)
        coverage = np.maximum(coverage, cov.max(1))
        # A pixel is drawn the first time the pencil's tip covers it.
        first = np.minimum(first, np.where(cov > 0, seg_t, np.inf).min(1))
        closest = dist.argmin(1)
        better = dist[np.arange(len(pixels)), closest] < nearest_dist
        nearest_dist = np.where(better, dist[np.arange(len(pixels)), closest], nearest_dist)
        nearest_t = np.where(better, seg_t[np.arange(len(pixels)), closest], nearest_t)

    # Bare pixels take the time of the nearest stroke, so filtering at the stroke edges stays in order.
    order = np.where(np.isfinite(first), first, nearest_t)
    return coverage.reshape(SIZE, SIZE), order.reshape(SIZE, SIZE)


def drawn_alpha(coverage, order, progress):
    return coverage * np.clip((progress * (1 + EDGE_SOFTNESS) - order) / EDGE_SOFTNESS, 0, 1)


def tinted(alpha, color):
    image = np.zeros(alpha.shape + (4,), np.uint8)
    image[..., :3] = color[:3]
    image[..., 3] = np.clip(alpha * (color[3] if len(color) > 3 else 255), 0, 255).astype(np.uint8)
    return Image.fromarray(image)


def box_frame(alpha, size, background):
    # Box and mark in warm white over a coal black drop shadow, like the row's UI Shadow (2 px down at 22 px).
    box = np.asarray(Image.open(BOX_PATH).convert("RGBA").resize((SIZE, SIZE), Image.LANCZOS))[..., 3] / 255
    shape = np.maximum(box, alpha)
    frame = Image.new("RGBA", (SIZE, SIZE), background)
    shadow_offset = round(2 * SIZE / ON_SCREEN)
    shadow = np.zeros_like(shape)
    shadow[shadow_offset:] = shape[:-shadow_offset]
    frame.alpha_composite(tinted(shadow, SHADOW))
    frame.alpha_composite(tinted(box, WARM_WHITE))
    frame.alpha_composite(tinted(alpha, WARM_WHITE))
    return frame.resize((size, size), Image.LANCZOS)


def write_preview(coverage, order):
    progresses = [0.1, 0.25, 0.4, 0.55, 0.7, 0.85, 1.0]
    large, small, pad = 160, ON_SCREEN, 16
    backgrounds = [(36, 34, 32, 255), (196, 186, 168, 255)]
    width = pad + len(progresses) * (large + pad)
    height = pad + large + pad + len(backgrounds) * (small * 4 + pad)
    sheet = Image.new("RGBA", (width, height), (24, 23, 22, 255))
    for i, progress in enumerate(progresses):
        x = pad + i * (large + pad)
        alpha = drawn_alpha(coverage, order, progress)
        sheet.paste(box_frame(alpha, large, backgrounds[0]), (x, pad))
        # The size it shows at in game, blown up 4x without smoothing so the pixels can be judged.
        for j, background in enumerate(backgrounds):
            tiny = box_frame(alpha, small, background).resize((small * 4, small * 4), Image.NEAREST)
            sheet.paste(tiny, (x + (large - small * 4) // 2, pad + large + pad + j * (small * 4 + pad)))
    PREVIEW_PATH.parent.mkdir(parents=True, exist_ok=True)
    sheet.save(PREVIEW_PATH)


def main():
    rng = np.random.default_rng(SEED)
    path, t = scribble_path(rng)
    coverage, order = rasterize(path, t, rng)

    image = np.zeros((SIZE, SIZE, 4), np.uint8)
    image[..., 0] = np.round(np.clip(order, 0, 1) * 255).astype(np.uint8)
    image[..., 3] = np.round(coverage * 255).astype(np.uint8)
    Image.fromarray(image).save(OUT_PATH)
    write_preview(coverage, order)
    print(OUT_PATH)
    print(PREVIEW_PATH)


if __name__ == "__main__":
    main()

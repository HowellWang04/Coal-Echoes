"""Replace the old tab shadow stripe with the new one in existing screenshots.

The UI blends in linear space. From captures over black and white backgrounds, each pixel of the sidebar is
an affine function of the background behind it: out = k * bg + E (separately for the old and the new tab
texture). For a screenshot pixel P in the stripe: bg = (P - E_old) / k_old, P_new = k_new * bg + E_new.
An optional overlay drawn on top (the backpack inspect dim) is affine too: P = X * (1 - d) + D * d; d and D are
fitted on the opaque tab bodies, where X is known.

    python -I tabfix_apply.py <captures dir> <state> <screenshot> <out> <scale> [overlay]
scale: 1 for a crop of the 4K frame, 0.5 for a 1920 x 1080 frame. The screenshot is located against the
capture by matching the opaque tab bodies.
"""
import sys
import numpy as np
from PIL import Image

CAP, STATE, SRC, OUT, SCALE = sys.argv[1], sys.argv[2], sys.argv[3], sys.argv[4], float(sys.argv[5])
OVERLAY = len(sys.argv) > 6 and sys.argv[6] == 'overlay'


def lin(c):
    return np.where(c <= 0.04045, c / 12.92, ((c + 0.055) / 1.055) ** 2.4)


def srgb(c):
    c = np.clip(c, 0, 1)
    return np.where(c <= 0.0031308, c * 12.92, 1.055 * c ** (1 / 2.4) - 0.055)


def load(name):
    im = Image.open(f"{CAP}/{STATE}_{name}.png").convert('RGB')
    if SCALE != 1:
        im = im.resize((round(im.width * SCALE), round(im.height * SCALE)), Image.LANCZOS)
    return lin(np.asarray(im).astype(np.float64) / 255)


ob, ow, nb, nw = load('old_black'), load('old_white'), load('new_black'), load('new_white')
k_old, E_old = ow - ob, ob
k_new, E_new = nw - nb, nb

H, W = ob.shape[:2]
# Stripe: where the old and new layers differ, left of the icons (the guide pulse moves them between captures).
xmax = int(640 * SCALE)
diff = np.abs(k_old - k_new).max(2) + np.abs(E_old - E_new).max(2)
mask = diff > 1.5 / 255
mask[:, xmax:] = False
mask &= np.minimum(k_old.min(2), k_new.min(2)) > 0.3     # only the see-through shadow, never the opaque tab or its icon
# Opaque tab bodies, used to locate the screenshot: almost no background shows through.
body = (k_old.max(2) < 0.02)
body[:, xmax + int(60 * SCALE):] = False
ys, xs = np.where(body)
if len(xs) > 4000:      # a sample is enough to locate the screenshot
    pick = np.random.default_rng(0).choice(len(xs), 4000, replace=False)
    ys, xs = ys[pick], xs[pick]

shot_img = Image.open(SRC).convert('RGB')
P = lin(np.asarray(shot_img).astype(np.float64) / 255)
sh, sw = P.shape[:2]

# Find the offset (dx, dy): capture pixel (x, y) is screenshot pixel (x - dx, y - dy).
ref = E_old[ys, xs]
best = None
search = range(-6, 7) if (sh, sw) == (H, W) else None
if len(sys.argv) > 8:
    cands, search = [(int(sys.argv[7]), int(sys.argv[8]))], ()
elif search is None:      # a crop: search the full range coarsely, then refine
    cands = [(dx, dy) for dx in range(0, W - sw + 1, 4) for dy in range(0, H - sh + 1, 4)]
else:
    cands = [(dx, dy) for dx in search for dy in search]


def score(dx, dy):
    sx, sy = xs - dx, ys - dy
    ok = (sx >= 0) & (sx < sw) & (sy >= 0) & (sy < sh)
    if ok.sum() < 0.8 * len(xs):
        return None
    a, b = P[sy[ok], sx[ok]], ref[ok]
    if OVERLAY:      # fit the dim per channel before comparing
        err = 0
        for c in range(3):
            A = np.vstack([b[:, c], np.ones(len(b))]).T
            sol, res, *_ = np.linalg.lstsq(A, a[:, c], rcond=None)
            err += np.mean((A @ sol - a[:, c]) ** 2)
        return err
    return np.mean((a - b) ** 2)


for dx, dy in cands:
    s = score(dx, dy)
    if s is not None and (best is None or s < best[0]):
        best = (s, dx, dy)
if search is None:
    _, bx, by = best
    for dx in range(bx - 4, bx + 5):
        for dy in range(by - 4, by + 5):
            s = score(dx, dy)
            if s is not None and s < best[0]:
                best = (s, dx, dy)
s, dx, dy = best
if len(sys.argv) > 8:      # offset found elsewhere (gradient cross-correlation for scaled crops)
    dx, dy = int(sys.argv[7]), int(sys.argv[8])
    s = score(dx, dy)
print('offset', dx, dy, 'body rms', round(float(np.sqrt(s)) * 255, 2), '/255 (linear)')

# overlay fit: P = X * m + q per channel
m, q = np.ones(3), np.zeros(3)
if OVERLAY:
    sx, sy = xs - dx, ys - dy
    ok = (sx >= 0) & (sx < sw) & (sy >= 0) & (sy < sh)
    for c in range(3):
        A = np.vstack([ref[ok, c], np.ones(ok.sum())]).T
        (m[c], q[c]), *_ = np.linalg.lstsq(A, P[sy[ok], sx[ok], c], rcond=None)
    print('overlay m', m.round(3), 'q', q.round(4))

out = P.copy()
my, mx = np.where(mask)
sx, sy = mx - dx, my - dy
ok = (sx >= 0) & (sx < sw) & (sy >= 0) & (sy < sh)
my, mx, sx, sy = my[ok], mx[ok], sx[ok], sy[ok]
X = (P[sy, sx] - q) / m
ko = np.maximum(k_old[my, mx], 1e-3)
bg = np.clip((X - E_old[my, mx]) / ko, 0, 1)
Xn = k_new[my, mx] * bg + E_new[my, mx]
out[sy, sx] = Xn * m + q
final = np.asarray(shot_img).copy()          # every pixel outside the stripe stays byte-identical
final[sy, sx] = (srgb(out[sy, sx]) * 255 + 0.5).astype(np.uint8)
changed = np.abs(final.astype(int) - np.asarray(shot_img).astype(int)).max(2)
print('pixels changed', int((changed > 0).sum()), 'max change', int(changed.max()))
Image.fromarray(final).save(OUT)

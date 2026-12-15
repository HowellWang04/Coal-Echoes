"""Swap the old Industrial Harbour street lamps in the finished Group Photo images for the wooden
pole lamps, without re-rendering the whole background (the scene has changed too much since).
Inputs are five renders of the same 1980 shot in ../Background/LampPatch/: lamps_old.png (the old
lamps put back at their old transforms), lamps_none.png, lamps_new.png, and the two lamp renders
again with the lamps casting no shadows (_noshadow). Comparing a lamp render with its no-shadow
twin gives the lamp's shadow as a brightness ratio; comparing the no-shadow render with
lamps_none.png gives the lamp itself.
The old lamps' shadows are divided out of the original and the new lamps' shadows multiplied in,
so the shadows land on the original's ground and not on whatever the scene has there now. The new
lamp's own pixels come from lamps_new.png through a per-channel affine map fitted on the old lamp
that stood at the same place (same depth, same haze; the renders are clearer than the original).
Background left bare where only an old lamp was comes from lamps_none.png, matched to the local
mean and spread of the original around it. New shadows are kept only next to the lamps and where
the scene still matches the original, since elsewhere they would fall on things the original lacks.
The change then goes onto the clean background and onto the color composite outside the people.
The generated image gets the patched lamp area, aligned with SIFT and a homography and matched to
its local tones.
The images as they were before the patch are kept in ../Background/LampPatch/before/ on the first
run and always read from there, so running it again does not stack.
Usage: python patch_street_lamps.py
"""
import os
import shutil
import cv2
import numpy as np

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.dirname(HERE)
BG = os.path.join(ROOT, 'Background')
GEN = os.path.join(ROOT, 'Generated')
LAMP_DIFF = 4          # anything that changes more is the lamp, its shadow or its wires
PEOPLE_DIFF = 20       # composite against the clean background

BEFORE = os.path.join(BG, 'LampPatch', 'before')
TARGETS = {'gate_d16_y5_f42.png': BG, 'gate_d16_y5_f42_clean.png': BG,
           'group-photo-v2-composite.png': GEN, 'group-photo-v2-clean.png': GEN}
os.makedirs(BEFORE, exist_ok=True)
for name, folder in TARGETS.items():
    if not os.path.exists(os.path.join(BEFORE, name)):
        shutil.copy2(os.path.join(folder, name), os.path.join(BEFORE, name))

read = lambda p: cv2.imread(p).astype(np.float32)
orig = read(os.path.join(BEFORE, 'gate_d16_y5_f42.png'))
old, old_ns, none, new, new_ns = (read(os.path.join(BG, 'LampPatch', 'lamps_%s.png' % v))
                                  for v in ('old', 'old_noshadow', 'none', 'new', 'new_noshadow'))
blur = lambda im, s: cv2.GaussianBlur(im, (0, 0), s)

# Render noise (fog, shadow filtering) flickers a few levels between renders in small specks;
# lamps and their one-pixel wires are long connected pieces.
def changed(a, b):
    m = (np.abs(a - b).max(2) > LAMP_DIFF).astype(np.uint8)
    n, labels, stats, _ = cv2.connectedComponentsWithStats(m, connectivity=8)
    return np.isin(labels, 1 + np.flatnonzero(stats[1:, cv2.CC_STAT_AREA] >= 30))

lamp_old, lamp_new = changed(old_ns, none), changed(new_ns, none)
# The old lamp's outline fades into the background below the threshold; take a little more around it.
lamp_old_wide = cv2.dilate(lamp_old.astype(np.uint8), np.ones((5, 5), np.uint8)).astype(bool)

def shadow(lit, unlit, lamp):
    ratio = np.clip(lit / np.maximum(unlit, 1), .1, 1.2)
    ratio[~changed(lit, unlit) | lamp] = 1
    return ratio

# ---- shadows: old ones out ----
base = orig / shadow(old, old_ns, lamp_old_wide)

# ---- the clear render brought to the original's local tones ----
# Matching local mean and spread per channel takes care of both the haze, which lifts and flattens
# the distance, and the clearer render's stronger texture.
lamps_wide = cv2.dilate((lamp_old_wide | lamp_new).astype(np.uint8), np.ones((9, 9), np.uint8)).astype(bool)
valid = (~lamps_wide).astype(np.float32)
w = np.maximum(blur(valid, 12), 1e-3)[..., None]
mean = lambda im: blur(im * valid[..., None], 12) / w
mo, mn = mean(base), mean(none)
so = np.sqrt(np.maximum(mean(base ** 2) - mo ** 2, 1))
sn = np.sqrt(np.maximum(mean(none ** 2) - mn ** 2, 1))
none_local = mo + (none - mn) * np.minimum(so / sn, 2)

# ---- background behind the old lamps ----
bare = lamp_old_wide & ~lamp_new
base[bare] = none_local[bare]
# New shadows are kept only next to the lamps. Further out the wire shadows cross ground where the
# scene now has things the original did not (sandbags, pallets) and would land on the wrong shapes.
near_lamps = cv2.dilate(lamp_new.astype(np.uint8), np.ones((61, 61), np.uint8)).astype(bool)
scene_changed = cv2.dilate((np.abs(blur(none_local - base, 1.5)).max(2) > 12).astype(np.uint8), np.ones((15, 15), np.uint8)).astype(bool)

# ---- the new lamps ----
# The slope is the ratio of spreads rather than least squares: render noise lowers the correlation,
# and least squares would then flatten the lamp's contrast.
def fit(mask):
    x, y = old[mask], orig[mask]
    a = y.std(0) / np.maximum(x.std(0), 1e-3)
    return a, y.mean(0) - a * x.mean(0)

fit_all = fit(lamp_old)
n, labels = cv2.connectedComponents(cv2.dilate((lamp_old | lamp_new).astype(np.uint8), np.ones((41, 41), np.uint8)))
for i in range(1, n):
    region = labels == i
    put = lamp_new & region
    if not put.any():
        continue
    fitted = lamp_old & region
    a, b = fit(fitted) if fitted.sum() >= 300 else fit_all
    base[put] = new[put] * a + b
    ys, xs = np.nonzero(region)
    print('lamp group %d: x %d-%d y %d-%d, map fitted on %d old-lamp pixels, slope %s'
          % (i, xs.min(), xs.max(), ys.min(), ys.max(), fitted.sum(), np.round(a[::-1], 2)))

# ---- shadows: new ones in ----
new_shadow = shadow(new, new_ns, lamp_new)
new_shadow[(scene_changed | ~near_lamps) & ~lamp_new] = 1
patched = base * new_shadow
delta = patched - orig

save = lambda p, im: cv2.imwrite(p, np.clip(im + .5, 0, 255).astype(np.uint8))

# ---- backgrounds ----
clean_path = os.path.join(BG, 'gate_d16_y5_f42_clean.png')
clean_before = read(os.path.join(BEFORE, 'gate_d16_y5_f42_clean.png'))
save(os.path.join(BG, 'gate_d16_y5_f42.png'), orig + delta)
save(clean_path, clean_before + delta)
small = cv2.resize(np.clip(orig + delta + .5, 0, 255).astype(np.uint8), (1920, 1080), interpolation=cv2.INTER_AREA)
cv2.imwrite(os.path.join(BG, 'GroupPhoto_Background_1920.png'), small)

# ---- colour composite, people untouched ----
comp_path = os.path.join(GEN, 'group-photo-v2-composite.png')
comp = read(os.path.join(BEFORE, 'group-photo-v2-composite.png'))
people = (np.abs(comp - clean_before).max(2) > PEOPLE_DIFF).astype(np.uint8)
people = cv2.morphologyEx(people, cv2.MORPH_CLOSE, np.ones((9, 9), np.uint8))
people = cv2.dilate(people, np.ones((13, 13), np.uint8))
keep_out = 1 - cv2.GaussianBlur(people.astype(np.float32), (0, 0), 3)[..., None]
save(comp_path, comp + delta * keep_out)

# ---- generated image ----
gen_path = os.path.join(GEN, 'group-photo-v2-clean.png')
gen = read(os.path.join(BEFORE, 'group-photo-v2-clean.png'))
WORK = (1920, 1080)
full = orig.shape[1], orig.shape[0]
g8 = cv2.resize(gen, WORK, interpolation=cv2.INTER_CUBIC).astype(np.uint8)
r8 = cv2.resize(clean_before, WORK, interpolation=cv2.INTER_AREA).astype(np.uint8)
sift = cv2.SIFT_create(8000)
k1, d1 = sift.detectAndCompute(cv2.cvtColor(g8, cv2.COLOR_BGR2GRAY), None)
k2, d2 = sift.detectAndCompute(cv2.cvtColor(r8, cv2.COLOR_BGR2GRAY), None)
good = [m for m, o in cv2.BFMatcher().knnMatch(d1, d2, k=2) if m.distance < .75 * o.distance]
H, inl = cv2.findHomography(np.float32([k1[m.queryIdx].pt for m in good]), np.float32([k2[m.trainIdx].pt for m in good]), cv2.RANSAC, 2.0)
print('generated image aligned on %d of %d matches' % (inl.sum(), len(good)))
to_work = np.diag([WORK[0] / gen.shape[1], WORK[1] / gen.shape[0], 1])
to_full = np.diag([full[0] / WORK[0], full[1] / WORK[1], 1])
gen_to_full = to_full @ H @ to_work
# The generator redrew the old lamps a pixel or two off, so adding the change would leave their
# outlines. Instead the whole lamp area, widened, is replaced by the patched background brought to
# the generated image's local mean and spread.
gen_full = cv2.warpPerspective(gen, gen_to_full, full, flags=cv2.INTER_LINEAR, borderMode=cv2.BORDER_REPLICATE)
area = cv2.dilate((lamp_old | (np.abs(delta).max(2) > 2)).astype(np.uint8), np.ones((17, 17), np.uint8))
# The two are aligned pixel for pixel, so around each lamp a per-channel affine map is fitted on
# corresponding pixels outside the lamp area, the people and the red banner (whose saturation the
# generator changed, which would tint the poles).
src = orig + delta
src_gen = src.copy()
banner = (src[..., 2] > 1.4 * src[..., 1]) & (src[..., 2] > 80)
valid = (area == 0) & (people == 0) & ~cv2.dilate(banner.astype(np.uint8), np.ones((9, 9), np.uint8)).astype(bool)
n, labels, stats, _ = cv2.connectedComponentsWithStats(area)
for i in range(1, n):
    x, y, w, h = stats[i, :4]
    x0, y0, x1, y1 = max(0, x - 150), max(0, y - 150), min(full[0], x + w + 150), min(full[1], y + h + 150)
    sel = valid[y0:y1, x0:x1]
    xs, ys = src[y0:y1, x0:x1][sel], gen_full[y0:y1, x0:x1][sel]
    k = ys.std(0) / np.maximum(xs.std(0), 1e-3)
    src_gen[y0:y1, x0:x1] = src[y0:y1, x0:x1] * k + (ys.mean(0) - k * xs.mean(0))
alpha = blur(area.astype(np.float32), 2)[..., None] * keep_out
# Shrink first so thin wires average out, then map the working size back onto the generated frame.
shrink = lambda im: cv2.resize(im, WORK, interpolation=cv2.INTER_AREA)
back = np.linalg.inv(H @ to_work)
to_gen = lambda im: cv2.warpPerspective(im, back, (gen.shape[1], gen.shape[0]), flags=cv2.INTER_LINEAR)
alpha_gen = to_gen(shrink(alpha[..., 0]))[..., None]
src_small = to_gen(shrink(src_gen * alpha) ) / np.maximum(alpha_gen, 1e-3)
save(gen_path, gen * (1 - alpha_gen) + src_small * alpha_gen)
print('done')

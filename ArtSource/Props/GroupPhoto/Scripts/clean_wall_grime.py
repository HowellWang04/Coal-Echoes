"""Take the grime off the brick walls by the gate in the Group Photo background, so they look as
new as the repainted gate. The render keeps forty years of dark patches and streaks on the bricks:
the short boundary wall left of the gate never got the clean textures, and the piers' clean bricks
still carry a third of the stains. The scene has since moved on to the later levels (sandstorm,
posters, rubble), so the background cannot be rendered again as it was; this works on the image.
Each brick face is a quad. On it the smooth light (a blur wider than a brick) is replaced by a
plane fitted to it, so the light still falls off across the face but the patches are gone, while
the bricks, their mortar and their own colour differences stay. Nothing outside the faces changes.
The quads are in the 3840 x 2160 render. With --align-to <render>, the image is a redraw of the
render at another size (the generated people), and the quads are mapped onto it by SIFT.
Usage: python clean_wall_grime.py <in.png> <out.png> [--align-to <render.png>]
"""
import sys
import cv2
import numpy as np

RENDER = (3840, 2160)
# Corners clockwise from top left, in the render.
FACES = {
    'left wall':        [(0, 788), (330, 788), (330, 1368), (0, 1368)],
    'left pier front':  [(336, 655), (518, 662), (518, 1358), (336, 1358)],
    'right pier side':  [(2757, 718), (2790, 712), (2790, 1338), (2757, 1338)],
    'right pier front': [(2796, 712), (2912, 712), (2912, 1338), (2796, 1338)],
    'right wall':       [(2918, 780), (3263, 780), (3263, 1352), (2918, 1352)],
}
LIGHT_BLUR = 36      # render pixels; a brick is about 45 x 20
FEATHER = 3

args = sys.argv[1:]
align = None
if '--align-to' in args:
    i = args.index('--align-to')
    align = args[i + 1]
    del args[i:i + 2]
src, out = args
img = cv2.imread(src)
h, w = img.shape[:2]

if align:
    ref = cv2.imread(align)
    work = (1920, 1080)
    a = cv2.cvtColor(cv2.resize(ref, work, interpolation=cv2.INTER_AREA), cv2.COLOR_BGR2GRAY)
    b = cv2.cvtColor(cv2.resize(img, work, interpolation=cv2.INTER_CUBIC), cv2.COLOR_BGR2GRAY)
    sift = cv2.SIFT_create(8000)
    k1, d1 = sift.detectAndCompute(a, None)
    k2, d2 = sift.detectAndCompute(b, None)
    good = [m for m, n in cv2.BFMatcher().knnMatch(d1, d2, k=2) if m.distance < .75 * n.distance]
    H, inliers = cv2.findHomography(np.float32([k1[m.queryIdx].pt for m in good]),
                                    np.float32([k2[m.trainIdx].pt for m in good]), cv2.RANSAC, 2.0)
    print('aligned on %d of %d matches' % (inliers.sum(), len(good)))
    to_work = np.diag([work[0] / RENDER[0], work[1] / RENDER[1], 1])
    to_img = np.diag([w / work[0], h / work[1], 1])
    M = to_img @ H @ to_work
else:
    M = np.diag([w / RENDER[0], h / RENDER[1], 1])
scale = w / RENDER[0]

f = img.astype(np.float32) + 1
log = np.log(f)
yy, xx = np.mgrid[0:h, 0:w].astype(np.float32)
result = log.copy()
for name, quad in FACES.items():
    poly = cv2.perspectiveTransform(np.float32(quad)[None], M)[0]
    mask = np.zeros((h, w), np.uint8)
    cv2.fillPoly(mask, [np.round(poly).astype(np.int32)], 1)
    inner = cv2.erode(mask, np.ones((3, 3), np.uint8), iterations=max(1, round(FEATHER * scale))).astype(np.float32)
    sigma = LIGHT_BLUR * scale
    weight = cv2.GaussianBlur(inner, (0, 0), sigma)
    sel = inner > 0
    # Normalised blur: the smooth light on the face only, not bleeding in from what is around it.
    light = np.dstack([cv2.GaussianBlur(log[..., c] * inner, (0, 0), sigma) for c in range(3)]) / np.maximum(weight, 1e-4)[..., None]
    A = np.column_stack([np.ones(sel.sum()), xx[sel], yy[sel]])
    plane = np.zeros_like(log)
    for c in range(3):
        coef, *_ = np.linalg.lstsq(A, light[..., c][sel], rcond=None)
        plane[..., c] = coef[0] + coef[1] * xx + coef[2] * yy
    alpha = cv2.GaussianBlur(inner, (0, 0), max(.5, FEATHER * scale * .5))[..., None]
    result += (plane - light) * alpha * (weight[..., None] > 1e-4)
    print('%s: %d px, patches up to %.0f%% darker' % (name, sel.sum(), 100 * (1 - np.exp((light - plane)[sel].min()))))

cv2.imwrite(out, np.clip(np.exp(result) - 1 + .5, 0, 255).astype(np.uint8))
print('saved', out, (w, h))

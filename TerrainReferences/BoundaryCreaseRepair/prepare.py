"""Smooth the slope creases left at earlier solve boundaries.

Works on the correction field c = terrain minus measured DEM mix. The measured
relief itself is never touched. A crease is a thin ridge of curvature in c
along a former solve boundary. Only that excess curvature, measured inside a
strip around the line against the background curvature just outside it, is
spread over a Gaussian (60 m for sharp creases, 100 m for the rounded one).
The height change is the inverse Laplacian of (spread minus original), so the
background bending of the fragment mixing zones is left as it was. The change
is faded out 500 to 900 m from the lines, and is zero at the factory lock and
on and beside the roads and the tunnel sculpting, where the old crease stays.

1. NativeDEMOnly fixed every sample owned by a single DEM fragment outside the
   former 800 m band and solved the rest: heights matched at that boundary but
   slopes did not, a sharp kink. Taken from NativeDEMOnly's own correction,
   which is smooth everywhere else, so no prefilter is needed.
2. The former fixed core boundary (24 m outside the old polygon).
   FactoryOnlyProtection released it with a 40 m soft pull to the old heights,
   which rounded the crease but kept it. Taken from the current surface after
   part 1, low-passed at 10 m so finer relief stays as it is.
"""
from pathlib import Path
import sys, os, json
ROOT = Path(__file__).resolve().parent
PROJECT = ROOT.parents[1]
OLD = ROOT.parent / 'NativeDEMOnly'
FO = ROOT.parent / 'FactoryOnlyProtection'
sys.path.insert(0, str(PROJECT / 'Library/GradientTerrainExampleTools/python-deps'))
import numpy as np
from scipy.ndimage import distance_transform_edt, gaussian_filter, binary_dilation
from scipy.fft import dstn, idstn

def smooth(t):
    t = np.clip(t, 0, 1)
    return t*t*t*(t*(t*6-15)+10)

N, STEP, X0, Z0 = 3073, 2., -4996.00049, -3986.
SIGMA = 60.          # metres, width a sharp crease's curvature is spread over
CORE_SIGMA = 100.    # metres, the same for the rounded former core boundary
x = X0 + np.arange(N)[None, :]*STEP
z = Z0 + np.arange(N)[:, None]*STEP

def laplacian(f):
    out = np.zeros_like(f)
    out[1:-1, 1:-1] = (f[2:, 1:-1] + f[:-2, 1:-1] + f[1:-1, 2:] + f[1:-1, :-2] - 4*f[1:-1, 1:-1])/STEP**2
    return out

n = N - 2
k = np.arange(1, n + 1)
eig = (2*np.cos(np.pi*k/(n + 1)) - 2)/STEP**2
eig = eig[:, None] + eig[None, :]
def inverse_laplacian(r):
    """Exact inverse of the 5-point Laplacian, zero on the map border."""
    out = np.zeros_like(r)
    out[1:-1, 1:-1] = idstn(dstn(r[1:-1, 1:-1], type=1)/eig, type=1)
    return out

def spread(c, line, strip_m, background_m, sigma, weight=1.):
    """Height change that spreads the curvature ridge along `line` over `sigma`."""
    line = line.copy()
    line[:2] = line[-2:] = False
    line[:, :2] = line[:, -2:] = False
    curvature = laplacian(c)
    strip = distance_transform_edt(~line)*STEP <= strip_m
    outside = (~strip).astype(np.float64)
    s = background_m/STEP
    background = gaussian_filter(curvature*outside, s)/np.maximum(gaussian_filter(outside, s), 1e-6)
    ridge = (curvature - background)*strip*weight
    return inverse_laplacian(gaussian_filter(ridge, sigma/STEP, truncate=4.) - ridge)

# Part 1: NativeDEMOnly solve boundaries (sharp kinks).
free = np.load(OLD/'free.npy')
keep = np.load(OLD/'keep.npy')
c1 = np.load(OLD/'candidate.npy').astype(np.float64) - np.load(OLD/'native.npy').astype(np.float64)
line1 = np.zeros((N, N), bool)
for axis in (0, 1):
    a = np.swapaxes(free, 0, axis)
    kk = np.swapaxes(keep, 0, axis)
    l = np.swapaxes(line1, 0, axis)
    edge = (a[1:] != a[:-1]) & (kk[1:] > 0) & (kk[:-1] > 0)
    l[1:] |= edge
    l[:-1] |= edge
line1 &= ~binary_dilation(keep == 0, iterations=3)   # the former core edge is part 2
delta1 = spread(c1, line1, strip_m=6, background_m=20, sigma=SIGMA)

# Part 2: the former fixed core boundary, kept away from the factory and roads.
factory = json.loads((FO/'factory.json').read_text())
factory_distance = np.hypot(x - factory['x'], z - factory['z']) - factory['radius']
keep_factory = smooth((factory_distance - 40)/120)   # zero within 40 m of the lock
# The highway and gate roads are meshes laid on the terrain, and the tunnel work
# after FactoryOnlyProtection sculpted the ground around them: leave both alone.
sculpted = np.zeros((N, N), bool)
roads = np.array(json.loads((ROOT/'road-vertices.json').read_text(encoding='utf-8-sig'))['pts'])
sculpted[np.clip(np.round((roads[:, 2] - Z0)/STEP).astype(int), 0, N-1), np.clip(np.round((roads[:, 0] - X0)/STEP).astype(int), 0, N-1)] = True
for t in json.loads((ROOT/'before.json').read_text(encoding='utf-8-sig'))['terrains']:
    tn = t['res']; s = t['size'][0]/(tn - 1)
    if tn != 1025:
        continue   # Draft only mirrors Main; a few Draft-only samples were a sync fix, not sculpting
    now = np.fromfile(ROOT/'Before'/f"{t['name']}.height.f32", np.float32).reshape(tn, tn)
    old = np.fromfile(FO/'After'/f"{t['name']}.height.f32", np.float32).reshape(tn, tn)
    zz, xx = np.nonzero(np.abs(now - old)*t['size'][1] > .01)
    sculpted[np.clip(np.round((t['p'][2] + zz*s - Z0)/STEP).astype(int), 0, N-1), np.clip(np.round((t['p'][0] + xx*s - X0)/STEP).astype(int), 0, N-1)] = True
# The change needed there is large, so it fades in gently to avoid a new bend.
keep_sculpted = smooth((distance_transform_edt(~sculpted)*STEP - 20)/200)   # zero within 20 m
protect = keep_factory*keep_sculpted
core_fixed = keep == 0
line2 = (core_fixed & binary_dilation(~core_fixed)) | (~core_fixed & binary_dilation(core_fixed))
c2 = np.load(FO/'candidate.npy').astype(np.float64) + delta1 - np.load(FO/'native.npy').astype(np.float64)
c2 = gaussian_filter(c2, 10/STEP, mode='nearest', truncate=4.)
# The rounded crease is a ~300 m ramp with a bend at each shoulder, so the
# strip covers both shoulders and they are spread wider than part 1.
delta2 = spread(c2, line2, strip_m=200, background_m=150, sigma=CORE_SIGMA, weight=protect)

# The inverse Laplacian leaves a few centimetres far out: end it 500 to 900 m
# from the lines, and keep the factory and the roads exactly as they are.
distance = np.minimum(distance_transform_edt(~line1), distance_transform_edt(~line2))*STEP
delta = ((delta1 + delta2)*protect*smooth((900 - distance)/400)).astype(np.float32)
delta[np.abs(delta) < .01] = 0   # below Terrain height storage precision (~1.7 cm)
np.save(ROOT/'line.npy', line1)
np.save(ROOT/'line_core.npy', line2)
np.save(ROOT/'delta.npy', delta)
np.save(ROOT/'delta_parts.npy', np.stack([delta1, delta2]).astype(np.float32))
meta = dict(resolution=N, spacing_m=STEP, extent_xz=[X0, X0+(N-1)*STEP, Z0, Z0+(N-1)*STEP],
            sigma_m=[SIGMA, CORE_SIGMA], strips_m=[6, 200], part2_detail_kept_below_m=10, faded_out_m=[500, 900],
            factory_untouched_within_m=40, roads_untouched_within_m=20, roads_fade_m=200,
            line_samples=[int(line1.sum()), int(line2.sum())],
            changed_samples=int(np.count_nonzero(delta)),
            max_raise_m=float(delta.max()), max_lower_m=float(delta.min()),
            part_max_abs_m=[float(np.abs(delta1).max()), float(np.abs(delta2).max())],
            sources=['NativeDEMOnly candidate minus native (fragment boundaries)',
                     'FactoryOnlyProtection candidate plus part 1 minus native (former core boundary)'])
(ROOT/'metadata.json').write_text(json.dumps(meta, indent=2))
print(json.dumps(meta), flush=True)

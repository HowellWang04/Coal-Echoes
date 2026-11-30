"""Sample the smooth height change on every Unity grid that stores heights.

Outputs are additive changes in normalized Terrain units (metres / 1100), so the
apply step adds them to whatever the live heights are after its hash check.
"""
from pathlib import Path
import sys, json
ROOT = Path(__file__).resolve().parent
PROJECT = ROOT.parents[1]
sys.path.insert(0, str(PROJECT / 'Library/GradientTerrainExampleTools/python-deps'))
import numpy as np
from scipy.ndimage import map_coordinates, binary_dilation

meta = json.loads((ROOT/'metadata.json').read_text())
S = meta['spacing_m']; X0, X1, Z0, Z1 = meta['extent_xz']
delta = np.load(ROOT/'delta.npy').astype(np.float64)
before = json.loads((ROOT/'before.json').read_text(encoding='utf-8-sig'))
HEIGHT = 1100.
out = ROOT/'Prepared'; out.mkdir(exist_ok=True)

def sample(xs, zs):
    gx, gz = np.meshgrid(xs, zs)
    return map_coordinates(delta, [(gz - Z0)/S, (gx - X0)/S], order=1, mode='constant', cval=0)

# Height source matrices (TerrainHeightSource: world origin = MapMagic position + node offset).
src = before['source']
for lod in ('main', 'draft'):
    n = src[lod]['size']; spacing = src['size'] / (n - 1)
    ox, oz = src['origin']
    d = sample(ox + np.arange(n)*spacing, oz + np.arange(n)*spacing)
    (d/HEIGHT).astype(np.float32).tofile(out/f'{lod}_delta.f32')

records = []
for t in before['terrains']:
    name, n, a = t['name'], t['res'], t['alpha']
    px, _, pz = t['p']; size = t['size'][0]
    d = sample(px + np.arange(n)*size/(n - 1), pz + np.arange(n)*size/(n - 1))
    changed = np.abs(d) > 1e-4
    rec = dict(name=name, res=n, changed=int(changed.sum()), max_raise_m=float(d.max()), max_lower_m=float(d.min()))
    if changed.any():
        (d/HEIGHT).astype(np.float32).tofile(out/f'{name}.delta.f32')
        # Materials follow slope: repaint where heights move, plus a 32 m halo.
        halo = max(1, int(np.ceil(32/(size/(n - 1)))))
        mask = binary_dilation(changed, iterations=halo)
        ax, az = np.meshgrid((np.arange(a) + .5)*size/a, (np.arange(a) + .5)*size/a)
        paint = map_coordinates(mask.astype(float), [az*(n - 1)/size, ax*(n - 1)/size], order=0) > 0
        # Materials changed since FactoryOnlyProtection (tunnel work, factory ground
        # layers) may be hand-made: never repaint them.
        touched = ROOT/'Before'/f'{name}.touched.u8'
        if touched.exists():
            kept = np.fromfile(touched, np.uint8).reshape(a, a) > 0
            rec['touched_kept'] = int((paint & kept).sum())
            paint &= ~kept
        paint.astype('u1').tofile(out/f'{name}.paint.u8')
        rec['paint_pixels'] = int(paint.sum())
    records.append(rec)
(ROOT/'prepared.json').write_text(json.dumps(records, indent=2))
changed = [r for r in records if r['changed']]
print(json.dumps(dict(terrains=len(records), changed=len(changed), names=[r['name'] for r in changed],
                      max_raise_m=max(r['max_raise_m'] for r in records), max_lower_m=min(r['max_lower_m'] for r in records)), indent=1))

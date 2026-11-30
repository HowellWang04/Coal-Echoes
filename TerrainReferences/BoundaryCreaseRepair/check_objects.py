"""Which scene objects sit where the terrain will move."""
from pathlib import Path
import sys, json
ROOT = Path(__file__).resolve().parent
PROJECT = ROOT.parents[1]
sys.path.insert(0, str(PROJECT / 'Library/GradientTerrainExampleTools/python-deps'))
import numpy as np
from scipy.ndimage import map_coordinates

meta = json.loads((ROOT/'metadata.json').read_text())
S = meta['spacing_m']; X0, X1, Z0, Z1 = meta['extent_xz']
delta = np.load(ROOT/'delta.npy')
objects = json.loads((ROOT/'scene-objects.json').read_text(encoding='utf-8-sig'))

def max_change(cx, cz, ex, ez):
    """Largest |delta| under an object's footprint (sampled every 4 m)."""
    xs = np.arange(cx - ex, cx + ex + 4, 4); zs = np.arange(cz - ez, cz + ez + 4, 4)
    if xs.size * zs.size > 40000:
        return None
    gx, gz = np.meshgrid(xs, zs)
    v = map_coordinates(delta, [(gz - Z0)/S, (gx - X0)/S], order=1, mode='constant', cval=0)
    return float(np.abs(v).max())

report = {}
for kind in ('renderers', 'colliders'):
    hits = []
    for o in objects[kind]:
        cx, _, cz = o['c']; ex, _, ez = o['e']
        if max(ex, ez) > 3000:      # sky domes, volumes spanning the map
            continue
        m = max_change(cx, cz, ex, ez)
        if m is not None and m > 0.05:
            hits.append(dict(path=o['p'], active=o['active'], max_change_m=round(m, 2), center=[round(cx), round(cz)], extent=[round(ex), round(ez)]))
    hits.sort(key=lambda h: -h['max_change_m'])
    report[kind] = hits
spl = []
for s in objects['splines']:
    pts = np.array(s['pts']) if s['pts'] else np.zeros((0, 3))
    if len(pts):
        v = map_coordinates(delta, [(pts[:, 2] - Z0)/S, (pts[:, 0] - X0)/S], order=1, mode='constant', cval=0)
        spl.append(dict(path=s['path'] if 'path' in s else s['p'], knots=len(pts), max_change_m=round(float(np.abs(v).max()), 3)))
report['splines'] = spl
(ROOT/'object-check.json').write_text(json.dumps(report, indent=1, ensure_ascii=False))
for kind in ('renderers', 'colliders'):
    print(kind, len(report[kind]))
    for h in report[kind][:40]:
        print('  ', h)
print('splines')
for s in spl:
    print('  ', s)

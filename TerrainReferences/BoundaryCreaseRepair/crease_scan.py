"""Mask-independent crease scan of (terrain minus measured DEM mix).

The measured DEM is natural relief, so the difference to the final terrain
should bend only gradually. A line where it bends sharply is an artificial
crease, whichever earlier step produced it. The bend is reported as the slope
change across 30 m, in degrees.
"""
from pathlib import Path
import sys, os, json
ROOT = Path(__file__).resolve().parent
PROJECT = ROOT.parents[1]
sys.path.insert(0, str(PROJECT / 'Library/GradientTerrainExampleTools/python-deps'))
os.environ['MPLCONFIGDIR'] = str(ROOT/'plot-cache')
import numpy as np
import matplotlib
matplotlib.use('Agg')
import matplotlib.pyplot as plt
from scipy.ndimage import gaussian_filter, gaussian_gradient_magnitude, label

meta = json.loads((ROOT/'metadata.json').read_text())
N, S = meta['resolution'], meta['spacing_m']
X0, X1, Z0, Z1 = meta['extent_xz']
fo = ROOT.parent/'FactoryOnlyProtection'
native = np.load(fo/'native.npy').astype(np.float64)
before = np.load(fo/'candidate.npy').astype(np.float64)
after = before + np.load(ROOT/'delta.npy')
fac = json.loads((fo/'factory.json').read_text())
x = X0 + np.arange(N)[None, :]*S; z = Z0 + np.arange(N)[:, None]*S
outside = (np.hypot(x - fac['x'], z - fac['z']) > fac['radius'] + 120)
outside[:30] = outside[-30:] = False; outside[:, :30] = outside[:, -30:] = False

def bend(h):
    """Largest slope change across 30 m, from the Hessian of the smoothed difference."""
    c = gaussian_filter(h - native, 8/S)
    gz, gx = np.gradient(c, S)
    gzz, gzx = np.gradient(gz, S)
    _, gxx = np.gradient(gx, S)
    tr, det = gxx + gzz, gxx*gzz - gzx*gzx
    lam = np.abs(tr/2) + np.sqrt(np.maximum(tr*tr/4 - det, 0))
    return np.degrees(np.arctan(lam*30))

bb, ba = bend(before), bend(after)
report = {}
for name, b in (('before', bb), ('after', ba)):
    m = (b > 3) & outside
    lab, n = label(m, structure=np.ones((3, 3)))
    sizes = np.bincount(lab.ravel())[1:]
    long_lines = []
    for i in np.flatnonzero(sizes > 400) + 1:
        zz, xx = np.nonzero(lab == i)
        ext = max(np.ptp(xx), np.ptp(zz))*S
        area = sizes[i-1]*S*S
        long_lines.append(dict(samples=int(sizes[i-1]), length_m=round(float(ext)), mean_width_m=round(float(area/max(ext, 1))),
                               x=[round(X0 + xx.min()*S), round(X0 + xx.max()*S)], z=[round(Z0 + zz.min()*S), round(Z0 + zz.max()*S)],
                               p90_deg=round(float(np.percentile(b[lab == i], 90)), 1)))
    long_lines.sort(key=lambda r: -r['length_m'])
    report[name] = dict(samples_over_3deg=int(m.sum()), samples_over_6deg=int(((b > 6) & outside).sum()), regions=long_lines[:20])
(ROOT/'crease-scan.json').write_text(json.dumps(report, indent=1))
print(json.dumps({k: {kk: vv for kk, vv in v.items() if kk != 'regions'} for k, v in report.items()}))
for r in report['after']['regions']:
    print('after', r)

fig, axes = plt.subplots(1, 2, figsize=(24, 12), layout='constrained')
for ax, b, title in zip(axes, [bb, ba], ['before repair', 'after repair (offline)']):
    ax.imshow(np.where(outside, b, np.nan), origin='lower', extent=[X0, X1, Z0, Z1], cmap='magma', vmin=0, vmax=8)
    ax.contour(np.linspace(X0, X1, N)[::4], np.linspace(Z0, Z1, N)[::4], (b*outside)[::4, ::4], [3], colors=['#4cc9f0'], linewidths=.5)
    ax.set_title('slope change across 30 m in (terrain minus measured DEM), deg, ' + title + '; blue = 3 deg')
fig.savefig(ROOT/'crease_scan.png', dpi=60)

# Same pixels, before vs after, for every region still above 3 degrees after the repair.
m = (ba > 3) & outside
lab, n = label(m, structure=np.ones((3, 3)))
sizes = np.bincount(lab.ravel())[1:]
print('region (after)                          p90 before -> after   worse samples')
for i in np.argsort(-sizes)[:20] + 1:
    if sizes[i-1] < 2000:
        break
    sel = lab == i
    zz, xx = np.nonzero(sel)
    worse = int(((ba > bb + 1) & sel).sum())
    print(f'X {round(X0 + xx.min()*S):6d}..{round(X0 + xx.max()*S):6d} Z {round(Z0 + zz.min()*S):6d}..{round(Z0 + zz.max()*S):6d}  '
          f'{np.percentile(bb[sel], 90):5.1f} -> {np.percentile(ba[sel], 90):5.1f}   {worse}')

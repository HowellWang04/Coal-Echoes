"""Offline preview: hillshade crops and the portfolio 3D view, before and after."""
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
from matplotlib.colors import LightSource, LinearSegmentedColormap

meta = json.loads((ROOT/'metadata.json').read_text())
N, S = meta['resolution'], meta['spacing_m']
X0, X1, Z0, Z1 = meta['extent_xz']
before = np.load(ROOT.parent/'FactoryOnlyProtection/candidate.npy').astype(np.float64)
delta = np.load(ROOT/'delta.npy').astype(np.float64)
after = before + delta
light = LightSource(315, 35)

crops = [('East line through Tile 2,0', (-1500, -300, -1300, 100)),
         ('East corner at Z -2250', (-1300, 100, -2900, -1700)),
         ('North line', (-3200, -1600, 900, 2100)),
         ('South-west corner', (-3900, -2500, -3986, -2900))]
fig, axes = plt.subplots(2, 4, figsize=(28, 14), layout='constrained')
for col, (title, (xa, xb, za, zb)) in enumerate(crops):
    ia, ib = int((za - Z0)/S), int((zb - Z0)/S)
    ja, jb = int((xa - X0)/S), int((xb - X0)/S)
    for row, (label, h) in enumerate([('before', before), ('after', after)]):
        ax = axes[row, col]
        ax.imshow(light.hillshade(h[ia:ib, ja:jb], vert_exag=2, dx=S, dy=S), cmap='gray', origin='lower',
                  extent=[X0 + ja*S, X0 + jb*S, Z0 + ia*S, Z0 + ib*S])
        ax.set_title(f'{title} · {label}')
fig.savefig(ROOT/'preview_hillshade.png', dpi=60)
plt.close(fig)

palette = LinearSegmentedColormap.from_list('sand', ['#c09865', '#af916b', '#dbccae'])
x = np.linspace(X0, X1, N); z = np.linspace(Z0, Z1, N)
fig = plt.figure(figsize=(16, 8), layout='constrained')
ix = np.arange(36, 3037, 12); xx, zz = np.meshgrid(x[ix], z[ix])
for i, (h, title) in enumerate(zip([before, after], ['Before crease repair', 'After crease repair'])):
    ax = fig.add_subplot(1, 2, i+1, projection='3d'); yy = h[np.ix_(ix, ix)]
    colors = light.shade(yy, palette, dx=24, dy=24, vert_exag=1, vmin=-710, vmax=390, blend_mode='soft')
    ax.plot_surface(xx, zz, yy, facecolors=colors, shade=False, linewidth=0, antialiased=False, rcount=len(ix), ccount=len(ix))
    ax.set_box_aspect((6000, 6000, 1100)); ax.set_zlim(-710, 390); ax.view_init(42, -62); ax.set_title(title)
fig.savefig(ROOT/'preview_3d.png', dpi=130)
print('previews written')

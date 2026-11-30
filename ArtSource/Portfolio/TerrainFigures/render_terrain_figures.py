# Portfolio figures: the three top-down terrain stages and the square summit detail, both with the mine headframe.
# Run: python render_terrain_figures.py <repo> <Renders dir> <site_features.json>
import sys, os, json
from pathlib import Path
REPO = Path(sys.argv[1]).resolve(); OUT = Path(sys.argv[2]).resolve(); SITE = Path(sys.argv[3]).resolve()
OUT.mkdir(parents=True, exist_ok=True)
sys.path.insert(0, str(REPO / 'Library/GradientTerrainExampleTools/python-deps'))
os.environ['MPLCONFIGDIR'] = str(OUT / 'plot-cache')
import numpy as np
import matplotlib
matplotlib.use('Agg')
import matplotlib.pyplot as plt
from matplotlib.colors import LightSource, LinearSegmentedColormap, to_rgb
from matplotlib.lines import Line2D
from matplotlib.patches import Polygon, Rectangle
from scipy.ndimage import map_coordinates, gaussian_filter

plt.rcParams['font.sans-serif'] = ['Segoe UI']
nd = REPO/'TerrainReferences/NativeDEMOnly'
fo = REPO/'TerrainReferences/FactoryOnlyProtection'
rep = REPO/'TerrainReferences/BoundaryCreaseRepair'
site = json.loads(SITE.read_text(encoding='utf-8-sig'))
roads_mesh = np.array(json.loads((rep/'road-vertices.json').read_text(encoding='utf-8-sig'))['pts'])
xa, xb, za, zb = -2800, -1250, -2120, -570
PAD = 200
DA, DB, DC, DD = -2785, -2585, -1145, -945
S, X0, Z0 = 2.0, -4996.00049, -3986.0

def window(pad):
    ja, jb = int((xa - pad - X0)/S), int((xb + pad - X0)/S) + 1
    ia, ib = int((za - pad - Z0)/S), int((zb + pad - Z0)/S) + 1
    return ja, jb, ia, ib
ja, jb, ia, ib = window(0)
w = np.stack([np.load(nd/f'weight_{i}.npy', mmap_mode='r')[ia:ib, ja:jb] for i in range(4)])
s = np.stack([np.load(nd/f'source_{i}.npy', mmap_mode='r')[ia:ib, ja:jb] for i in range(4)]).astype(np.float64)
w = np.where(np.isfinite(s), w, -1)
raw = np.take_along_axis(s, np.argmax(w, axis=0)[None], 0)[0]
assert np.isfinite(raw).all()
xs = X0 + np.arange(ja, jb)*S; zs = Z0 + np.arange(ia, ib)*S

src = json.loads((rep/'before.json').read_text(encoding='utf-8-sig'))['source']
n = src['main']['size']; sp = src['size']/(n - 1); ox, oz = src['origin']
mats = {st: np.fromfile(rep/st/'main_height.f32', np.float32).reshape(n, n) for st in ('Before', 'After')}
def live(stage, gx, gz):
    return map_coordinates(mats[stage], [(gz - oz)/sp, (gx - ox)/sp], order=1, mode='nearest').astype(np.float64)*1100 - 710

# Crease strength on a padded window, then cut back to the panel.
pja, pjb, pia, pib = window(PAD)
pxs = X0 + np.arange(pja, pjb)*S; pzs = Z0 + np.arange(pia, pib)*S
pgx, pgz = np.meshgrid(pxs, pzs)
native = np.load(fo/'native.npy', mmap_mode='r')[pia:pib, pja:pjb].astype(np.float64)
def bend(h):
    c = gaussian_filter(h - native, 8/S)
    gz, gx = np.gradient(c, S); gzz, gzx = np.gradient(gz, S); _, gxx = np.gradient(gx, S)
    tr, det = gxx + gzz, gxx*gzz - gzx*gzx
    lam = np.abs(tr/2) + np.sqrt(np.maximum(tr*tr/4 - det, 0))
    return np.degrees(np.arctan(lam*30))
cut = (slice(ia - pia, ib - pia), slice(ja - pja, jb - pja))
fac = json.loads((fo/'factory.json').read_text())
gx, gz = np.meshgrid(xs, zs)
far_from_factory = np.hypot(gx - fac['x'], gz - fac['z']) > fac['radius'] + 120
# Roads, tunnel ground and station or tower pads are graded on purpose, so they are not creases.
from scipy.spatial import cKDTree
graded = np.vstack([roads_mesh[:, [0, 2]]] + [np.array(sp_['pts'])[:, :2] for sp_ in site['splines']])
pads = np.array([t['p'] for t in site['towers']] + [st['p'] for st in site['stations']])
pts = np.column_stack([gx.ravel(), gz.ravel()])
keep = (cKDTree(graded).query(pts)[0] > 25) & (cKDTree(pads).query(pts)[0] > 40)
keep = far_from_factory & keep.reshape(gx.shape)
crease = {st: np.where(keep, bend(live(st, pgx, pgz))[cut], 0) for st in ('Before', 'After')}
for st, b in crease.items():
    print(st, 'samples over 3 deg', int((b > 3).sum()), 'over 6 deg', int((b > 6).sum()))

ROAD, WALL, BUILD = '#5f5f5f', '#4a3b2c', '#e8603c'
CABLE, BOARD, PORTAL, LOOK, GATE = '#1d5fd1', '#7a3f12', '#111111', '#ffcc00', '#c0182c'
CREASE = '#e0218a'
towers = sorted(site['towers'], key=lambda t: t['name'])
stations = {st['name']: st for st in site['stations']}
route = [stations['CablewayFoothillStation']['p']] + [t['p'] for t in towers] + [stations['CablewaySummitStation']['p']]

def overlay(ax, big=False):
    for sp_ in site['splines']:
        p = np.array(sp_['pts']); ax.plot(p[:, 0], p[:, 1], color=ROAD, lw=0.8, solid_capstyle='round')
    ax.scatter(roads_mesh[:, 0], roads_mesh[:, 2], s=0.25, color=ROAD, lw=0)
    wp = np.array(site['wallPts']); ax.scatter(wp[:, 0], wp[:, 1], s=0.3, color=WALL, lw=0)
    for b in site['buildings']:
        x0, z0, x1, z1 = b['r']
        ax.add_patch(Rectangle((x0, z0), x1 - x0, z1 - z0, facecolor=BUILD + '55', edgecolor=BUILD, lw=0.5))
    r = np.array(route); ax.plot(r[:, 0], r[:, 1], color=CABLE, lw=1.0, zorder=5)
    t = np.array([t['p'] for t in towers]); ax.scatter(t[:, 0], t[:, 1], s=8, color='white', edgecolor=CABLE, lw=0.8, zorder=6)
    for st in stations.values():
        if big:
            x0, z0, x1, z1 = st['r']
            ax.add_patch(Rectangle((x0, z0), x1 - x0, z1 - z0, facecolor=CABLE + '40', edgecolor=CABLE, lw=1.0, zorder=6))
        else:
            ax.scatter(*st['p'], marker='s', s=16, color=CABLE, edgecolor='white', lw=0.6, zorder=7)
    bw = np.array(site['boardwalk']); ax.scatter(bw[:, 0], bw[:, 1], s=3 if big else 0.6, color=BOARD, lw=0, zorder=7)
    ax.scatter(*site['portal'], marker='^', s=60 if big else 18, color=PORTAL, edgecolor='white', lw=0.6, zorder=8)
    ax.scatter(*site['lookout'], marker='*', s=140 if big else 45, color=LOOK, edgecolor='black', lw=0.5, zorder=9)
    if big:      # headframe footprint, gangway and back stay at true size (a belt gallery too where the data has one)
        hf = site['headframe']
        for key, lw in (('gallery', 1.4), ('gangway', 0.9), ('stay', 0.9)):
            if key not in hf:
                continue
            p = np.array(hf[key]); ax.plot(p[:, 0], p[:, 1], color=PORTAL, lw=lw, solid_capstyle='butt', zorder=8)
        ax.add_patch(Polygon(hf['corners'], closed=True, facecolor='white', edgecolor=PORTAL, lw=0.9, zorder=9))
        c = np.mean(hf['corners'], axis=0)
        ax.annotate('Mine headframe', xy=c, xytext=(c[0] - 44, c[1] + 4), fontsize=6.3, ha='center', zorder=11,   # west of the station
                    arrowprops=dict(arrowstyle='-', lw=0.6, color='black', shrinkB=2),
                    bbox=dict(boxstyle='round,pad=0.2', facecolor='white', edgecolor='none', alpha=0.85))
    if not big:
        ax.scatter(*site['gate'], marker='D', s=12, color=GATE, edgecolor='white', lw=0.5, zorder=8)

cmap = LinearSegmentedColormap.from_list('terrain_coal', ['#aa865a', '#d0ae7a', '#96826b', '#ded4bb'])
light = LightSource(315, 40)
def relief(ax, h, d, x, z, cr=None):
    rgb = light.shade(h, cmap, vmin=-710, vmax=290, dx=d, dy=d, vert_exag=1, blend_mode='soft')[..., :3]
    if cr is not None:      # crease highlight, fading in from 3 to 7 degrees
        a = np.clip((cr - 3)/4, 0, 1)[..., None]*0.85
        rgb = rgb*(1 - a) + np.array(to_rgb(CREASE))*a
    ax.imshow(rgb, origin='lower', extent=[x[0], x[-1], z[0], z[-1]])
    ax.set_xlim(x[0], x[-1]); ax.set_ylim(z[0], z[-1]); ax.set_xticks([]); ax.set_yticks([])
def scalebar(ax, x, z, bar, fs):
    span = x[-1] - x[0]; x0, y0 = x[-1] - 0.05*span - bar, z[-1] - 0.08*span
    ax.plot([x0, x0 + bar], [y0, y0], color='black', lw=1.6)
    ax.text(x0 + bar/2, y0 + 0.015*span, f'{bar} m', ha='center', va='bottom', fontsize=fs)

# Stages: 10.63 x 2.95 in, shown at 1063 x 295 px in Figma.
# Panels 1 and 2 are the plant; panel 3 is the Tile 2,0 line before and after the crease repair, where it shows without a colour layer.
AX, AZ = (-1300, -500), (-1300, -100)
axs_ = np.arange(AX[0], AX[1] + 1, 2.0); azs_ = np.arange(AZ[0], AZ[1] + 1, 2.0)
agx, agz = np.meshgrid(axs_, azs_)
west = LightSource(270, 25)
def relief_west(ax, h, x, z):
    ax.imshow(west.shade(h, cmap, vmin=-710, vmax=290, dx=S, dy=S, vert_exag=3, blend_mode='soft')[..., :3],
              origin='lower', extent=[x[0], x[-1], z[0], z[-1]])
    ax.set_xlim(x[0], x[-1]); ax.set_ylim(z[0], z[-1]); ax.set_xticks([]); ax.set_yticks([])
W_, H_ = 10.63, 2.95
fig = plt.figure(figsize=(W_, H_))
P, L, G = 2.56, 0.04, 0.08
for i, (h, title) in enumerate([(raw, '1  Raw stitch, heights from the survey'), (live('Before', gx, gz), '2  Gradient transition (Poisson)')]):
    ax = fig.add_axes([(L + i*(P + G))/W_, 0.06/H_, P/W_, P/H_])
    relief(ax, h, S, xs, zs); overlay(ax)
    ax.set_title(title, fontsize=8.5, pad=3)
    if i == 0: scalebar(ax, xs, zs, 500, 6.5)
    if i == 1: ax.add_patch(Rectangle((DA, DC), DB - DA, DD - DC, fill=False, edgecolor='black', lw=0.8, ls='--', zorder=10))
PA = P*2/3; ax0 = L + 2*(P + G) + 0.08
for k, (stage, tag) in enumerate([('Before', 'before'), ('After', 'after')]):
    ax = fig.add_axes([(ax0 + k*(PA + 0.05))/W_, 0.06/H_, PA/W_, P/H_])
    relief_west(ax, live(stage, agx, agz), axs_, azs_)
    ax.text(0.04, 0.97, tag, transform=ax.transAxes, fontsize=7, va='top', ha='left',
            bbox=dict(boxstyle='round,pad=0.25', facecolor='white', edgecolor='none', alpha=0.85))
    if k == 1: scalebar(ax, axs_, azs_, 200, 6.5)
fig.text((ax0 + PA + 0.025)/W_, (0.06 + P + 0.03)/H_, '3  Crease repair, east of the plant', fontsize=8.5, ha='center', va='bottom')
lx = (ax0 + 2*PA + 0.05 + 0.12)/W_
fig.text(lx, 0.94, 'Plant, cableway and summit', fontsize=8.5, va='top')
fig.text(lx, 0.865, 'top-down shaded relief', fontsize=7, color='#666666', va='top')
fig.text(lx, 0.80, 'panel 3: side light, height x3', fontsize=6.3, color='#666666', va='top')
handles = [
    Rectangle((0, 0), 1, 1, facecolor=BUILD + '55', edgecolor=BUILD, lw=0.7, label='Plant buildings'),
    Line2D([], [], color=WALL, lw=0, marker='o', markersize=2.5, label='Plant wall'),
    Line2D([], [], color=GATE, lw=0, marker='D', markersize=4.5, markeredgecolor='white', label='Plant gate'),
    Line2D([], [], color=ROAD, lw=1.3, label='Plant roads and highway'),
    Line2D([], [], color=CABLE, lw=1.2, marker='o', markersize=4.5, markerfacecolor='white', markeredgecolor=CABLE, label='Cableway and towers'),
    Line2D([], [], color=CABLE, lw=0, marker='s', markersize=5, markeredgecolor='white', label='Lower and upper station'),
    Line2D([], [], color=BOARD, lw=2.5, label='Summit boardwalk'),
    Line2D([], [], color=LOOK, lw=0, marker='*', markersize=8, markeredgecolor='black', label='Ridge lookout'),
    Line2D([], [], color=PORTAL, lw=0, marker='^', markersize=5.5, markeredgecolor='white', label='Mine portal and headframe'),
]
fig.legend(handles=handles, loc='upper left', bbox_to_anchor=(lx - 0.006, 0.72), frameon=False, fontsize=6.6,
           handlelength=1.5, labelspacing=0.5, borderaxespad=0)
fig.savefig(OUT/'9.2_Factory_Three_Stages_Top_Down.png', dpi=300)
plt.close(fig)

# Summit detail: 2.63 x 2.63 in, shown at 263 x 263 px.
dxs, dzs = np.arange(DA, DB + 0.5, 0.5), np.arange(DC, DD + 0.5, 0.5)
dgx, dgz = np.meshgrid(dxs, dzs)
fig = plt.figure(figsize=(2.63, 2.63))
ax = fig.add_axes([0.15/2.63, 0.03/2.63, 2.33/2.63, 2.33/2.63])
relief(ax, live('After', dgx, dgz), 0.5, dxs, dzs); overlay(ax, big=True)
ax.set_xlim(DA, DB); ax.set_ylim(DC, DD)
scalebar(ax, dxs, dzs, 50, 6.5)
fig.text(0.5, 0.985, 'Summit detail (dashed box in 2)', fontsize=8.5, ha='center', va='top')
fig.savefig(OUT/'9.3_Summit_Detail.png', dpi=300)
print('written')

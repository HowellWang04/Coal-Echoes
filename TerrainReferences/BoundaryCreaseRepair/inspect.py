"""Where are the boundaries, how strong is each crease, and where does the change go."""
from pathlib import Path
import sys, os, json
ROOT = Path(__file__).resolve().parent
PROJECT = ROOT.parents[1]
OLD = ROOT.parent / 'NativeDEMOnly'
sys.path.insert(0, str(PROJECT / 'Library/GradientTerrainExampleTools/python-deps'))
os.environ['MPLCONFIGDIR'] = str(ROOT/'plot-cache')
import numpy as np
import matplotlib
matplotlib.use('Agg')
import matplotlib.pyplot as plt
from scipy.ndimage import label

meta = json.loads((ROOT/'metadata.json').read_text())
N, S = meta['resolution'], meta['spacing_m']
X0, X1, Z0, Z1 = meta['extent_xz']
free = np.load(OLD/'free.npy')
correction = np.load(OLD/'candidate.npy').astype(np.float64) - np.load(OLD/'native.npy').astype(np.float64)
line = np.load(ROOT/'line.npy')
delta = np.load(ROOT/'delta.npy')
K = 6

def jumps(c):
    """One-sided slope jump in degrees at every free/fixed crossing on the line."""
    out = np.zeros((N, N), np.float32)
    for axis in (1, 0):
        cc = c if axis == 1 else c.T
        f = free if axis == 1 else free.T
        ln = line if axis == 1 else line.T
        o = out if axis == 1 else out.T
        ii, jj = np.nonzero((f[:, :-1] != f[:, 1:]) & ln[:, :-1])
        ok = (jj - K + 1 >= 0) & (jj + K + 1 < N)
        ii, jj = ii[ok], jj[ok]
        same = np.all([f[ii, jj-k] == f[ii, jj] for k in range(K)] + [f[ii, jj+1+k] == f[ii, jj+1] for k in range(K)], axis=0)
        ii, jj = ii[same], jj[same]
        sl = (cc[ii, jj] - cc[ii, jj-K+1])/((K-1)*S)
        sr = (cc[ii, jj+K] - cc[ii, jj+1])/((K-1)*S)
        o[ii, jj] = np.maximum(o[ii, jj], np.degrees(np.arctan(np.abs(sl - sr))))
    return out

before = jumps(correction)
after = jumps(correction + delta)
crossings = before > 0
print('crossings', int(crossings.sum()))
for th in (1, 3, 6, 10):
    print(f'jump > {th} deg: before {int((before > th).sum())}  after {int((after > th).sum())}')
print('after max', float(after.max()), 'p99', float(np.percentile(after[crossings], 99)))

# Line pieces: size and crease strength, to see which ones matter.
lab, count = label(line, structure=np.ones((3, 3)))
pieces = []
for i in range(1, count+1):
    m = lab == i
    js = before[m & crossings]
    zz, xx = np.nonzero(m)
    pieces.append(dict(id=i, samples=int(m.sum()), x=[round(X0+xx.min()*S), round(X0+xx.max()*S)], z=[round(Z0+zz.min()*S), round(Z0+zz.max()*S)],
                       median_jump=round(float(np.median(js)), 1) if js.size else 0, p90_jump=round(float(np.percentile(js, 90)), 1) if js.size else 0))
pieces.sort(key=lambda p: -p['samples'])
print('line pieces', count)
for p in pieces[:25]:
    print(p)
big = np.abs(delta) > 5
zz, xx = np.nonzero(big)
print('samples with |delta| > 5 m:', int(big.sum()))

fig, axes = plt.subplots(1, 2, figsize=(22, 11), layout='constrained')
ext = [X0, X1, Z0, Z1]
ax = axes[0]
ax.imshow(np.where(crossings, before, np.nan), origin='lower', extent=ext, cmap='autumn_r', vmin=0, vmax=15, interpolation='nearest')
ax.contour(np.linspace(X0, X1, N)[::4], np.linspace(Z0, Z1, N)[::4], line[::4, ::4].astype(float), [.5], colors=['#333'], linewidths=.4)
ax.set_title('NativeDEMOnly solve boundaries (grey) and slope jump before, deg')
ax = axes[1]
lim = 10
im = ax.imshow(np.where(delta != 0, delta, np.nan), origin='lower', extent=ext, cmap='RdBu', vmin=-lim, vmax=lim)
plt.colorbar(im, ax=ax, shrink=.6, label='height change m')
ax.set_title('Height change')
for a in axes:
    for tx in range(-2, 5):
        a.axvline(-2924.0005 + tx*1000, color='#4cc9f0', lw=.5, alpha=.6)
    for tz in range(-3, 4):
        a.axhline(-913.999939 + tz*1000, color='#4cc9f0', lw=.5, alpha=.6)
    a.set_xlim(X0, X1); a.set_ylim(Z0, Z1)
fig.savefig(ROOT/'inspect.png', dpi=70)

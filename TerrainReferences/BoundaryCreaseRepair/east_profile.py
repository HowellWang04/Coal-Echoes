"""Bend along the old east core boundary, per 200 m of Z, before and after."""
import runpy, sys
from pathlib import Path
ns = runpy.run_path(str(Path(__file__).with_name('crease_scan.py')))
np, S, X0, Z0, N = ns['np'], ns['S'], ns['X0'], ns['Z0'], ns['N']
from scipy.ndimage import distance_transform_edt
bb, ba, outside = ns['bb'], ns['ba'], ns['outside']
near = distance_transform_edt(~np.load(Path(__file__).with_name('line_core.npy')))*S < 250
zz = np.arange(N)[:, None]*S + Z0; xx = np.arange(N)[None, :]*S + X0
for lo in range(-2300, 700, 200):
    m = near & (xx > -2200) & (zz >= lo) & (zz < lo + 200) & outside
    if m.sum() > 500:
        print('east boundary Z %5d..%5d  p90 bend %.1f -> %.1f' % (lo, lo + 200, np.percentile(bb[m], 90), np.percentile(ba[m], 90)))

"""Check the written heights against the prepared change, seams and LOD agreement."""
from pathlib import Path
import sys, json
ROOT = Path(__file__).resolve().parent
PROJECT = ROOT.parents[1]
sys.path.insert(0, str(PROJECT / 'Library/GradientTerrainExampleTools/python-deps'))
import numpy as np

before = json.loads((ROOT/'before.json').read_text(encoding='utf-8-sig'))
after = json.loads((ROOT/'after.json').read_text(encoding='utf-8-sig'))
Q = 1/65535  # Terrain height storage step in normalized units

def load(stage, t):
    n = t['res']
    return np.fromfile(ROOT/stage/f"{t['name']}.height.f32", np.float32).reshape(n, n).astype(np.float64)

report = dict(terrains=[], transforms_unchanged=after['transformsUnchanged'])
grid = {}
for t in before['terrains']:
    b, a = load('Before', t), load('After', t)
    p = ROOT/'Prepared'/f"{t['name']}.delta.f32"
    d = np.fromfile(p, np.float32).reshape(b.shape).astype(np.float64) if p.exists() else np.zeros_like(b)
    moved = a != b
    err = np.abs(a - (b + d))
    report['terrains'].append(dict(name=t['name'], moved=int(moved.sum()), moved_outside_change=int((moved & (d == 0)).sum()),
                                   max_error_m=float(err.max()*1100), max_change_m=float(np.abs(a - b).max()*1100)))
    lod = 'Main' if t['res'] == 1025 else 'Draft'
    key = (round(t['p'][0]), round(t['p'][2]))
    grid.setdefault(lod, {})[key] = (b, a)

def seams(lod, k):
    out = {'before': 0., 'after': 0.}
    tiles = grid[lod]
    for (x, z), (b, a) in tiles.items():
        for (dx, dz) in ((1000, 0), (0, 1000)):
            nb = tiles.get((x + dx, z + dz))
            if nb is None:
                continue
            for s, (u, v) in (('before', (b, nb[0])), ('after', (a, nb[1]))):
                e = np.abs(u[:, -1] - v[:, 0]) if dx else np.abs(u[-1, :] - v[0, :])
                out[s] = max(out[s], float(e.max()*1100))
    return out

report['main_seams_m'] = seams('Main', 1024)
report['draft_seams_m'] = seams('Draft', 128)
lod = {'before': 0., 'after': 0.}
for key, (mb, ma) in grid['Main'].items():
    if key in grid['Draft']:
        db, da = grid['Draft'][key]
        lod['before'] = max(lod['before'], float(np.abs(mb[::8, ::8] - db).max()*1100))
        lod['after'] = max(lod['after'], float(np.abs(ma[::8, ::8] - da).max()*1100))
report['main_vs_draft_m'] = lod
moved = [r for r in report['terrains'] if r['moved']]
report['summary'] = dict(terrains_moved=len(moved), moved_outside_change=sum(r['moved_outside_change'] for r in report['terrains']),
                         max_error_m=max(r['max_error_m'] for r in report['terrains']), max_change_m=max(r['max_change_m'] for r in report['terrains']),
                         seams_not_worsened=report['main_seams_m']['after'] <= report['main_seams_m']['before'] + 0.02 and report['draft_seams_m']['after'] <= report['draft_seams_m']['before'] + 0.02,
                         lod_not_worsened=lod['after'] <= lod['before'] + 0.02)
(ROOT/'verification.json').write_text(json.dumps(report, indent=1))
print(json.dumps({k: v for k, v in report.items() if k != 'terrains'}, indent=1))

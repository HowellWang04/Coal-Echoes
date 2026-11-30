"""Plans the dirt road from the west end of the factory main road to the two platforms of the foothill cableway
station, and the local ramp grading for its two climbs up the cut bank at the yard edge.

Reads survey.json and blocked.json (terrain heights and collider mask on a 0.5 m grid, from survey.cs) and lanes.json
(the main road lanes). Writes route.json (spline knots and widths for apply.cs), grading.json (height change on a
0.25 m grid for grade.cs) and route-plan.png. Needs numpy, scipy and matplotlib.
"""
import json
import numpy as np
from scipy.interpolate import RegularGridInterpolator
from scipy.ndimage import distance_transform_edt, gaussian_filter1d
from scipy.optimize import lsq_linear

s = json.load(open("survey.json", encoding="utf-8"))
st = s["step"]
xs = s["x0"] + np.arange(s["nx"]) * st
zs = s["z0"] + np.arange(s["nz"]) * st
H0 = np.array(s["h"]).reshape(s["nz"], s["nx"])
blocked = np.array(json.load(open("blocked.json", encoding="utf-8"))).reshape(s["nz"], s["nx"])
lanes = json.load(open("lanes.json", encoding="utf-8"))

MAX_GRADE = np.radians(20)  # ramp limit on the two climbs
FADE = 3.0                  # grading fades out over this many metres beside the roadbed
TRUNK_W, PATH_W = 5.5, 4.0

# main road centreline (both lanes run toward the west end)
lane_in = np.array(lanes["工厂道路向内"])
lane_out = np.array(lanes["工厂道路向外"])[::-1]
n = min(len(lane_in), len(lane_out))
main_center = (lane_in[-n:] + lane_out[-n:]) / 2

FORK = (-2412.5, -1950.5)
# trunk: leaves the main road 12 m before its end, passes between C_10 and the plastic fence, crosses the yard,
# skirts coal pile B on its bank side and climbs to the north end of the LineB platform
trunk_xz = [
    tuple(main_center[-13]),
    (-2397.2, -1917.6),
    (-2395.9, -1925.0),
    (-2396.9, -1933.5),
    (-2400.6, -1941.4),
    (-2406.4, -1946.6),
    FORK,
    (-2413.6, -1954.2),
    (-2414.9, -1958.8),
    (-2415.6, -1963.5),
    (-2415.3, -1967.8),
    (-2413.6, -1970.9),
    (-2411.4, -1972.6),
]
TRUNK_FORK = trunk_xz.index(FORK)
# branch: from the fork up the gentler western slope to the north end of the LineA platform
branch_xz = [
    FORK,
    (-2415.6, -1953.6),
    (-2419.3, -1958.0),
    (-2422.2, -1962.9),
    (-2423.0, -1967.8),
    (-2422.2, -1972.2),
    (-2420.7, -1975.0),
]

# areas the grading must not touch: coal piles, station structures, tower 01 (collider mask grown by 0.6 m)
protect_d = distance_transform_edt(blocked == 0) * st
dist_free = RegularGridInterpolator((zs, xs), protect_d, bounds_error=False, fill_value=99.0)
station = [np.array(v) for k, v in s["objects"].items() if k.startswith("Cableway") or k == "Tower01"]

def in_hull(pts, q):
    from matplotlib.path import Path
    from scipy.spatial import ConvexHull
    hull = pts[ConvexHull(pts).vertices]
    return Path(hull).contains_points(q)

old_height = RegularGridInterpolator((zs, xs), H0)

def bezier_knots(P):
    out = []
    for i, p in enumerate(P):
        prev, nxt = P[max(i - 1, 0)], P[min(i + 1, len(P) - 1)]
        d = (nxt - prev) / np.linalg.norm(nxt - prev)
        lin = np.linalg.norm(p - P[i - 1]) / 3 if i > 0 else 0.0
        lout = np.linalg.norm(P[i + 1] - p) / 3 if i < len(P) - 1 else 0.0
        out.append({"p": p.tolist(), "tin": (-d * lin).tolist(), "tout": (d * lout).tolist()})
    return out

def sample(ks, step=0.25):
    pts = []
    for a, b in zip(ks, ks[1:]):
        p0, p3 = np.array(a["p"]), np.array(b["p"])
        p1, p2 = p0 + a["tout"], p3 + b["tin"]
        for t in np.linspace(0, 1, int(np.linalg.norm(p3 - p0) / step) + 2)[:-1]:
            pts.append((1 - t) ** 3 * p0 + 3 * (1 - t) ** 2 * t * p1 + 3 * (1 - t) * t * t * p2 + t ** 3 * p3)
    pts.append(np.array(ks[-1]["p"]))
    return np.array(pts)

def flat_knots(xz):
    return bezier_knots(np.array([[x, 0.0, z] for x, z in xz]))

def centreline(xz):
    c = sample(flat_knots(xz))[:, [0, 2]]
    d = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(c, axis=0), axis=1))])
    return c, d

def graded_profile(c, d, s_from):
    """Least-squares fit to the old centreline profile from s_from on, with every step within MAX_GRADE.
    Both ends stay on the old ground."""
    i0 = np.searchsorted(d, s_from)
    h_old = old_height(c[:, ::-1])
    seg_old = h_old[i0:]
    ds = np.diff(d[i0:])
    m = len(seg_old)
    # unknowns: the m-1 increments; heights are their cumulative sums from the fixed start
    A = np.tril(np.ones((m - 1, m - 1)))
    target = seg_old[1:] - seg_old[0]
    w = np.ones(m - 1)
    w[-6:] = 50.0  # pin the last 1.5 m onto the platform ground
    lim = np.tan(MAX_GRADE) * ds
    res = lsq_linear(A * w[:, None], target * w, bounds=(-lim, lim))
    new = np.concatenate([[seg_old[0]], seg_old[0] + A @ res.x])
    delta = np.zeros_like(h_old)
    delta[i0:] = gaussian_filter1d(new - seg_old, 3)  # ~0.75 m smoothing
    delta[i0:i0 + 4] *= np.linspace(0, 1, 4)
    return h_old, delta

tc, td_ = centreline(trunk_xz)
bc, bd_ = centreline(branch_xz)
fork_s = td_[np.argmin(np.linalg.norm(tc - np.array(FORK), axis=1))]
t_old, t_delta = graded_profile(tc, td_, fork_s)
b_old, b_delta = graded_profile(bc, bd_, 0.0)

# trunk width: 5.5 m across the yard, narrowing to the footpath width before coal pile B
taper_d0 = td_[np.argmin(np.linalg.norm(tc - np.array(trunk_xz[4]), axis=1))]
taper_d1 = td_[np.argmin(np.linalg.norm(tc - np.array(trunk_xz[5]), axis=1))]
def trunk_width(dd):
    u = np.clip((dd - taper_d0) / (taper_d1 - taper_d0), 0, 1)
    return TRUNK_W + (PATH_W - TRUNK_W) * u * u * (3 - 2 * u)

# height change grid at 0.25 m around the climbs
gx = np.arange(-2432.0, -2402.0 + 1e-6, 0.25)
gz = np.arange(-1980.0, -1944.0 + 1e-6, 0.25)
GX, GZ = np.meshgrid(gx, gz)
Q = np.stack([GX.ravel(), GZ.ravel()], 1)

def path_field(c, d, delta, width):
    best = np.full(len(Q), np.inf)
    val = np.zeros(len(Q))
    half = np.zeros(len(Q))
    for k in range(len(c) - 1):
        a, b = c[k], c[k + 1]
        ab = b - a
        t = np.clip(((Q - a) @ ab) / (ab @ ab), 0, 1)
        dist = np.linalg.norm(Q - (a + t[:, None] * ab), axis=1)
        closer = dist < best
        best[closer] = dist[closer]
        val[closer] = (delta[k] * (1 - t) + delta[k + 1] * t)[closer]
        half[closer] = width(d[k]) / 2 + 0.3
    w = 1 - np.clip((best - half) / FADE, 0, 1)
    w = w * w * (3 - 2 * w)
    return val, w, best

tv, tw, tdist = path_field(tc, td_, t_delta, trunk_width)
bv, bw, bdist = path_field(bc, bd_, b_delta, lambda _: PATH_W)
# between the two climbs the nearer centreline wins, blended so the ground has no seam
ta, ba = tw / (tdist + 0.5) ** 4, bw / (bdist + 0.5) ** 4
delta = np.where(ta + ba > 0, (tv * ta + bv * ba) / np.maximum(ta + ba, 1e-12), 0) * np.maximum(tw, bw)
# keep off coal piles, station structures and the tower
free = dist_free(Q[:, ::-1])
guard = np.clip((free - 0.6) / 1.0, 0, 1)
for pts in station:
    guard[in_hull(pts, Q)] = 0.0
delta *= guard
delta = delta.reshape(GX.shape)

new_height = RegularGridInterpolator((gz, gx), old_height(np.stack([GZ.ravel(), GX.ravel()], 1)).reshape(GX.shape) + delta)

def report(name, c, d, width):
    h0 = old_height(c[:, ::-1])
    inside = (c[:, 0] > gx[0]) & (c[:, 0] < gx[-1]) & (c[:, 1] > gz[0]) & (c[:, 1] < gz[-1])
    h1 = h0.copy()
    h1[inside] = new_height(c[inside][:, ::-1])
    k = 8
    g0 = np.degrees(np.arctan(np.abs((h0[k:] - h0[:-k]) / (d[k:] - d[:-k]))))
    g1 = np.degrees(np.arctan(np.abs((h1[k:] - h1[:-k]) / (d[k:] - d[:-k]))))
    t = np.gradient(c, axis=0)
    t /= np.linalg.norm(t, axis=1)[:, None]
    r = np.stack([-t[:, 1], t[:, 0]], 1)
    core = min(float(dist_free([(c[i] + r[i] * f * (width(d[i]) / 2 - 0.6))[::-1]])[0])
               for i in range(len(c)) for f in (-1, 0, 1))
    print(f"{name}: {d[-1]:.1f} m, rise {h1[-1] - h1[0]:.2f} m, steepest 2 m stretch {g0.max():.1f} -> {g1.max():.1f} deg, "
          f"core clearance {core:.2f} m")
    return h1

th = report("trunk", tc, td_, trunk_width)
bh = report("branch", bc, bd_, lambda _: PATH_W)
print(f"grading: fill {delta.max():.2f} m, cut {delta.min():.2f} m, area {(np.abs(delta) > 0.01).sum() * 0.0625:.0f} m2")

# knots for Unity carry the graded ground height so the spline length matches the surface
def knots_on_ground(xz, c, h):
    P = []
    for x, z in xz:
        i = np.argmin(np.linalg.norm(c - np.array([x, z]), axis=1))
        P.append([x, float(h[i]), z])
    return bezier_knots(np.array(P))

route = {
    "trunk": knots_on_ground(trunk_xz, tc, th),
    "branch": knots_on_ground(branch_xz, bc, bh),
    "trunkWidth": TRUNK_W, "pathWidth": PATH_W,
    "trunkTaper": [float(taper_d0 / td_[-1]), float(taper_d1 / td_[-1])],
}
json.dump(route, open("route.json", "w"), indent=1)
json.dump({"x0": float(gx[0]), "z0": float(gz[0]), "step": 0.25, "nx": len(gx), "nz": len(gz),
           "delta": np.round(delta, 4).ravel().tolist()}, open("grading.json", "w"))

# plan plot: graded slope, contours, change, both centrelines
import matplotlib
matplotlib.use("Agg")
import matplotlib.pyplot as plt
Hn = H0.copy()
sub = (xs[None, :] >= gx[0]) & (xs[None, :] <= gx[-1]) & (zs[:, None] >= gz[0]) & (zs[:, None] <= gz[-1])
ZZ, XX = np.meshgrid(zs, xs, indexing="ij")
Hn[sub] = new_height(np.stack([ZZ[sub], XX[sub]], 1))
fig, axs = plt.subplots(1, 2, figsize=(18, 13))
for ax, Hm, title in ((axs[0], H0, "before"), (axs[1], Hn, "after")):
    gzz, gxx = np.gradient(Hm, st)
    im = ax.imshow(np.degrees(np.arctan(np.hypot(gxx, gzz))), origin="lower", extent=[xs[0], xs[-1], zs[0], zs[-1]],
                   cmap="magma_r", vmin=0, vmax=40)
    ax.contour(xs, zs, Hm, levels=np.arange(-431, -418, 0.5), colors="cyan", linewidths=0.5)
    ax.contour(xs, zs, blocked, levels=[0.5], colors="lime", linewidths=1)
    for c, d, wf in ((tc, td_, trunk_width), (bc, bd_, lambda _: PATH_W)):
        t = np.gradient(c, axis=0)
        t /= np.linalg.norm(t, axis=1)[:, None]
        r = np.stack([-t[:, 1], t[:, 0]], 1)
        wv = np.array([wf(x) for x in d])[:, None] / 2
        ax.plot(c[:, 0], c[:, 1], "y-", lw=1)
        ax.plot(*(c + r * wv).T, "y-", lw=0.5)
        ax.plot(*(c - r * wv).T, "y-", lw=0.5)
    if title == "after":
        ax.contour(gx, gz, delta, levels=[-0.6, -0.3, -0.1, 0.1, 0.3, 0.6], colors="white", linewidths=0.6)
    ax.set_xlim(-2432, -2390)
    ax.set_ylim(-1985, -1900)
    ax.set_aspect("equal")
    ax.set_title(title)
    ax.grid(alpha=0.3)
plt.colorbar(im, ax=axs, shrink=0.5, label="slope deg")
plt.savefig("route-plan.png", dpi=70, bbox_inches="tight")

"""Build the summit boardwalk and lookout platform in an isolated background Blender.

An old timber maintenance walk behind the summit cableway station: a level trestle bridge leaves the
foundation top behind shell LineB, runs straight along the station axis over the low saddle, ends in a
short level pad, then turns 10 degrees left and climbs the ridge in three stair flights with two
landings to a lookout deck on the hilltop. Everything is plain boxes; each board takes one plank strip
of the Poly Haven Weathered Planks scan at true scale, grain along its length. Posts stand on small
concrete footings sized to the terrain heights exported from Unity (survey.cs).

Coordinates: u = station right, v = station forward, y = up, metres, origin on the foundation top at the
back edge (Survey/site.json). Blender (x, y, z) = (-u, -v, y); the FBX imports into Unity as local
(u, y, v), so the Unity object sits at the origin with the station root's Y rotation.
Run: blender.exe --background --factory-startup --python build_boardwalk.py
"""
import bpy
import json
import math
import random
from pathlib import Path
from mathutils import Vector

ROOT = Path(__file__).resolve().parents[1]
for folder in ['Blender', 'Exports', 'Previews']:
    (ROOT / folder).mkdir(parents=True, exist_ok=True)
SITE = json.loads((ROOT / 'Survey/site.json').read_text(encoding='utf-8'))
GRID = json.loads((ROOT / 'Survey/terrain_heights.json').read_text(encoding='utf-8'))
TEX = ROOT / 'PolyHaven/weathered_planks'
random.seed(1987)

# ---------------------------------------------------------------- layout (metres)
BRIDGE_LEN = 20.0      # foundation back edge to the end of the low ground
PAD_LEN = 1.0          # level pad where the path turns toward the summit
TURN = math.radians(10)
TOP = 9.4              # lookout deck above the station platform
RISERS, FLIGHTS, GOING, LANDING = 51, 3, 0.29, 1.2
PLAT_W, PLAT_D = 4.4, 3.6

DECK_HALF = 0.62       # deck boards and walkway, stringer outer faces
TREAD_HALF = 0.54      # treads sit between the stair stringers
STR_LAT, STR_W, STR_H = 0.58, 0.08, 0.20
BOARD_W, BOARD_T = 0.14, 0.04
CAP_HALF, CAP_W, CAP_H = 0.70, 0.14, 0.14
POST = 0.15
RAIL_LAT, RAIL_POST = 0.665, 0.09
RAIL_TOP = 1.0         # top of the rail posts above the walking surface
FOOT, FOOT_UP, FOOT_DOWN = 0.40, 0.12, 0.45
BENT_SPACING = 2.3

RISE = TOP / RISERS
PER_FLIGHT = RISERS // FLIGHTS
FLIGHT_RUN = (PER_FLIGHT - 1) * GOING
assert RISERS % FLIGHTS == 0

# ---------------------------------------------------------------- terrain
OX, OY, OZ = SITE['origin']
RX, RZ = SITE['right']
FX, FZ = SITE['forward']

def ground(u, v):
    x = OX + u * RX + v * FX
    z = OZ + u * RZ + v * FZ
    c = (x - GRID['x0']) / GRID['step']
    r = (z - GRID['z0']) / GRID['step']
    c0, r0 = int(math.floor(c)), int(math.floor(r))
    fc, fr = c - c0, r - r0
    h = GRID['heights']
    a = h[r0][c0] * (1 - fc) + h[r0][c0 + 1] * fc
    b = h[r0 + 1][c0] * (1 - fc) + h[r0 + 1][c0 + 1] * fc
    return a * (1 - fr) + b * fr - OY


class Frame:
    """A walking direction on the ground plane: s along the path, lat to its right."""
    def __init__(self, u0, v0, angle):
        self.o = (u0, v0)
        self.d = (-math.sin(angle), math.cos(angle))
        self.n = (math.cos(angle), math.sin(angle))

    def p(self, s, lat, y):
        return Vector((self.o[0] + self.d[0] * s + self.n[0] * lat, self.o[1] + self.d[1] * s + self.n[1] * lat, y))

    def vec(self, ds, dlat, dy):
        return Vector((self.d[0] * ds + self.n[0] * dlat, self.d[1] * ds + self.n[1] * dlat, dy))


BRIDGE = Frame(0.0, 0.0, 0.0)
STAIR = Frame(0.0, BRIDGE_LEN + PAD_LEN, TURN)

# ---------------------------------------------------------------- mesh builder
TILE = 2.0                       # the scan covers 2 m
SEAMS = [124, 344, 573, 806, 1032, 1262, 1493, 1724, 1947, 2172]   # plank seams in the 2048 px scan
STRIPS = [((a + 12) / 2048, (b - 12) / 2048) for a, b in zip(SEAMS, SEAMS[1:])]
CONCRETE_UV = 3.0                # SummitFoundation_Concrete expects 1 UV unit = 3 m


class Builder:
    def __init__(self, name, uv=True):
        self.name, self.uv = name, uv
        self.verts, self.faces, self.uvs, self.mats = [], [], [], []

    def prism(self, c, A, B, C, mat=0):
        """c + i*A + j*B + k*C. A is the grain (long) axis; edges need not be orthogonal."""
        if A.cross(B).dot(C) < 0:
            c, C = c + C, -C
        strip = random.choice(STRIPS)
        v0 = random.random()
        faces = [(c + C, A, B, 'A1'), (c, B, A, 'A2'), (c + A, B, C, 'E'), (c, C, B, 'E'),
                 (c + B, C, A, 'A2'), (c, A, C, 'A1')]
        for o, e1, e2, kind in faces:
            base = len(self.verts)
            corners = [o, o + e1, o + e1 + e2, o + e2]
            self.verts += [(-q.x, -q.y, q.z) for q in corners]
            self.faces.append((base, base + 1, base + 2, base + 3))
            self.mats.append(mat)
            ts = [(0, 0), (1, 0), (1, 1), (0, 1)]
            if mat == 1:
                self.uvs.append([(t1 * e1.length / CONCRETE_UV, t2 * e2.length / CONCRETE_UV) for t1, t2 in ts])
                continue
            # across the grain at true scale, squeezed if wider than one plank strip
            if kind == 'A1':      # e1 is the grain
                along, across, flip = e1.length, e2.length, False
            elif kind == 'A2':    # e2 is the grain
                along, across, flip = e2.length, e1.length, True
            else:                 # end grain: small, map both ways at true scale
                along, across, flip = e2.length, e1.length, True
            su = min(1 / TILE, (strip[1] - strip[0]) / max(across, 1e-6))
            uv = []
            for t1, t2 in ts:
                ta, tc = (t2, t1) if flip else (t1, t2)
                uv.append((strip[0] + tc * across * su, v0 + ta * along / TILE))
            self.uvs.append(uv)

    def box(self, c, A, B, C, mat=0):
        self.prism(c, A, B, C, mat)

    def build(self, materials):
        mesh = bpy.data.meshes.new(self.name)
        mesh.from_pydata(self.verts, [], self.faces)
        for m in materials:
            mesh.materials.append(m)
        mesh.polygons.foreach_set('material_index', self.mats)
        if self.uv:
            layer = mesh.uv_layers.new(name='UVMap')
            flat = [c for uv in self.uvs for t in uv for c in t]
            layer.data.foreach_set('uv', flat)
        mesh.validate()
        mesh.update()
        ob = bpy.data.objects.new(self.name, mesh)
        bpy.context.scene.collection.objects.link(ob)
        return ob


geo = Builder('SummitBoardwalk')
col = Builder('SummitBoardwalk_Collision', uv=False)
stats = {'posts': 0, 'tallest_post_m': 0.0, 'footings': 0}


def beam_along(f, s0, s1, lat0, lat1, y0, y1, mat=0):
    """Box aligned with frame f, grain along s."""
    geo.box(f.p(s0, lat0, y0), f.vec(s1 - s0, 0, 0), f.vec(0, lat1 - lat0, 0), Vector((0, 0, y1 - y0)), mat)

def beam_across(f, s0, s1, lat0, lat1, y0, y1, mat=0):
    """Box aligned with frame f, grain along lat."""
    geo.box(f.p(s0, lat0, y0), f.vec(0, lat1 - lat0, 0), f.vec(s1 - s0, 0, 0), Vector((0, 0, y1 - y0)), mat)

def sloped(f, s0, s1, lat0, lat1, ybot0, slope, depth, target=None):
    """Prism along s rising at `slope`, vertical end cuts, `depth` measured vertically."""
    (target or geo).prism(f.p(s0, lat0, ybot0), f.vec(s1 - s0, 0, (s1 - s0) * slope), f.vec(0, lat1 - lat0, 0),
                          Vector((0, 0, depth)))

def brace(a, b, normal, width=0.12, thick=0.035):
    """Board from a to b lying in the plane perpendicular to `normal`."""
    axis = b - a
    side = axis.cross(normal).normalized() * width
    geo.box(a - side / 2, axis, side, normal.normalized() * thick)

def ground_box(u, v, half):
    pts = [ground(u + du, v + dv) for du in (-half, 0, half) for dv in (-half, 0, half)]
    return min(pts), max(pts)

def post(f, s, lat, top, size=POST):
    """Square post from its footing up to `top`; returns the footing top."""
    c = f.p(s, lat, 0)
    gmin, gmax = ground_box(c.x, c.y, FOOT / 2)
    foot_top = min(gmax + FOOT_UP, top)
    foot = f.vec(FOOT, 0, 0), f.vec(0, FOOT, 0)
    geo.box(f.p(s - FOOT / 2, lat - FOOT / 2, gmin - FOOT_DOWN), foot[1], foot[0], Vector((0, 0, foot_top - gmin + FOOT_DOWN)), mat=1)
    stats['footings'] += 1
    if top - foot_top > 0.03:
        geo.box(f.p(s - size / 2, lat - size / 2, foot_top), Vector((0, 0, top - foot_top)), f.vec(size, 0, 0), f.vec(0, size, 0))
        stats['posts'] += 1
        stats['tallest_post_m'] = max(stats['tallest_post_m'], round(top - foot_top, 3))
    return foot_top

def deck(f, s0, s1, half, y_top, jitter=True):
    n = max(1, round((s1 - s0) / (BOARD_W + 0.012)))
    gap = (s1 - s0 - n * BOARD_W) / max(n - 1, 1)
    for k in range(n):
        a = s0 + k * (BOARD_W + gap)
        dy = random.uniform(-0.002, 0.002) if jitter else 0
        e0, e1 = random.uniform(-0.01, 0.01), random.uniform(-0.01, 0.01)
        beam_across(f, a, a + BOARD_W, -half + e0, half + e1, y_top - BOARD_T + dy, y_top + dy)

def bent(f, s, y_cap_top, half=CAP_HALF, lats=(-STR_LAT, STR_LAT)):
    """Cap beam under the stringers on posts; X-braced when tall."""
    beam_across(f, s - CAP_W / 2, s + CAP_W / 2, -half, half, y_cap_top - CAP_H, y_cap_top)
    tops = [post(f, s, lat, y_cap_top - CAP_H) for lat in lats]
    low = max(tops)
    height = y_cap_top - CAP_H - low
    if height > 1.2:
        levels = math.ceil(height / 2.2)
        face = f.vec(-1, 0, 0)
        sf = s - POST / 2           # braces lie on the downhill face of the posts
        for i in range(levels):
            ya = low + 0.1 + (height - 0.2) * i / levels
            yb = low + 0.1 + (height - 0.2) * (i + 1) / levels
            brace(f.p(sf, lats[0], ya), f.p(sf, lats[1], yb), face)
            brace(f.p(sf, lats[1], ya), f.p(sf, lats[0], yb), face)
            if 0 < i:
                beam_across(f, sf - 0.035, sf, lats[0] - POST / 2, lats[1] + POST / 2, ya - 0.06, ya + 0.06)
    return height

def rail_run(f, s0, s1, y0, y1, posts_at):
    """Railing on both sides from (s0, y0) to (s1, y1): posts, top rail on the posts, mid rail inside."""
    slope = (y1 - y0) / (s1 - s0)
    line = lambda s: y0 + (s - s0) * slope
    for side in (-1, 1):
        lat = side * RAIL_LAT
        for s, bottom in posts_at:
            geo.box(f.p(s - RAIL_POST / 2, lat - RAIL_POST / 2, bottom), Vector((0, 0, line(s) - bottom)),
                    f.vec(RAIL_POST, 0, 0), f.vec(0, RAIL_POST, 0))
        sloped(f, s0, s1, lat - 0.06, lat + 0.06, line(s0), slope, 0.045)
        inner = side * (DECK_HALF - 0.015)
        sloped(f, s0, s1, inner - 0.015, inner + 0.015, line(s0) - RAIL_TOP + 0.45, slope, 0.10)
        # collision wall
        sloped(f, s0, s1, side * DECK_HALF + (0 if side > 0 else -0.08), side * DECK_HALF + (0.08 if side > 0 else 0),
               line(s0) - RAIL_TOP, slope, 1.2, target=col)


# ---------------------------------------------------------------- bridge and pad
walk_len = BRIDGE_LEN + PAD_LEN
deck(BRIDGE, 0.0, walk_len, DECK_HALF, 0.0)
bent_s = [0.15 + i * (walk_len - 0.3) / math.ceil((walk_len - 0.3) / BENT_SPACING)
          for i in range(math.ceil((walk_len - 0.3) / BENT_SPACING) + 1)]
heights = [bent(BRIDGE, s, -BOARD_T - STR_H) for s in bent_s]
stats['bridge_bents'] = len(bent_s)
stats['bridge_tallest_bent_m'] = round(max(heights), 2)
ends = [0.0] + bent_s[1:-1] + [walk_len]
for a, b in zip(ends, ends[1:]):
    for lat in (-STR_LAT, STR_LAT):
        beam_along(BRIDGE, a, b, lat - STR_W / 2, lat + STR_W / 2, -BOARD_T - STR_H, -BOARD_T)
# longitudinal braces on alternate spans where the bents are tall
for i, (a, b) in enumerate(zip(bent_s, bent_s[1:])):
    if min(heights[i], heights[i + 1]) < 1.8 or i % 2:
        continue
    for side in (-1, 1):
        lat = side * (STR_LAT + POST / 2)
        low = max(ground(*BRIDGE.p(a, lat, 0).xy), ground(*BRIDGE.p(b, lat, 0).xy)) + 0.5
        brace(BRIDGE.p(a, lat, low), BRIDGE.p(b, lat, -BOARD_T - STR_H - CAP_H - 0.05), BRIDGE.vec(0, side, 0))
n_posts = round((walk_len - 0.15) / 1.15)
rail_posts = [(0.10 + i * (walk_len - 0.15) / n_posts, -BOARD_T - STR_H) for i in range(n_posts + 1)]
rail_run(BRIDGE, SITE['foundation_top_uv'][3] + RAIL_POST / 2 + 0.06, walk_len, RAIL_TOP, RAIL_TOP, rail_posts)   # starts where the foundation's back rail ends
col.box(BRIDGE.p(0, -DECK_HALF, -0.15), BRIDGE.vec(walk_len, 0, 0), BRIDGE.vec(0, 2 * DECK_HALF, 0), Vector((0, 0, 0.15)))

# ---------------------------------------------------------------- stairs and landings
nose = lambda i, s: i * PER_FLIGHT * RISE + RISE + (s - flight_start[i]) * RISE / GOING
flight_start = [i * (FLIGHT_RUN + LANDING) for i in range(FLIGHTS)]
stair_clear = []
for i, s0 in enumerate(flight_start):
    h0 = i * PER_FLIGHT * RISE
    s1 = s0 + FLIGHT_RUN
    h1 = h0 + PER_FLIGHT * RISE
    for k in range(1, PER_FLIGHT):
        a = s0 + (k - 1) * GOING
        for b0 in (a, a + BOARD_W + 0.01):
            beam_across(STAIR, b0, b0 + BOARD_W, -TREAD_HALF, TREAD_HALF, h0 + k * RISE - BOARD_T, h0 + k * RISE)
    for lat in (-STR_LAT, STR_LAT):
        sloped(STAIR, s0, s1, lat - STR_W / 2, lat + STR_W / 2, nose(i, s0) - 0.26, RISE / GOING, 0.34)
        for t in range(21):
            s = s0 + FLIGHT_RUN * t / 20
            stair_clear.append(nose(i, s) - 0.26 - ground(*STAIR.p(s, lat, 0).xy))
    # mid-flight bent under the stringers
    sm = s0 + FLIGHT_RUN / 2
    cap_top = nose(i, sm) - 0.26
    if cap_top - CAP_H - max(ground(*STAIR.p(sm, l, 0).xy) for l in (-STR_LAT, STR_LAT)) > FOOT_UP + 0.15:
        bent(STAIR, sm, cap_top)
    # landing above this flight (the last flight lands on the lookout deck)
    if i < FLIGHTS - 1:
        l0, l1 = s1, s1 + LANDING
        deck(STAIR, l0, l1, DECK_HALF, h1)
        for lat in (-STR_LAT, STR_LAT):
            beam_along(STAIR, l0, l1, lat - STR_W / 2, lat + STR_W / 2, h1 - BOARD_T - STR_H, h1 - BOARD_T)
        for s in (l0 + CAP_W / 2, l1 - CAP_W / 2):
            bent(STAIR, s, h1 - BOARD_T - STR_H)
        col.box(STAIR.p(l0, -DECK_HALF, h1 - 0.15), STAIR.vec(LANDING, 0, 0), STAIR.vec(0, 2 * DECK_HALF, 0), Vector((0, 0, 0.15)))
        rail_run(STAIR, l0, l1, h1 + RAIL_TOP, h1 + RAIL_TOP, [])
    # railing up the flight; posts at its foot, middle and head (the top flight ends at the lookout posts)
    posts = [(s0 + 0.05, nose(i, s0 + 0.05) - 0.26), (sm, nose(i, sm) - 0.26)]
    if i < FLIGHTS - 1:
        posts.append((s1 - 0.05, h1 - BOARD_T - STR_H))
    rail_run(STAIR, s0, s1, h0 + RAIL_TOP, h1 + RAIL_TOP, posts)
    # walking ramp through the nosings, starting one going back on the landing below
    sloped(STAIR, s0 - GOING, s1, -DECK_HALF, DECK_HALF, h0 - 0.15, RISE / GOING, 0.15, target=col)
stats['stair_min_clearance_m'] = round(min(stair_clear), 3)
stats['stair_max_clearance_m'] = round(max(stair_clear), 3)

# ---------------------------------------------------------------- lookout deck
p0 = flight_start[-1] + FLIGHT_RUN
p1 = p0 + PLAT_D
half = PLAT_W / 2
deck(STAIR, p0, p1, half, TOP)
joists = [-half + 0.035 + j * (PLAT_W - 0.07) / 6 for j in range(7)]
for lat in joists:
    beam_along(STAIR, p0, p1, lat - 0.035, lat + 0.035, TOP - BOARD_T - 0.18, TOP - BOARD_T)
beam_y = TOP - BOARD_T - 0.18
for s in (p0 + 0.08, (p0 + p1) / 2, p1 - 0.08):
    bent(STAIR, s, beam_y, half=half + 0.05, lats=(-half + 0.1, half - 0.1))
    post(STAIR, s, 0.0, beam_y - CAP_H)
plat_ground = [ground(*STAIR.p(p0 + PLAT_D * a / 8, -half + PLAT_W * b / 8, 0).xy) for a in range(9) for b in range(9)]
stats['lookout_deck_above_ground_m'] = [round(TOP - max(plat_ground), 2), round(TOP - min(plat_ground), 2)]
col.box(STAIR.p(p0, -half, TOP - 0.15), STAIR.vec(PLAT_D, 0, 0), STAIR.vec(0, PLAT_W, 0), Vector((0, 0, 0.15)))
# railing round the deck, open where the stairs arrive
rb = TOP - BOARD_T - 0.18
edge = half + RAIL_POST / 2
south, north = p0 - RAIL_POST / 2, p1 + RAIL_POST / 2

def lookout_post(s, lat):
    geo.box(STAIR.p(s - RAIL_POST / 2, lat - RAIL_POST / 2, rb), Vector((0, 0, TOP + RAIL_TOP - rb)),
            STAIR.vec(RAIL_POST, 0, 0), STAIR.vec(0, RAIL_POST, 0))

for lat in (-edge, -1.455, -RAIL_LAT, RAIL_LAT, 1.455, edge):
    lookout_post(south, lat)
for lat in (-edge, -1.12, 0.0, 1.12, edge):
    lookout_post(north, lat)
for s in (p0 + 1.2, p0 + 2.4):
    for lat in (-edge, edge):
        lookout_post(s, lat)

def lookout_rail(a, b, inward, top_ext=(0, 0), mid_ext=(0, 0)):
    """Top rail on the posts from a to b and a mid rail on the inner side; a, b = (s, lat).
    *_ext lengthen (or, negative, shorten) each rail past a and b so rails meeting at a corner do not overlap."""
    pa, pb = STAIR.p(a[0], a[1], TOP + RAIL_TOP), STAIR.p(b[0], b[1], TOP + RAIL_TOP)
    axis = pb - pa
    unit = axis.normalized()
    side = axis.cross(Vector((0, 0, 1))).normalized()
    geo.box(pa - unit * top_ext[0] - side * 0.06, axis + unit * (top_ext[0] + top_ext[1]), side * 0.12, Vector((0, 0, 0.045)))
    shift = STAIR.vec(inward[0], inward[1], 0) * (RAIL_POST / 2 + 0.015)
    geo.box(pa - unit * mid_ext[0] + shift - side * 0.015 + Vector((0, 0, 0.45 - RAIL_TOP)), axis + unit * (mid_ext[0] + mid_ext[1]),
            side * 0.03, Vector((0, 0, 0.10)))
    wall_out = STAIR.vec(-inward[0], -inward[1], 0) * 0.08
    col.box(pa + Vector((0, 0, -RAIL_TOP)) + STAIR.vec(inward[0], inward[1], 0) * (RAIL_POST / 2), axis, wall_out, Vector((0, 0, 1.2)))

# the south and north rails run to the outer corners; the side rails stop against them
lookout_rail((south, -edge), (south, -RAIL_LAT), (1, 0), top_ext=(0.06, 0))
lookout_rail((south, RAIL_LAT), (south, edge), (1, 0), top_ext=(0, 0.06))
lookout_rail((north, -edge), (north, edge), (-1, 0), top_ext=(0.06, 0.06))
lookout_rail((south, -edge), (north, -edge), (0, 1), top_ext=(-0.06, -0.06), mid_ext=(-0.075, -0.075))
lookout_rail((south, edge), (north, edge), (0, -1), top_ext=(-0.06, -0.06), mid_ext=(-0.075, -0.075))

# ---------------------------------------------------------------- railing round the station foundation top
# Same posts and rails as the walk, the posts on the outer face of the concrete wall. The back edge opens onto the
# walk, whose first posts end the rails there. The front edge is left open where the buckets come in under the
# two cable lines (they pass under 1 m above the top there); the collision wall closes those gaps for the player.
FU0, FU1, FV0, FV1 = SITE['foundation_top_uv']
BUCKET_GAP = 1.0                 # half width of each opening, bucket 1.4 m wide
POST_OFF = RAIL_POST / 2         # post centre line outside the edge
POST_BOTTOM = -BOARD_T - STR_H

def abox(u0, u1, v0, v1, y0, y1, grain, target=None):
    du, dv, dy = Vector((u1 - u0, 0, 0)), Vector((0, v1 - v0, 0)), Vector((0, 0, y1 - y0))
    A, B, C = {'u': (du, dv, dy), 'v': (dv, du, dy), 'y': (dy, du, dv)}[grain]
    (target or geo).box(Vector((u0, v0, y0)), A, B, C)

def fpost(u, v):
    abox(u - POST_OFF, u + POST_OFF, v - POST_OFF, v + POST_OFF, POST_BOTTOM, RAIL_TOP, 'y')

def fill(a, b, ends=(True, True)):
    n = max(1, math.ceil(abs(b - a) / 1.25))
    return [a + (b - a) * i / n for i in range(0 if ends[0] else 1, n + 1 if ends[1] else n)]

lines = SITE['bucket_lines_u']
gaps = [(g - BUCKET_GAP, g + BUCKET_GAP) for g in lines]
west, east = FU0 - POST_OFF, FU1 + POST_OFF
front, back = FV0 - POST_OFF, FV1 + POST_OFF
# front edge: corner to gap, between gaps, gap to corner
front_runs = [(west, gaps[0][0])] + [(gaps[i][1], gaps[i + 1][0]) for i in range(len(gaps) - 1)] + [(gaps[-1][1], east)]
for k, (a, b) in enumerate(front_runs):
    for u in fill(a, b):
        fpost(u, front)
    abox(a - (0.06 if k == 0 else 0), b + (0.06 if k == len(front_runs) - 1 else 0), front - 0.06, front + 0.06, RAIL_TOP, RAIL_TOP + 0.045, 'u')
    abox(max(a + POST_OFF, FU0), min(b - POST_OFF, FU1), FV0, FV0 + 0.03, 0.45, 0.55, 'u')
abox(FU0, FU1, FV0, FV0 + 0.08, 0, 1.2, 'u', target=col)
# back edge: corners to the walk's first posts
back_runs = [(west, -RAIL_LAT, FU0, -DECK_HALF, (True, False), west - 0.06, -(DECK_HALF - 0.015)),
             (RAIL_LAT, east, DECK_HALF, FU1, (False, True), DECK_HALF - 0.015, east + 0.06)]
for a, b, edge0, edge1, ends, rail0, rail1 in back_runs:
    for u in fill(a, b, ends=ends):
        fpost(u, back)
    abox(rail0, rail1, back - 0.06, back + 0.06, RAIL_TOP, RAIL_TOP + 0.045, 'u')
    abox(edge0, edge1, FV1 - 0.03, FV1, 0.45, 0.55, 'u')
    abox(edge0, edge1, FV1 - 0.08, FV1, 0, 1.2, 'u', target=col)
# side edges between the corner posts; the west edge opens onto the headframe gangway
HEADFRAME_GAP = (-10.35, -9.25)  # ../MineHeadframe gangway, in this script's v (station v - 12)
for u_post, u_edge, inward, runs in ((west, FU0, 1, [(front, HEADFRAME_GAP[0]), (HEADFRAME_GAP[1], back)]),
                                     (east, FU1, -1, [(front, back)])):
    for k, (a, b) in enumerate(runs):
        corner_a, corner_b = a == front, b == back                   # corner posts belong to the front and back runs
        for v in fill(a, b, ends=(not corner_a, not corner_b)):
            fpost(u_post, v)
        e0, e1 = (FV0 if corner_a else a), (FV1 if corner_b else b)
        abox(u_post - 0.06, u_post + 0.06, a + 0.06 if corner_a else a, b - 0.06 if corner_b else b, RAIL_TOP, RAIL_TOP + 0.045, 'v')
        abox(*sorted((u_edge, u_edge + inward * 0.03)), e0 + (0.03 if corner_a else 0), e1 - (0.03 if corner_b else 0), 0.45, 0.55, 'v')
        abox(*sorted((u_edge, u_edge + inward * 0.08)), e0, e1, 0, 1.2, 'v', target=col)
# a board along the outside of the post feet, round all four edges (below the top, so it runs on under the
# bucket openings); the front and back boards run to the outer corners, the side boards stop against them
L_IN, L_OUT, L_Y0, L_Y1 = RAIL_POST, RAIL_POST + 0.045, POST_BOTTOM, POST_BOTTOM + 0.18
abox(FU0 - L_OUT, FU1 + L_OUT, FV0 - L_OUT, FV0 - L_IN, L_Y0, L_Y1, 'u')
abox(FU0 - L_OUT, -(RAIL_LAT + RAIL_POST / 2), FV1 + L_IN, FV1 + L_OUT, L_Y0, L_Y1, 'u')
abox(RAIL_LAT + RAIL_POST / 2, FU1 + L_OUT, FV1 + L_IN, FV1 + L_OUT, L_Y0, L_Y1, 'u')
abox(FU0 - L_OUT, FU0 - L_IN, FV0 - L_IN, FV1 + L_IN, L_Y0, L_Y1, 'v')
abox(FU1 + L_IN, FU1 + L_OUT, FV0 - L_IN, FV1 + L_IN, L_Y0, L_Y1, 'v')

# ---------------------------------------------------------------- materials and export
def image(name, colorspace):
    im = bpy.data.images.load(str(TEX / name), check_existing=True)
    im.colorspace_settings.name = colorspace
    return im

wood = bpy.data.materials.new('SummitBoardwalk_Wood')
wood.use_nodes = True
nt = wood.node_tree
bsdf = next(n for n in nt.nodes if n.type == 'BSDF_PRINCIPLED')
tex_c = nt.nodes.new('ShaderNodeTexImage'); tex_c.image = image('weathered_planks_diff_2k.jpg', 'sRGB')
tex_r = nt.nodes.new('ShaderNodeTexImage'); tex_r.image = image('weathered_planks_rough_2k.jpg', 'Non-Color')
tex_n = nt.nodes.new('ShaderNodeTexImage'); tex_n.image = image('weathered_planks_nor_gl_2k.jpg', 'Non-Color')
nmap = nt.nodes.new('ShaderNodeNormalMap')
nt.links.new(tex_c.outputs['Color'], bsdf.inputs['Base Color'])
nt.links.new(tex_r.outputs['Color'], bsdf.inputs['Roughness'])
nt.links.new(tex_n.outputs['Color'], nmap.inputs['Color'])
nt.links.new(nmap.outputs['Normal'], bsdf.inputs['Normal'])
concrete = bpy.data.materials.new('SummitBoardwalk_Concrete')
concrete.use_nodes = True
next(n for n in concrete.node_tree.nodes if n.type == 'BSDF_PRINCIPLED').inputs['Base Color'].default_value = (.32, .31, .29, 1)

ob = geo.build([wood, concrete])
col_ob = col.build([])

def inspect(o):
    bpy.context.view_layer.update()
    pts = [o.matrix_world @ v.co for v in o.data.vertices]
    o.data.calc_loop_triangles()
    return {'name': o.name, 'min_blender_xyz_m': [round(min(p[i] for p in pts), 3) for i in range(3)],
            'max_blender_xyz_m': [round(max(p[i] for p in pts), 3) for i in range(3)], 'triangles': len(o.data.loop_triangles),
            'zero_area_faces': sum(p.area < 1e-10 for p in o.data.polygons)}

report = {'assets': [inspect(ob), inspect(col_ob)], 'stats': stats,
          'layout': {'bridge_len_m': BRIDGE_LEN, 'pad_len_m': PAD_LEN, 'turn_deg': math.degrees(TURN), 'lookout_top_m': TOP,
                     'risers': RISERS, 'rise_m': round(RISE, 4), 'going_m': GOING, 'pitch_deg': round(math.degrees(math.atan(RISE / GOING)), 1),
                     'flights': FLIGHTS, 'landing_m': LANDING, 'lookout_m': [PLAT_W, PLAT_D],
                     'lookout_centre_uv': [round(c, 3) for c in STAIR.p((p0 + p1) / 2, 0, TOP).xy],
                     'walk_width_m': 2 * DECK_HALF},
          'blender_version': bpy.app.version_string}
for a in report['assets']:
    assert a['zero_area_faces'] == 0, a
bpy.ops.object.select_all(action='DESELECT')
for o in (ob, col_ob):
    o.select_set(True)
bpy.context.view_layer.objects.active = ob
bpy.ops.export_scene.fbx(filepath=str(ROOT / 'Exports/SummitBoardwalk.fbx'), use_selection=True, object_types={'MESH'},
                         axis_forward='-Z', axis_up='Y', apply_scale_options='FBX_SCALE_ALL', bake_space_transform=True,
                         use_tspace=True, mesh_smooth_type='FACE', bake_anim=False, path_mode='STRIP', embed_textures=False)
(ROOT / 'verification.json').write_text(json.dumps(report, indent=2), encoding='utf-8')
print('ASSET_SAVED', json.dumps(report), flush=True)

# ---------------------------------------------------------------- preview: terrain, station block, three views
studio = bpy.data.collections.new('PreviewStudio')
bpy.context.scene.collection.children.link(studio)
col_ob.hide_render = True
tv, tf = [], []
g, nx, nz = GRID, GRID['nx'], GRID['nz']
for r in range(nz):
    for c in range(nx):
        x, z = g['x0'] + c * g['step'], g['z0'] + r * g['step']
        dx, dz = x - OX, z - OZ
        u, v = dx * RX + dz * RZ, dx * FX + dz * FZ
        tv.append((-u, -v, g['heights'][r][c] - OY))
for r in range(nz - 1):
    for c in range(nx - 1):
        i = r * nx + c
        tf.append((i, i + 1, i + nx + 1, i + nx))
tm = bpy.data.meshes.new('PreviewTerrain'); tm.from_pydata(tv, [], tf); tm.update()
terrain = bpy.data.objects.new('PreviewTerrain', tm); studio.objects.link(terrain)
earth = bpy.data.materials.new('PreviewEarth'); earth.use_nodes = True
next(n for n in earth.node_tree.nodes if n.type == 'BSDF_PRINCIPLED').inputs['Base Color'].default_value = (.30, .21, .15, 1)
tm.materials.append(earth)
blk = Builder('PreviewStation', uv=False)   # foundation block and two shells, station-local boxes moved to this origin
blk.box(Vector((-2.5, -15.5, -9.0)), Vector((15, 0, 0)), Vector((0, 15.5, 0)), Vector((0, 0, 9.0)))
for x0 in (-1.74, 8.13):
    blk.box(Vector((x0, -14.55, 0)), Vector((3.66, 0, 0)), Vector((0, 11.35, 0)), Vector((0, 0, 4.7)))
station = blk.build([concrete]); [c.objects.unlink(station) for c in station.users_collection]; studio.objects.link(station)
scene = bpy.context.scene
world = bpy.data.worlds.new('Sky'); world.use_nodes = True; scene.world = world
bg = next(n for n in world.node_tree.nodes if n.type == 'BACKGROUND')
bg.inputs['Color'].default_value = (.5, .6, .75, 1); bg.inputs['Strength'].default_value = .6
sun = bpy.data.lights.new('Sun', 'SUN'); sun.energy = 3.5; sun.angle = math.radians(2)
sun_ob = bpy.data.objects.new('Sun', sun); studio.objects.link(sun_ob); sun_ob.rotation_euler = (math.radians(50), 0, math.radians(-35))
camdata = bpy.data.cameras.new('PreviewCamera'); cam = bpy.data.objects.new('PreviewCamera', camdata); studio.objects.link(cam); scene.camera = cam
scene.render.engine = 'CYCLES'
scene.cycles.samples = 48; scene.cycles.use_denoising = True
scene.render.resolution_x = 1400; scene.render.resolution_y = 900
scene.render.image_settings.file_format = 'PNG'

def B(u, v, y):
    return Vector((-u, -v, y))

def shoot(name, eye, target, lens):
    camdata.lens = lens
    cam.location = eye
    cam.rotation_euler = (target - eye).to_track_quat('-Z', 'Y').to_euler()
    scene.render.filepath = str(ROOT / f'Previews/SummitBoardwalk_{name}.png')
    bpy.ops.render.render(write_still=True)

centre = STAIR.p((p0 + p1) / 2, 0, TOP)
shoot('Side', B(26, 18, 14), B(-1.5, 22, 3), 32)
shoot('FromStation', B(0.0, -3.0, 1.68), B(-1.0, 30, 3.0), 30)
shoot('FromLookout', B(centre.x - 0.4, centre.y + 1.2, TOP + 1.68), B(0.0, 4.0, -6.0), 28)
bpy.ops.wm.save_as_mainfile(filepath=str(ROOT / 'Blender/SummitBoardwalk.blend'), compress=True)
print('BUILD_COMPLETE', flush=True)

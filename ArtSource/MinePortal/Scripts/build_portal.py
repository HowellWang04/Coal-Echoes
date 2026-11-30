"""Build the sealed mine portal, its track and an abandoned mine cart in an isolated background Blender.

A concrete headwall with an arched opening and two wing walls, set into the knob under the summit station's
back-east corner. The arch is boarded up with weathered planks around a rusted grille gate; a 600 mm gauge
track runs out under the gate across the yard to a timber buffer stop at the tip edge, and an empty cart
stands on it. Sizes follow ../layout.json, the same file the terrain script reads.

Coordinates: portal frame X = station right, Z = out of the portal (station forward), Y = up, metres, origin
at the opening centre on the yard floor at the headwall face. Internally points are Vector((X, Z, Y)); Blender
(x, y, z) = (-X, -Z, Y), and the FBX (bake space transform) imports into Unity as local (X, Y, Z).
Run: blender.exe --background --factory-startup --python build_portal.py
"""
import bpy
import json
import math
import random
from pathlib import Path
from mathutils import Vector

ROOT = Path(__file__).resolve().parents[1]
for folder in ['Blender', 'Exports']:
    (ROOT / folder).mkdir(parents=True, exist_ok=True)
L = json.loads((ROOT / 'layout.json').read_text(encoding='utf-8'))
random.seed(1988)

HW = L['headwall']
W, D, HT, FOOT = HW['half_width'], HW['depth'], HW['height'], HW['footing']
SLOPE_FROM, EAST_END = HW['east_slope_from'], HW['east_end_height']
OPEN_HALF, SPRING = L['opening']['half_width'], L['opening']['spring']
T = L['wall_thickness']
FALL = L['yard_fall']
TRACK_END = L['track_end']

BAND, BAND_PROUD = 0.35, 0.06      # arch surround
REVEAL = 1.0                       # depth of the visible opening behind the face
SEAL_Z = -0.45                     # plank face, recessed into the arch
GATE_HALF, GATE_TOP, GATE_BOTTOM = 0.62, 1.95, 0.18
GAUGE = 0.6
SLEEPER = (1.1, 0.14, 0.10)        # across, along, thick
SLEEPER_PITCH = 0.75
CART_Z = 5.6

CONCRETE, WOOD, STEEL, BLACK = range(4)
CONCRETE_UV, STEEL_UV = 3.0, 0.5   # metres per UV unit expected by the Unity materials
TILE = 2.0                         # the plank scan covers 2 m
SEAMS = [124, 344, 573, 806, 1032, 1262, 1493, 1724, 1947, 2172]   # plank seams in the 2048 px scan
STRIPS = [((a + 12) / 2048, (b - 12) / 2048) for a, b in zip(SEAMS, SEAMS[1:])]
UP = Vector((0, 0, 1))


def P(x, z, y):
    return Vector((x, z, y))


def floor_y(z):
    return -FALL * max(0.0, z)


def head_top(x):
    x = max(-W, min(W, x))
    return HT if x <= SLOPE_FROM else HT + (EAST_END - HT) * (x - SLOPE_FROM) / (W - SLOPE_FROM)


class Builder:
    def __init__(self, name):
        self.name = name
        self.verts, self.faces, self.uvs, self.mats = [], [], [], []

    def face(self, pts, mat, outward=None):
        """Planar polygon. If outward is given the winding is flipped to face it."""
        n = (pts[1] - pts[0]).cross(pts[2] - pts[0])
        if outward is not None and n.dot(outward) < 0:
            pts = list(reversed(pts))
            n = -n
        n.normalize()
        scale = {CONCRETE: CONCRETE_UV, STEEL: STEEL_UV}.get(mat, 1.0)
        if abs(n.z) > 0.7:
            uv = [(p.x / scale, p.y / scale) for p in pts]
        else:
            t = UP.cross(n).normalized()
            uv = [(p.dot(t) / scale, p.z / scale) for p in pts]
        base = len(self.verts)
        self.verts += [(-p.x, -p.y, p.z) for p in pts]
        self.faces.append(tuple(range(base, base + len(pts))))
        self.uvs.append(uv)
        self.mats.append(mat)

    def box(self, c, A, B, C, mat):
        """c + i*A + j*B + k*C; for wood A is the grain axis."""
        if A.cross(B).dot(C) < 0:
            c, C = c + C, -C
        quads = [(c + C, A, B, 'A1'), (c, B, A, 'A2'), (c + A, B, C, 'E'), (c, C, B, 'E'),
                 (c + B, C, A, 'A2'), (c, A, C, 'A1')]
        if mat != WOOD:
            for o, e1, e2, _ in quads:
                self.face([o, o + e1, o + e1 + e2, o + e2], mat)
            return
        strip = random.choice(STRIPS)
        v0 = random.random()
        for o, e1, e2, kind in quads:
            corners = [o, o + e1, o + e1 + e2, o + e2]
            if kind == 'A1':
                along, across, flip = e1.length, e2.length, False
            else:
                along, across, flip = e2.length, e1.length, True
            su = min(1 / TILE, (strip[1] - strip[0]) / max(across, 1e-6))
            uv = []
            for t1, t2 in [(0, 0), (1, 0), (1, 1), (0, 1)]:
                ta, tc = (t2, t1) if flip else (t1, t2)
                uv.append((strip[0] + tc * across * su, v0 + ta * along / TILE))
            base = len(self.verts)
            self.verts += [(-p.x, -p.y, p.z) for p in corners]
            self.faces.append((base, base + 1, base + 2, base + 3))
            self.uvs.append(uv)
            self.mats.append(WOOD)

    def aabox(self, x0, x1, z0, z1, y0, y1, mat, grain='x'):
        """Axis-aligned box; grain picks the long axis for wood."""
        c = P(x0, z0, y0)
        ax = {'x': P(x1 - x0, 0, 0), 'z': P(0, z1 - z0, 0), 'y': P(0, 0, y1 - y0)}
        order = {'x': 'xzy', 'z': 'zxy', 'y': 'yxz'}[grain]
        self.box(c, ax[order[0]], ax[order[1]], ax[order[2]], mat)

    def cylinder(self, centre, axis, radius, length, mat, segments=14):
        """Closed cylinder around a unit axis, centred on centre."""
        axis = axis.normalized()
        a = axis.cross(UP if abs(axis.z) < 0.9 else Vector((1, 0, 0))).normalized()
        b = axis.cross(a)
        ring = [a * math.cos(2 * math.pi * i / segments) + b * math.sin(2 * math.pi * i / segments) for i in range(segments)]
        h = axis * (length / 2)
        for i in range(segments):
            r0, r1 = ring[i] * radius, ring[(i + 1) % segments] * radius
            self.face([centre - h + r0, centre - h + r1, centre + h + r1, centre + h + r0], mat, outward=r0 + r1)
        self.face([centre + h + r * radius for r in ring], mat, outward=axis)
        self.face([centre - h + r * radius for r in ring], mat, outward=-axis)

    def build(self, materials):
        # The FBX orders submeshes by first use, so group faces by slot to keep Unity's order = slot order.
        order = sorted(range(len(self.faces)), key=lambda i: self.mats[i])
        self.faces, self.uvs, self.mats = [self.faces[i] for i in order], [self.uvs[i] for i in order], [self.mats[i] for i in order]
        mesh = bpy.data.meshes.new(self.name)
        mesh.from_pydata(self.verts, [], self.faces)
        for m in materials:
            mesh.materials.append(m)
        mesh.polygons.foreach_set('material_index', self.mats)
        layer = mesh.uv_layers.new(name='UVMap')
        layer.data.foreach_set('uv', [c for uv in self.uvs for t in uv for c in t])
        mesh.validate()
        mesh.update()
        ob = bpy.data.objects.new(self.name, mesh)
        bpy.context.scene.collection.objects.link(ob)
        return ob


portal = Builder('MinePortal')
cart = Builder('MineCart')

# ---------------------------------------------------------------- headwall
def arch(offset, steps=16):
    """Arch outline from the left jamb foot over the crown to the right jamb foot."""
    r = OPEN_HALF + offset
    pts = [(-r, 0.0)]
    for i in range(steps + 1):
        a = math.pi - math.pi * i / steps
        pts.append((r * math.cos(a), SPRING + r * math.sin(a)))
    pts.append((r, 0.0))
    return pts

inner, outer = arch(0.0), arch(BAND)
fwd, back = P(0, 1, 0), P(0, -1, 0)
side = OPEN_HALF + BAND
# face panels left and right of the surround, under the sill, and above the arch
portal.face([P(-W, 0, -FOOT), P(-side, 0, -FOOT), P(-side, 0, HT), P(-W, 0, HT)], CONCRETE, fwd)
right = [P(side, 0, -FOOT), P(W, 0, -FOOT), P(W, 0, head_top(W))]
if SLOPE_FROM > side:
    right.append(P(SLOPE_FROM, 0, HT))
right.append(P(side, 0, head_top(side)))
portal.face(right, CONCRETE, fwd)
portal.face([P(-side, 0, -FOOT), P(side, 0, -FOOT), P(side, 0, 0), P(-side, 0, 0)], CONCRETE, fwd)
crown = outer[1:-1]
for (x0, y0), (x1, y1) in zip(crown, crown[1:]):
    portal.face([P(x0, 0, y0), P(x1, 0, y1), P(x1, 0, head_top(x1)), P(x0, 0, head_top(x0))], CONCRETE, fwd)
def radial(p0, p1):
    """Direction away from the opening at the middle of an outline segment."""
    mx, my = (p0[0] + p1[0]) / 2, (p0[1] + p1[1]) / 2
    return P(mx, 0, my - SPRING) if my > SPRING + 1e-6 else P(math.copysign(1, mx), 0, 0)

# the surround: proud ring, its outer edge, and the reveal running back into the opening
for (a0, a1), (b0, b1) in zip(zip(inner, inner[1:]), zip(outer, outer[1:])):
    portal.face([P(a0[0], BAND_PROUD, a0[1]), P(a1[0], BAND_PROUD, a1[1]), P(b1[0], BAND_PROUD, b1[1]), P(b0[0], BAND_PROUD, b0[1])], CONCRETE, fwd)
    portal.face([P(b0[0], 0, b0[1]), P(b1[0], 0, b1[1]), P(b1[0], BAND_PROUD, b1[1]), P(b0[0], BAND_PROUD, b0[1])], CONCRETE, radial(b0, b1))
    portal.face([P(a0[0], -REVEAL, a0[1]), P(a1[0], -REVEAL, a1[1]), P(a1[0], BAND_PROUD, a1[1]), P(a0[0], BAND_PROUD, a0[1])], CONCRETE, -radial(a0, a1))
portal.face([P(-OPEN_HALF, BAND_PROUD, 0.02), P(OPEN_HALF, BAND_PROUD, 0.02), P(OPEN_HALF, -REVEAL, 0.02), P(-OPEN_HALF, -REVEAL, 0.02)], CONCRETE, UP)
# top, ends and back of the block
portal.face([P(-W, 0, HT), P(SLOPE_FROM, 0, HT), P(SLOPE_FROM, -D, HT), P(-W, -D, HT)], CONCRETE, UP)
portal.face([P(SLOPE_FROM, 0, HT), P(W, 0, EAST_END), P(W, -D, EAST_END), P(SLOPE_FROM, -D, HT)], CONCRETE, UP + P(0.5, 0, 0))
portal.face([P(-W, 0, -FOOT), P(-W, 0, HT), P(-W, -D, HT), P(-W, -D, -FOOT)], CONCRETE, P(-1, 0, 0))
portal.face([P(W, 0, -FOOT), P(W, 0, EAST_END), P(W, -D, EAST_END), P(W, -D, -FOOT)], CONCRETE, P(1, 0, 0))
portal.face([P(-W, -D, -FOOT), P(W, -D, -FOOT), P(W, -D, EAST_END), P(SLOPE_FROM, -D, HT), P(-W, -D, HT)], CONCRETE, back)

# ---------------------------------------------------------------- wing walls
for w in L['wings']:
    s, a = w['side'], math.radians(w['angle_deg'])
    d = Vector((s * math.cos(a), math.sin(a)))
    st = Vector((s * W, 0.0))                               # meets the headwall face
    bk = st - d * L['wing_back']                            # runs back into the headwall to close the outer corner
    en = st + d * w['length']
    out = Vector((s * math.sin(a), -math.cos(a)))          # away from the yard
    bo, so, eo = bk + out * T, st + out * T, en + out * T
    ta, tb = w['start_height'], w['end_height']
    yard_side = P(-out.x, -out.y, 0)
    for (p0, p1), sgn in (((bk, en), 1), ((bo, eo), -1)):
        q = p0 + (p1 - p0) * (L['wing_back'] / (L['wing_back'] + w['length']))
        portal.face([P(p0.x, p0.y, -FOOT), P(p1.x, p1.y, -FOOT), P(p1.x, p1.y, tb), P(q.x, q.y, ta), P(p0.x, p0.y, ta)], CONCRETE, yard_side * sgn)
    portal.face([P(bk.x, bk.y, ta), P(st.x, st.y, ta), P(so.x, so.y, ta), P(bo.x, bo.y, ta)], CONCRETE, UP)
    portal.face([P(st.x, st.y, ta), P(en.x, en.y, tb), P(eo.x, eo.y, tb), P(so.x, so.y, ta)], CONCRETE, UP)
    portal.face([P(en.x, en.y, -FOOT), P(eo.x, eo.y, -FOOT), P(eo.x, eo.y, tb), P(en.x, en.y, tb)], CONCRETE, P(d.x, d.y, 0))
    portal.face([P(bk.x, bk.y, -FOOT), P(bo.x, bo.y, -FOOT), P(bo.x, bo.y, ta), P(bk.x, bk.y, ta)], CONCRETE, P(-d.x, -d.y, 0))

# ---------------------------------------------------------------- seal: planks round a grille gate
def arch_height(x):
    return SPRING + math.sqrt(max(0.0, OPEN_HALF ** 2 - x ** 2))

portal.face([P(-OPEN_HALF, -0.8, 0), P(OPEN_HALF, -0.8, 0)] + [P(x, -0.8, y) for x, y in reversed(arch(0.0)[1:-1])], BLACK, fwd)
x = -OPEN_HALF + 0.01
missing = random.randrange(3, 13)
k = 0
while x < OPEN_HALF - 0.05:
    wdt = min(random.uniform(0.15, 0.19), OPEN_HALF - 0.01 - x)
    xc = x + wdt / 2
    y0 = GATE_TOP + 0.08 if abs(xc) < GATE_HALF + 0.05 else 0.02
    y1 = arch_height(max(abs(x), abs(x + wdt))) - random.uniform(0.02, 0.10)
    if k == missing:
        y1 = min(y1, y0 + random.uniform(0.4, 0.7))          # one board snapped off near the crown
    if y1 > y0 + 0.1:
        portal.aabox(x, x + wdt - 0.012, SEAL_Z - 0.05, SEAL_Z, y0, y1, WOOD, grain='y')
    x += wdt
    k += 1
for y in (GATE_TOP + 0.35, GATE_TOP + 0.95):                  # battens across the upper boards
    half = math.sqrt(max(0.0, OPEN_HALF ** 2 - (y + 0.11 - SPRING) ** 2)) - 0.06
    portal.aabox(-half, half, SEAL_Z, SEAL_Z + 0.04, y, y + 0.11, WOOD, grain='x')
for sx in (-1, 1):                                            # battens on the boards beside the gate
    xa, xb = sorted((sx * (GATE_HALF + 0.08), sx * (OPEN_HALF - 0.04)))
    for y in (0.45, 1.45):
        portal.aabox(xa, xb, SEAL_Z, SEAL_Z + 0.04, y, y + 0.11, WOOD, grain='x')
# gate: frame, bars, two flat rails, hinges and a padlock on the hasp
GZ = SEAL_Z - 0.02
bar = 0.045
portal.aabox(-GATE_HALF, GATE_HALF, GZ - bar, GZ, GATE_TOP - bar, GATE_TOP, STEEL)
portal.aabox(-GATE_HALF, GATE_HALF, GZ - bar, GZ, GATE_BOTTOM, GATE_BOTTOM + bar, STEEL)
for sx in (-1, 1):
    portal.aabox(sx * GATE_HALF - (bar if sx > 0 else 0), sx * GATE_HALF + (0 if sx > 0 else bar), GZ - bar, GZ, GATE_BOTTOM, GATE_TOP, STEEL)
n_bars = 9
for i in range(1, n_bars + 1):
    bx = -GATE_HALF + 2 * GATE_HALF * i / (n_bars + 1)
    portal.aabox(bx - 0.011, bx + 0.011, GZ - 0.035, GZ - 0.013, GATE_BOTTOM + bar, GATE_TOP - bar, STEEL)
for y in (0.75, 1.40):
    portal.aabox(-GATE_HALF, GATE_HALF, GZ - 0.012, GZ, y, y + 0.05, STEEL)
for y in (0.45, 1.65):
    portal.aabox(-GATE_HALF - 0.09, -GATE_HALF + 0.12, GZ - 0.02, GZ + 0.005, y, y + 0.06, STEEL)
portal.aabox(GATE_HALF - 0.10, GATE_HALF + 0.10, GZ - 0.02, GZ + 0.005, 1.02, 1.08, STEEL)
portal.aabox(GATE_HALF + 0.02, GATE_HALF + 0.08, GZ + 0.005, GZ + 0.035, 0.93, 1.02, STEEL)

# ---------------------------------------------------------------- track and buffer stop
RAIL = [(0.075, 0.012), (0.012, 0.050), (0.040, 0.025)]       # foot, web, head: width, height
SLEEPER_TOP = 0.06

def rail_run(xc, z0, z1):
    a = P(0, z1 - z0, floor_y(z1) - floor_y(z0))
    y = floor_y(z0) + SLEEPER_TOP
    for wdt, hgt in RAIL:
        portal.box(P(xc - wdt / 2, z0, y), a, P(wdt, 0, 0), P(0, 0, hgt), STEEL)
        y += hgt

z = -0.7
while z < TRACK_END:
    if random.random() > 0.06:                                # a few sleepers have rotted away
        jx, jz = random.uniform(-0.03, 0.03), random.uniform(-0.03, 0.03)
        y = floor_y(z) + SLEEPER_TOP
        portal.aabox(-SLEEPER[0] / 2 + jx, SLEEPER[0] / 2 + jx, z + jz, z + jz + SLEEPER[1], y - SLEEPER[2], y, WOOD, grain='x')
    z += SLEEPER_PITCH
for sx in (-1, 1):
    rail_run(sx * GAUGE / 2, -0.75, TRACK_END + 0.25)
bz = TRACK_END + 0.35
by = floor_y(bz)
for sx in (-1, 1):
    portal.aabox(sx * 0.5 - 0.09, sx * 0.5 + 0.09, bz, bz + 0.18, by - 0.4, by + 0.95, WOOD, grain='y')
    portal.box(P(sx * 0.5 - 0.06, bz + 0.18, by + 0.55), P(0, 0.75, -0.62), P(0.12, 0, 0), P(0, 0.0, 0.12), WOOD)
portal.aabox(-0.75, 0.75, bz - 0.2, bz, by + 0.40, by + 0.62, WOOD, grain='x')

# ---------------------------------------------------------------- mine cart, empty, left where it stopped
CL, CW, CH = 1.9, 0.86, 0.60                                  # body length, width, height
WHEEL_R, WHEELBASE = 0.15, 0.55
rail_top = SLEEPER_TOP + sum(h for _, h in RAIL)
cy0 = floor_y(CART_Z) + rail_top + 2 * WHEEL_R - 0.03          # body floor
x0, x1, z0, z1, ya, yb = -CW / 2, CW / 2, CART_Z - CL / 2, CART_Z + CL / 2, cy0, cy0 + CH
t = 0.03
cart.face([P(x0, z0, ya), P(x1, z0, ya), P(x1, z1, ya), P(x0, z1, ya)], STEEL, -UP)
for (pa, pb, n) in [((x0, z0), (x1, z0), P(0, -1, 0)), ((x1, z0), (x1, z1), P(1, 0, 0)),
                    ((x1, z1), (x0, z1), P(0, 1, 0)), ((x0, z1), (x0, z0), P(-1, 0, 0))]:
    cart.face([P(pa[0], pa[1], ya), P(pb[0], pb[1], ya), P(pb[0], pb[1], yb), P(pa[0], pa[1], yb)], STEEL, n)
    ia = (pa[0] - math.copysign(t, pa[0]), pa[1] - math.copysign(t, pa[1] - CART_Z))
    ib = (pb[0] - math.copysign(t, pb[0]), pb[1] - math.copysign(t, pb[1] - CART_Z))
    cart.face([P(ia[0], ia[1], ya + t), P(ib[0], ib[1], ya + t), P(ib[0], ib[1], yb), P(ia[0], ia[1], yb)], STEEL, -n)
    cart.face([P(pa[0], pa[1], yb), P(pb[0], pb[1], yb), P(ib[0], ib[1], yb), P(ia[0], ia[1], yb)], STEEL, UP)
cart.face([P(x0 + t, z0 + t, ya + t), P(x1 - t, z0 + t, ya + t), P(x1 - t, z1 - t, ya + t), P(x0 + t, z1 - t, ya + t)], STEEL, UP)
for sx in (-1, 1):                                            # rim angles and side ribs
    cart.aabox(sx * CW / 2 - 0.035 * (sx < 0), sx * CW / 2 + 0.035 * (sx > 0), z0, z1, yb - 0.06, yb, STEEL)
    for rz in (CART_Z - 0.45, CART_Z + 0.45):
        cart.aabox(sx * CW / 2 - 0.02 * (sx < 0), sx * CW / 2 + 0.02 * (sx > 0), rz - 0.03, rz + 0.03, ya, yb - 0.06, STEEL)
for ez in (z0, z1):                                           # end bumpers and couplers
    sz = -1 if ez == z0 else 1
    cart.aabox(-CW / 2 + 0.05, CW / 2 - 0.05, ez + sz * 0.0, ez + sz * 0.08, ya + 0.08, ya + 0.22, STEEL)
    cart.aabox(-0.05, 0.05, ez + sz * 0.08, ez + sz * 0.22, ya + 0.12, ya + 0.18, STEEL)
wheel_y = floor_y(CART_Z) + rail_top + WHEEL_R
for az in (CART_Z - WHEELBASE / 2, CART_Z + WHEELBASE / 2):
    cart.cylinder(P(0, az, wheel_y), P(1, 0, 0), 0.03, GAUGE + 0.2, STEEL, 8)
    for sx in (-1, 1):
        cart.cylinder(P(sx * GAUGE / 2, az, wheel_y), P(1, 0, 0), WHEEL_R, 0.07, STEEL)
        cart.cylinder(P(sx * (GAUGE / 2 - 0.045), az, wheel_y), P(1, 0, 0), WHEEL_R + 0.02, 0.02, STEEL)
    cart.aabox(-GAUGE / 2 + 0.09, GAUGE / 2 - 0.09, az - 0.05, az + 0.05, wheel_y + 0.02, ya, STEEL)

# ---------------------------------------------------------------- materials and export
def flat(name, rgb):
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    next(n for n in m.node_tree.nodes if n.type == 'BSDF_PRINCIPLED').inputs['Base Color'].default_value = (*rgb, 1)
    return m

mats = [flat('Concrete', (.36, .35, .32)), flat('Wood', (.30, .25, .19)), flat('RustySteel', (.22, .12, .07)), flat('Black', (0, 0, 0))]
portal_ob = portal.build(mats)
cart_ob = cart.build([mats[STEEL]])

def inspect(o):
    bpy.context.view_layer.update()
    pts = [o.matrix_world @ v.co for v in o.data.vertices]
    o.data.calc_loop_triangles()
    return {'name': o.name, 'min_blender_xyz_m': [round(min(p[i] for p in pts), 3) for i in range(3)],
            'max_blender_xyz_m': [round(max(p[i] for p in pts), 3) for i in range(3)], 'triangles': len(o.data.loop_triangles),
            'zero_area_faces': sum(p.area < 1e-10 for p in o.data.polygons),
            'materials_used': sorted({p.material_index for p in o.data.polygons})}

report = {'assets': [inspect(portal_ob), inspect(cart_ob)], 'blender_version': bpy.app.version_string}
for a in report['assets']:
    assert a['zero_area_faces'] == 0, a
assert report['assets'][0]['materials_used'] == [0, 1, 2, 3], report
bpy.ops.object.select_all(action='DESELECT')
for o in (portal_ob, cart_ob):
    o.select_set(True)
bpy.context.view_layer.objects.active = portal_ob
bpy.ops.export_scene.fbx(filepath=str(ROOT / 'Exports/MinePortal.fbx'), use_selection=True, object_types={'MESH'},
                         axis_forward='-Z', axis_up='Y', apply_scale_options='FBX_SCALE_ALL', bake_space_transform=True,
                         use_tspace=True, mesh_smooth_type='FACE', bake_anim=False, path_mode='STRIP', embed_textures=False)
(ROOT / 'verification.json').write_text(json.dumps(report, indent=2), encoding='utf-8')
bpy.ops.wm.save_as_mainfile(filepath=str(ROOT / 'Blender/MinePortal.blend'), compress=True)
print('BUILD_COMPLETE', json.dumps(report), flush=True)

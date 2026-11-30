"""Build the steel mine headframe over the portal's track in an isolated background Blender.

A tapered four-post tower straddles the track on the yard, centred on the mine cart. Two guide rails run up the
shaft from a cage round the cart, whose ropes pass over two sheave wheels and away past a triangulated stay.
A clad head house tops the tower, and a grated gangway links the tower's open landing to a gap in the deck railing
at deck height. The whole group stands west of the station, clear of the sight line from the lookout to the plant.

Coordinates: the portal's layout frame (../../MinePortal/layout.json), u, v, Y in metres, origin on the foundation top;
layout v = 12 is the foundation's west wall, where the gangway meets the deck. PlaceHeadframe.cs puts the frame on the
station as layout.json's placement says. Internally points are Vector((u, v, Y)); Blender (x, y, z) = (-u, -v, Y), and
the FBX (bake space transform) imports into Unity as local (u, Y, v).
Run: blender.exe --background --factory-startup --python build_headframe.py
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
SITE = json.loads((ROOT / 'Survey/site.json').read_text(encoding='utf-8'))
GROUND = {(g[0], g[1]): g[2] for g in SITE['ground']}
random.seed(1988)

CU, CV = 6.5, 22.65                # tower centre: on the track, over the cart
FOOT_Y = -11.45                    # yard floor
FOOT_HALF, TOP_HALF = 2.15, 1.6
TOP_Y = 4.8                        # house floor above the deck
LEVELS = [-8.0, -4.0, 0.0, TOP_Y]
POST, GIRT, BRACE = 0.26, 0.16, 0.08
HOUSE_HALF = 2.2
BAND_TOP, ROOF_Y = TOP_Y + 1.4, TOP_Y + 3.0
AXLE_Y, SHEAVE_R, SHEAVE_V = 3.3, 1.4, 0.62
GUIDE_V = 1.3
STAY_U = 16.0
GANG_U, GANG_HALF = 4.7, 0.55      # matches HEADFRAME_GAP in ../SummitBoardwalk/Scripts/build_boardwalk.py (station v = GANG_U - 2.5)
LAND_S, LAND_N, LAND_W, LAND_E = CV - 2.8, CV + 2.4, CU - 2.6, CU + 2.6
SHAFT_U, SHAFT_V = 1.1, 1.65       # half opening of the shaft through the landing
HEAD_WALL_Y = -5.1

CONCRETE, STEEL = range(2)
CONCRETE_UV, STEEL_UV = 3.0, 2.4   # metres per UV unit; the rust scan repeats visibly at the motor's 0.5 m
UP = Vector((0, 0, 1))


def P(u, v, y):
    return Vector((u, v, y))


class Builder:
    def __init__(self, name):
        self.name = name
        self.verts, self.faces, self.uvs, self.mats = [], [], [], []
        self.offset, self.swap = (0.0, 0.0), False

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
        if self.swap:
            uv = [(b, a) for a, b in uv]
        uv = [(a + self.offset[0], b + self.offset[1]) for a, b in uv]
        base = len(self.verts)
        self.verts += [(-p.x, -p.y, p.z) for p in pts]
        self.faces.append(tuple(range(base, base + len(pts))))
        self.uvs.append(uv)
        self.mats.append(mat)

    def box(self, c, A, B, C, mat):
        """c + i*A + j*B + k*C. Every member samples its own patch of rust, so neighbours never line up."""
        self.offset, self.swap = (random.random(), random.random()), random.random() < 0.5
        if A.cross(B).dot(C) < 0:
            c, C = c + C, -C
        for o, e1, e2 in [(c + C, A, B), (c, B, A), (c + A, B, C), (c, C, B), (c + B, C, A), (c, A, C)]:
            self.face([o, o + e1, o + e1 + e2, o + e2], mat)

    def aabox(self, u0, u1, v0, v1, y0, y1, mat):
        self.box(P(u0, v0, y0), P(u1 - u0, 0, 0), P(0, v1 - v0, 0), P(0, 0, y1 - y0), mat)

    def beam(self, a, b, w, h, mat=STEEL):
        """Rectangular member from a to b."""
        d = (b - a).normalized()
        s = d.cross(UP if abs(d.z) < 0.95 else Vector((1, 0, 0))).normalized()
        t = s.cross(d)
        self.box(a - s * (w / 2) - t * (h / 2), b - a, s * w, t * h, mat)

    def cylinder(self, centre, axis, radius, length, mat=STEEL, segments=14):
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


frame = Builder('MineHeadframe')
col = Builder('MineHeadframe_Collision')


def half_at(y):
    return FOOT_HALF + (TOP_HALF - FOOT_HALF) * (y - FOOT_Y) / (TOP_Y - FOOT_Y)


def leg(su, sv, y):
    h = half_at(y)
    return P(CU + su * h, CV + sv * h, y)


def pier(p, depth=0.9):
    """Concrete block under a column foot; p is the top of the block."""
    frame.aabox(p.x - 0.42, p.x + 0.42, p.y - 0.42, p.y + 0.42, p.z - depth, p.z, CONCRETE)


# ---------------------------------------------------------------- tower
base_y = FOOT_Y + 0.3
for su in (-1, 1):
    for sv in (-1, 1):
        pier(leg(su, sv, base_y))
        heights = [base_y] + LEVELS
        for y0, y1 in zip(heights, heights[1:]):               # one length per storey, each with its own rust
            frame.beam(leg(su, sv, y0), leg(su, sv, y1), POST, POST)

NORTH, EAST, SOUTH, WEST = ((1, 1), (-1, 1)), ((1, -1), (1, 1)), ((-1, -1), (1, -1)), ((-1, 1), (-1, -1))
for a, b in (NORTH, EAST, SOUTH, WEST):
    for y in LEVELS:
        frame.beam(leg(*a, y), leg(*b, y), GIRT, GIRT)
    bays = list(zip([base_y] + LEVELS, LEVELS))
    if (a, b) in (NORTH, SOUTH):
        bays = bays[1:]                                        # the track runs out through these two faces
    if (a, b) == EAST:
        bays = bays[:-1]                                       # the sheaves overhang this face
    for y0, y1 in bays:
        frame.beam(leg(*a, y0), leg(*b, y1), BRACE, BRACE)
        frame.beam(leg(*b, y0), leg(*a, y1), BRACE, BRACE)

# ---------------------------------------------------------------- guide rails and buntons up the shaft
for sv in (-1, 1):
    v = CV + sv * GUIDE_V
    frame.beam(P(CU, v, FOOT_Y), P(CU, v, AXLE_Y - 0.3), 0.14, 0.2)
    for y in LEVELS[:-1]:
        half = half_at(y)
        frame.beam(P(CU - half, v, y), P(CU + half, v, y), 0.12, 0.12)

# ---------------------------------------------------------------- cage round the cart
CAGE_U, CAGE_V, CAGE_Y0, CAGE_H = 0.62, 1.12, FOOT_Y + 0.14, 2.7
for su in (-1, 1):
    for sv in (-1, 1):
        frame.beam(P(CU + su * CAGE_U, CV + sv * CAGE_V, CAGE_Y0), P(CU + su * CAGE_U, CV + sv * CAGE_V, CAGE_Y0 + CAGE_H), 0.08, 0.08)
    for y in (CAGE_Y0, CAGE_Y0 + 1.25, CAGE_Y0 + CAGE_H):
        frame.beam(P(CU + su * CAGE_U, CV - CAGE_V, y), P(CU + su * CAGE_U, CV + CAGE_V, y), 0.08, 0.08)
    frame.beam(P(CU + su * CAGE_U, CV - CAGE_V, CAGE_Y0 + 1.25), P(CU + su * CAGE_U, CV + CAGE_V, CAGE_Y0 + CAGE_H), 0.05, 0.05)
for sv in (-1, 1):
    v = CV + sv * CAGE_V
    frame.beam(P(CU - CAGE_U, v, CAGE_Y0 + CAGE_H), P(CU + CAGE_U, v, CAGE_Y0 + CAGE_H), 0.1, 0.1)
    v0, v1 = (v - 0.02, v + 0.12) if sv > 0 else (v - 0.12, v + 0.02)
    frame.aabox(CU - 0.14, CU + 0.14, v0, v1, CAGE_Y0 + 1.1, CAGE_Y0 + 1.45, STEEL)            # shoes on the guide rails
    frame.aabox(CU - 0.14, CU + 0.14, v0, v1, CAGE_Y0 + CAGE_H - 0.3, CAGE_Y0 + CAGE_H + 0.05, STEEL)
head = CAGE_Y0 + CAGE_H + 0.24
frame.beam(P(CU, CV - CAGE_V, head), P(CU, CV + CAGE_V, head), 0.16, 0.22)
for sv in (-1, 1):
    frame.beam(P(CU, CV + sv * CAGE_V, CAGE_Y0 + CAGE_H), P(CU, CV + sv * CAGE_V, head), 0.1, 0.1)

# ---------------------------------------------------------------- sheaves hung past the east face, ropes down the shaft
WHEEL_U = CU + SHEAVE_R                                       # the rope drops straight onto the cage from the rim
for sv in (-1, 1):
    frame.beam(P(CU - half_at(AXLE_Y), CV + sv * 1.25, AXLE_Y - 0.26), P(WHEEL_U + 1.7, CV + sv * 1.25, AXLE_Y - 0.26), 0.2, 0.28)
frame.cylinder(P(WHEEL_U, CV, AXLE_Y), P(0, 1, 0), 0.09, 2.5)
stay_tips = [P(STAY_U, CV - 1.9, GROUND[(16.0, 20.75)] + 0.3), P(STAY_U, CV + 1.9, GROUND[(16.0, 24.55)] + 0.3)]
for sv, tip in zip((-1, 1), stay_tips):
    centre = P(WHEEL_U, CV + sv * SHEAVE_V, AXLE_Y)
    frame.cylinder(centre, P(0, 1, 0), 0.24, 0.3)
    segments = 28
    ring = [centre + P(math.cos(2 * math.pi * i / segments), 0, math.sin(2 * math.pi * i / segments)) * SHEAVE_R for i in range(segments)]
    for i in range(segments):
        frame.beam(ring[i], ring[(i + 1) % segments], 0.16, 0.14)
    for i in range(0, segments, 4):
        frame.beam(centre, ring[i], 0.05, 0.08)
    frame.cylinder(P(CU, CV + sv * SHEAVE_V, (head + AXLE_Y) / 2), UP, 0.022, AXLE_Y - head, segments=6)
    flat_dir = Vector((tip.x, tip.z)) - Vector((WHEEL_U, AXLE_Y))
    a = math.atan2(flat_dir.y, flat_dir.x) + math.asin(SHEAVE_R / flat_dir.length)
    start = centre + P(-math.sin(a), 0, math.cos(a)) * SHEAVE_R
    end = P(tip.x - 0.3, centre.y, tip.z + 0.15)
    frame.cylinder((start + end) / 2, end - start, 0.022, (end - start).length, segments=6)

# ---------------------------------------------------------------- stay: a triangulated truss each side, running east
for sv, tip in zip((-1, 1), stay_tips):
    pier(tip, 2.4)
    top = leg(1, sv, 4.4)
    low = leg(1, sv, -6.0)
    frame.beam(top, tip, 0.28, 0.28)
    frame.beam(low, tip, 0.2, 0.2)
    panels = 5
    for k in range(1, panels):
        a = top.lerp(tip, k / panels)
        b = low.lerp(tip, k / panels)
        frame.beam(a, b, 0.09, 0.09)
        frame.beam(a, low.lerp(tip, (k - 1) / panels), 0.07, 0.07)
    # outer end of the sheave bearing beam ties back to the stay
    frame.beam(P(WHEEL_U + 1.7, CV + sv * 1.25, AXLE_Y - 0.26), top.lerp(tip, 0.1), 0.12, 0.12)
for t in (0.2, 0.45, 0.7):
    a, b = [leg(1, s, 4.4).lerp(tip, t) for s, tip in zip((-1, 1), stay_tips)]
    frame.beam(a, b, 0.12, 0.12)

# ---------------------------------------------------------------- head house: clad band under an open lattice band
H = HOUSE_HALF
corners = [P(CU - H, CV - H, 0), P(CU + H, CV - H, 0), P(CU + H, CV + H, 0), P(CU - H, CV + H, 0)]
frame.aabox(CU - H, CU + H, CV - H, CV + H, TOP_Y, TOP_Y + 0.14, STEEL)
frame.aabox(CU - H - 0.2, CU + H + 0.2, CV - H - 0.2, CV + H + 0.2, ROOF_Y, ROOF_Y + 0.16, STEEL)
for i in range(4):
    a, b = corners[i], corners[(i + 1) % 4]
    along = (b - a).normalized()
    out = Vector((along.y, -along.x, 0))
    length = (b - a).length
    frame.beam(a + UP * TOP_Y, a + UP * ROOF_Y, 0.2, 0.2)
    frame.box(a + UP * (TOP_Y + 0.14), b - a, out * 0.04, UP * (BAND_TOP - TOP_Y - 0.14), STEEL)
    for k in range(1, int(length / 0.42)):
        p = a + along * (k * 0.42) + out * 0.04
        frame.beam(p + UP * (TOP_Y + 0.14), p + UP * BAND_TOP, 0.06, 0.05)
    frame.beam(a + UP * BAND_TOP, b + UP * BAND_TOP, 0.14, 0.14)
    frame.beam(a + UP * ROOF_Y, b + UP * ROOF_Y, 0.14, 0.14)
    bays = 4
    for k in range(bays):
        p0 = a + along * (length * k / bays)
        p1 = a + along * (length * (k + 1) / bays)
        if k:
            frame.beam(p0 + UP * BAND_TOP, p0 + UP * ROOF_Y, 0.08, 0.08)
        lo, hi = (p0, p1) if k % 2 else (p1, p0)
        frame.beam(lo + UP * BAND_TOP, hi + UP * ROOF_Y, 0.05, 0.05)

# ---------------------------------------------------------------- grated landing round the shaft
BAR, PITCH = 0.03, 0.09


def grating(u0, u1, v0, v1, y=0.0):
    """Rim angles and bearing bars along v, with cross bars: open floor seen from above and below."""
    for u, w in ((u0, u0 + 0.06), (u1 - 0.06, u1)):
        frame.aabox(u, w, v0, v1, y - 0.1, y, STEEL)
    for v, w in ((v0, v0 + 0.06), (v1 - 0.06, v1)):
        frame.aabox(u0, u1, v, w, y - 0.1, y, STEEL)
    n = int((u1 - u0) / PITCH)
    for i in range(1, n):
        u = u0 + (u1 - u0) * i / n
        frame.aabox(u - BAR / 2, u + BAR / 2, v0, v1, y - 0.06, y - 0.005, STEEL)
    m = max(1, int((v1 - v0) / 0.6))
    for i in range(1, m):
        v = v0 + (v1 - v0) * i / m
        frame.aabox(u0, u1, v - 0.015, v + 0.015, y - 0.1, y - 0.02, STEEL)


def rail_side(a, b):
    """Railing and a collision wall along one edge."""
    frame.beam(a + UP * 1.05, b + UP * 1.05, 0.05, 0.05)
    frame.beam(a + UP * 0.55, b + UP * 0.55, 0.03, 0.03)
    count = max(1, round((b - a).length / 1.2))
    for k in range(count + 1):
        p = a.lerp(b, k / count)
        frame.beam(p, p + UP * 1.05, 0.05, 0.05)
    col.beam(a + UP * 0.6, b + UP * 0.6, 0.1, 1.2)


su0, su1, sv0, sv1 = CU - SHAFT_U, CU + SHAFT_U, CV - SHAFT_V, CV + SHAFT_V
gu0, gu1 = GANG_U - GANG_HALF, GANG_U + GANG_HALF
floors = [(LAND_W, su0, LAND_S, LAND_N), (su1, LAND_E, LAND_S, LAND_N), (su0, su1, LAND_S, sv0), (su0, su1, sv1, LAND_N)]
for u0, u1, v0, v1 in floors:
    grating(u0, u1, v0, v1)
    col.aabox(u0, u1, v0, v1, -0.12, 0.0, STEEL)
edge = [P(gu0, LAND_S, 0), P(LAND_W, LAND_S, 0), P(LAND_W, LAND_N, 0), P(LAND_E, LAND_N, 0), P(LAND_E, LAND_S, 0), P(gu1, LAND_S, 0)]
for a, b in zip(edge, edge[1:]):
    frame.beam(a - UP * 0.14, b - UP * 0.14, 0.12, 0.16)
    rail_side(a, b)
shaft = [P(su0, sv0, 0), P(su1, sv0, 0), P(su1, sv1, 0), P(su0, sv1, 0)]
for i in range(4):
    rail_side(shaft[i], shaft[(i + 1) % 4])

# ---------------------------------------------------------------- gangway from the deck railing gap to the landing
G0, G1 = 12.0, LAND_S
grating(gu0, gu1, G0, G1)
col.aabox(gu0, gu1, G0 - 0.1, G1, -0.12, 0.0, STEEL)
for s in (gu0, gu1):
    frame.beam(P(s, G0, -0.14), P(s, G1, -0.14), 0.1, 0.2)
    rail_side(P(s, G0 + 0.08, 0), P(s, G1, 0))
    col.beam(P(s, G0 - 0.1, 0.6), P(s, G0 + 0.1, 0.6), 0.1, 1.2)
# trestles: one on the headwall top, one down to the yard
for s, ground in ((gu0, (4.2, 16.6)), (gu1, (5.2, 16.6))):
    pier(P(s, 16.6, GROUND[ground] + 0.3))
    frame.beam(P(s, 16.6, GROUND[ground] + 0.3), P(s, 16.6, -0.14), 0.16, 0.16)
    frame.beam(P(s, 14.3, HEAD_WALL_Y), P(s, 14.3, -0.14), 0.14, 0.14)
frame.beam(P(gu0, 16.6, -5.0), P(gu1, 16.6, -5.0), 0.1, 0.1)
frame.beam(P(gu0, 16.6, -5.0), P(gu1, 16.6, -0.14), 0.07, 0.07)
frame.beam(P(gu1, 16.6, -5.0), P(gu0, 16.6, -0.14), 0.07, 0.07)
frame.beam(P(gu0, 14.3, -3.0), P(gu1, 14.3, -3.0), 0.1, 0.1)

# ---------------------------------------------------------------- materials and export
def flat(name, rgb):
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    next(n for n in m.node_tree.nodes if n.type == 'BSDF_PRINCIPLED').inputs['Base Color'].default_value = (*rgb, 1)
    return m


mats = [flat('Concrete', (.36, .35, .32)), flat('RustySteel', (.22, .12, .07))]
ob = frame.build(mats)
col_ob = col.build([mats[STEEL]])
bpy.context.view_layer.update()
pts = [ob.matrix_world @ v.co for v in ob.data.vertices]
ob.data.calc_loop_triangles()
report = {'name': ob.name, 'min_blender_xyz_m': [round(min(p[i] for p in pts), 3) for i in range(3)],
          'max_blender_xyz_m': [round(max(p[i] for p in pts), 3) for i in range(3)], 'triangles': len(ob.data.loop_triangles),
          'zero_area_faces': sum(p.area < 1e-10 for p in ob.data.polygons),
          'materials_used': sorted({p.material_index for p in ob.data.polygons}), 'blender_version': bpy.app.version_string}
assert report['zero_area_faces'] == 0, report
assert report['materials_used'] == [0, 1], report
bpy.ops.object.select_all(action='DESELECT')
ob.select_set(True)
col_ob.select_set(True)
bpy.context.view_layer.objects.active = ob
bpy.ops.export_scene.fbx(filepath=str(ROOT / 'Exports/MineHeadframe.fbx'), use_selection=True, object_types={'MESH'},
                         axis_forward='-Z', axis_up='Y', apply_scale_options='FBX_SCALE_ALL', bake_space_transform=True,
                         use_tspace=True, mesh_smooth_type='FACE', bake_anim=False, path_mode='STRIP', embed_textures=False)
(ROOT / 'verification.json').write_text(json.dumps(report, indent=2), encoding='utf-8')
bpy.ops.wm.save_as_mainfile(filepath=str(ROOT / 'Blender/MineHeadframe.blend'), compress=True)
print('BUILD_COMPLETE', json.dumps(report), flush=True)

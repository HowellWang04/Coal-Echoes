"""Build the 1980s factory street lamp in an isolated background Blender.

A creosoted timber pole lashed to a short concrete stub at the foot, a timber crossarm with two iron braces and four
white porcelain pin insulators near the top, and below it a bent steel pipe bracket carrying a radial enamel shade
over a milk-glass bulb. Two drop wires come off the inner insulators, pass two porcelain spools on the pole and are
wound round the bracket to the lamp socket. Paint, timber, enamel, porcelain and concrete are baked like the
flagpole; the bake helpers are adapted from ../Flagpole/Scripts/build_flagpole.py.

Blender Z is up and the origin is on the ground at the pole axis. The lamp bracket points to -Y and the crossarm sits
on the +X face running along Y, so the line wires run along X, square to it. The FBX comes into Unity turned 180
degrees about the vertical: Blender -Y is Unity +Z and Blender -X is Unity +X, so the lamp hangs towards Unity +Z, the
crossarm runs along Unity Z on the -X face and the line wires along Unity X (the road).
"""
import bpy
import bmesh
import json
import math
from pathlib import Path
import numpy as np
from mathutils import Vector, Matrix

ROOT = Path(__file__).resolve().parents[1]
for folder in ['Blender', 'Exports', 'Textures', 'Previews']:
    (ROOT / folder).mkdir(parents=True, exist_ok=True)
bpy.ops.object.select_all(action='SELECT')
bpy.ops.object.delete(use_global=False)
scene = bpy.context.scene
scene.name = 'StreetLamp_Authoring'
scene.unit_settings.system = 'METRIC'
scene.unit_settings.scale_length = 1
studio = bpy.data.collections.new('PreviewStudio')
scene.collection.children.link(studio)


# ---------------------------------------------------------------- bake materials
def nodes_of(mat):
    return mat.node_tree.nodes, mat.node_tree.links

def math_node(nodes, links, op, a, b=None, clamp=False):
    n = nodes.new('ShaderNodeMath'); n.operation = op; n.use_clamp = clamp
    for i, v in enumerate((a, b)):
        if v is None:
            continue
        if isinstance(v, (int, float)):
            n.inputs[i].default_value = v
        else:
            links.new(v, n.inputs[i])
    return n.outputs[0]

def mix_color(nodes, links, fac, a, b):
    n = nodes.new('ShaderNodeMix'); n.data_type = 'RGBA'; n.clamp_factor = True
    color_a, color_b = [s for s in n.inputs if s.type == 'RGBA']
    for sock, v in ((n.inputs['Factor'], fac), (color_a, a), (color_b, b)):
        if isinstance(v, (int, float)):
            sock.default_value = v
        elif isinstance(v, tuple):
            sock.default_value = (*v, 1)
        else:
            links.new(v, sock)
    return next(s for s in n.outputs if s.type == 'RGBA')

def mix_value(nodes, links, fac, a, b):
    diff = math_node(nodes, links, 'SUBTRACT', b, a)
    return math_node(nodes, links, 'ADD', a, math_node(nodes, links, 'MULTIPLY', diff, fac))

def noise_tex(nodes, links, vector, scale, detail=4, rough=.55):
    n = nodes.new('ShaderNodeTexNoise')
    n.inputs['Scale'].default_value = scale
    n.inputs['Detail'].default_value = detail
    n.inputs['Roughness'].default_value = rough
    links.new(vector, n.inputs['Vector'])
    return n.outputs['Fac']

def stretched(nodes, links, vector, scale_xyz):
    v = nodes.new('ShaderNodeVectorMath'); v.operation = 'MULTIPLY'
    v.inputs[1].default_value = scale_xyz
    links.new(vector, v.inputs[0])
    return v.outputs[0]

def ramp(nodes, links, value, lo, hi):
    return math_node(nodes, links, 'MULTIPLY', math_node(nodes, links, 'SUBTRACT', value, lo), 1 / (hi - lo), True)

def edge_cracks(nodes, links, vector, scale, lo, hi):
    vor = nodes.new('ShaderNodeTexVoronoi'); vor.feature = 'DISTANCE_TO_EDGE'
    vor.inputs['Scale'].default_value = scale
    links.new(vector, vor.inputs['Vector'])
    return math_node(nodes, links, 'SUBTRACT', 1, ramp(nodes, links, vor.outputs['Distance'], lo, hi))

def bake_material(name, kind):
    mat = bpy.data.materials.new(name)
    mat.use_nodes = True
    nodes, links = nodes_of(mat)
    for n in list(nodes):
        nodes.remove(n)
    out = nodes.new('ShaderNodeOutputMaterial')
    coord = nodes.new('ShaderNodeTexCoord').outputs['Object']
    geo = nodes.new('ShaderNodeNewGeometry')
    bevel = nodes.new('ShaderNodeBevel'); bevel.inputs['Radius'].default_value = .006; bevel.samples = 16
    dot = nodes.new('ShaderNodeVectorMath'); dot.operation = 'DOT_PRODUCT'
    links.new(bevel.outputs['Normal'], dot.inputs[0]); links.new(geo.outputs['Normal'], dot.inputs[1])
    edge = math_node(nodes, links, 'MULTIPLY', math_node(nodes, links, 'SUBTRACT', 1, dot.outputs['Value'], True), 9, True)
    ao = nodes.new('ShaderNodeAmbientOcclusion'); ao.inputs['Distance'].default_value = .06; ao.samples = 16
    ao.only_local = True
    sep_n = nodes.new('ShaderNodeSeparateXYZ'); links.new(geo.outputs['Normal'], sep_n.inputs[0])
    upward = math_node(nodes, links, 'MULTIPLY', math_node(nodes, links, 'SUBTRACT', sep_n.outputs['Z'], .55, True), 2.2, True)
    sep_p = nodes.new('ShaderNodeSeparateXYZ'); links.new(coord, sep_p.inputs[0])
    z = sep_p.outputs['Z']
    cloud = noise_tex(nodes, links, coord, 5, 5)
    speck = noise_tex(nodes, links, coord, 60, 3)
    dust_floor = .18

    if kind in ('wood_v', 'wood_h'):
        # Creosoted timber, sun-bleached to grey where it faces up and in patches, with long drying checks.
        along = (16, 16, .35) if kind == 'wood_v' else (16, .35, 16)   # the crossarm runs along Y
        grain = noise_tex(nodes, links, stretched(nodes, links, coord, along), 1, 6, .62)
        checks = edge_cracks(nodes, links, stretched(nodes, links, coord, tuple(a * .32 for a in along)), 1.3, .004, .02)
        checks = math_node(nodes, links, 'MULTIPLY', checks, ramp(nodes, links, noise_tex(nodes, links, coord, 1.2, 3), .42, .58))
        creo = mix_color(nodes, links, cloud, (.085, .06, .042), (.055, .04, .028))
        grey = mix_color(nodes, links, speck, (.23, .205, .17), (.18, .16, .135))
        weather = math_node(nodes, links, 'ADD', math_node(nodes, links, 'MULTIPLY', ramp(nodes, links, noise_tex(nodes, links, coord, 1.8, 4), .32, .72), .75),
                            math_node(nodes, links, 'MULTIPLY', upward, .4), True)
        base = mix_color(nodes, links, weather, creo, grey)
        base = mix_color(nodes, links, math_node(nodes, links, 'MULTIPLY', ramp(nodes, links, grain, .5, .66), .5), base, (.045, .033, .024))
        damp = math_node(nodes, links, 'MULTIPLY', math_node(nodes, links, 'SUBTRACT', 1, ramp(nodes, links, z, -.05, .9)), .6)
        base = mix_color(nodes, links, damp, base, (.06, .045, .033))
        base = mix_color(nodes, links, checks, base, (.018, .013, .01))
        rough_v = math_node(nodes, links, 'ADD', .78, math_node(nodes, links, 'MULTIPLY', cloud, .14))
        metal_v = 0.0
        height = math_node(nodes, links, 'SUBTRACT', math_node(nodes, links, 'MULTIPLY', grain, .35), math_node(nodes, links, 'MULTIPLY', checks, .9))
        dust_amount = .45; dust_floor = .25
    elif kind == 'rust':
        rust_amt = ramp(nodes, links, math_node(nodes, links, 'ADD', math_node(nodes, links, 'MULTIPLY', cloud, .6), math_node(nodes, links, 'MULTIPLY', speck, .5)), .3, .6)
        base = mix_color(nodes, links, rust_amt, (.06, .045, .035), (.15, .066, .027))
        base = mix_color(nodes, links, math_node(nodes, links, 'MULTIPLY', speck, .4), base, (.06, .035, .02))
        rough_v = math_node(nodes, links, 'ADD', .62, math_node(nodes, links, 'MULTIPLY', rust_amt, .3))
        metal_v = math_node(nodes, links, 'SUBTRACT', .55, math_node(nodes, links, 'MULTIPLY', rust_amt, .45))
        height = math_node(nodes, links, 'MULTIPLY', math_node(nodes, links, 'ADD', rust_amt, speck), .3)
        dust_amount = .3
    elif kind in ('enamel_out', 'enamel_in'):
        # Vitreous enamel, dark green outside and white inside, chipped to black iron and rust at the rim and in spots.
        chips = ramp(nodes, links, math_node(nodes, links, 'ADD', noise_tex(nodes, links, coord, 22, 6, .7), math_node(nodes, links, 'MULTIPLY', edge, .8)), .64, .7)
        if kind == 'enamel_out':
            glaze = mix_color(nodes, links, cloud, (.045, .095, .068), (.032, .068, .05))
        else:
            glaze = mix_color(nodes, links, cloud, (.62, .6, .55), (.52, .5, .45))
            glaze = mix_color(nodes, links, math_node(nodes, links, 'MULTIPLY', ramp(nodes, links, noise_tex(nodes, links, coord, 9, 4), .5, .75), .5), glaze, (.42, .36, .26))
        iron = mix_color(nodes, links, speck, (.03, .025, .02), (.13, .055, .022))
        base = mix_color(nodes, links, chips, glaze, iron)
        rough_v = mix_value(nodes, links, chips, math_node(nodes, links, 'ADD', .28, math_node(nodes, links, 'MULTIPLY', cloud, .15)), .82)
        metal_v = mix_value(nodes, links, chips, 0.0, .35)
        height = math_node(nodes, links, 'MULTIPLY', math_node(nodes, links, 'SUBTRACT', 1, chips), .3)
        dust_amount = .5
    elif kind == 'porcelain':
        glaze = mix_color(nodes, links, cloud, (.72, .7, .65), (.63, .61, .56))
        chips = ramp(nodes, links, math_node(nodes, links, 'ADD', noise_tex(nodes, links, coord, 30, 5, .7), math_node(nodes, links, 'MULTIPLY', edge, .6)), .78, .84)
        base = mix_color(nodes, links, chips, glaze, (.46, .42, .36))
        rough_v = mix_value(nodes, links, chips, math_node(nodes, links, 'ADD', .12, math_node(nodes, links, 'MULTIPLY', cloud, .1)), .75)
        metal_v = 0.0
        height = math_node(nodes, links, 'MULTIPLY', math_node(nodes, links, 'SUBTRACT', 1, chips), .2)
        dust_amount = .55
    else:  # concrete stub: rough cast, aggregate showing at worn edges, a few cracks, damp foot
        render = mix_color(nodes, links, cloud, (.21, .2, .185), (.16, .152, .14))
        aggregate = ramp(nodes, links, noise_tex(nodes, links, coord, 90, 2), .58, .72)
        render = mix_color(nodes, links, math_node(nodes, links, 'MULTIPLY', aggregate, .55), render, (.16, .155, .15))
        spall = ramp(nodes, links, math_node(nodes, links, 'ADD', noise_tex(nodes, links, coord, 4, 6, .62), math_node(nodes, links, 'MULTIPLY', edge, .7)), .72, .8)
        render = mix_color(nodes, links, spall, render, (.2, .19, .17))
        crack = math_node(nodes, links, 'MULTIPLY', edge_cracks(nodes, links, stretched(nodes, links, coord, (1, 1, .6)), 2.2, .002, .009),
                          ramp(nodes, links, noise_tex(nodes, links, coord, 1.6, 3), .55, .6))
        runoff = noise_tex(nodes, links, stretched(nodes, links, coord, (9, 9, 1.1)), 1, 4, .6)
        runoff = math_node(nodes, links, 'MULTIPLY', ramp(nodes, links, runoff, .5, .75), math_node(nodes, links, 'SUBTRACT', 1, upward))
        render = mix_color(nodes, links, math_node(nodes, links, 'MULTIPLY', runoff, .55), render, (.13, .12, .1))
        damp = math_node(nodes, links, 'MULTIPLY', math_node(nodes, links, 'SUBTRACT', 1, ramp(nodes, links, z, -.05, .3)), .5)
        render = mix_color(nodes, links, damp, render, (.14, .125, .1))
        base = mix_color(nodes, links, crack, render, (.05, .045, .04))
        rough_v = math_node(nodes, links, 'ADD', .82, math_node(nodes, links, 'MULTIPLY', cloud, .1))
        metal_v = 0.0
        height = math_node(nodes, links, 'SUBTRACT', math_node(nodes, links, 'MULTIPLY', math_node(nodes, links, 'SUBTRACT', 1, spall), .5),
                           math_node(nodes, links, 'MULTIPLY', crack, .8))
        height = math_node(nodes, links, 'ADD', height, math_node(nodes, links, 'MULTIPLY', aggregate, .2))
        dust_amount = .8; dust_floor = .35

    settle = math_node(nodes, links, 'ADD', math_node(nodes, links, 'MULTIPLY', upward, .85), dust_floor)
    drift = math_node(nodes, links, 'ADD', math_node(nodes, links, 'MULTIPLY', noise_tex(nodes, links, coord, 3.5, 6, .65), .65), math_node(nodes, links, 'MULTIPLY', speck, .5))
    drift = math_node(nodes, links, 'MULTIPLY', math_node(nodes, links, 'SUBTRACT', drift, .36), 1.8, True)
    dust = math_node(nodes, links, 'MULTIPLY', math_node(nodes, links, 'MULTIPLY', settle, drift), dust_amount, True)
    base = mix_color(nodes, links, dust, base, (.42, .35, .25))
    grime = math_node(nodes, links, 'MULTIPLY', math_node(nodes, links, 'SUBTRACT', 1, ao.outputs['AO']), .7, True)
    base = mix_color(nodes, links, grime, base, (.03, .025, .02))
    rough_v = math_node(nodes, links, 'ADD', rough_v, math_node(nodes, links, 'MULTIPLY', dust, .3), True)
    metal_v = math_node(nodes, links, 'MULTIPLY', metal_v, math_node(nodes, links, 'SUBTRACT', 1, dust), True)

    bsdf = nodes.new('ShaderNodeBsdfPrincipled')
    links.new(base, bsdf.inputs['Base Color'])
    links.new(rough_v, bsdf.inputs['Roughness']); links.new(metal_v, bsdf.inputs['Metallic'])
    bump = nodes.new('ShaderNodeBump'); bump.inputs['Strength'].default_value = .4; bump.inputs['Distance'].default_value = .0015
    links.new(height, bump.inputs['Height'])
    links.new(bump.outputs['Normal'], bsdf.inputs['Normal'])
    emit = nodes.new('ShaderNodeEmission'); emit.inputs['Strength'].default_value = 1
    target = nodes.new('ShaderNodeTexImage'); target.name = 'BakeTarget'
    mat_sockets[name] = {'base': base, 'rough': rough_v, 'metal': metal_v, 'bsdf': bsdf, 'emit': emit, 'out': out, 'target': target}
    links.new(bsdf.outputs['BSDF'], out.inputs['Surface'])
    return mat

mat_sockets = {}


# ---------------------------------------------------------------- modelling helpers
def T(x=0, y=0, z=0):
    return Matrix.Translation((x, y, z))

def Rx(a):
    return Matrix.Rotation(a, 4, 'X')

def Ry(a):
    return Matrix.Rotation(a, 4, 'Y')

def catmull(controls, per_span=10):
    """Smooth path through the control points (Catmull-Rom, ends clamped)."""
    pts = [Vector(c) for c in controls]
    ext = [pts[0] * 2 - pts[1]] + pts + [pts[-1] * 2 - pts[-2]]
    out = []
    for k in range(1, len(ext) - 2):
        p0, p1, p2, p3 = ext[k - 1], ext[k], ext[k + 1], ext[k + 2]
        for s in range(per_span):
            t = s / per_span
            out.append(.5 * (2 * p1 + (p2 - p0) * t + (2 * p0 - 5 * p1 + 4 * p2 - p3) * t * t + (3 * p1 - p0 - 3 * p2 + p3) * t ** 3))
    out.append(pts[-1])
    return out

def resample(points, step):
    """Even spacing along a polyline; returns the points and the tangent at each."""
    pts = [Vector(p) for p in points]
    seg = [(pts[i + 1] - pts[i]).length for i in range(len(pts) - 1)]
    total = sum(seg)
    n = max(2, int(math.ceil(total / step)) + 1)
    out, i, acc = [], 0, 0.0
    for k in range(n):
        s = total * k / (n - 1)
        while i < len(seg) - 1 and acc + seg[i] < s:
            acc += seg[i]; i += 1
        t = 0 if seg[i] == 0 else (s - acc) / seg[i]
        out.append(pts[i].lerp(pts[i + 1], min(max(t, 0), 1)))
    return out


class Piece:
    def __init__(self, name, kinds):
        self.name = name
        self.kinds = kinds
        self.bm = bmesh.new()
        self.uv = self.bm.loops.layers.uv.new('UVMap')
        self.tube_layer = self.bm.faces.layers.int.new('tube')  # tube faces carry their own UVs, the rest get smart UV

    def _finish(self, before, kind, matrix=None, bevel=0):
        faces = [f for f in self.bm.faces if f not in before]
        if bevel:
            edges = list({e for f in faces for e in f.edges})
            bmesh.ops.bevel(self.bm, geom=edges, offset=bevel, segments=2, profile=.5, affect='EDGES', clamp_overlap=True)
            faces = [f for f in self.bm.faces if f not in before]
        if matrix is not None:
            bmesh.ops.transform(self.bm, matrix=matrix, verts=list({v for f in faces for v in f.verts}))
        for f in faces:
            f.material_index = self.kinds.index(kind)
        return faces

    def box(self, size, matrix, kind, bevel=.003):
        before = set(self.bm.faces)
        verts = bmesh.ops.create_cube(self.bm, size=1)['verts']
        for v in verts:
            v.co = Vector((v.co.x * size[0], v.co.y * size[1], v.co.z * size[2]))
        return self._finish(before, kind, matrix, bevel)

    def cyl(self, r, depth, matrix, kind, segments=16):
        before = set(self.bm.faces)
        bmesh.ops.create_cone(self.bm, cap_ends=True, segments=segments, radius1=r, radius2=r, depth=depth)
        return self._finish(before, kind, matrix)

    def lathe(self, profile, matrix, kind_of, segments=24, cyclic=False, cap=True):
        """Revolve a list of (radius, z) round local Z. kind_of(k) gives the kind of the band from point k to k+1."""
        before = set(self.bm.faces)
        rings = [[self.bm.verts.new((r * math.cos(2 * math.pi * i / segments), r * math.sin(2 * math.pi * i / segments), zz))
                  for i in range(segments)] for r, zz in profile]
        count = len(rings) if cyclic else len(rings) - 1
        for k in range(count):
            a, b = rings[k], rings[(k + 1) % len(rings)]
            for i in range(segments):
                j = (i + 1) % segments
                f = self.bm.faces.new((a[i], a[j], b[j], b[i]))
                f.material_index = self.kinds.index(kind_of(k))
        if cap and not cyclic:
            for ring, k in ((rings[0], 0), (rings[-1], len(rings) - 2)):
                f = self.bm.faces.new(ring)
                f.material_index = self.kinds.index(kind_of(k))
        faces = [f for f in self.bm.faces if f not in before]
        bmesh.ops.transform(self.bm, matrix=matrix, verts=list({v for f in faces for v in f.verts}))
        return faces

    def sweep(self, points, radius, kind, segments=10, cyclic=False):
        """Round section swept along a polyline with parallel-transported frames; capped unless cyclic."""
        pts = [Vector(p) for p in points]
        n = len(pts)
        tangents = []
        for k in range(n):
            if cyclic:
                t = pts[(k + 1) % n] - pts[k - 1]
            else:
                t = pts[min(k + 1, n - 1)] - pts[max(k - 1, 0)]
            tangents.append(t.normalized())
        ref = Vector((0, 0, 1)) if abs(tangents[0].z) < .9 else Vector((1, 0, 0))
        normal = tangents[0].cross(ref).normalized()
        rings = []
        for k in range(n):
            if k:
                normal = tangents[k - 1].rotation_difference(tangents[k]) @ normal
                normal = (normal - tangents[k] * normal.dot(tangents[k])).normalized()
            binormal = tangents[k].cross(normal)
            rings.append([self.bm.verts.new(pts[k] + (normal * math.cos(2 * math.pi * i / segments) + binormal * math.sin(2 * math.pi * i / segments)) * radius)
                          for i in range(segments)])
        before = set(self.bm.faces)
        for k in range(n if cyclic else n - 1):
            a, b = rings[k], rings[(k + 1) % n]
            for i in range(segments):
                j = (i + 1) % segments
                self.bm.faces.new((a[i], a[j], b[j], b[i]))
        if not cyclic:
            self.bm.faces.new(rings[0]); self.bm.faces.new(rings[-1])
        return self._finish(before, kind)

    def bar(self, p0, p1, width, thick, face_normal, kind):
        """Flat bar from p0 to p1, thickness along face_normal."""
        p0, p1 = Vector(p0), Vector(p1)
        x = (p1 - p0).normalized()
        y = Vector(face_normal).normalized()
        y = (y - x * y.dot(x)).normalized()
        zz = x.cross(y)
        m = Matrix((x, y, zz)).transposed().to_4x4()
        m.translation = (p0 + p1) / 2
        return self.box(((p1 - p0).length, thick, width), m, kind, bevel=.0015)

    def tapered_tube(self, r_of, z0, z1, kind, segments=28, chunk=1.2, top_slant=0.0):
        """Closed tapered log with its own UVs on the side: one island per chunk, unrolled at true scale."""
        n = max(1, math.ceil((z1 - z0) / chunk - 1e-6))
        zs = [z0 + (z1 - z0) * k / n for k in range(n + 1)]
        rings = []
        for k, zz in enumerate(zs):
            ring = []
            for i in range(segments):
                a = 2 * math.pi * i / segments
                lift = top_slant * math.cos(a) if k == n else 0
                ring.append(self.bm.verts.new((r_of(zz) * math.cos(a), r_of(zz) * math.sin(a), zz + lift)))
            rings.append(ring)
        faces = []
        for k in range(n):
            circ = math.pi * (r_of(zs[k]) + r_of(zs[k + 1]))
            for i in range(segments):
                j = (i + 1) % segments
                f = self.bm.faces.new((rings[k][i], rings[k][j], rings[k + 1][j], rings[k + 1][i]))
                f.material_index = self.kinds.index(kind)
                f[self.tube_layer] = 1
                u0, u1 = circ * i / segments, circ * (i + 1) / segments
                for loop, u in zip(f.loops, (u0, u1, u1, u0)):
                    loop[self.uv].uv = (u, loop.vert.co.z - zs[k])
                faces.append(f)
        for ring in (list(reversed(rings[0])), rings[-1]):
            f = self.bm.faces.new(ring); f.material_index = self.kinds.index(kind)
        return faces

    def build(self, materials):
        bmesh.ops.recalc_face_normals(self.bm, faces=list(self.bm.faces))
        me = bpy.data.meshes.new(self.name + '_Mesh')
        self.bm.normal_update()
        self.bm.to_mesh(me)
        self.bm.free()
        for mat in materials:
            me.materials.append(mat)
        ob = bpy.data.objects.new(self.name, me)
        scene.collection.objects.link(ob)
        return ob


def convex_hull(points):
    pts = sorted(set((round(p[0], 6), round(p[1], 6)) for p in points))
    def half(seq):
        h = []
        for p in seq:
            while len(h) >= 2 and (h[-1][0] - h[-2][0]) * (p[1] - h[-2][1]) - (h[-1][1] - h[-2][1]) * (p[0] - h[-2][0]) <= 0:
                h.pop()
            h.append(p)
        return h
    lower, upper = half(pts), half(reversed(pts))
    return lower[:-1] + upper[:-1]


# ---------------------------------------------------------------- dimensions (metres)
Z_BOT, Z_TOP = -.45, 8.40              # the pole goes 45 cm into the ground
R_BOT, R_TOP = .135, .100
def pole_r(zz):
    return R_BOT + (R_TOP - R_BOT) * (zz - Z_BOT) / (Z_TOP - Z_BOT)

CA_Z, CA_W, CA_LEN = 7.95, .09, 1.6     # crossarm centre height, section, length
CA_Y = pole_r(CA_Z) + CA_W / 2
CA_TOP = CA_Z + CA_W / 2
INSULATOR_X = (-.66, -.24, .24, .66)
INS_BASE = CA_TOP + .03
NECK_Z, NECK_R = INS_BASE + .075, .030
WIRE_R = .0055
LAMP_Y, SOCKET_TOP = -1.145, 6.425      # lamp hangs at -Y
SHADE_TOP = 6.35
CLAMP_Z = (6.40, 6.02)
SPOOL_Z = 7.20
STAKE_W, STAKE_TOP = .18, 1.90
STAKE_X = pole_r(0) + STAKE_W / 2 + .004
# The crossarm assembly is laid out on the +Y face along X, then turned by ARM onto the +X face so it runs across
# the road (along Y) and the line wires run along X, square to it.
ARM = Matrix.Rotation(-math.pi / 2, 4, 'Z')
WIRE_TOP = INS_BASE + .116 + WIRE_R


# ---- timber: pole and crossarm
wood = Piece('StreetLamp_Wood', ['wood_v', 'wood_h'])
wood.tapered_tube(pole_r, Z_BOT, Z_TOP, 'wood_v', top_slant=.035)
wood.box((CA_LEN, CA_W, CA_W), ARM @ T(0, CA_Y, CA_Z), 'wood_h', bevel=.008)
wood_ob = wood.build([bake_material('Bake_' + k, k) for k in wood.kinds])


# ---- iron, enamel, porcelain and the concrete stub
KINDS = ['rust', 'enamel_out', 'enamel_in', 'porcelain', 'concrete']
metal = Piece('StreetLamp_Metal', KINDS)

# Through-bolt holding the crossarm, square washers and nuts at both ends.
back = -(pole_r(CA_Z) + .012)
front = CA_Y + CA_W / 2 + .012
metal.cyl(.009, front - back + .02, ARM @ T(0, (front + back) / 2, CA_Z) @ Rx(math.pi / 2), 'rust', 10)
for yy, s in ((front - .004, 1), (back + .004, -1)):
    metal.box((.05, .006, .05), ARM @ T(0, yy, CA_Z), 'rust', bevel=.001)
    metal.cyl(.016, .014, ARM @ T(0, yy + s * .01, CA_Z) @ Rx(math.pi / 2), 'rust', 6)

# Two flat iron braces from under the crossarm to one bolt on the pole.
BRACE_Z = 7.40
brace_foot = Vector((0, pole_r(BRACE_Z) + .004, BRACE_Z))
for sx in (-1, 1):
    top = Vector((sx * .52, CA_Y, CA_Z - CA_W / 2 - .003))
    metal.bar(ARM @ top, ARM @ (brace_foot + Vector((sx * .02, 0, 0))), .038, .006, ARM.to_3x3() @ Vector((0, 1, 0)), 'rust')
    metal.cyl(.008, CA_W + .03, ARM @ T(sx * .52, CA_Y, CA_Z), 'rust', 8)                     # brace bolt up through the arm
    metal.box((.026, .026, .012), ARM @ T(sx * .52, CA_Y, CA_TOP + .006), 'rust', bevel=.001)
metal.cyl(.014, .03, ARM @ T(*brace_foot) @ Rx(math.pi / 2), 'rust', 6)

# Pin insulators with a binding-wire ring round the neck.
INSULATOR_PROFILE = [(.014, 0), (.044, .012), (.050, .024), (.046, .032), (.036, .045), (.034, .060), (.030, .070),
                     (.030, .080), (.038, .088), (.040, .098), (.033, .110), (.018, .116)]
for x in INSULATOR_X:
    metal.cyl(.02, .012, ARM @ T(x, CA_Y, CA_TOP + .006), 'rust', 12)
    metal.cyl(.010, .05, ARM @ T(x, CA_Y, CA_TOP + .03), 'rust', 10)
    metal.lathe(INSULATOR_PROFILE, ARM @ T(x, CA_Y, INS_BASE), lambda k: 'porcelain', segments=20)
    ring = [ARM @ Vector((x + (NECK_R + .002) * math.cos(a), CA_Y + (NECK_R + .002) * math.sin(a), NECK_Z)) for a in np.linspace(0, 2 * math.pi, 20, endpoint=False)]
    metal.sweep(ring, .0025, 'rust', 6, cyclic=True)

# Lamp bracket: two U-bolts and saddle plates on the pole, a bent pipe and a round-bar strut.
for zc in CLAMP_Z:
    r = pole_r(zc) + .006
    metal.sweep([(r * math.cos(a), r * math.sin(a), zc) for a in np.linspace(0, 2 * math.pi, 28, endpoint=False)], .006, 'rust', 8, cyclic=True)
    metal.box((.09, .016, .13), T(0, -(pole_r(zc) + .012), zc), 'rust', bevel=.002)
PIPE_R = .021
bracket = resample(catmull([(0, -(pole_r(6.40) + .005), 6.40), (0, -.5, 6.50), (0, -.95, 6.60), (0, -1.11, 6.565),
                            (0, LAMP_Y, 6.47), (0, LAMP_Y, SOCKET_TOP)], 12), .02)
metal.sweep(bracket, PIPE_R, 'rust', 14)
metal.sweep([(0, -(pole_r(6.02) + .018), 6.02), (0, -.55, 6.505)], .011, 'rust', 10)

# Cast socket housing and the radial enamel shade under it.
metal.lathe([(.024, .012), (.033, .006), (.036, -.01), (.036, -.055), (.042, -.064), (.042, -.074), (.03, -.078)],
            T(0, LAMP_Y, SOCKET_TOP - .012), lambda k: 'rust', segments=20)
SHADE = [(.040, 0), (.060, -.010), (.100, -.040), (.150, -.075), (.190, -.105), (.207, -.118),   # outside, top to rim
         (.214, -.123), (.210, -.129), (.199, -.125),                                             # rolled rim
         (.185, -.111), (.145, -.079), (.095, -.044), (.055, -.016), (.034, -.006)]              # inside, rim to top
metal.lathe(SHADE, T(0, LAMP_Y, SHADE_TOP), lambda k: 'enamel_out' if k < 8 else 'enamel_in', segments=36, cyclic=True)

# Porcelain spools on the pole that carry the drop wires round to the lamp side.
SPOOL = [(.012, -.019), (.022, -.019), (.022, -.012), (.015, -.006), (.015, .006), (.022, .012), (.022, .019), (.012, .019)]
spool_at = {}
for sx in (-1, 1):
    centre = Vector((sx * .06, -(pole_r(SPOOL_Z) + .04), SPOOL_Z))
    spool_at[sx] = centre
    metal.lathe(SPOOL, T(*centre), lambda k: 'porcelain', segments=16)
    metal.cyl(.006, .05, T(sx * .06, -(pole_r(SPOOL_Z) + .015), SPOOL_Z) @ Rx(math.pi / 2), 'rust', 8)

# Concrete stub at the foot with iron-wire lashings round stub and pole.
metal.box((STAKE_W, STAKE_W, STAKE_TOP - Z_BOT), T(STAKE_X, 0, (STAKE_TOP + Z_BOT) / 2), 'concrete', bevel=.012)
for zc in (.38, 1.48):
    for k in range(3):
        zz = zc + k * .011
        r = pole_r(zz) + .004
        pts = [(r * math.cos(a), r * math.sin(a)) for a in np.linspace(0, 2 * math.pi, 40, endpoint=False)]
        h = STAKE_W / 2 + .004
        pts += [(STAKE_X + sx * h, sy * h) for sx in (-1, 1) for sy in (-1, 1)]
        loop = resample([(*p, zz) for p in convex_hull(pts)] + [(*convex_hull(pts)[0], zz)], .02)[:-1]
        metal.sweep(loop, .004, 'rust', 6, cyclic=True)
metal_ob = metal.build([bake_material('Bake_' + k, k) for k in KINDS])


# ---- milk-glass bulb
glass_mat = bpy.data.materials.new('StreetLamp_Glass'); glass_mat.use_nodes = True
g = next(n for n in glass_mat.node_tree.nodes if n.type == 'BSDF_PRINCIPLED')
g.inputs['Base Color'].default_value = (.55, .53, .47, 1); g.inputs['Roughness'].default_value = .3
bulb = Piece('StreetLamp_Bulb', ['glass'])
bulb.lathe([(.012, SHADE_TOP + .005), (.014, SHADE_TOP - .005), (.013, SHADE_TOP - .015), (.016, SHADE_TOP - .025), (.026, SHADE_TOP - .04),
            (.031, SHADE_TOP - .06), (.029, SHADE_TOP - .08), (.020, SHADE_TOP - .095), (.008, SHADE_TOP - .101)],
           T(0, LAMP_Y, 0), lambda k: 'glass', segments=20)
bulb_ob = bulb.build([glass_mat])


# ---- drop wires: off the inner insulators, round the spools, down the pole and wound round the bracket
wire_mat = bpy.data.materials.new('StreetLamp_Wire'); wire_mat.use_nodes = True
w = next(n for n in wire_mat.node_tree.nodes if n.type == 'BSDF_PRINCIPLED')
w.inputs['Base Color'].default_value = (.03, .028, .026, 1); w.inputs['Roughness'].default_value = .6
wires = Piece('StreetLamp_Wire', ['wire'])
BINORMAL = Vector((1, 0, 0))                 # the bracket lies in the YZ plane

def bracket_at(s):
    """Point, normal and binormal at fraction s of the bracket length."""
    i = min(int(s * (len(bracket) - 1)), len(bracket) - 2)
    p = bracket[i]
    t = (bracket[i + 1] - p).normalized()
    return p, t.cross(BINORMAL).normalized()

for sx in (-1, 1):
    start = ARM @ Vector((.24 if sx > 0 else .66, CA_Y + NECK_R + WIRE_R + .002, NECK_Z))
    spool = spool_at[sx] + Vector((0, -(.015 + WIRE_R), 0))
    lead = [start, start + Vector((.02, 0, -.2)), start.lerp(spool, .55) + Vector((.03, -.03, -.1)), spool,
            Vector((sx * .045, -(pole_r(6.85) + .035), 6.85)), Vector((sx * .03, -(pole_r(6.55) + .04), 6.58))]
    path = catmull(lead, 8)
    wound = []
    for t in np.linspace(0, 1, 90):
        s = .12 + .55 * t
        p, nrm = bracket_at(s)
        a = (0 if sx > 0 else math.pi) + 2 * math.pi * 4 * t
        wound.append(p + (nrm * math.cos(a) + BINORMAL * math.sin(a)) * (PIPE_R + WIRE_R + .001))
    tail_start = wound[-1]
    tail = catmull([tail_start, Vector((sx * .03, -.98, 6.66)), Vector((sx * .012, LAMP_Y + .02, 6.6)), Vector((sx * .008, LAMP_Y, SOCKET_TOP + .004))], 8)
    joint = catmull([path[-1], wound[0] + Vector((0, .02, .03)), wound[0]], 6)
    wires.sweep(resample(path + joint[1:] + wound[1:] + tail[1:], .012), WIRE_R, 'wire', 6)
wire_ob = wires.build([wire_mat])


# ---------------------------------------------------------------- UVs and bake
scene.render.engine = 'CYCLES'
try:
    prefs = bpy.context.preferences.addons['cycles'].preferences
    prefs.compute_device_type = 'OPTIX'; prefs.get_devices()
    for d in prefs.devices:
        d.use = d.type == 'OPTIX'
    scene.cycles.device = 'GPU'
except TypeError:
    scene.cycles.device = 'CPU'
scene.render.bake.margin = 12
scene.render.bake.use_clear = True

def select_only(ob):
    bpy.ops.object.select_all(action='DESELECT')
    bpy.context.view_layer.objects.active = ob; ob.select_set(True)

def atlas(ob):
    select_only(ob)
    bpy.ops.object.mode_set(mode='EDIT')
    scene.tool_settings.mesh_select_mode = (False, False, True)
    scene.tool_settings.use_uv_select_sync = True
    bpy.ops.mesh.select_all(action='DESELECT')
    bm = bmesh.from_edit_mesh(ob.data)
    tube = bm.faces.layers.int.get('tube')
    for f in bm.faces:
        if not (tube and f[tube]):
            f.select_set(True)
    bmesh.update_edit_mesh(ob.data)
    bpy.ops.uv.smart_project(angle_limit=math.radians(60), island_margin=.004, scale_to_bounds=False)
    bpy.ops.mesh.select_all(action='SELECT')
    bpy.ops.uv.average_islands_scale()
    bpy.ops.uv.pack_islands(margin=.003, rotate=True)
    bpy.ops.object.mode_set(mode='OBJECT')

def bake_pass(ob, pass_name, colorspace, size):
    image = bpy.data.images.new(f'{ob.name}_{pass_name}', size, size, alpha=False)
    image.colorspace_settings.name = colorspace
    for mat in ob.data.materials:
        s = mat_sockets[mat.name]
        nodes, links = nodes_of(mat)
        s['target'].image = image
        nodes.active = s['target']
        if pass_name == 'Normal':
            links.new(s['bsdf'].outputs['BSDF'], s['out'].inputs['Surface'])
        else:
            value = {'BaseColor': s['base'], 'Roughness': s['rough'], 'Metallic': s['metal']}[pass_name]
            links.new(value, s['emit'].inputs['Color'])
            links.new(s['emit'].outputs['Emission'], s['out'].inputs['Surface'])
    select_only(ob)
    if pass_name == 'Normal':
        scene.cycles.samples = 16
        bpy.ops.object.bake(type='NORMAL', normal_space='TANGENT', uv_layer='UVMap')
    else:
        scene.cycles.samples = 32 if pass_name == 'BaseColor' else 8
        bpy.ops.object.bake(type='EMIT', uv_layer='UVMap')
    image.filepath_raw = str(ROOT / 'Textures' / f'{ob.name}_{pass_name}.png')
    image.file_format = 'PNG'
    image.save()
    return image

def finish(ob, size, final_name):
    atlas(ob)
    bake_mats = list(ob.data.materials)
    maps = {p: bake_pass(ob, p, 'sRGB' if p == 'BaseColor' else 'Non-Color', size) for p in ('BaseColor', 'Roughness', 'Metallic', 'Normal')}
    # HDRP mask: R metallic, G AO (white), B detail (white), A smoothness.
    rough = np.empty(size * size * 4, np.float32); maps['Roughness'].pixels.foreach_get(rough)
    metal_px = np.empty_like(rough); maps['Metallic'].pixels.foreach_get(metal_px)
    mask = bpy.data.images.new(ob.name + '_HDRP_Mask', size, size, alpha=True)
    mask.colorspace_settings.name = 'Non-Color'
    px = np.ones_like(rough)
    px[0::4] = metal_px[0::4]; px[3::4] = 1 - rough[0::4]
    mask.pixels.foreach_set(px)
    mask.filepath_raw = str(ROOT / 'Textures' / f'{ob.name}_HDRP_Mask.png'); mask.file_format = 'PNG'; mask.save()
    final = bpy.data.materials.new(final_name)
    final.use_nodes = True
    nodes, links = nodes_of(final)
    bsdf = next(n for n in nodes if n.type == 'BSDF_PRINCIPLED')
    for p, socket in (('BaseColor', 'Base Color'), ('Roughness', 'Roughness'), ('Metallic', 'Metallic')):
        t = nodes.new('ShaderNodeTexImage'); t.image = maps[p]; links.new(t.outputs['Color'], bsdf.inputs[socket])
    t = nodes.new('ShaderNodeTexImage'); t.image = maps['Normal']
    nm = nodes.new('ShaderNodeNormalMap'); links.new(t.outputs['Color'], nm.inputs['Color']); links.new(nm.outputs['Normal'], bsdf.inputs['Normal'])
    ob.data.materials.clear(); ob.data.materials.append(final)
    for poly in ob.data.polygons:
        poly.material_index = 0
    if 'tube' in ob.data.attributes:
        ob.data.attributes.remove(ob.data.attributes['tube'])
    for mat in bake_mats:
        bpy.data.materials.remove(mat)

def tidy(ob, angle):
    bm = bmesh.new(); bm.from_mesh(ob.data); bmesh.ops.triangulate(bm, faces=list(bm.faces)); bm.to_mesh(ob.data); bm.free()
    if 'tube' in ob.data.attributes:
        ob.data.attributes.remove(ob.data.attributes['tube'])
    select_only(ob)
    bpy.ops.object.shade_smooth_by_angle(angle=math.radians(angle))

finish(wood_ob, 2048, 'StreetLamp_Wood')
finish(metal_ob, 2048, 'StreetLamp_Metal')
for ob in (bulb_ob, wire_ob):
    select_only(ob)
    bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT')
    bpy.ops.uv.smart_project(angle_limit=math.radians(66), island_margin=.01)
    bpy.ops.object.mode_set(mode='OBJECT')
for ob, angle in ((wood_ob, 40), (metal_ob, 40), (bulb_ob, 60), (wire_ob, 60)):
    tidy(ob, angle)


# ---------------------------------------------------------------- checks and export
def inspect(ob):
    bpy.context.view_layer.update()
    bounds = [ob.matrix_world @ Vector(c) for c in ob.bound_box]
    ob.data.calc_loop_triangles()
    bm = bmesh.new(); bm.from_mesh(ob.data)
    info = {'name': ob.name, 'min_xyz_m': [round(min(v[i] for v in bounds), 4) for i in range(3)],
            'max_xyz_m': [round(max(v[i] for v in bounds), 4) for i in range(3)], 'triangles': len(ob.data.loop_triangles),
            'zero_area_faces': sum(f.calc_area() < 1e-12 for f in bm.faces), 'uv_layers': [u.name for u in ob.data.uv_layers],
            'materials': [m.name for m in ob.data.materials]}
    bm.free()
    return info

def to_unity(p):
    return [round(-p[0], 4), round(p[2], 4), round(-p[1], 4)]

OBJECTS = [wood_ob, metal_ob, bulb_ob, wire_ob]
line_points = [ARM @ Vector((x, CA_Y, WIRE_TOP)) for x in INSULATOR_X]
report = {'assets': [inspect(ob) for ob in OBJECTS],
          'layout': {'pole_top_m': Z_TOP, 'pole_buried_m': -Z_BOT, 'pole_diameter_mm': [R_BOT * 2000, R_TOP * 2000],
                     'crossarm_centre_z_m': CA_Z, 'shade_rim_z_m': round(SHADE_TOP - .129, 3), 'lamp_reach_m': -LAMP_Y,
                     'stub_top_m': STAKE_TOP,
                     'line_wire_points_unity_local': [to_unity(p) for p in line_points]},
          'blender_version': bpy.app.version_string,
          'method': 'Independent background Blender process, procedural timber, iron, enamel, porcelain and concrete baked in Cycles',
          'unity_verified': False}
for a in report['assets']:
    assert a['uv_layers'] == ['UVMap'], a
select_only(OBJECTS[0])
for ob in OBJECTS[1:]:
    ob.select_set(True)
bpy.ops.export_scene.fbx(filepath=str(ROOT / 'Exports/StreetLamp.fbx'), use_selection=True, object_types={'MESH'},
                         axis_forward='-Z', axis_up='Y', apply_scale_options='FBX_SCALE_ALL', bake_space_transform=True,
                         use_tspace=True, mesh_smooth_type='FACE', bake_anim=False, path_mode='STRIP', embed_textures=False)
for im in bpy.data.images:
    if im.source in {'FILE', 'GENERATED'} and im.filepath_raw:
        im.pack()
(ROOT / 'verification.json').write_text(json.dumps(report, indent=2), encoding='utf-8')
print('ASSET_SAVED', json.dumps(report), flush=True)


# ---------------------------------------------------------------- preview
floor_mat = bpy.data.materials.new('Studio_Ground'); floor_mat.use_nodes = True
next(n for n in floor_mat.node_tree.nodes if n.type == 'BSDF_PRINCIPLED').inputs['Base Color'].default_value = (.36, .29, .21, 1)
bpy.ops.mesh.primitive_plane_add(size=60, location=(0, 0, 0))
floor = bpy.context.object; floor.name = 'StudioGround'
for c in list(floor.users_collection):
    c.objects.unlink(floor)
studio.objects.link(floor); floor.data.materials.append(floor_mat)
world = bpy.data.worlds.new('OvercastSky'); world.use_nodes = True; scene.world = world
bg = next(n for n in world.node_tree.nodes if n.type == 'BACKGROUND')
bg.inputs['Color'].default_value = (.62, .6, .62, 1); bg.inputs['Strength'].default_value = .9
sun = bpy.data.lights.new('Sun', 'SUN'); sun.energy = 3.2; sun.angle = math.radians(2)
sun_ob = bpy.data.objects.new('Sun', sun); studio.objects.link(sun_ob); sun_ob.rotation_euler = (math.radians(50), 0, math.radians(-35))
camdata = bpy.data.cameras.new('PreviewCamera'); cam = bpy.data.objects.new('PreviewCamera', camdata); studio.objects.link(cam); scene.camera = cam
camdata.clip_start = .02

def aim(location, target, lens):
    camdata.lens = lens
    cam.location = location; cam.rotation_euler = (Vector(target) - Vector(location)).to_track_quat('-Z', 'Y').to_euler()

scene.cycles.samples = 96; scene.cycles.use_denoising = True
scene.render.image_settings.file_format = 'PNG'
for name, loc, target, lens, res in [('Overall', (5.5, -8.5, 2.4), (0, -.3, 4.3), 30, (1000, 1400)),
                                     ('Crossarm', (2.1, -1.0, 8.5), (.15, -.1, 7.95), 40, (1200, 1000)),
                                     ('Lamp', (1.2, -2.3, 5.7), (0, -.75, 6.35), 42, (1200, 1000)),
                                     ('Base', (1.9, -2.0, 1.3), (.15, 0, .8), 32, (1000, 1200))]:
    scene.render.resolution_x, scene.render.resolution_y = res
    aim(loc, target, lens)
    scene.render.filepath = str(ROOT / f'Previews/StreetLamp_{name}.png')
    bpy.ops.render.render(write_still=True)
bpy.ops.wm.save_as_mainfile(filepath=str(ROOT / 'Blender/StreetLamp.blend'), compress=True)
print('BUILD_COMPLETE', flush=True)

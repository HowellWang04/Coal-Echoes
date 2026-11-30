"""Build the old flagpole in front of the workers' dormitory in an isolated background Blender.

A 1980s factory flagpole with no flag: a two-tier square plinth of rendered brick, a stepped steel tube in three
sections joined by welded reducers, a ball finial, a side pulley at the top and two horn cleats low on the pole.
Everything is old: the aluminium paint has peeled to rust, the halyard has snapped on one side and hangs slack on
the other, the plinth is cracked and chipped and sand has drifted against it. Paint and concrete are baked like the
dorm desk; the bake helpers are adapted from ArtSource/Room207/DormDesk/Scripts/build_dorm_desk.py.

Blender Z is up and the origin is on the ground under the pole. -Y is the windward side, so most of the sand lies
there; the scene turns it to face the dormitory. The halyard and cleats are on -X. The FBX comes into Unity turned
180 degrees about the vertical: Blender -Y is Unity +Z and Blender -X is Unity +X.
"""
import bpy
import bmesh
import json
import math
from pathlib import Path
import numpy as np
from mathutils import Vector, Matrix, noise

ROOT = Path(__file__).resolve().parents[1]
for folder in ['Blender', 'Exports', 'Textures', 'Previews']:
    (ROOT / folder).mkdir(parents=True, exist_ok=True)
bpy.ops.object.select_all(action='SELECT')
bpy.ops.object.delete(use_global=False)
scene = bpy.context.scene
scene.name = 'Flagpole_Authoring'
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
    """a + (b - a) * fac for plain values."""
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
    """Clamped linear step from lo to hi."""
    return math_node(nodes, links, 'MULTIPLY', math_node(nodes, links, 'SUBTRACT', value, lo), 1 / (hi - lo), True)

def bake_material(name, kind):
    mat = bpy.data.materials.new(name)
    mat.use_nodes = True
    nodes, links = nodes_of(mat)
    for n in list(nodes):
        nodes.remove(n)
    out = nodes.new('ShaderNodeOutputMaterial')
    coord = nodes.new('ShaderNodeTexCoord').outputs['Object']
    geo = nodes.new('ShaderNodeNewGeometry')
    bevel = nodes.new('ShaderNodeBevel'); bevel.inputs['Radius'].default_value = .012; bevel.samples = 16
    dot = nodes.new('ShaderNodeVectorMath'); dot.operation = 'DOT_PRODUCT'
    links.new(bevel.outputs['Normal'], dot.inputs[0]); links.new(geo.outputs['Normal'], dot.inputs[1])
    edge = math_node(nodes, links, 'MULTIPLY', math_node(nodes, links, 'SUBTRACT', 1, dot.outputs['Value'], True), 9, True)
    ao = nodes.new('ShaderNodeAmbientOcclusion'); ao.inputs['Distance'].default_value = .08; ao.samples = 16
    ao.only_local = True
    sep_n = nodes.new('ShaderNodeSeparateXYZ'); links.new(geo.outputs['Normal'], sep_n.inputs[0])
    upward = math_node(nodes, links, 'MULTIPLY', math_node(nodes, links, 'SUBTRACT', sep_n.outputs['Z'], .55, True), 2.2, True)
    sep_p = nodes.new('ShaderNodeSeparateXYZ'); links.new(coord, sep_p.inputs[0])
    z = sep_p.outputs['Z']
    cloud = noise_tex(nodes, links, coord, 5, 5)
    speck = noise_tex(nodes, links, coord, 60, 3)
    dust_floor = .18

    if kind == 'paint':
        # Aluminium paint on the tube. It lets go at edges, low on the pole and around the welded reducers.
        low = math_node(nodes, links, 'SUBTRACT', 1, ramp(nodes, links, z, .6, 2.6))
        band = math_node(nodes, links, 'MAXIMUM',
                         math_node(nodes, links, 'SUBTRACT', 1, ramp(nodes, links, math_node(nodes, links, 'ABSOLUTE', math_node(nodes, links, 'SUBTRACT', z, 4.23)), 0, .45)),
                         math_node(nodes, links, 'SUBTRACT', 1, ramp(nodes, links, math_node(nodes, links, 'ABSOLUTE', math_node(nodes, links, 'SUBTRACT', z, 7.62)), 0, .35)))
        peel_noise = noise_tex(nodes, links, coord, 7, 8, .7)
        peel = math_node(nodes, links, 'ADD', peel_noise, math_node(nodes, links, 'MULTIPLY', edge, 1.1))
        peel = math_node(nodes, links, 'ADD', peel, math_node(nodes, links, 'MULTIPLY', low, .22))
        peel = math_node(nodes, links, 'ADD', peel, math_node(nodes, links, 'MULTIPLY', band, .2))
        peel = math_node(nodes, links, 'MULTIPLY', math_node(nodes, links, 'SUBTRACT', peel, .62), 9, True)
        streak = noise_tex(nodes, links, stretched(nodes, links, coord, (14, 14, .9)), 1, 4, .6)
        streak = math_node(nodes, links, 'MULTIPLY', ramp(nodes, links, streak, .52, .8), .45)
        paint = mix_color(nodes, links, cloud, (.30, .295, .275), (.22, .215, .2))
        paint = mix_color(nodes, links, streak, paint, (.21, .12, .065))
        rust = mix_color(nodes, links, speck, (.17, .075, .03), (.075, .042, .024))
        base = mix_color(nodes, links, peel, paint, rust)
        rough_v = mix_value(nodes, links, peel, math_node(nodes, links, 'ADD', .52, math_node(nodes, links, 'MULTIPLY', cloud, .12)), .86)
        metal_v = mix_value(nodes, links, peel, .3, .08)
        height = math_node(nodes, links, 'ADD', math_node(nodes, links, 'MULTIPLY', math_node(nodes, links, 'SUBTRACT', 1, peel), .5),
                           math_node(nodes, links, 'MULTIPLY', math_node(nodes, links, 'MULTIPLY', speck, peel), .25))
        dust_amount = .25
    elif kind == 'rust':
        rust_amt = ramp(nodes, links, math_node(nodes, links, 'ADD', math_node(nodes, links, 'MULTIPLY', cloud, .6), math_node(nodes, links, 'MULTIPLY', speck, .5)), .3, .6)
        base = mix_color(nodes, links, rust_amt, (.06, .045, .035), (.15, .066, .027))
        base = mix_color(nodes, links, math_node(nodes, links, 'MULTIPLY', speck, .4), base, (.06, .035, .02))
        rough_v = math_node(nodes, links, 'ADD', .62, math_node(nodes, links, 'MULTIPLY', rust_amt, .3))
        metal_v = math_node(nodes, links, 'SUBTRACT', .55, math_node(nodes, links, 'MULTIPLY', rust_amt, .45))
        height = math_node(nodes, links, 'MULTIPLY', math_node(nodes, links, 'ADD', rust_amt, speck), .3)
        dust_amount = .3
    elif kind == 'gilt':
        # The finial ball, once gold paint, now dull and spotted with rust.
        spots = ramp(nodes, links, math_node(nodes, links, 'ADD', noise_tex(nodes, links, coord, 40, 6, .7), math_node(nodes, links, 'MULTIPLY', edge, .5)), .6, .72)
        gold = mix_color(nodes, links, cloud, (.26, .20, .09), (.16, .13, .07))
        base = mix_color(nodes, links, spots, gold, (.14, .065, .03))
        rough_v = mix_value(nodes, links, spots, math_node(nodes, links, 'ADD', .45, math_node(nodes, links, 'MULTIPLY', cloud, .15)), .85)
        metal_v = mix_value(nodes, links, spots, .7, .1)
        height = math_node(nodes, links, 'MULTIPLY', math_node(nodes, links, 'SUBTRACT', 1, spots), .3)
        dust_amount = .35
    else:  # concrete: cement render over brick, cracked, chipped and spalled to the bricks at the edges
        vec_bk = nodes.new('ShaderNodeCombineXYZ')
        links.new(math_node(nodes, links, 'ADD', sep_p.outputs['X'], sep_p.outputs['Y']), vec_bk.inputs['X'])
        links.new(z, vec_bk.inputs['Y'])
        brick = nodes.new('ShaderNodeTexBrick')
        brick.inputs['Scale'].default_value = 1
        brick.inputs['Brick Width'].default_value = .245
        brick.inputs['Row Height'].default_value = .063
        brick.inputs['Mortar Size'].default_value = .009
        brick.inputs['Color1'].default_value = (.24, .11, .07, 1)
        brick.inputs['Color2'].default_value = (.19, .085, .055, 1)
        brick.inputs['Mortar'].default_value = (.30, .28, .25, 1)
        links.new(vec_bk.outputs['Vector'], brick.inputs['Vector'])
        spall_noise = noise_tex(nodes, links, coord, 2.6, 6, .62)
        spall = math_node(nodes, links, 'ADD', spall_noise, math_node(nodes, links, 'MULTIPLY', edge, .55))
        spall = math_node(nodes, links, 'ADD', spall, math_node(nodes, links, 'MULTIPLY', math_node(nodes, links, 'SUBTRACT', 1, upward), .08))
        spall = math_node(nodes, links, 'MULTIPLY', math_node(nodes, links, 'SUBTRACT', spall, .66), 10, True)
        # Voronoi edges wobbled by noise so the cracks wander instead of running dead straight.
        wobble = nodes.new('ShaderNodeVectorMath'); wobble.operation = 'MULTIPLY_ADD'
        wn = nodes.new('ShaderNodeTexNoise'); wn.inputs['Scale'].default_value = 4; wn.inputs['Detail'].default_value = 6
        links.new(coord, wn.inputs['Vector'])
        links.new(wn.outputs['Color'], wobble.inputs[0]); wobble.inputs[1].default_value = (.22, .22, .22)
        links.new(stretched(nodes, links, coord, (1, 1, 1.3)), wobble.inputs[2])
        vor = nodes.new('ShaderNodeTexVoronoi'); vor.feature = 'DISTANCE_TO_EDGE'
        vor.inputs['Scale'].default_value = 2.2
        links.new(wobble.outputs[0], vor.inputs['Vector'])
        crack_line = math_node(nodes, links, 'SUBTRACT', 1, ramp(nodes, links, vor.outputs['Distance'], .004, .02))
        crack_mask = ramp(nodes, links, noise_tex(nodes, links, coord, 1.4, 3), .44, .54)
        crack = math_node(nodes, links, 'MULTIPLY', crack_line, crack_mask)
        render = mix_color(nodes, links, cloud, (.25, .23, .20), (.19, .175, .15))
        render = mix_color(nodes, links, math_node(nodes, links, 'MULTIPLY', speck, .35), render, (.15, .14, .125))
        # Dirty run-off streaks down the faces from the top edges.
        runoff = noise_tex(nodes, links, stretched(nodes, links, coord, (9, 9, 1.1)), 1, 4, .6)
        runoff = math_node(nodes, links, 'MULTIPLY', ramp(nodes, links, runoff, .5, .75), math_node(nodes, links, 'SUBTRACT', 1, upward))
        render = mix_color(nodes, links, math_node(nodes, links, 'MULTIPLY', runoff, .6), render, (.12, .105, .085))
        damp = math_node(nodes, links, 'MULTIPLY', math_node(nodes, links, 'SUBTRACT', 1, ramp(nodes, links, z, .02, .2)), .5)
        render = mix_color(nodes, links, damp, render, (.13, .115, .095))
        base = mix_color(nodes, links, spall, render, brick.outputs['Color'])
        base = mix_color(nodes, links, crack, base, (.05, .045, .04))
        rough_v = math_node(nodes, links, 'ADD', .82, math_node(nodes, links, 'MULTIPLY', cloud, .1))
        metal_v = 0.0
        height = math_node(nodes, links, 'SUBTRACT', math_node(nodes, links, 'MULTIPLY', math_node(nodes, links, 'SUBTRACT', 1, spall), .6),
                           math_node(nodes, links, 'MULTIPLY', crack, .8))
        height = math_node(nodes, links, 'ADD', height, math_node(nodes, links, 'MULTIPLY', speck, .15))
        dust_amount = .9
        dust_floor = .4                 # sand-blasted all over, not only on top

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


# ---------------------------------------------------------------- modelling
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

    def cyl(self, r1, r2, depth, matrix, kind, segments=20):
        """Capped cylinder or cone along local Z, centred on the origin before the matrix."""
        before = set(self.bm.faces)
        bmesh.ops.create_cone(self.bm, cap_ends=True, segments=segments, radius1=r1, radius2=r2, depth=depth)
        return self._finish(before, kind, matrix)

    def sphere(self, radius, matrix, kind):
        before = set(self.bm.faces)
        bmesh.ops.create_uvsphere(self.bm, u_segments=24, v_segments=14, radius=radius)
        return self._finish(before, kind, matrix)

    def torus(self, major, minor, matrix, kind, seg=16, ring=6):
        before = set(self.bm.faces)
        grid = []
        for i in range(seg):
            a = 2 * math.pi * i / seg
            c = Vector((math.cos(a), math.sin(a), 0))
            grid.append([self.bm.verts.new(c * (major + minor * math.cos(2 * math.pi * j / ring)) + Vector((0, 0, minor * math.sin(2 * math.pi * j / ring))))
                         for j in range(ring)])
        for i in range(seg):
            for j in range(ring):
                self.bm.faces.new((grid[i][j], grid[(i + 1) % seg][j], grid[(i + 1) % seg][(j + 1) % ring], grid[i][(j + 1) % ring]))
        return self._finish(before, kind, matrix)

    def wedge(self, length, height, thick, matrix, kind):
        """Right-triangle gusset plate: leg along local X on the floor, leg up local Z, thickness along Y."""
        before = set(self.bm.faces)
        pts = [(0, 0), (length, 0), (0, height)]
        a = [self.bm.verts.new((x, -thick / 2, zz)) for x, zz in pts]
        b = [self.bm.verts.new((x, thick / 2, zz)) for x, zz in pts]
        self.bm.faces.new((a[0], a[1], a[2])); self.bm.faces.new((b[0], b[2], b[1]))
        for i in range(3):
            j = (i + 1) % 3
            self.bm.faces.new((a[i], b[i], b[j], a[j]))
        return self._finish(before, kind, matrix)

    def tube(self, radius, z0, z1, kind, segments=24, chunk=1.2):
        """Open straight tube with its own UVs: one island per chunk, unrolled at true scale."""
        n = max(1, math.ceil((z1 - z0) / chunk - 1e-6))
        zs = [z0 + (z1 - z0) * k / n for k in range(n + 1)]
        rings = [[self.bm.verts.new((radius * math.cos(2 * math.pi * i / segments), radius * math.sin(2 * math.pi * i / segments), zz))
                  for i in range(segments)] for zz in zs]
        circ = 2 * math.pi * radius
        faces = []
        for k in range(n):
            for i in range(segments):
                j = (i + 1) % segments
                f = self.bm.faces.new((rings[k][i], rings[k][j], rings[k + 1][j], rings[k + 1][i]))
                f.material_index = self.kinds.index(kind)
                f[self.tube_layer] = 1
                u0, u1 = circ * i / segments, circ * (i + 1) / segments
                for loop, uv in zip(f.loops, ((u0, 0), (u1, 0), (u1, zs[k + 1] - zs[k]), (u0, zs[k + 1] - zs[k]))):
                    loop[self.uv].uv = uv
                faces.append(f)
        return faces

    def chip(self, faces, point, normal):
        """Knock a corner off: cut the given faces with a plane, drop the outer part and cap the hole."""
        geom = list({v for f in faces for v in f.verts}) + list({e for f in faces for e in f.edges}) + faces
        kind = faces[0].material_index
        bmesh.ops.bisect_plane(self.bm, geom=geom, plane_co=point, plane_no=normal, clear_outer=True)
        boundary = [e for e in self.bm.edges if e.is_boundary]
        new = bmesh.ops.holes_fill(self.bm, edges=boundary, sides=0)['faces']
        for f in new:
            f.material_index = kind
        bmesh.ops.recalc_face_normals(self.bm, faces=list(self.bm.faces))  # only closed boxes live in this piece

    def build(self, materials):
        me = bpy.data.meshes.new(self.name + '_Mesh')
        self.bm.normal_update()
        self.bm.to_mesh(me)
        self.bm.free()
        for mat in materials:
            me.materials.append(mat)
        ob = bpy.data.objects.new(self.name, me)
        scene.collection.objects.link(ob)
        return ob


def T(x=0, y=0, z=0):
    return Matrix.Translation((x, y, z))

def Rz(a):
    return Matrix.Rotation(a, 4, 'Z')

def Ry(a):
    return Matrix.Rotation(a, 4, 'Y')

def Rx(a):
    return Matrix.Rotation(a, 4, 'X')


# Dimensions in metres. The lower step sinks 7 cm into the ground so sand and terrain cover its foot.
STEP_W, STEP_Z0, STEP_Z1 = 2.3, -.07, .18
TIER_W, TIER_Z1 = 1.4, .58
FLANGE_T = .016
POLE_Z0 = TIER_Z1 + FLANGE_T
R1, R2, R3 = .057, .0445, .030          # 114, 89 and 60 mm tube
S1_TOP, S2_TOP, S3_TOP = 4.20, 7.60, 9.86
RED = .055                              # reducer length
PULLEY_Z = 9.74
CLEAT_A_Z, CLEAT_B_Z = 1.56, 1.26
HALYARD = math.pi                       # halyard side (-X)


# ---- plinth
plinth = Piece('Flagpole_Plinth', ['concrete'])
step = plinth.box((STEP_W, STEP_W, STEP_Z1 - STEP_Z0), T(z=(STEP_Z0 + STEP_Z1) / 2), 'concrete', bevel=.012)
plinth.chip(step, (-1.03, 1.05, .18), Vector((-1, 1, 1.1)).normalized())
tier = plinth.box((TIER_W, TIER_W, TIER_Z1 - STEP_Z1 + .02), T(z=(STEP_Z1 - .02 + TIER_Z1) / 2), 'concrete', bevel=.015)
plinth.chip(tier, (.62, .60, .53), Vector((1, .9, 1.2)).normalized())
plinth_ob = plinth.build([bake_material('Bake_concrete', 'concrete')])

# ---- pole and its iron work
KINDS = ['paint', 'rust', 'gilt']
pole = Piece('Flagpole_Pole', KINDS)
pole.box((.30, .30, FLANGE_T), T(z=TIER_Z1 + FLANGE_T / 2), 'rust', bevel=.002)
for sx in (-1, 1):
    for sy in (-1, 1):
        pole.cyl(.016, .016, .014, T(sx * .11, sy * .11, POLE_Z0 + .007), 'rust', segments=6)
        pole.cyl(.0075, .0075, .03, T(sx * .11, sy * .11, POLE_Z0 + .015), 'rust', segments=10)
pole.cyl(R1 + .008, R1 + .002, .025, T(z=POLE_Z0 + .0125), 'rust', segments=24)          # weld fillet
for k in range(4):                                                                          # gussets on the diagonals
    pole.wedge(.08, .13, .008, Rz(math.pi / 4 + k * math.pi / 2) @ T(R1 - .002, 0, POLE_Z0), 'paint')
pole.tube(R1, POLE_Z0, S1_TOP, 'paint')
pole.cyl(R1, R2, RED, T(z=S1_TOP + RED / 2), 'rust', segments=24)
pole.tube(R2, S1_TOP + RED, S2_TOP, 'paint')
pole.cyl(R2, R3, RED, T(z=S2_TOP + RED / 2), 'rust', segments=24)
pole.tube(R3, S2_TOP + RED, S3_TOP, 'paint')
pole.cyl(.037, .037, .012, T(z=S3_TOP + .006), 'rust', segments=24)                        # top cap
pole.cyl(.012, .012, .032, T(z=S3_TOP + .028), 'rust', segments=12)                        # neck
pole.sphere(.055, T(z=S3_TOP + .044 + .052), 'gilt')                                        # finial ball
TOP = S3_TOP + .044 + .052 + .055

# Side pulley on a stub axle, built facing +X and turned to the halyard side.
turn = Rz(HALYARD)
pole.box((.012, .045, .05), turn @ T(R3 + .002, 0, PULLEY_Z), 'rust', bevel=.002)          # welded boss
pole.cyl(.007, .007, .08, turn @ T(.068, 0, PULLEY_Z) @ Ry(math.pi / 2), 'rust', segments=10)
for x in (.067, .083):
    pole.cyl(.037, .037, .004, turn @ T(x, 0, PULLEY_Z) @ Ry(math.pi / 2), 'rust', segments=24)
pole.cyl(.027, .027, .012, turn @ T(.075, 0, PULLEY_Z) @ Ry(math.pi / 2), 'rust', segments=24)
pole.cyl(.011, .011, .008, turn @ T(.099, 0, PULLEY_Z) @ Ry(math.pi / 2), 'rust', segments=6)

def cleat(angle, zc, r_pole):
    """Horn cleat on a standoff, horns along the pole, built facing +X and turned to the given side."""
    m = Rz(angle)
    pole.box((.03, .022, .034), m @ T(r_pole + .010, 0, zc), 'rust', bevel=.003)
    x = r_pole + .033
    pole.box((.02, .022, .05), m @ T(x, 0, zc), 'rust', bevel=.004)
    for s in (-1, 1):
        pole.cyl(.0095, .0045, .06, m @ T(x, 0, zc + s * .052) @ (Matrix.Identity(4) if s > 0 else Rx(math.pi)), 'rust', segments=12)
    return x

cleat_a_x = cleat(HALYARD, CLEAT_A_Z, R1)
cleat_b_angle = HALYARD + .75
cleat_b_x = cleat(cleat_b_angle, CLEAT_B_Z, R1)

# Snap ring left on the broken end of the halyard: the clip the flag used to hang from.
BROKEN_END = Vector((-.083, -.045, 6.12))
pole.torus(.017, .003, T(*(BROKEN_END + Vector((0, 0, -.022)))) @ Rz(.3) @ Rx(math.pi / 2), 'rust')
pole_ob = pole.build([bake_material('Bake_' + k, k) for k in KINDS])


# ---- halyard: built as curves, converted to one mesh
rope_mat = bpy.data.materials.new('Flagpole_Rope'); rope_mat.use_nodes = True
rope_bsdf = next(n for n in rope_mat.node_tree.nodes if n.type == 'BSDF_PRINCIPLED')
rope_bsdf.inputs['Base Color'].default_value = (.2, .18, .15, 1); rope_bsdf.inputs['Roughness'].default_value = .92

def polyline(points, radius=.0055, cyclic=False):
    cu = bpy.data.curves.new('Rope', 'CURVE'); cu.dimensions = '3D'
    cu.bevel_depth = radius; cu.bevel_resolution = 1; cu.use_fill_caps = True
    sp = cu.splines.new('POLY'); sp.points.add(len(points) - 1)
    for p, co in zip(sp.points, points):
        p.co = (*co, 1)
    sp.use_cyclic_u = cyclic
    return cu

def lerp(a, b, t):
    return a + (b - a) * t

ropes = []
wheel = Vector((-.075, 0, PULLEY_Z))
GROOVE = .032
# Over the wheel, from the broken side (-Y) to the tied side (+Y).
ropes.append([(wheel.x, -GROOVE * math.cos(a), PULLEY_Z + GROOVE * math.sin(a)) for a in np.linspace(0, math.pi, 12)])
# Tied side: slack, bowed out by the wind, down to the top horn of cleat A.
top = Vector((wheel.x, GROOVE, PULLEY_Z)); bottom = Vector((-(cleat_a_x + .014), .012, CLEAT_A_Z + .05))
tied = []
for t in np.linspace(0, 1, 90):
    p = top.lerp(bottom, t)
    bow = math.sin(math.pi * t)
    tied.append((p.x - .17 * bow - .03 * math.sin(2.6 * math.pi * t) * bow, p.y + .07 * bow + .025 * math.sin(3.4 * math.pi * t), p.z))
ropes.append(tied)
# Broken side: hangs straight off the wheel and stops in mid air with a kink.
broken = []
for t in np.linspace(0, 1, 40):
    zz = lerp(PULLEY_Z, BROKEN_END.z, t)
    broken.append((lerp(wheel.x, BROKEN_END.x, t) - .02 * math.sin(math.pi * t), lerp(-GROOVE, BROKEN_END.y, t), zz))
ropes.append(broken)

def wraps(angle, x, zc, turns):
    """Figure-eight turns over a cleat: thin ellipses round the horns, crossed over the cleat face."""
    m = Rz(angle)
    out = []
    for k, tilt in enumerate(turns):
        pts = []
        for a in np.linspace(0, 2 * math.pi, 24, endpoint=False):
            local = Rx(tilt) @ Vector((.015 * math.cos(a), 0, .058 * math.sin(a)))
            pts.append(tuple(m @ (Vector((x + local.x + .002 * k, local.y, zc + local.z)))))
        out.append(pts)
    return out

wrap_a = wraps(HALYARD, cleat_a_x, CLEAT_A_Z, (.38, -.38))
# Loose tail hanging off cleat A.
tail_start = Rz(HALYARD) @ Vector((cleat_a_x + .012, 0, CLEAT_A_Z - .055))
tail = [tuple(tail_start + Vector((-.02 * t - .03 * t * t, -.04 * t, -.75 * t + .05 * math.sin(math.pi * t)))) for t in np.linspace(0, 1, 18)]
# The short tie-down rope on cleat B, cut off just below it.
wrap_b = wraps(cleat_b_angle, cleat_b_x, CLEAT_B_Z, (.35, -.35))
stub_start = Rz(cleat_b_angle) @ Vector((cleat_b_x + .012, 0, CLEAT_B_Z - .05))
stub = [tuple(stub_start + Vector((.02 * t, -.015 * t, -.24 * t))) for t in np.linspace(0, 1, 8)]

rope_curves = [polyline(p) for p in ropes + [tail, stub]] + [polyline(p, .0045, True) for p in wrap_a + wrap_b]
bm_rope = bmesh.new()
for cu in rope_curves:
    tmp = bpy.data.objects.new('tmp', cu); scene.collection.objects.link(tmp)
    bpy.context.view_layer.update()
    depsgraph = bpy.context.evaluated_depsgraph_get()
    me = bpy.data.meshes.new_from_object(tmp.evaluated_get(depsgraph))
    bm_rope.from_mesh(me)
    bpy.data.objects.remove(tmp); bpy.data.meshes.remove(me); bpy.data.curves.remove(cu)
rope_me = bpy.data.meshes.new('Flagpole_Rope_Mesh'); bm_rope.to_mesh(rope_me); bm_rope.free()
rope_me.materials.append(rope_mat)
rope_ob = bpy.data.objects.new('Flagpole_Rope', rope_me); scene.collection.objects.link(rope_ob)


# ---- sand drifted against the plinth, mostly on the windward (-Y) side. Uses SandDune.mat in Unity, so UVs
# are plain metres like the dune meshes.
SEED = 31
HALF_STEP, HALF_TIER = STEP_W / 2, TIER_W / 2

def smoothstep(e0, e1, x):
    t = min(max((x - e0) / (e1 - e0), 0.0), 1.0)
    return t * t * (3 - 2 * t)

def sand_z(x, y):
    """Sand surface height, or None where the sand would be hidden inside the plinth or under the ground."""
    r = math.hypot(x, y)
    ny = y / r if r > 1e-6 else 0
    windward = .65 - .35 * ny                     # 1 on the dormitory side, .3 on the lee side
    nz = noise.noise(Vector((x * 1.4, y * 1.4, SEED)))
    ex, ey = max(abs(x) - HALF_TIER, 0), max(abs(y) - HALF_TIER, 0)
    if ex == 0 and ey == 0:
        return None
    # One slope banked against the upper tier. On the windward side it buries the step edge and half the tier face;
    # on the sides it only reaches the step face, on the lee side it is a thin skirt.
    peak = .3 * windward * (1 + .35 * nz)
    reach = (.8 + 1.4 * windward) * (1 + .25 * nz)
    return peak * (1 - smoothstep(0, reach, math.hypot(ex, ey))) ** 1.2 - .04

CELL, EXTENT = .06, 3.6
n = int(round(2 * EXTENT / CELL)) + 1
bm_sand = bmesh.new()
uv_sand = bm_sand.loops.layers.uv.new('UVMap')
grid, visible = {}, {}
for i in range(n):
    for j in range(n):
        x, y = -EXTENT + i * CELL, -EXTENT + j * CELL
        zz = sand_z(x, y)
        inside_step = abs(x) < HALF_STEP and abs(y) < HALF_STEP
        visible[i, j] = zz is not None and zz > (0 if not inside_step else STEP_Z1)
        if zz is None:
            zz = STEP_Z1 - .04 if inside_step else -.05
        grid[i, j] = bm_sand.verts.new((x, y, max(zz, -.05)))
for i in range(n - 1):
    for j in range(n - 1):
        quad = [(i, j), (i + 1, j), (i + 1, j + 1), (i, j + 1)]
        if not any(visible[q] for q in quad):
            continue
        f = bm_sand.faces.new([grid[q] for q in quad])
        for loop in f.loops:
            loop[uv_sand].uv = (loop.vert.co.x, loop.vert.co.y)
bmesh.ops.delete(bm_sand, geom=[v for v in bm_sand.verts if not v.link_faces], context='VERTS')
sand_me = bpy.data.meshes.new('Flagpole_Sand_Mesh'); bm_sand.to_mesh(sand_me); bm_sand.free()
sand_mat = bpy.data.materials.new('SandDune'); sand_mat.use_nodes = True
next(n for n in sand_mat.node_tree.nodes if n.type == 'BSDF_PRINCIPLED').inputs['Base Color'].default_value = (.42, .33, .22, 1)
sand_me.materials.append(sand_mat)
sand_ob = bpy.data.objects.new('Flagpole_Sand', sand_me); scene.collection.objects.link(sand_ob)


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
    """Smart UV for everything except tube faces, then equal texel density and one pack."""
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
    metal = np.empty_like(rough); maps['Metallic'].pixels.foreach_get(metal)
    mask = bpy.data.images.new(ob.name + '_HDRP_Mask', size, size, alpha=True)
    mask.colorspace_settings.name = 'Non-Color'
    px = np.ones_like(rough)
    px[0::4] = metal[0::4]; px[3::4] = 1 - rough[0::4]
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
    select_only(ob)
    bpy.ops.object.shade_smooth_by_angle(angle=math.radians(angle))

finish(plinth_ob, 2048, 'Flagpole_Concrete')
finish(pole_ob, 2048, 'Flagpole_PaintedSteel')
select_only(rope_ob)
bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT')
bpy.ops.uv.smart_project(angle_limit=math.radians(66), island_margin=.01)
bpy.ops.object.mode_set(mode='OBJECT')
for ob, angle in ((plinth_ob, 35), (pole_ob, 35), (rope_ob, 60), (sand_ob, 60)):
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

OBJECTS = [plinth_ob, pole_ob, rope_ob, sand_ob]
report = {'assets': [inspect(ob) for ob in OBJECTS],
          'layout': {'top_of_finial_m': round(TOP, 3), 'plinth_top_m': TIER_Z1, 'step_top_m': STEP_Z1, 'step_width_m': STEP_W,
                     'tier_width_m': TIER_W, 'tube_diameters_mm': [R1 * 2000, R2 * 2000, R3 * 2000],
                     'section_tops_m': [S1_TOP, S2_TOP, S3_TOP], 'pulley_z_m': PULLEY_Z, 'cleats_z_m': [CLEAT_A_Z, CLEAT_B_Z],
                     'broken_halyard_end_z_m': BROKEN_END.z},
          'blender_version': bpy.app.version_string,
          'method': 'Independent background Blender process, procedural paint and concrete baked in Cycles', 'unity_verified': False}
for a in report['assets']:
    assert a['uv_layers'] == ['UVMap'], a
select_only(OBJECTS[0])
for ob in OBJECTS[1:]:
    ob.select_set(True)
bpy.ops.export_scene.fbx(filepath=str(ROOT / 'Exports/Flagpole.fbx'), use_selection=True, object_types={'MESH'},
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
for name, loc, target, lens, res in [('Overall', (-9.5, -7.0, 2.2), (0, 0, 4.6), 30, (1000, 1400)),
                                     ('Base', (-3.2, -3.0, 1.75), (-.1, 0, .55), 32, (1400, 1000)),
                                     ('Top', (-1.1, -1.3, 9.3), (-.05, 0, 9.75), 45, (1000, 1000)),
                                     ('Cleats', (-.85, .35, 1.65), (-.06, 0, 1.4), 40, (1000, 1000))]:
    scene.render.resolution_x, scene.render.resolution_y = res
    aim(loc, target, lens)
    scene.render.filepath = str(ROOT / f'Previews/Flagpole_{name}.png')
    bpy.ops.render.render(write_still=True)
bpy.ops.wm.save_as_mainfile(filepath=str(ROOT / 'Blender/Flagpole.blend'), compress=True)
print('BUILD_COMPLETE', flush=True)

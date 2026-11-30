"""Build the 207 dormitory desk and its loose drawer in an isolated background Blender.

A plain 1980s two-drawer dorm desk: four square legs, side and back aprons, stretchers low on the
sides and back, two drawers under the top. Painted the same reddish brown as the guardhouse desk
(ArtSource/Props/GuardhouseFurniture), worn on the edges and dusty on top; drawer boxes are bare wood.
The left drawer is a separate object modelled closed, with the same origin as the desk, so Unity can
pull it out along the desk's front axis. The paint is baked like the guardhouse furniture: the bake
material and the Piece helper below are copied from build_furniture.py, plus a 'raw' kind for bare wood.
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
scene.name = 'DormDesk_Authoring'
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

def noise(nodes, links, vector, scale, detail=4, rough=.55):
    n = nodes.new('ShaderNodeTexNoise')
    n.inputs['Scale'].default_value = scale
    n.inputs['Detail'].default_value = detail
    n.inputs['Roughness'].default_value = rough
    links.new(vector, n.inputs['Vector'])
    return n.outputs['Fac']

def bake_material(name, kind):
    mat = bpy.data.materials.new(name)
    mat.use_nodes = True
    nodes, links = nodes_of(mat)
    for n in list(nodes):
        nodes.remove(n)
    out = nodes.new('ShaderNodeOutputMaterial')
    coord = nodes.new('ShaderNodeTexCoord').outputs['Object']
    grain_uv = nodes.new('ShaderNodeUVMap'); grain_uv.uv_map = 'Grain'
    geo = nodes.new('ShaderNodeNewGeometry')
    bevel = nodes.new('ShaderNodeBevel'); bevel.inputs['Radius'].default_value = .014; bevel.samples = 16
    dot = nodes.new('ShaderNodeVectorMath'); dot.operation = 'DOT_PRODUCT'
    links.new(bevel.outputs['Normal'], dot.inputs[0]); links.new(geo.outputs['Normal'], dot.inputs[1])
    edge = math_node(nodes, links, 'MULTIPLY', math_node(nodes, links, 'SUBTRACT', 1, dot.outputs['Value'], True), 9, True)
    ao = nodes.new('ShaderNodeAmbientOcclusion'); ao.inputs['Distance'].default_value = .06; ao.samples = 16
    ao.only_local = True  # desk and drawer are both built at the origin
    sep = nodes.new('ShaderNodeSeparateXYZ'); links.new(geo.outputs['Normal'], sep.inputs[0])
    upward = math_node(nodes, links, 'MULTIPLY', math_node(nodes, links, 'SUBTRACT', sep.outputs['Z'], .55, True), 2.2, True)
    cloud = noise(nodes, links, coord, 6, 5)
    speck = noise(nodes, links, coord, 70, 3)

    if kind in ('wood', 'raw'):
        stretch = nodes.new('ShaderNodeVectorMath'); stretch.operation = 'MULTIPLY'
        stretch.inputs[1].default_value = (3, 90, 1)
        links.new(grain_uv.outputs['UV'], stretch.inputs[0])
        grain = noise(nodes, links, stretch.outputs[0], 1.2, 6, .62)
        rings = math_node(nodes, links, 'MULTIPLY', math_node(nodes, links, 'SINE', math_node(nodes, links, 'MULTIPLY', grain, 38)), .5)
        rings = math_node(nodes, links, 'ADD', rings, .5)
        bare = mix_color(nodes, links, rings, (.30, .19, .10), (.17, .10, .05))
    if kind == 'wood':
        chip_noise = noise(nodes, links, coord, 22, 8, .78)
        wear = math_node(nodes, links, 'ADD', math_node(nodes, links, 'MULTIPLY', edge, 1.45), math_node(nodes, links, 'MULTIPLY', chip_noise, .8))
        wear = math_node(nodes, links, 'MULTIPLY', math_node(nodes, links, 'SUBTRACT', wear, .92), 6, True)
        rub = math_node(nodes, links, 'MULTIPLY', math_node(nodes, links, 'SUBTRACT', noise(nodes, links, coord, 2.5, 3), .52), 2.5, True)
        rub = math_node(nodes, links, 'MULTIPLY', math_node(nodes, links, 'MULTIPLY', rub, upward), .55)
        wear = math_node(nodes, links, 'MAXIMUM', wear, rub)
        fade = math_node(nodes, links, 'ADD', math_node(nodes, links, 'MULTIPLY', cloud, .6), math_node(nodes, links, 'MULTIPLY', upward, .3))
        paint = mix_color(nodes, links, fade, (.068, .03, .019), (.13, .072, .048))
        paint = mix_color(nodes, links, math_node(nodes, links, 'MULTIPLY', rings, .12), paint, (.07, .022, .012))
        base = mix_color(nodes, links, wear, paint, bare)
        rough_v = math_node(nodes, links, 'ADD', math_node(nodes, links, 'MULTIPLY', wear, .25), math_node(nodes, links, 'ADD', .62, math_node(nodes, links, 'MULTIPLY', cloud, .14)))
        metal_v = 0.0
        height = math_node(nodes, links, 'ADD', math_node(nodes, links, 'MULTIPLY', rings, .25), math_node(nodes, links, 'MULTIPLY', wear, -.6))
    elif kind == 'raw':
        # Unpainted drawer boxes, darkened by forty years in a closed room.
        base = mix_color(nodes, links, math_node(nodes, links, 'MULTIPLY', cloud, .5), bare, (.12, .075, .04))
        rough_v = math_node(nodes, links, 'ADD', .74, math_node(nodes, links, 'MULTIPLY', cloud, .12))
        metal_v = 0.0
        height = math_node(nodes, links, 'MULTIPLY', rings, .25)
    elif kind == 'iron':
        rust = math_node(nodes, links, 'MULTIPLY', math_node(nodes, links, 'SUBTRACT', math_node(nodes, links, 'ADD', math_node(nodes, links, 'MULTIPLY', cloud, .7), math_node(nodes, links, 'MULTIPLY', speck, .5)), .62), 3, True)
        base = mix_color(nodes, links, rust, (.03, .027, .024), (.13, .055, .022))
        rough_v = math_node(nodes, links, 'ADD', .55, math_node(nodes, links, 'MULTIPLY', rust, .35))
        metal_v = math_node(nodes, links, 'SUBTRACT', .85, math_node(nodes, links, 'MULTIPLY', rust, .7))
        height = math_node(nodes, links, 'MULTIPLY', rust, .4)
    elif kind == 'brass':
        tarnish = math_node(nodes, links, 'MULTIPLY', math_node(nodes, links, 'SUBTRACT', math_node(nodes, links, 'ADD', cloud, edge), .1), 1.4, True)
        base = mix_color(nodes, links, tarnish, (.30, .21, .085), (.06, .055, .032))
        rough_v = math_node(nodes, links, 'ADD', .35, math_node(nodes, links, 'MULTIPLY', tarnish, .35))
        metal_v = .9
        height = math_node(nodes, links, 'MULTIPLY', speck, .1)
    else:  # keyhole and gaps
        base = (.008, .007, .006)
        rough_v, metal_v, height = .9, 0.0, 0.0

    dust_amount = .8 if kind in ('wood', 'raw') else .4
    settle = math_node(nodes, links, 'ADD', math_node(nodes, links, 'MULTIPLY', upward, .85), .12)
    drift = math_node(nodes, links, 'ADD', math_node(nodes, links, 'MULTIPLY', noise(nodes, links, coord, 3.5, 6, .65), .65), math_node(nodes, links, 'MULTIPLY', speck, .5))
    drift = math_node(nodes, links, 'MULTIPLY', math_node(nodes, links, 'SUBTRACT', drift, .38), 1.8, True)
    dust = math_node(nodes, links, 'MULTIPLY', math_node(nodes, links, 'MULTIPLY', settle, drift), dust_amount, True)
    base = mix_color(nodes, links, dust, base, (.25, .21, .16))
    grime = math_node(nodes, links, 'MULTIPLY', math_node(nodes, links, 'SUBTRACT', 1, ao.outputs['AO']), .75, True)
    base = mix_color(nodes, links, grime, base, (.018, .014, .01))
    rough_v = math_node(nodes, links, 'ADD', rough_v, math_node(nodes, links, 'MULTIPLY', dust, .35), True)
    metal_v = math_node(nodes, links, 'MULTIPLY', metal_v, math_node(nodes, links, 'SUBTRACT', 1, dust), True)

    bsdf = nodes.new('ShaderNodeBsdfPrincipled')
    links.new(base, bsdf.inputs['Base Color'])
    links.new(rough_v, bsdf.inputs['Roughness']); links.new(metal_v, bsdf.inputs['Metallic'])
    bump = nodes.new('ShaderNodeBump'); bump.inputs['Strength'].default_value = .35; bump.inputs['Distance'].default_value = .0015
    if isinstance(height, float):
        bump.inputs['Height'].default_value = height
    else:
        links.new(height, bump.inputs['Height'])
    links.new(bump.outputs['Normal'], bsdf.inputs['Normal'])
    emit = nodes.new('ShaderNodeEmission'); emit.inputs['Strength'].default_value = 1
    target = nodes.new('ShaderNodeTexImage'); target.name = 'BakeTarget'
    mat_sockets[name] = {'base': base, 'rough': rough_v, 'metal': metal_v, 'bsdf': bsdf, 'emit': emit, 'out': out, 'target': target}
    links.new(bsdf.outputs['BSDF'], out.inputs['Surface'])
    return mat

mat_sockets = {}
SOURCE = {k: bake_material('Bake_' + k, k) for k in ('wood', 'raw', 'iron', 'brass', 'dark')}


# ---------------------------------------------------------------- modelling
class Piece:
    def __init__(self, name):
        self.name = name
        self.bm = bmesh.new()
        self.grain = self.bm.loops.layers.uv.new('Grain')

    def _finish(self, before, matrix, kind, bevel):
        faces = [f for f in self.bm.faces if f not in before]
        if bevel:
            edges = list({e for f in faces for e in f.edges})
            bmesh.ops.bevel(self.bm, geom=edges, offset=bevel, segments=2, profile=.5, affect='EDGES', clamp_overlap=True)
            faces = [f for f in self.bm.faces if f not in before]
        bmesh.ops.transform(self.bm, matrix=matrix, verts=list({v for f in faces for v in f.verts}))
        index = list(SOURCE).index(kind)
        for f in faces:
            f.material_index = index

    def box(self, size, center, kind='wood', bevel=.003):
        """Axis box built at the origin. Grain U runs along the longest side."""
        sx, sy, sz = size
        before = set(self.bm.faces)
        res = bmesh.ops.create_cube(self.bm, size=1)
        verts = res['verts']
        for v in verts:
            v.co = Vector((v.co.x * sx, v.co.y * sy, v.co.z * sz))
        faces = list({f for v in verts for f in v.link_faces})
        long_axis = max(range(3), key=lambda i: size[i])
        for f in faces:
            n = f.normal
            drop = max(range(3), key=lambda i: abs(n[i]))
            axes = [i for i in range(3) if i != drop]
            if long_axis in axes:
                axes.sort(key=lambda i: i != long_axis)
            for loop in f.loops:
                loop[self.grain].uv = (loop.vert.co[axes[0]], loop.vert.co[axes[1]])
        self._finish(before, Matrix.Translation(center), kind, bevel)

    def cylinder_y(self, radius, depth, center, kind, segments=20):
        before = set(self.bm.faces)
        res = bmesh.ops.create_cone(self.bm, cap_ends=True, segments=segments, radius1=radius, radius2=radius, depth=depth,
                                    matrix=Matrix.Translation(center) @ Matrix.Rotation(math.pi / 2, 4, 'X'))
        faces = list({f for v in res['verts'] for f in v.link_faces})
        for f in faces:
            for loop in f.loops:
                loop[self.grain].uv = (loop.vert.co.x, loop.vert.co.z)
        self._finish(before, Matrix.Identity(4), kind, 0)

    def build(self):
        me = bpy.data.meshes.new(self.name + '_Mesh')
        self.bm.normal_update()
        self.bm.to_mesh(me)
        self.bm.free()
        for mat in SOURCE.values():
            me.materials.append(mat)
        ob = bpy.data.objects.new(self.name, me)
        col = bpy.data.collections.new(self.name)
        scene.collection.children.link(col)
        col.objects.link(ob)
        return ob


def pull(p, x, z, y_face):
    """Small iron bar pull: two standoffs and a grip bar."""
    for dx in (-.03, .03):
        p.box((.01, .018, .01), (x + dx, y_face - .009, z), 'iron', bevel=.002)
    p.box((.075, .01, .011), (x, y_face - .022, z), 'iron', bevel=.003)

def keyhole(p, x, z, y_face):
    p.box((.024, .003, .032), (x, y_face - .0015, z), 'brass', bevel=.001)
    p.cylinder_y(.0032, .002, (x, y_face - .0035, z + .004), 'dark', 12)
    p.box((.003, .002, .008), (x, y_face - .0035, z - .002), 'dark', bevel=0)


# Desk: 1.10 x 0.55 x 0.78 m. Front (drawer side) faces -Y, origin floor centre.
W, D, H, TOP, LEG = 1.10, .55, .78, .025, .045
LX, LY = W / 2 - .03, D / 2 - .03
UNDER = H - TOP                      # underside of the top
DZ0, DZ1 = .637, UNDER - .02         # drawer opening between the bottom and top front rails
FRONT = -LY - LEG / 2                # front plane of the legs
INNER = 2 * (LX - LEG / 2)           # clear span between the legs
DIV = .03                            # centre divider between the drawers
OPEN_W = (INNER - DIV) / 2
OX = DIV / 2 + OPEN_W / 2            # drawer opening centres at -OX and +OX
SLAB = .02
yf = FRONT - .003 + SLAB / 2         # drawer fronts sit 3 mm proud of the rails
face = yf - SLAB / 2
DRAWER_DEPTH = .44

desk = Piece('DormDesk')
desk.box((W, D, TOP), (0, 0, H - TOP / 2), bevel=.006)
for x in (-LX, LX):
    for y in (-LY, LY):
        desk.box((LEG, LEG, UNDER), (x, y, UNDER / 2))
apron_h = UNDER - .615
desk.box((2 * LX - LEG, .02, apron_h), (0, LY, UNDER - apron_h / 2))                  # back apron
for x in (-LX, LX):
    desk.box((.02, 2 * LY - LEG, apron_h), (x, 0, UNDER - apron_h / 2))               # side aprons
    desk.box((.025, 2 * LY - LEG, .035), (x, 0, .12))                                  # side stretchers
desk.box((2 * LX - LEG, .025, .035), (0, LY, .12))                                     # back stretcher
desk.box((INNER, .02, .02), (0, FRONT + .012, DZ1 + .01), bevel=.002)                  # top front rail
desk.box((INNER, .02, .022), (0, FRONT + .012, DZ0 - .011), bevel=.002)                # bottom front rail
desk.box((DIV, .02, DZ1 - DZ0), (0, FRONT + .012, (DZ0 + DZ1) / 2), bevel=.002)        # centre divider
desk.box((.02, 2 * LY - LEG - .02, DZ1 - DZ0), (0, .01, (DZ0 + DZ1) / 2), 'raw', bevel=.001)  # divider board
for x in (-OX, OX):                                                                    # drawer runners
    for side in (-1, 1):
        rx = x + side * (OPEN_W / 2 - .01)
        desk.box((.02, 2 * LY - LEG - .02, .012), (rx, .01, DZ0 - .006), 'raw', bevel=.001)
# Right drawer stays shut: just its front, with a dark backing so the reveals read as gaps.
desk.box((OPEN_W, .004, DZ1 - DZ0), (OX, FRONT + .024, (DZ0 + DZ1) / 2), 'dark', bevel=0)
desk.box((OPEN_W - .006, SLAB, DZ1 - DZ0 - .006), (OX, yf, (DZ0 + DZ1) / 2), bevel=.004)
pull(desk, OX - .07, (DZ0 + DZ1) / 2, face)
keyhole(desk, OX + .09, (DZ0 + DZ1) / 2, face)
desk_ob = desk.build()

# Left drawer, modelled shut in place; Unity slides it out along the desk front axis.
drawer = Piece('DormDeskDrawer')
drawer.box((OPEN_W - .006, SLAB, DZ1 - DZ0 - .006), (-OX, yf, (DZ0 + DZ1) / 2), bevel=.004)
bx0, bx1 = -OX - OPEN_W / 2 + .004, -OX + OPEN_W / 2 - .004
by0, by1 = yf + SLAB / 2, yf + SLAB / 2 + DRAWER_DEPTH
bz0, bz1 = DZ0 + .002, DZ1 - .012
for x in (bx0 + .006, bx1 - .006):
    drawer.box((.012, by1 - by0, bz1 - bz0), (x, (by0 + by1) / 2, (bz0 + bz1) / 2), 'raw', bevel=.0015)
drawer.box((bx1 - bx0 - .024, .012, bz1 - bz0), ((bx0 + bx1) / 2, by1 - .006, (bz0 + bz1) / 2), 'raw', bevel=.0015)
drawer.box((bx1 - bx0 - .024, by1 - by0 - .012, .006), ((bx0 + bx1) / 2, (by0 + by1 - .012) / 2, bz0 + .003), 'raw', bevel=.001)
pull(drawer, -OX + .07, (DZ0 + DZ1) / 2, face)
keyhole(drawer, -OX - .09, (DZ0 + DZ1) / 2, face)
drawer_ob = drawer.build()
LAYOUT = {'desk_size_m': [W, D, H], 'drawer_opening_centre_x': -OX, 'drawer_inner_floor_z': round(bz0 + .006, 4),
          'drawer_inner_y_from_front_face': [round(by0 - face, 4), round(by1 - .012 - face, 4)],
          'drawer_inner_width': round(bx1 - bx0 - .024, 4), 'front_face_y': round(face, 4)}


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

def atlas(ob):
    uv = ob.data.uv_layers.new(name='UVMap')
    ob.data.uv_layers.active = uv
    bpy.ops.object.select_all(action='DESELECT')
    bpy.context.view_layer.objects.active = ob; ob.select_set(True)
    bpy.ops.object.mode_set(mode='EDIT')
    bpy.ops.mesh.select_all(action='SELECT')
    bpy.ops.uv.smart_project(angle_limit=math.radians(60), island_margin=.004, scale_to_bounds=False)
    bpy.ops.uv.pack_islands(margin=.004, rotate=True)
    bpy.ops.object.mode_set(mode='OBJECT')

def bake_pass(ob, prefix, pass_name, colorspace, size):
    image = bpy.data.images.new(f'{prefix}_{pass_name}', size, size, alpha=False)
    image.colorspace_settings.name = colorspace
    for mat in SOURCE.values():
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
    bpy.ops.object.select_all(action='DESELECT')
    bpy.context.view_layer.objects.active = ob; ob.select_set(True)
    if pass_name == 'Normal':
        scene.cycles.samples = 16
        bpy.ops.object.bake(type='NORMAL', normal_space='TANGENT', uv_layer='UVMap')
    else:
        scene.cycles.samples = 32 if pass_name == 'BaseColor' else 8
        bpy.ops.object.bake(type='EMIT', uv_layer='UVMap')
    image.filepath_raw = str(ROOT / 'Textures' / f'{prefix}_{pass_name}.png')
    image.file_format = 'PNG'
    image.save()
    return image

def finish(ob, size):
    prefix = ob.name
    atlas(ob)
    maps = {p: bake_pass(ob, prefix, p, 'sRGB' if p == 'BaseColor' else 'Non-Color', size) for p in ('BaseColor', 'Roughness', 'Metallic', 'Normal')}
    # HDRP mask: R metallic, G AO (white), B detail (white), A smoothness.
    rough = np.empty(size * size * 4, np.float32); maps['Roughness'].pixels.foreach_get(rough)
    metal = np.empty_like(rough); maps['Metallic'].pixels.foreach_get(metal)
    mask = bpy.data.images.new(prefix + '_HDRP_Mask', size, size, alpha=True)
    mask.colorspace_settings.name = 'Non-Color'
    px = np.ones_like(rough)
    px[0::4] = metal[0::4]; px[3::4] = 1 - rough[0::4]
    mask.pixels.foreach_set(px)
    mask.filepath_raw = str(ROOT / 'Textures' / f'{prefix}_HDRP_Mask.png'); mask.file_format = 'PNG'; mask.save()
    final = bpy.data.materials.new(prefix + '_PaintedWood')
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
    ob.data.uv_layers.remove(ob.data.uv_layers['Grain'])
    bm = bmesh.new(); bm.from_mesh(ob.data); bmesh.ops.triangulate(bm, faces=list(bm.faces)); bm.to_mesh(ob.data); bm.free()
    bpy.context.view_layer.objects.active = ob
    bpy.ops.object.select_all(action='DESELECT'); ob.select_set(True)
    bpy.ops.object.shade_smooth_by_angle(angle=math.radians(35))

finish(desk_ob, 2048)
finish(drawer_ob, 1024)
for mat in SOURCE.values():
    bpy.data.materials.remove(mat)


# ---------------------------------------------------------------- checks and export
def inspect(ob):
    bpy.context.view_layer.update()
    bounds = [ob.matrix_world @ Vector(c) for c in ob.bound_box]
    ob.data.calc_loop_triangles()
    bm = bmesh.new(); bm.from_mesh(ob.data)
    info = {'name': ob.name, 'min_xyz_m': [round(min(v[i] for v in bounds), 4) for i in range(3)],
            'max_xyz_m': [round(max(v[i] for v in bounds), 4) for i in range(3)], 'triangles': len(ob.data.loop_triangles),
            'zero_area_faces': sum(f.calc_area() < 1e-12 for f in bm.faces), 'uv_layers': [u.name for u in ob.data.uv_layers]}
    bm.free()
    return info

report = {'assets': [inspect(desk_ob), inspect(drawer_ob)], 'layout': LAYOUT, 'blender_version': bpy.app.version_string,
          'method': 'Independent background Blender process, procedural paint baked in Cycles', 'unity_verified': False}
for a in report['assets']:
    assert a['zero_area_faces'] == 0 and a['uv_layers'] == ['UVMap'], a
for ob in (desk_ob, drawer_ob):
    bpy.ops.object.select_all(action='DESELECT'); ob.select_set(True); bpy.context.view_layer.objects.active = ob
    bpy.ops.export_scene.fbx(filepath=str(ROOT / f'Exports/{ob.name}.fbx'), use_selection=True, object_types={'MESH'}, axis_forward='-Z', axis_up='Y',
                             use_tspace=True, mesh_smooth_type='FACE', bake_anim=False, path_mode='COPY', embed_textures=True)
for im in bpy.data.images:
    if im.source in {'FILE', 'GENERATED'} and im.filepath_raw:
        im.pack()
(ROOT / 'verification.json').write_text(json.dumps(report, indent=2), encoding='utf-8')
print('ASSET_SAVED', json.dumps(report), flush=True)


# ---------------------------------------------------------------- preview
def link(ob, col):
    for c in list(ob.users_collection):
        c.objects.unlink(ob)
    col.objects.link(ob)
floor_mat = bpy.data.materials.new('Studio_Concrete'); floor_mat.use_nodes = True
next(n for n in floor_mat.node_tree.nodes if n.type == 'BSDF_PRINCIPLED').inputs['Base Color'].default_value = (.22, .21, .19, 1)
bpy.ops.mesh.primitive_plane_add(size=10, location=(0, 0, 0))
floor = bpy.context.object; floor.name = 'StudioFloor'; link(floor, studio); floor.data.materials.append(floor_mat)
bpy.ops.mesh.primitive_plane_add(size=10, location=(0, .29, 2), rotation=(math.pi / 2, 0, 0))
wall = bpy.context.object; wall.name = 'StudioWall'; link(wall, studio); wall.data.materials.append(floor_mat)
world = bpy.data.worlds.new('SoftStudio'); world.use_nodes = True; scene.world = world
bg = next(n for n in world.node_tree.nodes if n.type == 'BACKGROUND')
bg.inputs['Color'].default_value = (.55, .6, .66, 1); bg.inputs['Strength'].default_value = .3
for name, loc, energy, size in [('Key', (-1.6, -2.0, 2.4), 260, 1.4), ('Fill', (2.0, -1.2, 1.2), 60, 1.2), ('Rim', (1.2, .2, 2.4), 80, .8)]:
    d = bpy.data.lights.new(name, 'AREA'); d.energy = energy; d.shape = 'DISK'; d.size = size
    lo = bpy.data.objects.new(name, d); studio.objects.link(lo); lo.location = loc
    lo.rotation_euler = (Vector((0, 0, .4)) - lo.location).to_track_quat('-Z', 'Y').to_euler()
camdata = bpy.data.cameras.new('PreviewCamera'); cam = bpy.data.objects.new('PreviewCamera', camdata); studio.objects.link(cam); scene.camera = cam
camdata.lens = 40
def aim(location, target):
    cam.location = location; cam.rotation_euler = (Vector(target) - Vector(location)).to_track_quat('-Z', 'Y').to_euler()
scene.cycles.samples = 128; scene.cycles.use_denoising = True
scene.render.resolution_x = 1400; scene.render.resolution_y = 1000
scene.render.image_settings.file_format = 'PNG'
drawer_ob.location = (0, -.22, 0)   # as it sits in 207
for name, loc, target in [('Overall', (-1.3, -2.0, 1.45), (0, -.1, .45)), ('Drawer', (-.45, -1.0, 1.25), (-.25, -.25, .62))]:
    aim(loc, target)
    scene.render.filepath = str(ROOT / f'Previews/DormDesk_{name}.png')
    bpy.ops.render.render(write_still=True)
drawer_ob.location = (0, 0, 0)
bpy.ops.wm.save_as_mainfile(filepath=str(ROOT / 'Blender/DormDesk.blend'), compress=True)
print('BUILD_COMPLETE', flush=True)

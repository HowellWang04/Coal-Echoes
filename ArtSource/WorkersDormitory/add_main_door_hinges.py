"""Split the main entrance's two door leaves onto their own hinges so the game can swing them open.

Run once in WorkersDormitory.blend, after add_rear_door.py. Only the five MainEntrance leaf meshes move
under the new hinges; every other source mesh, material and export name is kept. Writes the GLB and FBX to
Exports; copying the GLB into Unity is left to the caller, so it is not reimported while the game runs.
"""
from pathlib import Path
import hashlib
import json
import bpy
import bmesh

SOURCE = Path(__file__).resolve().parent
scene = bpy.data.scenes['WorkersDormitory']
bpy.context.window.scene = scene
asset = bpy.data.collections['WorkersDormitory_Asset']
root = bpy.data.objects['WorkersDormitory']
assert asset.objects.get('MainDoorLeft_Hinge') is None, 'Main door hinges already exist'
rear_hinge = asset.objects['RearDoor_Hinge']

LEAF_PARTS = ('MainEntranceLeaves__FrameGreen', 'MainEntrancePanels__FrameGreen', 'MainEntranceGlass__Glass2',
              'MainEntranceMullions__FrameGreen', 'MainEntranceHandles__FrameGrey')
# Hinges on the outer edge of each leaf, on its inside face (the building's inside is +Y), at the sill.
HINGE_X, HINGE_Y, HINGE_Z = 1.40, -4.8875, .48
OPEN_ANGLE = 80.0   # inward, in degrees


def fingerprint(obj):
    return hashlib.sha256(repr((
        [tuple(v.co) for v in obj.data.vertices],
        [tuple(p.vertices) for p in obj.data.polygons],
    )).encode()).hexdigest()


before = {o.name: fingerprint(o) for o in asset.objects if o.type == 'MESH' and o.name not in LEAF_PARTS}
leaf_vertex_count = sum(len(asset.objects[name].data.vertices) for name in LEAF_PARTS)

hinges = {}
for side, sign in (('Left', -1), ('Right', 1)):
    hinge = bpy.data.objects.new(f'MainDoor{side}_Hinge', None)
    asset.objects.link(hinge)
    hinge.parent = root
    hinge.location = (sign * HINGE_X, HINGE_Y, HINGE_Z)
    # The leaf right of centre swings clockwise seen from above to go inward, the left one the other way.
    hinge['open_angle_degrees'] = -sign * OPEN_ANGLE
    hinge['default_closed'] = True
    hinges[side] = hinge

split_vertices = 0
for name in LEAF_PARTS:
    source = asset.objects[name]
    assert source.parent == root and source.matrix_world == root.matrix_world, name
    # Every piece lies wholly on one side of the centre line, so splitting at x = 0 keeps pieces whole.
    for v in source.data.vertices:
        assert abs(v.co.x) > .001, (name, tuple(v.co))
    for side, keep in (('Left', lambda x: x < 0), ('Right', lambda x: x > 0)):
        mesh = source.data.copy()
        mesh.name = f'{name}_{side}'
        bm = bmesh.new()
        bm.from_mesh(mesh)
        bmesh.ops.delete(bm, geom=[v for v in bm.verts if not keep(v.co.x)], context='VERTS')
        bm.to_mesh(mesh)
        bm.free()
        split_vertices += len(mesh.vertices)
        # A copy of the object keeps its bevel and other modifiers.
        part = source.copy()
        part.data = mesh
        part.name = mesh.name
        asset.objects.link(part)
        part.parent = hinges[side]
        part.matrix_parent_inverse.identity()
        part.location = -hinges[side].location
    bpy.data.objects.remove(source, do_unlink=True)
assert split_vertices == leaf_vertex_count, (split_vertices, leaf_vertex_count)
bpy.context.view_layer.update()
assert all(fingerprint(asset.objects[name]) == value for name, value in before.items())

# Export exactly as add_rear_door.py does, with each hinge's leaf as its own node.
export_scene = bpy.data.scenes.new('Dormitory_ExportTemporary')
export_root = bpy.data.objects.new('WorkersDormitory_Export', None)
export_scene.collection.objects.link(export_root)
leaf_groups = {rear_hinge: 'Dorm_RearDoorLeaf', hinges['Left']: 'Dorm_MainDoorLeftLeaf',
               hinges['Right']: 'Dorm_MainDoorRightLeaf'}
export_hinges = {}
for hinge, group in leaf_groups.items():
    export_hinge = bpy.data.objects.new(hinge.name, None)
    export_scene.collection.objects.link(export_hinge)
    export_hinge.parent = export_root
    export_hinge.location = hinge.location
    export_hinges[group] = export_hinge
dg = bpy.context.evaluated_depsgraph_get()
groups = {}
mesh_names = {
    'Dorm_BuffBrick': 'RearMasonry__BuffBrick.003',
    'Dorm_Concrete': 'Sills__Concrete.003',
    'Dorm_Interior': 'RoomPockets__Interior.003',
    'Dorm_Roof': 'Roof__Roof.003',
    'Dorm_SillRunoff.002': 'SillRunoff.005',
}
for suffix in ('FrameBrown', 'FrameGreen', 'FrameGrey', 'Glass0', 'Glass1', 'Glass2', 'Glass3', 'Glass4', 'Glass5'):
    mesh_names['Dorm_' + suffix] = 'BalconyInnerWindows__' + suffix + '.003'
for obj in asset.objects:
    if obj.type != 'MESH':
        continue
    mesh = bpy.data.meshes.new_from_object(obj.evaluated_get(dg), depsgraph=dg)
    copy = bpy.data.objects.new(obj.name + '_Export', mesh)
    export_scene.collection.objects.link(copy)
    copy.matrix_world = obj.matrix_world.copy()
    key = leaf_groups.get(obj.parent, mesh.materials[0].name)
    groups.setdefault(key, []).append(copy)
bpy.context.window.scene = export_scene
for name, objects in groups.items():
    bpy.ops.object.select_all(action='DESELECT')
    for obj in objects:
        obj.select_set(True)
    bpy.context.view_layer.objects.active = objects[0]
    if len(objects) > 1:
        bpy.ops.object.join()
    obj = objects[0]
    obj.name = name
    desired = mesh_names.get(name, name)
    previous = bpy.data.meshes.get(desired)
    if previous and previous != obj.data:
        previous.name = desired + '_Source'
    obj.data.name = desired
    world = obj.matrix_world.copy()
    obj.parent = export_hinges.get(name, export_root)
    obj.matrix_world = world
bpy.context.view_layer.update()
bpy.ops.object.select_all(action='SELECT')
bpy.context.view_layer.objects.active = export_root
bpy.ops.export_scene.gltf(filepath=str(SOURCE / 'Exports/WorkersDormitory.glb'), export_format='GLB',
    use_selection=True, use_active_scene=True, export_apply=True, export_extras=True, export_animations=False)
bpy.ops.export_scene.fbx(filepath=str(SOURCE / 'Exports/WorkersDormitory.fbx'), use_selection=True,
    axis_forward='-Z', axis_up='Y', apply_unit_scale=True, use_mesh_modifiers=True, add_leaf_bones=False, bake_anim=False)
exported = {name: (len(objs[0].data.vertices), [m.name for m in objs[0].data.materials]) for name, objs in groups.items()}
temporary = list(export_scene.objects)
bpy.context.window.scene = scene
for obj in temporary:
    bpy.data.objects.remove(obj, do_unlink=True)
bpy.data.scenes.remove(export_scene)
old = bpy.context.preferences.filepaths.save_version
bpy.context.preferences.filepaths.save_version = 0
try:
    bpy.ops.wm.save_as_mainfile(filepath=str(SOURCE / 'WorkersDormitory.blend'))
finally:
    bpy.context.preferences.filepaths.save_version = old
report = {'unchanged_source_meshes': len(before), 'split_meshes': list(LEAF_PARTS),
          'hinges': {h.name: [list(h.location), h['open_angle_degrees']] for h in hinges.values()},
          'exported_groups': exported}
(SOURCE / 'main_door_revision.json').write_text(json.dumps(report, indent=2), encoding='utf-8')
print('MAIN_DOOR_REVISION', json.dumps(report))

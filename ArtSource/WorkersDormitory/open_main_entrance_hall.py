"""Give the main entrance a hall: lift the centre partition off the ground floor and put a ceiling under it.

The light-blocking partition on the building's centre line stood half a metre behind the main doors and showed
edge-on between the two leaves once they swung open. It now starts above a dark ceiling that spans the centre
bay just over the door head, so the open doors show a low hall with the rear door at its far end.
Run once in WorkersDormitory.blend, after add_main_door_hinges.py. Writes the GLB and FBX to Exports; copying
the GLB into Unity is left to the caller.
"""
from pathlib import Path
import bpy
import bmesh
from mathutils import Matrix

SOURCE = Path(__file__).resolve().parent
scene = bpy.data.scenes['WorkersDormitory']
bpy.context.window.scene = scene
asset = bpy.data.collections['WorkersDormitory_Asset']
root = bpy.data.objects['WorkersDormitory']
assert asset.objects.get('EntranceHallCeiling__Interior') is None, 'Entrance hall ceiling already exists'
# Just over the ground-floor window pockets (3.255) and the door head (3.08), below the first-floor windows.
CEILING_Z, CEILING_THICKNESS = 3.26, .16

partition = asset.objects['RearVestibulePartition__Interior']
bm = bmesh.new()
bm.from_mesh(partition.data)
for v in bm.verts:
    v.co.z = max(v.co.z, CEILING_Z)
bm.to_mesh(partition.data)
bm.free()

# Between the partitions at x = -8 and 8, front wall to rear wall.
mesh = bpy.data.meshes.new('EntranceHallCeiling__Interior')
bm = bmesh.new()
bmesh.ops.create_cube(bm, size=1, matrix=Matrix.Translation((0, 0, CEILING_Z + CEILING_THICKNESS / 2))
    @ Matrix.Diagonal((15.84, 8.9, CEILING_THICKNESS, 1)))
bm.to_mesh(mesh)
bm.free()
mesh.materials.append(partition.data.materials[0])
ceiling = bpy.data.objects.new(mesh.name, mesh)
asset.objects.link(ceiling)
ceiling.parent = root
bpy.context.view_layer.update()

# Export exactly as add_main_door_hinges.py does.
export_scene = bpy.data.scenes.new('Dormitory_ExportTemporary')
export_root = bpy.data.objects.new('WorkersDormitory_Export', None)
export_scene.collection.objects.link(export_root)
leaf_groups = {asset.objects['RearDoor_Hinge']: 'Dorm_RearDoorLeaf',
               asset.objects['MainDoorLeft_Hinge']: 'Dorm_MainDoorLeftLeaf',
               asset.objects['MainDoorRight_Hinge']: 'Dorm_MainDoorRightLeaf'}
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
print('MAIN_ENTRANCE_HALL', exported)

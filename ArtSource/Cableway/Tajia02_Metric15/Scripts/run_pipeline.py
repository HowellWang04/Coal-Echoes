"""Run the build order for the bucket or the return terminal in one background Blender.

blender.exe --background --factory-startup --python-exit-code 1 --python Scripts/run_pipeline.py -- bucket
blender.exe --background --factory-startup --python-exit-code 1 --python Scripts/run_pipeline.py -- terminal

Builds the tower first for its helpers and materials, then the part, joins and unwraps it, bakes AO, Normal and
BaseColor, runs surface.py, exports Exports/<name>.fbx with the options of export_tower.py and saves
Blender/<scene>.blend. The scripts share one namespace, as they do when run one after another through MCP.
"""
import bpy
import sys
from pathlib import Path

TARGETS = {
    'bucket': dict(script='build_bucket.py', scene='Tajia02_Bucket', source='Bucket_Parts', obj='BucketMesh',
                   prefix='Bucket', size=2048, export='CablewayCoalBucket'),
    'terminal': dict(script='build_station_terminal.py', scene='Tajia02_Terminal', source='Terminal_Parts', obj='TerminalMesh',
                     prefix='Terminal', size=4096, export='CablewayReturnTerminal'),
}
target = TARGETS[sys.argv[sys.argv.index('--') + 1]]
SCRIPTS = Path(__file__).resolve().parent
ROOT = SCRIPTS.parent
namespace = {'__name__': '__main__', 'BAKE_SCENE': target['scene'], 'BAKE_SOURCE': target['source'], 'BAKE_OBJECT': target['obj'],
             'BAKE_PREFIX': target['prefix'], 'BAKE_SIZE': target['size']}


def run(name, **extra):
    namespace.update(extra)
    path = SCRIPTS / name
    exec(compile(path.read_text(encoding='utf-8-sig'), str(path), 'exec'), namespace)
    print('PIPELINE', name, extra, flush=True)


run('build_tower.py')
run(target['script'])
for step in ('prepare', 'AO', 'Normal', 'BaseColor'):
    run('prepare_and_bake.py', STEP=step)
run('surface.py')

scene = bpy.data.scenes[target['scene']]
bpy.context.window.scene = scene
mesh_object = bpy.data.objects[target['obj']]
mesh_object.name = target['export']
bpy.ops.object.select_all(action='DESELECT')
mesh_object.select_set(True)
bpy.context.view_layer.objects.active = mesh_object
bpy.ops.export_scene.fbx(filepath=str(ROOT / 'Exports' / (target['export'] + '.fbx')), use_selection=True,
                         object_types={'MESH'}, use_mesh_modifiers=True, use_triangles=True, mesh_smooth_type='OFF',
                         use_tspace=True, axis_forward='-Z', axis_up='Y', apply_scale_options='FBX_SCALE_ALL',
                         bake_space_transform=True, path_mode='STRIP', bake_anim=False)
for image in bpy.data.images:
    if image.name.startswith(target['prefix'] + '_') and image.size[0] > 0 and image.filepath:
        image.pack()
bpy.data.libraries.write(str(ROOT / 'Blender' / (scene.name + '.blend')), {scene}, fake_user=True, compress=True)
points = [v.co for v in mesh_object.data.vertices]
print('PIPELINE_DONE', target['export'], len(points), 'vertices', [round(min(p[i] for p in points), 3) for i in range(3)],
      [round(max(p[i] for p in points), 3) for i in range(3)], flush=True)

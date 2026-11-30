"""Build the level three Oil Can, a dented thumb-pump oiler left by the drive motor, in an isolated background Blender.
Run: blender.exe --background --factory-startup --python-exit-code 1 --python build_oilcan.py"""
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
scene.name = 'OilCan_Authoring'
scene.unit_settings.system = 'METRIC'
scene.unit_settings.scale_length = 1
asset = bpy.data.collections.new('OilCan')
studio = bpy.data.collections.new('PreviewStudio')
scene.collection.children.link(asset)
scene.collection.children.link(studio)
F32 = np.float32

def noise(nx, ny, seed, n):
    r = np.random.default_rng(seed)
    g = r.random((ny, nx), dtype=F32)
    x = np.arange(n, dtype=F32) * nx / n
    y = np.arange(n, dtype=F32) * ny / n
    ix = x.astype(int); iy = y.astype(int)
    fx = x - ix; fy = y - iy
    fx = fx * fx * (3 - 2 * fx); fy = fy * fy * (3 - 2 * fy)
    return ((1-fy[:,None])*((1-fx)*g[iy[:,None]%ny,ix%nx]+fx*g[iy[:,None]%ny,(ix+1)%nx])
            +fy[:,None]*((1-fx)*g[(iy[:,None]+1)%ny,ix%nx]+fx*g[(iy[:,None]+1)%ny,(ix+1)%nx]))

def fbm(base, seed, n, octaves=5):
    """Several octaves of value noise, rescaled to mean .5 and spread .2, so thresholds give organic patches instead of squares."""
    f=sum(noise(min(base*2**i,n//4),min(base*2**i,n//4),seed*10+i,n)*.5**i for i in range(octaves))
    return ((f-f.mean())/f.std()*.2+.5).astype(F32)

def image_file(name, data, color=False):
    h, w = data.shape[:2]
    rgba = np.ones((h,w,4), dtype=F32)
    if data.ndim == 2:
        rgba[:,:,:3] = data[:,:,None]
    else:
        rgba[:,:,:data.shape[2]] = data
    im = bpy.data.images.new(name, width=w, height=h, alpha=True)
    # Save supplied display RGB values without a second color transform.
    im.colorspace_settings.name = 'Non-Color'
    im.pixels.foreach_set(np.clip(rgba,0,1).ravel())
    im.filepath_raw = str(ROOT / 'Textures' / (name+'.png'))
    im.file_format = 'PNG'; im.save()
    bpy.data.images.remove(im)
    im = bpy.data.images.load(str(ROOT / 'Textures' / (name+'.png')))
    im.colorspace_settings.name = 'sRGB' if color else 'Non-Color'
    return im

def normal_map(height, strength):
    dy, dx = np.gradient(height)
    norm = np.dstack((-dx*strength,-dy*strength,np.ones_like(height)))
    norm /= np.linalg.norm(norm,axis=2)[:,:,None]
    return norm*.5+.5

def material(name, color, roughness=.6, metal=0):
    m=bpy.data.materials.new(name); m.use_nodes=True
    bs=next(n for n in m.node_tree.nodes if n.type=='BSDF_PRINCIPLED')
    bs.inputs['Base Color'].default_value=(*color,1)
    bs.inputs['Roughness'].default_value=roughness
    bs.inputs['Metallic'].default_value=metal
    m.diffuse_color=(*color,1)
    return m,bs

def texture(mat, im, socket=None):
    n=mat.node_tree.nodes.new('ShaderNodeTexImage'); n.image=im; n.label=im.name
    if socket:
        bs=next(n for n in mat.node_tree.nodes if n.type=='BSDF_PRINCIPLED')
        mat.node_tree.links.new(n.outputs['Color'],bs.inputs[socket])
    return n

def attach_normal(mat, im, strength=.5):
    tex=texture(mat,im)
    normal=mat.node_tree.nodes.new('ShaderNodeNormalMap')
    normal.inputs['Strength'].default_value=strength
    mat.node_tree.links.new(tex.outputs['Color'],normal.inputs['Color'])
    bs=next(n for n in mat.node_tree.nodes if n.type=='BSDF_PRINCIPLED')
    mat.node_tree.links.new(normal.outputs['Normal'],bs.inputs['Normal'])

def full_material(name, prefix, rgb, rough, metal, normal_height, strength):
    m,_=material(name,tuple(rgb.reshape(-1,3).mean(0)),float(rough.mean()),float(metal.mean()))
    texture(m,image_file(prefix+'_BaseColor',rgb,True),'Base Color')
    texture(m,image_file(prefix+'_Roughness',rough),'Roughness')
    texture(m,image_file(prefix+'_Metallic',metal),'Metallic')
    attach_normal(m,image_file(prefix+'_Normal',normal_map(normal_height,strength)),.5)
    image_file(prefix+'_HDRP_Mask',np.dstack((metal,np.ones_like(rough),np.ones_like(rough),1-rough)))
    return m

def blend(rgb, color, weight):
    return rgb*(1-weight[:,:,None])+np.array(color,F32)*weight[:,:,None]

def flat(color, n):
    return np.ones((n,n,3),F32)*np.array(color,F32)

# Pressed steel can in faded red enamel: chipped down to grey tinplate with rust in the chips,
# dark glossy oil runs from the neck, coal dust over everything. U wraps once round the can, V is height / circumference.
N=1024
fine=noise(260,260,11,N)
chips=np.clip((fbm(12,12,N)-.69)*7,0,1)
rust=np.clip((fbm(20,13,N)-.5)*3,0,1)*chips
fade=np.clip((fbm(3,14,N)-.4)*2,0,1)
u=np.arange(N,dtype=F32)[None,:]/N; v=np.arange(N,dtype=F32)[:,None]/N
runs=np.zeros((N,N),F32)
rng=np.random.default_rng(15)
for _ in range(14):
    c=rng.random();w=.004+.008*rng.random();end=.05+.22*rng.random()
    du=np.minimum(np.abs(u-c),1-np.abs(u-c))
    runs=np.maximum(runs,np.exp(-(du/w)**2)*np.clip((v-end)/.03,0,1)*(v<.36))
runs=np.clip(runs*(.7+.6*noise(40,40,16,N)),0,1)
rgb=flat((.36,.065,.045),N)*(.88+.16*fine)[:,:,None]
rgb=blend(rgb,(.46,.19,.14),fade*.45)
bare=blend(flat((.44,.43,.41),N),(.36,.20,.10),rust)
rgb=rgb*(1-chips[:,:,None])+bare*chips[:,:,None]
rgb=blend(rgb,(.10,.07,.04),runs*.75)
rgb=blend(rgb,(.40,.36,.31),np.clip((fbm(2,17,N)-.5)*2,0,1)*.35)
rough=np.clip(.55+.12*fine+.15*fade+.1*rust-.35*runs,0,1)
metal=chips*(1-rust)*.85
paint=full_material('OilCan_RedPaint','Paint',rgb,rough,metal,chips*.6+fine*.1+rust*.3,4)

# Tarnished brass for the collar, pump, thumb lever and spout, grimy with old oil.
N=512
fine=noise(120,120,21,N)
grime=np.clip((fbm(5,22,N)-.42)*2.2,0,1)
rgb=flat((.60,.46,.22),N)*(.85+.2*fine)[:,:,None]
rgb=blend(rgb,(.36,.29,.16),np.clip((fbm(3,23,N)-.4)*2,0,1)*.6)
rgb=blend(rgb,(.12,.09,.05),grime*.7)
rough=np.clip(.35+.15*fine+.25*grime,0,1)
metal=np.clip(.95-.4*grime,0,1)
brass=full_material('OilCan_Brass','Brass',rgb,rough,metal,fine*.2+grime*.3,3)

class Part:
    def __init__(self, name, mats):
        self.name=name; self.mats=mats; self.bm=bmesh.new()

def tag(bm, verts, mi):
    for f in set(f for v in verts for f in v.link_faces):
        f.material_index=mi

def revolve(part, profile, seg, mi):
    """Closed surface of revolution about Z from a profile that starts and ends on the axis (r=0)."""
    bm=part.bm
    bottom=bm.verts.new((0,0,profile[0][1]));top=bm.verts.new((0,0,profile[-1][1]))
    rings=[[bm.verts.new((r*math.cos(math.tau*j/seg),r*math.sin(math.tau*j/seg),z)) for j in range(seg)] for r,z in profile[1:-1]]
    for j in range(seg):
        k=(j+1)%seg
        bm.faces.new((bottom,rings[0][k],rings[0][j]))
        bm.faces.new((top,rings[-1][j],rings[-1][k]))
        for a,b in zip(rings,rings[1:]):
            bm.faces.new((a[j],a[k],b[k],b[j]))
    verts=[bottom,top]+[v for ring in rings for v in ring]
    tag(bm,verts,mi)
    return verts

def cylinder(part, a, b, r, mi, seg=24, r2=None):
    a=Vector(a); b=Vector(b); axis=b-a
    rot=axis.normalized().to_track_quat('Z','Y').to_matrix().to_4x4()
    ret=bmesh.ops.create_cone(part.bm,cap_ends=True,cap_tris=False,segments=seg,radius1=r,radius2=r if r2 is None else r2,
                              depth=axis.length,matrix=Matrix.Translation((a+b)/2)@rot)
    tag(part.bm,ret['verts'],mi)

def sweep(part, points, section, mi, samples=8):
    """Sweep a closed 2D section (list of (side, normal) offsets, or a radius per point for round tubes) along a smooth path."""
    pts=[Vector(p) for p in points];path=[]
    ext=[pts[0]*2-pts[1]]+pts+[pts[-1]*2-pts[-2]]
    for i in range(1,len(ext)-2):
        p0,p1,p2,p3=ext[i-1],ext[i],ext[i+1],ext[i+2]
        for k in range(samples):
            t=k/samples
            path.append(.5*((2*p1)+(-p0+p2)*t+(2*p0-5*p1+4*p2-p3)*t*t+(-p0+3*p1-3*p2+p3)*t*t*t))
    path.append(pts[-1])
    tangents=[(path[min(i+1,len(path)-1)]-path[max(i-1,0)]).normalized() for i in range(len(path))]
    bm=part.bm;rings=[];side=Vector((0,1,0))
    for i,(c,t) in enumerate(zip(path,tangents)):
        n=side.cross(t).normalized();s=t.cross(n)
        shape=section(i/(len(path)-1))
        rings.append([bm.verts.new(c+s*a+n*b) for a,b in shape])
    count=len(rings[0])
    for a,b in zip(rings,rings[1:]):
        for j in range(count):
            bm.faces.new((a[j],a[(j+1)%count],b[(j+1)%count],b[j]))
    bm.faces.new(list(reversed(rings[0])));bm.faces.new(rings[-1])
    tag(bm,[v for rg in rings for v in rg],mi)

def round_section(r0, r1, ring=14):
    return lambda t:[((r0+(r1-r0)*t)*math.cos(math.tau*j/ring),(r0+(r1-r0)*t)*math.sin(math.tau*j/ring)) for j in range(ring)]

def flat_section(width, thick):
    return lambda t:[(-width/2,-thick/2),(width/2,-thick/2),(width/2,thick/2),(-width/2,thick/2)]

# Layout in metres, Blender Z up, can standing on the origin, spout leaning toward +X, thumb lever toward -X.
PAINT,BRASS=0,1
can=Part('Can',[paint,brass])
profile=[(0,.005),(.044,.0035),(.052,.0012),(.0565,0),(.0588,.0028),(.0588,.0058),(.0562,.009),(.0555,.012),
         (.0548,.034),(.0544,.056),(.0558,.0595),(.0558,.0625),(.0544,.066),(.052,.072),(.046,.080),(.037,.0885),
         (.028,.0955),(.0205,.1005),(.0185,.104),(.0185,.107),(0,.107)]
# Rings every 3 mm or closer on the side wall and shoulder, so the dents below have geometry to show in.
dense=[profile[0]]
for (r0,z0),(r1,z1) in zip(profile,profile[1:]):
    steps=max(1,int(math.hypot(r1-r0,z1-z0)/.003)) if r0>0 and r1>0 else 1
    dense+=[(r0+(r1-r0)*k/steps,z0+(z1-z0)*k/steps) for k in range(1,steps+1)]
body=revolve(can,dense,64,PAINT)

# Knocks from decades of being kicked about: a deep dent in the side, one on the shoulder, one in the bottom bead.
for phi0,z0,depth,sigma in [(math.radians(205),.034,.009,.013),(math.radians(-55),.075,.004,.009),(math.radians(125),.005,.003,.006)]:
    for v in body:
        r=math.hypot(v.co.x,v.co.y)
        if r<1e-6: continue
        phi=math.atan2(v.co.y,v.co.x);d=(phi-phi0+math.pi)%math.tau-math.pi
        dist2=(r*d)**2+(v.co.z-z0)**2
        k=depth*math.exp(-dist2/(2*sigma*sigma))
        v.co.x-=v.co.x/r*k;v.co.y-=v.co.y/r*k

cylinder(can,(0,0,.1),(0,0,.113),.022,BRASS,32)                         # screw collar
cylinder(can,(0,0,.113),(0,0,.131),.0125,BRASS,24)                      # pump barrel
cylinder(can,(0,0,.131),(0,0,.136),.0145,BRASS,24)                      # pump cap
cylinder(can,(-.004,-.012,.139),(-.004,.012,.139),.0035,BRASS,12)       # lever pivot pin
sweep(can,[(-.002,0,.139),(-.022,0,.143),(-.042,0,.137),(-.055,0,.123),(-.06,0,.108)],flat_section(.011,.0028),BRASS)
cylinder(can,(-.064,0,.104),(-.057,0,.111),.009,BRASS,20)               # thumb pad
SPOUT0=Vector((.012,0,.108))
spout_dir=Vector((math.cos(math.radians(38)),0,math.sin(math.radians(38))))
tip=SPOUT0+spout_dir*.15
bend=tip+Vector((.022,0,-.006))
cylinder(can,SPOUT0-spout_dir*.004,SPOUT0+spout_dir*.012,.0075,BRASS,6)  # spout nut
sweep(can,[SPOUT0,SPOUT0+spout_dir*.05,SPOUT0+spout_dir*.1,tip,bend],round_section(.0046,.0019),BRASS)

bmesh.ops.recalc_face_normals(can.bm,faces=list(can.bm.faces))
me=bpy.data.meshes.new('OilCan_Mesh');can.bm.to_mesh(me);can.bm.free()
me.materials.append(paint);me.materials.append(brass)
ob=bpy.data.objects.new('OilCan',me);asset.objects.link(ob)

# Paint wraps once round the can; brass parts are box projected at a 5 cm tile.
CIRC=math.tau*.056
uv=me.uv_layers.new(name='UVMap')
for poly in me.polygons:
    if poly.material_index==PAINT:
        cx=sum(me.vertices[me.loops[li].vertex_index].co.x for li in poly.loop_indices)
        cy=sum(me.vertices[me.loops[li].vertex_index].co.y for li in poly.loop_indices)
        base=math.atan2(cy,cx)
        for li in poly.loop_indices:
            co=me.vertices[me.loops[li].vertex_index].co
            a=math.atan2(co.y,co.x) if math.hypot(co.x,co.y)>1e-6 else base
            a=base+((a-base+math.pi)%math.tau-math.pi)   # keep a face on one side of the seam
            uv.data[li].uv=(a/math.tau+.5,co.z/CIRC)
    else:
        n=poly.normal;ax=max(range(3),key=lambda i:abs(n[i]))
        for li in poly.loop_indices:
            co=me.vertices[me.loops[li].vertex_index].co
            p={0:(co.y,co.z),1:(co.x,co.z),2:(co.x,co.y)}[ax]
            uv.data[li].uv=(p[0]/.05,p[1]/.05)

bm=bmesh.new();bm.from_mesh(me);bmesh.ops.triangulate(bm,faces=list(bm.faces));bm.to_mesh(me);bm.free()
me.update()
bpy.context.view_layer.objects.active=ob;ob.select_set(True)
bpy.ops.object.shade_smooth_by_angle(angle=math.radians(40))

def link(o, col):
    for c in list(o.users_collection):c.objects.unlink(o)
    col.objects.link(o)
board,_=material('Studio_DustyConcrete',(.30,.28,.25),.9)
bpy.ops.mesh.primitive_plane_add(size=3,location=(0,0,0))
floor=bpy.context.object;floor.name='StudioSurface';link(floor,studio);floor.data.materials.append(board)
world=bpy.data.worlds.new('SoftStudio');world.use_nodes=True;scene.world=world
bg=next(n for n in world.node_tree.nodes if n.type=='BACKGROUND')
bg.inputs['Color'].default_value=(.55,.6,.66,1);bg.inputs['Strength'].default_value=.3
for name,loc,energy,size in [('Key',(-.5,-.65,.7),40,.5),('Fill',(.65,-.3,.35),9,.4),('Rim',(.1,.65,.45),18,.3)]:
    d=bpy.data.lights.new(name,'AREA');d.energy=energy;d.shape='DISK';d.size=size
    o=bpy.data.objects.new(name,d);studio.objects.link(o);o.location=loc
    o.rotation_euler=(Vector((0,0,.07))-o.location).to_track_quat('-Z','Y').to_euler()
camdata=bpy.data.cameras.new('PreviewCamera');cam=bpy.data.objects.new('PreviewCamera',camdata);studio.objects.link(cam);scene.camera=cam
camdata.type='ORTHO';camdata.clip_start=.001
def aim(location,target,scale):
    cam.location=location;cam.rotation_euler=(Vector(target)-Vector(location)).to_track_quat('-Z','Y').to_euler();camdata.ortho_scale=scale
scene.render.engine='CYCLES'
try:
    prefs=bpy.context.preferences.addons['cycles'].preferences;prefs.compute_device_type='OPTIX';prefs.get_devices()
    for d in prefs.devices:d.use=d.type=='OPTIX'
    scene.cycles.device='GPU'
except TypeError:
    scene.cycles.device='CPU'
scene.cycles.samples=128;scene.cycles.use_denoising=True
scene.render.resolution_x=1200;scene.render.resolution_y=1000;scene.render.resolution_percentage=100
scene.render.image_settings.file_format='PNG'

bpy.context.view_layer.update()
bounds=[ob.matrix_world@Vector(co) for co in ob.bound_box]
me.calc_loop_triangles();bm=bmesh.new();bm.from_mesh(me)
report={'asset':'OilCan','blender_version':bpy.app.version_string,
        'dimensions_xyz_m':[max(v[i] for v in bounds)-min(v[i] for v in bounds) for i in range(3)],
        'min_xyz_m':[min(v[i] for v in bounds) for i in range(3)],'triangles':len(me.loop_triangles),
        'nonmanifold_edges':sum(not e.is_manifold for e in bm.edges),'zero_area_faces':sum(f.calc_area()<1e-14 for f in bm.faces),
        'materials':[m.name for m in me.materials],'unity_verified':False,'method':'Independent background Blender process'}
bm.free()
assert report['nonmanifold_edges']==0 and report['zero_area_faces']==0,report
bpy.ops.object.select_all(action='DESELECT');ob.select_set(True);bpy.context.view_layer.objects.active=ob
bpy.ops.export_scene.fbx(filepath=str(ROOT/'Exports/OilCan.fbx'),use_selection=True,object_types={'MESH'},axis_forward='-Z',axis_up='Y',
                         bake_space_transform=True,use_tspace=True,mesh_smooth_type='FACE',bake_anim=False,path_mode='COPY',embed_textures=True)
bpy.ops.export_scene.gltf(filepath=str(ROOT/'Exports/OilCan.glb'),export_format='GLB',use_selection=True,export_apply=True,export_yup=True,export_normals=True,export_tangents=True)
for im in bpy.data.images:
    if im.source=='FILE':im.pack()
scene['asset_notes']='Thumb-pump oiler: dented faded red pressed-steel can with oil runs, tarnished brass collar, pump, thumb lever and spout.'
bpy.ops.wm.save_as_mainfile(filepath=str(ROOT/'Blender/OilCan.blend'),compress=True)
(ROOT/'verification.json').write_text(json.dumps(report,indent=2),encoding='utf-8')
print('ASSET_SAVED',json.dumps(report),flush=True)
aim((.32,-.42,.3),(.02,0,.07),.32)
scene.render.filepath=str(ROOT/'Previews/OilCan_Overall.png');bpy.ops.render.render(write_still=True)
aim((-.42,-.30,.2),(.0,0,.06),.32)
scene.render.filepath=str(ROOT/'Previews/OilCan_DentSide.png');bpy.ops.render.render(write_still=True)
# Square icon with transparent background for the Backpack thumbnail.
floor.is_shadow_catcher=True;scene.render.film_transparent=True
scene.render.resolution_x=scene.render.resolution_y=512
aim((.12,-.5,.32),(.035,0,.075),.27)
scene.render.filepath=str(ROOT/'Previews/OilCan_Icon.png');bpy.ops.render.render(write_still=True)
print('BUILD_COMPLETE',flush=True)

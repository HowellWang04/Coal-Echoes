"""Build the foothill station's rusted cableway drive in an isolated background Blender:
an electric motor, the coupling drum that turns once the motor is oiled, and a reduction gearbox on a steel skid.
Run: blender.exe --background --factory-startup --python-exit-code 1 --python build_drivemotor.py"""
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
scene.name = 'DriveMotor_Authoring'
scene.unit_settings.system = 'METRIC'
scene.unit_settings.scale_length = 1
asset = bpy.data.collections.new('DriveMotor')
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

# Painted cast iron: grey-green machine enamel gone chalky, rust bleeding through,
# chipped edges down to dark iron, and decades of coal dust settled on top. One tile per metre.
N=2048
cloud=fbm(3,11,N); fine=noise(320,320,12,N); mid=fbm(16,13,N)
chips=np.clip((fbm(10,14,N)-.7)*7,0,1)
bloom=np.clip((fbm(6,16,N)-.56)*3,0,1)
dust=np.clip((fbm(2,17,N)-.45)*2,0,1)
rgb=flat((.23,.29,.25),N)*(.88+.14*fine+.12*(mid-.5))[:,:,None]
rgb=blend(rgb,(.35,.39,.34),np.clip((cloud-.45)*2,0,1)*.6)
rgb=blend(rgb,(.36,.21,.11),bloom*.6)
bare=blend(flat((.17,.15,.13),N),(.33,.18,.09),np.clip(bloom+.5,0,1))
rgb=rgb*(1-chips[:,:,None])+bare*chips[:,:,None]
rgb=blend(rgb,(.42,.38,.32),dust*.35)
rough=np.clip(.66+.12*fine+.1*bloom+.12*chips+.08*dust,0,1)
metal=chips*(.55-.45*np.clip(bloom+.5,0,1))
paint=full_material('Motor_GreyGreenPaint','Paint',rgb,rough,metal,chips*.7+fine*.12+bloom*.25,5)

# Bare steel: shafts, bolts, skid and the coupling drum, rusted brown with pitting. One tile per half metre.
N=1024
fine=noise(200,200,22,N); pits=noise(120,120,23,N)
rust=np.clip((fbm(4,21,N)-.42)*2.5,0,1)
pitting=np.clip((pits-.7)*5,0,1)*rust
rgb=flat((.15,.14,.13),N)*(.8+.3*fine)[:,:,None]
rgb=blend(rgb,(.33,.18,.09),rust*.85)
rgb=blend(rgb,(.22,.11,.05),pitting)
rough=np.clip(.58+.12*fine+.25*rust,0,1)
metal=np.clip(.82-.7*rust,0,1)
steel=full_material('Motor_RustySteel','Steel',rgb,rough,metal,fine*.3+rust*.4+pitting*.6,6)

# Faded safety yellow on the coupling drum's rim, so the eye catches it turning, and the oil point mark.
N=512
fine=noise(100,100,31,N); chips=np.clip((fbm(8,32,N)-.68)*7,0,1)
rgb=flat((.55,.44,.15),N)*(.88+.15*fine)[:,:,None]
rgb=blend(rgb,(.45,.40,.30),np.clip((fbm(2,34,N)-.45)*2,0,1)*.6)
rgb=rgb*(1-chips[:,:,None])+flat((.30,.17,.08),N)*chips[:,:,None]
rough=np.clip(.62+.1*fine+.2*chips,0,1)
yellow=full_material('Motor_SafetyYellow','Yellow',rgb,rough,chips*.3,chips*.6+fine*.1,4)

# Old rubber cable sheath and the gearbox sight glass, dried and dusty.
cloud=fbm(3,41,N); fine=noise(150,150,42,N)
rgb=flat((.065,.063,.058),N)*(.85+.3*fine)[:,:,None]
rgb=blend(rgb,(.36,.32,.27),np.clip(cloud-.45,0,1)*.9)
rough=np.clip(.82+.1*fine,0,1)
rubber=full_material('Motor_Rubber','Rubber',rgb,rough,np.zeros_like(rough),fine*.3+cloud*.2,3)

TILE={'Motor_GreyGreenPaint':1.0,'Motor_RustySteel':.5,'Motor_SafetyYellow':.5,'Motor_Rubber':.5}

class Part:
    def __init__(self, name, mats, origin=(0,0,0)):
        self.name=name; self.mats=mats; self.bm=bmesh.new(); self.origin=Vector(origin)

def finish(bm, verts, mi, bevel):
    verts=list(verts)
    for f in set(f for v in verts for f in v.link_faces):
        f.material_index=mi
    if bevel:
        edges=[e for e in set(e for v in verts for e in v.link_edges)
               if len(e.link_faces)==2 and e.calc_face_angle(0)>math.radians(30)]
        if edges:
            bmesh.ops.bevel(bm,geom=edges,offset=bevel,segments=2,profile=.5,affect='EDGES',clamp_overlap=True)

def cylinder(part, a, b, r, mi, seg=32, bevel=0, r2=None):
    a=Vector(a); b=Vector(b); axis=b-a
    rot=axis.normalized().to_track_quat('Z','Y').to_matrix().to_4x4()
    ret=bmesh.ops.create_cone(part.bm,cap_ends=True,cap_tris=False,segments=seg,radius1=r,radius2=r if r2 is None else r2,
                              depth=axis.length,matrix=Matrix.Translation((a+b)/2)@rot)
    finish(part.bm,ret['verts'],mi,bevel)

def box(part, center, size, mi, bevel=0, rot=None):
    m=Matrix.Translation(center)@(rot or Matrix.Identity(4))@Matrix.Diagonal((*size,1))
    ret=bmesh.ops.create_cube(part.bm,size=1,matrix=m)
    finish(part.bm,ret['verts'],mi,bevel)

def hex_bolt(part, base, axis, mi, size=.012, height=.009):
    """Hex head with a short stud end, standing on base and pointing along axis."""
    axis=Vector(axis).normalized(); base=Vector(base)
    cylinder(part,base,base+axis*height,size,mi,seg=6,bevel=.0012)
    cylinder(part,base+axis*height,base+axis*(height+size*.6),size*.45,mi,seg=12)

def arc_band(part, x0, x1, r0, r1, a0, a1, cy, cz, mi, steps=10):
    """Closed curved strip around the X axis, for paint stripes on a round rim."""
    bm=part.bm;grid=[]
    for i in range(steps+1):
        a=a0+(a1-a0)*i/steps;ring=[]
        for x in (x0,x1):
            for r in (r0,r1):
                ring.append(bm.verts.new((x,cy+r*math.cos(a),cz+r*math.sin(a))))
        grid.append(ring)
    # ring order: (x0,r0),(x0,r1),(x1,r0),(x1,r1)
    for i in range(steps):
        p,q=grid[i],grid[i+1]
        bm.faces.new((p[1],p[3],q[3],q[1]))  # outer
        bm.faces.new((p[0],q[0],q[2],p[2]))  # inner
        bm.faces.new((p[0],p[1],q[1],q[0]))  # x0 side
        bm.faces.new((p[2],q[2],q[3],p[3]))  # x1 side
    bm.faces.new((grid[0][0],grid[0][2],grid[0][3],grid[0][1]))
    bm.faces.new((grid[-1][0],grid[-1][1],grid[-1][3],grid[-1][2]))
    finish(bm,[v for ring in grid for v in ring],mi,0)

def pipe(part, points, r, mi, ring=16, samples=10):
    """Round tube through the points (Catmull-Rom), capped at both ends, normals parallel transported."""
    pts=[Vector(p) for p in points];path=[]
    ext=[pts[0]*2-pts[1]]+pts+[pts[-1]*2-pts[-2]]
    for i in range(1,len(ext)-2):
        p0,p1,p2,p3=ext[i-1],ext[i],ext[i+1],ext[i+2]
        for k in range(samples):
            t=k/samples
            path.append(.5*((2*p1)+(-p0+p2)*t+(2*p0-5*p1+4*p2-p3)*t*t+(-p0+3*p1-3*p2+p3)*t*t*t))
    path.append(pts[-1])
    tangents=[(path[min(i+1,len(path)-1)]-path[max(i-1,0)]).normalized() for i in range(len(path))]
    normal=tangents[0].orthogonal().normalized();bm=part.bm;rings=[]
    for c,t in zip(path,tangents):
        normal=(normal-t*normal.dot(t)).normalized();side=t.cross(normal)
        rings.append([bm.verts.new(c+(normal*math.cos(math.tau*j/ring)+side*math.sin(math.tau*j/ring))*r) for j in range(ring)])
    for a,b in zip(rings,rings[1:]):
        for j in range(ring):
            bm.faces.new((a[j],a[(j+1)%ring],b[(j+1)%ring],b[j]))
    bm.faces.new(list(reversed(rings[0])));bm.faces.new(rings[-1])
    finish(bm,[v for rg in rings for v in rg],mi,0)

# Layout in metres, Blender Z up. The shaft runs along X: fan cowl at -X, gearbox at +X, output shaft at the +X end.
# -Y is the front that faces the room (nameplate, filler cap, sight glass); the cable runs off the +Y side toward the wall.
PAINT,STEEL,YELLOW,RUBBER=0,1,2,3
SKID_TOP=.132
AZ=SKID_TOP+.235
MOTOR_R=.20

skid=Part('Skid',[steel])
for side in (-1,1):
    y=side*.24
    box(skid,(-.025,y+side*.026,.06),(1.85,.008,.12),0,.002)          # channel web on the outside
    for z in (.004,.116):
        box(skid,(-.025,y,z),(1.85,.06,.008),0,.002)                  # top and bottom flanges
    for x in (-.88,.83):
        hex_bolt(skid,(x,y,.12),(0,0,1),0,.014,.01)
for x in (-.82,-.02,.76):
    box(skid,(x,0,.06),(.06,.42,.1),0,.003)
box(skid,(-.55,0,SKID_TOP-.006),(.56,.54,.012),0,.002)                # motor bed plate
box(skid,(.36,0,SKID_TOP-.006),(.70,.54,.012),0,.002)                 # gearbox bed plate

motor=Part('Motor',[paint,steel,yellow,rubber])
cylinder(motor,(-.78,0,AZ),(-.32,0,AZ),MOTOR_R,PAINT,48,.006)
for k in range(20):
    a=math.radians(k*18)
    if abs(math.degrees(a)-270)<35: continue                            # the feet are cast where the fins would be
    m=Matrix.Translation((0,0,AZ))@Matrix.Rotation(a-math.pi/2,4,'X')@Matrix.Translation((0,0,MOTOR_R+.014))
    box(motor,(-.55,0,0),(.42,.008,.03),PAINT,.002,m)
cylinder(motor,(-.335,0,AZ),(-.27,0,AZ),.185,PAINT,48,.006)           # drive end bell
cylinder(motor,(-.27,0,AZ),(-.245,0,AZ),.08,PAINT,32,.004)            # bearing cap
cylinder(motor,(-.815,0,AZ),(-.765,0,AZ),.185,PAINT,48,.006)          # fan end bell
cylinder(motor,(-.905,0,AZ),(-.81,0,AZ),.196,PAINT,48,.008)           # fan cowl
for r in (.165,.125,.085,.045):
    cylinder(motor,(-.91,0,AZ),(-.903,0,AZ),r,STEEL,40)                 # cowl grille rings
for x in (-.70,-.40):
    box(motor,(x,0,SKID_TOP+.018),(.09,.46,.036),PAINT,.004)            # cast feet
    for y in (-.15,.15):
        box(motor,(x,y,SKID_TOP+.09),(.07,.05,.12),PAINT,.004)
        hex_bolt(motor,(x,y+math.copysign(.055,y),SKID_TOP+.036),(0,0,1),STEEL,.012,.008)
box(motor,(-.55,0,AZ+.245),(.18,.16,.11),PAINT,.008)                 # terminal box
box(motor,(-.55,0,AZ+.305),(.19,.17,.014),PAINT,.004)                # its lid
for x in (-.625,-.475):
    for y in (-.07,.07):
        hex_bolt(motor,(x,y,AZ+.312),(0,0,1),STEEL,.007,.005)
cylinder(motor,(-.55,.08,AZ+.235),(-.55,.115,AZ+.235),.022,STEEL,16,.002)   # cable gland
box(motor,(-.55,-.232,AZ+.02),(.12,.006,.07),STEEL,.001)             # nameplate on the fin tips
for x in (-.295,-.79):
    cylinder(motor,(x,0,AZ+.18),(x,0,AZ+.205),.01,STEEL,12)            # grease cups on the bearings
    cylinder(motor,(x,0,AZ+.205),(x,0,AZ+.222),.014,STEEL,6,.001)
pipe(motor,[(-.55,.115,AZ+.235),(-.55,.20,AZ+.24),(-.55,.30,AZ+.12),(-.56,.32,SKID_TOP+.06),
            (-.66,.33,.05),(-.92,.34,.016),(-1.02,.34,.014)],.014,RUBBER)

ROTOR_X=-.09
rotor=Part('Rotor',[steel,yellow],(ROTOR_X,0,AZ))
cylinder(rotor,(-.245,0,AZ),(-.15,0,AZ),.03,0,24)                      # motor shaft
cylinder(rotor,(-.15,0,AZ),(-.03,0,AZ),.15,0,48,.006)                  # coupling drum
cylinder(rotor,(-.16,0,AZ),(-.145,0,AZ),.06,0,32,.003)                 # hub
for k in range(6):
    a=math.tau*k/6
    hex_bolt(rotor,(-.15,.1*math.cos(a),AZ+.1*math.sin(a)),(-1,0,0),0,.011,.007)
arc_band(rotor,-.147,-.033,.149,.1535,math.radians(-20),math.radians(25),0,AZ,1)
arc_band(rotor,-.147,-.033,.149,.1535,math.radians(160),math.radians(205),0,AZ,1)
cylinder(rotor,(-.03,0,AZ),(.03,0,AZ),.035,0,24)                       # gearbox input shaft

gear=Part('Gearbox',[paint,steel,yellow,rubber])
GB_TOP=SKID_TOP+.52
box(gear,(.34,0,(SKID_TOP+GB_TOP)/2),(.56,.42,.52),PAINT,.02)
box(gear,(.34,0,.415),(.60,.46,.025),PAINT,.004)                       # split flange
for x in (.10,.22,.34,.46,.58):
    for y in (-.215,.215):
        hex_bolt(gear,(x,y,.4275),(0,0,1),STEEL,.011,.008)
box(gear,(.34,0,SKID_TOP+.0125),(.60,.48,.025),PAINT,.004)             # mounting flange
for x in (.08,.60):
    for y in (-.215,.215):
        hex_bolt(gear,(x,y,SKID_TOP+.025),(0,0,1),STEEL,.012,.008)
for x in (.16,.34,.52):
    for y in (-.215,.215):
        box(gear,(x,y,SKID_TOP+.15),(.012,.03,.22),PAINT,.003)          # side ribs under the flange
cylinder(gear,(.0,0,AZ),(.062,0,AZ),.075,PAINT,40,.005)                # input bearing housing
OUT_Z=SKID_TOP+.16
cylinder(gear,(.62,0,OUT_Z),(.67,0,OUT_Z),.09,PAINT,40,.005)           # output bearing housing
cylinder(gear,(.67,0,OUT_Z),(.80,0,OUT_Z),.045,STEEL,24)               # output shaft
cylinder(gear,(.77,0,OUT_Z),(.80,0,OUT_Z),.10,STEEL,40,.004)           # output flange
for k in range(6):
    a=math.tau*k/6+.3
    hex_bolt(gear,(.80,.072*math.cos(a),OUT_Z+.072*math.sin(a)),(1,0,0),STEEL,.009,.006)
box(gear,(.21,0,GB_TOP+.006),(.18,.24,.012),PAINT,.003)                # inspection cover
for x in (.14,.28):
    for y in (-.1,.1):
        hex_bolt(gear,(x,y,GB_TOP+.012),(0,0,1),STEEL,.007,.005)
FILLER=Vector((.44,-.09,GB_TOP))
cylinder(gear,FILLER,FILLER+Vector((0,0,.03)),.028,PAINT,24,.002)      # filler neck
cylinder(gear,FILLER+Vector((0,0,.03)),FILLER+Vector((0,0,.052)),.036,STEEL,6,.002)   # hex filler cap
cylinder(gear,FILLER+Vector((0,0,.052)),FILLER+Vector((0,0,.075)),.008,STEEL,12)      # breather
cylinder(gear,FILLER+Vector((0,0,.075)),FILLER+Vector((0,0,.083)),.016,STEEL,16,.002)
cylinder(gear,FILLER,FILLER+Vector((0,0,.0015)),.055,YELLOW,32)        # worn yellow disc marking the oil point
cylinder(gear,(.30,-.21,.30),(.30,-.226,.30),.032,STEEL,24,.002)       # sight glass rim
cylinder(gear,(.30,-.226,.30),(.30,-.229,.30),.021,RUBBER,24)
cylinder(gear,(.56,-.21,SKID_TOP+.07),(.56,-.225,SKID_TOP+.07),.014,STEEL,6,.001)  # drain plug

parts=[skid,motor,rotor,gear]
objects=[]
for p in parts:
    bmesh.ops.recalc_face_normals(p.bm,faces=list(p.bm.faces))
    me=bpy.data.meshes.new(p.name+'_Mesh');p.bm.to_mesh(me);p.bm.free()
    me.transform(Matrix.Translation(-p.origin))
    for m in p.mats:me.materials.append(m)
    ob=bpy.data.objects.new(p.name,me);ob.location=p.origin;asset.objects.link(ob);objects.append(ob)

# Box-projected UVs at each material's tile size, so the noise textures repeat at a fixed density.
for ob in objects:
    me=ob.data;uv=me.uv_layers.new(name='UVMap')
    for poly in me.polygons:
        tile=TILE[me.materials[poly.material_index].name];n=poly.normal;ax=max(range(3),key=lambda i:abs(n[i]))
        for li in poly.loop_indices:
            co=ob.matrix_world@me.vertices[me.loops[li].vertex_index].co
            u,v={0:(co.y,co.z),1:(co.x,co.z),2:(co.x,co.y)}[ax]
            uv.data[li].uv=(u/tile,v/tile)

# Bottom centre of the skid at the origin.
bpy.context.view_layer.update()
coords=[ob.matrix_world@v.co for ob in objects for v in ob.data.vertices]
offset=Vector(((max(c.x for c in coords)+min(c.x for c in coords))/2,0,0))
for ob in objects:
    ob.location-=offset
    bm=bmesh.new();bm.from_mesh(ob.data);bmesh.ops.triangulate(bm,faces=list(bm.faces));bm.to_mesh(ob.data);bm.free()
    ob.data.update()
    bpy.context.view_layer.objects.active=ob
    for o in objects:o.select_set(o==ob)
    bpy.ops.object.shade_smooth_by_angle(angle=math.radians(40))

def link(ob, col):
    for c in list(ob.users_collection):c.objects.unlink(ob)
    col.objects.link(ob)
board,_=material('Studio_DustyConcrete',(.30,.28,.25),.9)
bpy.ops.mesh.primitive_plane_add(size=12,location=(0,0,0))
floor=bpy.context.object;floor.name='StudioSurface';link(floor,studio);floor.data.materials.append(board)
world=bpy.data.worlds.new('SoftStudio');world.use_nodes=True;scene.world=world
bg=next(n for n in world.node_tree.nodes if n.type=='BACKGROUND')
bg.inputs['Color'].default_value=(.55,.6,.66,1);bg.inputs['Strength'].default_value=.3
for name,loc,energy,size in [('Key',(-2.0,-2.6,2.6),420,1.8),('Fill',(2.6,-1.2,1.4),90,1.5),('Rim',(.4,2.6,1.8),160,1.2)]:
    d=bpy.data.lights.new(name,'AREA');d.energy=energy;d.shape='DISK';d.size=size
    ob=bpy.data.objects.new(name,d);studio.objects.link(ob);ob.location=loc
    ob.rotation_euler=(Vector((0,0,.35))-ob.location).to_track_quat('-Z','Y').to_euler()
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
scene.cycles.samples=96;scene.cycles.use_denoising=True
scene.render.resolution_x=1400;scene.render.resolution_y=1000;scene.render.resolution_percentage=100
scene.render.image_settings.file_format='PNG'

def inspect(objects):
    bpy.context.view_layer.update()
    bounds=[ob.matrix_world@Vector(co) for ob in objects for co in ob.bound_box]
    result={'mesh_count':len(objects),'dimensions_xyz_m':[max(v[i] for v in bounds)-min(v[i] for v in bounds) for i in range(3)],
            'min_xyz_m':[min(v[i] for v in bounds) for i in range(3)],'max_xyz_m':[max(v[i] for v in bounds) for i in range(3)],'objects':[]}
    for ob in objects:
        ob.data.calc_loop_triangles();bm=bmesh.new();bm.from_mesh(ob.data)
        result['objects'].append({'name':ob.name,'location':list(ob.location),'triangles':len(ob.data.loop_triangles),
                                  'nonmanifold_edges':sum(not e.is_manifold for e in bm.edges),
                                  'zero_area_faces':sum(f.calc_area()<1e-14 for f in bm.faces),'uv_layers':len(ob.data.uv_layers),
                                  'materials':[m.name for m in ob.data.materials]})
        bm.free()
    result['triangles']=sum(o['triangles'] for o in result['objects'])
    return result

filler_world=FILLER-offset+Vector((0,0,.083))
report={'asset':'DriveMotor','blender_version':bpy.app.version_string,'source':inspect(objects),
        'rotor_axis':'Blender X through the Rotor object origin','filler_top_m':list(filler_world),
        'unity_verified':False,'method':'Independent background Blender process'}
assert all(o['nonmanifold_edges']==0 and o['zero_area_faces']==0 and o['uv_layers'] for o in report['source']['objects']),report['source']
bpy.ops.object.select_all(action='DESELECT')
for ob in objects:ob.select_set(True)
bpy.context.view_layer.objects.active=objects[0]
# Apply Transform bakes the axis change into the objects, so in Unity the Rotor child has no leftover rotation
# and turns about one of its own local axes.
bpy.ops.export_scene.fbx(filepath=str(ROOT/'Exports/DriveMotor.fbx'),use_selection=True,object_types={'MESH'},axis_forward='-Z',axis_up='Y',
                         bake_space_transform=True,use_tspace=True,mesh_smooth_type='FACE',bake_anim=False,path_mode='COPY',embed_textures=True)
bpy.ops.export_scene.gltf(filepath=str(ROOT/'Exports/DriveMotor.glb'),export_format='GLB',use_selection=True,export_apply=True,export_yup=True,export_normals=True,export_tangents=True)
for im in bpy.data.images:
    if im.source=='FILE':im.pack()
scene['asset_notes']='Rusted cableway drive: finned grey-green motor, coupling drum with yellow stripes (the turning part), reduction gearbox with the oil filler on top, steel skid.'
bpy.ops.wm.save_as_mainfile(filepath=str(ROOT/'Blender/DriveMotor.blend'),compress=True)
(ROOT/'verification.json').write_text(json.dumps(report,indent=2),encoding='utf-8')
print('ASSET_SAVED',json.dumps(report),flush=True)
aim((1.6,-2.4,1.7),(0,0,.32),2.3)
scene.render.filepath=str(ROOT/'Previews/DriveMotor_Overall.png');bpy.ops.render.render(write_still=True)
aim((0,-3,.4),(0,0,.4),2.1)
scene.render.filepath=str(ROOT/'Previews/DriveMotor_Front.png');bpy.ops.render.render(write_still=True)
detail=Vector((.15-offset.x,0,.5))
aim(detail+Vector((.55,-.9,.75)),detail,.75)
scene.render.filepath=str(ROOT/'Previews/DriveMotor_FillerAndDrum.png');bpy.ops.render.render(write_still=True)
print('BUILD_COMPLETE',flush=True)

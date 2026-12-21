"""Review staging only. Existing store and small safe FBXs are input references."""
from pathlib import Path
import bpy,bmesh,sys
from math import pi,radians as rad
from mathutils import Vector as V,Matrix
from mathutils.bvhtree import BVHTree
out=Path(__file__).resolve().parents[2]/'Builds/BackOffice'
bpy.ops.wm.read_factory_settings(use_empty=True)
s=bpy.context.scene
D=bpy.data.objects
def srgb(c):return tuple(((x/255+.055)/1.055)**2.4 for x in bytes.fromhex(c[-6:]))+(1,)
def paint(c):
    m=bpy.data.materials.new(c)
    m.diffuse_color=srgb(c);m.node_tree.nodes['Principled BSDF'].inputs['Base Color'].default_value=srgb(c);return m
def cube(x,y,z,w,d,h,c):
    bpy.ops.mesh.primitive_cube_add(location=(x,y,z),size=1)
    o=bpy.context.object;o.dimensions=(w,d,h);o.data.materials.append(paint(c));return o
def text(t,pos,size,c):
    bpy.ops.object.text_add(location=pos,rotation=(pi/2,0,0))
    ob=bpy.context.object;ob.data.body=t;ob.data.align_x='CENTER';ob.data.align_y='CENTER';ob.data.size=size;ob.data.materials.append(paint(c))
def model(path):
    bpy.ops.import_scene.fbx(filepath=str(path),use_anim=False)
    obs=list(bpy.context.selected_objects)
    for o in obs:
        if not o.parent:o.matrix_world=Matrix.Rotation(pi,4,'Z')@o.matrix_world
        if o.type!='MESH':continue
        for m in o.data.materials:
            if not m:continue
            code=m.name.split('.')[0].removeprefix('Swatch_')
            sh=m.node_tree.nodes['Principled BSDF']
            sh.inputs['Base Color'].default_value=srgb(code)
            if code.startswith('L'):
                sh.inputs['Emission Color'].default_value=srgb(code)
                sh.inputs['Emission Strength'].default_value=2.7
    bpy.context.view_layer.update();return obs
office=model(out/'BackOffice.fbx')
safe=model(out/'Checks/SafeSmall.fbx')
D['SafeSmall'].location=(1.02,3.08,.45)
bpy.context.view_layer.update()
def tree(o):
    return BVHTree.FromPolygons([o.matrix_world@v.co for v in o.data.vertices],[t.vertices[:] for t in o.data.loop_triangles],all_triangles=True)
if '--verify' in sys.argv:
    assert len(office)==31 and all('safe' not in ob.name.lower() for ob in office if ob.name!='SafeStand')
    fixed={o.name:tree(o) for o in office if o.type=='MESH'}
    for angle in range(111):
        D['Door'].rotation_euler.z=rad(angle);bpy.context.view_layer.update()
        for part in ['Door','Handle','KeyCylinder']:
            moving=tree(D[part])
            for name,bvh in fixed.items():assert not bvh.overlap(moving),(angle,part,name)
    print('PASS small safe full swing 0-110 with all 31 office modules')
    door=D['StaffDoor'];rest=door.rotation_euler.z
    for angle in range(91):
        door.rotation_euler.z=rest+rad(angle);bpy.context.view_layer.update()
        moving=tree(door)
        for name,bvh in fixed.items():
            if name not in ['EntryTrim','StaffDoor','EntranceLeft','EntranceRight']:assert not bvh.overlap(moving),(angle,name)
    print('PASS staff door full swing 0-90 clear of furniture')
    print('SAFE STAND',D['SafeStand'].location[:], 'DESK',D['Desk'].location[:])
    sys.exit(0)
s.world=bpy.data.worlds.new('Dusk');s.world.use_nodes=True
s.world.node_tree.nodes['Background'].inputs[0].default_value=(.34,.39,.5,1)
s.render.engine='CYCLES';s.cycles.samples=5 if '--draft' in sys.argv else 24
s.cycles.max_bounces=5;s.cycles.use_denoising=True;s.render.use_persistent_data=True
s.render.resolution_percentage=50 if '--draft' in sys.argv else 100
s.view_settings.look='AgX - Medium High Contrast'
cp=bpy.context.preferences.addons['cycles'].preferences
cp.compute_device_type='METAL'
for dev in cp.get_devices_for_type('METAL'):dev.use=dev.type=='METAL'
s.cycles.device='GPU';s.cycles.denoising_use_gpu=True
def aim(o,p):o.rotation_euler=(V(p)-o.location).to_track_quat('-Z','Y').to_euler()
bpy.ops.object.camera_add()
cam=s.camera=bpy.context.object;cam.data.clip_start=.02
def shot(name,p,target,lens=30,size=(1600,1000),ortho=None):
    if names and name not in names:return
    cam.location=p;aim(cam,target)
    cam.data.type='ORTHO' if ortho else 'PERSP'
    if ortho:cam.data.ortho_scale=ortho
    cam.data.lens=lens;s.render.resolution_x,s.render.resolution_y=size
    s.render.filepath=str(out/(name+'.png'));bpy.ops.render.render(write_still=True)
def light(p,target,power,size,c):
    bpy.ops.object.light_add(type='AREA',location=p);ob=bpy.context.object
    ob.data.energy=power;ob.data.color=c;ob.data.size=size;aim(ob,target);return ob
names=[a for a in sys.argv[sys.argv.index('--')+1:] if not a.startswith('--')]
warm=(1,.59,.31);cool=(.80,.92,1)
lights=[light((.1,1.62,3.08),(0,2.91,.65),102,1.4,cool),light((-1.345,3.18,1.175),(-1.33,3,.784),6,.23,(1,.55,.2)),light((-1.51,1.72,1.92),(.3,2.85,.72),52,1.02,warm),light((.4,.26,1.79),(0,3.5,1.19),26,1.76,(.92,1,.99))]
front=[D[n] for n in ['EntranceLeft','EntranceRight','StaffDoor','EntryTrim']]
for a in front:a.hide_render=True
shot('Office',(-.08,.02,1.61),(0,3.09,1.19),21)
shot('Desk',(.288,1.47,1.50),(-.95,3.14,1.24),30)
shot('SmallSafe',(.261,1.564,1.192),(1.025,3.058,.782),43)
D['Door'].rotation_euler.z=rad(105)
shot('SafeOpen',(.53,1.31,1.35),(1.17,2.94,.764),32)
D['Door'].rotation_euler.z=0
for a in front:a.hide_render=False
if names and all(n in ['Office','Desk','SmallSafe','SafeOpen'] for n in names):sys.exit(0)
# Position the office just beyond the rear wall, beside the last drinks cooler.
offset=V((4.08,4.90,0))
for o in office+safe+lights:
    if not o.parent:o.location+=offset
shop=model(out/'Checks/CornerShop.fbx')
for o in shop:
    if o.name in ['Till','Drawer'] or o.name.startswith('Bundle'):
        o.rotation_euler.z=0;o.location=(3.06,.5,0)
def strip(ob,test):
    bm=bmesh.new();bm.from_mesh(ob.data)
    bm.faces.ensure_lookup_table()
    seen=set();remove=[]
    for f in bm.faces:
        if f in seen:continue
        stack=[f];vs=set()
        while stack:
            face=stack.pop()
            if face in seen:continue
            seen.add(face)
            for v in face.verts:vs.add(v);stack.extend(v.link_faces)
        coords=[ob.matrix_world@v.co for v in vs]
        low,high=[V(fn(v[i] for v in coords) for i in range(3)) for fn in [min,max]]
        if test(low,high):remove.extend(vs)
    bmesh.ops.delete(bm,geom=remove,context='VERTS');bm.to_mesh(ob.data);bm.free()
strip(D['Shop'],lambda lo,hi:lo.y>4.65 and hi.x-lo.x>9 and hi.y-lo.y<.2)
for z,h,d,c in [(1.65,3.30,.1,'EBD7AC'),(.42,.84,.125,'205451'),(2.67,.22,.125,'205451'),(2.49,.06,.125,'D96532'),(.08,.15,.15,'242938')]:
    cube(-1.31,4.85,z,6.98,d,h,c)
    if z!=1.65:
        for x,w in [(2.86,1.36),(4.71,.18)]:
            if z<2.3:cube(x,4.85,z,w,d+.01,h,c)
        if z>2.3:cube(3.49,4.85,z,2.62,d+.01,h,c)
for n in ['EntranceLeft','EntranceRight']:
    strip(D[n],lambda lo,hi:lo.z>3.05)
text('COLD DRINKS',(-.6,4.742,2.97),.38,'15403B')
for x in [-2.6,1.5]:
    for y in [-2.25,1.5]:light((x,y,3.08),(x,y,.2),125,2.18,cool)
light((4.565,-1.8,2.105),(1,.2,.73),164,2.3,warm)
light((2.705,3.18,2.99),(3.73,4.79,.96),53,1.6,(.93,.98,1))
light((1.8,-2.2,1.95),(1.56,1.05,1.03),38,2,(1,.88,.71))
shot('Store',(.45,-4.37,1.63),(.354,1.98,1.318),20)
shot('BehindCounter',(3.92,1.19,1.63),(2.09,4.56,1.24),22)
shot('StaffDoor',(4.12,1.14,1.63),(3.74,4.79,1.288),30)
D['StaffDoor'].rotation_euler.z+=pi/2
shot('Doorway',(4.065,3.937,1.63),(4.13,7.92,1.25),26)
if 'Scale' in names:
    for ob in list(s.objects):
        if ob.type!='CAMERA':ob.hide_render=True
    actor=D['Clerk']
    actor.hide_render=False
    bounds=[actor.matrix_world@v.co for v in actor.data.vertices]
    low=min(p.z for p in bounds);top=max(p.z for p in bounds)
    mid=sum([min(p.x for p in bounds),max(p.x for p in bounds)])/2
    factor=1.8/(top-low)
    actor.scale*=factor
    actor.location=V((-1.92-mid*factor,0,-low*factor))
    for n in ['SafeStand','SafeSmall','Door','Handle','KeyCylinder','Desk','DeskDrawer1','DeskDrawer2','DeskDrawer3','CCTVMonitor','Keyboard','Coffee','Lamp','ShiftLedger']:
        D[n].hide_render=False
    D['SafeStand'].location=(1.79,0,0)
    D['SafeSmall'].location=(1.79,0,.45)
    for n in ['Desk','DeskDrawer1','DeskDrawer2','DeskDrawer3','CCTVMonitor','Keyboard','Coffee','Lamp','ShiftLedger']:
        D[n].location+=V((.8,0,0))-offset-V((0,3.045,0))
    light((-1,-3,4),(0,0,.8),265,3.5,(1,.91,.81))
    light((2.6,-1,2.2),(0,0,.8),85,2.3,cool)
    s.render.film_transparent=True
    shot('Scale',(0,-9,1),(0,0,1),size=(1800,840),ortho=6)
    sys.exit(0)
if names and 'Plan' not in names and 'Cutaway' not in names:sys.exit(0)
strip(D['Shop'],lambda lo,hi:lo.z>3.09 or lo.x>5 or hi.y<-4.98 or hi.x-lo.x>10 or lo.y>5 or hi.z>2.44 and (hi.x-lo.x<.2 or hi.y-lo.y<.25) and lo.z>1.92)
for n in ['Ceiling','Fluorescent','EntryTrim']:D[n].hide_render=True
for ob in list(s.objects):
    if ob.type in ['FONT','LIGHT']:ob.hide_render=True
s.render.film_transparent=True
light((-4,-5,13),(0,1,0),1550,8,(1,.91,.79))
light((5,7,10),(2,3,0),1060,7,cool)
shot('Plan',(.5,1.8,19),(.5,1.8,0),size=(1320,1584),ortho=14.4)
for n in ['EntranceLeft','EntranceRight','StaffDoor']:D[n].hide_render=True
shot('Cutaway',(-6,-15,23),(.5,1.65,.9),size=(1600,1440),ortho=18.8)

"""Blender -b ArtSource/Cashier/Cashier.blend -t 2 -P ArtSource/Cashier/resistance.py
Bake arm targets in shoulder space. Unity retargets the same motion over each actor's walk.
"""
from pathlib import Path
import bpy, json
from mathutils import Vector
from math import sqrt
root=Path(__file__).resolve().parents[2]
s=bpy.context.scene
s.frame_set(158)
s.render.fps=24
for o in s.objects:
    o.animation_data_clear()
s.timeline_markers.clear()
# Shoulder offsets in cm, inward / up / forward, then pitch and roll of the prop.
idle=(-4,-49,10, -4,-49,10, 65,0)
hip=(3,-47,5, 4,-28,24, 62,14)
guard=(9,8,29, 11,12,33, 0,0)
knife=(3,-12,38, 11,5,32, -12,8)
gun=(21,5,48, 22,2,45, 0,4)
low=(17,-19,37, 18,-23,34, 28,5)
hands=(-9,24,21, -9,24,21, 55,0)
clips={
'Raise': [idle, (0,-29,32, 4,-25,33,0,0),guard],
'DrawKnife':[idle,hip,hip,(1,-30,29,8,-4,31,18,35),knife],
'DrawPistol':[idle,hip,hip,low,gun],
'Guard':[guard,(12,6,32,8,9,29,0,0),guard],
'Blade':[knife,(5,-15,35,8,4,35,-8,13),knife],
'Aim':[gun,(20,4,47,21,1,44,1,2),gun],
'Jab':[guard,(8,6,27,5,9,24,0,0),(8,8,25,16,5,54,0,0),(8,6,25,14,6,44,0,0),guard],
'Cross':[guard,(-3,2,17,9,8,36,0,0),(20,5,53,8,9,26,0,0),(24,1,41,4,7,26,0,0),guard],
'Heavy':[guard,(-21,22,8,12,2,34,0,0),(17,9,53,8,-5,28,0,0),(29,-16,32,6,-4,26,0,0),guard],
'Slash':[knife,(-27,9,22,7,4,28,-25,-38),(14,0,53,10,5,25,9,-55),(40,-16,24,6,5,21,25,-75),knife],
'Thrust':[knife,(1,-21,17,6,5,33,4,7),(17,-7,54,6,4,24,0,5),(15,-9,45,8,5,28,0,8),knife],
'Recoil':[gun,(20,14,43,21,11,40,-19,7),(21,8,45,22,5,42,-7,4),gun],
'Reload':[gun,low,(19,-8,32,0,-45,6,-18,46),(19,-9,32,24,-18,31,-21,42),(17,-7,32,24,-8,33,-13,38),low,gun],
'Yield':[low,(4,-37,14,-5,-31,21,66,37),hands],
'Retreat':[guard,(-4,11,31,1,14,34,20,0),hands],
}
def point(p):
    return dict(x=round(p.x,5),y=round(p.y,5),z=round(p.z,5))
def arm(values,sign,side,frame):
    # +Y faces the viewer in the authored civilian file.
    wrist=Vector((sign*values[0],values[1],values[2]))*.01
    axis=wrist.normalized()
    pole=Vector((-sign*.48,-1,-.28))
    pole=(pole-axis*axis.dot(pole)).normalized()
    length=wrist.length
    assert .08<length<.58
    along=(length**2+.30**2-.28**2)/(2*length)
    elbow=axis*along+pole*sqrt(max(0,.30**2-along**2))
    upper,lower,hand=[s.objects[n+side] for n in ('Sleeve','Forearm','Hand')]
    origin=upper.matrix_world.translation.copy()
    def world(v):return origin+Vector((v.x,v.z,v.y))
    for o,a,b in [(upper,origin,world(elbow)),(lower,world(elbow),world(wrist)),(hand,world(wrist),world(wrist+(wrist-elbow)*.22))]:
        m=o.matrix_world.copy()
        direction=(b-a).normalized()
        rot=(m.to_quaternion()@Vector((0,0,-1))).rotation_difference(direction)
        m=rot.to_matrix().to_4x4()@m
        m.translation=a
        o.matrix_world=m
        for prop in ('location','rotation_euler','scale'):o.keyframe_insert(data_path=prop,frame=frame)
    return point(elbow),point(wrist)
data=[]
frame=1
for name,poses in clips.items():
    s.timeline_markers.new(name,frame=frame)
    keys=[]
    for i,p in enumerate(poses):
        s.frame_set(frame)
        re,rh=arm(p,1,'R',frame)
        le,lh=arm(p[3:],-1,'L',frame)
        keys.append(dict(re=re,rh=rh,le=le,lh=lh,pitch=p[6],roll=p[7]))
        frame+=5
    data.append(dict(name=name,keys=keys))
    frame+=3
s.frame_end=frame-8
s.frame_set(1)
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=str(root/'ArtSource/Cashier/Resistance.blend'))
(root/'Assets/Resources/ResistanceMoves.json').write_text(json.dumps(dict(clips=data),indent=2)+'\n')
print('Verified',len(data),'clips',sum(len(c['keys']) for c in data),'poses')

# Make a closed hand in the same faceted style as the existing open palm.
# The game mirrors it across the grip and reuses each character's skin material.
bpy.ops.object.select_all(action='DESELECT')
chunks=[]
def pad(name,location,size,tilt=0):
    bpy.ops.mesh.primitive_cube_add(size=1,location=location)
    obj=bpy.context.object
    obj.name=name
    obj.dimensions=size
    obj.rotation_euler.y=tilt
    bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
    bevel=obj.modifiers.new('Facets','BEVEL')
    bevel.width=.006
    bevel.segments=1
    bpy.ops.object.modifier_apply(modifier=bevel.name)
    chunks.append(obj)
pad('Palm',(0,-.015,0),(.088,.069,.101))
for i in range(4):
    z=.038-.025*i
    pad('Knuckle',(.002,.023-i*.002,z),(.082-i*.003,.05,.024))
    pad('Curl',(.036,.004,z-.003),(.033,.044,.022),-.13)
pad('Thumb',(.045,.008,.011),(.033,.046,.066),-.38)
for o in chunks:o.select_set(True)
bpy.context.view_layer.objects.active=chunks[0]
bpy.ops.object.join()
obj=bpy.context.object
obj.name='ResistanceGrip'
bpy.ops.object.transform_apply(location=True,rotation=True,scale=True)
obj.data.materials.append(s.objects['HandR'].data.materials[0])
bpy.ops.export_scene.fbx(filepath=str(root/'Assets/Resources/ResistanceGrip.fbx'),use_selection=True,
    axis_forward='-Z',axis_up='Y',bake_space_transform=True,apply_scale_options='FBX_SCALE_ALL',bake_anim=False)
obj.hide_render=True
obj.hide_set(True)
bpy.ops.wm.save_as_mainfile(filepath=str(root/'ArtSource/Cashier/Resistance.blend'))

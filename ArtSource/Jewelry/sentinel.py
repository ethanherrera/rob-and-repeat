"""Run blender -b -P ArtSource/Jewelry/sentinel.py from the Unity root."""
from pathlib import Path
from math import pi,sin,cos,radians as rad
from mathutils import Vector as V, Euler,Matrix
import bpy, random

root=Path.cwd()
helpers=(root/'ArtSource/Garage/build.py').read_text()
exec(helpers[helpers.index('bpy.ops.wm.read_factory_settings'):helpers.index('# Empty single bay')])
ivory='E6CEAA'
face='31343B'
lcd='101A20'

def build(panel):
    w,h,d=(.5,.38,.076) if panel else (.17,.085,.044)
    y=-d/2
    box(0,0,0,w,d,h,ivory,d*.22)
    box(0,y,0,w*.91,.009,h*.86,face,.004)
    for side in [-1,1]:
        for z in ([-.137,.137] if panel else [0]):
            x=w*.413*side
            r=w*.019
            cylinder(x,y-.006,z,r,.005,trim,8,'Y')
            box(x,y-.009,z,r,.002,r*.35,lcd)
    x,z=(-.14,.124) if panel else (-.042,.002)
    s=.015 if panel else .011
    shield=[(0,1),(-.85,.7),(-.68,-.4),(0,-1),(.68,-.4),(.85,.7),(0,1)]
    for a,b in zip(shield,shield[1:]):
        rod(*[(x+i*s,y-.006,z+j*s) for i,j in (a,b)],s*.125,ivory,6)
    if panel:
        text('SENTINEL',-.053,y-.006,.124,.028,ivory)
        box(-.095,y-.005,.005,.204,.009,.159,lcd,.004)
        text('G L A S S',-.095,y-.011,.056,.022,white)
        for i,key in enumerate('123456789*0#'):
            x,z=.05+.054*(i%3),.065-.054*(i//3)
            box(x,y-.011,z,.042,.019,.04,ivory,.005)
            text(key,x,y-.021,z,.029,lcd)
        for i in range(3):
            box(-.12,y-.005,-.1-.019*i,.092,.005,.009,lcd,.002)
    group('Housing',(0,0,0))
    for armed in (True,False):
        c='LFF2825' if armed else 'L37FF74'
        box(0,y*.53,h*.49,w*.56,d*.59,.011 if not panel else .021,c,.003)
        x,z,s=(-.095,-.006,.023) if panel else (.018,-.007,.016)
        front=y-.013
        box(x,front,z,2*s,.006,s*1.38,c,.002)
        cylinder(x,front-.004,z+.1*s,s*.21,.003,lcd,8,'Y')
        box(x,front-.004,z-.17*s,.22*s,.003,.44*s,lcd)
        arc=[(-.6,.5),(-.6,1.1)]+[(.6*cos(i*pi/8),1.1+.6*sin(i*pi/8)) for i in range(7,-1,-1)]
        if armed: arc.append((.6,.5))
        for a,b in zip(arc,arc[1:]):
            rod(*[(x+(i+(0 if armed else 1.2))*s,front,z+j*s) for i,j in (a,b)],s*.15,c,8)
        if panel: text('ARMED' if armed else 'DISARMED',x,front,-.047,.028,c)
        group('Armed' if armed else 'Disarmed',(0,0,0))
    name='SentinelPanel' if panel else 'SentinelSensor'
    bpy.ops.export_scene.fbx(filepath=str(root/'Assets/Resources'/f'{name}.fbx'),object_types={'MESH'},
        axis_forward='-Z',axis_up='Y',apply_scale_options='FBX_SCALE_UNITS',use_triangles=True,bake_anim=False)
    bpy.ops.object.select_all(action='SELECT')
    bpy.ops.object.delete()
    groups.clear()

build(True)
build(False)

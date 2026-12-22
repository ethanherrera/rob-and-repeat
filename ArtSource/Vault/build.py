"""blender -b -t 2 -P ArtSource/Vault/build.py from project root."""
from pathlib import Path
from math import pi,sin,cos,radians as rad
from mathutils import Vector as V, Euler,Matrix
import bpy,random,json
root=Path.cwd()
src=root/'ArtSource/Vault'
out=root/'Assets/Resources/Rooms'
helpers=(root/'ArtSource/Garage/build.py').read_text()
exec(helpers[helpers.index('bpy.ops.wm.read_factory_settings'):helpers.index('# Empty single bay')])
graphite='24262B'; steel='727780'; gold='D9A443'; metal='969CA4'; rim='D7DBDF'; black='101115'; rubber='17181C'
solids=[]; anchors=[]; fixtures=[]
def solid(label,x,y,z,w,d,h,c,cover=False):
    box(x,y,z,w,d,h,c)
    solids.append(dict(label=label,x=x,z=y,bottom=round(z-h/2,4),width=w,depth=d,height=h,cover=cover))
def anchor(role,x,y,z):
    anchors.append(dict(role=role,x=x,y=z,z=y))
def disc(x,y,z,r,d,c,n=32):
    cylinder(x,y,z,r,d,c,n,'Y')
def finish_part(name,p=(0,0,0)):
    return group(name,p)
box(0,1.85,-.065,7.6,3.7,.13,black)
for i in range(12):
    for j in range(6):
        box((i-5.5)*7.6/12,(j+.5)*3.7/6,.002,.627,.61,.008,'45474D' if (i+j)%2 else '4A4D53')
box(0,1.79,.009,1.65,3.55,.008,rubber)
for a in [-1,1]:
    box(a*.763,1.79,.015,.021,3.55,.004,gold)
finish_part('Floor')
solid('Roof',0,1.85,3.36,7.6,3.7,.12,metal)
for x in [-2.4,0,2.4]:
    box(x,1.85,3.26,.41,2.7,.08,black)
    box(x,1.85,3.21,.32,2.58,.025,'LF4F7FF')
finish_part('Roof')
solid('Rear wall',0,3.64,1.65,7.6,.12,3.3,graphite)
for a in [-1,1]:
    solid('Side wall',a*3.74,1.85,1.65,.12,3.7,3.3,metal)
    for j in range(6):
        box(a*3.66,.31+j*.61,1.65,.06,.58,3.26,graphite,.012)
    for h in [.15,.32,2.94,3.14]:
        box(a*3.62,1.85,h,.065,3.6,.045,steel)
        box(0,3.55,h,7.36,.05,.045,steel)
    solid('Deposit bank',a*2.28,3.39,1.55,2.5,.36,2.7,black)
    for i in range(5):
        for j in range(8):
            x=a*2.28+(i-2)*.49;z=.41+j*.323
            box(x,3.19,z,.47,.059,.303,metal if j%2 else '888E96',.012)
            box(x-.06,3.152,z,.2,.029,.052,black,.006)
            box(x-.06,3.13,z+.02,.22,.042,.024,rim,.004)
            disc(x+.147,3.148,z,.042,.037,steel,10)
            box(x+.147,3.127,z,.009,.007,.037,black)
    for x in [a*1.0,a*3.55]:
        box(x,3.19,1.55,.06,.11,2.76,steel)
        box(x,3.126,1.55,.024,.025,2.62,'LEDF3FF')
    for h in [.19,2.92]:box(a*2.28,3.18,h,2.6,.1,.05,steel)
box(0,3.535,1.62,1.8,.08,2.48,gold)
box(0,3.48,1.62,1.74,.05,2.42,graphite)
disc(0,3.41,1.99,.51,.09,gold,12)
disc(0,3.35,1.99,.457,.05,black,12)
text('R',0,3.31,1.99,.71,gold)
text('R O Y A L E',0,3.42,1.18,.25,gold)
text('R E S E R V E',0,3.42,.93,.098,rim)
finish_part('Reserve')
for a in [-1,1]:
    solid('Entrance',a*2.4,.08,1.65,2.8,.16,3.3,graphite)
    for i in range(4):box(a*(1.55+i*.61),-.025,1.65,.58,.05,3.21,'36383E',.014)
    box(a*1.11,0,1.34,.22,.42,2.68,black,.025)
    box(a*1.11,-.212,1.34,.116,.019,2.68,rim)
    for z in [.32,.9,1.48,2.06]:disc(a*1.11,-.232,z,.043,.04,rim,8)
solid('Lintel',0,.08,2.95,2,.16,.7,graphite)
box(0,0,2.67,2.44,.42,.15,black)
text('R E S E R V E',0,-.094,2.995,.184,gold)
finish_part('Entrance')
# Retract the slab and wheel 0.55 m into the room before sliding left 2.2 m.
box(0,.312,1.295,2.12,.21,2.57,black,.035)
box(0,.197,1.295,2.02,.065,2.48,'454950',.027)
for radius,y,c in [(.936,.131,black),(.865,.09,rim),(.78,.048,graphite),(.57,.005,gold),(.52,-.04,black)]:
    disc(0,y,1.31,radius,.055,c)
for i in range(16):
    t=i*pi/8
    disc(.818*cos(t),.049,1.31+.818*sin(t),.032,.047,black,8)
for a in [-1,1]:
    for z in [.34,2.25]:box(a*.79,.105,z,.38,.14,.115,rim,.015)
finish_part('VaultDoor',(0,.312,0))
for i in range(24):
    def pt(t,r):return (r*cos(t),-.158,1.31+r*sin(t))
    t=i*pi/12
    rod(pt(t,.403),pt(t+pi/12,.403),.036,rim,8)
    if i%4==0:rod(pt(t,0),pt(t,.403),.027,rim,8)
disc(0,-.145,1.31,.133,.18,gold,12)
disc(0,-.245,1.31,.086,.032,black,8)
finish_part('Wheel',(0,-.158,1.31))
anchor('approach',0,.85,0)
anchor('door',0,.2,1.31)
for a,label in [(-1,'West'),(1,'East')]:
    x=a*1.99;y=1.74
    solid(label+' cart',x,y,.51,1.37,.78,.78,graphite,True)
    for side in [-1,1]:
        for end in [-1,1]:
            cylinder(x+side*.56,y+end*.3,.103,.096,.088,black,12,'Y')
            box(x+side*.66,y+end*.37,.565,.055,.055,.88,rim)
        box(x,y+side*.39,.54,1.17,.025,.52,black)
        box(x,y+side*.405,.54,1.12,.014,.47,graphite)
        box(x,y+side*.424,.58,.39,.042,.075,rim,.01)
        rod((x+side*.66,y-.37,1),(x+side*.66,y+.37,1),.027,rim)
    box(x,y,.91,1.39,.8,.06,rim,.012)
    box(x,y,.94,1.3,.73,.018,rubber)
    finish_part(label+'Cart',(x,y,0))
    anchor('cash'+label,x,y,1.06)
    count=0
    for layer in range(4):
        for j in range(3):
            for i in range(6):
                if layer>=[ [2,3,2,3,1,2],[3,4,3,4,3,2],[2,3,4,3,3,2] ][j][i]:continue
                u=x+(i-2.5)*.195;v=y+(j-1)*.222;h=.984+layer*.069
                # Same footprint and paper band as the store's register stacks.
                box(u,v,h,.155,.205,.057,'88A063')
                box(u,v,h+.03,.126,.174,.005,'436348')
                box(u,v,h+.034,.104,.155,.003,'94A970')
                box(u,v,h,.16,.05,.069,'F6DF9F')
                box(u,v-.017,h+.035,.16,.006,.002,'C18741')
                name=label+'Bundle'+str(count).zfill(2)
                finish_part(name,(u,v,h))
                fixtures.append(dict(asset='Cash',stackId=name,x=round(u,4),y=round(h,4),z=round(v,4),yaw=0))
                count+=1
room=dict(model='Rooms/RoyaleVault',sizeType='Vault',width=7.6,depth=3.7,height=3.3,front=0,
          openings=[dict(role='vault',edge='front',x=0,width=2)],anchors=anchors,collisionParts=[],solids=solids,routes=[],fixtures=fixtures)
(out/'RoyaleVault.room.json').write_text(json.dumps(room,indent=2)+'\n')
bpy.ops.wm.save_as_mainfile(filepath=str(src/'RoyaleVault.blend'),compress=True)
for obj in groups:obj.matrix_world=Matrix.Rotation(pi,4,'Z') @ obj.matrix_world
bpy.context.view_layer.update()
bpy.ops.export_scene.fbx(filepath=str(out/'RoyaleVault.fbx'),object_types={'MESH'},axis_forward='-Z',axis_up='Y',apply_scale_options='FBX_SCALE_UNITS',use_triangles=True,bake_anim=False)

"""Garage hideout. One Blender unit equals one metre. Build from the Unity root."""
from pathlib import Path
from math import pi,sin,cos,radians as rad
from mathutils import Vector as V, Euler,Matrix
import bpy, random
out=Path(__file__).resolve().parents[2]/'Builds/Garage'
out.mkdir(parents=True,exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.context.preferences.filepaths.save_version=0
sc=bpy.context.scene;sc.unit_settings.system='METRIC'
rng=random.Random(28)
green='205451';deep='163C3B';mint='66817B';sage='91A598';cream='EBD7AC';white='FCF4DC';orange='D96532'
ink='252932';dark='151C22';steel='58656C';trim='A2AAA2';wood='A66B43';walnut='694333';tan='CB965F';paper='EDDFBC';red='B74831';glow='LFFF1CC';gold='E9AC43'
mats={};parts=[];groups=[]
def material(c):
    if c in mats:return mats[c]
    m=bpy.data.materials.new('Swatch_'+c)
    val=tuple(((x/255+.055)/1.055)**2.4 for x in bytes.fromhex(c[-6:]))+(1,)
    m.diffuse_color=val
    sh=m.node_tree.nodes['Principled BSDF'];sh.inputs['Base Color'].default_value=val
    sh.inputs['Roughness'].default_value=.68
    if c.startswith('L'):
        sh.inputs['Emission Color'].default_value=val;sh.inputs['Emission Strength'].default_value=2.4
    mats[c]=m;return m
def finish(o,c,b=0):
    o.data.materials.append(material(c))
    if b:
        mod=o.modifiers.new('Edge','BEVEL');mod.width=b;mod.segments=1
        bpy.ops.object.modifier_apply(modifier=mod.name)
    parts.append(o)
def box(x,y,z,w,d,h,c,b=0,r=(0,0,0)):
    bpy.ops.mesh.primitive_cube_add(size=1,location=(x,y,z))
    o=bpy.context.object;o.dimensions=(w,d,h);bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
    o.rotation_euler=tuple(map(rad,r));finish(o,c,b)
def cylinder(x,y,z,r,h,c,n=16,axis='Z',r2=None,b=0):
    bpy.ops.mesh.primitive_cone_add(vertices=n,radius1=r,radius2=r if r2 is None else r2,depth=h,location=(x,y,z),rotation=(pi/2 if axis=='Y' else 0,pi/2 if axis=='X' else 0,0))
    finish(bpy.context.object,c,b)
def rod(a,b,r,c,n=10):
    a,b=V(a),V(b);cylinder(*((a+b)/2),r,(b-a).length,c,n)
    parts[-1].rotation_euler=(b-a).to_track_quat('Z','Y').to_euler()
def text(t,x,y,z,size,c,back=False):
    bpy.ops.object.text_add(location=(x,y,z),rotation=(pi/2,0,pi if back else 0))
    o=bpy.context.object;o.data.body=t;o.data.align_x='CENTER';o.data.align_y='CENTER';o.data.size=size;o.data.resolution_u=3
    bpy.ops.object.convert(target='MESH');finish(bpy.context.object,c)
def group(name,pivot,turn=0):
    bpy.ops.object.select_all(action='DESELECT')
    for p in parts:p.select_set(True)
    bpy.context.view_layer.objects.active=parts[0]
    if len(parts)>1:bpy.ops.object.join()
    o=bpy.context.object;o.name=o.data.name=name
    sc.cursor.location=pivot;bpy.ops.object.origin_set(type='ORIGIN_CURSOR')
    bpy.ops.object.transform_apply(location=False,rotation=True,scale=True)
    o.rotation_euler.z=rad(turn)
    parts.clear();groups.append(o);return o
# Empty single bay. Origin is the centre of the concrete slab.
wall='D6C9AE'; lower='436866';base='344644';metal='465256';border='768381'
box(0,0,-.09,6.7,7.9,.18,'8E8A80')
group('Slab',(0,0,0))
for x in [-1.6,0,1.6]:box(x,0,.0005,.009,7.6,.001,'696A64')
for y in [-1.9,0,1.9]:box(0,y,.0006,6.4,.009,.001,'696A64')
for x in [-2.37,.98]:
    for i in range(59):
        if rng.random()>.095:box(x,-2.9+i*.098,.0018,.059,.098,.0015,rng.choice(['C5AD6C','C9B475','BDA76B']))
    box(x+.155*(1 if x<0 else -1),-2.91,.002,.365,.06,.0013,'C9B475')
for i,(x,y,r) in enumerate([(-.86,-1.43,.19),(-.58,-1.37,.055),(-1.13,-1.53,.043),(-.52,-1.15,.093),(-.67,-1.22,.035)]):
    bpy.ops.mesh.primitive_circle_add(vertices=13,radius=r,fill_type='NGON',location=(x,y,.0018))
    for v in bpy.context.object.data.vertices:
        v.co.x*=rng.uniform(.87,1.26)
        v.co.y*=rng.uniform(.51,.78)
    finish(bpy.context.object,'77756D' if i%2 else '7B7971')
group('ConcreteJoints',(0,0,0))
# Shell, paint breaks and kickboards.
for name,x,y,w,d in [('West',-3.29,0,.18,7.6),('East',3.29,0,.18,7.6),('Rear',0,-3.89,6.76,.18),('North',0,3.89,6.76,.18)]:
    box(x,y,1.8,w,d,3.6,wall)
    for z,h,c,e in [(.59,1.18,lower,.008),(1.19,.04,orange,.012),(.072,.144,base,.024)]:
        box(x,y,z,w+e,d+e,h,c)
    group(name,(x,y,0))
for x in (-3.19,3.19):
    for i in range(1,14):
        z=.26*i
        box(x,0,z,.004,7.6,.006,'BDB39D' if z>1.2 else '3E605E')
        for j in range(10):
            y=-3.68+j*.76+(i%2)*.38
            if y<3.8:box(x,y,z-.13,.004,.005,.258,'BDB39D' if z>1.2 else '3E605E')
for y in [-3.79,3.79]:
    for i in range(1,14):
        z=.26*i
        box(0,y,z,6.4,.004,.006,'BDB39D' if z>1.2 else '3E605E')
        for j in range(8):box(-3.07+j*.76+(i%2)*.38,y,z-.13,.005,.004,.258,'BDB39D' if z>1.2 else '3E605E')
group('Blockwork',(0,0,0))
box(0,0,3.66,6.72,7.9,.12,'646560')
for x in range(-6,7):box(x*.49,0,3.555,.062,7.6,.092,'515757')
for y in [-3.66,-1.83,0,1.83,3.66]:
    box(0,y,3.39,6.4,.07,.28,metal,.005)
    for z in [3.245,3.535]:box(0,y,z,6.4,.16,.025,base,.005)
    for side in [-1,1]:
        box(side*3.114,y,1.635,.148,.16,3.27,metal,.007)
        rod((side*3.09,y,2.81),(side*2.61,y,3.26),.055,metal,6)
        box(side*3.104,y,.12,.19,.21,.24,base,.01)
group('Roof',(0,0,3.6))
for y in [-1.04,1.09]:
    for x in [-.64,.64]:cylinder(x,y,3.36,.009,.38,ink,8)
    box(0,y,3.15,1.63,.285,.09,border,.016)
    box(0,y,3.088,1.56,.245,.04,glow,.008)
    box(0,y,3.064,1.56,.014,.012,cream)
group('ShopLights',(0,0,3.1))
# Fixed roller shutter, guide rails and drum. No latch or interaction prompt.
x=-.76
box(x,3.746,1.33,3.67,.091,2.66,ink)
for i in range(18):
    box(x,3.68,.098+.143*i,3.51,.073,.141,'859590' if i%2 else '82928F',.009)
    box(x,3.638,.112+.143*i,3.47,.013,.019,'96A49B',.003)
for u in [-2.565,1.045]:
    box(u,3.64,1.35,.15,.206,2.7,metal,.015)
    for z in [.21,1.19,2.36]:cylinder(u,3.533,z,.018,.012,trim,8,'Y')
box(x,3.625,2.77,3.92,.41,.36,metal,.035)
box(x,3.41,2.68,3.65,.026,.042,base)
box(x,3.622,.054,3.49,.08,.064,dark)
box(x,3.649,.014,3.51,.09,.024,glow)
group('Shutter',(x,3.65,0))
# Personnel door and light. Its actual surface is the sole action target.
x=2.095
box(x,3.708,1.145,1.204,.183,2.29,ink,.014)
for dx in [-.568,.568]:box(x+dx,3.598,1.13,.084,.109,2.26,metal,.009)
box(x,3.6,2.257,1.223,.114,.096,metal,.008)
box(x,3.582,.018,1.19,.302,.035,steel,.01)
box(x,3.69,2.57,.62,.14,.214,base,.016)
box(x,3.602,2.57,.556,.049,.163,'L9FF1BC',.009)
text('EXIT',x,3.573,2.57,.154,deep)
group('DoorFrame',(x,3.62,0))
box(x,3.594,1.116,1.041,.065,2.155,'B9502B',.011)
box(x,3.554,.207,.97,.02,.304,border,.008)
for dx in [-.441,.441]:
    for z in [.09,.32]:cylinder(x+dx,3.539,z,.008,.01,metal,8,'Y')
box(x,3.552,1.63,.511,.042,.481,ink,.018)
box(x,3.525,1.63,.442,.018,.408,'LFFDB9B',.006)
for z in [1.51,1.63,1.75]:box(x,3.512,z,.442,.012,.015,metal)
box(x-.398,3.546,1.049,.098,.027,.225,metal,.012)
cylinder(x-.398,3.491,1.05,.031,.109,trim,16,'Y')
box(x-.334,3.429,1.05,.176,.039,.034,trim,.011)
group('ExitDoor',(x+.52,3.59,0))
# High panes, conduit and power box.
for y in [-2.74,-.92,.92,2.74]:
    box(-3.144,y,2.43,.092,1.57,.895,base,.012)
    box(-3.088,y,2.43,.034,1.458,.777,'LFFE1AB')
    for dy in [-.358,0,.358]:box(-3.056,y+dy,2.43,.046,.031,.79,metal,.003)
    box(-3.056,y,2.43,.046,1.46,.032,metal,.004)
    box(-3.087,y,1.979,.205,1.635,.069,border,.012)
group('Clerestory',(-3.1,0,2.4))
for z in [2.77,2.854]:rod((3.11,-3.77,z),(3.11,3.78,z),.019,border)
for y in [-2.94,-1.3,.6,2.39]:
    box(3.1,y,2.81,.07,.04,.178,trim)
for y in [2.78,2.863]:rod((3.122,y,1.54),(3.122,y,2.81),.017,border)
box(3.118,2.8,1.56,.151,.458,.55,steel,.02)
box(3.029,2.8,1.56,.04,.42,.493,border,.012)
for i in range(5):box(3.003,2.8,1.397+i*.021,.015,.24,.009,base)
box(3,2.8,1.67,.01,.119,.067,gold)
group('Conduit',(3.1,2.8,1.56))
# Old vinyl two-seater against the rear wall.
x=-1.35;y=-3.205
for u in [-.78,.78]:
    for v in [-.315,.315]:box(x+u,y+v,.092,.089,.09,.184,walnut,.008)
box(x,y,.241,1.88,.885,.231,'75452F',.049)
box(x,y-.35,.605,1.89,.222,.763,'915331',.054,(-8,0,0))
for u in [-.85,.85]:box(x+u,y+.018,.425,.244,.919,.537,'AA623A',.069)
for u in [-.369,.369]:
    box(x+u,y+.098,.412,.738,.726,.188,'C07B49',.045)
    box(x+u,y-.26,.727,.738,.228,.536,'B96D40',.071,(-10,0,0))
    for i in [-.17,.17]:cylinder(x+u+i,y-.134,.748,.018,.048,'8E502C',10,'Y')
box(x-.488,y+.03,.663,.46,.202,.388,'557570',.06,(-13,21,-8))
group('Sofa',(x,y,0))
def carton(x,y,z,w,d,h,ang,name):
    box(x,y,z+h/2,w,d,h,'B48754',.008)
    box(x,y,z+h+.002,.082,d,.004,'D7B47D')
    for s in [-1,1]:
        box(x,y+s*d/2,z+h-.044,.082,.006,.09,'D7B47D')
        box(x+w*.25,y+s*d/2,z+h*.46,.124,.007,.075,paper)
        for i in range(8):box(x+w*.25-.044+i*.011,y+s*(d/2+.005),z+h*.46,.004,.004,.036,ink)
    group(name,(x,y,z),ang)
carton(.025,-3.26,0,.585,.564,.478,-5,'Carton')
carton(2.697,-3.146,0,.682,.592,.539,6,'MovingBox')
carton(2.695,-3.129,.54,.509,.492,.407,-9,'TopBox')
carton(2.571,-2.454,0,.558,.581,.394,-13,'SpareBox')
cylinder(-.097,-3.12,.548,.05,.134,cream,16,'Z',.055,.004)
cylinder(-.097,-3.12,.617,.045,.003,walnut)
for z in [.513,.586]:rod((-.068,-3.12,z),(.003,-3.12,z),.009,cream)
rod((.003,-3.12,.513),(.003,-3.12,.586),.009,cream)
for i in range(3):box(.094,-3.31,.489+i*.004,.195,.308,.004,paper,.001,(0,0,-9+i*4))
for i in range(6):box(.094,-3.34+i*.019,.502,.158,.006,.001,border)
group('MorningCoffee',(0,-3.26,.48))
# Two spare tyres in the far corner.
for z in [.094,.282]:
    bpy.ops.mesh.primitive_torus_add(major_radius=.247,minor_radius=.094,major_segments=32,minor_segments=8,location=(-2.707,2.947,z))
    finish(bpy.context.object,'282E30')
    for d in [-.051,0,.051]:
        bpy.ops.mesh.primitive_torus_add(major_radius=.332 if d==0 else .316,minor_radius=.007,major_segments=32,minor_segments=5,location=(-2.707,2.947,z+d))
        finish(bpy.context.object,'1A2121')
group('Tyres',(-2.707,2.947,0))
box(0,-3.744,2.31,.83,.052,.576,walnut,.012)
box(0,-3.709,2.31,.777,.02,.524,'E8D7A6')
box(0,-3.691,2.43,.704,.017,.209,'CC7045')
text('ROBME',0,-3.674,2.43,.145,white,True)
text('MOTOR   OIL',0,-3.674,2.214,.101,deep,True)
group('TinSign',(0,-3.73,2.31))
bpy.ops.object.select_all(action='DESELECT')
bpy.ops.wm.save_as_mainfile(filepath=str(out/'Garage.blend'),compress=True)
for ob in groups:ob.matrix_world=Matrix.Rotation(pi,4,'Z')@ob.matrix_world
bpy.context.view_layer.update()
bpy.ops.export_scene.fbx(filepath=str(out.parents[1]/'Assets/Resources/Garage.fbx'),object_types={'MESH'},axis_forward='-Z',axis_up='Y',apply_scale_options='FBX_SCALE_UNITS',use_triangles=True,bake_anim=False)
print(len(groups),'meshes',sum(len(o.data.loop_triangles) for o in groups),'triangles')

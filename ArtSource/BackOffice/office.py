"""Rob & Repeat. Run from Blender LTS. The existing SafeSmall stays an independent resource."""
from pathlib import Path
from math import pi,sin,cos,radians as rad
from mathutils import Vector as V, Euler,Matrix
import bpy, random
out=Path(__file__).resolve().parents[2]/'Builds/BackOffice'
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
# 3.6 m square. Doorway at the origin. Positive Y faces into the room.
box(0,1.8,-.055,3.8,3.7,.096,'776F62')
for j in range(6):
    for i in range(6):box(-1.5+.6*i,.3+.6*j,-.006,.597,.597,.012,rng.choice(['B7B2A2','C8C1AF','C9BDA9','BBB8A7']))
group('Linoleum',(0,0,0))
def wall(x,y,w,angle,name):
    for z,h,d,c in [(1.65,3.3,.10,cream),(.474,.948,.118,green),(.08,.16,.142,ink),(.928,.064,.138,deep),(.996,.047,.125,orange),(3.19,.12,.136,green)]:
        box(x,y,z,w,d,h,c)
    group(name,(x,y,0),angle)
wall(0,3.65,3.8,0,'BackWall')
wall(-1.85,1.8,3.6,90,'LeftWall')
wall(1.85,1.8,3.6,-90,'RightWall')
for a in [-1,1]:wall(a*1.22,-.05,1.36,0,'Entrance'+('Left' if a<0 else 'Right'))
box(0,-.05,2.79,1.08,.1,1.02,cream)
for a in [-1,1]:box(a*.529,-.05,1.16,.075,.186,2.32,deep,.008)
box(0,-.05,2.288,1.12,.186,.085,deep,.006)
box(0,-.05,.007,1,.173,.014,steel,.003)
group('EntryTrim',(0,0,0))
box(0,-.04,1.127,.976,.061,2.222,green,.008)
for a in [-1,1]:
    y=-.04+a*.033
    box(0,y,.205,.89,.008,.326,steel,.003)
    box(0,y,1.672,.626,.025,.167,cream,.007)
    text('STAFF ONLY',0,y+a*.014,1.675,.078,deep,a==1)
    cylinder(.365,y,1.05,.052,.041,steel,16,'Y')
    cylinder(.365,y+a*.037,1.05,.027,.07,trim,12,'Y')
    box(.3,y+a*.079,1.05,.18,.032,.036,trim,.009)
for z in [.29,1.1,2.02]:cylinder(-.483,0,z,.017,.15,steel)
group('StaffDoor',(-.483,0,0))
box(0,1.8,3.33,3.7,3.7,.06,'D8CFBD')
for i in range(7):
    box(-1.8+i*.6,1.8,3.294,.016,3.6,.012,'928E81')
    box(0,i*.6,3.295,3.6,.016,.011,'928E81')
group('Ceiling',(0,1.8,3.3))
box(0,1.83,3.237,1.27,.445,.105,steel,.017)
box(0,1.83,3.181,1.19,.391,.034,white,.01)
for i in [-1,0,1]:cylinder(0,1.83+i*.109,3.149,.031,1.14,glow,12,'X')
group('Fluorescent',(0,1.83,3.3))
# Laminate office desk and pedestal with independent pull-outs.
dx=-.87;dy=3.045
box(dx,dy,.755,1.69,.84,.072,wood,.012);box(dx,dy,.786,1.68,.827,.025,'C68A57',.007)
box(dx,2.626,.741,1.66,.012,.018,walnut)
box(dx,3.38,.49,1.6,.054,.472,walnut,.004)
for x in [-1.625,-.134]:
    for y in [2.72,3.37]:
        box(x,y,.365,.063,.066,.73,steel,.006);box(x,y,.028,.077,.075,.056,ink,.004)
box(-1.433,dy,.407,.459,.694,.599,deep,.008)
group('Desk',(dx,dy,0))
for j in range(3):
    z=.218+j*.188
    box(-1.433,2.684,z,.423,.044,.17,mint,.006)
    box(-1.433,2.657,z+.022,.155,.024,.034,ink,.003)
    box(-1.433,2.641,z+.033,.163,.014,.014,trim)
    box(-1.433,3.003,z-.056,.40,.60,.017,walnut)
    for side in [-1,1]:box(-1.433+side*.194,3.003,z,.014,.6,.123,walnut)
    group('DeskDrawer'+str(j+1),(-1.433,2.684,z))
# Central security monitor. Four simplified CCTV feeds and channel numbers.
mx=-.79
box(mx,3.207,.827,.44,.33,.055,'C7B997',.012)
box(mx,3.207,1.057,.529,.413,.425,'B7AA91',.035)
box(mx,2.996,1.071,.555,.083,.431,'E2D5B6',.024)
box(mx,2.95,1.095,.483,.033,.331,ink,.014)
for i in range(4):
    x=mx+(.114 if i%2 else -.114);z=1.095+(.077 if i<2 else -.077)
    box(x,2.929,z,.221,.008,.147,'285052',.004)
    box(x,2.924,z-.035,.214,.002,.066,'60938B')
    for j in range(3):
        xx=x-.069+j*.054
        box(xx,2.921,z,.043,.004,.085,'406967')
        for k in [-1,0,1]:box(xx,2.918,z+k*.026,.04,.002,.005,'82B9A7')
    box(x+(.039 if i%2 else -.035),2.915,z-.035,.098,.003,.043,'234541')
    text('0'+str(i+1),x-.081,2.912,z+.051,.022,'LB8D9B8')
for i in range(6):box(mx-.18+i*.029,2.949,.893,.019,.017,.016,steel,.003)
box(mx+.18,2.949,.893,.031,.015,.014,'L88C278')
for j in range(9):box(mx+.265,3.085+j*.026,1.149,.004,.012,.133,steel)
group('CCTVMonitor',(mx,3.2,.799),-6)
box(-.78,2.785,.817,.487,.166,.034,'B3A892',.006)
for j in range(4):
    for i in range(14):
        if j==0 and 3<=i<=9:continue
        box(-.99+i*.032,2.738+j*.033,.841,.028,.026,.023,cream if i<12 else steel,.003)
box(-.798,2.738,.841,.218,.026,.023,white,.003)
group('Keyboard',(-.78,2.785,.799),-7)
# Task lamp, coffee, and last shift's receipts.
x=-1.488
cylinder(x,3.299,.821,.118,.043,deep,24,b=.006)
rod((x,3.3,.83),(x-.039,3.31,1.251),.018,'BF9D5B')
rod((x-.039,3.31,1.251),(x+.142,3.18,1.356),.016,'BF9D5B')
for a,b,h in [(x,3.30,.86),(x-.039,3.31,1.251),(x+.142,3.18,1.356)]:cylinder(a,b,h,.034,.049,deep,14,'Y')
cylinder(x+.142,3.18,1.281,.156,.136,green,24,r2=.062)
cylinder(x+.142,3.18,1.211,.155,.015,'C89348',24)
cylinder(x+.142,3.18,1.20,.142,.011,glow,24)
group('Lamp',(x,3.3,.799))
x=-.269;y=2.841
cylinder(x,y,.869,.051,.141,white,16,r2=.06,b=.005)
cylinder(x,y,.94,.052,.002,walnut,16)
cylinder(x,y,.866,.056,.038,orange,16,r2=.058)
for z in [.838,.904]:box(x+.077,y,z,.056,.026,.021,cream,.005)
box(x+.103,y,.87,.02,.025,.078,cream,.006)
group('Coffee',(x,y,.799))
for j in range(3):
    x=-1.328+j*.009
    box(x,2.875,.808+j*.014,.326,.346,.012,[orange,cream,paper][j],.003,(0,0,5-j*5))
for i in range(7):box(-1.315,2.78+i*.031,.844,.192-(i%3)*.02,.007,.002,steel)
box(-1.35,3.011,.844,.112,.024,.003,red)
rod((-1.19,2.727,.856),(-1.129,2.964,.856),.009,ink)
group('ShiftLedger',(-1.315,2.875,.799),-9)
# Swivel chair with five casters and padded ochre vinyl.
x=-.795;y=2.067
for j in range(5):
    a=2*pi*j/5;u=x+.293*cos(a);v=y+.293*sin(a)
    rod((x,y,.147),(u,v,.087),.027,ink,8)
    cylinder(u,v,.051,.05,.048,dark,12,'Y')
cylinder(x,y,.255,.041,.304,steel)
cylinder(x,y,.337,.067,.164,ink)
box(x,y,.414,.475,.452,.069,ink,.031)
box(x,y,.475,.512,.486,.127,'A74D2A',.042)
box(x,y,.521,.49,.47,.057,'C35E30',.025)
box(x,y-.247,.648,.082,.041,.45,ink,.008,(-9,0,0))
box(x,y-.272,.862,.449,.092,.374,walnut,.043,(-9,0,0))
box(x,y-.243,.865,.481,.118,.365,'B95129',.04,(-9,0,0))
box(x,y-.177,.867,.436,.032,.299,orange,.013,(-9,0,0))
group('SwivelChair',(x,y,0),-29)
# Corkboard, duty roster and pinned slips.
box(-.945,3.551,1.837,1.433,.065,.902,walnut,.012)
box(-.945,3.508,1.837,1.372,.027,.839,'B37A49',.008)
for j,(x,z,w,h,col) in enumerate([(-1.236,1.921,.644,.435,white),(-.597,1.963,.394,.46,paper),(-1.426,1.548,.291,.194,'DFB748'),(-1.036,1.555,.37,.167,paper),(-.622,1.569,.26,.215,'A2BDB1')]):
    box(x,3.485,z,w,.009,h,col,.002)
    if j==0:
        box(x,3.477,z+.136,w-.032,.008,.101,green)
        text('SHIFT ROSTER',x,3.47,z+.138,.053,white)
        for k in range(8):box(x-.27+k*.077,3.475,z-.04,.004,.006,.235,mint)
        for k in range(6):box(x,3.475,z+.075-k*.048,.54,.006,.004,mint)
        for k in range(14):box(x-.233+(k%7)*.077,3.47,z+.051-((k*3+k//7)%5)*.048,.057,.004,.023,[orange,green][k%2])
    elif j==1:
        box(x,3.477,z+.123,.366,.006,.167,orange)
        text('JUL',x,3.469,z+.125,.085,white);text('19',x,3.47,z-.082,.203,ink)
    else:
        for k in range(3):box(x-.013*k,3.477,z+.03-.034*k,w*.65-.025*k,.004,.009,steel)
    cylinder(x,3.465,z+h/2-.016,.015,.02,[red,red,green,red,orange][j],10,'Y')
group('Noticeboard',(-.945,3.58,1.837))
# Wall clock
x=.182;z=2.042
cylinder(x,3.529,z,.217,.078,deep,32,'Y')
cylinder(x,3.486,z,.194,.018,white,32,'Y')
for i in range(12):
    a=i*pi/6
    box(x+.164*sin(a),3.473,z+.164*cos(a),.013,.006,.03,ink,0,(0,i*30,0))
for a,l,r,c in [(2.42,.106,.011,ink),(-1.18,.149,.007,ink),(.83,.165,.003,red)]:
    rod((x,3.462,z),(x+l*sin(a),3.462,z+l*cos(a)),r,c)
cylinder(x,3.455,z,.016,.02,red,12,'Y')
group('WallClock',(x,3.58,z))
# Cabinet and separate safe stand. Top surface is exactly 0.45 m.
x=.25
box(x,3.177,.646,.47,.655,1.234,mint,.013)
box(x,3.177,.05,.441,.619,.1,deep,.007)
for j in range(4):
    z=.219+j*.295
    box(x,2.844,z,.417,.039,.273,'758B80',.007)
    box(x,2.817,z+.044,.152,.023,.069,steel,.004)
    box(x,2.804,z+.044,.125,.005,.042,paper)
    text(['STOCK','BILLS','FORMS','TILL'][j],x,2.8,z+.044,.026,ink)
    box(x,2.809,z-.042,.153,.054,.025,trim,.005)
group('FilingCabinet',(x,3.177,0))
for j in range(4):
    box(.238,3.154,1.277+.031*j,.35,.43,.028,[tan,cream,orange,paper][j],.003,(0,0,[-2,6,3,0][j]))
group('ManilaFolders',(.238,3.154,1.263))
x=1.02;y=3.08
box(x,y,.212,.872,.763,.394,deep,.013)
box(x,y,.424,.927,.81,.052,wood,.008)
for j in [-1,1]:
    box(x+j*.21,2.693,.218,.399,.035,.336,green,.006)
    box(x+j*.087,2.659,.302,.091,.035,.021,trim,.003)
box(x,y,.036,.825,.731,.072,ink)
group('SafeStand',(x,y,0))
# Boxes and stock. Their edges carry a packing-tape stripe.
def carton(x,y,z,w,d,h):
    box(x,y,z+h/2,w,d,h,'B17A49',.007)
    box(x,y,z+h+.002,.067,d,.005,'D6AB74')
    box(x,y-d/2-.002,z+h-.052,.067,.005,.104,'D6AB74')
    box(x-w*.223,y-d/2-.004,z+h*.43,w*.3,.006,h*.314,paper)
    for k in range(7):box(x-w*.315+.012*k,y-d/2-.008,z+h*.445,.0035+.001*(k%3),.003,h*.156,ink)
    for a in [0,.04]:
        u=x+w*.246+a
        box(u,y-d/2-.005,z+.065,.007,.005,.055,walnut)
        for sign in [-1,1]:box(u+sign*.008,y-d/2-.006,z+.085,.007,.005,.026,walnut,0,(0,-sign*40,0))
for side in [-1,1]:
    x=1.084+side*.447
    box(x,3.561,1.848,.045,.046,.969,deep,.004)
    for z in [1.469,2.019]:
        rod((x,3.53,z-.217),(x,3.195,z-.021),.018,green,6)
for z in [1.469,2.019]:box(1.088,3.355,z,1.21,.446,.045,'8E694C',.005)
group('WallShelves',(1.088,3.57,1.469))
for i in range(7):
    x=.579+.089*i
    box(x,3.355,1.674,.083,.314,.36,[green,deep,red,cream,deep,green,green][i],.003)
    box(x,3.194,1.694,.055,.007,.146,paper)
    for j in range(3):box(x,3.189,1.734-.022*j,.033,.003,.006,steel)
    cylinder(x,3.193,1.56,.016,.013,ink,10,'Y')
carton(1.398,3.354,1.492,.42,.349,.284)
carton(.832,3.363,2.042,.552,.368,.334)
carton(1.407,3.36,2.042,.461,.38,.292)
group('OfficeArchives',(1.07,3.35,1.492))
# Side stock rack, set clear of the safe swing.
x=1.553;y=1.24
for a in [-1,1]:
    for b in [-1,1]:
        box(x+a*.187,y+b*.59,1.042,.041,.041,2.084,steel,.005)
for z in [.176,.653,1.13,1.607,2.084]:
    box(x,y,z,.43,1.267,.042,mint,.004)
    box(x-.218,y,z,.011,1.256,.03,trim)
group('StockRack',(x,y,0))
for i,z in enumerate([.198,.675,1.152,1.629]):
    for j in [-1,1]:
        carton(x+j*.274,y,z,.51,.336,.304+rng.random()*.096)
group('DeliveryBoxes',(x,y,.198),-90)
# Interior blinds and radiator below.
x=-1.755;y=1.948
box(x,y,1.887,.084,1.537,1.202,deep,.008)
box(x+.047,y,1.887,.02,1.443,1.103,'LE5A578')
for j in range(14):
    box(x+.083,y,1.394+j*.075,.097,1.47,.014,'E7D5AB',.002,(0,-28,0))
for j in [-1,1]:
    box(x+.125,y+j*.544,1.89,.01,.017,1.12,'857A68')
box(x+.074,y,2.455,.13,1.569,.076,cream,.007)
box(x+.07,y,1.296,.213,1.617,.064,cream,.005)
rod((x+.14,y+.658,2.42),(x+.14,y+.658,1.627),.006,walnut)
cylinder(x+.14,y+.658,1.606,.013,.06,wood)
group('WindowBlinds',(x,y,1.89))
box(-1.692,1.875,.441,.18,1.191,.663,'ABA891',.024)
for j in range(19):box(-1.58,1.339+j*.059,.44,.056,.039,.611,'DCD2B7',.009)
group('Radiator',(-1.692,1.875,0))
# Keep an editable, correctly oriented Blender scene.
for scr in bpy.data.screens:
    for area in scr.areas:
        if area.type=='VIEW_3D':
            space=area.spaces.active;space.shading.color_type='MATERIAL';space.overlay.show_overlays=False
            space.region_3d.view_distance=2.75;space.region_3d.view_location=(0,2.28,1.25)
            space.region_3d.view_rotation=V((.05,1,-.13)).to_track_quat('-Z','Y')
bpy.ops.object.select_all(action='DESELECT')
bpy.ops.wm.save_as_mainfile(filepath=str(out/'BackOffice.blend'),compress=True)
# Match the shop's conversion from Blender to Unity.
for ob in groups:ob.matrix_world=Matrix.Rotation(pi,4,'Z')@ob.matrix_world
bpy.context.view_layer.update()
bpy.ops.export_scene.fbx(filepath=str(out/'BackOffice.fbx'),object_types={'MESH'},axis_forward='-Z',axis_up='Y',apply_scale_options='FBX_SCALE_UNITS',use_triangles=True,bake_anim=False)
print('Office',len(groups),'objects',sum(len(o.data.loop_triangles) for o in groups),'triangles')

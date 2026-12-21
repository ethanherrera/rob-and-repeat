"""Blender LTS: standalone Rob & Repeat equipment, authored in mm and exported in metres."""
from pathlib import Path
import bpy, math, sys
from mathutils import Vector, Matrix
from math import sin,cos,pi,radians as rad
out=Path(__file__).resolve().parent
root=out.parents[1]
icons=out/'Icons'
icons.mkdir(exist_ok=True)
only=sys.argv[sys.argv.index('--')+1:] if '--' in sys.argv else []
# Share the garage palette, primitive builders and pivot convention.
src=(out.parent/'Garage/build.py').read_text()
exec(src[src.index('from math import'):src.index('out=Path')])
exec(src[src.index('bpy.ops.wm.read_factory_settings'):src.index('# Empty single bay')])
font=bpy.data.fonts.load(str(root/'Assets/Resources/JobUI/Barlow-ExtraBold.ttf'))
coal='202C31'; rubber='121D23'; slate='405056'; metal='9BAEB1'; silver='D0DBD7'
khaki='EDE2C5'; flame='E95F28'; yellow='FFC244'; thread='D8AB64'; pine='41695E'
def label(t,x,y,z,h,c,front=False,angle=0):
    bpy.ops.object.text_add(location=(x,y,z),rotation=(pi/2 if front else 0,0,rad(angle)))
    o=bpy.context.object;o.data.font=font;o.data.body=t;o.data.size=h
    o.data.align_x='CENTER';o.data.align_y='CENTER';o.data.resolution_u=2
    bpy.ops.object.convert(target='MESH');finish(bpy.context.object,c)
def rounded(x,y,z,w,d,h,r,c,bevel=.35):
    pts=[]
    for j,(a,b) in enumerate([(1,1),(-1,1),(-1,-1),(1,-1)]):
        for k in range(5):
            t=(j+k/4)*pi/2
            pts.append((x+a*(w/2-r)+r*cos(t),y+b*(d/2-r)+r*sin(t)))
    slab(pts,z,h,c,bevel)
def slab(pts,z,h,c,bevel=0):
    n=len(pts)
    mesh=bpy.data.meshes.new('Cut')
    mesh.from_pydata([(x,y,z+dz) for dz in [-h/2,h/2] for x,y in pts],[],
        [tuple(reversed(range(n))),tuple(range(n,2*n))]+[(i,(i+1)%n,n+(i+1)%n,n+i) for i in range(n)])
    o=bpy.data.objects.new('Cut',mesh);sc.collection.objects.link(o)
    bpy.ops.object.select_all(action='DESELECT');o.select_set(True);bpy.context.view_layer.objects.active=o
    finish(o,c,min(bevel,h*.35))
def screw(x,y,z,r=2):
    cylinder(x,y,z,r,1.2,metal,12,b=.2)
    box(x,y,z+.61,r*1.35,.55,.12,coal,r=(0,0,30))
def cable(coords,r,col):
    cu=bpy.data.curves.new('Cord','CURVE');cu.dimensions='3D';cu.resolution_u=5;cu.bevel_depth=r;cu.bevel_resolution=1
    line=cu.splines.new('BEZIER');line.bezier_points.add(len(coords)-1)
    for p,co in zip(line.bezier_points,coords):
        p.co=co;p.handle_left_type=p.handle_right_type='AUTO'
    o=bpy.data.objects.new('Cord',cu);sc.collection.objects.link(o)
    bpy.ops.object.select_all(action='DESELECT');o.select_set(True);bpy.context.view_layer.objects.active=o
    bpy.ops.object.convert(target='MESH');finish(bpy.context.object,col)
def wallet():
    leather='905239';lip='5B332B';hide='A66240'
    rounded(0,0,3,128,83,6,11,lip,1)
    rounded(0,0,6,125,81,3,10,leather)
    rounded(-1,0,8,123,76,3,8,'382929')
    cylinder(-58,0,10,8,71,lip,16,'Y',b=1)
    group('WalletBack',(-58,0,10))
    for i in range(3):
        x=-2+i*3;y=20-i*4;z=9.6+i*.88
        rounded(x,y,z,100,68,.85,3,['7C9170','C7D0A0','A5BE8C'][i],.12)
        box(x,y+31,z+.48,94,.7,.13,pine)
        for side in [-1,1]:box(x+side*47,y+27,z+.48,.65,8,.12,pine)
    group('Banknotes',(0,0,10))
    rounded(0,-1,13,127,81,5,10,lip,1)
    rounded(0,-1,16,126,80,3,10,leather,.75)
    rounded(0,-8,18,126,66,2.7,10,hide,.6)
    box(0,24,19,108,1,1,lip)
    for side in [-1,1]:
        for j in range(19):box(-50+j*5.55,-5+side*32,19.52 if side<0 else 17.65,3.2,.58,.28,thread)
        for j in range(9):box(side*59,-29+j*5.55,19.5,.55,3.2,.27,thread)
    # Scale the Royale typewriter's enamel badge and crown to the leather pocket.
    brass='D39C4B';foil='FFE09A'
    rounded(-23,-15,20,56,17,1.3,2.4,brass)
    rounded(-23,-15,20.65,54,15,.9,2,'381528')
    bpy.ops.object.text_add(location=(-17,-15,21.18))
    o=bpy.context.object
    o.data.font=bpy.data.fonts.load('/System/Library/Fonts/Supplemental/Brush Script.ttf')
    o.data.body='Royale';o.data.resolution_u=4
    bpy.ops.object.convert(target='MESH')
    for axis,size in enumerate((32,11)):
        values=[v.co[axis] for v in o.data.vertices]
        lo,hi=min(values),max(values)
        for v in o.data.vertices:v.co[axis]=((v.co[axis]-lo)/(hi-lo)-.5)*size
    finish(o,foil)
    tips=[(-27,14),(0,23),(27,14)]
    outline=[tips[0],(-12,3),tips[1],(12,3),tips[2],(21,-12),(-21,-12)]
    def badge(x,y):return (-40.5+x*.18,-15+y*.18)
    slab([badge(*p) for p in reversed(outline)],21.2,.15,foil)
    box(-40.5,-18.24,21.2,7.74,.9,.15,foil)
    for tip in tips:cylinder(*badge(*tip),21.2,.65,.18,foil,12)
    for x in [-48,2]:cylinder(x,-15,21.2,.56,.18,brass,12)
    group('WalletFront',(-58,0,10))
    rounded(44,0,21,47,25,3.7,8,lip)
    rounded(44,0,23,46,23,1.7,8,leather)
    box(65,0,13,5,22,18,lip,1.2)
    cylinder(34,0,24,7.6,2,'6F4825',20,b=.5)
    cylinder(34,0,25,6.4,2,'D4A059',20,b=.75)
    cylinder(34,0,26,3.9,.6,'E7B465',20)
    group('SnapTab',(65,0,13))
def alarm():
    rounded(0,0,4,104,78,8,8,rubber,1)
    rounded(0,0,14,98,74,18,9,slate,2)
    rounded(0,0,23,94,70,4,8,coal,.65)
    for x in [-40,40]:
        for y in [-27,27]:screw(x,y,25,2.65)
    for side in (-1,1):
        box(side*35,-4,30,7,42,13,rubber,2)
        box(side*35,-4,36.5,4,36,1,yellow,.45)
        for y in [-16,-8,0,8]:box(side*35,y,37.08,5.5,3,.25,coal,r=(0,0,-28))
    cylinder(0,-5,26,26.5,5,rubber,32,b=1)
    cylinder(0,-5,29,24,3.5,metal,32,b=.8)
    cylinder(0,-5,31,21,3,'581C21',32,b=.6)
    box(0,26,25.5,60,11,1,khaki,.45)
    label('SILENT ALARM',0,26,26.1,8.5,coal)
    cylinder(0,40,13,8,9,rubber,12,'Y')
    cylinder(0,46,13,5,6,steel,12,'Y')
    cable([(0,47,13),(0,54,13),(8,61,13),(26,61,13)],3.4,coal)
    group('Housing',(0,0,0))
    cylinder(0,-5,34,19.5,9,'B01F24',32,b=1.5)
    cylinder(0,-5,38,18,4,'F13928',32,b=1.4)
    label('PUSH',0,-5,40.12,10,white)
    group('PushButton',(0,-5,31))
    cylinder(-35,21,26,3.8,3,rubber,16)
    cylinder(-35,21,28,2.5,2,'LFF3925',16,b=.5)
    group('Indicator',(-35,21,26))
def camera():
    # Mount against a vertical plane at y=0. Pan about Z, tilt about X.
    box(0,-7,0,96,14,126,khaki,6)
    box(0,-16,0,74,7,93,'929C91',3)
    for side in [-1,1]:
        for z in [-49,49]:
            cylinder(35*side,-15,z,5,4,slate,8,'Y')
            box(35*side,-17.2,z,6,.6,1.3,metal)
    box(0,-96,-20,38,165,33,'DFD6BE',5)
    box(0,-99,-36,26,128,5,'A19D8D',2)
    cylinder(0,-170,0,27,23,coal,20,b=2)
    cable([(0,-22,20),(0,-52,7),(0,-86,-2),(0,-125,18),(0,-137,42)],4,rubber)
    group('WallBracket',(0,0,0))
    cylinder(0,-170,17,23,12,metal,20,b=1)
    box(0,-170,34,39,38,35,slate,4)
    cylinder(0,-170,49,18,62,coal,16,'X',b=2)
    for s in [-1,1]:cylinder(s*32,-170,49,11,5,metal,8,'X',b=1)
    pan=group('PanJoint',(0,-170,0))
    box(0,-170,63,47,60,23,khaki,4)
    box(0,-182,119,118,200,101,'DBD7C4',16)
    box(0,-92,119,111,24,94,'A7AB9F',10)
    for i in range(5):
        for s in [-1,1]:box(s*59,-118-9*i,120,2,4,38,slate,1)
    box(0,-267,119,121,34,104,coal,13)
    box(0,-251,119,122,6,105,'C2BCAC',2)
    box(0,-210,175,137,263,11,khaki,5)
    for s in [-1,1]:
        box(s*65,-210,161,8,262,25,khaki,3)
        box(s*59.5,-208,120,2,59,23,'364D4D',.8)
        box(s*60.7,-230,120,1,5,17,flame)
        for i in range(3):box(s*60.7,-205+9*i,120,1,4,12,khaki)
    body=group('CameraBody',(0,-170,49))
    for y,r,d,c in [(-286,41,8,rubber),(-292,36,9,steel),(-298,32,10,rubber),(-304,25,5,'23505B'),(-307,19,3,'142B3C'),(-309,11,2,'071421')]:
        cylinder(0,y,119,r,d,c,32,'Y',b=1)
    cylinder(-9,-311,131,5,1,'96D8D7',16,'Y')
    cylinder(-2,-311,136,2,1,white,12,'Y')
    for j in range(10):
        a=j*2*pi/10
        cylinder(37*cos(a),-291,119+37*sin(a),2.3,2,metal,10,'Y')
    lens=group('Lens',(0,-286,119))
    cylinder(44,-285,91,6,5,'7C2220',16,'Y')
    cylinder(44,-288,91,4,3,'LFF2C1F',16,'Y')
    led=group('StatusLight',(44,-285,91))
    for obj,parent in [(lens,body),(led,body),(body,pan)]:
        obj.parent=parent;obj.matrix_parent_inverse=Matrix.Translation(-parent.location)
    body.rotation_euler.x=rad(13)
def ties():
    # Three flat straps under a paper sleeve, plus a separate looped variant.
    for i in [-1,0,1]:
        x=i*16
        y=i*5
        box(x,y,5,9,243,3,coal,1)
        box(x,y,6.6,5.6,216,.5,slate)
        for j in range(26):box(x,y-99+j*8,7,6.5,2.1,.6,rubber)
        slab([(x-4.5,y-121),(x-1,y-139),(x+1,y-139),(x+4.5,y-121)],5,3,coal)
        box(x,y+121,7,15,15,13,rubber,2)
        box(x,y+121,13.5,10.4,8,.8,steel)
        box(x,y+121,14,8.4,5.6,.8,'111719')
        group('Strap'+str(i+2),(x,y+121,7),i*.65)
    rounded(-.2,14,5,50,63,12,3,flame,1)
    box(0,14,11.3,49,43,.8,coal)
    label('Robme',0,24,12,11,khaki)
    label('ZIP TIES',0,8,12,9,yellow)
    for y in [-12,40]:box(0,y,11.3,36,1.3,.75,khaki)
    group('Sleeve',(0,14,5))
    # A continuous, thin molded loop with a visible ratchet block.
    verts=[];faces=[]
    for j in range(41):
        t=pi/2+2*pi*j/40
        for r,z in [(-1.4,0),(1.4,0),(1.4,10),(-1.4,10)]:
            verts.append((87+(42+r)*cos(t),-36+(60+r)*sin(t),z))
        if j:
            for i in range(4):
                n=4*j+i;k=4*j+(i+1)%4
                faces.append((n-4,n,k,k-4))
    m=bpy.data.meshes.new('Band');m.from_pydata(verts,[],faces);o=bpy.data.objects.new('Band',m)
    sc.collection.objects.link(o);finish(o,coal)
    box(87,24,5,16,15,15,rubber,2)
    box(87,24,12.8,10,7,.9,slate)
    box(87,24,13.4,7,4,.5,rubber)
    box(99,73,5,3,102,10,coal,.7,r=(0,0,-14))
    for j in range(14):box(91+1.5*j,35+6*j,5,1,2,8,slate,r=(0,0,-14))
    group('ClosedTie',(87,24,5))
def picks():
    # Display layout. Each tool can be selected or exported on its own.
    rounded(-57,0,3,79,174,6,9,'253E3E',1)
    rounded(-57,0,6,75,170,3,8,pine,.9)
    rounded(-57,-13,9,71,140,4,7,'2D534C',.9)
    for side in [-1,1]:
        for j in range(26):box(-57+side*32,-74+j*5.7,11.3,.7,3,.6,thread)
    for x in [-70,-45]:box(x,-15,11.3,1,109,.7,'1F3731')
    rounded(-57,66,12,77,39,6,7,'41685A',1)
    rounded(-57,65,16,47,17,2,2,flame)
    label('Robme',-57,65,17.1,13,khaki)
    rounded(-57,-40,13,76,24,5,3,coal)
    cylinder(-39,-40,16,5,2,thread,16,b=.6)
    group('ToolSleeve',(-57,-87,0))
    for j,x in enumerate([0,26]):
        rounded(x,-35,5,17,91,8,6,coal,1.3)
        rounded(x,-36,9,14,81,2,5,'41575B',.5)
        box(x,4,10.3,15,6,1.6,flame if j==0 else yellow,.38)
        for k in range(6):box(x,-55+6*k,10.4,10,2,1,rubber,.35,r=(0,0,17))
        for y in [-68,-11]:screw(x,y,10.8,2.3)
        # Stylised flat profiles, deliberately broad for first-person readability.
        tip=[(4,72),(10,79),(9,83),(5,82),(-2,75)] if j==0 else [(3,61),(7,65),(3,69),(7,73),(3,77),(5,81),(1,84),(-3,81),(-3,61)]
        slab([(x+a,b) for a,b in [(-5,9),(5,9),(3,35)]+tip+[(-3,35)]],5,3.6,silver,.4)
        group(['HookPick','RakePick'][j],(x,-39,5))
    slab([(48,-66),(69,-66),(69,-59),(55,-59),(55,55),(73,55),(73,62),(48,62)],4,5,metal,.8)
    rounded(51.5,-7,4,11,54,8,2,slate,.7)
    for y in [-27,-22,10,15]:box(51.5,y,8.1,11,2,1,flame)
    group('TensionTool',(51.5,-7,4))
def lock():
    cylinder(0,0,8,34,16,coal,32,b=1.8)
    cylinder(0,0,17,31,6,'AC753D',32,b=.9)
    cylinder(0,0,20,28,3,'E6B465',32,b=.8)
    for x in [-23,23]:screw(x,0,22,2.4)
    cylinder(0,0,21,19,4,'594531',32,b=.5)
    group('Escutcheon',(0,0,0))
    cylinder(0,0,23,17.5,4,'BC873F',32,b=.7)
    cylinder(0,0,25,15.6,2,'EFC178',32,b=.6)
    cylinder(0,5,26.1,5.5,.6,rubber,18)
    slab([(-4,-11),(4,-11),(2,5),(-2,5)],26.16,.45,rubber)
    box(0,13,26.2,1.8,3,.6,walnut)
    group('LockPlug',(0,0,23))
def render(name,direction,objects,roll=0):
    for o in groups:o.hide_render=o not in objects
    bpy.context.view_layer.update()
    points=[o.matrix_world@V(v.co) for o in objects for v in o.data.vertices]
    orient=(-V(direction)).to_track_quat('-Z','Y').to_matrix()@Matrix.Rotation(rad(roll),3,'Z')
    local=[orient.transposed()@p for p in points]
    lo=V(tuple(min(v[i] for v in local) for i in range(3)))
    hi=V(tuple(max(v[i] for v in local) for i in range(3)))
    center=orient@((lo+hi)*.5);size=max((hi-lo).x,(hi-lo).y)
    bpy.ops.object.camera_add();cam=sc.camera=bpy.context.object
    cam.data.type='ORTHO';cam.data.ortho_scale=size*1.12;cam.data.clip_start=.0005
    sc.render.resolution_x=512 if name.startswith('WalletVertical') else 768
    sc.render.resolution_y=1024 if name.startswith('WalletVertical') else 768
    if name.startswith('WalletVertical'):cam.data.ortho_scale=max((hi-lo).y,2*(hi-lo).x)*1.05
    cam.location=center+V(direction).normalized()*size*4;cam.rotation_euler=orient.to_euler()
    lights=[]
    for pos,power,tint in ([((0,-3,-1),70,(.68,.89,1))] if name=='SecurityCamera' else [])+[((-2,-2,4),200,(1,.89,.73)),((3,-1,2),86,(.68,.85,1)),((0,3,2),180,(.97,1,1))]:
        bpy.ops.object.light_add(type='AREA',location=center+V(pos)*size)
        light=bpy.context.object;light.data.energy=power*size*size;light.data.size=size*2.5;light.data.color=tint
        light.rotation_euler=(center-light.location).to_track_quat('-Z','Y').to_euler();lights.append(light)
    sc.render.filepath=str(icons/(name+'.png'));bpy.ops.render.render(write_still=True)
    for o in lights+[cam]:bpy.data.objects.remove(o,do_unlink=True)
def build(name,fn,view,roll=0):
    if only and name not in only:return
    bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
    groups.clear();fn()
    for o in groups:
        o.data.transform(Matrix.Scale(.001,4));o.location*=.001
        if o.parent:o.matrix_parent_inverse=Matrix.Translation(o.matrix_parent_inverse.translation*.001)
    for color in [metal,silver,'D4A059','BC873F','EFC178','E6B465']:
        if color in mats:
            sh=mats[color].node_tree.nodes['Principled BSDF'];sh.inputs['Metallic'].default_value=.6;sh.inputs['Roughness'].default_value=.38
    sc.cursor.location=(0,0,0);bpy.context.view_layer.update()
    bpy.ops.object.select_all(action='DESELECT')
    for area in bpy.context.screen.areas:
        if area.type=='VIEW_3D':
            area.spaces.active.region_3d.view_distance=.48
            area.spaces.active.clip_start=.0005
            area.spaces.active.shading.color_type='MATERIAL'
    bpy.ops.wm.save_as_mainfile(filepath=str(out/(name+'.blend')),compress=True)
    bpy.ops.export_scene.fbx(filepath=str(out/(name+'.fbx')),object_types={'MESH'},axis_forward='-Z',axis_up='Y',apply_scale_options='FBX_SCALE_UNITS',use_triangles=True,bake_anim=False)
    print('ASSET',name,len(groups),sum(len(o.data.loop_triangles) for o in groups),flush=True)
    render(name,view,groups,roll)
    if name=='ZipTies':
        render('TieBundle',(1,-2,6),groups[:-1],-24)
        render('ClosedTie',(1,-2,5),groups[-1:],-22)
    if name=='Wallet':
        render('WalletEmpty',view,[o for o in groups if o.name!='Banknotes'],roll)
        render('WalletVertical',(0,-1,4),groups,90)
        render('WalletVerticalEmpty',(0,-1,4),[o for o in groups if o.name!='Banknotes'],90)
    if name=='Lockpicks':
        for o in groups[1:]:render(o.name,(0,-1,5),[o],-33)
sc.world=bpy.data.worlds.new('Softbox');sc.world.color=(.32,.37,.42)
sc.render.engine='CYCLES';sc.cycles.samples=10;sc.cycles.use_denoising=True;sc.cycles.max_bounces=4
sc.render.resolution_x=sc.render.resolution_y=768;sc.render.resolution_percentage=100
sc.render.film_transparent=True;sc.render.image_settings.color_mode='RGBA';sc.view_settings.look='AgX - Medium High Contrast'
build('Wallet',wallet,(1,-2,3.4),-12)
build('SilentAlarm',alarm,(1,-2.2,3.8),-12)
build('SecurityCamera',camera,(3.3,-4,-.55))
build('ZipTies',ties,(0,-2,6),-17)
build('Lockpicks',picks,(0,-1,5),-9)
build('LockCylinder',lock,(1,-2,4),-15)

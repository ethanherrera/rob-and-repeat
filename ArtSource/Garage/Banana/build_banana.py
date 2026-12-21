"""Build with Blender LTS from the project root. No Unity import or scene edits."""
from pathlib import Path
import math
root = Path.cwd()
dest = root / 'ArtSource/Garage/Banana'
# Use the garage's metric mesh helpers and swatch conventions.
source = (dest.parent/'build.py').read_text()
exec(source[source.index('from math import'):source.index('out=Path')])
exec(source[source.index('bpy.ops.wm.read_factory_settings'):source.index('# Empty single bay')])
ivory='F6E4BE'; shell='DECFB3'; key='FFF3D6'; petrol='244341'; edge='182F31'
rubber='252B2C'; brass='FFB914'; clay='BA7440'; cable='3E413A'
def rounded(x,y,z,w,d,h,r,col,top=False):
    # Rounded profile extruded along depth, or along height for desk pieces.
    a,b,c=(w,d,h) if top else (w,h,d)
    pts=[]
    for i,(sx,sy) in enumerate([(1,1),(-1,1),(-1,-1),(1,-1)]):
        for j in range(7):
            t=(i+j/6)*pi/2
            pts.append((sx*(a/2-r)+r*cos(t),sy*(b/2-r)+r*sin(t)))
    n=len(pts)
    vertices=[(x+u,y+v,z+s) if top else (x+u,y-s,z+v) for s in [-c/2,c/2] for u,v in pts]
    faces=[tuple(reversed(range(n))),tuple(range(n,2*n))]
    faces += [(i,(i+1)%n,n+(i+1)%n,n+i) for i in range(n)]
    m=bpy.data.meshes.new('Profile');m.from_pydata(vertices,[],faces)
    o=bpy.data.objects.new('Profile',m);sc.collection.objects.link(o)
    bpy.ops.object.select_all(action='DESELECT');o.select_set(True);bpy.context.view_layer.objects.active=o
    finish(o,col,min(c*.21,.003))
def wire(points,r,col):
    curve=bpy.data.curves.new('Flex','CURVE');curve.dimensions='3D';curve.resolution_u=8
    curve.bevel_depth=r;curve.bevel_resolution=1;curve.use_fill_caps=True
    spline=curve.splines.new('BEZIER');spline.bezier_points.add(len(points)-1)
    for p,co in zip(spline.bezier_points,points):
        p.co=co;p.handle_left_type=p.handle_right_type='AUTO'
    o=bpy.data.objects.new('Flex',curve);sc.collection.objects.link(o)
    bpy.ops.object.select_all(action='DESELECT');o.select_set(True);bpy.context.view_layer.objects.active=o
    bpy.ops.object.convert(target='MESH');finish(bpy.context.object,col)
def lettering(t,loc,size,col,face=False):
    bpy.ops.object.text_add(location=loc,rotation=(pi/2 if face else 0,0,0))
    o=bpy.context.object;o.data.body=t;o.data.font=font;o.data.size=size
    o.data.align_x='CENTER';o.data.align_y='CENTER';o.data.resolution_u=2 if face else 1
    bpy.ops.object.convert(target='MESH');finish(bpy.context.object,col)
font=bpy.data.fonts.load(str(root/'Assets/Resources/JobUI/Barlow-ExtraBold.ttf'))
# Laminate worktop and folded steel frame.
for x in [-.734,.734]:
    for y in [-.307,.307]:
        box(x,y,.374,.048,.048,.715,petrol,.004)
        box(x,y,.022,.052,.052,.044,rubber,.004)
        box(x,y,.044,.05,.05,.006,'55615D',.001)
    box(x,0,.16,.04,.60,.044,petrol,.004)
    box(x,0,.693,.05,.65,.067,petrol,.004)
box(0,.307,.20,1.46,.038,.05,petrol,.003)
box(0,.307,.679,1.45,.047,.102,petrol,.003)
box(0,-.307,.708,1.46,.044,.04,edge,.003)
rounded(0,0,.742,1.6,.776,.042,.039,rubber,True)
rounded(0,0,.77,1.6,.776,.02,.039,'CB874A',True)
rounded(0,0,.758,1.602,.778,.004,.039,clay,True)
box(-.494,-.001,.568,.414,.642,.307,edge,.009)
for z in [.498,.641]:
    box(-.494,-.332,z,.398,.022,.136,'37534D',.006)
    for x in [-.553,-.435]:box(x,-.352,z+.014,.016,.027,.025,shell,.003)
    box(-.494,-.367,z+.014,.139,.016,.028,ivory,.004)
for x in [-.735,.735]:
    for z in [.16,.69]:cylinder(x,-.332,z,.005,.003,steel,8,'Y')
group('Workdesk',(0,0,0))
# Wide all-in-one. The glass is independent of the case.
rounded(0,.145,.798,.368,.236,.036,.045,shell,True)
rounded(0,.145,.815,.36,.229,.012,.043,ivory,True)
box(0,.178,.906,.106,.093,.19,shell,.015,(-9,0,0))
rounded(0,.213,1.152,.625,.126,.375,.078,shell)
rounded(0,.158,1.158,.726,.065,.466,.055,'C4B89D')
rounded(0,.123,1.158,.732,.072,.472,.055,ivory)
rounded(0,.085,1.175,.681,.012,.39,.032,'393D38')
rounded(0,.078,1.175,.673,.006,.383,.029,'111C1F')
# Badge and power lamp.
lettering('Banana',(.015,.086,.951),.032,'302D25',True)
wire([(-.063,.085,.949),(-.052,.085,.944),(-.042,.085,.949),(-.038,.085,.958)],.0045,brass)
rod((-.038,.085,.956),(-.039,.085,.963),.002,brass)
cylinder(.302,.086,.952,.010,.005,'92876C',24,'Y')
cylinder(.302,.082,.952,.0075,.004,'L79EA38',24,'Y')
for j in range(27):
    box((j-13)*.016,.277,1.267,.007,.003,.061,edge,.001)
for x in [-.29,.29]:
    for z in [1.04,1.26]:cylinder(x,.277,z,.005,.004,steel,12,'Y')
box(0,.278,1.024,.206,.006,.045,rubber,.002)
for x in [-.071,-.045,.043,.073]:box(x,.282,1.024,.017,.004,.009,steel)
group('BananaComputer',(0,.145,.78))
# A single front-facing UV panel, 640 x 360 mm, local origin at display centre.
m=bpy.data.meshes.new('Display');m.from_pydata([(-.32,0,-.18),(.32,0,-.18),(.32,0,.18),(-.32,0,.18)],[],[(0,1,2,3)])
screen=bpy.data.objects.new('Display',m);sc.collection.objects.link(screen);screen.location=(0,.074,1.175)
uv=m.uv_layers.new()
for loop,coord in zip(uv.data,[(0,0),(1,0),(1,1),(0,1)]):loop.uv=coord
def display(name):
    mat=bpy.data.materials.new(name);tree=mat.node_tree;sh=tree.nodes['Principled BSDF']
    tex=tree.nodes.new('ShaderNodeTexImage');tex.image=bpy.data.images.load(str(dest/(name+'.png')));tex.image.pack()
    tree.links.new(tex.outputs[0],sh.inputs['Base Color']);tree.links.new(tex.outputs[0],sh.inputs['Emission Color'])
    sh.inputs['Emission Strength'].default_value=.72;sh.inputs['Roughness'].default_value=.4
    mat.use_fake_user=True;return mat
idle=display('BananaDesktop');shop=display('RobmeShop');m.materials.append(idle)
# Adhesive note with turned lower edge.
box(-.268,.070,.941,.079,.001,.075,'FFDC61',r=(-8,0,-4))
box(-.268,.074,.975,.079,.0015,.012,'E8BE44',r=(0,0,-4))
group('StickyNote',(-.268,.074,.98))
# Low-profile keyboard with individual keys and inset legends.
rounded(-.034,-.18,.794,.49,.182,.028,.017,shell,True)
rounded(-.034,-.18,.806,.479,.17,.01,.014,ivory,True)
rounded(-.034,-.18,.812,.456,.151,.004,.008,'726C59',True)
rows=['ESC 1 2 3 4 5 6 7 8 9 0 - + DEL','TAB Q W E R T Y U I O P [ ]','CAPS A S D F G H J K L ENTER','SHIFT Z X C V B N M , . / SHIFT','CTRL ALT _ ALT < >']
for i,row in enumerate(rows):
    chars=row.split();weights=[{'_':7,'SHIFT':1.9,'ENTER':2.2,'CAPS':1.7,'TAB':1.55,'CTRL':1.5,'ALT':1.4}.get(ch,1) for ch in chars]
    cursor=-.256
    for ch,weight in zip(chars,weights):
        width=.389*weight/sum(weights);x=cursor+width/2;y=-.124-i*.028;cursor+=width
        box(x,y,.821,width-.002,.026,.016,brass if ch=='ESC' else key if len(ch)==1 else shell,.003)
        if ch!='_':lettering(ch,(x,y,.8292),.010 if len(ch)>1 else .013,'534E42')
for i in range(5):
    for j in range(2):box(.152+j*.028,-.124-i*.028,.821,.026,.026,.016,brass if (i,j)==(4,1) else key,.003)
group('Keyboard',(-.034,-.18,.78))
rounded(.366,-.159,.783,.30,.258,.006,.018,'27363C',True)
group('MousePad',(.366,-.159,.78))
rounded(.355,-.155,.796,.078,.126,.019,.036,rubber,True)
rounded(.355,-.155,.81,.078,.125,.025,.036,ivory,True)
box(.355,-.125,.823,.002,.06,.001,'736C59')
cylinder(.355,-.13,.822,.011,.009,steel,16,'X')
group('Mouse',(.355,-.155,.786))
wire([(.355,-.093,.802),(.36,.006,.793),(.424,.155,.786),(.37,.26,.787),(.215,.307,.806),(.073,.289,1.023)],.0036,shell)
wire([(-.17,-.09,.798),(-.195,-.034,.786),(-.24,.18,.786),(-.17,.31,.80),(-.071,.29,1.024)],.0035,shell)
wire([(0,.285,1.024),(.062,.363,.895),(.048,.407,.752),(.055,.395,.5),(.18,.31,.34),(.5,.298,.31),(.717,.308,.21),(.718,.32,.045)],.006,cable)
group('Cables',(0,0,0))
# Paper stack, rough notes, coffee and loop handle.
for i in range(3):
    box(-.519,-.156,.781+i*.0016,.234,.301,.0016,[paper,'EBD8AE',key][i],r=(0,0,[10,-5,2][i]))
for i in range(7):
    box(-.536,-.054-i*.014,.7852,.146 if i!=6 else .08,.002,.0005,'9C9A88',r=(0,0,2))
box(-.569,-.034,.7852,.084,.007,.0005,clay,r=(0,0,2))
group('Paperwork',(-.519,-.156,.78))
x=-.556;y=.106
cylinder(x,y,.841,.054,.122,ivory,32,r2=.062,b=.003)
cylinder(x,y,.902,.056,.001,'9C7651',32)
cylinder(x,y,.9026,.053,.001,'4B2D1F',32)
wire([(x-.05,y,.878),(x-.092,y,.873),(x-.093,y,.823),(x-.05,y,.817)],.009,ivory)
group('Coffee',(x,y,.78))
sc.cursor.location=(0,0,0)
bpy.ops.object.select_all(action='DESELECT')
bpy.ops.wm.save_as_mainfile(filepath=str(dest/'BananaDesk.blend'),compress=True)
bpy.ops.export_scene.fbx(filepath=str(dest/'BananaDesk.fbx'),object_types={'MESH'},axis_forward='-Z',axis_up='Y',apply_scale_options='FBX_SCALE_UNITS',use_triangles=True,bake_anim=False,path_mode='STRIP')
print('MODEL',len(sc.objects),sum(len(o.data.loop_triangles) for o in sc.objects),'triangles')

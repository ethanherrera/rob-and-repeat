import bpy as b,math,os
from mathutils import Vector
from pathlib import Path
b.ops.wm.read_factory_settings(use_empty=True);D=Path.cwd()/'Assets/Resources/Merchandise';s=b.context.scene
orig=list(s.objects)
for a in orig:a.hide_render=True
s.world=b.data.worlds.new('Studio');s.world.color=(.35,.35,.35);s.render.engine='CYCLES';s.cycles.samples=5;s.cycles.max_bounces=3;s.cycles.use_denoising=True
s.render.resolution_percentage=100
font=b.data.fonts.load(str(Path.cwd()/'Assets/Resources/JobUI/BarlowCondensed-ExtraBoldItalic.ttf'))
mat={}
def M(c):
 if c not in mat:
  m=b.data.materials.new(c);m.use_nodes=True;bs=m.node_tree.nodes['Principled BSDF'];bs.inputs['Base Color'].default_value=tuple((v/255)**2.2 for v in bytes.fromhex(c))+(1,);bs.inputs['Roughness'].default_value=.39
  if c in [gold,silver]:bs.inputs['Metallic'].default_value=.54
  mat[c]=m
 return mat[c]
gold='F6BA46';silver='D3DBD7';ink='14282D';red='DA4028';teal='007A71';cream='FFF0CE';tan='C48A50';orange='FF902A';black='192329'
def attach(o,c):
 o.parent=parent;o.data.materials.append(M(c));return o
def box(x,y,z,w,d,h,c,bv=.025):
 b.ops.mesh.primitive_cube_add(size=1,location=(x,y,z));o=b.context.object;o.dimensions=(w,d,h);b.ops.object.transform_apply(location=False,rotation=False,scale=True)
 if bv:
  m=o.modifiers.new('Edge','BEVEL');m.width=bv;m.segments=2
 return attach(o,c)
def cyl(x,y,z,r,h,c):
 b.ops.mesh.primitive_cylinder_add(vertices=24,radius=r,depth=h,location=(x,y,z));o=b.context.object;m=o.modifiers.new('Lip','BEVEL');m.width=.012;m.segments=2;return attach(o,c)
def txt(x,y,z,st,size,c):
 b.ops.object.text_add(location=(x,y,z),rotation=(math.pi/2,0,0));o=b.context.object;o.data.body=st;o.data.size=size;o.data.font=font;o.data.align_x='CENTER';o.data.align_y='CENTER';o.data.extrude=.002;return attach(o,c)
def label(w,d,z,h,c,st,size,col):
 box(0,-d,z,w,.012,h,c,.005);txt(0,-d-.009,z,st,size,col)
parents=[]
for i,name in enumerate(['Rush','Pines','Lighter','Batteries','Chocolate','Rosario','Logic board','Sentinel relay','Watch','Necklace','Bank bundle','Bank records','Parcel','Tracker','Bypass','Medical kit']):
 if i in (8,10,15):continue
 b.ops.object.empty_add();parent=b.context.object;parent.name=name;parents.append(parent)
 if i==0:
  cyl(0,0,.54,.238,1.02,teal)
  for z in [.04,1.05]:cyl(0,0,z,.228,.06,silver)
  cyl(0,0,.58,.242,.37,ink);cyl(0,0,.365,.244,.045,gold);txt(0,-.25,.59,'RUSH',.206,cream);txt(0,-.242,.23,'CITRUS',.083,gold);box(0,0,1.09,.08,.18,.015,ink);txt(0,-.24,.888,'8/12',.12,cream)
 if i==1:
  box(0,0,.44,.622,.28,.88,cream);box(0,0,.762,.63,.286,.26,red);label(.55,.146,.406,.21,cream,'PINES',.216,ink);label(.61,.146,.125,.135,ink,'FILTER',.09,cream);txt(0,-.15,.75,'P',.136,cream)
 if i==2:
  box(0,0,.396,.34,.21,.79,orange,.069);box(-.045,0,.827,.27,.213,.2,silver);box(.122,0,.822,.11,.19,.08,red);cyl(.056,0,.93,.073,.09,ink);txt(0,-.109,.38,'LIT',.144,cream)
 if i==3:
  for x in [-.161,.161]:
   cyl(x,0,.43,.155,.79,ink);cyl(x,0,.739,.157,.207,orange);cyl(x,0,.86,.076,.054,silver);cyl(x,0,.048,.155,.046,silver);txt(x,-.158,.44,'AA',.14,cream);txt(x,-.158,.736,'+',.135,ink)
 if i==4:
  box(0,0,.52,.54,.14,1.04,'6B3428');label(.539,.072,.53,.4,'AF492A','COCO',.19,cream)
  for z in [.082,.95,.315,.746]:box(0,-.074,z,.54,.015,.023,gold)
  txt(0,-.085,.41,'72%',.072,gold)
 if i==5:
  cyl(0,0,.4,.231,.8,'703A1E');cyl(0,0,.819,.182,.127,'703A1E');cyl(0,0,.983,.089,.315,'703A1E');cyl(0,0,1.13,.10,.143,ink);cyl(0,0,.43,.234,.452,cream);txt(0,-.24,.46,'ROSARIO',.12,ink);txt(0,-.24,.33,'No. 8',.094,red)
 if i==6:
  box(0,0,.397,1,.065,.729,teal);box(-.12,-.066,.425,.427,.09,.4,ink);box(-.12,-.12,.425,.27,.04,.24,silver)
  for j in range(12):box(-.435+j*.076,-.041,.066,.048,.022,.124,gold)
  for j in range(5):box(.3,-.06,.232+j*.098,.22,.07,.056,black)
 if i in [7,13,14]:
  w=[.774,.504,.649][[7,13,14].index(i)];box(0,0,.435,w,.32,.858,ink,.06);box(0,-.168,.46,w-.063,.05,.733,[silver,teal,gold][[7,13,14].index(i)],.03);label(w-.108,.201,.625,.188,ink,['SENTINEL','TAG','BYPASS'][[7,13,14].index(i)],.124,cream)
  for j in range(3):box(-.1+j*.1,-.202,.432,.062,.023,.039,['8BF4BC',red,ink][j])
  for j in range(4):box(0,-.205,.194+j*.045,w-.22,.026,.018,ink)
  if i==14:
   for x in [-.19,.19]:cyl(x,0,.892,.05,.125,silver)
 if i==8:
  for j in range(12):box(0,0,.05+.086*j,.296,.08,.08,gold)
  for y,r,c in [(-.085,.269,gold),(-.14,.226,ink)]:cyl(0,y,.525,r,.082,c).rotation_euler.x=1.571
  for j in range(12):box(.186*math.sin(j*.524),-.187,.525+.186*math.cos(j*.524),.019,.012,.036,gold)
  box(0,-.2,.599,.018,.02,.158,cream);box(.054,-.2,.525,.112,.021,.016,cream)
 if i==9:
  for j in range(34):
   a=j*math.tau/34;b.ops.mesh.primitive_torus_add(major_radius=.051,minor_radius=.016,major_segments=12,minor_segments=6,location=(.375*math.sin(a),0,.614+.42*math.cos(a)),rotation=(1.57 if j%2 else .68,0,a));attach(b.context.object,gold)
  box(0,-.03,.152,.205,.08,.205,gold).rotation_euler.y=.785;box(0,-.08,.152,.136,.04,.136,teal).rotation_euler.y=.785
 if i==10:
  for j in range(7):box(0,0,.04+j*.07,1.13,.536,.063,'8CAA7B',.008)
  box(0,0,.25,.31,.55,.512,cream);label(.30,.28,.244,.145,red,'ROYALE',.096,cream)
  for x in [-.33,.33]:box(x,0,.495,.233,.338,.012,'527261')
 if i==11:
  box(0,0,.386,1.04,.135,.762,tan);box(-.299,0,.783,.444,.135,.12,tan);box(0,-.074,.346,1.069,.047,.683,'E6B260');label(.7,.103,.424,.24,cream,'ROYALE BANK',.124,ink);txt(0,-.117,.352,'RECORDS',.076,red)
 if i==12:
  box(0,0,.36,1.14,.785,.72,tan);box(0,0,.36,.22,.8,.74,'E6BA80');label(.438,.412,.399,.261,cream,'8/12',.169,ink)
  for j in range(9):box(-.14+j*.032,-.423,.337,.009+(j%3)*.004,.009,.049,ink)
 if i==15:
  box(0,0,.365,1.114,.408,.73,red,.065);box(0,0,.748,.45,.131,.18,ink);box(0,-.214,.36,.418,.02,.126,cream);box(0,-.215,.36,.126,.022,.414,cream)
 parent["sku"]=i
 parent.location=((i%4-1.5)*1.6,0,(1.5-i//4)*1.6-.47);parent.rotation_euler=(.24,0,.35)
def cam(pos,target):
 b.ops.object.camera_add(location=pos);c=b.context.object;s.camera=c;c.rotation_euler=(Vector(target)-Vector(pos)).to_track_quat('-Z','Y').to_euler();return c
c=cam((0,-11,0),(0,0,0));c.data.type='ORTHO';c.data.ortho_scale=6.4
lights=[]
for pos,power in [((-3,-5,6),675),((4,-4,2),335),((0,2,3),580)]:
 b.ops.object.light_add(type='AREA',location=pos);l=b.context.object;l.data.size=5;l.data.energy=power;l.rotation_euler=(-l.location).to_track_quat('-Z','Y').to_euler();lights.append(l)
def render(n,w,h):
 s.render.resolution_x=w;s.render.resolution_y=h;s.render.filepath=str(D/(n+'.png'));b.ops.render.render(write_still=True)
s.render.film_transparent=True;s.render.image_settings.color_mode='RGBA'
ids='energy cigarettes lighter batteries chocolate alcohol board module watch necklace bundle records parcel tracker bypass medkit'.split()
for p in parents:
 p.location=(0,0,-.47)
 for a in p.children:a.hide_render=True
c.data.ortho_scale=1.5
for p in parents:
 i=p["sku"];sku=ids[i];children=list(p.children)
 for a in children:a.hide_render=False
 render('../JobUI/Goods/'+sku,256,256)
 b.ops.object.select_all(action='DESELECT')
 p.rotation_euler=(0,0,0);p.location=(0,0,0);p.scale=(.16,)*3;b.context.view_layer.update()
 for a in children:
  matrix=a.matrix_world.copy();a.parent=None;a.matrix_world=matrix;a.select_set(True);a.hide_render=True
 b.context.view_layer.objects.active=children[0]
 b.ops.object.convert(target='MESH');b.ops.object.join();o=b.context.object;o.name=sku
 b.ops.object.transform_apply(location=True,rotation=True,scale=True)
 b.ops.export_scene.fbx(filepath=str(D/(sku+'.fbx')),use_selection=True,object_types={'MESH'},bake_anim=False,axis_forward='-Z',axis_up='Y')
 o.hide_render=True

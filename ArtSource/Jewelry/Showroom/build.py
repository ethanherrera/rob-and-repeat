"""Run blender -b --factory-startup -P ArtSource/Jewelry/Showroom/build.py from project root."""
from pathlib import Path
import json,sys
from mathutils import Matrix
base=Path(__file__).resolve().parent
root=Path.cwd()
exec((base.parent/'studio.py').read_text().split('def piece')[0])
b.context.preferences.filepaths.save_version=0
s.render.film_transparent=False;s.cycles.samples=5;s.cycles.max_bounces=4
s.world.node_tree.nodes['Background'].inputs[0].default_value=(.145,.19,.25,1)
s.world.node_tree.nodes['Background'].inputs[1].default_value=.68
font=b.data.fonts.load(str(root/'Assets/Resources/JobUI/Barlow-ExtraBold.ttf'))
ivory=mat('E6D6B8');stone=mat('B6ACA1');oak=mat('562F2A');velvet=mat('521B32');paper=mat('FFF2D1')
lit=mat('FFF4CB');shader=lit.node_tree.nodes['Principled BSDF'];shader.inputs['Emission Color'].default_value=(1,.79,.44,1);shader.inputs['Emission Strength'].default_value=3
B=box
def text(t,x,y,z,h,m=cream):
 b.ops.object.text_add(location=(x,y,z),rotation=(pi/2,0,0));o=done(m);o.name=t;o.data.font=font;o.data.body=t;o.data.size=h;o.data.align_x='CENTER';o.data.align_y='CENTER';o.data.extrude=.005
def jewel(x,y,z,r):
 for a in [-1,1]:
  for k in [-1,1]:
   o=B(x+a*r*.43,y,z+k*r*.43,r*1.23,.038,.10*r,gold);o.rotation_euler.y=a*k*pi/4
 B(x,y,z,.7*r,.043,.7*r,lit).rotation_euler.y=pi/4
def start(name):
 c=b.data.collections.new(name);s.collection.children.link(c);b.context.view_layer.active_layer_collection=b.context.view_layer.layer_collection.children[name];return c
def light(x,y,z,w,r):
 b.ops.object.light_add(type='AREA',location=(x,y,z));o=b.context.object;o.data.energy=w;o.data.size=r;o.data.color=(1,.86,.69)
def asset(n,x,y,z,rot=0):
 with b.data.libraries.load(str(base.parent/(n+'.blend'))) as (src,dst):dst.objects=src.objects
 obs=[o for o in dst.objects if o.type=='MESH']
 c=b.data.collections.new(n+' display');c.objects.link(obs[0])
 for o in obs[1:]:c.objects.link(o)
 b.ops.object.collection_instance_add(collection=c.name,location=(x,y,z),rotation=(0,0,rot));b.context.object.name=n
 return c
def importprop(n,x,y,z,a=0,part=None):
 path=root/'Assets/Resources'/(n+'.fbx')
 if not path.exists():path=root/'ArtSource/Equipment'/(n+'.fbx')
 b.ops.import_scene.fbx(filepath=str(path),use_anim=False)
 obs=list(b.context.selected_objects)
 for o in obs:
  if part and o.name!=part:b.data.objects.remove(o,do_unlink=True);continue
  if not o.parent:o.matrix_world=Matrix.Translation((x,y,z))@Matrix.Rotation(a+pi,4,'Z')@o.matrix_world
  for slot in o.material_slots:
   if slot.material:
    code=slot.material.name.split('.')[0].removeprefix('Swatch_')
    if len(code) in [6,7]:slot.material=lit if code.startswith('L') else mat(code)
 b.context.view_layer.update()
def save(n):
 b.ops.file.pack_all();b.ops.wm.save_as_mainfile(filepath=str(base/(n+'.blend')),compress=True)
def shot(n,p,target,lens,over=False):
 b.ops.object.camera_add(location=p);cam=s.camera=b.context.object;cam.name=n;cam.rotation_euler=(Vector(target)-Vector(p)).to_track_quat('-Z','Y').to_euler();cam.data.lens=lens
 if over:cam.data.type='ORTHO';cam.data.ortho_scale=lens
 s.render.resolution_x=1360;s.render.resolution_y=1240 if over else 810;s.render.resolution_percentage=100;s.render.filepath=str(base/(n+'.png'))
 if '--' not in sys.argv or n in sys.argv:b.ops.render.render(write_still=True)
def post(x,y):
 B(x,y,1.68,.23,.27,3.36,green)
 for z in [.16,2.95,3.18]:B(x,y,z,.25,.29,.065,brass)
def door(x,y,w,label):
 for side in [-1,1]:B(x+side*(w/2+.04),y,1.14,.085,.2,2.28,black)
 B(x,y,2.81,w+.12,.16,1.1,green);B(x,y-.098,2.48,w+.06,.04,.27,black);text(label,x,y-.13,2.49,.15)
 for i in range(2 if w>1.6 else 1):
  a=w/2 if w>1.6 else w;u=x-a/2+i*a if w>1.6 else x
  leaf=B(u,y,1.12,a-.018,.08,2.24,oak);leaf.name='Lockable door '+label
  for z,h in [(.49,.72),(1.57,1.04)]:
   B(u,y-.046,z,a-.17,.02,h,brass);B(u,y-.063,z,a-.21,.02,h-.04,wood)
  k=u+(-1 if i else 1)*(a/2-.12)
  B(k,y-.062,1.01,.09,.041,.24,brass);B(k,y-.098,1.07,.17,.05,.032,gold);B(k,y-.088,.956,.02,.019,.048,black)
  b.ops.object.empty_add(type='PLAIN_AXES',location=(u+(-1 if i==0 else 1)*a/2,y,0));hinge=b.context.object;hinge.name=label+' hinge';hinge['locked']=True
  for obj in list(b.context.collection.objects)[list(b.context.collection.objects).index(leaf):-1]:
   obj.parent=hinge;obj.matrix_parent_inverse=hinge.matrix_world.inverted()
def wall(x,y,w):
 B(x,y,1.68,w,.15,3.36,green)
 for z in [.18,.91,2.95,3.2]:B(x,y-.085,z,w,.036,.037,brass)
start('01 Limestone and borders')
B(0,5,-.09,16,10,.16,stone)
for x in range(16):
 for y in range(10):B(x-7.5,y+.5,-.025,.994,.994,.05,ivory if (x+y)%2 else paper)
for x in [-6.9,-1.92,1.92,6.9]:
 for u in [x-.048,x+.048]:B(u,5,.004,.032,9.95,.008,brass)
for y in [1,9]:B(0,y,.006,15.97,.073,.008,brass)
for x in [-5,5]:
 B(x,4.75,.012,4.2,6.8,.022,green,.02);B(x,4.75,.026,4.09,6.69,.012,brass);B(x,4.75,.036,4.02,6.62,.013,velvet)
start('02 Wall bays')
for side in [-1,1]:
 x=side*8.06;B(x,5,1.68,.14,10,3.36,green)
 for y in [1.25,3.75,6.25,8.75]:
  B(side*7.97,y,1.67,.06,2.19,2.66,brass);B(side*7.91,y,1.67,.08,2.13,2.6,oak)
  B(side*7.84,y,1.86,.08,1.91,1.83,ivory);B(side*7.75,y,2.71,.23,1.93,.056,lit)
  B(side*7.7,y,.5,.56,2.08,1,green);B(side*7.7,y,1,.61,2.11,.06,brass)
  for u in [-.48,0,.48]:
   B(side*7.69,y+u,1.3,.22,.32,.56,black,.05);hoop(side*7.56,y+u,1.41,.138,.012,gold).rotation_euler.y=pi/2
   bead(side*7.55,y+u,1.26,.047,ruby if u else jade)
wall(-5.16,10,5.68);wall(2.605,10,5.85);wall(7.305,10,1.39)
for x in [-7.78,-2.55,-.14,5.36,6.79,7.85]:post(x,9.86)
for x in [-5.16,2.6]:
 B(x,9.89,1.88,4.48,.11,1.85,brass);B(x,9.81,1.88,4.4,.09,1.77,black)
 jewel(x,9.73,2.29,.32);text('R O Y A L E',x,9.73,1.76,.49,gold);text('F I N E   J E W E L R Y',x,9.73,1.33,.16)
start('03 Staff locks')
door(-1.32,10,2,'PRIVATE');door(6.07,10,1.08,'STAFF')
start('04 Street front')
for side in [-1,1]:
 x=side*4.54;B(x,0,.34,6.92,.2,.68,green);B(x,0,1.62,6.92,.012,1.88,glass)
 for k in range(5):post(side*(1.09+1.72*k),0)
 B(x,0,.69,6.92,.32,.06,brass)
B(0,0,2.97,16.2,.42,.86,green)
for z in [2.56,3.36]:B(0,-.22,z,16.22,.05,.055,brass)
text('R O Y A L E',0,-.27,2.99,.78,gold)
for x in [-5.3,5.3]:jewel(x,-.28,2.97,.33)
B(0,.58,.015,2.74,1.15,.025,black)
start('05 Lighting')
B(0,5,3.43,16.2,10,.14,ivory)
for x in [-6.6,-3.5,0,3.5,6.6]:
 B(x,5,3.3,.09,10,.08,brass)
 for y in [1.7,4.9,8.1]:
  cyl(x,y,3.16,.128,.24,black);cyl(x,y,3.032,.115,.023,lit);light(x,y,2.99,108,2.65)
for y in [3.2,7]:
 for r,z in [(.8,2.88),(.64,2.74),(.48,2.6)]:hoop(0,y,z,r,.023,lit);hoop(0,y,z+.034,r,.021,brass)
 for a in range(3):cyl(.77*cos(a*2*pi/3),y+.77*sin(a*2*pi/3),3.1,.011,.47,brass)
start('06 Freestanding cases')
cases={}
def fixture(n,x,y,z=0,a=0):
 if n not in cases:cases[n]=asset(n,x,y,z,a)
 else:b.ops.object.collection_instance_add(collection=cases[n].name,location=(x,y,z),rotation=(0,0,a));b.context.object.name=n
for side in [-1,1]:
 for y in [3.0,6.42]:fixture('Island',side*5,y,.045,pi/2)
 for y in [2.2,5.32]:fixture('Pedestal',side*2.48,y)
for x in [-6.37,-5.16,-3.95,1.38,2.59]:fixture('Counter',x,7.9,.045 if x<0 else 0)
fixture('Pedestal',0,5.33)
start('07 Register and alarm')
# The cabinet ends at the underside of the brass to avoid coplanar faces.
B(3.83,7.9,.525,1.24,.7,1.05,green)
B(3.83,7.9,1.075,1.27,.74,.05,brass)
importprop('CornerShop',5.36,8.07,0,pi,'Till')
importprop('CornerShop',5.36,8.07,0,pi,'Drawer')
B(4.18,8.313,.958,.19,.135,.035,black)
importprop('SilentAlarm',4.18,8.312,.937,pi)
for o in b.context.selected_objects:
 if not o.parent:o.matrix_world=Matrix.Translation((4.18,8.312,.937))@Matrix.Rotation(pi,4,'X')@Matrix.Translation((-4.18,-8.312,-.937))@o.matrix_world
B(3.83,7.555,1.555,.48,.1,.165,black);text('ROYALE',3.83,7.496,1.555,.093,gold)
start('08 Security cameras')
for x in [-6.88,4.55]:importprop('SecurityCamera',x,9.88,2.82,pi)
importprop('SecurityCamera',-7.82,5,2.84,-pi/2)
sys.dont_write_bytecode=True
sys.path.insert(0,str(base))
from targets import attach
attach()
start('09 Review cameras')
shot('Interior',(-.65,.94,1.61),(.68,7.9,1.42),18)
shot('Security',(2.24,5.74,1.6),(4.38,9.72,1.6),24)
save('RoyaleShowroom')
# A separate corridor module. The front wall and doors belong to the showroom.
exec((base/'rear.py').read_text())
start('12 Review')
shot('Restroom',(-.46,12.39,1.58),(-.45,15.23,1.26),19)
shot('Supplies',(2.86,12.32,1.59),(2.73,15,1.31),19)
shot('Hallway',(-2.05,10.42,1.59),(2.58,12.3,1.54),18)
shot('Office',(5.47,12.35,1.53),(6.28,14.9,1.31),17)
shot('Cashier',(4.73,9.28,1.34),(3.81,8.12,1.18),21)
save('RoyaleAssembly')
# Temporary section cut for the review only.
import bmesh
for c in ['04 Street front','05 Lighting']:b.data.collections[c].hide_render=True
for o in list(s.objects):
 if any(c.name.startswith('Royale') for c in o.users_collection) and o.type in ['MESH','FONT']:
  if o.matrix_world.translation.z>1.21 and o.dimensions.z<1.65:o.hide_render=True
  elif o.dimensions.z>1.65:
   o.scale.z*=.31;o.location.z*=.31
  continue
 if o.type=='LIGHT':continue
 if o.type=='FONT' and o.location.z>1.6:o.hide_render=True
 if o.type!='MESH':continue
 if 'security' in o.name.lower() or o.name.startswith(('CameraBody','WallBracket','PanJoint','TiltJoint','Lens','Fluorescent','Ceiling')):o.hide_render=True
 if o.name.startswith(('Washroom','Restroom','Janitor','OfficeFront','Entrance','StaffDoor','EntryTrim','LeftWall','RightWall')):
  m=bmesh.new();m.from_mesh(o.data)
  bmesh.ops.bisect_plane(m,geom=list(m.verts)+list(m.edges)+list(m.faces),plane_co=o.matrix_world.inverted()@Vector((0,0,1.1)),plane_no=o.matrix_world.to_3x3().transposed()@Vector((0,0,1)),clear_outer=True)
  m.to_mesh(o.data);m.free()
 if any(c.name in ['02 Wall bays','03 Staff locks','10 Staff hall','08 Security cameras'] for c in o.users_collection):
  if o.matrix_world.translation.z>1.1 and o.dimensions.z<1.6:o.hide_render=True
  elif o.dimensions.z>1.6:
   o.scale.z*=.31;o.location.z*=.31
B(0,7.8,-.19,50,50,.08,black)
for x in [-5,0,5]:
 for y in [3,8,14]:light(x,y,8,640,5)
shot('Cutaway',(5,-16,25),(0,7.63,.42),21.7,True)
shot('Plan',(0,7.84,26),(0,7.84,0),18.35,True)

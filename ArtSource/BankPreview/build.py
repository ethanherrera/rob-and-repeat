"""Run blender -b -t 3 --factory-startup --python-exit-code 1 -P ArtSource/BankPreview/build.py -- from repo root."""
from pathlib import Path
import sys
from mathutils import Matrix,Vector
root=Path.cwd()
dest=root/'ArtSource/BankPreview'
base=root/'ArtSource/Jewelry/Showroom'
lib=(base/'build.py').read_text()
exec(lib[lib.index('exec((base.parent'):lib.index("start('01 Limestone")])
s.unit_settings.system='METRIC'
s.cycles.samples=5
s.cycles.max_bounces=5
s.cycles.transparent_max_bounces=12
s.render.resolution_percentage=100
def B(x,y,z,w,d,h,m,r=.003):
 mesh=b.data.meshes.new('Block')
 mesh.from_pydata([(i*w/2,j*d/2,k*h/2) for k in (-1,1) for j in (-1,1) for i in (-1,1)],[],[(0,2,3,1),(4,5,7,6),(0,1,5,4),(1,3,7,5),(3,2,6,7),(2,0,4,6)])
 o=b.data.objects.new('Block',mesh);b.context.collection.objects.link(o);o.location=x,y,z;mesh.materials.append(m)
 if r>.006:
  mod=o.modifiers.new('Edge','BEVEL');mod.width=r;mod.segments=2
 return o
start('01  Banking hall')
B(0,7,-.11,22,14,.20,stone)
for i in range(22):
 for j in range(14):B(i-10.5,j+.5,-.025,.992,.992,.05,ivory if (i+j)%2 else paper)
def rug(x,y,w,d,col):
 for i,m in enumerate([black,brass,col]):B(x,y,.005+.009*i,w-i*.09,d-i*.09,.01,m)
rug(0,5.8,3.1,11.6,velvet)
rug(0,12.75,21.95,2.35,velvet)
for a in [-1,1]:
 rug(a*5.1,6.45,6,4.8,green)
 for x in (1.7,8.34):B(x*a,5.8,.008,.045,11.6,.01,brass)
 B(11*a,7,1.68,.14,14,3.36,green)
 for y in (1.5,4.3,7.1,9.9,12.65):
  B(10.91*a,y,1.74,.055,2.53,2.96,brass)
  B(10.86*a,y,1.74,.07,2.46,2.89,oak)
  B(10.81*a,y,1.92,.05,2.24,1.8,ivory)
  B(10.74*a,y,2.94,.15,2.2,.045,lit)
 for x in (1.78,8.38):post(x*a,8.52)
 for x in (1.78,8.38):post(x*a,11.42)
 wall(4.39*a,11.5,5.22);door(7.62*a,11.5,1.18,"TELLERS");wall(8.29*a,11.5,.16)
 B(a*4.39,11.4,2.03,4.7,.12,1.55,brass);B(a*4.39,11.32,2.03,4.59,.06,1.44,black)
 text('R O Y A L E',a*4.39,11.25,2.19,.51,gold);text('B A N K   &   T R U S T',a*4.39,11.25,1.75,.19,cream)
 door(a*9.5,11.5,1.22,'STAFF')
 for x,w in [(8.62,.51),(10.56,.89)]:wall(a*x,11.5,w)
 for x in (1.8,8.36):
  B(a*x,10, .51,.12,2.9,1.02,green);B(a*x,10,1.04,.16,2.9,.07,brass)
  B(a*x,10,1.73,.04,2.9,1.32,glass)
wall(-10.71,14,.58)
B(-10.5,15.85,1.67,.16,3.7,3.34,green)
start('02  Teller counters')
for a in [-1,1]:
 for i in range(3):
  x=a*(2.88+2.2*i);y=8.55
  B(x,y,.556,2.19,.83,1.06,green,.018)
  B(x,y-.42,.56,2,.04,.79,brass);B(x,y-.45,.56,1.94,.025,.73,oak)
  B(x,y-.47,.56,1.81,.018,.61,green)
  B(x,y,1.087,2.2,.95,.07,brass,.014)
  B(x,y,1.133,2.19,.93,.036,cream,.01)
  B(x,y-.14,1.89,2.14,.03,1.06,glass)
  for side in (-1,1):B(x+side*1.07,y-.14,1.79,.055,.06,1.35,brass)
  B(x,y-.14,2.46,2.2,.16,.27,green);B(x,y-.14,2.61,2.2,.18,.036,gold)
  text('0'+str(3-i if a<0 else 4+i),x,y-.23,2.465,.216,lit)
  B(x+.4,y-.27,1.161,.56,.37,.02,black)
  B(x+.4,y-.29,1.174,.39,.26,.008,paper)
  cyl(x-.18,y+.98,.34,.05,.6,brass);cyl(x-.18,y+.98,.08,.31,.09,black)
  B(x-.18,y+.98,.64,.6,.55,.15,wine,.06);B(x-.18,y+1.19,.99,.57,.12,.63,wine,.055)
 for u in [2.85,5.05,7.25]:
  for j in range(3):
   y=4.7+j*1.2
   cyl(u*a,y,.084,.156,.09,brass);cyl(u*a,y,.51,.035,.83,gold);bead(u*a,y,.95,.083,gold)
   if j<2 and (u!=5.05 or j==1):B(u*a,y+.6,.84,.036,1.2,.087,wine)
start('03  Lobby furniture')
for a in [-1,1]:
 x=a*5.03
 rug(x,2.25,5.4,2.4,velvet)
 for dx in [-1.89,-1.04,1.04,1.89]:
  u=x+dx
  B(u,2.45,.25,.76,.68,.32,oak,.036);B(u,2.42,.47,.76,.74,.17,wine,.065)
  B(u,2.79,.76,.78,.16,.78,wine,.055)
  for k in [-1,1]:B(u+k*.36,2.43,.565,.075,.69,.25,wood,.02)
 cyl(x,2.42,.29,.18,.49,brass);cyl(x,2.42,.56,.46,.08,wood)
 for i in range(3):B(x+.04*i,2.4,.615+i*.012,.25,.34,.012,paper).rotation_euler.z=.26*i
 for y in (4.65,6.5):
  before=set(b.context.collection.objects)
  x=a*10.25
  B(x,y,.96,1.48,.78,1.92,green,.045);B(x,y-.414,1.14,1.3,.06,1.25,brass)
  B(x,y-.46,1.14,1.23,.06,1.18,black);B(x,y-.50,1.38,.89,.04,.51,edge)
  B(x,y-.525,1.38,.83,.019,.46,green);text('R',x,y-.553,1.4,.34,gold)
  B(x,y-.53,.78,.67,.07,.11,silver)
  B(x,y-.57,.78,.56,.04,.05,black);text('ATM',x,y-.417,1.845,.137,lit)
  B(x,y-.56,1,.82,.24,.07,stone)
  for k in range(5):B(x-.21+.103*k,y-.59,1.043,.076,.085,.019,black)
  delta=Matrix.Translation((x,y,0))@Matrix.Rotation(-a*pi/2,4,'Z')@Matrix.Translation((-x,-y,0))
  b.context.view_layer.update()
  for ob in set(b.context.collection.objects)-before:ob.matrix_world=delta@ob.matrix_world
start('04  Windows and main entrance')
for a in [-1,1]:
 B(6.18*a,0,1.6,9.64,.05,3.2,glass)
 for x in [1.36,3.73,6.1,8.48,10.91]:post(x*a,0)
 B(a*.68,0,1.35,1.32,.04,2.7,glass);B(a*.09,0,1.35,.07,.12,2.7,brass)
 B(a*.23,-.1,1.22,.045,.07,.66,gold)
 B(6.18*a,0,.24,9.64,.19,.48,green)
B(0,0,3.15,22.17,.36,.88,green);B(0,-.19,2.77,22.12,.07,.062,gold)
text('R O Y A L E    B A N K',0,-.205,3.16,.65,lit)
ceiling=start('05  Ceiling')
B(0,7,3.49,22,14,.18,ivory)
for x in [-9,-5,0,5,9]:
 for y in [2.4,6,10,12.9]:
  B(x,y,3.32,1.55,.52,.09,brass);B(x,y,3.26,1.46,.43,.04,lit)
start('06  Interior lights')
for x in [-9,-5,0,5,9]:
 for y in [2.4,6,10,12.9]:light(x,y,3.17,145 if x else 185,3)
start('07  Shop hardware')
for a in [-1,1]:
 importprop('SecurityCamera',a*8.7,11.35,2.8,pi)
 importprop('SilentAlarm',a*5.2,8.94,1.162,pi)
importprop('CornerShop',1.53,.17,0,pi,'Till')
till=b.context.selected_objects[0]
for i,x in enumerate([-7.28,-5.08,-2.88,2.88,5.08,7.28]):
 o=till.copy();b.context.collection.objects.link(o);o.location+=Vector((x-.34,8.71,.052))
b.data.objects.remove(till,do_unlink=True)
def append(name,file,x,y,exclude=()):
 c=start(name)
 with b.data.libraries.load(str(root/'ArtSource'/file),link=False) as (a,z):z.objects=a.objects
 for o in z.objects:
  if o.type=='CAMERA' or o.name.split('.')[0] in exclude:continue
  c.objects.link(o)
  if not o.parent:o.location+=Vector((x,y,0))
  o['source_blend']=file
 return c
vault=append('08  Royale Reserve','Vault/RoyaleVault.blend',0,14)
for x in [-2,2]:light(x,15.65,3.13,165,2.5)
for n,x in [('RoyaleRestroom',-8.52),('RoyaleJanitor',-5.21),('RoyaleOffice',5.7)]:
 append(n,'Jewelry/Showroom/'+n+'.blend',x,14.1 if n=='RoyaleOffice' else 14)
append('09  Processing','Garage/Banana/BananaDesk.blend',9.25,16.7)
B(9.3,15.85,-.07,3.4,3.7,.14,ivory);wall(9.3,17.64,3.4);wall(8.02,14,.84);wall(10.32,14,1.36);door(9.04,14,1.2,'ACCOUNTS')
B(11,15.85,1.68,.14,3.7,3.36,green);B(9.3,15.85,3.43,3.4,3.7,.14,ivory);light(9.2,15.85,3.12,175,2.5)
start('10  Studio')
B(0,8,-.3,180,180,.15,black)
s.render.image_settings.file_format='PNG'
def camera(name,pos,target,lens,ortho=False):
 b.ops.object.camera_add(location=pos);o=b.context.object;o.name=name;o.rotation_euler=(Vector(target)-Vector(pos)).to_track_quat('-Z','Y').to_euler()
 if ortho:o.data.type='ORTHO';o.data.ortho_scale=lens
 else:o.data.lens=lens
 return o
overview=camera('Branch cutaway',(3,-15,39),(0,8.7,1.24),29.6,True)
lobby=camera('Lobby',(-1.13,1.35,1.62),(.3,10,1.53),19)
counter=camera('Tellers',(-1.28,5.58,1.62),(-4.52,8.79,1.46),23)
def render(cam,w,h):
 s.camera=cam;s.render.resolution_x=w;s.render.resolution_y=h;s.render.filepath=str(dest/('Vault.png' if cam==reserve else 'Cutaway.png' if cam==overview else cam.name+'.png'))
 b.ops.render.render(write_still=True)
for ob in s.objects:
 if ob.type=='LIGHT' and ob.location.z<.1:ob.hide_render=True
reserve=camera('Reserve',(.47,11.75,1.62),(0,15.9,1.34),24)
s.camera=lobby;s.render.resolution_x=1500;s.render.resolution_y=850
b.ops.file.pack_all();b.ops.wm.save_as_mainfile(filepath=str(dest/'RoyaleBank.blend'),compress=True)
def cut():
 for o in list(s.objects):
  if o.type=='LIGHT':o.hide_render=True
  if o.type not in ('MESH','FONT'):continue
  if o.users_collection[0].name in ('05  Ceiling','04  Windows and main entrance') or o.name=='Roof':o.hide_render=True
  if o.matrix_world.translation.z>3.05 and o.dimensions.z<.65:o.hide_render=True
 for x in [-7,0,7]:light(x,7,11,1600,8)
 light(0,-3,8,1200,8)
 s.world.node_tree.nodes['Background'].inputs[1].default_value=1.1
if '--' in sys.argv:
 render(lobby,1500,850);render(counter,1440,810)
 for ob in vault.objects:
   if ob.name in ('Wheel','VaultDoor'):ob.location+=Vector((-2.2,.55,0))
 render(reserve,1440,810)
 for ob in vault.objects:
   if ob.name in ('Wheel','VaultDoor'):ob.location-=Vector((-2.2,.55,0))
cut();render(overview,1640,1280)

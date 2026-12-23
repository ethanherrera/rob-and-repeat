"""Review scene only. Append the actor and equipment collections at native scale."""
import bpy as b
from math import pi
from mathutils import Vector,Matrix
from pathlib import Path
dest=Path(__file__).resolve().parent
b.ops.wm.open_mainfile(filepath=str(dest.parent/'Sequence/ThreeStages.blend'))
b.context.preferences.filepaths.save_version=0
s=b.context.scene;s.frame_set(1)
def load(file,names):
 with b.data.libraries.load(str(dest/(file+'.blend'))) as (a,z):
  z.collections=names
 for c in z.collections:
  assert c
  s.collection.children.link(c)
 return z.collections
positions={'Teller A':(-7.28,9.11,0),'Teller B':(-5.08,9.16,-.12),'Teller C':(5.08,9.14,0),'Manager':(1.1,7.4,-.75),'Lobby guard':(-1.52,5.57,-.28),'Reserve guard':(-5.96,23.3,.28),'Operations':(-1,24.8,.8),'Records':(-1,21,2),'Client 1':(-5.18,7.74,3.35),'Client 2':(-7.27,7.75,2.86),'Client 3':(-6.18,6.27,3.52),'Client 4':(5.13,7.69,3.14),'Client 5':(3.5,5.6,2.28),'Client 6':(9.1,4.66,pi/2)}
for c in load('RoyaleCast',list(positions)):
 x,y,a=positions[c.name];o=next(o for o in c.objects if not o.parent)
 o.location=x,y,.03;o.rotation_euler.z=a+(0 if 'guard' in c.name else pi)
def install(c,x,y,z,u,v,a=0):
 delta=Matrix.Translation((x,y,z))@Matrix.Rotation(a,4,'Z')@Matrix.Translation((-u,-v,0))
 for o in c.objects:o.matrix_world=delta@o.matrix_world
rack,boxes,brochure,counter,reader=load('RoyaleFixtures',['01  Staff lockers','02  Safe deposit boxes','03  Brochure stand','06  Note counter','07  Staff reader'])
install(rack,9.82,17.32,0,-1.89,0)
install(boxes,-10.63,25.71,0,-.47,0,pi/2)
install(brochure,-2.12,3,.02,.71,0,-.45)
install(counter,-10.22,21.46,-.109,2.397,0)
install(reader,-8.62,11.32,0,2.64,.28)
# Replace only teller furniture. Preserve the existing windows, numbered signs and public trim.
for o in list(b.data.collections['02  Teller counters'].objects):
 if abs(o.location.z-.556)<.001 and abs(o.location.y-8.55)<.01:b.data.objects.remove(o,do_unlink=True)
 elif 9.4<o.location.y<9.8:o.location.y+=.58
for o in list(b.data.collections['07  Shop hardware'].objects):
 if o.name.startswith('Till'):b.data.objects.remove(o,do_unlink=True)
with b.data.libraries.load(str(dest/'Loot/RoyaleLoot.blend')) as (a,z):
 z.collections=['01  Teller cash drawer','05  Reserve']
module,reserve=z.collections
# Bring across only the bullion display. Preserve the branch's moving vault door.
stand=b.data.collections.new('Reserve bullion');s.collection.children.link(stand)
for o in list(reserve.objects):
 if o.get('loot')=='Bullion' or (abs(o.location.x-30)<.01 and 2.18<o.location.y<2.55 and o.type in ('MESH','FONT')):
  stand.objects.link(o);o.location+=Vector((-37.2,24,0))
assert sum(o.get('loot')=='Bullion' for o in stand.objects)==88
cash=next(o.data for o in module.objects if o.get('loot')=='Cash')
exec((dest/'bank_cash.py').read_text())
match_cart_cash(s.objects,cash)
for o in s.objects:
 if o.get('loot')=='Cash':o.data=cash
for o in list(module.objects):
 if o.get('original_window') or o.type=='FONT' and o.data.body=='05':module.objects.unlink(o)
for i,x in enumerate([-7.28,-5.08,-2.88,2.88,5.08,7.28]):
 b.ops.object.collection_instance_add(collection=module.name,location=(x,8.55,0),rotation=(0,0,pi))
 b.context.object.name='Staff drawer %02d'%(i+1)
s.frame_set(1)
def cam(name,pos,target,lens):
 b.ops.object.camera_add(location=pos);o=b.context.object;o.name=name;o.rotation_euler=(Vector(target)-Vector(pos)).to_track_quat('-Z','Y').to_euler();o.data.lens=lens;return o
s.cycles.samples=5;s.cycles.use_denoising=True;s.render.resolution_percentage=100
s.render.resolution_x=1440;s.render.resolution_y=810
s.camera=cam('Bank floor',(-1.24,2.81,1.62),(-3.68,8.6,1.42),20)
s.render.filepath=str(dest/'Branch.png')
b.ops.file.pack_all();b.ops.wm.save_as_mainfile(filepath=str(dest/'RoyaleReview.blend'),compress=True)
b.ops.render.render(write_still=True)
src=(dest.parent/'backrooms.py').read_text()
overview=cam('Cutaway',(3,-3,56),(0,13.8,1.25),32.7)
overview.data.type='ORTHO';overview.data.ortho_scale=32.7
def light(x,y,z,w,r):
 b.ops.object.light_add(type='AREA',location=(x,y,z));o=b.context.object;o.data.energy=w;o.data.size=r
exec(src[src.index('for o in list(s.objects):',src.index('overview=camera(')):src.index('render(overview,1480')])
s.camera=overview;s.render.resolution_x=1080;s.render.resolution_y=1200;s.render.filepath=str(dest/'Overview.png')
b.ops.render.render(write_still=True)

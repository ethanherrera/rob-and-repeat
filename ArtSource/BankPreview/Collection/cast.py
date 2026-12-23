"""Run in Blender from the repository root."""
from pathlib import Path
src=Path('ArtSource/Cashier/lineup.py').read_text()
exec(src[:src.index('out=root')])
out=root/'ArtSource/BankPreview/Collection'
exec(src[src.index('b.ops.wm.read_factory'):src.index('names=')])
b.context.preferences.filepaths.save_version=0
s.cycles.samples=3
def sw(c):
 m=b.data.materials.get('Bank '+c)
 if not m:
  m=b.data.materials.new('Bank '+c);m.diffuse_color=tuple(((v/255+.055)/1.055)**2.4 for v in bytes.fromhex(c))+(1,)
  m.node_tree.nodes["Principled BSDF"].inputs[0].default_value=m.diffuse_color
 return m
def trim(parent,x,y,z,w,d,h,col,angle=0):
 b.ops.mesh.primitive_cube_add(size=1,location=(x,y,z))
 o=b.context.object;o.name='Tailoring';o.scale=w,d,h;o.rotation_euler.y=angle;o.data.materials.append(sw(col))
 o.parent=parent;o.matrix_parent_inverse=parent.matrix_world.inverted()
 return o
A='RoyaleAssociate'
names=[A+'WomanA',A+'A',A+'WomanB',A+'B','CustomerWomanC',A+'A','PatrolOfficer','PatrolOfficerWoman','CustomerWomanA','Cashier','CustomerWomanB',A+'B','CustomerWomanC','CashierWoman']
roles=['Teller A','Teller B','Teller C','Manager','Operations','Records','Lobby guard','Reserve guard']+['Client '+str(i+1) for i in range(6)]
for i,name in enumerate(names):
 guard=i in (6,7)
 path=root/'Assets'/('Resources' if guard else 'Robbery/Cashier')/(name+'.fbx')
 b.ops.import_scene.fbx(filepath=str(path),use_anim=False)
 objs=list(b.context.selected_objects)
 group=b.data.collections.new(roles[i]);s.collection.children.link(group)
 pivot=b.data.objects.new(roles[i],None);s.collection.objects.link(pivot)
 before=set(b.data.objects)
 for o in objs:
  if not o.parent:o.parent=pivot
  n=o.name.split('.')[0]
  if n in ['Smile','OpenMouth','StunGun'] or guard and n in [k+('B' if i==6 else 'A') for k in ['Head','ForearmL','ForearmR']]:
   o.hide_render=True;o.hide_set(True)
  if o.type!='MESH':continue
  for slot in o.material_slots:
   c=slot.material.name.split('.')[0].replace('Swatch_','')
   if guard:c={'315477':'2F6159','1A304D':'182E31','517698':'42897A','F0B946':'F5BD50'}.get(c,c)
   elif c in ['152438','462436','205451','101C29','4D2538'] or n=='Torso' and i<6 and slot.material==o.data.materials[1]:
    c=('F8E9CF' if n.startswith('Sleeve') else '176052') if i<3 else '143D39' if i==3 else 'ECE3CF' if i<6 else ['B94E33','3D638A','D19738','643652','417C77','B65B72'][i-8]
   slot.material=sw(c)
 b.context.view_layer.update()
 def get(n):return next(o for o in objs if o.name.split('.')[0]==n)
 if not guard:
  import bmesh
  t=get('Torso')
  bm=bmesh.new();bm.from_mesh(t.data)
  bmesh.ops.delete(bm,geom=[f for f in bm.faces if f.material_index in (4,5,8)],context='FACES')
  bm.to_mesh(t.data);bm.free()
 if i<6:
  t=get('Torso')
  if i in (4,5):
   for a in [-1,1]:trim(t,a*.049,.193,1.403,.017,.014,.237,'156352',a*.42)
   trim(t,0,.2,1.244,.088,.014,.11,'174639')
   trim(t,0,.21,1.235,.073,.008,.069,'FFF3D7')
   trim(t,0,.217,1.242,.038,.005,.028,'CF8F43')
  else:
   trim(t,-.132,.192,1.392,.105,.019,.047,'F6BF56')
   trim(t,-.132,.204,1.392,.068,.006,.009,'724728')
   if i==3:
    trim(t,0,.2,1.33,.058,.021,.32,'DCA34D')
    trim(t,0,.204,1.489,.055,.026,.055,'FFCB66',.785)
    for a in [-1,1]:trim(t,a*.082,.19,1.402,.056,.017,.279,'24534B',a*.43)
 if i in (1,4,10):
  t=get('Head')
  for a in (-1,1):
   for v in (-1,1):
    trim(t,a*.065,.182,1.72+v*.039,.112,.014,.009,'322B30')
    trim(t,a*.065+v*.052,.182,1.72,.009,.014,.078,'322B30')
  trim(t,0,.182,1.735,.029,.016,.01,'322B30')
 if guard:
  t=get('Uniform')
  trim(t,0,-.205,1.34,.27,.022,.079,'122628')
  b.ops.object.text_add(location=(0,-.22,1.34),rotation=(pi/2,0,0))
  o=b.context.object;o.data.body='ROYALE';o.data.align_x='CENTER';o.data.align_y='CENTER';o.data.size=.054;o.data.materials.append(sw('FFCD64'));o.parent=t;o.matrix_parent_inverse=t.matrix_world.inverted()
 for o in objs+[pivot]+list(set(b.data.objects)-before):
  for col in list(o.users_collection):col.objects.unlink(o)
  group.objects.link(o)
 row=0 if i<4 else 1 if i<8 else 2
 pivot.rotation_euler.z=(0 if guard else pi)+[.31,.12,-.22,-.34,.3,-.24,.25,-.34,.31,.2,.12,-.15,-.3,-.37][i]
 pivot.location=((i-(1.5,5.5,10.5)[row])*.93,row*9,0)
exec(src[src.index('b.ops.mesh.primitive_plane_add'):src.index('s.camera.data.ortho_scale')])
floor.node_tree.nodes['Principled BSDF'].inputs[0].default_value=floor.diffuse_color
s.world.node_tree.nodes['Background'].inputs[0].default_value=(.26,.32,.38,1)
lights=[o for o in s.objects if o.type=='LIGHT']
s.render.resolution_percentage=100
for j,title in enumerate(['Staff','Team','Visitors']):
 for k,role in enumerate(roles):b.data.collections[role].hide_render=(0 if k<4 else 1 if k<8 else 2)!=j
 for o in lights:
  if j:o.location.y+=9
 s.camera.location.y=-15+j*9
 s.camera.data.ortho_scale=4.1 if j<2 else 6
 s.render.resolution_x=1560 if j<2 else 2000;s.render.resolution_y=895 if j<2 else 798
 s.render.filepath=str(out/(title+'.png'))

 b.ops.render.render(write_still=True)

for role in roles:b.data.collections[role].hide_render=False
for o in lights:o.location.y-=18
s.camera.location.y=-15
s.camera.data.ortho_scale=4.1
s.render.resolution_x=1560;s.render.resolution_y=895
b.ops.wm.save_as_mainfile(filepath=str(out/'RoyaleCast.blend'),compress=True)

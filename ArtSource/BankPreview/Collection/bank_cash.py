"""Shared Blender instance of DroppedItem's Resources/CornerShop Bundle0."""
def load_cash():
 importprop('CornerShop',0,0,0,pi,'Bundle0')
 ob=b.context.selected_objects[0]
 b.context.view_layer.update()
 mesh=ob.data
 mesh.transform(ob.matrix_world)
 v=[p.co.copy() for p in mesh.vertices]
 low=Vector([min(p[i] for p in v) for i in range(3)])
 high=Vector([max(p[i] for p in v) for i in range(3)])
 assert (high-low-Vector((.16,.205,.069))).length<.001
 mesh.transform(Matrix.Translation(Vector((-(low.x+high.x)/2,-(low.y+high.y)/2,-low.z))))
 mesh.name='CornerShop Bundle0'
 b.data.objects.remove(ob,do_unlink=True)
 return mesh
def pack(x,y,z,parent=None):
 o=b.data.objects.new('Cash',cash_mesh);b.context.collection.objects.link(o)
 o.location=x,y,z;o['loot']='Cash';o['source']='CornerShop/Bundle0'
 if parent:o.parent=parent;o.location-=parent.location
 return o

def match_cart_cash(objects,mesh):
 for o in objects:
  if o.name.startswith(('EastBundle','WestBundle')):
   o.data=mesh;o.location.z-=.0345;o['source']='CornerShop/Bundle0';o['loot']='Cash'

def rig(name,x,y,z):
 o=b.data.objects.new(name,None);b.context.collection.objects.link(o);o.location=x,y,z;o.empty_display_size=.04
 return o
def bind(o,p):
 o.parent=p;o.location-=p.location

def bar(x,y,z):
 c=b.context.collection
 if c.name not in ('02  Large safe','02  Small safe','05  Reserve'):
  raise ValueError('Gold belongs in a safe or vault')
 mesh=b.data.meshes.get('Royale Gold Bar')
 if mesh is None:
  with b.data.libraries.load(str(dest/'GoldBar.blend')) as (a,zdata):
   zdata.meshes=['Royale Gold Bar']
  mesh=zdata.meshes[0]
 o=b.data.objects.new('GoldBar',mesh);c.objects.link(o);o.location=x,y,z;o['loot']='Bullion'

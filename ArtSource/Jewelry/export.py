"""Run with blender -b ArtSource/Jewelry/Showroom/RoyaleAssembly.blend -P ArtSource/Jewelry/export.py"""
import bpy as b, json,re,uuid,shutil
from pathlib import Path
from collections import defaultdict
src=Path(__file__).parent
dest=Path.cwd()/'Assets/Resources'
def meta(path,template=None):
 p=Path(str(path)+'.meta')
 if not p.exists():
  data=Path(str(template)+'.meta').read_text() if template else 'fileFormatVersion: 2\nguid: 0\n'
  p.write_text(re.sub('guid: [a-f0-9]+','guid: '+uuid.uuid4().hex,data,count=1))
def bake(name,objects,origin=(0,0)):
 b.context.view_layer.update()
 deps=b.context.evaluated_depsgraph_get()
 groups=defaultdict(lambda:([],[],[]))
 for obj,group in objects:
  if obj.type not in ('MESH','FONT'):continue
  o=obj.evaluated_get(deps);m=o.to_mesh()
  v,f,c=groups[group];offset=len(v)
  for vert in m.vertices:
   x,y,z=o.matrix_world@vert.co;v.append((origin[0]-x,origin[1]-y,z))
  for face in m.polygons:
   f.append(tuple(offset+i for i in face.vertices))
   code=m.materials[face.material_index].name.split('.')[0].removeprefix('Swatch_') if m.materials else '292C31'
   c.append(code if re.fullmatch('L?[0-9a-fA-F]{6}',code) else '292C31')
  o.to_mesh_clear()
 b.ops.object.select_all(action='DESELECT')
 for key,(v,f,c) in groups.items():
  mesh=b.data.meshes.new(key);mesh.from_pydata(v,[],f)
  obj=b.data.objects.new(key,mesh);b.context.scene.collection.objects.link(obj);obj.select_set(True)
  colors=list(dict.fromkeys(c))
  for code in colors:
   n='Swatch_'+code;mesh.materials.append(b.data.materials.get(n) or b.data.materials.new(n))
  for p,col in zip(mesh.polygons,c):p.material_index=colors.index(col)
  mesh.update()
 path=dest/(name+'.fbx')
 b.ops.export_scene.fbx(filepath=str(path),use_selection=True,object_types={'MESH'},axis_forward='-Z',axis_up='Y',bake_anim=False)
 meta(path,dest/'Rooms/MarketSales.fbx')
 for o in list(b.context.selected_objects):b.data.objects.remove(o,do_unlink=True)
for room,x,y in [('Showroom',0,0),('Hall',2.79,10),('Office',6.1,12.1),('Restroom',-.52,12),('Janitor',2.79,12)]:
 name='Royale'+room
 cols=[c for c in b.data.collections if c.name[:2] in ('01','02','03','04','05','07','08')] if room=='Showroom' else [b.data.collections[name]]
 parts=[]
 glazing=[]
 for col in cols:
  for o in col.objects:
   if o.name.split('.')[0] in ['Till','Drawer','Door','KeyCylinder','Handle','Housing'] or (o.parent and o.parent.name=='SafeSmall'):continue
   key='Architecture'
   # Split each source sheet at the four openings between the facade posts.
   if col.name.startswith('04 Street front') and abs(o.dimensions.x-6.92)<.01 and abs(o.dimensions.z-1.88)<.01:
    sign=-1 if o.location.x<0 else 1
    side='Left' if sign<0 else 'Right'
    for bay in range(4):
     pane=o.copy()
     b.context.scene.collection.objects.link(pane)
     pane.location.x=sign*(1.09+(bay+.5)*1.72)
     pane.scale.x*=(1.72-.23)/o.dimensions.x
     glazing.append(pane)
     parts.append((pane,f'StreetPane{side}{bay+1}'))
    continue
   if o.parent and ' hinge' in o.parent.name:key=o.parent.name.replace(' hinge','Leaf').replace('.001','B')
   parts.append((o,key))
 bake('Rooms/'+name,parts,(x,y))
 for pane in glazing:b.data.objects.remove(pane,do_unlink=True)
 path=dest/'Rooms'/(name+'.room.json');data=json.loads((src/'Showroom'/path.name).read_text())
 if room=='Showroom':
  data['routes']=[dict(stops=[dict(x=a,z=z,yaw=angle) for a,z,angle in route]) for route in [
   [(-5,9,0),(-3.7,9,0)],[(3.65,2,90),(3.65,6,-90)],[(-3.7,6,90),(-3.7,2,-90)],[(1.35,4,90),(1.35,1,-90)]]]
  for box in data['solids']:
   box['height']-=dict(Island=.34,Pedestal=.47,Counter=.33).get(box['label'],0)
 path.write_text(json.dumps(data,indent=2)+'\n');meta(path)
studio=(src/'studio.py').read_text()
exec(studio[:studio.index('for i,n in enumerate(')]+studio[studio.index('def shard'):studio.index("for i,n in enumerate(['Pedestal'")])
names=['Solitaire','Emerald','Royale','Ruby','Bangle','Pearls']
for idx,name in enumerate(names):
 piece(idx,0,0,0)
 bake('Jewel'+name,[(o,'Piece') for o in s.objects])
 b.ops.object.select_all(action='SELECT');b.ops.object.delete()
 path=dest/'JobUI'/(name+'.png');shutil.copyfile(src/path.name,path);meta(path,dest/'JobUI/Duffle.png')
makepiece=piece
def piece(i,*args):
 before=set(s.objects);makepiece(i,*args)
 for o in set(s.objects)-before:o['part']='Loot'+str(len(items))+names[i]
 items.append(i)
for idx,name in enumerate(['Pedestal','Counter','Island']):
 items=[];display(idx)
 parts=[];pane=0
 for o in s.objects:
  key=o.get('part','Cabinet')
  if o.active_material==glass:key='Glass'+str(pane);pane+=1
  parts.append((o,key))
 assert pane==5
 bake('Case'+name,parts)
 b.ops.object.select_all(action='SELECT');b.ops.object.delete()
script=(src.parent/'store.py').read_text()
exec(script[:script.index('# Floor, walls')])
exec(script[script.index("group='Till'"):script.index('# Clerk')])
group='Street'
box(0,-.051,0,32,.1,36,'595359')
for x in [-10,-7,-4,4,7,10]:box(x,.002,-9,.09,.004,4,'EBD7AC')
for side in [-1,1]:
 for i in range(-3,4):
  h=rng.uniform(4,10)
  for a,z in [(side*17,5*i),(i*5,side*18)]:
   box(a,h/2,z,4.9,h,4,'373444')
   for j in range(1,int(h),2):
    for u in [-1,0,1]:box(a+u,j,z-side*2.01,.6,.85,.03,'LFBA875' if rng.random()<.4 else '544859')
exec(script[script.index('# Continuous sunset'):script.index('out=Path')])
exec((src.parent/'room_export.py').read_text())
export_site('RoyaleSite',{})
meta(dest/'RoyaleSite.fbx',dest/'EightTwelve.fbx')

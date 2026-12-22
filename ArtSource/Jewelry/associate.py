"""Run from project root via blender -b -P ArtSource/Jewelry/associate.py"""
import bpy as b,uuid,re
from pathlib import Path
from mathutils import Vector
assets=Path.cwd()/'Assets'
def guid(p,template):
 meta=Path(str(p)+'.meta')
 if not meta.exists():
  meta.write_text(re.sub('guid: [a-f0-9]+','guid: '+uuid.uuid4().hex,Path(str(template)+'.meta').read_text(),count=1))
 return re.search('guid: (\w+)',meta.read_text())[1]
for suffix,suit,skin,hair in [('A','152438','B87552','281B1A'),('B','462436','774531','1F1923')]:
 b.ops.wm.open_mainfile(filepath=str(Path.cwd()/'ArtSource/Cashier/Cashier.blend'))
 b.context.scene.frame_set(1)
 for a,c in [('205451',suit),('123C38','101621'),('D96532','DBAE57'),('A96545',skin),('30242A',hair)]:
  b.data.materials['Swatch_'+a].name='Swatch_'+c
 torso=b.data.objects['Torso']
 b.ops.object.select_all(action='DESELECT')
 torso.select_set(True)
 for name,points,depth,code in [
 ('Shirt',[(-.104,1.51),(0,1.22),(.104,1.51)],.177,'FFF2D6'),
 ('Tie',[(-.026,1.48),(0,1.44),(-.025,1.31),(0,1.25),(.025,1.31),(0,1.44),(.026,1.48)],.182,'AD7931'),
 ('Pin',[(.113,1.38),(.113,1.412),(.198,1.412),(.198,1.38)],.18,'F7CB70')]:
  m=b.data.meshes.new(name);m.from_pydata([(x,depth,z) for x,z in points],[],[tuple(reversed(range(len(points))))])
  m.materials.append(b.data.materials.new('Swatch_'+code));obj=b.data.objects.new(name,m);b.context.scene.collection.objects.link(obj);obj.select_set(True)
 b.context.view_layer.objects.active=torso;b.ops.object.join()
 name='RoyaleAssociate'+suffix
 model=assets/('Robbery/Cashier/'+name+'.fbx')
 b.ops.export_scene.fbx(filepath=str(model),apply_scale_options='FBX_SCALE_UNITS',object_types={'MESH'},axis_forward='-Z',axis_up='Y',bake_anim=False,use_triangles=True)
 mid=guid(model,assets/'Resources/Rooms/MarketSales.fbx')
 template=assets/'Resources/CashierActor.prefab';prefab=assets/('Resources/'+name+'.prefab')
 prefab.write_text(template.read_text().replace('6839f9408cad4434cbe170496c653df8',mid).replace('value: CashierActor','value: '+name)+'  jewelryWorker: 1\n')
 guid(prefab,template)

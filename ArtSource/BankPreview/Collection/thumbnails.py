"""Render just the standalone pickup meshes from loot.py."""
from pathlib import Path
srcLoot=Path('ArtSource/BankPreview/Collection/loot.py').read_text()
exec(srcLoot[:srcLoot.index("exec((dest.parent/'teller.py")])
s.render.film_transparent=True;s.render.resolution_x=s.render.resolution_y=512
s.camera=camera('Inventory',(.14,-.34,.29),(0,0,.025),.204,True)
light(-.18,-.2,.42,3,.32);light(.3,.18,.36,4,.22)
def sculpt(x,y,z,parent=None):
 p=rig('Gold ingot',x,y,z);p['loot']='Bullion'
 o=B(x,y,z+.028,.151,.074,.056,gold,.008)
 for v in o.data.vertices:
  if v.co.z>0:v.co.x*=.86;v.co.y*=.8
 bind(o,p)
 for msg,dy,size in [('ROYALE',.009,.018),('999.9',-.012,.012)]:
  tag(msg,x,y+dy,z+.057,size,oak);b.context.object.rotation_euler.x=0;bind(b.context.object,p)
 if parent:bind(p,parent)

c=start('GoldBar');sculpt(0,0,0)
b.ops.object.select_all(action='DESELECT')
for o in c.objects:
 if o.type in ('FONT','MESH'):o.select_set(True)
b.context.view_layer.objects.active=next(o for o in c.objects if o.type=='MESH')
b.ops.object.convert(target='MESH')
b.ops.object.join()
o=b.context.object;o.parent=None;o.name='GoldBar';o.data.name='Royale Gold Bar';o['loot']='Bullion'
b.ops.object.origin_set(type='ORIGIN_CURSOR')
for obj in list(c.objects):
 if obj.type=='EMPTY':b.data.objects.remove(obj,do_unlink=True)
s.render.filepath=str(dest/'GoldBar.png')
b.ops.wm.save_as_mainfile(filepath=str(dest/'GoldBar.blend'),compress=True)
b.ops.export_scene.fbx(filepath=str(dest/'GoldBar.fbx'),use_selection=True,object_types={'MESH'},bake_anim=False,add_leaf_bones=False,axis_forward='-Z',axis_up='Y')
b.ops.render.render(write_still=True)

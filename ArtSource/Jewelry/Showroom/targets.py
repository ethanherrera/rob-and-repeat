"""Add a single non-rendering interaction volume to each freestanding display."""
import bpy as b
from pathlib import Path
def attach():
 for c in b.data.collections:
  kind=c.name.split(' ')[0]
  if not c.name.endswith(' display') or kind not in ('Pedestal','Counter','Island'):continue
  width,depth,z,height={'Pedestal':(.36,.36,1.14,.22),'Counter':(1.08,.46,.967,.205),'Island':(1.68,.56,.957,.205)}[kind]
  target=b.data.objects.new(kind+' JewelryStack',None)
  c.objects.link(target);target.empty_display_type='CUBE';target.empty_display_size=.5;target.scale=(width,depth,height);target.location.z=z
  target['interaction']='Hold to take jewelry';target['empty']='Case empty';target['binding']='Interact';target['loop']='JewelryLoot';target['requiresOpenSightline']=True
  target['scope']='one stack per case instance'
 cases=[o for o in b.context.scene.objects if o.instance_collection and o.instance_collection.name.endswith(' display')]
 assert len(cases)==14,len(cases)
 import json
 data=json.loads((Path(__file__).parent/'RoyaleShowroom.room.json').read_text())
 for o in cases:
  hit,=[f for f in data['fixtures'] if abs(f['x']-o.location.x)<.001 and abs(f['z']-o.location.y)<.001]
  o['stackId']=hit['stackId']
  assert len([p for p in o.instance_collection.objects if p.name.endswith('JewelryStack')])==1
 print('Verified',len(cases),'individual jewelry stacks')
if __name__=='__main__':
 base=Path(__file__).resolve().parent
 for name in ('RoyaleShowroom','RoyaleAssembly'):
  path=str(base/(name+'.blend'));b.ops.wm.open_mainfile(filepath=path);attach()
  b.context.preferences.filepaths.save_version=0;b.ops.wm.save_as_mainfile(filepath=path,compress=True)

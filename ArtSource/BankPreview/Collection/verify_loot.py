"""Run from Blender to validate the preview's shared mesh and placement rules."""
from pathlib import Path
import bpy as b
dest=Path(__file__).resolve().parent/'Loot'
b.ops.wm.read_factory_settings(use_empty=True)
b.ops.import_scene.fbx(filepath=str(dest/'GoldBar.fbx'),use_anim=False)
bar,=[o for o in b.context.scene.objects if o.type=='MESH']
assert all(abs(v-t)<.003 for v,t in zip(bar.dimensions,(.151,.074,.057))),tuple(bar.dimensions)
print('Gold FBX',tuple(bar.dimensions))
b.ops.wm.open_mainfile(filepath=str(dest/'RoyaleLoot.blend'))
s=b.context.scene
gold=[o for o in s.objects if o.get('loot')=='Bullion']
cash=[o for o in s.objects if o.get('loot')=='Cash']
assert len(set(o.data for o in gold))==len(set(o.data for o in cash))==1
assert {c.name for o in gold for c in o.users_collection}=={'02  Large safe','05  Reserve'}
assert all(o['source']=='CornerShop/Bundle0' for o in cash)
drawer=next(o for o in s.objects if o.name=='Drawer slide')
assert [o.get('loot') for o in drawer.children if o.get('loot')]==['Cash']*8
s.frame_set(1);closed=drawer.location.y;s.frame_set(70)
assert abs(closed-drawer.location.y-.495)<.001
print('Cash',len(cash),'gold',len(gold),'drawer travel',closed-drawer.location.y)

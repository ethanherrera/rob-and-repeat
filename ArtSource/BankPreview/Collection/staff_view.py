"""Check module reuse and render the unoccupied third teller station."""
from pathlib import Path
import bpy as b
from mathutils import Vector
dest=Path(__file__).resolve().parent
b.ops.wm.open_mainfile(filepath=str(dest/'RoyaleReview.blend'))
s=b.context.scene
stations=[o for o in s.objects if o.name.startswith('Staff drawer')]
assert len(stations)==6 and len({o.instance_collection for o in stations})==1
module=stations[0].instance_collection
notes=[o for o in module.objects if o.get('loot')=='Cash']
assert len(notes)==8 and all(o.data==notes[0].data for o in s.objects if o.get('loot')=='Cash')
assert not any(o.name.startswith('Till') for o in s.objects)
s.frame_set(70)
b.ops.object.camera_add(location=(-3.36,10.15,1.62))
o=b.context.object;s.camera=o;o.data.lens=28
o.rotation_euler=(Vector((-2.88,8.97,1.13))-o.location).to_track_quat('-Z','Y').to_euler()
s.render.resolution_x=1200;s.render.resolution_y=850
s.render.filepath=str(dest/'StaffView.png')
b.ops.render.render(write_still=True)

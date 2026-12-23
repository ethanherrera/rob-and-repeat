"""Export individual props from the approved garage display."""
import bpy
from pathlib import Path
here=Path(__file__).resolve().parent
out=here.parents[1]/'Assets/Resources'
bpy.ops.wm.open_mainfile(filepath=str(here/'The Collection.blend'))
# Blender may append .001 when the room already has the same swatch.
# Reuse the original color so the runtime paint resolver sees a hex code.
for material in list(bpy.data.materials):
    base=material.name.split('.')[0]
    if base.startswith('Swatch_') and base!=material.name and base in bpy.data.materials:
        material.user_remap(bpy.data.materials[base])
for original,name in [('Walnut trophy cabinet','TrophyCabinet'),('Red ledger','red_ledger'),('Royale Crown','royale_crown'),('Sealed envelope','black_envelope'),('Golden safe','golden_safe')]:
    bpy.ops.object.select_all(action='DESELECT')
    obj=bpy.data.objects[original]
    obj.location=(0,0,0)
    obj.select_set(True)
    bpy.context.view_layer.objects.active=obj
    bpy.ops.export_scene.fbx(filepath=str(out/(name+'.fbx')),use_selection=True,object_types={'MESH'},axis_forward='-Z',axis_up='Y',apply_scale_options='FBX_SCALE_UNITS',use_triangles=True,bake_anim=False)

"""Run in ThreeStages.blend. The raid supplies the digits."""
import bpy
from pathlib import Path
s=bpy.context.scene
for o in s.objects:
    if o.parent and o.parent.name.startswith('Daily seal') and o.name!='Daily Seal' and o.name!='Lemon paper':
        o.hide_render=True
s.camera=s.objects['Seal']
s.render.filepath=str(Path.cwd()/'Assets/Resources/JobUI/BankSeal.png')
bpy.ops.render.render(write_still=True)

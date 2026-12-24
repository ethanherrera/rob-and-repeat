"""Export the existing bank tool as a centered inventory pickup."""
import bpy
from pathlib import Path
from mathutils import Vector

root = Path(__file__).resolve().parents[2]
bpy.ops.wm.read_factory_settings(use_empty=True)
with bpy.data.libraries.load(str(Path(__file__).parent/'Sequence/ThreeStages.blend')) as (_, data):
    data.objects = [f'Cylinder.{i:03}' for i in range(108,120)]
for obj in data.objects:
    bpy.context.scene.collection.objects.link(obj)
    obj.location -= Vector((-5.79,15.98,1.116))
bpy.ops.export_scene.fbx(filepath=str(root/'Assets/Resources/ReserveCutters.fbx'),
                         object_types={'MESH'}, bake_anim=False, add_leaf_bones=False)

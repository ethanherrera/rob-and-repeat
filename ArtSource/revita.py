"""Run blender -b ArtSource/ReVita.blend -P ArtSource/revita.py from the project root."""
import bpy as b, os
for name, code in zip(('Porcelain','Lagoon','Graphite','Amber','Seal','Steel'),('FAF8EC','0D8178','15252C','FFAC06','FF6820','75838A')):
    b.data.materials[name].name='Swatch_'+code
for name in ('Ibuprofen','Adrenaline'):
    root=b.data.objects[name]
    root.location=(0,0,0)
    root.rotation_euler=(0,0,0)
    root.scale=(.05,)*3
    b.ops.object.select_all(action='DESELECT')
    for part in root.children:
        part.select_set(True)
    b.context.view_layer.objects.active=root.children[0]
    b.ops.object.convert(target='MESH')
    b.ops.object.join()
    b.ops.object.parent_clear(type='CLEAR_KEEP_TRANSFORM')
    b.ops.object.transform_apply(location=True,rotation=True,scale=True)
    b.ops.export_scene.fbx(filepath=os.path.abspath('Assets/Resources/'+name+'.fbx'),use_selection=True,add_leaf_bones=False,bake_anim=False)

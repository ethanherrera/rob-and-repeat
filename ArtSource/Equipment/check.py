"""Validate the exported meshes and local transforms against the source files in Blender."""
from pathlib import Path
import bpy
from mathutils import Vector
base=Path(__file__).resolve().parent
counts=dict(Wallet=4,SilentAlarm=3,SecurityCamera=5,ZipTies=5,Lockpicks=4,LockCylinder=2)
for name,n in counts.items():
    bpy.ops.wm.open_mainfile(filepath=str(base/(name+'.blend')))
    def snapshot():
        bpy.context.view_layer.update()
        result={}
        for o in bpy.context.scene.objects:
            assert o.type=='MESH' and not o.animation_data
            assert all(s.material.name.startswith('Swatch_') for s in o.material_slots)
            pts=[o.matrix_world@v.co for v in o.data.vertices]
            lo=Vector(min(v[i] for v in pts) for i in range(3))
            hi=Vector(max(v[i] for v in pts) for i in range(3))
            assert .001 < max(hi-lo) < .5 and min(hi-lo)>.0001,(name,o.name,hi-lo)
            result[o.name]=(o.parent.name if o.parent else None,o.matrix_world.translation.copy(),lo,hi)
        return result
    source=snapshot()
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=str(base/(name+'.fbx')))
    export=snapshot()
    assert len(source)==n and source.keys()==export.keys(),(name,source.keys(),export.keys())
    for part in source:
        assert source[part][0]==export[part][0]
        for a,b in zip(source[part][1:],export[part][1:]):
            assert (a-b).length<.0001,(name,part,a,b)
    print('VERIFIED',name,n,'components')
for path in (base/'Icons').glob('*.png'):
    im=bpy.data.images.load(str(path))
    assert im.channels==4 and im.pixels[3]==0 and im.pixels[-1]==0
    assert tuple(im.size)==((512,1024) if 'Vertical' in path.name else (768,768))
print('VERIFIED',len(list((base/'Icons').glob('*.png'))),'transparent renders')

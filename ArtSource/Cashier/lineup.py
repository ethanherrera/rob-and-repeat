"""Render the eight exported appearances using the store's swatch colors."""
import bpy as b
from pathlib import Path
from mathutils import Vector
from math import pi
root=Path.cwd()
out=root/'Builds/Previews/Women'
out.mkdir(parents=True,exist_ok=True)
b.ops.wm.read_factory_settings(use_empty=True)
s=b.context.scene
s.render.engine='CYCLES'
s.cycles.samples=5
s.cycles.use_denoising=True
s.render.resolution_x=2240
s.render.resolution_y=810
s.render.resolution_percentage=100
s.world=b.data.worlds.new('Studio')
s.world.color=(.38,.43,.5)
s.view_settings.view_transform='AgX'
s.view_settings.look='AgX - Medium High Contrast'
names=['CashierWoman','CustomerWomanA','CustomerWomanB','CustomerWomanC','RoyaleAssociateWomanA','RoyaleAssociateWomanB','PatrolA','PatrolB']
for i,name in enumerate(names):
    cop=i>=6
    path='Resources/PatrolOfficerWoman.fbx' if cop else 'Robbery/Cashier/'+name+'.fbx'
    b.ops.import_scene.fbx(filepath=str(root/'Assets'/path),use_anim=False)
    imported=list(b.context.selected_objects)
    pivot=b.data.objects.new('Actor'+str(i),None)
    s.collection.objects.link(pivot)
    for ob in imported:
        if not ob.parent: ob.parent=pivot
        if cop and ob.name.split('.')[0] in [k+('B' if i==6 else 'A') for k in ['Head','ForearmL','ForearmR']]: ob.hide_render=True
        if ob.type!='MESH':continue
        for slot in ob.material_slots:
            code=slot.material.name.split('.')[0].replace('Swatch_','')
            if code=='205451' and 1<=i<=3:code=['BA4331','446690','D19A37'][i-1]
            color=tuple(((x/255+.055)/1.055)**2.4 for x in bytes.fromhex(code))+(1,)
            slot.material.diffuse_color=color
            slot.material.node_tree.nodes.get('Principled BSDF').inputs['Base Color'].default_value=color
    pivot.rotation_euler.z=(0 if cop else pi)+[.23,.48,-.21,-.5,.33,-.28,.25,-.48][i]
    pivot.location.x=(i-3.5)*.91
b.ops.mesh.primitive_plane_add(size=200)
floor=b.data.materials.new('Slate')
floor.diffuse_color=(.046,.08,.092,1)
b.context.object.data.materials.append(floor)
def aim(obj,target):obj.rotation_euler=(Vector(target)-obj.location).to_track_quat('-Z','Y').to_euler()
for pos,power,size in [((-4,-5,6),680,5),((4,-4,4),420,4),((1,3,5),900,4)]:
    b.ops.object.light_add(type='AREA',location=pos)
    o=b.context.object;o.data.energy=power;o.data.shape='DISK';o.data.size=size;aim(o,(0,0,1))
b.ops.object.camera_add(location=(0,-15,3.3))
s.camera=b.context.object
aim(s.camera,(0,0,1.02))
s.camera.data.type='ORTHO'
s.camera.data.ortho_scale=7.72
s.render.filepath=str(out/'Lineup.png')
b.ops.render.render(write_still=True)

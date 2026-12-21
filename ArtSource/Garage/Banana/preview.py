"""Render both screen options in a temporary studio, then check the FBX."""
from pathlib import Path
import bpy as b
from mathutils import Vector
src=Path(__file__).resolve().parent
out=Path.cwd()/'Builds/Previews/Banana'
out.mkdir(parents=True,exist_ok=True)
b.ops.wm.open_mainfile(filepath=str(src/'BananaDesk.blend'))
s=b.context.scene
parts={o.name for o in s.objects}
assert len(parts)==10
for name in ['BananaDesktop','RobmeShop']:
    assert b.data.materials[name].node_tree.nodes.get('Image Texture').image.packed_file
s.world=b.data.worlds.new('Studio');s.world.color=(.32,.36,.42)
s.render.engine='CYCLES';s.cycles.samples=10;s.cycles.use_denoising=True;s.cycles.max_bounces=4
s.render.resolution_x=1600;s.render.resolution_y=1000;s.render.resolution_percentage=100
s.view_settings.look='AgX - Medium High Contrast'
def aim(o,target):o.rotation_euler=(Vector(target)-o.location).to_track_quat('-Z','Y').to_euler()
def area(pos,watts,size,color):
    b.ops.object.light_add(type='AREA',location=pos)
    o=b.context.object;o.data.energy=watts;o.data.size=size;o.data.color=color;aim(o,(0,0,.72))
area((-2,-1,3),155,1.4,(1,.79,.52))
area((1.2,-2,1.9),76,2,(.76,.88,1))
area((.6,1.25,2.55),175,1.4,(1,.91,.72))
b.ops.mesh.primitive_plane_add(size=200)
mat=b.data.materials.new('Studio floor');mat.node_tree.nodes['Principled BSDF'].inputs['Base Color'].default_value=(.047,.086,.085,1)
b.context.object.data.materials.append(mat)
b.ops.object.camera_add();cam=s.camera=b.context.object
def shot(name,pos,target,lens):
    cam.location=pos;aim(cam,target);cam.data.lens=lens
    s.render.filepath=str(out/(name+'.png'));b.ops.render.render(write_still=True)
shot('BananaDesk',(1.54,-3.12,1.94),(0,0,.65),44)
b.data.objects['Display'].data.materials[0]=b.data.materials['RobmeShop']
shot('RobmeShop',(.24,-1.43,1.48),(0,.05,1.12),50)
b.ops.wm.read_factory_settings(use_empty=True)
b.ops.import_scene.fbx(filepath=str(src/'BananaDesk.fbx'))
objs=b.context.scene.objects
assert {o.name for o in objs}==parts
assert abs(objs['Workdesk'].dimensions.x-1.602)<.001
screen=objs['Display']
assert len(screen.data.uv_layers)==1 and screen.data.materials[0].name=='BananaDesktop'
assert all(abs(a-b)<.001 for a,b in zip(screen.dimensions,(.64,0,.36)))
assert all(not o.animation_data for o in objs)
print('FBX VERIFIED',len(objs),screen.dimensions)

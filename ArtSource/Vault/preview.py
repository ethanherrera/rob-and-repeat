"""blender -b ArtSource/Vault/RoyaleVault.blend -t 4 -P ArtSource/Vault/preview.py"""
import bpy
from pathlib import Path
from mathutils import Vector
sc=bpy.context.scene
sc.render.engine='CYCLES'
sc.cycles.samples=5
sc.cycles.use_denoising=True
sc.render.resolution_x=1280
sc.render.resolution_y=760
sc.render.resolution_percentage=100
sc.world=bpy.data.worlds.new('Studio')
sc.world.color=(.17,.2,.25)
sc.view_settings.view_transform='AgX'
sc.view_settings.look='AgX - Medium High Contrast'
def light(pos,power,size,color):
    bpy.ops.object.light_add(type='AREA',location=pos)
    o=bpy.context.object
    o.data.energy=power;o.data.shape='DISK';o.data.size=size;o.data.color=color
    o.rotation_euler=(Vector((0,1.9,.65))-o.location).to_track_quat('-Z','Y').to_euler()
light((0,-3,4),600,4,(1,.98,.96))
for x in [-2,2]:light((x,1.3,3.1),165,2.5,(.97,.99,1))
bpy.ops.object.camera_add()
cam=sc.camera=bpy.context.object
def shot(name,pos,target,lens):
    cam.location=pos;cam.data.lens=lens
    cam.rotation_euler=(Vector(target)-Vector(pos)).to_track_quat('-Z','Y').to_euler()
    sc.render.filepath=str(Path.cwd()/'ArtSource/Vault'/(name+'.png'))
    bpy.ops.render.render(write_still=True)
shot('Door',(1.55,-5.7,2.1),(0,0,1.56),35)
for name in ['Entrance','VaultDoor','Wheel','Roof']:bpy.data.objects[name].hide_render=True
shot('Reserve',(.05,-4.55,3.27),(0,1.85,1.24),29)
shot('Bundles',(.12,-.33,2.05),(1.93,1.74,.97),54)

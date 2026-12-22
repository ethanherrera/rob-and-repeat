"""Run from project root using blender -b -t 2 -P ArtSource/staff_access.py."""
import bpy as b, math, os
from mathutils import Vector
b.ops.wm.read_factory_settings(use_empty=True)
s=b.context.scene
s.render.engine='CYCLES'
s.cycles.samples=6
s.render.film_transparent=True
s.render.resolution_x=s.render.resolution_y=256
s.render.resolution_percentage=100
s.view_settings.view_transform='Standard'
s.world=b.data.worlds.new('Studio')
s.world.color=(.72,.72,.72)
def material(code):
    name='Swatch_'+code
    if name not in b.data.materials:
        m=b.data.materials.new(name)
        m.diffuse_color=tuple((i/255)**2.2 for i in bytes.fromhex(code))+(1,)
        m.use_nodes=True
        m.node_tree.nodes.get("Principled BSDF").inputs["Base Color"].default_value=m.diffuse_color
    return b.data.materials[name]
def tile(x,y,z,w,h,d,col):
    b.ops.mesh.primitive_cube_add(location=(x,y,z))
    o=b.context.object
    o.dimensions=(w,h,d)
    b.ops.object.transform_apply(location=False,rotation=False,scale=True)
    o.data.materials.append(material(col))
    bevel=o.modifiers.new('Edges','BEVEL')
    bevel.width=min(.0015,d*.22)
    bevel.segments=2
def export(name,scale):
    b.ops.object.select_all(action='DESELECT')
    for obj in s.objects: obj.select_set(obj.type=='MESH')
    b.ops.export_scene.fbx(filepath=os.path.abspath('Assets/Resources/'+name+'.fbx'),use_selection=True,axis_forward='-Z',axis_up='Y',bake_anim=False,add_leaf_bones=False)
    if name=="SafeReader": return
    b.ops.object.camera_add(location=(.035,-.09,.25))
    cam=s.camera=b.context.object
    cam.rotation_euler=(-cam.location).to_track_quat('-Z','Y').to_euler()
    cam.data.type='ORTHO'
    cam.data.ortho_scale=scale
    b.ops.object.light_add(type='AREA',location=(-.1,-.1,.24))
    b.context.object.data.energy=.32
    b.context.object.data.shape='DISK'
    b.context.object.data.size=.2
    s.render.filepath=os.path.abspath('Assets/Resources/JobUI/'+name+'.png')
    b.ops.render.render(write_still=True)
    b.ops.object.select_all(action='SELECT')
    b.ops.object.delete()
gold='F5B740'
b.ops.mesh.primitive_torus_add(major_radius=.018,minor_radius=.0065,major_segments=16,minor_segments=8,location=(0,.034,0))
b.context.object.data.materials.append(material(gold))
tile(0,-.023,0,.014,.081,.01,gold)
tile(0,-.021,.005,.004,.076,.002,'FFE999')
for y,w in [(-.057,.016),(-.038,.011),(.007,.014)]:
    tile(.005+w/2,y,0,w,.009,.009,gold)
export('StaffKey',.144)
tile(0,0,0,.075,.114,.005,'F4EAD4')
tile(0,.033,.0028,.074,.043,.001,'81304B')
tile(0,.046,.0035,.022,.005,.001,'232F35')
tile(0,.027,.0035,.014,.014,.001,gold)
b.context.object.rotation_euler.z=.7854
tile(-.015,-.011,.003,.031,.034,.001,'294953')
for i in range(3):tile(.017,-.002-i*.009,.003,.021,.003,.001,'947349')
tile(0,-.043,.003,.073,.011,.001,'263238')
export('StaffKeycard',.154)
tile(0,0,0,.088,.124,.018,'152127')
tile(0,.044,.009,.061,.008,.003,'74E6B2')
tile(0,-.01,.01,.049,.036,.003,'DAE2D9')
tile(0,-.004,.012,.049,.008,.002,'172528')
export('SafeReader',.18)

"""Run blender -b -t 2 --python-exit-code 1 -P ArtSource/Garage/stash.py from the project root."""
from pathlib import Path
from math import pi
import bpy
from mathutils import Matrix

root = Path(__file__).resolve().parents[2]
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.context.preferences.filepaths.save_version = 0
bpy.context.scene.unit_settings.system = 'METRIC'
materials = {}
ink, rubber, sage, trim, steel, gold = '243435','182526','526E63','809485','B8BEB1','EDB346'

def finish(c, bevel=0):
    o = bpy.context.object
    if c not in materials:
        m = bpy.data.materials.new('Swatch_'+c)
        m.diffuse_color = tuple(((i/255+.055)/1.055)**2.4 for i in bytes.fromhex(c))+(1,)
        sh = m.node_tree.nodes['Principled BSDF']
        sh.inputs['Base Color'].default_value = m.diffuse_color
        sh.inputs['Roughness'].default_value = .48 if c==steel else .72
        materials[c] = m
    o.data.materials.append(materials[c])
    if bevel:
        mod = o.modifiers.new('Chamfer','BEVEL')
        mod.width,mod.segments = bevel,1
        bpy.ops.object.modifier_apply(modifier=mod.name)

def box(x,y,z,w,d,h,c,b=.004):
    bpy.ops.mesh.primitive_cube_add(size=1,location=(x,y,z))
    o = bpy.context.object
    o.dimensions = w,d,h
    bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
    finish(c,b)

def stud(x,y,z):
    bpy.ops.mesh.primitive_cylinder_add(vertices=8,radius=.009,depth=.007,location=(x,y,z),rotation=(pi/2,0,0))
    finish(steel,.001)

# Painted pressed-steel shell, gasket and reinforced lid.
box(0,0,.338,1.36,.658,.564,sage,.032)
box(0,0,.082,1.39,.683,.083,ink,.014)
box(0,0,.594,1.392,.69,.045,rubber,.008)
box(0,0,.672,1.414,.708,.124,sage,.022)
box(0,0,.617,1.41,.706,.019,trim)
box(0,0,.736,1.238,.542,.023,trim,.011)
box(0,0,.746,1.197,.505,.012,sage)
for j in range(-3,4):
    box(j*.153,0,.754,.084,.396,.02,'617E71',.009)
for s in [-1,1]:
    for t in [-1,1]:
        box(s*.58,t*.25,.034,.154,.126,.068,rubber,.012)
        box(s*.647,t*.296,.339,.107,.107,.511,ink,.012)
        box(s*.647,t*.296,.679,.135,.135,.135,ink,.015)
        for z in [.158,.527,.68]:stud(s*.65,t*.351,z)
    # Folded side handles and mounting plates.
    box(s*.686,0,.392,.033,.327,.182,ink,.011)
    box(s*.708,0,.445,.036,.27,.039,steel)
    for t in [-1,1]:
        box(s*.725,t*.107,.399,.03,.028,.122,steel)
        box(s*.30,t*.338,.34,.037,.036,.37,trim,.009)
    box(s*.728,0,.345,.042,.25,.054,rubber,.012)
    # Dual draw latches and rear hinge blocks.
    x=s*.485
    box(x,.349,.59,.168,.051,.1,ink)
    box(x,-.352,.574,.14,.025,.236,rubber,.011)
    box(x,-.371,.58,.1,.022,.195,steel,.008)
    box(x,-.387,.608,.068,.02,.083,ink)
    box(x,-.398,.573,.083,.02,.088,trim)
    box(x,-.411,.551,.078,.013,.026,gold)
    for z in [.492,.664]:stud(x,-.382,z)
    for z in [.206,.25,.294]:box(x,-.332,z,.142,.013,.018,ink)
# Inset brand plate and safety tape.
box(0,-.337,.375,.498,.028,.22,ink,.012)
box(0,-.355,.375,.405,.018,.151,'DA622C',.007)
for x in [-.229,.229]:stud(x,-.354,.375)
bpy.ops.object.text_add(location=(0,-.366,.375),rotation=(pi/2,0,0))
o=bpy.context.object
o.data.font=bpy.data.fonts.load(str(root/'Assets/Resources/JobUI/Barlow-ExtraBold.ttf'))
o.data.body='Robme'
o.data.align_x=o.data.align_y='CENTER'
o.data.size=.133
o.data.resolution_u=3
bpy.ops.object.convert(target='MESH')
finish('FFF4D8')
box(0,-.337,.172,.506,.016,.048,ink)
for j in range(-4,5):
    box(j*.052,-.347,.172,.031,.005,.041,gold,.001)
    bpy.context.object.rotation_euler.y=.4
bpy.ops.object.select_all(action='SELECT')
bpy.context.view_layer.objects.active=next(iter(bpy.context.scene.objects))
bpy.ops.object.join()
o=bpy.context.object
bpy.ops.object.origin_set(type='ORIGIN_CURSOR')
bpy.ops.object.transform_apply(location=False,rotation=True,scale=True)
o.name=o.data.name='RobmeStash'
bpy.ops.wm.save_as_mainfile(filepath=str(root/'ArtSource/Garage/RobmeStash.blend'),compress=True)
o.matrix_world=Matrix.Rotation(pi,4,'Z')@o.matrix_world
bpy.context.view_layer.update()
bpy.ops.export_scene.fbx(filepath=str(root/'Assets/Resources/RobmeStash.fbx'),object_types={'MESH'},axis_forward='-Z',axis_up='Y',apply_scale_options='FBX_SCALE_UNITS',use_triangles=True,bake_anim=False)

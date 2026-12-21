"""Build the compact canvas duffle in metres for the shop's swatch shader."""
from pathlib import Path
import bpy
from math import atan2, hypot

bpy.ops.wm.read_factory_settings(use_empty=True)
canvas, pocket, webbing, trim, brass = '486B63','608579','1C3033','CF6939','E8B96E'
def part(pos, size, color, radius=.004, angle=0):
    bpy.ops.mesh.primitive_cube_add(size=1, location=pos, rotation=(0,angle,0))
    ob=bpy.context.object
    ob.scale=size
    bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
    name='Swatch_'+color
    ob.data.materials.append(bpy.data.materials.get(name) or bpy.data.materials.new(name))
    edge=ob.modifiers.new('Seam','BEVEL')
    edge.width=radius
    edge.segments=3
    bpy.ops.object.modifier_apply(modifier=edge.name)

part((0,0,0),(.52,.27,.25),canvas,.062)
part((0,0,-.095),(.51,.269,.064),webbing,.029)
part((0,0,.124),(.421,.019,.007),webbing)
part((.14,0,.131),(.045,.019,.009),brass)
for s in [-1,1]:
    part((s*.25,0,-.006),(.074,.235,.182),pocket,.034)
    part((s*.276,0,.046),(.018,.18,.012),trim)
    part((0,s*.134,-.021),(.195,.027,.117),pocket,.012)
    part((0,s*.15,.014),(.17,.005,.009),webbing)
    part((0,s*.15,-.023),(.067,.006,.027),trim)
    for x in [-.133,.133]:
        part((x,0,0),(.038,.281,.262),webbing,.018)
    path=[(-.133,.099),(-.113,.166),(-.065,.194),(.065,.194),(.113,.166),(.133,.099)]
    for (x,z),(u,w) in zip(path,path[1:]):
        part(((x+u)/2,s*.076,(z+w)/2),(hypot(u-x,w-z)+.009,.024,.019),webbing,.005,-atan2(w-z,u-x))
    part((0,s*.076,.194),(.114,.031,.027),trim,.01)
bpy.ops.object.select_all(action='SELECT')
bpy.ops.object.join()
bpy.ops.object.origin_set(type='ORIGIN_CURSOR')
bpy.context.object.name='CompactDuffle'
out=Path(__file__).resolve().parents[1]/'Assets/Resources/CompactDuffle.fbx'
bpy.ops.export_scene.fbx(filepath=str(out),object_types={'MESH'},axis_forward='-Z',axis_up='Y',bake_anim=False)

"""Run in Blender on Cashier.blend to bake an in-place 1.2 m stride at 24 fps."""
from pathlib import Path
from math import sin, cos, pi
import bpy
from mathutils import Vector

scene = bpy.context.scene
objects = [o for o in scene.objects if o.animation_data and o.animation_data.action]
# Keep the last Recover pose intact when appending keys.
def key(obj, frame):
    for prop in ('location', 'rotation_euler', 'scale'):
        obj.keyframe_insert(data_path=prop, frame=frame)

scene.frame_set(501)
for obj in objects:
    key(obj, 501)
scene.frame_end = 522
if not scene.timeline_markers.get('Walk'):
    scene.timeline_markers.new('Walk', frame=502)

def limb(name, start, end, length):
    obj = scene.objects[name]
    obj.location = start
    obj.rotation_euler = Vector((0,0,-1)).rotation_difference(end-start).to_euler()
    obj.scale.z = (end-start).length / length

for i in range(21):
    scene.frame_set(158)
    t = i/20
    torso = scene.objects['Torso']
    sway = .026*sin(2*pi*t)
    height = .925 - .018*cos(4*pi*t)
    torso.location = (sway, .012, height)
    torso.rotation_euler.x = -.19
    torso.rotation_euler.z = .105*cos(2*pi*t)
    for side, sign in [('R',1),('L',-1)]:
        phase = (t + (0 if sign == 1 else .5)) % 1
        swing = max(0, 2*phase-1)
        # Stance moves at exactly 1.44 m/s against the actor's travel.
        y = -.30 + 1.2*phase if phase < .5 else .30*cos(pi*swing)
        ankle = Vector((sign*.115, y, .075+.105*sin(pi*swing)**2))
        hip = Vector((sign*.095+sway, .012, height))
        axis = (ankle-hip).normalized()
        forward = Vector((0,-1,0))
        bend = (forward - axis*axis.dot(forward)).normalized()
        knee = (hip+ankle)*.5 + bend*max(0,.455**2-(ankle-hip).length_squared*.25)**.5
        limb('Thigh'+side,hip,knee,.465)
        limb('Shin'+side,knee,ankle,.455)
        shoe = scene.objects['Shoe'+side]
        shoe.location = ankle
        shoe.rotation_euler.x = .18*sin(2*pi*swing)*sin(pi*swing)
    for obj in objects:
        key(obj,502+i)
scene.frame_set(1)
bpy.context.preferences.filepaths.save_version=0
source=Path(bpy.data.filepath)
bpy.ops.wm.save_as_mainfile(filepath=str(source),compress=True)
bpy.ops.export_scene.fbx(filepath=str(source.parents[2]/'Assets/Robbery/Cashier/Cashier.fbx'),
    object_types={'MESH'}, axis_forward='-Z', axis_up='Y', apply_scale_options='FBX_SCALE_UNITS',
    use_triangles=True, bake_anim=True, bake_anim_use_all_actions=False,
    bake_anim_use_nla_strips=False, bake_anim_simplify_factor=0)

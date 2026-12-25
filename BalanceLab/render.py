"""Generate local thumbnails using Blender's bundled Python. No Unity imports."""
from pathlib import Path
import bpy, mathutils, traceback

root = Path(__file__).resolve().parent
cache = root / '.local' / 'models'
cache.mkdir(exist_ok=True, parents=True)
V = mathutils.Vector

def render(path, target):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=str(path), use_anim=False)
    scene = bpy.context.scene
    meshes = [o for o in scene.objects if o.type == 'MESH']
    corners = [o.matrix_world @ V(c) for o in meshes for c in o.bound_box]
    lo, hi = [V([f(p[i] for p in corners) for i in range(3)]) for f in [min,max]]
    center = (lo + hi) / 2
    radius = max((hi-lo).length, .001)
    bpy.ops.object.camera_add(location=center+V((1,-1.6,1.15))*radius)
    camera = scene.camera = bpy.context.object
    camera.rotation_euler = (center-camera.location).to_track_quat('-Z','Y').to_euler()
    camera.data.type = 'ORTHO'
    camera.data.clip_start, camera.data.clip_end = radius*.001, radius*8
    view = camera.rotation_euler.to_matrix().inverted()
    points = [view @ (p-center) for p in corners]
    camera.data.ortho_scale = max(max(abs(p.x),abs(p.y)*1.33) for p in points)*2.14
    scene.world = bpy.data.worlds.new('Studio')
    scene.world.color = (.48,.5,.55)
    for pos,power in [((1,-2,3),3),((-2,1,1),1.8)]:
        bpy.ops.object.light_add(type='SUN', location=pos)
        sun=bpy.context.object
        sun.rotation_euler=(-V(pos)).to_track_quat('-Z','Y').to_euler()
        sun.data.energy=power
    scene.render.engine='CYCLES'
    scene.cycles.samples=3
    scene.cycles.use_denoising=True
    scene.render.film_transparent=True
    scene.render.resolution_x,scene.render.resolution_y=384,288
    scene.render.resolution_percentage=100
    scene.render.filepath=str(target)
    bpy.ops.render.render(write_still=True)

failed=[]
for path in sorted((root.parent/'Assets').rglob('*.fbx')):
    target=cache/(path.relative_to(root.parent).as_posix().replace('/','__')+'.png')
    if target.exists() and target.stat().st_mtime>max(path.stat().st_mtime,Path(__file__).stat().st_mtime): continue
    try: render(path,target)
    except Exception:
        traceback.print_exc()
        failed.append(path)
if failed: raise RuntimeError(failed)

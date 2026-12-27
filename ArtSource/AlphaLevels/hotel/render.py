"""Render metric plan plates or check player views from the alpha .blend, without saving it."""
import json
import sys
from math import radians
from pathlib import Path

import bmesh
import bpy
from mathutils import Matrix, Vector

HERE = Path(__file__).resolve().parent
assert Path(bpy.data.filepath).resolve() == HERE / "Maravelle.blend"
output = HERE / ".plates"
output.mkdir(exist_ok=True)
scene = bpy.context.scene
opts = sys.argv[sys.argv.index('--')+1:] if '--' in sys.argv else []
sys.dont_write_bytecode = True
sys.path[:0] = [str(HERE),str(HERE.parent)]
from fixtures import prepare_actions, islands
from layout import HEIGHT, layout
from placement import arrange


def prepare_render():
    """Use the exact export adaptation, keeping changes in memory."""
    floors = json.loads(bpy.data.texts['Maravelle floor measurements.json'].as_string())
    arrange(scene,floors)
    data = layout(floors)
    groups = prepare_actions(scene,floors,data)
    for a in data['actions']:
        if a['kind']!='door' or ('eyes' in opts and 'open' not in opts and not a.get('startOpen')):
            continue
        for p in a['parts']:
            if 'slide' in p:
                d = p['slide']
                mat = Matrix.Translation((d['x'],d['z'],d['y']))
            else:
                v = p['pivot']
                base = Matrix.Translation((v['x'],v['z'],v['y']))
                mat = base @ Matrix.Rotation(-radians(p['turn']['y']),4,'Z') @ base.inverted()
            for obj in groups[p['node']]:
                obj.matrix_world = mat @ obj.matrix_world
    bpy.context.view_layer.update()
    if 'eyes' in opts:
        return
    # New furniture parts are linked at the scene root for the exporter.
    # Move them into the floor collections for the isolated plan plates.
    for obj in list(scene.collection.objects):
        if obj.type!='MESH':
            continue
        if obj.name.endswith(('door lining','entrance lining')):
            # A cutaway through the lintel shows the opening and both jambs.
            erase = {i for ids,center,size in islands(obj.data) if center.z>2.19 for i in ids}
            bm = bmesh.new()
            bm.from_mesh(obj.data)
            bmesh.ops.delete(bm,geom=[v for v in bm.verts if v.index in erase], context='VERTS')
            bm.to_mesh(obj.data)
            bm.free()
        bottom = min((obj.matrix_world@Vector(v)).z for v in obj.bound_box)
        level = max(0,min(3,int((bottom+.035)/HEIGHT)))
        bpy.data.collections[floors[level]['collection']].objects.link(obj)
        scene.collection.objects.unlink(obj)
    bpy.context.view_layer.update()


prepare_render()
scene.render.threads_mode = 'FIXED'
scene.render.threads = 2
scene.cycles.device = 'CPU'
scene.cycles.samples = 5
scene.cycles.use_denoising = True
scene.cycles.denoiser = 'OPENIMAGEDENOISE'
scene.cycles.denoising_use_gpu = False
scene.render.resolution_percentage = 100
scene.render.film_transparent = True
scene.render.image_settings.file_format = 'PNG'
scene.render.image_settings.color_mode = 'RGBA'
camera = bpy.data.objects.new('Plan camera', bpy.data.cameras.new('Plan'))
scene.collection.objects.link(camera)
scene.camera = camera
camera.data.clip_end = 550
camera.data.clip_start = .04


def render(name, w, h):
    scene.render.resolution_x = w
    scene.render.resolution_y = h
    scene.render.filepath = str(output / (name+'.png'))
    bpy.ops.render.render(write_still=True)


def render_floor(k):
    # Use exactly 56 pixels per metre. Remove overhead fittings, not furniture.
    # The ground cut includes the entire playable pier and the crossing.
    prefix = str(k)+'0 '
    for group in bpy.data.collections:
        show = (group.name.startswith(prefix) or (k == 0 and group.name.startswith('53 '))
                or (k == 3 and group.name.startswith('20 ')) or group.name.startswith('80 '))
        group.hide_render = not show
        if not show:
            continue
        for obj in group.objects:
            if group.name.startswith('53 '):
                obj.hide_render = obj.name != 'Promenade'
            elif k == 3 and group.name.startswith('20 '):
                obj.hide_render = not obj.name.startswith('Switchback')
            else:
                obj.hide_render = (obj.name.startswith(('Transom', 'Chandelier', 'Canopy',
                    'Rising sun lintel', 'Street fascia')) or
                    obj.name.endswith('header') or obj.name.startswith('Marquee enamel') or
                    (obj.type == 'FONT' and abs(obj.rotation_euler.x) > .01))
    camera.data.type = 'ORTHO'
    w, h, y = (33,28,4.75) if k == 0 else (25,17,8)
    camera.location = (0, y, 40)
    camera.rotation_euler = (0,0,0)
    camera.data.ortho_scale = w
    render('plate'+str(k), w*56, h*56)


if 'eyes' in opts:
    scene.render.film_transparent = False
    scene.cycles.samples = 4
    camera.data.lens = 21.5
    views = json.loads((HERE.parents[2]/'Assets/Resources/AlphaLevels/hotel/Layout.json').read_text())['views']
    for i, pose in enumerate(views):
        if any(x.isdigit() for x in opts) and str(i) not in opts:
            continue
        at = pose['at']
        camera.location = (at['x'], at['z'], at['y']+1.59)
        camera.rotation_euler = (radians(90-pose['pitch']), 0, radians(-pose['yaw']))
        render('eye'+str(i), 816, 510)
else:
    sun = bpy.data.objects['Orange hour']
    sun.rotation_euler = Vector((6,8,-23)).to_track_quat('-Z','Y').to_euler()
    sun.data.energy = 2.41
    bpy.data.objects['Horizon'].data.energy = 1.18
    scene.world.node_tree.nodes['Background'].inputs['Strength'].default_value = .954
    scene.view_settings.exposure = -.085
    scene.cycles.glossy_bounces = 0
    scene.cycles.sample_clamp_direct = 3.8
    for k in (map(int, opts) if opts else range(4)):
        render_floor(k)

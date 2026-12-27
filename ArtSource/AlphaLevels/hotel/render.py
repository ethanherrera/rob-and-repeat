"""Render metric plan plates or check player views from the alpha .blend, without saving it."""
import json
import sys
from math import radians
from pathlib import Path

import bpy
from mathutils import Vector

HERE = Path(__file__).resolve().parent
assert Path(bpy.data.filepath).resolve() == HERE / "Maravelle.blend"
output = HERE / ".plates"
output.mkdir(exist_ok=True)
scene = bpy.context.scene
opts = sys.argv[sys.argv.index('--')+1:] if '--' in sys.argv else []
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
    views = json.loads((HERE.parents[2]/'Assets/AlphaLevels/hotel/Layout.json').read_text())['views']
    for i, pose in enumerate(views):
        if len(opts) > 1 and str(i) not in opts:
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

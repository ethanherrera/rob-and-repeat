"""Render the actual tour source. The cutaway removes only roofs and ceiling trim."""
from pathlib import Path
import json
import math
import sys

import bpy

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[2]
sys.dont_write_bytecode = True
sys.path.insert(0, str(HERE))
import airport
import cay

args = sys.argv[sys.argv.index('--')+1:]
layout = json.loads((ROOT/'Assets/Resources/AlphaLevels/airport/Layout.json').read_text())
scene = bpy.context.scene
assert scene.name == 'Kitefin Cay'
# Apply the exact walls, door hardware and furnishing transforms used by Unity.
authored = cay.layout(json.loads(bpy.data.texts[airport.FOOTPRINTS].as_string()))
airport.fit(scene, authored)
assert authored == {k: v for k, v in layout.items() if k != 'palette'}
scene.render.threads_mode = 'FIXED'
scene.render.threads = 2
scene.render.engine = 'CYCLES'
scene.cycles.device = 'CPU'
scene.cycles.use_denoising = True
scene.render.resolution_percentage = 100
scene.render.image_settings.color_mode = 'RGB'
camera = bpy.data.cameras.new('Review')
cam = bpy.data.objects.new('Review', camera)
scene.collection.objects.link(cam)
scene.camera = cam
camera.clip_start = .04
camera.clip_end = 500


def still(path, w, h, samples, fmt='JPEG'):
    scene.render.resolution_x = w
    scene.render.resolution_y = h
    scene.render.image_settings.file_format = fmt
    scene.render.image_settings.quality = 94
    scene.render.filepath = str(HERE/path)
    scene.cycles.samples = samples
    bpy.ops.render.render(write_still=True)


for view in layout['views']:
    if view['name'] not in args:
        continue
    point = view['at']
    cam.location = (point['x'], point['z'], point['y']+1.62)
    cam.rotation_euler = (math.radians(90-view['pitch']), 0, -math.radians(view['yaw']))
    camera.lens = 21
    still(view['name'].replace(' ', '-')+'.jpg', 960, 540, 6)

if 'plan' in args:
    for obj in scene.objects:
        if obj.name.endswith('• Lift canopy') or obj.name.endswith('• lantern roof'):
            obj.hide_render = True
            for child in obj.children_recursive:
                child.hide_render = True
        if obj.name.startswith(('Canopy •', 'Hangar •')):
            obj.hide_render = True
            for child in obj.children_recursive:
                child.hide_render = True
    cam.location = (21.75, 9.25, 125)
    cam.rotation_euler = (0, 0, 0)
    camera.type = 'ORTHO'
    camera.ortho_scale = 120
    still('.cutaway.png', 3000, 1525, 5, 'PNG')

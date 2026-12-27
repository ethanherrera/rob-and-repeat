"""Render real cutaways for the plan, or review the alpha poses at eye height."""
import json
import math
from pathlib import Path
import sys

import bpy

HERE = Path(__file__).resolve().parent
STILLS = HERE / ".stills"
STILLS.mkdir(exist_ok=True)
args = sys.argv[sys.argv.index("--")+1:] if "--" in sys.argv else []
bpy.ops.wm.open_mainfile(filepath=str(HERE / "Copperlark.blend"), load_ui=False,
                         use_scripts=False)
scene = bpy.context.scene
scene.render.engine = "CYCLES"
scene.render.resolution_percentage = 100
scene.render.threads_mode = "FIXED"
scene.render.threads = 2
scene.cycles.device = "CPU"
scene.cycles.max_bounces = 3
scene.cycles.use_denoising = True
scene.cycles.seed = 97
scene.render.image_settings.file_format = "PNG"
scene.render.image_settings.color_mode = "RGBA"
camera = bpy.data.objects.new("Walkthrough review", bpy.data.cameras.new("Alpha lens"))
scene.collection.objects.link(camera)
scene.camera = camera
camera.data.clip_start = .035
camera.data.clip_end = 550
camera.data.sensor_fit = "HORIZONTAL"
camera.data.angle = math.radians(80)


def render(name, width, height, samples):
    scene.render.resolution_x = width
    scene.render.resolution_y = height
    scene.cycles.samples = samples
    scene.render.filepath = str(STILLS / (name + ".png"))
    print("Rendering", name, flush=True)
    bpy.ops.render.render(write_still=True)


if "plan" in args:
    # The vertical centre of the long strip is -4.25. It includes all
    # platform buildings. Hide rolling stock roofs only for the cutaway.
    scene.render.film_transparent = True
    camera.data.type = "ORTHO"
    camera.data.ortho_scale = 96
    camera.rotation_euler = (0, 0, 0)
    for col in bpy.data.collections:
        if col.name.startswith(("41", "47", "71")):
            col.hide_render = True
    for obj in scene.objects:
        if obj.name.startswith("Orange hour"):
            from mathutils import Vector
            obj.rotation_euler = Vector((.25, -.37, -1)).to_track_quat("-Z", "Y").to_euler()
    camera.location = (24, 0, 34)
    render("roof", 3072, 160, 3)
    for col in bpy.data.collections:
        if col.name.startswith(("22", "23", "24")):
            col.hide_render = True
    camera.location = (24, -4.25, 34)
    render("cutaway", 6144, 864, 4)
else:
    data = json.loads((HERE.parents[2] / "Assets/AlphaLevels/train/Layout.json").read_text())
    for view in data["views"]:
        name = view["name"].replace(" ", "")
        if args and name not in args:
            continue
        p = view["at"]
        camera.location = (p["x"], p["z"], p["y"]+1.62)
        camera.rotation_euler = (math.radians(90-view["pitch"]), 0, -math.radians(view["yaw"]))
        render(name, 800, 450, 5)

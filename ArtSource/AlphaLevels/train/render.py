"""Render real cutaways for the plan, or review the alpha poses at eye height."""
import json
import math
from pathlib import Path
import sys

import bpy
from mathutils import Matrix, Vector

sys.dont_write_bytecode = True
HERE = Path(__file__).resolve().parent
STILLS = HERE / ".stills"
STILLS.mkdir(exist_ok=True)
args = sys.argv[sys.argv.index("--")+1:] if "--" in sys.argv else []
bpy.ops.wm.open_mainfile(filepath=str(HERE / "Copperlark.blend"), load_ui=False,
                         use_scripts=False)
sys.path.insert(0, str(HERE))
from walkthrough import layout
from fittings import fit

geometry = json.loads(bpy.data.texts["Measured geometry.json"].as_string())
tour = layout(geometry)
moving = fit(tour, geometry)
scene = bpy.context.scene
rest = {o:o.matrix_world.copy() for group in moving.values() for o in group}


def pose(opened):
    """Preview the same pivots as the Unity explorer, before FBX batching."""
    def vec(a):
        return Vector((a["x"], a["z"], a["y"]))

    for action in tour["actions"]:
        for part in action["parts"]:
            mat = Matrix.Identity(4)
            if opened is True or opened == action["kind"]:
                if "slide" in part:
                    mat = Matrix.Translation(vec(part["slide"]))
                else:
                    axis = vec(part["turn"])
                    pivot = vec(part["pivot"])
                    mat = (Matrix.Translation(pivot) @
                           Matrix.Rotation(-math.radians(axis.length), 4, axis.normalized()) @
                           Matrix.Translation(-pivot))
            for o in moving[part["node"]]:
                o.matrix_world = mat @ rest[o]
    bpy.context.view_layer.update()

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


if "review" in args:
    # Local eye-height checks of the working fittings. Use e.g. -- review
    # Blue7open to render just one angle. No output goes to the menu.
    shots = [
        ("Board", (-8.02,-3.92,1.66), (-6.43,-2.025,1.15)),
        ("Inside", (-6.96,.14,1.66),(-6.50,-2.025,1.07)),
        ("Vestibule", (5.79,.09,1.66), (7.212,0,1.22)),
        ("Berth", (16,-1.28,1.66),(16,.1,1.16)),
        ("Blue7", (33.99,-.18,1.66), (34.677,1.09,.875)),
        ("Case", (15.86,.04,1.66),(17.4,.32,.757)),
        ("Canvas", (-6.26,-.23,1.66),(-5.73,-1.188,.75)),
        ("Pantry", (4.305,.42,1.66),(4.824,-.824,.706)),
        ("Bed", (16,-.135,1.66),(15.91,.84,.33)),
        ("Rack", (43.05,-.265,1.66),(43.392,.94,1.08)),
        ("Cart", (29.12,-.315,1.66),(29.54,1.15,.62)),
        ("Stand", (6.33,-4.18,1.66),(6.805,-5.441,1.29)),
        ("Platform", (-3.83,-3.22,1.66),(.2,-5.8,1.66)),
        ("Ladder", (9.21,-1.32,1.66),(9.53,1.24,1.382)),
    ]
    # Frame the actual endpoints from both eye heights. Use the same aim
    # in each pair to show which part of the window line is screened.
    ends = {w["name"]: w["points"][-1] for w in tour["walks"]}
    for name, bay, direction in (("Booth", "Dining 08", 1), ("Between", "Parlor 02", -1),
                                 ("Velvet", "Parlor 09", 1), ("Lounge", "Observation 05", -1),
                                 ("Suite", "Day suite 01", 1)):
        p = ends["Cover " + bay]
        x, z = p["x"], p["z"]
        shots.append((name+"Aisle", (x, -1.04 if name=="Suite" else 0, 1.66), (x, z, .67)))
        for label, eye in (("Low", 1.02), ("High", 1.62)):
            origin = (x, z, p["y"]+eye)
            shots.append((name+label, origin, (x+direction, z, p["y"]+eye)))
    for opened in (False, True):
        pose(opened)
        for label, origin, target in shots:
            name = label + ("open" if opened else "closed")
            if len(args)>1 and name not in args:
                continue
            camera.location = origin
            camera.rotation_euler = (Vector(target)-Vector(origin)).to_track_quat("-Z","Y").to_euler()
            render(name, 560, 350, 3)
elif "plan" in args:
    pose("door")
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
            obj.rotation_euler = Vector((.25, -.37, -1)).to_track_quat("-Z", "Y").to_euler()
    camera.location = (24, 0, 34)
    render("roof", 3072, 160, 3)
    for col in bpy.data.collections:
        if col.name.startswith(("22", "23", "24")):
            col.hide_render = True
    camera.location = (24, -4.25, 34)
    render("cutaway", 6144, 864, 4)
else:
    pose("door" if "open" in args else False)
    for view in tour["views"]:
        name = view["name"].replace(" ", "")
        if args and name not in args:
            continue
        p = view["at"]
        camera.location = (p["x"], p["z"], p["y"]+1.62)
        camera.rotation_euler = (math.radians(90-view["pitch"]), 0, -math.radians(view["yaw"]))
        render(name, 800, 450, 5)

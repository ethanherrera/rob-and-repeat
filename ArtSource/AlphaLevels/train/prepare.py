"""Adapt the approved Studio train in memory. Save only the parked alpha scene."""
import json
from functools import lru_cache
from pathlib import Path

import bpy
import bmesh

HERE = Path(__file__).resolve().parent
STUDY = Path.home() / "projects/Rob and Repeat Studio/studies/train"
SCENE = HERE / "Copperlark.blend"


@lru_cache(None)
def infill(name, size, color):
    """Link repeating architectural parts, using the study's enamel palette."""
    mesh = bpy.data.meshes.new(name)
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1)
    bmesh.ops.scale(bm, verts=bm.verts[:], vec=size)
    bm.to_mesh(mesh)
    bm.free()
    mesh.materials.append(bpy.data.materials["Enamel " + color])
    return mesh


def block(collection, name, location, size, color, parent=None):
    obj = bpy.data.objects.new(name, infill(name, size, color))
    collection.objects.link(obj)
    obj.parent = parent
    obj.location = location
    return obj


def finish_platform(group, root, hue):
    # Studio steps leave the scrolling edge of the original overhead map.
    # Return them to a matching guarded timber landing in the stationary tour.
    def timber(x, y, z, w, d, h, color):
        return block(group, "Station joinery", (x, y, z), (w, d, h), color, root)

    sx = -2.243
    timber(sx, -4.414, -.463, 1.686, 1.51, .184, "546575")
    for i in range(5):
        timber(sx, -3.827-.297*i, -.374, 1.68, .292, .10, ("AE825E", "996645")[i%2])
    for side in (-1, 1):
        x = sx+side*.796
        timber(x, -5.09, -.538, .116, .116, 2.486, hue)
        timber(x, -5.09, .7, .142, .142, .074, "E8B96E")
        for h in (.104, .58):
            timber(x, -4.355, h, .078, 1.51, .075, hue)
            if side == 1:
                timber(sx, -5.09, h, 1.57, .078, .075, hue)
    if root.location.x in (-16, 48):
        x = -7.937 if root.location.x == -16 else 7.937
        for y in (-.05, 1.955):
            timber(x, y, .513, .09, .09, 1.045, hue)
            timber(x, y, 1.041, .128, .128, .112, "E8B96E")
        for h in (.397, .978):
            timber(x, -.06, h, .074, 4.04, .077, hue)


def open_cab(collections):
    # The Studio locomotive has individually capped livery bands. Their back
    # and horizontal faces cut through the instrument console from inside.
    nose = bpy.data.objects["E-17 • streamliner"].data
    pane = bpy.data.materials["Enamel 245069"].copy()
    pane.name = "Swatch_7CCADD"  # shared transparent glazing in Store.ApplyPaints
    pane.node_tree.nodes["Principled BSDF"].inputs["Alpha"].default_value = .16
    nose.materials.append(pane)
    bm = bmesh.new()
    bm.from_mesh(nose)
    caps = []
    for face in bm.faces:
        center = face.calc_center_median()
        if all(abs(v.co.x-4.8) < .0001 for v in face.verts) and center.z > 0:
            caps.append(face)
        elif len(face.verts) == 11 and .01 < center.z < 2.26:
            caps.append(face)
        elif len(face.verts) == 4 and center.x > 4.8 and abs(center.z-1.7545) < .001:
            face.material_index = len(nose.materials)-1
    assert caps and any(f.material_index == len(nose.materials)-1 for f in bm.faces)
    bmesh.ops.delete(bm, geom=caps, context="FACES_ONLY")
    bm.to_mesh(nose)
    bm.free()
    cab = collections["06"]
    block(cab, "Cab floor", (69.28, 0, -.027), (1.33, 3.37, .082), "192936")
    block(cab, "Dash", (70.02, 0, .596), (.12, 2.84, 1.204), "192936")
    block(cab, "Dash trim", (69.98, 0, 1.205), (.215, 2.88, .056), "C58D39")
    for side in (-1, 1):
        block(cab, "Window return", (68.88, side*1.51, 1.714), (.24, .54, 1.254), "192936")
        block(cab, "Side panel", (69.38, side*1.14, .6), (1.21, .64, 1.198), "163B3F")

    # The closed service aisle has no daylight. The lit enamel exports as a
    # luminous swatch. The soft area lights are for the editable scene only.
    for x in (57.75, 60.29, 62.83, 65.37, 67.91):
        for z, w, d, h, color in ((2.317, .38, 1.73, .074, "546575"),
                                  (2.269, .308, 1.14, .062, "C58D39"),
                                  (2.231, .209, 1.044, .057, "*FFE2A0")):
            block(collections["23"], "Service light", (x, 0, z), (w, d, h), color)
        fill = bpy.data.objects["Cabin lights"].copy()
        fill.name = "Engine light"
        fill.location = (x, 0, 2.15)
        collections["71"].objects.link(fill)


def park():
    bpy.ops.wm.open_mainfile(filepath=str(STUDY / "Copperlark.blend"), load_ui=False,
                             use_scripts=False)
    scene = bpy.context.scene
    scene.frame_set(1)
    bpy.context.preferences.filepaths.save_version = 0
    collections = {c.name[:2]: c for c in bpy.data.collections}
    # The Studio cast includes seated groups nested inside the carriages.
    remove = set()
    # Collection 48 is the offstage browser parallax library in newer files.
    excluded = set(collections).intersection(("09", "48", "64", "65"))
    for code in excluded:
        remove.update(collections[code].objects)
    for obj in scene.objects:
        if ("Game model" in obj or obj.name.startswith(("Jewel", "Lockpicks"))):
            remove.add(obj)
            remove.update(obj.children_recursive)
    bpy.data.batch_remove(ids=list(remove))
    for code in excluded:
        bpy.data.collections.remove(collections[code])
    for obj in scene.objects:
        obj.animation_data_clear()
    scene.timeline_markers.clear()
    scene.frame_end = 1
    for key in list(scene.keys()):
        if key != "Cutaway":
            del scene[key]
    scene.name = "Copperlark at rest"
    formation = bpy.data.objects["Copperlark • departure"]
    formation.name = "Copperlark"
    for key in list(formation.keys()):
        del formation[key]

    # Bellwick has two bays. Lay out the other three stops in the same order
    # as the sleeper, parlor and mail doors. Keep their original local origins.
    for code, x in (("52", 32), ("53", 16), ("54", 48)):
        group = collections[code]
        group.hide_render = group.hide_viewport = False
        root, = [o for o in group.objects if not o.parent]
        root.location = (x, -4.201, 0)

    for code, hue in (("51", "205451"), ("52", "226499"), ("53", "A8452B"), ("54", "783854")):
        group = collections[code]
        for root in [o for o in group.objects if not o.parent]:
            finish_platform(group, root, hue)

    # The body on the final three coaches contains its closed leaves. Use
    # the actual open Bellwick body and linked slider pair on every coach.
    shell = bpy.data.objects["Inlaid walls and glazed saloon"].data
    leaves = [o for o in collections["07"].objects if o.name.endswith("Dining")]
    assert len(leaves) == 2
    for n in range(1, 6):
        car = collections[f"{n:02}"]
        body, = [o for o in car.objects if o.name.startswith("Inlaid walls")]
        body.data = shell
        if n > 2:
            for leaf in leaves:
                copy = leaf.copy()
                copy.parent = body.parent
                copy.name = leaf.name.split(" • ")[0] + " • " + car.name.split("/")[-1].strip()
                collections["07"].objects.link(copy)
        x = (n-2)*16
        # Bridge the small visual gap between the running board and platform.
        block(car, "Boarding sill", (x-6.5, -1.886, -.026), (1.036, .48, .074), "546575")
        for y in (-1.755, -1.893, -2.03):
            block(car, "Sill tread", (x-6.5, y, .016), (.982, .026, .01), "E8B96E")

    # Mount the dining bag as closed luggage like the other traveling cases.
    # Keep it and its narrow stand to the side of the boarding aperture.
    bag = bpy.data.objects["CompactDuffle"]
    bag.name = "Dining luggage"
    bag.location.z = .567
    bag.children[0].name = "Case • Dining duffle"
    stand = bpy.data.objects["Stand • foldaway"].copy()
    collections["02"].objects.link(stand)
    stand.parent = bag.parent
    stand.location = (bag.location.x, bag.location.y, 0)
    stand.scale = (.645, .763, 1)

    open_cab(collections)

    # Keep just the dimensions and collision anchors from the measured study.
    # No raid script, passenger, item table or timing data is needed to re-export.
    layout = (STUDY / "assets/layout.js").read_text()
    source = json.loads(layout[layout.index("{"):layout.rindex("}")+1])
    geometry = {k: source[k] for k in ("cars", "hatches", "cabins", "solids")}
    data = bpy.data.texts.new("Measured geometry.json")
    data.use_fake_user = True
    data.write(json.dumps(geometry, indent=2))
    bpy.context.view_layer.update()
    # The source scene carries author's camera paths. Keep all render writes local.
    scene.render.filepath = "//.stills/Copperlark"
    bpy.data.orphans_purge(do_recursive=True)
    assert not any(o.name.startswith(("Jewel", "Lockpicks", "Guest", "Seated guest",
                                       "Customer", "RoyaleAssociate")) for o in scene.objects)
    assert not bpy.data.libraries
    bpy.ops.wm.save_as_mainfile(filepath=str(SCENE), compress=True, relative_remap=False)


if __name__ == "__main__":
    park()

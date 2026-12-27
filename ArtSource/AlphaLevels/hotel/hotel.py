"""Adapt the approved, packed Studio Maravelle to first-person exploration."""
import json
from pathlib import Path
import sys
from math import pi

import bmesh

import bpy

HERE = Path(__file__).resolve().parent
sys.dont_write_bytecode = True
sys.path[:0] = [str(HERE), str(HERE.parent)]
from alpha_export import export
from fixtures import prepare_actions
from placement import arrange, furniture_fronts, check_placement
from check import check
from layout import KEY_HEIGHT, RIGHT, STOPS, controls, layout

SOURCE = Path.cwd()
EDITABLE = HERE / "Maravelle.blend"
PLAN = "Maravelle floor measurements.json"


def fitting(group, parent, name, pos, size, paint, button=False):
    """Solid trim in the original hotel materials. Coordinates are parent-local."""
    mesh = bpy.data.meshes.new(name)
    bm = bmesh.new()
    if button:
        bmesh.ops.create_cone(bm, cap_ends=True, segments=16, radius1=.5,
                              radius2=.5, depth=1)
    else:
        bmesh.ops.create_cube(bm, size=1)
    bm.to_mesh(mesh)
    bm.free()
    mesh.materials.append(bpy.data.materials['Enamel '+paint])
    part = bpy.data.objects.new(name, mesh)
    group.objects.link(part)
    part.parent, part.location, part.scale = parent, pos, size
    if button:
        part.rotation_euler.x = pi/2
    return part


def destination_keys(group, cab, font, level):
    # The original four buttons face the hall. Relabel the rear rail so a
    # visitor walking into the cab can see and select every other stop.
    for x, target in controls(level):
        fitting(group, cab, 'Lift key bezel', (x,1.038,1.357), (.764,.045,.569), '~D79546')
        fitting(group, cab, 'Lift key panel', (x,1.005,1.357), (.726,.032,.531), '102B36')
        fitting(group, cab, 'Lift button', (x,.968,KEY_HEIGHT), (.162,.162,.044),
                '~FFCA65', True)
        fitting(group, cab, 'Lift button light', (x,.939,KEY_HEIGHT), (.111,.111,.018),
                '*FFF2B3', True)
        label = font.copy()
        label.data = font.data.copy()
        group.objects.link(label)
        label.parent, label.location = cab, (x,.98,1.508)
        label.name = 'Lift to '+STOPS[target]
        label.data.body = ('LOBBY', 'GUESTS', 'PENTHOUSE', 'POOL')[target]
        label.data.size = .102 if target == 2 else .13
        label.data.materials[0] = bpy.data.materials['Enamel FCF4DC']


def open_approaches(floors):
    # Keep the whole pool perimeter passable. Move each pot together with
    # its collision footprint a few decimetres clear of the swim lane.
    pots = {(3.317,.737):(3.83,.715), (-10.978,.906):(-11.36,.605),
            (-10.871,8.45):(-10.93,8.955)}
    for solid in floors[3]['solids']:
        name, x, y = solid[:3]
        if name.startswith('Fan palm') and (x,y) in pots:
            solid[1:3] = pots[x,y]
            bpy.data.objects[name].location.xy = solid[1:3]
    # Turn the guest-room catches toward their accessible faces.
    for solid in floors[1]['solids']:
        if solid[0].startswith('Steamer trunk'):
            trunk = bpy.data.objects[solid[0]]
            trunk.rotation_euler.z += pi
            solid[1] = 2*trunk.location.x - solid[1]
            solid[2] = 2*trunk.location.y - solid[2]
            # The original gaps beside the king and between the twins let
            # a visitor stand by the drawers but do not leave a clear approach.
            dx = -.22 if solid[1] < -5.616 else 0
            dy = .55 if -5.616 < solid[1] < .497 else 0
            trunk.location.x += dx
            trunk.location.y += dy
            solid[1] += dx
            solid[2] += dy
    group = bpy.data.collections[floors[0]['collection']]
    root = group.objects[floors[0]['collection']]
    for z, paint in ((.51, '102B36'), (1.05, '~FFCA65')):
        fitting(group, root, 'Stair return rail', (RIGHT,11.972,z), (1.53,.073,.068), paint)
    for x in (-.722, -.36, 0, .36, .722):
        fitting(group, root, 'Stair return post', (RIGHT+x,11.972,.525),
                (.044,.044,1.05), '102B36')


def prepare():
    """Only edit the in-memory copy, then save the isolated alpha master."""
    assert (SOURCE / 'Maravelle.blend').resolve() == Path(bpy.data.filepath).resolve()
    scene = bpy.context.scene
    scene.frame_set(41)  # pocket doors open, observation cab at G, strongbox shut
    raw = (SOURCE / 'game/floors.js').read_text().split('=', 1)[1].strip().rstrip(';')
    # Keep architectural dimensions with the editable source. No raid or loot data.
    floors = [{k: f[k] for k in ('code', 'id', 'collection', 'doors', 'solids')}
              for f in json.loads(raw)]
    open_approaches(floors)
    bpy.data.texts.new(PLAN).write(json.dumps(floors, ensure_ascii=False, indent=2))
    discard = set()
    for obj in scene.objects:
        if obj.get('mobile') == 'ambient' or obj.get('original', '').startswith(
                ('ArtSource/Jewelry/', 'ArtSource/Equipment/')):
            discard.update([obj, *obj.children_recursive])
    bpy.data.batch_remove(ids=list(discard))
    for obj in scene.objects:
        if obj.animation_data:
            obj.animation_data_clear()
        if obj.get('mobile'):
            del obj['mobile']
        if obj.name.startswith('Glass shutter'):
            obj.location.x = 1.29 if obj.location.x > 0 else -1.29
    car = bpy.data.objects['Panorama car  /  4 stops']
    parts = list(car.children)
    for f in floors:
        group = bpy.data.collections[f['collection']]
        portal = group.objects['Panorama lift · '+f['code']]
        numeral = next(o for o in portal.children if o.type == 'FONT')
        numeral.data.body = f['code']
        cab = car
        if f['id']:
            cab = car.copy()
            group.objects.link(cab)
            cab.parent = portal
            for part in parts:
                copy = part.copy()
                group.objects.link(copy)
                copy.parent = cab
        destination_keys(group, cab, numeral, f['id'])
    # The Studio glazing uses Transparent + Mix Shader. Identify the shared
    # glass paint explicitly because its Principled shader is fully opaque.
    bpy.data.materials['Enamel !4AC8DC'].name = 'Swatch_7CCADD'
    for m in bpy.data.materials:
        if m.name.startswith('Enamel '):
            code = m.name.split()[1]
            m.name = 'Swatch_'+('L' if code.startswith('*') else '')+code.lstrip('~!*')
    bpy.context.view_layer.update()
    scene.timeline_markers.clear()
    scene.frame_start = scene.frame_end = 1
    scene.frame_set(1)
    scene.render.filepath = '//'
    scene.name = "Maravelle"
    bpy.data.orphans_purge(do_recursive=True)
    bpy.context.preferences.filepaths.save_version = 0
    bpy.ops.wm.save_as_mainfile(filepath=str(EDITABLE), compress=True, relative_remap=False)


if Path(bpy.data.filepath).resolve() != EDITABLE:
    prepare()
scene = bpy.context.scene
floors = json.loads(bpy.data.texts[PLAN].as_string())
items = arrange(scene, floors)
fronts = furniture_fronts(items, floors)
result = layout(floors)
moving = prepare_actions(scene, floors, result)
objects = [o for o in scene.objects if o.type in ('MESH', 'FONT', 'CURVE')]
assert all(o.get('mobile') is None and o.data.get('family') != 'Cast' for o in objects)
assert all(not o.animation_data for o in scene.objects)
print("Maravelle", len(objects), "objects", {k:len(v) for k,v in result.items() if isinstance(v,list)})
access, boxes = check(result)
check_placement(fronts, access, boxes)
if "--check" not in sys.argv:
    export("hotel", objects, result, moving=moving)

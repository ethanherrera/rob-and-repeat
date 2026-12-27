"""Export Kitefin Cay with interactive fittings assembled over the clean local scene."""
from pathlib import Path
import json
import sys

import bmesh
import bpy

HERE = Path(__file__).resolve().parent
SOURCE = HERE / 'Kitefin-Cay.blend'
FOOTPRINTS = 'Kitefin Cay footprints.json'
sys.dont_write_bytecode = True
sys.path.insert(0, str(HERE))
sys.path.insert(0, str(HERE.parent))
import cay


def inside_skin(obj):
    """Give the open curved canopy an inside face for back-face culled paint."""
    mesh = obj.data
    bm = bmesh.new()
    bm.from_mesh(mesh)
    bm.faces.ensure_lookup_table()
    # The first three runs on the removable roof are the curved shell panels.
    outside = [bm.faces[i] for i in range(16+11+16)]
    assert all(len(f.verts) == 4 and f.normal.z > 0 for f in outside)
    copies = bmesh.ops.duplicate(bm, geom=outside)['geom']
    for v in copies:
        if isinstance(v, bmesh.types.BMVert):
            v.co.y *= .991
            v.co.z = 2.17 + (v.co.z-2.17)*.991
    bmesh.ops.reverse_faces(bm, faces=[f for f in copies if isinstance(f, bmesh.types.BMFace)])
    bm.to_mesh(mesh)
    bm.free()
    mesh.update()


def open_trim(obj):
    """Stop the longitudinal ceiling trim at each side of the existing boarding door."""
    mesh = obj.data
    bm = bmesh.new()
    bm.from_mesh(mesh)
    # The headliner is local to the airframe. Its eight-metre trim bars otherwise
    # span the open doorway at face height. Preserve the forward and aft stubs.
    bars = [v for v in bm.verts if -1.27 < v.co.y < -.84 and
            3.02 < v.co.z < 3.362 and (v.co.x < -4 or v.co.x > 4.45)]
    assert len(bars) == 24, (obj.name, len(bars))
    faces = set(f for v in bars for f in v.link_faces)
    copies = bmesh.ops.duplicate(bm, geom=list(faces))['geom']
    for v in bars:
        v.co.x = min(v.co.x, 2.22)
    for v in copies:
        if isinstance(v, bmesh.types.BMVert):
            v.co.x = max(v.co.x, 3.961)
    bm.to_mesh(mesh)
    bm.free()
    mesh.update()


def prepare():
    study = Path.cwd()
    bpy.ops.wm.open_mainfile(filepath=str(study/'Kitefin-Cay.blend'), load_ui=False, use_scripts=False)
    scene = bpy.context.scene
    assert 'Private airport' in scene.name and not bpy.data.libraries
    raw = (study/'game/field.js').read_text().split('globalThis.Kitefield=')[1]
    props = json.loads(raw.strip().rstrip(';'))['solids']
    assert len(props) == scene['Collision proxies']
    scene.frame_set(75)  # daylight, roofs on, open archive
    scene.timeline_markers.clear()
    groups = {'01', '02', '03', '04', '05', '06', '07', '08', '09', '10', '11',
              '13', '14', '16', '21', '22', '31', '32', '90', '91'}
    banned = ('Jewel', 'Merchandise/', 'parcel', 'energy', 'board', 'Echo •', 'Juno •',
              'Prism lens', 'Tide gate', '11   /   M7', '20   /   Coastal')
    keep = set()
    for obj in scene.objects:
        root = obj
        while root.parent:
            root = root.parent
        if root.name.startswith(banned) or obj.name.startswith(banned):
            continue
        if any(c.name[:2] in groups for c in obj.users_collection):
            keep.add(obj)
    for obj in list(scene.objects):
        if obj not in keep:
            bpy.data.objects.remove(obj, do_unlink=True)
    for col in list(bpy.data.collections):
        if not col.objects:
            bpy.data.collections.remove(col)
    for obj in scene.objects:
        obj.animation_data_clear()
        obj.hide_render = obj.hide_viewport = False
        obj.hide_set(False)
        if obj.name.startswith('Crew kitchenette') or (
                obj.name.startswith('Pomelo bowl') and abs(obj.location.y-17.401) < .01):
            obj.location.y += cay.GALLEY_SHIFT
        if obj.name.startswith('Citrus crate') and 59 < obj.location.x < 61 and obj.location.y > 9.8:
            obj.location.x += cay.FREIGHT_SHIFT
        if obj.name.startswith('Citrus crate') and obj.location.x > 62 and 7 < obj.location.y < 8:
            obj.location.y -= cay.CARGO_LANE
        if obj.name.startswith('Pipit •') and abs(obj.location.x-61.63) < .01:
            obj.location.x -= 1
            obj.location.y -= cay.CARGO_LANE
        if obj.name.startswith('Sorbet service chest'):
            if abs(obj.location.x-31.631) < .01:
                obj.location.x, obj.location.y = cay.WEST_CHEST
            elif abs(obj.location.x-48.147) < .01:
                obj.location.y = cay.EAST_CHEST_Z
        # The overhead study places wall signs across three openings at eye
        # height. Keep the existing artwork on the solid wall next to each door.
        if obj.type == 'MESH' and obj.name == 'POMELO   CARGO':
            obj.location.x = 64.5
            obj.scale.x = .86
        elif obj.type == 'MESH' and obj.name == 'CITRUS   ROOM':
            obj.location.x = -18.61
        elif obj.type == 'MESH' and obj.name == 'SALT   LOUNGE':
            obj.location.x = -5.82
        elif obj.name.startswith('Sea glass') and obj.location.x < 0:
            obj.location.x = -6.29
        if obj.name.endswith('• Lift canopy'):
            inside_skin(obj)
        if obj.name.endswith('• curved headliner'):
            open_trim(obj)
    for mat in bpy.data.materials:
        if mat.node_tree:
            mat.node_tree.animation_data_clear()
    scene.world.node_tree.animation_data_clear()
    scene.frame_start = scene.frame_end = 1
    scene.frame_set(1)
    scene.render.filepath = '//Kitefin-Cay.jpg'
    scene.camera = next(o for o in scene.objects if o.name.endswith('curb') and o.type == 'CAMERA')
    for text in list(bpy.data.texts):
        bpy.data.texts.remove(text)
    footprints = [dict(name=p['name'], box=p['box'], shade=p['shade'])
                  for p in props if p['name'] not in cay.EXCLUDE]
    bpy.data.texts.new(FOOTPRINTS).write(json.dumps(footprints, ensure_ascii=False, indent=2))
    scene['Collision proxies'] = len(footprints)
    scene['Study'] = 'ROB-110 / Kitefin Cay static tour from ROB-98'
    scene['Controls'] = 'See README.md. Open archive, both aircraft parked.'
    scene.name = 'Kitefin Cay'
    bpy.context.preferences.filepaths.save_version = 0
    bpy.data.orphans_purge(do_recursive=True)
    bpy.context.view_layer.update()
    assert all(f.packed_file for f in bpy.data.fonts if 'Barlow' in f.name)
    assert not any(o.name.startswith(('Jewel', 'Merchandise/', 'Tide gate', 'Prism lens',
                                     'Lio •', 'Tala •', 'Echo •', 'Juno •', '../Robbery/'))
                   for o in scene.objects)
    assert len([o for o in scene.objects if o.name.endswith('• Lift canopy')]) == 2
    assert len([o for o in scene.objects if o.name.endswith('• curved headliner')]) == 2
    bpy.ops.wm.save_as_mainfile(filepath=str(SOURCE), compress=True)


def fit(scene, layout):
    from doors import thresholds
    from environment import clean, clear_sweeps, overhead
    from fittings import Kit
    from storage import install
    from pier import fit_mesh

    clean(scene)
    fit_mesh(scene)
    kit = Kit(scene, layout)
    clear_sweeps(kit)
    overhead(kit)
    thresholds(kit)
    install(kit)
    from compartments import separate_compartments
    from storage import cabinet_handles
    separate_compartments(kit.actions, cabinet_handles)
    bpy.context.view_layer.update()
    print(len(kit.actions), 'actions,', len(kit.moving), 'moving parts', flush=True)
    return kit.moving


def main():
    args = sys.argv[sys.argv.index('--')+1:] if '--' in sys.argv else []
    if 'prepare' in args:
        prepare()
    else:
        bpy.ops.wm.open_mainfile(filepath=str(SOURCE), load_ui=False, use_scripts=False)
    scene = bpy.context.scene
    footprints = json.loads(bpy.data.texts[FOOTPRINTS].as_string())
    layout = cay.layout(footprints)
    moving = fit(scene, layout)
    objects = [o for o in scene.objects if o.type in {'MESH', 'CURVE', 'FONT'}]
    print('Kitefin Cay', len(objects), 'models', len(layout['boxes']), 'boxes',
          len(layout['inspections']), 'inspections', len(layout['walks']), 'walks', flush=True)
    if 'check' in args:
        from check import DEST, check, check_pier_fbx, check_scene
        published = json.loads((DEST/'Layout.json').read_text())
        check(published)
        check_scene(published, layout, moving)
        check_pier_fbx(published)
        return
    from alpha_export import export
    export('airport', objects, layout, moving=moving)


if __name__ == '__main__':
    main()

"""Prepare the approved opening-night scene and export its walkable museum."""
from pathlib import Path
import json
import math
import sys

import bpy

HERE = Path(__file__).resolve().parent
SOURCE = HERE / 'Vesper on the Quay.blend'
SURVEY = 'Museum survey.json'
sys.dont_write_bytecode = True
sys.path.insert(0, str(HERE))
sys.path.insert(1, str(HERE.parent))


def section(number):
    return next(c for c in bpy.context.scene.collection.children
                if c.name.startswith(f'{number:02} | '))


def cutaway(enabled):
    for number in (4, 5, 6, 10):
        group = section(number)
        group.hide_render = group.hide_viewport = enabled == (number in (5, 6))
    bpy.context.view_layer.update()


def repair_clipped_tiles():
    """Collapse repeated corners created when a diagonal passes through a tile vertex."""
    import bmesh
    for obj in section(2).objects:
        if not obj.name.startswith('Mosaic | '):
            continue
        mesh = obj.data
        if not any(p.loop_total > 4 for p in mesh.polygons):
            continue
        # Painted tiles have 16 mm grout. Only weld coincident vertices within 0.01 mm.
        before = len(mesh.vertices)
        paint = [p.material_index for p in mesh.polygons]
        area = sum(p.area for p in mesh.polygons)
        bm = bmesh.new()
        try:
            bm.from_mesh(mesh)
            bmesh.ops.remove_doubles(bm, verts=list(bm.verts), dist=.00001)
            bm.to_mesh(mesh)
        finally:
            bm.free()
        mesh.update()
        assert paint == [p.material_index for p in mesh.polygons]
        assert abs(area - sum(p.area for p in mesh.polygons)) < .0001
        assert all(p.normal.z > .999 for p in mesh.polygons)
        print(obj.name, before-len(mesh.vertices), 'duplicate corners removed', flush=True)


def prepare(study):
    # Only this initial conversion needs the read-only Studio study.
    assert study != HERE and (study / SOURCE.name).exists()
    bpy.ops.wm.open_mainfile(filepath=str(study / SOURCE.name), use_scripts=False)
    scene = bpy.context.scene
    assert scene['visit'] == 'Opening night'
    raw = (study / 'heist/venue.js').read_text().split('=', 1)[1].strip().rstrip(';')
    plan = json.loads(raw)[0]
    assert (len(plan['rooms']), len(plan['doors']), len(plan['props'])) == (23, 40, 101)
    survey = {key: plan[key] for key in ('rooms', 'walls', 'doors', 'props', 'start', 'frame')}
    furniture = section(7)
    for f in survey['props']:
        # The two east-wall cabinet fronts and indicator otherwise face into the wall.
        at = [o for o in furniture.objects
              if math.dist(o.location.xy, (f['x'], f['y'])) < .001]
        assert len(at) == 1 and at[0].instance_collection, f
        obj = at[0]
        if f['type'] in ('cabinet', 'rack', 'switch'):
            f['angle'] = -90
            obj.rotation_euler.z = math.radians(f['angle'])
        if f['type'] == 'ruby':
            f['name'] = obj.name = 'Travel case'
            obj.instance_collection.name = 'Kit | Travel case'
        if f['type'] == 'workbell':
            f['name'] = obj.name = 'Metals workbench'
            obj.instance_collection.name = 'Kit | Metals workbench'
        f.pop('block', None)

    # Remove people, loose raid stock (including the bell), and optional gates.
    for number in (8, 12, 13):
        group = section(number)
        for obj in list(group.objects):
            bpy.data.objects.remove(obj, do_unlink=True)
        bpy.data.collections.remove(group)
    # The original pedestal includes a sample ring. Keep its velvet mount and glass.
    for obj in list(bpy.data.collections['Original | Pedestal'].objects):
        if obj.name.startswith(('Torus', 'Icosphere')):
            bpy.data.objects.remove(obj, do_unlink=True)
    for group in list(bpy.data.collections):
        if group.name.startswith(('Kit | Ticket ', 'Rob and Repeat | BackOffice')):
            for obj in list(group.objects):
                if obj.name.split('.')[0] in ('Coins', 'ShiftLedger', 'Coffee', 'ManilaFolders'):
                    bpy.data.objects.remove(obj, do_unlink=True)
    for obj in section(1).objects:
        if obj.name.startswith('Pick up'):
            obj.name = 'Quay mosaic'
    repair_clipped_tiles()
    bpy.data.orphans_purge(do_recursive=True)
    text = bpy.data.texts.new(SURVEY)
    text.use_fake_user = True
    text.write(json.dumps(survey, ensure_ascii=False, indent=2))
    scene.name = 'Vesper on the Quay'
    scene['description'] = ('Walkable opening night. For the cutaway hide 05 and 06, show 04 '
                            'and 10, then switch the camera to plate. Survey in Text Editor.')
    scene.camera = bpy.data.objects['clock']
    scene.render.filepath = '//'
    scene.view_settings.exposure = .47
    sky = scene.world.node_tree.nodes['Background']
    sky.inputs[0].default_value = (.087, .176, .296, 1)
    sky.inputs[1].default_value = .27
    cutaway(False)

def save_source(site, destination=SOURCE):
    text = bpy.data.texts[SURVEY]
    text.clear()
    text.write(json.dumps(site, ensure_ascii=False, indent=2))
    bpy.data.orphans_purge(do_recursive=True)
    bpy.context.preferences.filepaths.save_version = 0
    assert bpy.ops.wm.save_as_mainfile(filepath=str(destination), compress=True,
                                      relative_remap=False)=={'FINISHED'}


def clear_cafe_entrance(objects):
    """Move the café lightbox and its four shades together onto solid wall."""
    from mathutils import Matrix
    names = {'Café lights', 'Frosted shade', 'Frosted shade.001',
             'Frosted shade.002', 'Frosted shade.003'}
    parts = [obj for obj in objects if obj.name in names]
    assert len(parts) == len(names), 'Check the café lightbox against the entrance'
    move = Matrix.Translation((-3.29, 0, 0))
    for obj in parts:
        obj.matrix_world = move @ obj.matrix_world
    bpy.context.view_layer.update()


def geometry():
    """Keep linked fixture kits editable on disk. Realize nested parts only in memory."""
    cutaway(False)
    scene = bpy.context.scene
    assert not bpy.data.libraries
    assert all(f.filepath == '<builtin>' or f.packed_file for f in bpy.data.fonts)
    bpy.ops.object.select_all(action='DESELECT')
    for obj in section(7).objects:
        assert obj.instance_type == 'COLLECTION'
        obj.select_set(True)
    assert len(bpy.context.selected_objects) == 101
    bpy.ops.object.duplicates_make_real(use_base_parent=False, use_hierarchy=False)
    bpy.context.view_layer.update()
    objects = [obj for obj in scene.objects if obj.visible_get() and
               obj.type in ('MESH', 'CURVE', 'FONT', 'SURFACE')]
    # Blender 5.2 realizes a beveled curve (and its evaluated surface) twice.
    # Identical text/curve data at the same transform contributes one surface.
    unique = {}
    for obj in objects:
        key = obj
        if obj.type in ('FONT', 'CURVE'):
            key = (obj.data.name, tuple(round(q, 5) for row in obj.matrix_world for q in row))
        unique[key] = obj
    objects = list(unique.values())
    clear_cafe_entrance(objects)
    # The imported jewelry pedestal uses plain hex names. Preserve its glass swatch.
    glass = bpy.data.materials['7CCADD']
    glass.name = 'Swatch_7CCADD'
    for part, count in [('Eclipsing moon', 1), ('Kiln glass', 150), ('Articulated rib', 28),
                        ('DeskDrawer1', 2), ('Transit box', 10), ('Panelled dado', 128),
                        ('Upper wall', 127), ('Drawing cut', 0), ('Optional gate', 0),
                        ('The recovered bell', 0), ('Coins', 0), ('Uniform', 0)]:
        found = sum(o.name.split('.')[0] == part for o in objects)
        assert found == count, (part, found, count)
    print('Visible museum parts', len(objects), flush=True)
    return objects


def audit_hang(site):
    """Every frame must sit on one uninterrupted wall above the dado rail."""
    from mathutils import Vector
    from museum_rooms import middle
    parts = list(section(5).objects)
    frames = [o for o in parts if o.name.split('.')[0]=='Frame']
    assert len(frames)==12 and all(w['kind']!='display' for w in site['walls'])
    for obj in frames:
        corners = [obj.matrix_world@Vector(v) for v in obj.bound_box]
        assert min(p.z for p in corners)>1.106,obj.name
        face = obj.matrix_world.to_3x3().col[1].xy.normalized()
        back = max(p.xy.dot(face) for p in corners)

        def supported(wall):
            if wall['kind']!='wall':
                return False
            a,b = [Vector(wall[k]) for k in ('a','b')]
            axis = (b-a).normalized()
            if abs(axis.dot(face))>.001:
                return False
            depth = .13 if len(wall['rooms'])==1 else .105
            if abs(a.dot(face)-back-depth)>.001:
                return False
            return all(.1 < (p.xy-a).dot(axis) < (b-a).length-.1 for p in corners)
        assert sum(supported(w) for w in site['walls'])==1,obj.name

    rooms = {r['id']:r for r in site['rooms']}
    assert len([o for o in parts if o.name.startswith('Cornice | ')])==len(rooms)-1
    for wall in site['walls']+site['doors']:
        if len(wall['rooms'])<2:
            continue
        name = {'wall':'Upper wall','glass':'Window head','door':'Lintel'}[wall['kind']]
        obj, = [o for o in parts if o.name.split('.')[0]==name
                and math.dist(o.location.xy,middle(wall))<.001]
        for key in wall['rooms']:
            room = rooms[key]
            paint = bpy.data.objects[room['name']+' | ceiling'].active_material
            across = Vector(room['center'])-Vector(middle(wall))
            face, = [p for p in obj.data.polygons if abs(p.normal.y)>.99 and
                     (obj.rotation_euler.to_matrix()@p.normal).xy.dot(across)>0]
            assert obj.data.materials[face.material_index]==paint,(key,obj.name)
    print('12 supported frames, continuous room crowns and room-side wall finishes checked.',
          flush=True)


def audit_source(site):
    """Tie the survey to the visible shell, including every open threshold."""
    audit_hang(site)

    def near(objects, point):
        hits = [o for o in objects if math.dist(o.location.xy, point) < .001]
        assert len(hits) == 1, (point, hits)
        return hits[0]

    def parts(name):
        return [o for o in section(3).objects if o.name.split('.')[0] == name]

    for obj in section(2).objects:
        if obj.name.startswith('Mosaic | '):
            for face in obj.data.polygons:
                corners = {tuple(obj.data.vertices[i].co) for i in face.vertices}
                assert len(corners) == face.loop_total and face.area > .0001, obj.name
    for key, name, overlap in [('doors', 'Sill', 0), ('walls', 'Panelled dado', .06)]:
        objects = parts(name)
        assert len(objects) == len(site[key])
        for span in site[key]:
            a, b = span['a'], span['b']
            obj = near(objects, [(x+y)/2 for x, y in zip(a, b)])
            assert abs(obj.dimensions.x - math.dist(a, b) - overlap) < .001, span
            angle = math.atan2(b[1]-a[1], b[0]-a[0])
            assert abs(math.sin(obj.rotation_euler.z-angle)) < .001
    headers, lintels = [[obj for obj in section(5).objects if obj.name.split('.')[0]==n]
                        for n in ('Architrave','Lintel')]
    for door in site['doors']:
        a,b = door['a'],door['b']
        pos = [(x+y)/2 for x,y in zip(a,b)]
        header, lintel = near(headers,pos),near(lintels,pos)
        h = door['head']
        assert abs(header.location.z-header.dimensions.z/2-h)<.001,door
        assert abs(header.dimensions.x-math.dist(a,b)-.137)<.001,door
        assert abs(lintel.dimensions.x-math.dist(a,b)-.018)<.001,door
        gap = lintel.location.z-lintel.dimensions.z/2-h
        assert .05 < gap < header.dimensions.z,(door,gap)
    for f in site['props']:
        kit = near(section(7).objects, (f['x'], f['y']))
        assert abs(kit.rotation_euler.z-math.radians(f['angle'])) < .001
        assert abs(kit['play_width']-f['w']) < .001
        assert abs(kit['play_depth']-f['d']) < .001


def render(camera, site, portals):
    """Source evidence only. The Unity export includes no cameras or lights."""
    scene = bpy.context.scene
    work = HERE / '.work'
    work.mkdir(exist_ok=True)
    shots = {
        'world': (1536, 960, 6, HERE / 'Cutaway.jpg'),
        'clock': (1280, 800, 8, HERE / 'Meridian.jpg'),
        'plate': (2448, 1656, 6, work / 'plate.jpg'),
    }
    width, height, samples, where = shots.get(camera, (1024, 640, 6, work / (camera+'.jpg')))
    scene.camera = bpy.data.objects[camera]
    opened = camera in ('world', 'plate')
    cutaway(opened)
    for obj in portals:
        obj.hide_render = opened
    if camera == 'plate':
        assert scene.camera.data.ortho_scale == 68 and abs(scene.camera.location.y-2) < .001
        (work / 'survey.json').write_text(json.dumps(site, ensure_ascii=False))
    sky = scene.world.node_tree.nodes['Background']
    sky.inputs[0].default_value = (.007, .020, .038, 1) if opened else (.087, .176, .296, 1)
    sky.inputs[1].default_value = .62 if opened else .27
    scene.view_settings.exposure = -.31 if opened else .47
    scene.render.resolution_percentage = 100
    scene.render.resolution_x = width
    scene.render.resolution_y = height
    scene.render.image_settings.file_format = 'JPEG'
    scene.render.image_settings.quality = 95
    scene.cycles.samples = samples
    scene.render.filepath = str(where)
    print('Rendering', where, flush=True)
    bpy.ops.render.render(write_still=True)


def check_export(folder, site, level):
    """Read back the exported mesh separately from the collision tests."""
    from itertools import product
    import re
    from mathutils import Vector
    from museum_review import check_open, motion
    from check_walks import xz

    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=str(folder / 'World.fbx'), use_anim=False)
    bpy.context.view_layer.update()
    scene = bpy.context.scene
    graph = bpy.context.evaluated_depsgraph_get()
    objects = list(scene.objects)
    nodes = {p['node']: p for a in level['actions'] for p in a['parts']}
    assert all(o.type == 'MESH' and (o.name.startswith('museum_') or o.name in nodes)
               for o in objects)
    assert nodes.keys() <= set(scene.objects.keys())
    materials = {m.name for o in objects for m in o.data.materials}
    assert materials == {'Swatch_7CCADD','Swatch_FFFFFF','Swatch_LFFFFFF'}, materials
    palette = level['palette']
    assert {'7CCADD','C7833E','142E4B','FFE7AE'} <= set(palette)
    assert all(re.fullmatch('[A-F0-9]{6}', color) for color in palette)
    import numpy as np
    slots = set()
    for obj in objects:
        mesh = obj.data
        uv = np.empty(len(mesh.loops)*2, dtype=np.float32)
        mesh.uv_layers.active.uv.foreach_get('vector', uv)
        texels = np.floor(uv.reshape((-1,2))*32).astype(int)
        assert np.all((0<=texels) & (texels<32)), obj.name
        slots.update(np.unique(texels[:,0]+32*texels[:,1]).tolist())
    assert slots == set(range(len(palette)))
    print(len(objects)-len(nodes), 'static batches', len(nodes), 'moving parts',
          len(palette), 'swatches', sum(len(o.data.vertices) for o in objects), 'vertices',
          sum(len(o.data.polygons) for o in objects), 'faces', flush=True)

    # Reopening in Blender retains the shared exporter's FBX half-turn in the XY plane.
    def world(p, h):
        return Vector((-p[0], -p[1], h))

    for action in level['actions']:
        handle = world(xz(action['at']), action['at']['y'])
        distances = []
        for part in action['parts']:
            obj = scene.objects[part['node']]
            local = obj.matrix_world.inverted() @ handle
            ok, point, *_ = obj.closest_point_on_mesh(local)
            assert ok, obj.name
            distances.append((handle-obj.matrix_world@point).length)
            if action['kind'] == 'door':
                box = part['box']
                centre = world(xz(box['center']), box['center']['y'])
                lo, hi = (obj.matrix_world@Vector(obj.bound_box[i]) for i in (0,6))
                assert ((lo+hi)/2-centre).length<.003, obj.name
                size = sorted((abs(hi.x-lo.x), abs(hi.y-lo.y)))
                assert abs(size[1]-box['size']['x']) < .002, obj.name
                assert abs(abs(hi.z-lo.z)-box['size']['y']) < .002, obj.name
                obj.matrix_world = motion(part) @ obj.matrix_world
        assert min(distances)<.13, (action['label'],action['at'], distances)
    bpy.context.view_layer.update()
    print('Every action sits within 13 cm of its moving hardware or leaf.',flush=True)

    def support(p):
        hit, point, normal, *_ = scene.ray_cast(graph, world(p, 1.80), (0, 0, -1), distance=2)
        # The edges of the exterior flagstones have a 45 degree bevel.
        assert hit and -.06 <= point.z <= .18 and normal.z > .7, (p, hit, point, normal)
        return point.z

    heights = [support(xz(level['spawn']))]
    heights.extend(support(xz(view['at'])) for view in level['views'])
    for walk in level['walks']:
        for start, end in zip(walk['points'], walk['points'][1:]):
            a, b = xz(start), xz(end)
            length = math.dist(a, b)
            count = math.ceil(length/.15)
            dx, dz = (b[0]-a[0])/length, (b[1]-a[1])/length
            for offset in (-.28, 0, .28):
                for i in range(count+1):
                    t = length*i/count
                    p = a[0]+dx*t-dz*offset, a[1]+dz*t+dx*offset
                    heights.append(support(p))
    print(len(heights), 'support and headroom probes', round(min(heights), 4),
          round(max(heights), 4), flush=True)

    # The coral frames are open. Check proximity to a real surface on every fixture.
    directions = [Vector(ray).normalized() for ray in product((-1, 0, 1), repeat=3) if any(ray)]
    for item in level['inspections']:
        at = world(xz(item['at']), item['at']['y'])
        assert any(scene.ray_cast(graph, at, ray, distance=.16)[0] for ray in directions), item
    print('Every inspection point has a visible surface within 16 cm.', flush=True)
    check_open(site,level)


def main():
    assert bpy.app.background, 'Use the Studio background wrapper.'
    from alpha_export import DEST, export
    from museum_layout import layout
    from check_walks import verify
    args = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else []
    if '--studio' in args:
        prepare(Path(args[args.index('--studio') + 1]).resolve())
    else:
        bpy.ops.wm.open_mainfile(filepath=str(SOURCE), use_scripts=False)
    survey = json.loads(bpy.data.texts[SURVEY].as_string())
    from museum_rooms import revise
    if '--studio' in args:
        revise(survey)
        audit_source(survey)
        save_source(survey)
    audit_source(survey)
    level = layout(survey)
    from museum_motion import assemble
    objects, moving = assemble(survey, level, geometry())
    verify(survey, level)
    print(len(level['actions']), 'actions', len(moving), 'moving nodes', flush=True)
    if '--render' in args:
        # Use the same furniture, edited walls and sign removal as the FBX.
        # Show door openings on the plan. The eye-level render keeps the leaves.
        keep = set(objects) | {o for parts in moving.values() for o in parts}
        keep.update(section(4).objects)
        for obj in bpy.context.scene.objects:
            if obj.type in ('MESH','CURVE','FONT','SURFACE'):
                obj.hide_render = obj not in keep
        portals = [o for key,parts in moving.items() if key.startswith('Portal') for o in parts]
        portals += [o for o in objects if o.name.startswith('Entrance drive')]
        for camera in args[args.index('--render')+1:]:
            render(camera, survey, portals)
        return
    if '--check' in args:
        saved = json.loads((DEST / 'museum/Layout.json').read_text())
        level['palette'] = saved['palette']
        assert level == saved
        check_export(DEST / 'museum', survey, level)
    else:
        export('museum', objects, level, moving=moving)


if __name__ == '__main__':
    main()

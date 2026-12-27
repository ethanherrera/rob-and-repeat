"""Shared Blender -> Unity export. Uses the same metre axes and swatches as store.py."""
from collections import defaultdict
from pathlib import Path
import json
import math
import re

import bpy
import numpy as np
from mathutils import Matrix, Vector

DEST = Path(__file__).resolve().parents[2] / 'Assets/Resources/AlphaLevels'


def swatch(material):
    if not material:
        return 'BFB9AD'
    match = re.fullmatch(r'Swatch_(L?[a-fA-F0-9]{6})(?:\.\d+)?', material.name)
    if match:
        return match[1].upper()
    base = material.diffuse_color
    lit = False
    if material.node_tree:
        for shader in material.node_tree.nodes:
            if shader.type != 'BSDF_PRINCIPLED':
                continue
            base = shader.inputs['Base Color'].default_value
            emission = shader.inputs.get('Emission Color')
            if shader.inputs['Alpha'].default_value < .55 or shader.inputs['Transmission Weight'].default_value > .45:
                return '7CCADD'  # Store.ApplyPaints glass
            if emission and shader.inputs['Emission Strength'].default_value > .15 and max(emission.default_value[:3]) > .03:
                base = emission.default_value
                lit = True
            break
    def channel(c):
        c = min(1., max(0., c))
        return round(255 * (12.92*c if c <= .0031308 else 1.055*c**(1/2.4)-.055))
    return ('L' if lit else '') + ''.join(f'{channel(c):02X}' for c in base[:3])


def paint_atlas(mesh, paints, slots, materials):
    # Each face samples a single texel. Keep glass and emission in their own passes.
    def surface(code):
        if code == '7CCADD':
            return code
        return 'LFFFFFF' if code.startswith('L') else 'FFFFFF'

    kinds = sorted({surface(c) for c in set(paints)})
    for code in kinds:
        if code not in materials:
            name = 'Swatch_' + code
            materials[code] = bpy.data.materials.get(name) or bpy.data.materials.new(name)
        mesh.materials.append(materials[code])
    by_code = {c: kinds.index(surface(c)) for c in set(paints)}
    mesh.polygons.foreach_set('material_index', [by_code[c] for c in paints])
    lengths = np.empty(len(paints), dtype=np.int32)
    mesh.polygons.foreach_get('loop_total', lengths)
    indices = np.repeat([slots[c] for c in paints], lengths)
    # A small UV polygon inside the texel also permits tangent reconstruction.
    corner = np.arange(len(indices)) - np.repeat(np.cumsum(lengths)-lengths, lengths)
    angle = corner * (2*math.pi) / np.repeat(lengths, lengths)
    coords = np.empty((len(indices), 2), dtype=np.float32)
    coords[:,0] = (indices % 32 + .5 + .18*np.cos(angle)) / 32
    coords[:,1] = (indices // 32 + .5 + .18*np.sin(angle)) / 32
    mesh.uv_layers.new(name='Paint', do_init=False).uv.foreach_set('vector', coords.ravel())


def export(slug, objects, layout, moving=None):
    """Bake evaluated geometry in spatial batches for frustum culling without thousands of GameObjects."""
    assert re.fullmatch('[a-z]+', slug)
    for field in ('spawn', 'boxes', 'views', 'inspections', 'walks'):
        assert layout.get(field), f'{slug}: missing {field}'
    moving = moving or {}
    nodes = [part['node'] for a in layout.get('actions', []) for part in a['parts']]
    assert len(set(nodes)) == len(nodes) and set(nodes) == set(moving), 'One group per moving part'
    owners = {}
    for name, parts in moving.items():
        assert re.fullmatch('[A-Za-z][A-Za-z0-9]*', name), name
        for part in parts:
            assert part not in owners, f'{part.name} moves twice'
            owners[part] = name
    dest = DEST / slug
    dest.mkdir(parents=True, exist_ok=True)
    bpy.context.view_layer.update()
    graph = bpy.context.evaluated_depsgraph_get()
    flip = Matrix.Diagonal((-1., -1., 1., 1.))
    objects = list(dict.fromkeys([*objects, *owners]))
    batches = defaultdict(lambda: ([], [], []))
    codes = {}
    for src in objects:
        if src.type not in ('MESH', 'FONT', 'CURVE', 'SURFACE'):
            continue
        obj = src.evaluated_get(graph)
        mesh = obj.to_mesh()
        if mesh is None:
            continue
        try:
            if not mesh.polygons:
                continue
            transform = flip @ obj.matrix_world
            reverse = transform.to_3x3().determinant() < 0
            # Imported assemblies can have a shared origin kilometres from their bounds.
            # Cluster by physical centre, separating floors and keeping moving parts independent.
            center = transform @ ((Vector(obj.bound_box[0]) + Vector(obj.bound_box[6])) * .5)
            key = owners.get(src) or (math.floor(center.x/9), math.floor(center.y/9), math.floor(center.z/3.5))
            vertices, faces, paints = batches[key]
            start = len(vertices)
            vertices.extend(tuple(transform @ v.co) for v in mesh.vertices)
            palette = []
            for slot in obj.material_slots:
                mat = slot.material
                if mat not in codes:
                    codes[mat] = swatch(mat)
                palette.append(codes[mat])
            for poly in mesh.polygons:
                face = tuple(start+i for i in poly.vertices)
                faces.append(face[::-1] if reverse else face)
                paints.append(palette[poly.material_index] if poly.material_index < len(palette) else 'BFB9AD')
        finally:
            obj.to_mesh_clear()

    assert batches, 'No evaluated geometry'
    bpy.ops.object.select_all(action='DESELECT')
    materials = {}
    assert set(moving).issubset(batches), 'Moving part has no geometry'
    colors = {c for _,_,paints in batches.values() for c in paints}
    layout['palette'] = sorted({c.lstrip('L') for c in colors})
    assert len(layout['palette']) <= 32*32
    slots = {c: layout['palette'].index(c.lstrip('L')) for c in colors}
    # Extend only exposed edges for jumping players. Shots and interaction
    # rays still see the modeled rails at their actual height.
    edges = {
        'train': {'Catwalk edge', 'Catwalk stop', 'Timber rail', 'End rail', 'Lower rail',
                  'Landing side', 'Stair rail', 'Platform edge'},
        'museum': {'Sea wall'},
        'ship': {'Ship rail', 'Quay end', 'Quay edge', 'Berth edge', 'Gangway rail',
                 'Fore rail', 'Aft rail', 'Wing rail', 'Outboard rail', 'Bridge guard'},
        'hotel': {'Quay edge', 'Promenade rail', 'R Pool railing'},
    }.get(slug, set())
    for box in layout['boxes']:
        if box['name'] in edges:
            box['perimeter'] = True
    layout_text = json.dumps(layout, ensure_ascii=False, allow_nan=False, indent=2)
    for i, (key, (vertices, faces, paints)) in enumerate(batches.items()):
        name = key if isinstance(key, str) else f'{slug}_{i}'
        mesh = bpy.data.meshes.new(name)
        mesh.from_pydata(vertices, [], faces)
        mesh.update()
        paint_atlas(mesh, paints, slots, materials)
        mesh.validate()
        # Unity binds moving parts by their exact, stable node name.
        if name in bpy.data.objects:
            bpy.data.objects[name].name = 'Source_' + name
        obj = bpy.data.objects.new(name, mesh)
        assert obj.name == name
        bpy.context.scene.collection.objects.link(obj)
        obj.select_set(True)
    print(slug, len(batches), 'batches', len(slots), 'paints', sum(len(f) for _,f,_ in batches.values()), 'faces')
    # Avoid partially-written files if a worker re-exports during a local build.
    tmp = dest / '.geometry.fbx'
    result = bpy.ops.export_scene.fbx(filepath=str(tmp), use_selection=True,
        object_types={'MESH'}, axis_forward='-Z', axis_up='Y', bake_anim=False, use_custom_props=False)
    assert 'FINISHED' in result
    tmp.replace(dest / 'World.fbx')
    temp = dest / '.layout.json'
    temp.write_text(layout_text+'\n')
    temp.replace(dest / 'Layout.json')

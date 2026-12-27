"""Shared Blender -> Unity export. Uses the same metre axes and swatches as store.py."""
from collections import defaultdict
from pathlib import Path
import json
import math
import re

import bpy
from mathutils import Matrix

DEST = Path(__file__).resolve().parents[2] / 'Assets/AlphaLevels'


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


def export(slug, objects, layout):
    """Bake evaluated geometry in spatial batches for frustum culling without thousands of GameObjects."""
    assert re.fullmatch('[a-z]+', slug)
    for field in ('spawn', 'boxes', 'views', 'inspections', 'walks'):
        assert layout.get(field), f'{slug}: missing {field}'
    layout_text = json.dumps(layout, ensure_ascii=False, allow_nan=False, indent=2)
    dest = DEST / slug
    dest.mkdir(parents=True, exist_ok=True)
    bpy.context.view_layer.update()
    graph = bpy.context.evaluated_depsgraph_get()
    flip = Matrix.Diagonal((-1., -1., 1., 1.))
    objects = list(dict.fromkeys(objects))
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
            origin = transform.translation
            key = tuple(math.floor(x/18) for x in origin)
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
    for i, (vertices, faces, paints) in enumerate(batches.values()):
        mesh = bpy.data.meshes.new(f'{slug}_{i}')
        mesh.from_pydata(vertices, [], faces)
        mesh.update()
        indices = {}
        for code in sorted(set(paints)):
            if code not in materials:
                name = 'Swatch_' + code
                materials[code] = bpy.data.materials.get(name) or bpy.data.materials.new(name)
            indices[code] = len(mesh.materials)
            mesh.materials.append(materials[code])
        mesh.polygons.foreach_set('material_index', [indices[c] for c in paints])
        mesh.validate()
        obj = bpy.data.objects.new(mesh.name, mesh)
        bpy.context.scene.collection.objects.link(obj)
        obj.select_set(True)
    print(slug, len(batches), 'batches', len(materials), 'paints', sum(len(f) for _,f,_ in batches.values()), 'faces')
    # Avoid partially-written files if a worker re-exports during a local build.
    tmp = dest / '.geometry.fbx'
    result = bpy.ops.export_scene.fbx(filepath=str(tmp), use_selection=True,
        object_types={'MESH'}, axis_forward='-Z', axis_up='Y', bake_anim=False, use_custom_props=False)
    assert 'FINISHED' in result
    tmp.replace(dest / 'World.fbx')
    temp = dest / '.layout.json'
    temp.write_text(layout_text+'\n')
    temp.replace(dest / 'Layout.json')

"""Make the editable Sundog tour once from Studio, or re-export the local scene."""
import math
from pathlib import Path
import re
import sys

import bpy
import bmesh
from mathutils import Vector

sys.dont_write_bytecode = True
HERE = Path(__file__).resolve().parent
sys.path[:0] = [str(HERE), str(HERE.parent)]
SOURCE = HERE / 'AlphaShip.blend'
ARGS = sys.argv[sys.argv.index('--')+1:] if '--' in sys.argv else []
BAYS = ('A1', 'C7', 'D9', 'H2', 'U3')
CLOSED = re.compile(r'[A-Za-z]+ (6|12) m(?:\.\d+)?')


def crossover(scene):
    """Bridge the open seam at the U3 turn with the same steel and yellow rails."""
    batch = bmesh.new()

    def bar(x, y, z, w, d, h, slot=0):
        vertices = bmesh.ops.create_cube(batch, size=1)['verts']
        for v in vertices:
            v.co = (x+w*v.co.x, y+d*v.co.y, z+h*v.co.z)
            for f in v.link_faces:
                f.material_index = slot

    bar(.35,-3.625,5.188,3.7,.47,.10)
    for i in range(12):
        bar(-1.34+i*.306,-3.625,5.25,.136,.44,.024,1)
    for z in (5.73,6.235):
        bar(-1.50,-2.42,z,.067,2.8,.067,1)
        bar(.47,-1.04,z,3.99,.067,.067,1)
    for x,y in [(-1.50,-2.44),(-1.50,-1.04),(-.12,-1.04),(1.21,-1.04),(2.45,-1.04)]:
        bar(x,y,5.734,.079,.079,1.07,1)
    mesh = bpy.data.meshes.new('U3 | grating and return rails')
    for color in ['536E76','FAB632']:
        mesh.materials.append(bpy.data.materials['Enamel '+color])
    batch.to_mesh(mesh)
    batch.free()
    group = next(c for c in scene.collection.children if c.name.startswith('11 '))
    group.objects.link(bpy.data.objects.new(mesh.name,mesh))


def prepare():
    # Keep linked skins, packed fonts and editable fittings. Only structural
    # groups belong in this scene, even when a model is hidden at the source.
    scene = bpy.context.scene
    scene.frame_set(23)
    for other in list(bpy.data.scenes):
        if other != scene:
            bpy.data.scenes.remove(other)
    groups = {'01','02','03','04','05','06','10','11','12','13','14',
              '20','21','22','23','24','80','90'}
    keep = {o for c in scene.collection.children if c.name[:2] in groups for o in c.objects}
    for o in list(keep):
        # Every loose prop, including the bag on the pier and the bridge
        # cutters, belongs to its own import pivot. Keep only cargo pivots.
        if o.type == 'EMPTY' and o.name not in BAYS and not CLOSED.fullmatch(o.name):
            keep.difference_update([o, *o.children_recursive])
        if o.type == 'CAMERA' and o.name.startswith('09 |'):
            keep.discard(o)
    for o in list(bpy.data.objects):
        if o not in keep:
            bpy.data.objects.remove(o, do_unlink=True)
    for collection in list(bpy.data.collections):
        if not collection.objects:
            bpy.data.collections.remove(collection)
    scene.name = 'Sundog | Pier 07'
    scene.timeline_markers.clear()
    for o in scene.objects:
        if o.animation_data:
            o.animation_data_clear()
    scene.frame_start = scene.frame_end = 1
    scene.frame_set(1)

    # Keep the original cargo, but clear the 0.93 m aisle all the way to the
    # rear. The first 22 cuboids and their label form the threshold lockbox.
    for code in BAYS:
        root = scene.objects[code]
        length = 12 if code == 'A1' else 6
        mesh = scene.objects[code+' | lockbox, ratchets, shipping labels'].data
        parts = [v for v in mesh.vertices
                 if v.co.x+length/2 < 1.20 and abs(v.co.y) < 1 and v.co.z < 1.05]
        assert len(parts) == 22*8, (code, len(parts))
        offset = Vector((length-1.39, -.29, 0))
        for v in parts:
            v.co += offset
        mesh.update()
        next(o for o in root.children if o.type=='FONT' and o.data.body=='SDG   /   07').location += offset
        # The 94 degree open pose cuts off the narrow route beside the aft
        # stair. Park A1's doors back against the ribs in the twistlock gap.
        if code == 'A1':
            for side, direction in [('left', -1), ('right', 1)]:
                door = scene.objects[code+' | '+side]
                door.location = (-6, direction*1.414, 0)
                door.rotation_euler.z = direction*math.pi/2

    # Leave H2's slatted bins empty, retaining every frame and latch.
    bins = scene.objects['Parcel shelves H2'].data
    fruit = {i for i,m in enumerate(bins.materials)
             if m.name in {'Enamel FFA934','Enamel F6E399','Enamel 6B992F'}}
    assert len(fruit) == 3
    bm = bmesh.new()
    bm.from_mesh(bins)
    remove = {v for f in bm.faces if f.material_index in fruit for v in f.verts}
    bmesh.ops.delete(bm, geom=list(remove), context='VERTS')
    bm.to_mesh(bins)
    bm.free()
    # The source uses a mix shader on these panes. Use the shared transparent
    # paint in Unity, while leaving the actual Blender shader intact.
    bpy.data.materials['Wheelhouse | solar glass'].name = 'Swatch_7CCADD'
    crossover(scene)
    scene.render.filepath = '//Sundog'
    scene.camera = scene.objects['01 | Sundog']
    bpy.data.orphans_purge(do_recursive=True)
    bpy.context.view_layer.update()


def cargo(scene):
    # Read actual placements from the editable objects, including every tier.
    for obj in scene.objects:
        if obj.type != 'EMPTY':
            continue
        match = CLOSED.fullmatch(obj.name)
        assert match or obj.name in BAYS, obj.name
        length = int(match[1]) if match else 12 if obj.name == 'A1' else 6
        x, y, z = (round(v, 4) for v in obj.matrix_world.translation)
        yield obj.name if not match else None, x, y, z, length


def main():
    fresh = '--from-studio' in ARGS
    path = Path.cwd()/'Sundog.blend' if fresh else SOURCE
    bpy.ops.wm.open_mainfile(filepath=str(path), load_ui=False, use_scripts=False)
    scene = bpy.context.scene
    if fresh:
        prepare()
        bpy.context.preferences.filepaths.save_version = 0
        bpy.ops.wm.save_as_mainfile(filepath=str(SOURCE), compress=True)
    print('Sundog scene:', len(scene.objects), 'objects,', len(list(cargo(scene))), 'containers')
    if '--source-only' in ARGS:
        return
    from sundog import layout
    from alpha_export import export
    from fittings import refit
    from cargo import finish
    containers = list(cargo(scene))
    data = layout(containers)
    moving = refit(scene, data, containers)
    finish(scene)
    objects = [o for o in scene.objects if o.type in {'MESH','FONT','CURVE'}]
    # The packed fonts stay editable at their original resolution in the
    # source. Tessellate painted lettering only as finely as its size warrants.
    for o in objects:
        if o.type == 'FONT':
            o.data.resolution_u = 3 if o.data.size < .7 else 5
            o.data.extrude = 0
    from check import verify
    verify(data)
    export('ship', objects, data, moving=moving)


if __name__ == '__main__':
    main()

"""Write room meshes relative to their front edge. Leave street and movable props in the site FBX."""
import bpy
from pathlib import Path

def export_site(site, rooms):
    dest = Path.cwd() / 'Assets/Resources'
    (dest/'Rooms').mkdir(exist_ok=True)
    remaining = set(bpy.context.scene.objects)
    def write(path, objects):
        bpy.ops.object.select_all(action='DESELECT')
        for obj in objects:
            obj.select_set(True)
        bpy.ops.export_scene.fbx(filepath=str(path), use_selection=True, object_types={'MESH'},
                                 axis_forward='-Z', axis_up='Y', bake_anim=False)

    for name, (x,z,groups) in rooms.items():
        meshes = {bpy.data.objects[key] for key in groups}
        assert meshes and meshes <= remaining, name
        remaining -= meshes
        for obj in meshes:
            for v in obj.data.vertices:
                v.co.x += x
                v.co.y += z
            obj.data.update()
        write(dest/'Rooms'/(name+'.fbx'),meshes)
    write(dest/(site+'.fbx'),remaining)

"""Inspect the exported FBX at visitor height, including all open positions."""
from math import radians, pi
from pathlib import Path
import json
import sys

import bpy
import numpy as np
from mathutils import Matrix, Vector

HERE = Path(__file__).resolve().parent
DEST = HERE.parents[2] / 'Assets/Resources/AlphaLevels/museum'


def location(v):
    # The Blender round trip retains the FBX exporter's half turn.
    return Vector((-v['x'],-v['z'],v['y']))


def motion(part, t=1):
    if 'slide' in part:
        return Matrix.Translation(location(part['slide'])*t)
    pivot = location(part['pivot'])
    # A reflection reverses the direction of rotation about the mapped axis.
    axis = -location(part['turn'])
    turn = Matrix.Rotation(radians(axis.length)*t,4,axis.normalized())
    return Matrix.Translation(pivot) @ turn @ Matrix.Translation(-pivot)


def check_open(site, level):
    """Stress the actual imported parts. Passage doors are already open."""
    from itertools import chain
    from math import ceil, dist
    from check_walks import CLEAR, Solid, door_solids, index, reachable, xz
    from museum_layout import vec
    scene = bpy.context.scene
    graph = bpy.context.evaluated_depsgraph_get()
    floor, *fixed = [Solid(b) for b in level['boxes']]
    fixed = [b for b in fixed if b.bottom < 1.83]+door_solids(site,level)
    storage = [a for a in level['actions'] if a['kind']!='door']

    def bounds(name, points):
        axes = list(zip(*points))
        x,z,y = [(min(v)+max(v))/2 for v in axes]
        w,d,h = [max(v)-min(v) for v in axes]
        return Solid(dict(name=name,yaw=0,center=vec(-x,y,-z),size=vec(w,h,d)))

    # Like the common player, start with each storage mesh's closed bounds.
    # Retain the whole travel as well as the much smaller open footprint.
    opened, swept = [], []
    for action in storage:
        for part in action['parts']:
            obj = scene.objects[part['node']]
            corners = [obj.matrix_world@Vector(v) for v in obj.bound_box]
            steps = ceil(max(abs(a) for a in part['turn'].values())/5) if 'turn' in part else 1
            samples = [[motion(part,i/steps)@v for v in corners] for i in range(steps+1)]
            opened.append(bounds(obj.name,samples[-1]))
            swept.append(bounds(obj.name,chain.from_iterable(samples)))
    seen = reachable(xz(level['spawn']),floor,fixed+opened)
    for door in site['doors']:
        a,b = door['a'],door['b']
        axis = int(a[0]==b[0])
        middle = [(u+v)/2 for u,v in zip(a,b)]
        start,end = middle.copy(),middle.copy()
        start[1-axis] -= 1.05
        end[1-axis] += 1.05
        assert all(index(p) in seen for p in (start,middle,end)),door
        for solid in swept:
            assert solid.crossing(start,end,CLEAR) is None,(door,solid.name)
    for walk in level['walks']:
        points = walk['points']
        for a,b in zip(points,points[1:]):
            for solid in opened:
                assert solid.crossing(xz(a),xz(b),CLEAR) is None,(walk['name'],solid.name)
    print('All 80 landings clear throughout storage travel. All six walks clear with '
          'every drawer, lid and cupboard open.',flush=True)

    def front(action):
        # Use the drawer run or outward tangent of the first hinged leaf.
        part = action['parts'][0]
        if 'slide' in part:
            dx,dz = xz(part['slide'])
        else:
            dx,dz = [a-b for a,b in zip(xz(action['at']),xz(part['pivot']))]
            turn = part['turn']['y']
            if turn:
                dx,dz = dz*turn,-dx*turn
        assert max(abs(dx),abs(dz))>.01
        if abs(dx)>abs(dz):
            return (1 if dx>0 else -1),0
        return 0,(1 if dz>0 else -1)

    def standing_place(action):
        x,z = xz(action['at'])
        u,v = front(action)
        target = location(action['at'])
        near = [o for o in fixed+swept if o.clearance((x,z))<2.4]
        for offset in (0,.1,-.1,.2,-.2,.3,-.3):
            for d in (1.05,1.2,.95,1.3,.85,1.4,1.5):
                feet = (x+d*u-offset*v,z+d*v+offset*u)
                if index(feet) not in seen or min(o.clearance(feet) for o in near)<.36:
                    continue
                if dist((*feet,1),(x,z,action['at']['y']))>action['radius']:
                    continue
                eye = Vector((-feet[0],-feet[1],1.65))
                ray = target-eye
                hit,_,_,_,obj,_ = scene.ray_cast(graph,eye,ray.normalized(),distance=ray.length-.32)
                if not hit or any(obj.name==p['node'] for p in action['parts']):
                    return feet
        raise AssertionError(('No clear front approach',action))

    for action in storage:
        standing_place(action)
    case, = [a for a in storage if a['label']=='Travel case']
    view = level['views'][11]
    assert view['name']=='Collections latch' and index(xz(view['at'])) in seen
    assert min(s.clearance(xz(view['at'])) for s in fixed+swept)>=CLEAR
    eye = location(view['at'])+Vector((0,0,1.62))
    aim = Matrix.Rotation(pi-radians(view['yaw']),3,'Z') @ Matrix.Rotation(
        -radians(view['pitch']),3,'X') @ Vector((0,1,0))
    # The authored pose starts 3 cm above the floor. Check the crosshair
    # between the paired pulls both at placement and once the body settles.
    target = location(case['at'])
    for h in (0,.03):
        origin = eye-Vector((0,0,h))
        ray = target-origin
        assert ray.length < case['radius'] and (ray-aim*ray.dot(aim)).length<.03
        assert not scene.ray_cast(graph,origin,aim,distance=ray.length-.06)[0]
    print(len(storage),'clear front approaches and sightlines to the closed fixtures. '
          'Collections crosshair within 3 cm of the latch.',flush=True)


def review(level, opened, indices):
    """Use the real palette indices. Workbench shows the glazing as solid cyan."""
    scene = bpy.context.scene
    frames = HERE / '.work' / ('open' if opened else 'closed')
    frames.mkdir(exist_ok=True,parents=True)
    paints = []
    for code in level['palette']:
        mat = bpy.data.materials.new(code)
        mat.diffuse_color = tuple((int(code[i:i+2],16)/255)**2.2 for i in (0,2,4))+(1,)
        paints.append(mat)
    for obj in scene.objects:
        mesh = obj.data
        uv = np.empty(len(mesh.loops)*2, dtype=np.float32)
        mesh.uv_layers.active.uv.foreach_get('vector',uv)
        slots = np.floor(uv.reshape((-1,2))*32).astype(np.int32)
        starts = np.empty(len(mesh.polygons), dtype=np.int32)
        mesh.polygons.foreach_get('loop_start',starts)
        ids,indices_by_face = np.unique(slots[starts,0]+32*slots[starts,1],return_inverse=True)
        mesh.materials.clear()
        for i in ids:
            mesh.materials.append(paints[i])
        mesh.polygons.foreach_set('material_index',indices_by_face.astype(np.int32))
        mesh.update()
    if opened:
        for action in level['actions']:
            for part in action['parts']:
                obj = scene.objects[part['node']]
                obj.matrix_world = motion(part) @ obj.matrix_world
    bpy.ops.object.camera_add()
    cam = scene.camera = bpy.context.object
    cam.data.lens = 19
    cam.data.clip_start = .05
    scene.render.engine = 'BLENDER_WORKBENCH'
    shade = scene.display.shading
    shade.color_type = 'MATERIAL'
    shade.light = 'STUDIO'
    shade.show_specular_highlight = False
    shade.show_cavity = True
    shade.cavity_type = 'WORLD'
    scene.display.render_aa = '5'
    scene.view_settings.view_transform = 'Standard'
    scene.render.resolution_percentage = 100
    scene.render.resolution_x = 512
    scene.render.resolution_y = 320
    scene.render.image_settings.file_format = 'JPEG'
    scene.render.image_settings.quality = 92
    scene.render.use_persistent_data = True
    for index in indices or range(len(level['views'])):
        view = level['views'][index]
        cam.location = location(view['at'])+Vector((0,0,1.62))
        cam.rotation_euler = (radians(90-view['pitch']),0,pi-radians(view['yaw']))
        scene.render.filepath = str(frames/f'{index}.jpg')
        print(index,view['name'],flush=True)
        bpy.ops.render.render(write_still=True)


if __name__ == '__main__':
    args = sys.argv[sys.argv.index('--')+1:] if '--' in sys.argv else []
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=str(DEST/'World.fbx'),use_anim=False)
    review(json.loads((DEST/'Layout.json').read_text()),'--open' in args,
           [int(a) for a in args if a!='--open'])

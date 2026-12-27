"""Reconcile Studio plan placements with the first-person approach to each piece."""
from collections import defaultdict
from math import radians

import bmesh
import bpy
from mathutils import Vector

from fixtures import BRASS, INK, OAK, WOOD, Joinery, islands
from layout import HEIGHT, BAR

# The front of the Studio furniture kit is local -Y. The plan and the mesh
# are adjusted together, before any cabinet is split into moving pieces.
# Angles in degrees. Optional east/north coordinates reposition the centre.
PLACEMENTS = {
    'Guest key pigeonholes': (0,-9.473,10.346),
    'Spa bath.001': (0,8.02,.87),
    # Leave knee space on both sides of the lobby and face the coffee tables.
    'Coral settee': (90,-8.783,3.087),
    'Coral settee.001': (-90,5.195,6.335),
    'Orchid console.001': (-90,),
    'Fan palm in a fluted pot.003': (0,-6.435,7.55),
    # The chair in each corner looks back into its bedroom.
    'Lagoon club chair.004': (0,-6.469,5.39),
    'Lagoon club chair.005': (180,),
    'Lagoon club chair.006': (90,),
    'Dressing mirror': (90,-11.193,6.022),
    'Spa bath': (0,-10.392,7.095),
    'Welcome drinks': (-90,),
    'Lacquered bookcase': (90,.919,3.765),
    'Lacquered bookcase.002': (0,-8.832,15.302),
    'Slatted room divider': (90,3.565,6.1225),
    # The three west-wall bookcases and the sofa face into the library.
    'Lacquered bookcase.007': (90,),
    'Lacquered bookcase.008': (90,),
    'Lacquered bookcase.009': (90,),
    'Coral settee.003': (90,),
    'Lagoon club chair.007': (-90,),
    'Lagoon club chair.008': (-90,),
    'Pearl settee': (-90,5.066,2.056),
    'Dressing mirror.003': (-90,),
    # Place the gallery banquette against the rear wall between the two bars.
    'Pearl settee.001': (0,3.5,15.141),
    'Welcome drinks.004': (0,1.399,14.965),
    'Welcome drinks.005': (0,5.601,14.965),
    'Lagoon club chair.009': (90,),
    'Butler’s glass cabinet.001': (-90,*BAR),
    'Fan palm in a fluted pot.026': (0,-7.434,10.555),
    'Fan palm in a fluted pot.027': (0,-1.566,10.555),
}


def arrange(scene, floors):
    items = defaultdict(list)
    for obj in scene.objects:
        if obj.type == 'MESH' and (kit := obj.data.get('kit_id')):
            items[kit].append(obj)

    # The bedroom and desk already have walls behind them. Two freestanding
    # slat panels across the front obstructed the suite. A separate stub wall
    # in Room 102 closed off the only approach to its shower.
    removed = [o for o in items['screen'] if o.matrix_world.translation.z > 6]
    assert len(removed) == 2
    for o in removed:
        floors[2]['solids'].remove(next(b for b in floors[2]['solids'] if b[0]==o.name))
        items['screen'].remove(o)
    stub = next(o for o in scene.objects if o.name.startswith('Partition')
                and abs(o.matrix_world.translation.z-HEIGHT)<.001
                and abs(o.bound_box[0][0]+5.531)<.001 and abs(o.bound_box[0][1]-5.628)<.001)
    floors[1]['solids'].remove(next(b for b in floors[1]['solids']
        if b[0]=='Partition' and abs(b[1]+4.886)<.001 and abs(b[2]-5.716)<.001))
    bpy.data.batch_remove(ids=[*removed,stub])

    changes = dict(PLACEMENTS)
    for obj in items['linens']+items['fold']:
        # Linen folding stations and the decorated shelf edges face the aisle.
        if abs(obj.rotation_euler.z) > 1:
            changes[obj.name] = (90 if obj.location.x<9 else -90,)
    for name, (degrees,*location) in changes.items():
        obj = scene.objects[name]
        obj.rotation_euler.z = radians(degrees)
        if location:
            obj.location.xy = location
        if obj.data.get('kit_id')=='screen':
            # This one belongs against the glazed side of the Room 103 shower.
            # End at the entry return, at exactly the height of the shower.
            obj.scale = (.81,.85,.816)
    bpy.context.view_layer.update()

    for name in changes:
        obj = scene.objects[name]
        board = floors[round(obj.matrix_world.translation.z/HEIGHT)]
        solid = next(b for b in board['solids'] if b[0]==name)
        if obj.data.get('kit_id')=='palm':
            solid[1:3] = list(obj.location.xy)
        else:
            points = [obj.matrix_world@Vector(v) for v in obj.bound_box]
            x,y,h = zip(*points)
            solid[1:6] = [(min(x)+max(x))/2,(min(y)+max(y))/2,
                          max(x)-min(x),max(y)-min(y),max(h)-board['id']*HEIGHT]

    fit_crowns(items,floors)
    for obj in items['palm']:
        if obj.location.y<0:
            solid = next(b for b in floors[0]['solids'] if b[0]==obj.name)
            solid[5] = 2.18
    shelves(items['books'])
    bpy.context.view_layer.update()
    return items


def crown_bounds(obj, board):
    """Limit the fronds toward nearby walls, preserving the trunk and pot."""
    x,y,z = obj.matrix_world.translation
    if obj.data.get('kit_id')=='avenue':
        # Outside palms have tall crowns beside the guest floor windows.
        if x < -12.5:
            return (-20,-12.75,-10,20)
        if x > 12.5:
            return (12.75,20,-10,20)
        return (-20,20,-10,-.61)
    if y<0:
        # Keep the paired service doors and the sliding public glazing clear.
        return (-20 if x<10 else 10.25,8.03 if 7<x<9 else 20,-10,-.34)
    left,right,front,back = -11.728,11.728,.33,15.8
    for name,u,v,w,d,*_ in board['solids']:
        if name not in ('Partition','Window','Stringer'):
            continue
        if abs(y-v)<d/2+.75:
            if u+w/2<x:
                left=max(left,u+w/2+.07)
            elif u-w/2>x:
                right=min(right,u-w/2-.07)
        if abs(x-u)<w/2+.75:
            if v+d/2<y:
                front=max(front,v+d/2+.07)
            elif v-d/2>y:
                back=min(back,v-d/2-.07)
    if 11.8<y<12.2 and -8<x<-1:
        back=min(back,12.49)  # raised sunray panels on the lift surround
    return (left,right,front,back)


def fit_crowns(items,floors):
    for obj in items['palm']+items['avenue']:
        origin = obj.matrix_world.translation
        limits = crown_bounds(obj,floors[round(origin.z/HEIGHT)])
        street = obj.data.get('kit_id')=='avenue'
        base = 5.06 if street else .646
        inverse = obj.matrix_world.inverted()
        obj.data = obj.data.copy()
        points = [(v,obj.matrix_world@v.co) for v in obj.data.vertices if v.co.z>base]
        for axis in (0,1):
            for sign in (-1,1):
                limit = limits[axis*2+(sign>0)]
                available = sign*(limit-origin[axis])
                reach = max(sign*(p[axis]-origin[axis]) for v,p in points)
                if reach<=available:
                    continue
                stem = min(.41 if street else .1,available*.5)
                assert available>0, obj.name
                for v,p in points:
                    d = sign*(p[axis]-origin[axis])
                    if d>stem:
                        p[axis]=origin[axis]+sign*(stem+(d-stem)*(available-stem)/(reach-stem))
        height = max(p.z for v,p in points)
        for v,p in points:
            if not street and origin.y<0 and height>2.18:
                p.z=base+(p.z-base)*(2.18-base)/(height-base)
            v.co = inverse@p
        obj.data.update()


def shelves(cases):
    """Rebuild empty bays around the actual Studio spines, sharing both meshes."""
    ref = cases[0]
    mesh = ref.data.copy()
    keep = set()
    ledges = (.056,.53,1,1.47,1.963)
    for ids,(x,y,z),(w,d,h) in islands(mesh):
        if abs(y+.246)>.001 and abs(y+.354)>.001:
            continue
        row = int((z-.095)/.47)
        step = ledges[row]+.028-(.1+row*.47)
        proud = .0045*((round(x*1000)+row)%5-2)
        for i in ids:
            v = mesh.vertices[i].co
            v.z += step
            v.y += proud if v.y < -.24 else .124
        keep.update(ids)
    bm = bmesh.new()
    bm.from_mesh(mesh)
    bmesh.ops.delete(bm,geom=[v for v in bm.verts if v.index not in keep],context='VERTS')
    bm.to_mesh(mesh)
    bm.free()
    assert len(mesh.polygons)==72*2*6
    body=Joinery()
    body.panel(0,.218,1.014,1.745,.041,2.034,OAK)
    body.panel(0,.192,1.012,1.684,.018,1.935,INK)
    for side in (-1,1):
        body.panel(.848*side,-.056,1.014,.049,.514,2.03,WOOD)
        body.panel(.2875*side,-.054,1.015,.031,.512,1.932,OAK)
        body.panel(.848*side,-.318,1.015,.026,.012,1.921,BRASS)
    for i,z in enumerate(ledges):
        body.panel(0,-.086,z,1.83,.595,.056,WOOD if i in (0,4) else OAK)
        body.panel(0,-.38,z,1.804,.014,.014,BRASS)
    shell=body.make(ref,'Library shelving')
    for case in cases:
        case.data = mesh
        if case != ref:
            copy=shell.copy()
            bpy.context.scene.collection.objects.link(copy)
            copy.matrix_world=case.matrix_world



def furniture_fronts(items, floors):
    """Read actual front vectors before splitting drawers and door hardware."""
    result = {}
    for kit,objects in items.items():
        if kit in ('leaf','flute','avenue','ladder','umbrella'):
            continue
        for obj in objects:
            level = round(obj.matrix_world.translation.z/HEIGHT)
            name = floors[level]['code']+' '+obj.name
            if kit in ('bell','linen'):
                name = 'Luggage trolley' if kit=='bell' else 'Housekeeping cart'
            front = obj.matrix_world.to_quaternion() @ Vector((0,-1,0))
            result[name] = (kit,level,round(front.x,6),round(front.y,6))
    return result


def check_placement(fronts, access, boxes):
    """Reject overlapping footprints, blocked approaches and misdirected seats.

    Check from a point in the visitor's connected area on the working side.
    Coffee tables leave knee room rather than a through route in front of seats.
    """
    from check import overlaps
    from math import hypot
    by_name = {b.name:b for b in boxes}
    problems = []
    tables = [(level,by_name[n]) for n,(k,level,*_) in fronts.items() if k in ('cafe','fruit')]
    cases = seats = uses = 0
    for name,(kit,level,fx,fz) in fronts.items():
        b = by_name[name]
        base = level*HEIGHT
        near = [q for q in boxes if q is not b and not q.pitch
                and q.y+q.h>base+.18 and q.y-q.h<base+1.75
                and abs(q.x-b.x)<b.pad+q.pad+1 and abs(q.z-b.z)<b.pad+q.pad+1]
        for q in near:
            # The one surviving screen is fixed into the wall return.
            if kit=='screen' and q.name.endswith(' Partition'):
                continue
            if overlaps(b,q,.006):
                problems.append((name,'intersects',q.name))
        if kit in ('palm','screen','cafe','fruit'):
            continue
        if kit=='books':
            cases += 1
        if kit in ('sofa','club','pearl'):
            seats += 1
            # Three seats have no table. They overlook the room or gallery.
            outlook = {'1 Lagoon club chair.004':(-7.7,2.5),
                       '1 Lagoon club chair.005':(4.8,4.2),
                       'P Pearl settee.001':(3.5,10.4)}
            if name in outlook:
                x,z = outlook[name]
                assert fx*(x-b.x)+fz*(z-b.z) > .75*hypot(x-b.x,z-b.z), name
            at = [q for floor,q in tables if floor==level and hypot(q.x-b.x,q.z-b.z)<2.4]
            if at:
                target = min(at,key=lambda q:hypot(q.x-b.x,q.z-b.z))
                dx,dz = target.x-b.x,target.z-b.z
                along = fx*dx+fz*dz
                space = along-abs(fx)*(b.w+target.w)-abs(fz)*(b.d+target.d)
                if along < .72*hypot(dx,dz) or space < .21:
                    problems.append((name,'faces away or lacks knee room at',target.name))
                continue

        def approach(nx,nz):
            # An intervening wall invalidates an otherwise reachable sample.
            # Measure from the face on the floor, ignoring decorative overhangs.
            depth = abs(nx)*b.w+abs(nz)*b.d
            across = abs(nz)*b.w+abs(nx)*b.d
            for lateral in (0,.43*across,-.43*across,.72*across,-.72*across):
                u,v = b.x+nx*depth-nz*lateral,b.z+nz*depth+nx*lateral
                for i in range(1,22):
                    x,z = u+nx*i*.05,v+nz*i*.05
                    if any(max(q.horizontal(x,z))<0 for q in near):
                        break
                    if i>=8 and access[level](x,z):
                        return True
            return False

        directions = [(fx,fz)]
        if kit=='bath':
            directions.append((-fx,-fz))
        if kit in ('sun','shade'):
            directions.extend([(fz,-fx),(-fz,fx)])
        if kit=='console' and name=='G Orchid console':
            directions = [(-fx,-fz)]  # the lost property tray faces the lobby
        if not any(approach(*direction) for direction in directions):
            problems.append((name,'blocked working side'))
        if kit=='reception' and not approach(-fx,-fz):
            problems.append((name,'blocked staff side'))
        uses += 1
    for problem in problems:
        print('Placement:',*problem)
    assert not problems, f'{len(problems)} placement problems'
    assert cases==10 and seats==16
    print(len(fronts),'furniture footprints,',seats,'seats,',cases,'bookcases,',uses,'working sides')

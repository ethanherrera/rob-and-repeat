"""Offline route, support and inspection checks on the published airport layout."""
from bisect import bisect_right
from collections import deque
from math import ceil, cos, dist, floor, hypot, radians, sin, tan
from pathlib import Path
import json

from cay import FLOORS, passages
import pier

ROOT = Path(__file__).resolve().parents[3]
DEST = ROOT / 'Assets/Resources/AlphaLevels/airport'
STEP = .18
CLEARANCE = .75/2
GRID = 10  # 10 cm flood cells, with continuous samples along authored walks


def xyz(v):
    return v['x'], v['y'], v['z']


def bounds(box):
    x, h, z = xyz(box['center'])
    w, t, d = xyz(box['size'])
    assert w > 0 and t > 0 and d > 0 and not box.get('yaw')
    if box.get('roll'):
        # The landing runs east-west. Project the upper face of the
        # physical slab, independently of the coordinates in the mesh.
        a = radians(box['roll'])
        assert not box.get('pitch') and 0 < a < radians(40)
        x -= t/2*sin(a)
        h += t/2*cos(a)
        return x-w/2*cos(a), z-d/2, x+w/2*cos(a), z+d/2, h-w/2*sin(a), tan(a), 0
    if box.get('pitch'):
        a = radians(-box['pitch'])
        assert 0 < a < radians(40)
        z -= t/2*sin(a)
        h += t/2*cos(a)
        return x-w/2, z-d/2*cos(a), x+w/2, z+d/2*cos(a), h-d/2*sin(a), 0, tan(a)
    return x-w/2, z-d/2, x+w/2, z+d/2, h+t/2, 0, 0


def open_panel(part):
    """Transform the closed collider in Unity coordinates to its open pose."""
    box = part['box']
    if 'slide' in part:
        return dict(box, name=part['node'],
                    center={k: v+part['slide'][k] for k, v in box['center'].items()})
    cx, cy, cz = xyz(box['center'])
    sx, sy, sz = xyz(box['size'])
    px, _, pz = xyz(part['pivot'])
    assert abs(part['turn']['y']) == 90
    direction = part['turn']['y']/90
    return dict(name=part['node'], center=dict(x=px+direction*(cz-pz), y=cy, z=pz-direction*(cx-px)),
                size=dict(x=sz, y=sy, z=sx))


def check_fit(layout):
    walls = [b for b in layout['boxes'] if b['name'] == 'Wall']
    fixed = [b for b in layout['boxes'] if b['center']['y']+b['size']['y']/2 > .25
             and b['center']['y']-b['size']['y']/2 < 2.534]
    pairs = [a for a in layout['actions'] if a['kind'] == 'door' and len(a['parts']) == 2]
    assert len(pairs) == 29
    errors = []
    for a in pairs:
        p, q = a['parts']
        x, z = ('x', 'z') if p['box']['size']['x'] > .2 else ('z', 'x')
        mid, line = a['at'][x], a['at'][z]
        half = p['box']['size'][x]
        if abs(half-q['box']['size'][x]) > .002:
            errors.append((a['label'], 'unequal panels'))
        for b in fixed:
            u = abs(b['center'][x]-mid)-b['size'][x]/2
            v = abs(b['center'][z]-line)-b['size'][z]/2
            # The whole doorway needs a landing, even when a diagonal
            # waypoint can slip through one edge. Include the full swing.
            depth = max(1.25, half+.08 if 'turn' in p else 0)
            if u < half-.002 and v < depth:
                errors.append((a['label'], 'landing', b['name'], round(u, 3), round(v, 3)))
        for part in (p, q):
            final = open_panel(part)
            if 'slide' in part:
                # A recessed leaf has to fit wholly in the adjacent run.
                assert any(abs(b['center'][z]-line) < .002 and
                           abs(b['center'][x]-final['center'][x])+final['size'][x]/2 <= b['size'][x]/2
                           for b in walls), (a['label'], part['node'], 'short pocket')

    banks = [b for b in fixed if b['name'] == 'Lockers']
    assert len(banks) == 8
    for b in banks:
        c, size = b['center'], b['size']
        x, z = ('x', 'z') if size['x'] > size['z'] else ('z', 'x')
        # Require backing across the whole bank, not just a corner.
        if not any(abs(c[x]-w['center'][x])+size[x]/2 <= w['size'][x]/2 and
                   -.002 <= abs(c[z]-w['center'][z])-(size[z]+w['size'][z])/2 <= .03
                   for w in walls):
            errors.append(('locker away from wall', c))
    assert not errors, errors
    print(f'{len(pairs)} centered openings with clear landings, {len(banks)} wall-backed locker banks.')


def check_private_rooms(actions, cells):
    """The only entrance must actually close. Check the path around each wall end."""
    for label in ('Washroom door', 'Changing room door', 'Archive door'):
        door = next(a for a in actions if a['label'] == label)
        assert len(door['parts']) == 2
        panels = [bounds(p['box'])[:4] for p in door['parts']]
        x, _, z = xyz(door['at'])
        start = round(x*GRID), round((z+1.2)*GRID)
        outside = round(x*GRID), round((z-1.2)*GRID)
        assert start in cells and outside in cells, label
        queue = deque([start])
        seen = {start}
        while queue:
            i, j = queue.popleft()
            for u, v in ((i-1, j), (i+1, j), (i, j-1), (i, j+1)):
                if (u, v) in seen or (u, v) not in cells or abs(cells[i, j]-cells[u, v]) > STEP:
                    continue
                if any(x1-CLEARANCE < u/GRID < x2+CLEARANCE and
                       z1-CLEARANCE < v/GRID < z2+CLEARANCE for x1, z1, x2, z2 in panels):
                    continue
                assert (u, v) != outside, (label, 'walkable bypass with the door closed')
                seen.add((u, v))
                queue.append((u, v))
    print('No bypass around closed washroom, changing room or archive.')


def check_waterfront(layout, reached):
    """Probe the actual perimeter boxes, including jumps over the old low kerbs."""
    guards, highest = [], 0
    for box in layout['boxes']:
        x0, z0, x1, z1, top, _, _ = bounds(box)
        if box['name'] in ('Sea wall', 'Promenade kerb', 'Pier side', 'Pier end'):
            guards.append((x0, z0, x1, z1, top-box['size']['y'], top))
        else:
            highest = max(highest, top)
    assert guards and all(bottom < -.242 and top > highest+1.2+STEP
                          for *_, bottom, top in guards), 'Jumpable or suspended water guard'

    # Partition at the actual edges of each guard and support. Flood the open
    # rectangles, even those narrower than a player, to catch a missing return,
    # an uncovered strip or a corner leak along the entire jump height.
    shore = [bounds(b) for b in layout['boxes']
             if b['name'] in ('Island', 'Pier approach', 'Cedar pier')]

    def cuts(axis):
        values = {round(rect[k], 5) for rect in guards+shore for k in (axis, axis+2)}
        return [min(values)-1, *sorted(values), max(values)+1]

    xs, zs = cuts(0), cuts(1)
    start = bisect_right(xs, layout['spawn']['x'])-1, bisect_right(zs, layout['spawn']['z'])-1
    stack, visited = [start], set()
    while stack:
        i, j = stack.pop()
        if (i, j) in visited:
            continue
        visited.add((i, j))
        assert 0 <= i < len(xs)-1 and 0 <= j < len(zs)-1, 'Open sea boundary'
        x, z = (xs[i]+xs[i+1])/2, (zs[j]+zs[j+1])/2
        if any(x0 < x < x1 and z0 < z < z1 for x0, z0, x1, z1, *_ in guards):
            continue
        assert any(x0-.00001 <= x <= x1+.00001 and z0 <= z <= z1
                   for x0, z0, x1, z1, *_ in shore), ('Uncovered waterfront', x, z)
        stack.extend(((i-1, j), (i+1, j), (i, j-1), (i, j+1)))

    # The whole turning area and both lanes must be connected to spawn.
    # Verify this separately from the centerline routes.
    for i in range(ceil(-35.96*GRID), floor(-30*GRID)+1):
        for j in range(ceil((24.688-.87)*GRID), floor((24.688+.87)*GRID)+1):
            assert (i, j) in reached, ('Pier return blocked', i/GRID, j/GRID)
    print(f'{len(guards)} water guards enclose supported ground through full jump height.')


def check(layout):
    check_fit(layout)
    floors = {f[0] for f in FLOORS}
    decks = {'Skimmer deck', 'Sunfish deck'}
    surface, obstacles = [], []
    opened = []
    actions = layout['actions']
    replaced = []
    nodes = set()
    for a in actions:
        assert 1.8 <= a['radius'] <= 2.4 and 0 < len(a['label']) < 34 and a['parts']
        door = a['kind'] == 'door'
        if not door:
            assert a['kind'] in ('drawer', 'lid')
            if 'inspection' in a:
                replaced.append(a['inspection'])
            if a['label'] in ('Locker', 'Galley cabinet'):
                assert len(a['parts']) == 1
        for part in a['parts']:
            node = part['node']
            assert node.isalnum() and node[0].isalpha() and node not in nodes
            nodes.add(node)
            assert ('turn' in part) != ('slide' in part)
            if 'turn' in part:
                assert sum(map(bool, xyz(part['turn']))) == 1 and 'pivot' in part
            if door:
                box = part['box']
                assert box['size']['y'] > 1.8
                x, y, z = xyz(a['at'])
                x1, z1, x2, z2, h, _, _ = bounds(box)
                assert x1-.05 <= x <= x2+.05 and z1-.05 <= z <= z2+.05, node
                assert h-box['size']['y'] < y < h, node
                opened.append(open_panel(part))
    assert sorted(replaced) == list(range(1, len(layout['inspections'])+1))
    print(len(actions), 'controls,', len(nodes), 'moving pieces,', len(opened), 'door leaves.')
    for box in layout['boxes'] + opened:
        name = box['name']
        x1, z1, x2, z2, h, sx, sz = bounds(box)
        if name in floors or name in decks or sx or sz:
            surface.append((x1, z1, x2, z2, h, sx, sz))
        else:
            obstacles.append((x1, z1, x2, z2, h-box['size']['y'], h, name))
    assert len(surface) == len(floors) + 4 + len(pier.PLANES)
    assert not layout['links']

    def elevation(x, z):
        return max((h+(x-x1)*sx+(z-z1)*sz for x1, z1, x2, z2, h, sx, sz in surface
                    if x1-.0001 <= x <= x2+.0001 and z1-.0001 <= z <= z2+.0001), default=None)

    def pose(point, name, exact=True):
        x, y, z = xyz(point)
        ground = elevation(x, z)
        assert ground is not None, (name, 'no support', point)
        if exact:
            assert abs(y-ground-.03) < .002, (name, 'feet', point, ground)
        for x1, z1, x2, z2, low, high, kind in obstacles:
            if low >= ground+1.8 or high <= ground+STEP:
                continue
            d = hypot(max(x1-x, x-x2, 0), max(z1-z, z-z2, 0))
            assert d >= CLEARANCE, (name, point, kind, d, x1, z1)
        return ground

    pose(layout['spawn'], 'start')
    for v in layout['views']:
        pose(v['at'], v['name'])
    for action in actions:
        if action['kind'] != 'door':
            continue
        # Check the geometric centre independently of any authored walk.
        panels = [bounds(part['box']) for part in action['parts']]
        x = (min(b[0] for b in panels)+max(b[2] for b in panels))/2
        z = (min(b[1] for b in panels)+max(b[3] for b in panels))/2
        pose(dict(x=x, y=0, z=z), action['label'], exact=False)
    print('All open door centres clear.')
    for route in layout['walks']:
        name, points = route['name'], route['points']
        for p in points:
            pose(p, name)
        for a, b in zip(points, points[1:]):
            count = ceil(dist(xyz(a), xyz(b))/.045)
            last = elevation(a['x'], a['z'])
            for i in range(1, count+1):
                point = {k: a[k] + (b[k]-a[k])*i/count for k in 'xyz'}
                h = pose(point, name, False)
                assert abs(last-h) <= STEP, (name, 'step height', point, last, h)
                last = h

    print('Spawn, views and walks supported and clear.', flush=True)

    # Flood the support planes outward from the actual spawn. A single floor
    # height per cell is enough here: the low fuselage has no underpass.
    cells = {}
    for x1, z1, x2, z2, h, sx, sz in surface:
        for j in range(ceil(z1*GRID), floor(z2*GRID)+1):
            for i in range(ceil(x1*GRID), floor(x2*GRID)+1):
                y = h + (i/GRID-x1)*sx + (j/GRID-z1)*sz
                cells[i, j] = max(y, cells.get((i, j), -1))
    r = CLEARANCE
    for x1, z1, x2, z2, low, high, name in obstacles:
        for i in range(ceil((x1-r)*GRID), floor((x2+r)*GRID)+1):
            for j in range(ceil((z1-r)*GRID), floor((z2+r)*GRID)+1):
                y = cells.get((i, j))
                if y is None or high <= y+STEP or low >= y+1.8:
                    continue
                if hypot(max(x1-i/GRID, i/GRID-x2, 0), max(z1-j/GRID, j/GRID-z2, 0)) < r:
                    del cells[i, j]

    def cell(point):
        return round(point['x']*GRID), round(point['z']*GRID)

    check_private_rooms(actions, cells)
    start = cell(layout['spawn'])
    reached = {start}
    queue = deque(reached)
    while queue:
        i, j = queue.popleft()
        for p in ((i-1, j), (i+1, j), (i, j-1), (i, j+1)):
            if p in cells and p not in reached and abs(cells[i, j]-cells[p]) <= STEP:
                reached.add(p)
                queue.append(p)
    for v in layout['views']:
        assert cell(v['at']) in reached, v
    for route in layout['walks']:
        for p in route['points']:
            assert cell(p) in reached, (route['name'], p)

    check_waterfront(layout, reached)
    # Only the guarded west landing extends past the original island rim.
    assert all((-31.90 < i/GRID < 75.30 and -17 < j/GRID < 35.53) or
               (pier.TIP < i/GRID <= -31.9 and abs(j/GRID-pier.AXIS) < pier.HALF_OPENING)
               for i, j in reached)
    # Include the less prominent rooms and the two cleared service doors.
    for x, z in [(-26.4, 28), (-22.7, 28), (-25.25, 16.65), (-25.25, 16),
                 (-16.05, 28), (-3.85, 27), (58.45, 10), (58.45, 11.5),
                 (62, 33), (74, 21.4), (42.42, 23.18), (39.90, 8)]:
        assert (round(x*GRID), round(z*GRID)) in reached, (x, z)
    north, east = passages(layout)
    for openings, dx, dz in ((north, 0, 1), (east, 1, 0)):
        for x, z in openings:
            for step in range(-12, 13):
                assert (round(x*GRID)+step*dx, round(z*GRID)+step*dz) in reached, (x, z, step)
    print(f'{len(north)+len(east)} open passages on the plan.')
    print(f'{len(reached)} connected samples at {100//GRID} cm spacing.')

    # Like AlphaLevel.Focus, use chest range and eye visibility, allowing the
    # last 32 cm for a handle. Unity checks the final focus selection.
    failures = []
    inspections = layout['inspections']
    assert len({p['label'] for p in inspections}) == len(inspections)
    for target in inspections+actions:
        if 'detail' in target:
            assert len(target['label']) < 34 and 0 < len(target['detail']) < 88
        door = target.get('kind') == 'door'
        side = door and target['parts'][0]['box']['size']['x'] < .2
        clear = [0, 0]
        x, y, z = xyz(target['at'])
        radius = target['radius']
        near = [(x1, low, z1, x2, high, z2) for x1, z1, x2, z2, low, high, _ in obstacles
                if x1-radius <= x <= x2+radius and z1-radius <= z <= z2+radius]
        visible = 0
        for i in range(ceil((x-radius)*GRID), floor((x+radius)*GRID)+1):
            for j in range(ceil((z-radius)*GRID), floor((z+radius)*GRID)+1):
                if (i, j) not in reached:
                    continue
                h = cells[i, j]
                eye = (i/GRID, h+1.62, j/GRID)
                if dist((i/GRID, h+1, j/GRID), (x, y, z)) > radius-.05:
                    continue
                if hypot(x-i/GRID, z-j/GRID) < .42:
                    continue
                if not any(blocks(eye, (x, y, z), b) for b in near):
                    visible += 1
                    offset = i/GRID-x if side else j/GRID-z
                    if abs(offset) > .5:
                        clear[int(offset > 0)] += 1
        if visible < 5 or (door and min(clear) < 5):
            failures.append((target['label'], visible, clear, target['at']))
    assert not failures, ('No usable approach', failures)
    print(f'{len(inspections)} inspections and {len(actions)} controls in range, both sides of doors.')


def blocks(eye, target, box):
    lo, hi = 0., 1 - .32/dist(eye, target)
    for a, b, mn, mx in zip(eye, target, box[:3], box[3:]):
        delta = b-a
        if abs(delta) < 1e-6:
            if not mn <= a <= mx:
                return False
            continue
        t0, t1 = sorted(((mn-a)/delta, (mx-a)/delta))
        lo, hi = max(lo, t0), min(hi, t1)
        if lo > hi:
            return False
    return True


def check_scene(layout, authored, moving):
    """Check actual evaluated mesh along the routes and through marked doorways."""
    import bpy
    from mathutils import Matrix, Vector

    scene = bpy.context.scene
    assert authored == {k: v for k, v in layout.items() if k != 'palette'}
    assert len(layout['palette']) == len(set(layout['palette'])) <= 1024
    for action in layout['actions']:
        if action['kind'] == 'door':
            for part in action['parts']:
                if 'slide' in part:
                    dx, dh, dz = xyz(part['slide'])
                    transform = Matrix.Translation((dx, dz, dh))
                else:
                    x, h, z = xyz(part['pivot'])
                    pivot = Matrix.Translation((x, z, h))
                    transform = pivot @ Matrix.Rotation(radians(-part['turn']['y']), 4, 'Z') @ pivot.inverted()
                for obj in moving[part['node']]:
                    obj.matrix_world = transform @ obj.matrix_world
    bpy.context.view_layer.update()
    assert not bpy.data.libraries
    assert len([f for f in bpy.data.fonts if 'Barlow' in f.name and f.packed_file]) == 2
    graph = bpy.context.evaluated_depsgraph_get()
    surfaces = [bounds(b) for b in layout['boxes']
                if b['name'] in {f[0] for f in FLOORS} or b['name'].endswith((' deck', ' boarding steps'))
                or b['name'] == 'Cedar pier']
    routes = [(w['name'], [xyz(p) for p in w['points']]) for w in layout['walks']]
    north, east = passages(layout)
    for openings, dx, dz in ((north, 0, 1), (east, 1, 0)):
        for x, z in openings:
            routes.append((f'Door {x} {z}', [(x+1.2*dx*k, 0, z+1.2*dz*k) for k in (-1, 1)]))
    count, contacts = 0, set()
    for name, points in routes:
        for a, b in zip(points, points[1:]):
            n = ceil(dist(a, b)/.065)
            for i in range(n+1):
                x, _, z = [p+(q-p)*i/n for p, q in zip(a, b)]
                h = max(y+(x-x1)*sx+(z-z1)*sz for x1, z1, x2, z2, y, sx, sz in surfaces
                        if x1-.0001 <= x <= x2+.0001 and z1-.0001 <= z <= z2+.0001)
                # Start above the visible steps. Sample the standing centre
                # and the four sides, allowing for the rounded capsule crown.
                for dx, dz in [(0, 0), (.215, 0), (-.215, 0), (0, .215), (0, -.215)]:
                    count += 1
                    start = Vector((x+dx, z+dz, h+.42))
                    hit, _, _, _, obj, _ = scene.ray_cast(
                        graph, start, Vector((0, 0, 1)), distance=1.28 if dx or dz else 1.38)
                    if hit:
                        contacts.add((name, obj.name))
    assert not contacts, sorted(contacts)
    print(f'{count} body and headroom samples clear against the editable meshes.')


def check_pier_fbx(layout):
    """Compare the published FBX with the physical faces, independently of the source scene."""
    import bpy
    from mathutils import Vector

    # Run last in the background check. The in-memory fitted scene must not
    # mask missing mesh on re-import. No source files are saved here.
    bpy.ops.wm.read_factory_settings(use_empty=True)
    assert 'FINISHED' in bpy.ops.wm.fbx_import(filepath=str(DEST/'World.fbx'))
    bpy.context.view_layer.update()
    scene = bpy.context.scene
    graph = bpy.context.evaluated_depsgraph_get()
    assert all(part['node'] in scene.objects for a in layout['actions'] for part in a['parts'])
    support = [bounds(b) for b in layout['boxes'] if b['name'] in ('Pier approach', 'Cedar pier')]

    def probe(x, z, expected=None):
        # The common exporter bakes a half-turn for the Unity importer.
        hit, pt, normal, _, _, _ = scene.ray_cast(
            graph, Vector((-x, -z, 3)), Vector((0, 0, -1)), distance=5)
        assert hit and normal.z > .9, ('Missing deck', x, z)
        if expected is None:
            expected = max((y+(x-x0)*sx for x0, z0, x1, z1, y, sx, _ in support
                            if x0 <= x <= x1 and z0 <= z <= z1), default=None)
        assert expected is not None and abs(pt.z-expected) < .001, (x, z, pt.z, expected)

    # Both edges and centre of each original 239 mm plank at five lateral
    # stations. The 17 mm expansion joints have continuous collision.
    for i in range(14):
        for dx in (-.11, 0, .11):
            for dz in (-1.21, -.6, 0, .6, 1.21):
                probe(-32.903-i*.256+dx, 24.688+dz)
    for x in (-32.76, -32.32, -32.1, -31.88, -31.5):
        for dz in (-1.32, 0, 1.32):
            probe(x, 24.688+dz)
    for z in (23.308, 26.068):
        probe(-32.1, z, .503)
    print('FBX readback passed all 14 planks, promenade joint and both sides of the wall cut.')


if __name__ == '__main__':
    check(json.loads((DEST/'Layout.json').read_text()))

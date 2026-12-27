"""Offline route, support and inspection checks on the published airport layout."""
from collections import deque
from math import ceil, cos, dist, floor, hypot, radians, sin, tan
from pathlib import Path
import json

from cay import FLOORS, NORTH_SOUTH, EAST_WEST

ROOT = Path(__file__).resolve().parents[3]
DEST = ROOT / 'Assets/AlphaLevels/airport'
STEP = .18
CLEARANCE = .75/2
GRID = 10  # 10 cm flood cells, with continuous samples along authored walks


def xyz(v):
    return v['x'], v['y'], v['z']


def bounds(box):
    x, h, z = xyz(box['center'])
    w, t, d = xyz(box['size'])
    assert w > 0 and t > 0 and d > 0 and not box.get('roll') and not box.get('yaw')
    if box.get('pitch'):
        a = radians(-box['pitch'])
        assert 0 < a < radians(40)
        z -= t/2*sin(a)
        h += t/2*cos(a)
        return x-w/2, z-d/2*cos(a), x+w/2, z+d/2*cos(a), h-d/2*sin(a), tan(a)
    return x-w/2, z-d/2, x+w/2, z+d/2, h+t/2, 0


def check(layout):
    floors = {f[0] for f in FLOORS}
    decks = {'Skimmer deck', 'Sunfish deck'}
    surface, obstacles = [], []
    for box in layout['boxes']:
        name = box['name']
        x1, z1, x2, z2, h, slope = bounds(box)
        if name in floors or name in decks or slope:
            surface.append((x1, z1, x2, z2, h, slope))
        else:
            obstacles.append((x1, z1, x2, z2, h-box['size']['y'], h, name))
    assert len(surface) == len(floors) + 4
    assert not layout['links']

    def elevation(x, z):
        return max((h+(z-z1)*slope for x1, z1, x2, z2, h, slope in surface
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
    for x1, z1, x2, z2, h, slope in surface:
        for j in range(ceil(z1*GRID), floor(z2*GRID)+1):
            y = h + (j/GRID-z1)*slope
            for i in range(ceil(x1*GRID), floor(x2*GRID)+1):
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

    # Low sea walls and the striped promenade kerbs must close the whole rim.
    assert all(-31.90 < i/GRID < 75.30 and -17 < j/GRID < 35.53 for i, j in reached)
    # Include the less prominent rooms and the two cleared service doors.
    for x, z in [(-26.4, 28), (-22.7, 28), (-24, 16.65), (-23.45, 16),
                 (-16.05, 28), (-3.85, 27), (58.45, 10), (58.45, 11.5),
                 (62, 33), (74, 21.4), (42.42, 23.18), (39.90, 8)]:
        assert (round(x*GRID), round(z*GRID)) in reached, (x, z)
    for openings, dx, dz in ((NORTH_SOUTH, 0, 1), (EAST_WEST, 1, 0)):
        for x, z in openings:
            for step in range(-5, 6):
                assert (round(x*GRID)+step*dx, round(z*GRID)+step*dz) in reached, (x, z, step)
    print(f'{len(NORTH_SOUTH)+len(EAST_WEST)} open passages on the plan.')
    print(f'{len(reached)} connected samples at {100//GRID} cm spacing.')

    # Like AlphaLevel.Focus, use chest range and eye visibility, allowing the
    # last 32 cm for a handle. Unity checks the final focus selection.
    failures = []
    inspections = layout['inspections']
    assert len({p['label'] for p in inspections}) == len(inspections)
    for target in inspections:
        assert len(target['label']) < 34 and 0 < len(target['detail']) < 88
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
        if visible < 5:
            failures.append((target['label'], visible))
    assert not failures, ('No usable approach', failures)
    print(f'{len(inspections)} inspections visible in range on foot.')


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


def check_scene(layout):
    """Check actual evaluated mesh along the routes and through marked doorways."""
    import bpy
    from mathutils import Vector
    from cay import layout as rebuild

    scene = bpy.context.scene
    footprints = json.loads(bpy.data.texts['Kitefin Cay footprints.json'].as_string())
    assert rebuild(footprints) == layout
    assert not bpy.data.libraries
    assert len([f for f in bpy.data.fonts if 'Barlow' in f.name and f.packed_file]) == 2
    graph = bpy.context.evaluated_depsgraph_get()
    surfaces = [bounds(b) for b in layout['boxes']
                if b['name'] in {f[0] for f in FLOORS} or b['name'].endswith((' deck', ' boarding steps'))]
    routes = [(w['name'], [xyz(p) for p in w['points']]) for w in layout['walks']]
    for openings, dx, dz in ((NORTH_SOUTH, 0, 1), (EAST_WEST, 1, 0)):
        for x, z in openings:
            routes.append((f'Door {x} {z}', [(x+.5*dx*k, 0, z+.5*dz*k) for k in (-1, 1)]))
    count, contacts = 0, set()
    for name, points in routes:
        for a, b in zip(points, points[1:]):
            n = ceil(dist(a, b)/.065)
            for i in range(n+1):
                x, _, z = [p+(q-p)*i/n for p, q in zip(a, b)]
                h = max(y+(z-z1)*slope for x1, z1, x2, z2, y, slope in surfaces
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


if __name__ == '__main__':
    check(json.loads((DEST/'Layout.json').read_text()))

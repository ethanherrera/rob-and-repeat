"""Check the single-level museum in metres, independent of the Unity importer."""
from collections import deque
from math import ceil, cos, dist, floor, hypot, radians, sin, sqrt

SCALE = 10  # decimetres. Orthogonal grid edges reserve an extra half step below.
RADIUS = .28
CLEAR = .375


def xz(v):
    return v['x'], v['z']


def index(point):
    return tuple(round(n*SCALE) for n in point)


class Solid:
    def __init__(self, box):
        self.name = box['name']
        self.x, self.z = xz(box['center'])
        self.w, self.d = [n/2 for n in xz(box['size'])]
        self.bottom = box['center']['y'] - box['size']['y']/2
        self.top = box['center']['y'] + box['size']['y']/2
        self.c, self.s = cos(radians(box['yaw'])), sin(radians(box['yaw']))
        assert self.w > 0 and self.d > 0 and box['size']['y'] > 0
        assert not box.get('pitch') and not box.get('roll')

    def local(self, p):
        u, v = p[0]-self.x, p[1]-self.z
        return u*self.c-v*self.s, v*self.c+u*self.s

    def clearance(self, p):
        u, v = self.local(p)
        return hypot(max(0, abs(u)-self.w), max(0, abs(v)-self.d))

    def mark(self, blocked):
        w = abs(self.c)*self.w + abs(self.s)*self.d + CLEAR
        d = abs(self.c)*self.d + abs(self.s)*self.w + CLEAR
        for i in range(floor((self.x-w)*SCALE), ceil((self.x+w)*SCALE)+1):
            for j in range(floor((self.z-d)*SCALE), ceil((self.z+d)*SCALE)+1):
                if self.clearance((i/SCALE, j/SCALE)) < CLEAR:
                    blocked.add((i, j))

    def crossing(self, a, b, padding=0):
        """Intersect in box space. Positive padding also reserves the corners."""
        lo, hi = 0., 1.
        for u, v, extent in zip(self.local(a), self.local(b), (self.w, self.d)):
            extent += padding
            if abs(v-u) < 1e-8:
                if abs(u) > extent:
                    return None
                continue
            left, right = sorted(((-extent-u)/(v-u), (extent-u)/(v-u)))
            lo, hi = max(lo, left), min(hi, right)
            if hi < lo:
                return None
        return lo, hi


def reachable(start, floor_box, obstacles):
    blocked = set()
    for obstacle in obstacles:
        obstacle.mark(blocked)
    first = index(start)
    assert first not in blocked
    open_cells = deque([first])
    seen = {first}
    while open_cells:
        x, z = open_cells.popleft()
        # A missing seawall or open corner would let the flood escape the slab.
        assert abs(x/SCALE-floor_box.x) + RADIUS < floor_box.w
        assert abs(z/SCALE-floor_box.z) + RADIUS < floor_box.d
        for cell in ((x-1,z), (x+1,z), (x,z-1), (x,z+1)):
            if cell not in seen and cell not in blocked:
                seen.add(cell)
                open_cells.append(cell)
    return seen


def inspect_from(target, seen, solids):
    p = xz(target['at'])
    y = target['at']['y']
    radius = target['radius']
    assert y > 0 and 0 < radius <= 2.4
    reach = sqrt(radius*radius-(y-1)**2)
    nearby = [s for s in solids if s.clearance(p) <= reach]
    assert min(s.clearance(p) for s in nearby) < .12, target
    # Prefer a visitor roughly a metre away, with an unobstructed eye-to-surface ray.
    i, j = index(p)
    cells = ceil(reach*SCALE)
    candidates = []
    for x in range(i-cells, i+cells+1):
        for z in range(j-cells, j+cells+1):
            if (x, z) not in seen:
                continue
            eye = x/SCALE, z/SCALE
            d = dist(eye, p)
            if .55 < d <= reach-.05:
                candidates.append((abs(d-1), eye))
    for _, eye in sorted(candidates):
        for solid in nearby:
            hit = solid.crossing(eye, p)
            if hit and hit[0] < .97 and 1.62 + (y-1.62)*hit[1] < solid.top-.005:
                break
        else:
            return eye
    raise AssertionError(f'No clear approach to {target}')


def door_solids(site, level):
    """Check every seam and build the colliders at full travel for the walk test."""
    seen, claimed, closed, opened = set(), set(), [], []
    groups = []
    for action in level['actions']:
        assert 0 < len(action['label']) < 34 and 1.8 <= action['radius'] <= 2.4
        assert action['kind'] in ('door', 'drawer', 'lid') and action['parts']
        if 'inspection' in action:
            i = action['inspection']
            assert action['kind']!='door' and 1<=i<=len(level['inspections']) and i not in claimed
            claimed.add(i)
        if action['kind']=='door':
            groups.append((action, len(closed)))
        for part in action['parts']:
            node = part['node']
            assert node not in seen and node[0].isalpha() and node.isalnum()
            seen.add(node)
            assert ('slide' in part) != ('turn' in part)
            if 'turn' in part:
                assert 'pivot' in part and sum(v!=0 for v in part['turn'].values())==1
            else:
                assert hypot(*xz(part['slide'])) > .2
            if action['kind']!='door':
                continue
            leaf = Solid(dict(name=node,**part['box']))
            assert 0 <= leaf.bottom < .08 and leaf.top>2.18
            closed.append(leaf)
            pocket = Solid(dict(name=node,**part['box']))
            if 'slide' in part:
                pocket.x += part['slide']['x']
                pocket.z += part['slide']['z']
            else:
                angle = radians(part['turn']['y'])
                c,s = cos(angle),sin(angle)
                x,z = xz(part['pivot'])
                dx,dz = pocket.x-x,pocket.z-z
                pocket.x,pocket.z = x+c*dx+s*dz,z-s*dx+c*dz
                pocket.c,pocket.s = pocket.c*c-pocket.s*s,pocket.s*c+pocket.c*s
            opened.append(pocket)
    assert len(claimed)==42
    assert all(item['label']=='Coral display' for i,item in enumerate(level['inspections'],1)
               if i not in claimed)
    from museum_rooms import BAYS, SWING
    assert len(groups)==len(site['doors'])==len(BAYS)
    for i,(door,(action,start)) in enumerate(zip(site['doors'],groups),1):
        a, b = door['a'], door['b']
        span = dist(a,b)
        axis = int(a[0]==b[0])
        centre, (width,head) = BAYS[i-1]
        assert abs((a[axis]+b[axis])/2-centre)<.001 and abs(span-width)<.001
        parts = action['parts']
        assert len(parts)==(1 if i in SWING else 2)
        assert action.get('autoClose',False)==(i in (1,3))
        leaves = closed[start:start+len(parts)]
        if len(parts)==2:
            assert parts[0]['box']['size']==parts[1]['box']['size']
            # The open leaf must fit completely behind the adjacent wall
            # and its jamb. In particular, check the short pier at Receiving.
            for end,pocket in zip(('a','b'),opened[start:start+2]):
                wall, = [w for w in site['walls'] if w['kind']=='wall'
                         and door[end] in (w['a'],w['b'])
                         and w['a'][1-axis]==w['b'][1-axis]]
                lo = wall['a'][axis]-(.0685 if end=='b' else 0)
                hi = wall['b'][axis]+(.0685 if end=='a' else 0)
                pos = (pocket.x,pocket.z)[axis]
                assert lo+.01 < pos-pocket.w < pos+pocket.w < hi-.01,(i,pocket.name)
        else:
            assert parts[0]['turn']['y']==SWING[i]
        assert all(abs(leaf.top+.011-head)<.001 for leaf in leaves)
        for step in range(51):
            p = [x+(y-x)*step/50 for x,y in zip(a,b)]
            assert min(s.clearance(p) for s in leaves) < .08
            if .12 < span*step/50 < span-.12:
                assert all(s.clearance(p) > 0 for s in opened), (i,p)
    return opened


def check_handles(level, seen, solids):
    """Find a standing approach on each face of a door and at every pull."""
    sides = storage = 0
    for action in level['actions']:
        if action['kind'] != 'door':
            inspect_from(action,seen,solids)
            storage += 1
            continue
        centre = xz(action['at'])
        first = action['parts'][0]['box']
        yaw = radians(first['yaw'])
        for sign in (-1,1):
            def approach(offset, walk):
                eye = (centre[0]+sign*walk*sin(yaw)+offset*cos(yaw),
                       centre[1]+sign*walk*cos(yaw)-offset*sin(yaw))
                return (index(eye) in seen and
                        all(s.crossing(eye,centre) is None for s in solids))

            assert any(approach(dx,walk) for walk in (.95,.75,.55,1.25)
                       for dx in (0,.1,-.1,.2,-.2,.35,-.35)), (action['label'],centre,sign)
            sides += 1
    print(sides,'door approaches and',storage,'storage controls reachable',flush=True)


def verify(site, level):
    floor_box, *solids = [Solid(b) for b in level['boxes']]
    assert floor_box.name == 'Quay floor' and abs(floor_box.top) < .0001
    assert not level['links'] and level['walks'][0]['points'][0] == level['spawn']
    # The capsule sweeps only the bottom 1.8 m. Check the roof coverage
    # independently so an overhead plate never cuts a room off in plan.
    ceilings = [s for s in solids if s.name.endswith(' ceiling')]
    for room in site['rooms']:
        spans = [s for s in ceilings if s.name == room['name']+' ceiling']
        assert all(abs(s.bottom-room['h'])<.001 for s in spans)
        for point in room['poly']+[room['center']]:
            assert any(s.clearance(point)<.001 for s in spans), (room['id'], point)
    solids = [s for s in solids if s.bottom < 1.85]
    if 'actions' in level:
        solids.extend(door_solids(site,level))
    seen = reachable(xz(level['spawn']), floor_box, solids)
    if 'actions' in level:
        check_handles(level, seen, solids)

    def pose(v):
        assert v['y'] == .03 and index(xz(v)) in seen, v
        assert min(s.clearance(xz(v)) for s in solids) >= CLEAR, v

    pose(level['spawn'])
    for view in level['views']:
        pose(view['at'])
    connected = set()
    for door in site['doors']:
        a, b = door['a'], door['b']
        span = dist(a, b)
        assert span-.137 >= CLEAR*2
        centre = ((a[0]+b[0])/2, (a[1]+b[1])/2)
        normal = ((a[1]-b[1])/span, (b[0]-a[0])/span)
        # Walk the bay's actual centreline with the whole player capsule.
        start,end = [tuple(v+sign*n*1.05 for v,n in zip(centre,normal)) for sign in (-1,1)]
        assert all(index(p) in seen for p in (start,centre,end)), door
        for box in solids:
            assert box.crossing(start,end,CLEAR) is None, (door,box.name,box.x,box.z)
        connected.update(door['rooms'])
    assert connected == {r['id'] for r in site['rooms']}

    length = 0
    for walk in level['walks']:
        points = walk['points']
        for v in points:
            pose(v)
        for start, end in zip(points, points[1:]):
            a, b = xz(start), xz(end)
            length += dist(a, b)
            for s in solids:
                assert s.crossing(a, b, CLEAR) is None, (walk['name'], a, b, s.name, s.x, s.z)
    for target in level['inspections']:
        inspect_from(target, seen, solids)
    print(f"{len(seen)} reachable grid points, {len(connected)} rooms, "
          f"{len(site['doors'])} clear thresholds, {len(level['inspections'])} visible inspections, "
          f"{len(level['views'])} views and {len(level['walks'])} walks ({length:.1f} m).", flush=True)

"""Check the static, single-level museum in metres, independent of the Unity importer."""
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
    assert y > 0 and 0 < radius <= 2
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


def verify(site, level):
    floor_box, *solids = [Solid(b) for b in level['boxes']]
    assert floor_box.name == 'Quay floor' and abs(floor_box.top) < .0001
    assert not level['links'] and level['walks'][0]['points'][0] == level['spawn']
    seen = reachable(xz(level['spawn']), floor_box, solids)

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
        # Test a straight channel through the opening. At Receiving one crate
        # sits off the centreline, so allow a lateral shift within the jambs.
        def channel(offset):
            x = centre[0] + offset*normal[1]
            z = centre[1] - offset*normal[0]
            a = (x-.6*normal[0], z-.6*normal[1])
            b = (x+.6*normal[0], z+.6*normal[1])
            return (index(a) in seen and index(b) in seen and
                    all(s.crossing(a, b, CLEAR) is None for s in solids))

        assert index(centre) in seen and any(channel(dx) for dx in (0, -.1, .1, -.2, .2)), door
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

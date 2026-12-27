"""Offline clearance and approach checks. Unity's CharacterController is checked separately."""
from collections import deque
from math import ceil, cos, dist, hypot, radians, sin
import json
from pathlib import Path

HERE = Path(__file__).resolve().parent
FILE = HERE.parents[2]/'Assets/AlphaLevels/hotel/Layout.json'
HEAD = 1.8
STEP = .18
RADIUS = .28
WIDTH = .75
FLOOR = 3.6


def xyz(v):
    return v['x'], v['y'], v['z']


class Solid:
    def __init__(self, source):
        self.name = source['name']
        self.x, self.y, self.z = xyz(source['center'])
        self.w, self.h, self.d = (v/2 for v in xyz(source['size']))
        assert min(self.w, self.h, self.d) > 0, self.name
        self.pitch = radians(source.get('pitch', 0))
        self.yaw = radians(source.get('yaw', 0))
        assert not (self.pitch and self.yaw) and not source.get('roll')
        self.s, self.c = sin(self.yaw), cos(self.yaw)
        self.sp, self.cp = sin(self.pitch), cos(self.pitch)
        self.vertical = self.h*self.cp + self.d*abs(self.sp)
        self.pad = hypot(self.w, self.d) + .5

    def horizontal(self, x, z):
        dx, dz = x-self.x, z-self.z
        return abs(dx*self.c-dz*self.s)-self.w, abs(dx*self.s+dz*self.c)-self.d

    def surface(self, x, z):
        a, b = self.horizontal(x, z)
        if a > .0001:
            return None
        if self.pitch:
            # Top-plane ray hit in the pitch-rotated local frame.
            local_z = (z-self.z-self.h*self.sp)/self.cp
            if abs(local_z) <= self.d+.0001:
                return self.y+self.cp*self.h-self.sp*local_z
        elif b <= .0001:
            return self.y+self.h
        return None

    def near(self, x, y, z):
        return (abs(x-self.x) < self.pad and abs(z-self.z) < self.pad
                and self.y-self.vertical < y+HEAD and self.y+self.vertical > y-.3)


def check_pose(p, boxes, radius, allow_step):
    x, y, z = p
    near = [b for b in boxes if b.near(x,y,z)]
    tops = [h for b in near if (h := b.surface(x,z)) is not None and h <= y+STEP]
    if not tops or abs(max(tops)+.03-y) > (STEP if allow_step else .001):
        return 'missing support at '+str(p)
    support = max(tops)
    for b in near:
        if b.pitch:
            # At a ramp end the effective top follows its plane. Other flights
            # must neither cut into this path nor encroach on headroom.
            if abs(x-b.x) >= b.w+radius:
                continue
            dz = z-b.z-b.h*b.sp
            if abs(dz) > b.d*b.cp+radius:
                continue
            offset = max(-b.d, min(b.d, dz/b.cp))
            top = b.y+b.h*b.cp-b.sp*offset
            if top <= support+STEP or top-2*b.h/b.cp >= support+HEAD:
                continue
            return b.name
        if b.y+b.h <= support+(STEP if allow_step else .001) or b.y-b.h >= support+HEAD:
            continue
        a, d = b.horizontal(x,z)
        # Width describes lateral clearance between walls. Use the rounded
        # foot of the actual capsule at the lips of the stair landings.
        r = RADIUS if 0 < b.y+b.h-support < RADIUS else radius
        dy = max(0, support+RADIUS-b.y-b.h, b.y-b.h-support-HEAD+RADIUS)
        if hypot(max(0,a),max(0,d),dy) < r-.0001:
            return b.name


def samples(a, b):
    count = max(1, ceil(dist(a,b)/.035))
    for i in range(count+1):
        yield tuple(u+(v-u)*i/count for u,v in zip(a,b))


def reachable(level, boxes, start):
    """Flood the flat floor from the street or lift at 5 cm resolution.

    Reserve a 75 cm wide passage. Test the sloping flights separately in 3D.
    Mark slab support before clipping out furniture and walls.
    """
    grid = 20
    stride, rows = 34*grid, 29*grid
    cells = bytearray(stride*rows)
    base = level*FLOOR

    def index(x,z):
        return round((z+10)*grid)*stride+round((x+17)*grid)

    def fill(b, value, pad):
        rx = b.w*abs(b.c)+b.d*abs(b.s)+pad
        rz = b.w*abs(b.s)+b.d*abs(b.c)+pad
        left, right = ceil((b.x-rx+17)*grid), int((b.x+rx+17)*grid)
        lo, hi = ceil((b.z-rz+10)*grid), int((b.z+rz+10)*grid)
        if value:
            # All support plates are axis-aligned.
            strip = bytes([1])*(right-left+1)
            for j in range(lo,hi+1):
                a = j*stride+left
                cells[a:a+len(strip)] = strip
        else:
            for j in range(lo,hi+1):
                for i in range(left,right+1):
                    dx, dz = b.horizontal(i/grid-17, j/grid-10)
                    if hypot(max(0,dx),max(0,dz)) < pad:
                        cells[j*stride+i] = 0

    for b in boxes:
        if not b.pitch and abs(b.y+b.h-base) <= STEP:
            fill(b, 1, 0)
    for b in boxes:
        if not b.pitch and b.y+b.h > base+STEP and b.y-b.h < base+HEAD:
            fill(b, 0, WIDTH/2)
    seed = index(start['x'], start['z'])
    assert cells[seed], f'blocked floor {level} approach'
    todo = deque([seed])
    cells[seed] = 2
    while todo:
        p = todo.popleft()
        for n in (p-1,p+1,p-stride,p+stride):
            if cells[n] == 1:
                cells[n] = 2
                todo.append(n)
    return lambda x,z: cells[index(x,z)] == 2


def check_actions(data):
    """Return the physical leaves in their parked positions for route testing."""
    nodes, indices, parked = set(), set(), []
    doors = 0
    for action in data['actions']:
        kind = action['kind']
        assert kind in ('door','lid','drawer') and action['parts']
        assert 1.8 <= action['radius'] <= 2.4
        if 'inspection' in action:
            index = action['inspection']
            assert kind != 'door' and 1 <= index <= len(data['inspections'])
            assert index not in indices, index
            indices.add(index)
        doors += kind == 'door'
        for p in action['parts']:
            node = p['node']
            assert node.isascii() and node.isalnum() and node[0].isalpha()
            assert node not in nodes, node
            nodes.add(node)
            assert ('slide' in p) != ('turn' in p), node
            vector = xyz(p['slide'] if 'slide' in p else p['turn'])
            assert sum(c != 0 for c in vector) == 1, (node,vector)
            if 'turn' in p:
                assert 'pivot' in p and 75 <= hypot(*vector) <= 110, node
            if kind != 'door':
                assert 'box' not in p
                continue
            b = p['box']
            assert .7 <= b['size']['x'] <= 1.6 and b['size']['y'] > 2.25
            assert abs(p['slide']['y']) < .001
            assert abs(hypot(*vector)-b['size']['x']) < .08 or node.endswith(('D10','D11','D12'))
            center = {k:v+p['slide'][k] for k,v in b['center'].items()}
            parked.append(Solid(dict(b,name=node,center=center)))
    # Linen and towel racks and the open key cubbies have no moving leaves.
    assert set(range(1,len(data['inspections'])+1))-indices == {6,7,17}
    assert doors == 19
    print(len(data['actions']), 'actions,', len(nodes), 'moving nodes and',len(parked),'door leaves')
    return parked


def thresholds(data, access):
    """A closed leaf blocks the crossing. Both sides can reach the fixed pull."""
    count = 0
    for action in data['actions']:
        if action['kind'] != 'door':
            continue
        leaves = [Solid(dict(p['box'],name=p['node'])) for p in action['parts']]
        x = sum(b.x for b in leaves)/len(leaves)
        z = sum(b.z for b in leaves)/len(leaves)
        hx, hy, hz = xyz(action['at'])
        level = round(hy/FLOOR)
        nx, nz = leaves[0].s, leaves[0].c
        def blocked(x, z):
            return any(hypot(*[max(0,t) for t in b.horizontal(x,z)]) < RADIUS
                       for b in leaves)
        assert blocked(x,z), action['label']
        for shift in (-.66,.66):
            px,pz = x+shift*nx,z+shift*nz
            assert access[level](px,pz) and not blocked(px,pz), (action['label'],px,pz)
            assert hypot(px-hx,pz-hz,hy-level*FLOOR-1) < action['radius']
            count += 1
        for step in range(-13,14):
            assert access[level](x+step*nx/20,z+step*nz/20), action['label']
    print(count, 'clear approaches to both sides of the closed doors')


def connectivity(data, boxes):
    pairs = set()
    starts = {0: data['spawn']}
    for link in data['links']:
        source, target = (round(link[key]['y']/FLOOR) for key in ('at','to'))
        pairs.add((source,target))
        starts.setdefault(target, link['to'])
    assert pairs == {(a,b) for a in range(4) for b in range(4) if a!=b}
    access = [reachable(level, boxes, starts[level]) for level in range(4)]
    endpoints = [w['points'][i] for w in data['walks'] for i in (0,-1)]
    endpoints += [v['at'] for v in data['views']] + [v['to'] for v in data['links']]
    for p in endpoints:
        assert access[round(p['y']/FLOOR)](p['x'],p['z']), f'disconnected pose {p}'
    thresholds(data,access)
    for point in data['inspections']+data['links']+data['actions']:
        x,y,z = xyz(point['at'])
        level = round(y/FLOOR)
        assert len(point['label']) < 34 and len(point.get('detail','')) < 88
        # The Unity Focus check covers visibility and aim. Here verify that a
        # position within interaction range connects back to the floor's entry.
        assert any(access[level](x+dx/20,z+dz/20) and
                   hypot(dx/20,dz/20,y-level*FLOOR-1) < point['radius']-.08
                   for dx in range(-27,28,2) for dz in range(-27,28,2)), point['label']
    print('Connected approaches:', len(endpoints), 'route endpoints and poses,',
          len(data['inspections']), 'fixtures and', len(pairs), 'direct lift links')


def check(data):
    boxes = [Solid(b) for b in data['boxes']]+check_actions(data)
    errors = []
    poses = [('spawn', data['spawn'])]
    poses += [(v['name'], v['at']) for v in data['views']]
    poses += [(v['label'], v['to']) for v in data['links']]
    assert poses[0][1] == data['walks'][0]['points'][0]
    for name, raw in poses:
        p = xyz(raw)
        reason = check_pose(p, boxes, RADIUS, False)
        if reason:
            errors.append(f'{name} at {p}: {reason}')
    points = 0
    for walk in data['walks']:
        nodes = [xyz(p) for p in walk['points']]
        assert len(nodes) >= 3
        for a,b in zip(nodes,nodes[1:]):
            for p in samples(a,b):
                points += 1
                reason = check_pose(p,boxes,WIDTH/2,True)
                if reason:
                    errors.append(f"{walk['name']} at {tuple(round(n,2) for n in p)}: {reason}")
                    break
    print(len(poses), 'poses and', points, 'walk samples across',len(data['walks']), 'routes')
    for note in errors:
        print(note)
    assert not errors, f'{len(errors)} clearance failures'
    connectivity(data, boxes)


if __name__ == '__main__':
    check(json.loads(FILE.read_text()))

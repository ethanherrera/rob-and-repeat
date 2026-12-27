"""Offline clearance and approach checks. Unity's CharacterController is checked separately."""
from collections import deque
from math import ceil, cos, dist, hypot, radians, sin
import json
from pathlib import Path

HERE = Path(__file__).resolve().parent
FILE = HERE.parents[2]/'Assets/Resources/AlphaLevels/hotel/Layout.json'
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


def posed(part, amount):
    """Apply the layout's Unity world-space transform about the actual jamb."""
    b = dict(part['box'],name=part['node'])
    x, y, z = xyz(b['center'])
    if 'slide' in part:
        dx, _, dz = xyz(part['slide'])
        x, z = x+amount*dx, z+amount*dz
    else:
        angle = amount*part['turn']['y']
        px, _, pz = xyz(part['pivot'])
        c, s = cos(radians(angle)), sin(radians(angle))
        x, z = (px+c*(x-px)+s*(z-pz), pz-s*(x-px)+c*(z-pz))
        b['yaw'] = b.get('yaw',0)+angle
    b['center'] = dict(x=x,y=y,z=z)
    return Solid(b)


def overlaps(a,b,epsilon=.0001):
    """Separating axes for two upright boxes, including yawed leaves."""
    if abs(a.y-b.y) >= a.h+b.h-epsilon:
        return False
    dx,dz = a.x-b.x,a.z-b.z
    c,s = abs(a.c*b.c+a.s*b.s),abs(a.s*b.c-a.c*b.s)
    for p,q in ((a,b),(b,a)):
        if (abs(dx*p.c-dz*p.s) >= p.w+q.w*c+q.d*s-epsilon or
                abs(dx*p.s+dz*p.c) >= p.d+q.d*c+q.w*s-epsilon):
            return False
    return True


def check_frames(data):
    """Match the wall centreline and consistent heads, sills and handles."""
    boxes = [Solid(b) for b in data['boxes']]
    openings = [b for b in boxes if b.name.endswith(' transom')]
    jambs = [b for b in boxes if b.name.endswith(' lining')]
    tops, widths = set(), set()
    for a in data['actions']:
        if a['kind']!='door' or 'pivot' not in a['parts'][0]:
            continue
        parts = a['parts']
        level = round(a['at']['y']/FLOOR)
        frame = [j for j in jambs if j.name==a['label']+' lining']
        assert len(frame)==2
        x,z = (sum(getattr(j,k) for j in frame)/2 for k in ('x','z'))
        assert abs(a['at']['y']-level*FLOOR-1.06)<.001
        if parts[0]['node'].startswith('Hotel'):
            assert any(hypot(x-b.x,z-b.z)<.001 and int(b.y/FLOOR)==level
                       for b in openings), a['label']
        for p in parts:
            b = posed(p,0)
            px,_,pz = xyz(p['pivot'])
            assert abs(b.y-b.h-level*FLOOR-.05)<.001, b.name
            tops.add(round(b.y+b.h-level*FLOOR,4))
            assert abs(abs((b.x-x)*b.s+(b.z-z)*b.c)-.088)<.001
            assert abs(abs((px-x)*b.s+(pz-z)*b.c)-.127)<.001
            # Hinge pins sit 3 mm inside the lining. The facing edge must
            # clear it by 6 mm and paired doors must meet at the centre.
            assert min(abs(j.horizontal(px,pz)[0]-.003) for j in frame)<.001
            offset=abs((b.x-x)*b.c-(b.z-z)*b.s)
            assert abs(offset-(b.w+.006 if len(parts)==2 else 0))<.001
            if b.name.startswith('Hotel'):
                widths.add((len(parts),round(b.w*2,3)))
    assert len(openings)==13 and tops=={2.193} and widths=={(1,1.056),(2,.713)}


def swing_checks(data, fixed):
    """Sweep at one-degree intervals. Test solids and paired meeting edges."""
    arcs = {}
    for a in data['actions']:
        if a['kind'] != 'door':
            continue
        sliding = a['label'] in ('Lift doors','Main entrance')
        for part in a['parts']:
            assert ('slide' in part) == sliding, a['label']
            if sliding:
                continue
            node = part['node']
            assert abs(part['turn']['y']) == 90
            leaf = posed(part,0)
            px,_,pz = xyz(part['pivot'])
            assert abs(hypot(leaf.x-px,leaf.z-pz)-leaf.w) < .012, node
            arc = [posed(part,i/90) for i in range(91)]
            for other in fixed:
                if (other.pitch or abs(leaf.y-other.y) >= leaf.h+other.h or
                        hypot(px-other.x,pz-other.z)>2*leaf.w+other.pad):
                    continue
                for i,b in enumerate(arc):
                    assert not overlaps(b,other), (node,i,other.name)
            if node in ('HotelD10','HotelD11','HotelD12'):
                assert len(a['parts'])==1 and arc[-1].z < leaf.z-leaf.w+.01
            arcs[node]=arc
        if not sliding and len(a['parts'])==2:
            left,right=[arcs[p['node']] for p in a['parts']]
            assert not any(overlaps(l,r) for l,r in zip(left,right)), a['label']
    assert len(arcs)==21
    print(len(arcs), 'hinged leaves clear throughout',sum(map(len,arcs.values())), 'poses')
    return arcs


def check_actions(data):
    """Return the physical leaves in their parked positions for route testing."""
    nodes, indices, parked = set(), set(), []
    doors = 0
    for action in data['actions']:
        kind = action['kind']
        assert kind in ('door','lid','drawer') and action['parts']
        powered = kind == 'door' and action['label'] in ('Lift doors','Main entrance')
        assert action.get('autoClose',False) is powered, action['label']
        assert action.get('startOpen',False) is (action['label']=='Lift doors'), action['label']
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
            assert .7 <= b['size']['x'] <= 1.35 and b['size']['y'] > 2.12
            if 'slide' in p:
                assert abs(p['slide']['y']) < .001
                assert abs(hypot(*vector)-b['size']['x']) < .08
            parked.append(posed(p,1))
    # Linen and towel racks and the open key cubbies have no moving leaves.
    assert set(range(1,len(data['inspections'])+1))-indices == {6,7,17}
    assert doors == 19
    print(len(data['actions']), 'actions,', len(nodes), 'moving nodes and',len(parked),'door leaves')
    return parked


def thresholds(data, access, arcs):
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
            # Find a real operating position on this side, clear of the entire
            # swing. The bathtub at the spa rules out a long straight approach.
            if leaves[0].name in arcs:
                def can_operate(depth,lateral):
                    offset = depth if shift>0 else -depth
                    u,v = x+offset*nx+lateral*nz,z+offset*nz-lateral*nx
                    return (access[level](u,v) and
                            hypot(u-hx,v-hz,hy-level*FLOOR-1)<action['radius']-.05 and
                            all(hypot(*[max(0,t) for t in pose.horizontal(u,v)])>RADIUS+.02
                                for b in leaves for pose in arcs[b.name]))
                assert any(can_operate(i/20,d) for i in range(12,37)
                           for d in (0,.12,-.12,.24,-.24)), (action['label'],shift)
        for step in range(-13,14):
            assert access[level](x+step*nx/20,z+step*nz/20), action['label']
    print(count, 'clear approaches to both sides of the closed doors')


def connectivity(data, boxes, arcs):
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
    thresholds(data,access,arcs)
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
    return access


def check(data):
    boxes = [Solid(b) for b in data['boxes']]
    check_frames(data)
    arcs = swing_checks(data,boxes)
    boxes += check_actions(data)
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
    return connectivity(data, boxes, arcs), boxes


if __name__ == '__main__':
    check(json.loads(FILE.read_text()))

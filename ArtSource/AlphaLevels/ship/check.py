"""Check routes and moving doors on the exported ship. Run in CPython without a Unity session."""
import json
from math import ceil, cos, dist, hypot, radians, sin
from pathlib import Path

OUTPUT = Path(__file__).resolve().parents[3]/'Assets/Resources/AlphaLevels/ship'
STEP = .18
HEIGHT = 1.8
RADIUS = .28


def xyz(p):
    return p['x'], p['y'], p['z']


class Box:
    """The tour uses horizontal solids with yaw, and stairs with pitch."""
    def __init__(self, box):
        self.name = box['name']
        self.x,self.y,self.z = xyz(box['center'])
        self.w,self.h,self.d = [a/2 for a in xyz(box['size'])]
        self.u,self.v = [f(radians(box.get('yaw',0))) for f in (cos,sin)]
        self.c,self.s = [f(radians(box.get('pitch',0))) for f in (cos,sin)]
        assert min(self.w,self.h,self.d)>0 and not box.get('roll') and not (self.s and self.v)

    def horizontal(self, x, z):
        x -= self.x
        z -= self.z
        return x*self.u-z*self.v, x*self.v+z*self.u

    def local(self, p):
        x,y,z = p
        x,z = self.horizontal(x,z)
        y -= self.y
        return x, y*self.c+z*self.s, -y*self.s+z*self.c

    def surface(self, x, z):
        dx,dz = self.horizontal(x,z)
        if abs(dx)<=self.w+1e-5 and abs(dz-self.h*self.s)<=self.d*self.c+1e-5:
            return self.y+(self.h-dz*self.s)/self.c

    def blocks(self, x, y, z):
        dx,dz = self.horizontal(x,z)
        beyond_x = max(0,abs(dx)-self.w)
        if beyond_x >= RADIUS or abs(dz)>self.d*self.c+abs(self.s)*self.h+RADIUS:
            return False
        # Clearance past risers, walls and overhead beams. Test stair handrails
        # separately from the walkable face of a sloped tread or gangway.
        extent = self.h*self.c+abs(self.s)*self.d
        top = min(self.y+extent,self.y+(self.h-dz*self.s)/self.c)
        bottom = max(self.y-extent,self.y+(-self.h-dz*self.s)/self.c)
        if top<=y+STEP+.001 or bottom>=y+HEIGHT:
            return False
        return hypot(beyond_x,max(0,abs(dz)-self.d*self.c-abs(self.s)*self.h)) < RADIUS-.0001

    def obscures(self, a, b):
        # Clip an eye-to-handle segment against all three local slabs.
        low,high = 0,1-.32/dist(a,b)
        for p,q,r in zip(self.local(a),self.local(b),(self.w,self.h,self.d)):
            if abs(q-p)<1e-7:
                if abs(p)>r:
                    return False
                continue
            left,right = sorted(((-r-p)/(q-p),(r-p)/(q-p)))
            low,high = max(low,left),min(high,right)
            if low>high:
                return False
        return low<=high


def samples(route):
    points = [xyz(p) for p in route['points']]
    assert len(points)>1
    yield points[0]
    for a,b in zip(points,points[1:]):
        n = ceil(dist(a,b)/.05)
        for i in range(1,n+1):
            yield tuple(u+(v-u)*i/n for u,v in zip(a,b))


def door_box(part, fraction):
    """Pose the closed collision box around its Unity hinge, or along its track."""
    b = part['box']
    x,y,z = xyz(b['center'])
    yaw = 0
    if 'slide' in part:
        x,y,z = [n+d*fraction for n,d in zip((x,y,z),xyz(part['slide']))]
    else:
        yaw = part['turn']['y']*fraction
        px,_,pz = xyz(part['pivot'])
        s,c = sin(radians(yaw)),cos(radians(yaw))
        x,z = px+(x-px)*c+(z-pz)*s,pz-(x-px)*s+(z-pz)*c
    return Box(dict(b,center=dict(x=x,y=y,z=z),yaw=yaw,name=part['node']))


def separation(a,b):
    """Positive gap on a separating axis. Enclose pitched stairs in their bounds."""
    def reach(box,u,v):
        depth = box.d*box.c+box.h*abs(box.s)
        return box.w*abs(u*box.u-v*box.v)+depth*abs(u*box.v+v*box.u)
    gap = abs(a.y-b.y)-a.h-b.h*b.c-b.d*abs(b.s)
    for box in (a,b):
        for u,v in ((box.u,-box.v),(box.v,box.u)):
            gap = max(gap,abs((a.x-b.x)*u+(a.z-b.z)*v)-reach(a,u,v)-reach(b,u,v))
    return gap


def cargo_sweeps(data,boxes):
    """All pairs open toward -X, even when operated from inside the bay."""
    cargo = [a for a in data['actions'] if a['label'].endswith(' cargo doors')]
    assert {a['label'][:2] for a in cargo}=={'A1','C7','D9','H2','U3'}
    for a in cargo:
        code,parts = a['label'][:2],a['parts']
        assert not a.get('autoClose') and not a.get('startOpen')
        floor, = [b for b in boxes if b.name==code+' floor']
        front = floor.x-floor.w
        others = [b for b in boxes if b.name not in {part['node'] for part in parts}]
        nearby = [b for b in others if separation(door_box(parts[0],0),b)<3]
        # Use the actual two operating waypoints on the route into this bay.
        route, = [w for w in data['walks'] if code in w['name']]
        line = [xyz(p) for p in route['points'] if abs(p['z']-floor.z)<.001]
        outside = max(p for p in line if p[0]<front-1.1)
        inside = min(p for p in line if p[0]>front+.75)
        for x,y,z in (outside,inside):
            at = xyz(a['at'])
            assert dist((x,y+1,z),at)<a['radius']
            assert any(abs(h-y+.03)<.001 for b in others if (h:=b.surface(x,z)) is not None)
            assert not any(b.obscures((x,y+1.62,z),at) for b in others),code
        # At most 0.25 degrees per step. Bound the travel from the nearest
        # sample to check the whole sweep, including the space between samples.
        angle = parts[1]['turn']['y']
        assert 0<angle<180 and parts[0]['turn']['y']==-angle
        n = ceil(angle*4)
        radius = max(hypot(abs(b.x-p['pivot']['x'])+b.w,abs(b.z-p['pivot']['z'])+b.d)
                     for p in parts for b in [door_box(p,0)])
        margin = radius*radians(angle)/(2*n)
        for i in range(n+1):
            pair = [door_box(p,i/n) for p in parts]
            assert separation(*pair)>2*margin,(code,'leaves meet',i)
            for b,p in zip(pair,parts):
                assert not i or b.x<p['box']['center']['x'],(code,'inward',i)
                assert all(separation(b,other)>margin for other in nearby),(code,'strike',i)
                # Use the walker's full radius even at the corners of the
                # expanded box used by Part.Blocked during an open or close.
                for x,_,z in (outside,inside):
                    dx,dz = b.horizontal(x,z)
                    assert max(abs(dx)-b.w,abs(dz)-b.d)>RADIUS+margin,(code,'sweep',i)
        width = min(2*(abs(b.z-floor.z)-b.w*abs(b.v)-b.d*abs(b.u)) for b in pair)
        assert width>=.75,code
        if code=='A1':
            lane = min(separation(b,r) for b in pair for r in nearby if r.name=='Stair rail')
            assert lane>=.75,(code,lane)
            print(f'Aft stair lane {lane:.3f} m with A1 open.')
        print(f'{code} outward {angle}°, opening {width:.3f} m, use from {outside} and {inside}.')


def verify(data):
    actions = data['actions']
    doors = [a for a in actions if a['kind']=='door']
    replacements = [a['inspection'] for a in actions if 'inspection' in a]
    expected = [i for i,p in enumerate(data['inspections'],1) if p['label']!='A1 parcel stack']
    assert sorted(replacements)==expected
    assert len(doors)==8 and all(len(a['parts'])==2 for a in doors)
    nodes = [part['node'] for a in actions for part in a['parts']]
    assert len(nodes)==len(set(nodes)) and all(n.isalnum() and n[0].isalpha() for n in nodes)
    boxes = [Box(b) for b in data['boxes']]
    boxes += [door_box(part,1) for a in doors for part in a['parts']]
    cargo_sweeps(data,boxes)

    def footing(name, p, tolerance):
        x,y,z = p
        # Walk samples follow the centreline. A camera on the first descending
        # tread stands at the rounded capsule's contact height on the ramp.
        floors = [(top,b.c) for b in boxes if (top:=b.surface(x,z)) is not None
                  and min(abs(top-(y-.03)),abs(top+RADIUS*(1/b.c-1)-(y-.03)))<=tolerance]
        assert floors, (name,'unsupported',p)
        y,cosine = max(floors)
        # The rounded foot contacts a slope ahead of the centreline.
        base = y+RADIUS*(1/cosine-1)
        hits = [b.name for b in boxes if b.blocks(x,base,z)]
        assert not hits, (name,'overlap',p,hits)
        return x,y,z

    poses = [data['spawn']]+[v['at'] for v in data['views']]+[l['to'] for l in data['links']]
    for p in poses:
        footing('view, spawn or landing',xyz(p),.001)
    stops = []
    for route in data['walks']:
        last = None
        for p in samples(route):
            stop = footing(route['name'],p,STEP)
            if last:
                assert abs(stop[1]-last[1])<=STEP+.001, (route['name'],'step',last,stop)
            stops.append(stop)
            last = stop

    for item in data['links']+data['inspections']+actions:
        at = xyz(item['at'])
        assert len(item['label'])<34 and len(item.get('detail',''))<88
        def visible(p):
            x,y,z = p
            if dist((x,y+1,z),at)>item['radius']:
                return False
            eye = (x,y+1.62,z)
            return not any(b.obscures(eye,at) for b in boxes)
        assert any(visible(p) for p in stops), ('unreachable',item['label'])
        if item.get('kind')=='door':
            # At least one walk crosses each closed pair. A player must also
            # be able to stand clear of its full sweep and use it from either side.
            sweep = [door_box(part,i/20) for i in range(21) for part in item['parts']]
            assert any(b.blocks(*p) for b in sweep[:2] for p in stops), item['label']
            for d in (-1,1):
                assert any(d*(p[0]-at[0])>RADIUS and visible(p)
                           and not any(b.blocks(*p) for b in sweep) for p in stops), (
                               'blocked handle',item['label'],d)
    print(len(poses),'poses,',len(data['walks']),'walks,',len(stops),'samples,',
          len(data['links']),'links,',len(data['inspections']),'inspections and',
          len(actions),'actions clear. All',len(doors),'doorways usable from both sides.')


if __name__ == '__main__':
    verify(json.loads((OUTPUT/'Layout.json').read_text()))

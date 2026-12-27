"""Check routes and moving doors on the exported ship. Run in CPython without a Unity session."""
import json
from math import ceil, cos, dist, hypot, radians, sin
from pathlib import Path

OUTPUT = Path(__file__).resolve().parents[3]/'Assets/AlphaLevels/ship'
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

"""Sundog tour in Studio metres. Only vec() changes the axis order for Unity."""
from math import atan2, degrees, hypot

HULL = [(-36,-6),(-33,-9),(-28,-10),(20,-10),(27,-8.8),(31,-6.7),
        (34,-4),(36,0),(34,4),(31,6.7),(27,8.8),(20,10),(-28,10),(-33,9),(-36,6)]
HOLD = -3.20
ROOF = 5.24
BRIDGE = 5.42
PIER = -1.99
# The walker can jump 1.2 m and stand on bollards. Extend fall protection
# above the visible rails while leaving stairs, entries and ladder sight open.
QUAY_GUARD = PIER+2.7
HULL_GUARD = 2.7
ROOF_GUARD = ROOF+1.85
BRIDGE_GUARD = BRIDGE+1.85
GANGWAY = (-19.5,-23.85,PIER)
LADDERS = [('Aft',-16.77,-17.48,-15.96,90), ('Forward',8.77,9.48,7.96,-90)]
STAIRS = (-19.5,11.5)
# A continuous soffit over the two aisles with returns tracing the hatch edges.
# Bounds are shared by the mesh and overhead collision.
SOFFIT = [(-23,15,2,7.9),(-23,15,-7.9,-4),
          (-23,-20.8,-4,2),(-18.2,10.2,-4,2),(12.8,15,-4,2)]


def vec(x, y, z):
    return dict(x=round(x,5), y=round(z,5), z=round(y,5))


def feet(x, y, z=0):
    return vec(x,y,z+.03)


class Tour:
    def __init__(self):
        self.boxes = []
        self.inspections = []
        self.links = []
        self.views = []
        self.walks = []

    def solid(self, name, x, y, bottom, top, width, depth, yaw=0):
        assert min(top-bottom,width,depth) > 0, name
        self.boxes.append(dict(name=name, center=vec(x,y,(bottom+top)/2),
                               size=vec(width,depth,top-bottom), yaw=round(yaw,5)))

    def strip(self, name, p, q, bottom, top, width=.12):
        x,y = p
        u,v = q
        self.solid(name,(x+u)/2,(y+v)/2,bottom,top,hypot(u-x,v-y)+.04,width,
                   -degrees(atan2(v-y,u-x)))

    def ramp(self, name, x, width, y0, z0, y1, z1, thickness=.18):
        # Fit the upper face to both landings, offset along the surface normal.
        dy, dz = y1-y0, z1-z0
        length = hypot(dy,dz)
        center = vec(x,(y0+y1+thickness*dz/length)/2,(z0+z1-thickness*dy/length)/2)
        self.boxes.append(dict(name=name,center=center,size=vec(width,length,thickness),
                               pitch=round(-degrees(atan2(dz,dy)),5)))

    def inspect(self, name, at, detail, radius=1.55):
        assert len(name)<34 and len(detail)<88
        self.inspections.append(dict(label=name, at=vec(*at), detail=detail, radius=radius))

    def view(self, name, position, yaw, pitch=0):
        self.views.append(dict(name=name,at=feet(*position),yaw=yaw,pitch=pitch))

    def walk(self, name, *points):
        self.walks.append(dict(name=name,points=[feet(*p) for p in points]))


def boarding(t):
    t.solid('Pier 07',-19.5,-24,-3.6,PIER,13,6)
    t.strip('Quay edge',(-26,-27),(-13,-27),-2.1,QUAY_GUARD)
    for d in (-1,1):
        x = -19.5+6.5*d
        t.strip('Quay end',(x,-27),(x,-21),-2.1,QUAY_GUARD)
        t.strip('Berth edge',(x,-21),(-19.5+1.46*d,-21),-2.1,QUAY_GUARD)
        for y in (-22.27,-25.13):
            t.solid('Mooring bollard',-19.5+5.2*d,y,-2,-1.13,.63,.63)
        t.solid('Pier light',-19.5+1.74*d,-21.3,-2,-.08,.28,.28)
        t.solid('Gangway rail',-19.5+1.46*d,-15.5,-2.1,HULL_GUARD,.11,11.06)
    t.ramp('Gangway',-19.5,3,-21,PIER,-10,0)


def weather_deck(t):
    # The cutouts are open through the deck. The hold slopes run *between*
    # these plates, with a clear exit beneath each upper end rail.
    for a,b in [(-36,-20.8),(-18.2,10.2),(12.8,36)]:
        t.solid('Weather deck',(a+b)/2,0,-.22,0,b-a,20)
    for x in STAIRS:
        t.solid('Sill',x,-7,-.22,0,2.6,6)
        t.solid('Over lower landing',x,6,-.22,0,2.6,8)
        t.ramp('Hold stairs',x,2.4,-4,0,2,HOLD)
        t.solid('Stair end rail',x,2,0,1.02,2.55,.1)
        for d in (-1,1):
            t.solid('Stair rail',x+d*1.23,-1,HOLD,1.04,.15,6)
    for a,b in zip(HULL,HULL[1:]+HULL[:1]):
        if a[1] == b[1] == -10:
            t.strip('Aft rail',(-28,-9.92),(-21,-9.92),0,HULL_GUARD,.18)
            t.strip('Fore rail',(-18,-9.92),(20,-9.92),0,HULL_GUARD,.18)
        else:
            t.strip('Ship rail',a,b,0,HULL_GUARD,.18)
    for d in (-1,1):
        for x,y in [(-31,5.7),(-22.5,7.8),(16,8.7),(22.4,8.7),(27,5.7)]:
            t.solid('Twin bitts',x,y*d,0,.8,1.38,.54)
        t.solid('Forward winch',30,2*d,0,1.23,1.78,1.78)
        t.solid('Funnel',-33.35,3*d,0,8.66,2.65,2.65)
        for x in (-23.36,-9.35,-3.8,9.18,19.3):
            t.solid('Rail lantern',x,9.85*d,0,1.775,.31,.29)
        t.solid('Raft canister',-28,5.98*d,0,1.42,1.9,.91)
    for x in (-28.4,-10.7):
        t.solid('Mooring post',x,-9.72,0,.46,.83,.4)
    for x in (-20.5,11):
        t.solid('Crane pedestal',x,6.35,0,7.2,1.72,1.72)


def lower_hold(t):
    t.solid('Hold deck',-4,0,-3.46,HOLD,38,16)
    for a,b,c,d in SOFFIT:
        t.solid('Hold ceiling',(a+b)/2,(c+d)/2,-.285,-.21,b-a,d-c)
    for x in range(-21,14,4):
        t.solid('Hold lamp',x,2.6,-.343,-.237,2,.28)
    for y in (1.42,3.75):
        t.solid('Overhead line',-3.8,y,-.51,-.27,25.2,.1)
    for x in (-22.9,14.9):
        t.solid('Hold end',x,0,HOLD,-.22,.2,16)
    for d in (-1,1):
        t.solid('Pipe rack',-4,7.66*d,HOLD,-.22,38,.47)
    for a,b in [(-7.72,-4.93),(-3.27,1.46),(3.87,7.72)]:
        t.solid('Bulkhead',.6,(a+b)/2,HOLD,-.22,.36,b-a)
    for a,b in [(-4.93,-3.27),(1.46,3.87)]:
        t.solid('Lintel',.6,(a+b)/2,-.79,-.22,.36,b-a)
        t.solid('Sliding track',.315,(a+b)/2,-.797,-.715,.117,2*(b-a)+.2)
    for x in (-10,4.5):
        t.solid('Ballast pump',x,-6.43,HOLD,-1.06,4,1.8)


def wheelhouse(t):
    t.solid('Deckhouse',-28,0,0,5.2,8.25,11.3)
    t.solid('Rescue boat',-27.72,-7.01,2.64,4.29,6.1,1.76)
    t.solid('Wheelhouse lintel',-24.77,3.22,7.68,8,.23,2)
    t.solid('Wheelhouse track',-24.54,3.22,7.676,7.756,.117,3.84)
    t.ramp('Bridge stairs',-22.28,1.74,-5,0,2.1,BRIDGE)
    for d in (-1,1):
        t.solid('Service catwalk',-28,5.83*d,2.795,2.965,8.76,1.05)
        t.solid('Catwalk railing',-27.98,6.32*d,2.94,3.98,8.56,.08)
        t.ramp('Bridge handrail',-22.28+d*.835,.17,-5,1.02,2.1,BRIDGE+1.02,1.02)
        t.solid('Wing rail',-28,7.73*d,BRIDGE,BRIDGE_GUARD,9.3,.12)
        t.solid('Side panes',-28,6.03*d,BRIDGE,8.1,6.6,.2)
    t.solid('Bridge landing',-22.42,3.14,5.2,BRIDGE,2.29,2.1)
    t.solid('Landing rail',-21.4,3.14,BRIDGE,BRIDGE_GUARD,.12,2.1)
    t.solid('Landing end',-22.4,4.16,BRIDGE,BRIDGE_GUARD,2,.12)
    t.solid('Bridge deck',-28,0,5.2,BRIDGE,9.3,15.6)
    t.solid('Bridge roof',-28,0,8,8.4,7.6,13.1)
    for x in (-32.59,-23.4,-31.22,-24.78):
        windows = -32 < x < -24
        spans = [(-6,2.31),(4.13,6)] if windows else [(-7.76,2.1),(4.14,7.76)]
        if x < -31:
            spans = [(-6,6)] if windows else [(-7.76,7.76)]
        for a,b in spans:
            t.solid('Glazing' if windows else 'Bridge guard',x,(a+b)/2,BRIDGE,
                    8.1 if windows else BRIDGE_GUARD,.18 if windows else .12,b-a)
    for y in (-4,-.15,1.03):
        t.solid('Helm',-25.77,y,BRIDGE,7.14,1.09,1.07)
    t.solid('Drawer chest',-25.74,-2.87,BRIDGE,6.39,1.49,1.01)
    for x,y in [(-27.73,-.21),(-29.99,-3.34)]:
        t.solid('Watch chair',x,y,BRIDGE,6.65,.73,.81)
    t.solid('Chart chest',-29.91,2.77,BRIDGE,6.38,1.25,3)
    t.solid('Double locker',-30.77,-.73,BRIDGE,7.6,.61,1.98)
    t.inspect('Bridge locker',(-30.42,-.73,6.57),'Two brass catches sit below the vents. The doors are shut.')
    t.inspect('Helm drawers',(-26.52,-2.87,6.16),'Three steel drawers fit under the brass worktop.')
    t.inspect('Chart chest',(-29.23,2.77,6.31),'The lid doubles as a writing surface for the Pier 07 cargo log.')


def roof(t):
    # The two 12 m roof runs meet across a 1 m gap. Support the grating,
    # then the short turn over the join to U3 between the existing rails.
    t.solid('Striped grating',-4,-4.14,5.19,5.34,1.5,4.18)
    t.solid('U3 crossover',.35,-3.625,5.12,ROOF,3.7,.47)
    t.solid('Outboard rail',-4,-6.2,5.2,ROOF_GUARD,25,.12)
    for a,b in [(-16.5,-1.5),(2.2,8.5)]:
        t.solid('Inboard rail',(a+b)/2,-3.8,5.2,ROOF_GUARD,b-a,.12)
    t.solid('U3 aft return',-1.5,-2.43,5.2,ROOF_GUARD,.12,2.83)
    t.solid('U3 inner edge',.49,-1.04,5.2,ROOF_GUARD,4.07,.12)
    for end,x,base,top,yaw in LADDERS:
        t.solid(end+' ladder',x,-5,0,5.93,.19,1.24)
        t.solid(end+' ladder top',x+.27*yaw/90,-5,5.2,ROOF_GUARD,.12,2.5)
        t.links.append(dict(label='Climb '+end.lower()+' ladder',at=vec(x,-5,1.15),
                            to=feet(top,-5,ROOF),yaw=yaw,radius=1.5))
        t.links.append(dict(label='Descend '+end.lower()+' ladder',at=vec(x+.31*yaw/90,-5,6.18),
                            to=feet(base,-5),yaw=-yaw,radius=1.65))


RACKS = {
    'A1': ('Parcel stack', 'Paper labels cover the seams of the long row of strapped cartons.'),
    'C7': ('Cable crates', 'Copper cable sits on blue reels below the lidded cases.'),
    'D9': ('Bonded cases', 'Steel straps and twin brass catches hold each dark case shut.'),
    'H2': ('Produce crates', 'Vented crates nest in stacks of three. The top bins are empty.'),
    'U3': ('Transit cases', 'Each purple case has a recessed handle between the two catches.'),
}
CHESTS = {
    'A1':'A blue lockbox sits at the far end of the twelve-metre bay.',
    'C7':'The teal chest has three shallow compartments with brass edges.',
    'D9':'The heavy charcoal lockbox carries the same shipping mark as the outer doors.',
    'H2':'Three open trays sit above the two dark latches.',
    'U3':'The plum enamel matches the tall doors at the other end of the bay.',
}


def bay(t, code, x, y, z, length):
    front = x-length/2
    back = x+length/2
    # Five sided shell, including the raised timber floor and the sill plate.
    t.solid(code+' sill',front-.52,y,z,z+.107,1.05,2.08)
    t.solid(code+' floor',x,y,z,z+.155,length,2.44)
    t.solid(code+' roof',x,y,z+2.47,z+2.62,length,2.44)
    for i in range(6 if length==12 else 3):
        t.solid(code+' ceiling light',front+1.25+1.84*i,y,z+2.36,z+2.47,.26,1.83)
    t.solid(code+' rear',back-.075,y,z,z+2.6,.15,2.44)
    for d in (-1,1):
        t.solid(code+' skin',x,y+d*1.17,z,z+2.6,length,.16)
        t.solid(code+' rack',x-.01,y+d*.79,z+.155,z+1.83,length-2.39,.66)
    t.solid(code+' lockbox',back-.564,y,z+.155,z+.967,.764,1.29)
    name, detail = RACKS[code]
    rack_x = front+(5.62 if code=='A1' else 1.7)
    t.inspect(code+' '+name.lower(),(rack_x,y-.45,z+1.1),detail,1.38)
    t.inspect(code+' lockbox',(back-.96,y,z+.89),CHESTS[code],1.69)
    if code=='A1':
        t.inspect('A1 freight cases',(front+1.7,y+.45,z+1.61),
                  'Pale lids and brass tags line the shelves above the reels.',1.46)


def routes(t):
    x = -19.5
    t.walk('Pier 07 to boarding',GANGWAY,(x,-21,PIER),(x,-15.5,PIER/2),(x,-10),(x,-7.3),(x,-5))
    t.walk('Aft ladder approach',(x,-7.3),(-17.48,-7.3),(-17.48,-5))
    # Share the approach between the open A1 leaves and the aft stair rail.
    aft_lane = [(-17.48,-5),(-17.74,-4.45),(-17.74,-2.25)]
    t.walk('A1 freight',*aft_lane,(-16.9,-2.25,.107),(-16.1,-2.25,.155),
           (-15.62,-2.25,.155),(-11,-2.25,.155),(-6.3,-2.25,.155))
    for stair, name in zip(STAIRS,['Aft','Forward']):
        t.walk(name+' stairs',(stair,2.85,HOLD),(stair,2,HOLD),(stair,-1,-1.6),
               (stair,-4),(stair,-5.35))
    t.walk('Hold through both chambers',(x,2.85,HOLD),(-6.87,2.67,HOLD),
           (.6,2.67,HOLD),(8.6,2.67,HOLD),(11.5,2.85,HOLD))
    t.walk('H2 cold bay',(-6.87,2.67,HOLD),(-7.36,3.5,HOLD),(-7.36,5.31,HOLD),
           (-6.32,5.31,HOLD+.107),(-5.45,5.31,HOLD+.155),(-4.92,5.31,HOLD+.155),
           (-1.65,5.31,HOLD+.155))
    t.walk('Ballast passage',(-16.85,2.71,HOLD),(-16.85,-4.1,HOLD),
           (.6,-4.1,HOLD),(8.8,-4.1,HOLD),(8.8,2.7,HOLD))
    t.walk('Roof crossing',(-15.96,-5,ROOF),(-5,-5,ROOF),(-4,-5,5.34),
           (-3,-5,ROOF),(.12,-5,ROOF),(7.96,-5,ROOF))
    t.walk('U3 upper bay',(.12,-5,ROOF),(.12,-3.62,ROOF),(.12,-2.25,ROOF),
           (1,-2.25,ROOF),(1.95,-2.25,5.307),(2.86,-2.25,5.355),(3.36,-2.25,5.355),
           (6.63,-2.25,5.355))
    t.walk('Forward ladder to C7',(9.48,-5),(11.5,-5.35),(12.24,-5.35),
           (13.28,-5.35,.107),(14.2,-5.35,.155),(14.68,-5.35,.155),(17.96,-5.35,.155))
    t.walk('D9 via forward crosswalk',(9.48,-5),(9.31,-3.5),(9.31,3.25),
           (12.1,3.25),(13.28,3.25,.107),(14.2,3.25,.155),(14.68,3.25,.155),
           (17.96,3.25,.155))
    t.walk('Bridge flight',(x,-7.3),(-22.28,-6.37),(-22.28,-5),
           (-22.28,-1.45,2.71),(-22.28,2.1,BRIDGE),(-22.28,3.2,BRIDGE),
           (-25.2,3.2,BRIDGE),(-28.38,2.77,BRIDGE))
    t.walk('Bridge lockers',(-28.38,2.77,BRIDGE),(-29,1,BRIDGE),
           (-29.45,-.73,BRIDGE),(-28.42,-2.87,BRIDGE),(-27.45,-2.87,BRIDGE))
    t.walk('Weather deck to bow',(x,-7.3),(0,-7.4),(14,-7.43),(20,-7.43),
           (28.5,-7.02),(28.5,-4.25),(28.5,0),(32.79,0))
    t.walk('Starboard passage',*aft_lane,(-17.74,.1),(-17.4,7.84),
           (0,7.84),(20,7.84),(28.5,7.02),(28.5,0),(32.79,0))
    t.walk('Stern moorings',(x,-7.3),(-22.5,-6.8),(-26,-7.46),(-33,-7.2),
           (-35.35,-5.6),(-35.35,5.6),(-33,7.2),(-26,7.46),(-24,9.4),
           (-21.2,9.4),(-17.4,7.84))
    t.view('Pier 07',GANGWAY,0,-9)
    t.view('Boarding',(-19.5,-9.16),86,-4)
    t.view('Aft ladder',(-19.7,-8.68),37,-24)
    t.view('Lower hold',(-16.85,2.8,HOLD),91,4)
    t.view('Roof crossing',(-10.7,-5.35,ROOF),89,7)
    t.view('C7', (10.06,-5.68),98,-7)
    t.view('Inside D9',(14.86,3.25,.155),90,9)
    t.view('Wheelhouse',(-28.65,4.94,BRIDGE),151,6)
    # Preserve the original eight indices. Look straight at the stacked rear
    # panels, then catch the same seams at each edge during a deck pan.
    t.view('Forward stack ends',(11.42,-3.93),-67,-10)
    t.view('Port cargo lane',(13,-7.4),23,-10)
    t.view('Starboard cargo lane',(13,7.84),158,-15)


def layout(containers):
    t = Tour()
    boarding(t)
    weather_deck(t)
    lower_hold(t)
    wheelhouse(t)
    roof(t)
    for code,x,y,z,length in containers:
        if code:
            bay(t,code,x,y,z,length)
        else:
            t.solid('Sealed cargo',x,y,z,z+(2.64 if z==2.6 else 2.6),length,2.48)
    routes(t)
    return dict(spawn=feet(*GANGWAY),yaw=0,boxes=t.boxes,inspections=t.inspections,
                links=t.links,views=t.views,walks=t.walks)

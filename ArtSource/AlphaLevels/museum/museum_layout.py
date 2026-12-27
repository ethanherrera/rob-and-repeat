"""Opening-night circulation. Plan coordinates are east, north in metres."""
from math import atan2, degrees, dist, radians, sin, cos


def vec(x, y, z):
    return dict(x=round(x, 5), y=round(y, 5), z=round(z, 5))


def feet(x, z):
    return vec(x, .03, z)


def ceilings(rooms, box):
    """Tile each surveyed roof with rectangles and the exact 45° corner cuts."""
    for room in rooms:
        poly, h = room['poly'], room['h']
        name = room['name']+' ceiling'
        edges = list(zip(poly, poly[1:]+poly[:1]))
        levels = sorted({z for x,z in poly})
        for low, high in zip(levels, levels[1:]):
            # The inner rectangle spans the common width of the two ends.
            sides = []
            for (x,z), (u,v) in edges:
                if min(z,v) <= low and max(z,v) >= high:
                    sides.append([x+(u-x)*(y-z)/(v-z) for y in (low,high)])
            assert len(sides) == 2, room
            left, right = sorted(sides, key=sum)
            a, b = max(left), min(right)
            box(name, (a+b)/2, (low+high)/2, b-a, high-low, .18, base=h)
        # One edge of a rotated box runs exactly along the bevel. Its inner
        # half overlaps the rectangle without leaving a step on the underside.
        for (x,z), (u,v) in edges:
            if x==u or z==v:
                continue
            assert abs(u-x) == abs(v-z)
            length = dist((x,z), (u,v))
            box(name, (x+u)/2-(v-z)/4, (z+v)/2+(u-x)/4, length,
                length/2, .18, -degrees(atan2(v-z,u-x)), base=h)


def collision(site):
    boxes = []

    def box(name, x, z, width, depth, height, yaw=0, base=0):
        boxes.append(dict(name=name, center=vec(x, base + height/2, z),
                          size=vec(width, height, depth), yaw=round(yaw, 5)))

    # A single continuous slab under both paving and tile avoids seams at thresholds.
    box('Quay floor', -.3, 1.65, 63.4, 41.4, .4, base=-.4)
    for z in (-18.97, 22.29):
        box('Sea wall', -.3, z, 63.4, .43, 2)
    for x in (-31.78, 31.17):
        box('Sea wall', x, 1.65, .43, 41.4, 2)

    heights = {room['id']: room['h'] for room in site['rooms']}
    for wall in site['walls']:
        a, b = wall['a'], wall['b']
        yaw = -degrees(atan2(b[1]-a[1], b[0]-a[0]))
        height = max(heights[key] for key in wall['rooms'])
        # Include skirting, brass rails and the 68.5 mm jamb return at open ends.
        width = .342 if len(wall['rooms']) == 1 else .292
        box(wall['kind'].title(), (a[0]+b[0])/2, (a[1]+b[1])/2,
            dist(a, b) + .137, width, height, yaw)

    def round_base(name, x, z, radius, height, count=2):
        # Intersecting solid bars describe an octagon, or a 24-sided rope boundary.
        # Each outer corner is on the stated radius. No walkable hollow centre.
        a = radians(45 / count)
        for i in range(count):
            box(name, x, z, 2*radius*cos(a), 2*radius*sin(a), height, i*90/count)
            box(name, x, z, 2*radius*sin(a), 2*radius*cos(a), height, i*90/count)

    top = dict(column=8, case=1.38, coral=2.12, plant=1.65, seat=.5, streetseat=.92,
               hire=1.04, ticket=1.04, books=1.04, shelves=2.67, coffee=1.04,
               table=.88, lockers=1.99, basin=1.04, wc=1.01, charts=1.04, workbell=1.04,
               specimen=1.04, prep=1.04, ruby=1.63, staff=1.04, cabinet=1.99,
               rack=1.77, switch=1.72, crate=1.36, tree=3.1, lamp=3)
    for f in site['props']:
        t, name, x, z, w, d = (f[k] for k in ('type', 'name', 'x', 'y', 'w', 'd'))
        if t in ('engine', 'wings'):
            round_base(name, x, z, w/2, .94, 6)
            box(name + ' plinth', x, z, 1.65, 1.65, 4)
            # The rope protects the bases. Match the broad upper silhouettes
            # separately so that the wings and the clock also stop overhead rays.
            if t == 'wings':
                box('Moth lower wings', x, z-.11, 4.18,.26,1.07, base=1.24)
                box('Moth wings', x, z-.02, 5.72,.52,1.38, base=2.31)
                box('Moth upper wings', x, z+.06, 6.72,.55,1.07, base=3.69)
                for side in (-1,1):
                    box('Moth wing tip', x+side*2.85, z+.12, 1.38,.53,.61,base=4.76)
            else:
                box('Clock orbits', x, z, 3.83,.46,2.76,base=1.76)
                box('Clock crown', x, z, 2.41,.37,.59,base=4.52)
        elif t == 'whale':
            # Fit the five-stepped elliptical base without blocking the end aisles.
            for length, depth in [(10.29, .67), (9.88, 1.31), (8.88, 1.82),
                                  (7.31, 2.18), (5.16, 2.44), (2.68, 2.52)]:
                box(name, x, z, length, depth, .54)
            box('Belljaw skull', x-3.07, z-.66, 2.11,1.32,2.11, -12,base=1.93)
            box('Belljaw ribs', x-.52, z+.09, 3.55,1.84,1.71, -12,base=2.04)
            box('Belljaw spine', x+2.42, z+.40, 2.03,.62,.68, 10,base=2.75)
            box('Belljaw tail', x+3.85, z+.08, 1.02,.45,2.69, 21,base=1.71)
        elif t == 'desk':
            # Two BackOffice sets. Keep both drawer columns approachable beside the chair.
            box('Writing desk', x+.264, z-.467, 1.69, .846, .8)
            box('Filing cabinet', x-.856, z-.568, .47, .724, 1.27)
            box('Swivel chair', x+.18, z+.34, .632, .644, 1.05)
        elif d == 0:
            radius = dict(tree=1.05, table=.67, column=.36).get(t, w/2)
            round_base(name, x, z, radius, top[t])
        else:
            box(name, x, z, w, d, top[t], -f['angle'])
    ceilings(site['rooms'], box)
    return boxes


CASES = [
    ('West meridian case', 'A pair of brass knobs sits below the empty velvet mount.'),
    ('East meridian case', 'The gilt uprights catch the light from the Eclipse Engine.'),
    ('Glasshouse threshold case', 'A narrow brass ledge runs around all four sides of the glass.'),
    ('Marine clock case', 'The little clocks on the wall rise above this carmine pedestal.'),
    ('Palm house case', 'Four corner posts hold a thin pane over the display.'),
    ('West orchid case', 'The two doors below the mount have matching pulls.'),
    ('East orchid case', 'A raised cream block supports the dark pad inside.'),
]

DRAWERS = {
    'hire': ('Wharf hire counter', 'Four drawers sit under a green felt worktop.'),
    'coffee': ('Café drawers', 'Two rows of drawers run beneath the espresso machine.'),
    'books': ('Museum shop counter', 'Six label holders line the drawers below the book display.'),
    'charts': ('Chart room drawers', 'The shallow drawers span the full width of the reading table.'),
    'workbell': ('Metals bench drawers', 'The felt is bare under the lamp. Each drawer has its own label.'),
    'specimen': ('Specimen drawers', 'Six blue drawers sit below the microscope and the enamel samples.'),
    'prep': ('Preparation drawers', 'The bench has a green cutting mat and two rows of flat drawers.'),
    'staff': ('Kitchen drawers', 'The brass label frames match the ones at the café counter.'),
    'basin': ('Washstand cabinet', 'Two wide drawers fit beneath the round basin.'),
}


def inspections(site, owners=None):
    points = []
    cases = iter(CASES)
    for f in site['props']:
        x, z, t = f['x'], f['y'], f['type']

        def point(dx, dz, y, label, detail, radius=1.55):
            assert 0 < len(label) < 34 and 0 < len(detail) < 88
            if owners is not None:
                owners.append(f)
            points.append(dict(label=label, detail=detail, at=vec(x+dx, y, z+dz), radius=radius))

        def front(depth, h, *args):
            angle = radians(f['angle'])
            point(depth*sin(angle), -depth*cos(angle), h, *args)

        if t == 'case':
            point(0, -.31, 1.15, *next(cases))
        elif t == 'coral':
            # Open frames have no pane. Aim at the brass lip of each plinth.
            dx, dz = (.52, 0) if x < -27 else (0, -.52 if z > 1 else .52)
            point(dx, dz, .94,
                  'Coral display', 'Four slender posts hold a brass cap over the branching coral.')
        elif t == 'ticket':
            point(-.85, -.28, 1.3, 'Ticket till',
                  'Two rows of cream and brass keys sit above the cash drawer.')
        elif t in DRAWERS:
            front(f['d']/2+.08, .75, *DRAWERS[t])
        elif t == 'lockers':
            point(.43, 0, 1.12, 'Cloakroom lockers',
                  'Each blue door has a brass pull and a white label near the top.')
        elif t == 'cabinet':
            point(-.38, 0, 1.12, 'Curator’s lockers',
                  'Four enamel doors face the desk. The pulls sit just off centre.')
        elif t == 'desk':
            title = 'Curator’s' if z < 14 else 'Registry'
            point(.83, -.03, .6, title + ' desk',
                  'Three drawers share a single column on the right of the desk.', 1.25)
            point(-.86, -.18, 1, title + ' filing cabinet',
                  'A narrow metal cabinet fits between the desk and the wall clock.', 1.2)
        elif t == 'rack':
            point(-.28, 0, 1.25, 'Registry key cabinet',
                  'Ten empty brass pegs stand out against the green fabric.')
        elif t == 'ruby':
            front(.58, 1.144, 'Collections travel case',
                  'Two brass bands run across the lid on either side of a velvet pad.')
        elif t == 'shelves':
            side = 1 if f['angle'] == 180 else -1
            point(0, side*.34, 1.53, 'Archive boxes',
                  'Two shelves of lidded boxes alternate with a row of pigment jars.', 1.35)
        elif t == 'crate':
            # Use the accessible face of the wall-backed consignments.
            inside = 1 if z < 14 else -1
            point(0, inside*.67, .91, 'Transit crate',
                  'Twin straps run across the lid. A green compass rose marks the centre.', 1.4)
    assert next(cases, None) is None
    return points


def layout(site):
    views = [
        ('South wharf', 0, -18, 0, -10),
        ('Eclipse Engine', 0, -3.36, 0, -10),
        ('The Belljaw', -20.25, -3.28, 34, -14),
        ('Vesper Moth', 19.65, -3.37, 3, -10),
        ('Conservation walk', -10.25, 11.32, 88, 0),
        ('Registry', 20.30, 15.88, -74, 7),
        ('Receiving', -29, 13.5, 90, -4),
        ('Loading bays', -22.94, 13.5, 90, 4),
        ('Receiving from Prints', -19.43, 7.14, -20, 3),
        ('Chart room', 9.44, 6.09, 47, 4),
        ('North Meridian', -1.5, 6.36, 63, 1),
        ('Collections latch', -7.48, 16.5, 90, 22),
        ('Shop aisle', 7.89, -7.14, 76, 8),
        ('Café aisle', -12.58, -6.66, 117, 11),
        ('Cloakroom and restroom', -12.17, -7, -90, 5),
        ('Print gallery', -7.9, 8, -90, 3),
        ('Collections', -7.6, 14.13, 29, 8),
        ('Preparation', -12.72, 14.12, -20, 4),
        ('Metals', -3.66, 13.88, 44, 5),
        ('Specimen lab', 10.28, 14.18, -46, 4),
        ('Staff kitchen', 12.25, 10.88, 18, 6),
        ('Office and registry', 12.18, 14.09, 90, 5),
        ('Curator', 17.74, 13.18, 131, 9),
        ('Small clocks', 8.26, -2.67, 17, 6),
        ('Orchid room', 19.5, -4.64, 180, 7),
        ('Coral chapel', -24.71, 1.52, -90, 6),
        ('Wind lobby', -2.88, -11.45, 88, 2),
        ('Ticket hall', -4.07, -8.04, 77, 6),
        ('Cloakroom', -17.53, -8.5, -90, 7),
        ('Restroom', -17.45, -6.34, -53, 9),
        ('Print doors', -8.74, 2.04, -42, -7),
        ('Chart drawers', 11.84, 6.35, -28, 6),
        ('Conservation from kitchen', 10.02, 11.49, -90, 0),
        ('Inner entrance', 0, -7, 180, -2),
    ]
    walks = [
        ('Wharf to Eclipse Engine', [site['start'], (0,-13), (0,-10), (0,-7), (0,-4), (0,-1)]),
        ('Soundings and coral', [(0,-1), (-4,-1), (-7,-1.2), (-9,-1.2), (-9,-1.6),
                                 (-21.75,-1.6), (-22,1.5), (-24,1.5), (-26.5,1.5)]),
        ('Print gallery to Receiving', [(-26.5,1.5), (-21.8,1.5), (-21,3.2),
                                        (-20.5,5), (-20.5,6.62), (-20.5,8.4),
                                        (-20.5,10), (-20.5,13.5), (-24,13.5), (-28,13.5)]),
        ('Small clocks to Glasshouse', [(0,-1), (4,-1.2), (7,-1.2), (9.5,-1.2),
                                        (9.5,2.5), (12,2.5), (15,2.5), (16,0),
                                        (19.5,-1), (19.5,-4), (19.5,-7.2)]),
        ('Meridian to Metals', [(0,-1), (-3.6,-1.2), (-4.8,-.4), (-4.8,5.6),
                               (-4.5,10), (-4.5,11.5), (-3.475,11.5), (-3.475,14.65),
                               (-.5,14.65), (-.5,15.3)]),
        ('Laboratories to Registry', [(-.5,15.3), (4,15.5), (8.7,15.5), (11,15.5),
                                      (13.3,15.5), (13.3,12), (16,12), (17,12),
                                      (17.34,12.95), (20.2,12.95), (20.2,14), (20.2,16.2)]),
    ]
    return dict(spawn=feet(*site['start']), yaw=0, boxes=collision(site), links=[],
                inspections=inspections(site),
                views=[dict(name=n, at=feet(x,z), yaw=yaw, pitch=pitch)
                       for n, x, z, yaw, pitch in views],
                walks=[dict(name=n, points=[feet(*p) for p in points]) for n, points in walks])

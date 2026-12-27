"""Kitefin Cay. Input coordinates are metres east, north and up in the Studio scene."""

from math import atan2, cos, degrees, hypot, sin

JETS = (('Sunfish', 36.8, 8.0), ('Skimmer', 39.32, 23.18))
DECK = 1.465
APRON = .02
STAIR_X = 3.097
STAIR_START = -3.755
STAIR_END = -1.608
GALLEY_SHIFT = .96
FREIGHT_SHIFT = .36
EAST_CHEST_Z = 26.05
WEST_CHEST = (32.15, 19.55)
CARGO_LANE = .44

# Authored floor footprints omit height. Keep the small step-ups in the scene.
FLOORS = [
    ('Island', -32.12, -17.2, 75.52, 35.74, APRON),
    ('Palm Drive', -31, -16.53, 75, -2.01, .07),
    ('Garden median', -22.6, -12.33, 66.6, -7.25, .137),
    ('Arrival curb', -25, -2.36, 12.89, 1.5, .095),
    ('Executive club', 1, 4, 15, 16, .04),
    ('Salt and Citrus', -28, 4, 1, 16, .05),
    ('Crew house', -28, 16, 1, 30, .05),
    ('Manta Works', 49, 16, 73, 30, .05),
    ('Pomelo Cargo', 54, -3, 73, 11, .05),
    ('Archive runner', 67.27, 6.15, 70.73, 10.74, .113),
    ('West shower', -27.72, 26.97, -25.10, 29.7, .22),
    ('East shower', -23.97, 26.97, -21.35, 29.7, .22),
]


def passages(layout):
    """Frame centres for both the plan and physical tests, plus three open bays."""
    north = [(25.9, 16), (39.41, 16), (59.1, 16)]
    east = []
    for a in layout['actions']:
        if a['kind'] != 'door' or len(a['parts']) != 2:
            continue
        size = a['parts'][0]['box']['size']
        lane = north if size['x'] > size['z'] else east
        lane.append((a['at']['x'], a['at']['z']))
    return north, east


# Only physical fixtures and scenery. Never use the raid's guest or gate blockers.
EXCLUDE = {'Guest', 'Mail clerk', 'Mechanic', 'Tide gate'}
CABIN_HEIGHT = {'Window seat': 1.21, 'Cabin prize': .97, 'Galley': .91,
                'Tulip table': .73, 'Sunfish divan': 1.19, 'Sunfish seat': 1.21,
                'Pearl chest': 1.02}
HEIGHT = {
    'Wing': 1.224, 'Sunfish fans': 2.95, 'Skimmer fans': 2.95,
    'Sunfish sill': 2.985, 'Cabin sill': 2.985, 'Carousel': .847, 'Round return': .757,
    'Console': .97, 'Palm tub': .65, 'Club chairs': 1.25, 'Departures': 3, 'Bench': 1.31,
    'Lockers': 2.1, 'Luggage dolly': 1.28, 'Tool chest': 1.285, 'Gear drawer': 1.29,
    'Royal palm': 3.6, 'Garden bed': .85, 'Porch post': 1.19, 'Hired car': 1.77,
    'Fountain': 2.98, 'Bell desk': 1.255, 'Planter': .67, 'Sorbet sofa': 1.37,
    'Stone table': .70, 'Salt café': 1.08, 'Meeting group': 1.29, 'Citrus credenza': 1.08,
    'Cot': .89, 'Crew kitchenette': 1.08, 'Wash partition': 2.82, 'Wash side': 2.53,
    'Crew sofa': 1.37, 'Turbine stand': 2.39, 'Tooling': 1.31, 'Parked cart': 2.1,
    'Freight tower': 2.09, 'Manta counter': 1.08, 'Quay totem': 2.45,
    'Hangar shuttle': 1.75, 'Blue drawer': 1.46, 'Sunbox': 1.48, 'Pulse bell': 3.25,
    'Quay bench': 1.36, 'Quay post': 2.41, 'Freight pickup': 2.85, 'Linen station': 1.94,
}


def vec(x, z, h):
    return dict(x=round(x, 5), y=round(h, 5), z=round(z, 5))


def feet(x, z, h=None):
    if h is None:
        h = max(top for _, x1, z1, x2, z2, top in FLOORS if x1 <= x <= x2 and z1 <= z <= z2)
    return vec(x, z, h + .03)


def collisions(footprints):
    boxes = []

    def box(name, x, z, w, d, top, bottom=0):
        assert w > 0 and d > 0 and top > bottom, name
        boxes.append(dict(name=name, center=vec(x, z, (top+bottom)/2), size=vec(w, d, top-bottom)))

    for name, x1, z1, x2, z2, h in FLOORS:
        box(name, (x1+x2)/2, (z1+z2)/2, x2-x1, z2-z1, h, -.28 if name == 'Island' else 0)
    for z in (-17.2, 35.73):
        box('Promenade kerb', 21.8, z, 107.92, .42, .658)
    for x in (-32.1, 75.5):
        box('Sea wall', x, 9.24, .41, 53.3, .51)

    # The 2D aircraft caps fill the whole tailplane. Refit these in 3D instead.
    replace = {'Sunfish nose', 'Sunfish tail deck', 'Sunfish tail', 'Skimmer nose',
               'Skimmer tail', 'Skimmer stabilizers', 'Sunfish rail', 'Boarding rail'}
    for prop in footprints:
        name = prop['name']
        if name in replace or name in EXCLUDE:
            continue
        x1, z1, x2, z2 = prop['box']
        x, z, w, d = (x1+x2)/2, (z1+z2)/2, x2-x1, z2-z1
        bottom = 0.
        if name == 'Wall':
            top = 3.42
            if x >= 30 and z >= 16 and x != 66.83:
                top = 5.8 if x <= 49 else 6.25
        elif name == 'Crate':
            bottom = 1.04 if prop['shade'] else .04
            top = bottom + 1
        elif name in CABIN_HEIGHT:
            bottom = DECK
            top = bottom + CABIN_HEIGHT[name]
            if name == 'Cabin prize':
                name = 'Skimmer strongbox'
        else:
            top = HEIGHT[name]
            if name == 'Pulse bell':
                name = 'Archive dial'
            elif name == 'Crew kitchenette':
                z += GALLEY_SHIFT
            elif name == 'Freight tower' and 58 < x < 61 and z > 9:
                x += FREIGHT_SHIFT
            elif name == 'Freight tower' and x > 62 and z < 8:
                z -= CARGO_LANE
            elif name == 'Parked cart' and abs(x-61.63) < .01:
                x -= 1
                z -= CARGO_LANE
            elif name == 'Gear drawer':
                x, z = WEST_CHEST
            elif name == 'Tool chest' and x > 47:
                z = EAST_CHEST_Z
            elif name == 'Wing':
                bottom = .99
            elif name.endswith(' fans'):
                bottom = 1.53
            elif name == 'Bell desk':
                d, z = 1.3, -.64
        box(name, x, z, w, d, top, bottom)

    box('Pipit tug', 18.96, 11.7, 2.42, 1.41, 2.15)
    box('Whistler baggage dolly', 16.574, 11.7, 1.94, 1.237, 1.26)
    for x in (-17.224, -11.774):
        box('Bell desk post', x, -1.557, .12, .135, 3.19)
    for x, z, w, side in [(8, 4, 3.238, False), (15, 9.881, 3.339, True),
                           (-7.324, 4, 3.337, False), (-21.105, 4, 3.337, False),
                           (66.315, -3, 3.877, False)]:
        for sign in (-1, 1):
            u = sign * (w/2+.12)
            if side:
                box('Porch jamb', x+.21, z+u, .42, .18, 2.92)
            else:
                box('Porch jamb', x+u, z-.21, .18, .42, 2.92)

    for name, x, z in JETS:
        box(name+' deck', x+.245, z, 8.77, 3.22, DECK)
        box(name+' rear bulkhead', x-4.025, z, .255, 2.7, 3.47, DECK)
        box(name+' forward bulkhead', x+4.455, z, .266, 2.7, 3.47, DECK)
        for start, end, width, bottom, top in (
                (4.52, 5.66, 3.14, .69, 3.58), (5.66, 6.56, 2.72, .86, 3.26),
                (6.56, 7.43, 2.04, 1.05, 2.89), (7.43, 7.96, 1.33, 1.28, 2.27),
                (7.96, 8.21, .6, 1.59, 1.99), (-5.61, -4.08, 2.82, .89, 3.55),
                (-6.47, -5.61, 1.86, 1.37, 3.44), (-6.95, -6.47, 1.41, 1.68, 3.36)):
            box(name+' fuselage', x+(start+end)/2, z, end-start, width, top, bottom)

        # A continuous 34 degree slope through the seven 206 mm treads. Pitch is
        # negative for a rise toward +Z. Offset the box from its support plane.
        sx = x + STAIR_X
        run = STAIR_END - STAIR_START
        rise = DECK - APRON
        theta = atan2(rise, run)
        half = .09
        boxes.append(dict(name=name+' boarding steps',
                          center=vec(sx, z+(STAIR_START+STAIR_END)/2+half*sin(theta),
                                     (DECK+APRON)/2-half*cos(theta)),
                          size=vec(1.59, hypot(run, rise), half*2), pitch=-degrees(theta)))
        for sign in (-1, 1):
            for i in range(3):
                box(name+' handrail', sx+sign*.797, z-3.29+i*.676, .129, .68, 1.45+i*.47)
    return boxes


def inspections():
    stops = []

    def add(label, x, z, h, detail, radius=1.6):
        assert len(label) < 34 and len(detail) < 88, label
        stops.append(dict(label=label, at=vec(x, z, h), detail=detail, radius=radius))

    add('Club duffle', 11.2, 13.04, 1.14, 'A compact holdall sits under the departures board.')
    add('Citrus ring case', -21.25, 14.68, 1.29, 'Two white bands wrap around the pink shell.')
    add('Reef satchel', 69.54, 22.44, 1.29, 'The green case has a paper tag tucked between its straps.')
    add('Crew linen cabinet', -20.53, 25.3, .93, 'Folded towels alternate between white and lagoon blue.')
    add('Salt café counter', -6.25, 14.49, .86, 'Wood slats run across the cabinet below the cream counter.')
    add('Crew galley', -23.74, 18.15+GALLEY_SHIFT, .94,
        'A wide worktop covers the green storage cabinet.')
    add('Baggage counter', 4.1, 26.485, .89, 'A stripe of wood runs below the cream counter lip.')
    add('Freight van', 68.26, -5.51, 1.14, 'Two red lamps mark the rear step of the Kitefin cargo box.')
    add('Sunfish pearl trunk', 34.138, 8, 2.08, 'A gold clasp sits just below the yellow rim of the plum trunk.', 1.8)
    add('Skimmer strongbox', 36.32, 23.18, 1.96, 'A mint prism sits in the centre of a pink lock plate.', 1.8)
    for name, x, z in JETS:
        add(name+' galley', x+3.05, z+.534, DECK+.64,
            'Three walnut doors fit under the sink opposite the steps.', 1.32)

    for label, x, z in [('Baggage hall', 3.43, 28.916), ('Pier side', 2.765, 22.18),
                        ('Crew west', -7.388, 28.974), ('Crew centre', -4.692, 28.974),
                        ('Crew east', -1.968, 28.974), ('Berth west', -17.88, 18.334),
                        ('Berth east', -10.414, 18.368), ('Manta', 71.89, 26.291)]:
        add(label+' lockers', x, z, 1.08, 'Four vented doors have yellow handles and blank nameplates.')

    for label, x, z in [
        ('Yellow case', 22.15, 24.26), ('Coral case', 18.7, 24.26),
        ('Lagoon case', 15.23, 24.26), ('Plum case', 12.17, 24.26),
        ('Amber case', 8.23, 22.5), ('Peach case', 10.64, 20.71),
        ('Navy case', 14, 20.71), ('Scarlet case', 17.6, 20.71),
        ('Teal case', 21.43, 20.71), ('Mulberry case', 24.31, 20.74),
        ('Cyan case', 25.74, 22.7)]:
        detail = ('A white diamond marks the yellow shell. The straps are black.'
                  if label == 'Yellow case' else
                  'A paper tag sits between two white straps on the hard shell.')
        add(label, x, z, 1.08, detail, 1.8)

    for i, (x, z) in enumerate([(16.57, 11.07), (9.23, 18.66), (11.55, 18.66),
                                (27.31, 26.28), (17.17, 5.04)], 1):
        add(f'Baggage dolly {i}', x, z, .92, 'A taped carton rests across four bags in the blue trailer.')

    for i, (x, z) in enumerate([(20.03, 18.86), (27.21, 28), (15.52, 18.67),
                               (13.59, 18.67), (32.185, 17.71), (46.89, 27.31), (31.57, 28.24),
                               (55.98, 9.16), (55.98, -.64), (59.99+FREIGHT_SHIFT, 9.16),
                               (59.99, -.64), (63.46, 8.92), (63.46, 6.76-CARGO_LANE)], 1):
        add(f'Citrus freight {i}', x, z, .95, 'Pale bands hold the slatted timber crate together.', 1.8)

    for i, (x, z) in enumerate([(WEST_CHEST[0], WEST_CHEST[1]-.52), (34.04, 28.64), (47.61, EAST_CHEST_Z),
                                (37.29, 28.605), *((x, 28.62) for x in
                                (51.632, 54.241, 56.851, 59.46, 65.014, 69.64, 72.141))], 1):
        add(f'Sorbet tool chest {i}', x, z, .85,
            'Five shallow drawers sit under the black work surface.', 1.55)

    for i, tag in enumerate(('Reef', 'Kelp', 'Foam')):
        z = 6.981 + i*1.497
        add(tag+' blue drawer', 67.45, z, .988, 'A long cream handle runs across the blue drawer.', 1.33)
        add(tag+' Sunbox', 70.64, z, 1.33, 'Two gold fittings sit inside a black circle on the lid.', 1.33)
    return stops


def layout(footprints):
    views, walks = [], []

    def view(name, x, z, yaw, pitch=0, h=None):
        views.append(dict(name=name, at=feet(x, z, h), yaw=yaw, pitch=pitch))

    def walk(name, *points):
        walks.append(dict(name=name, points=[feet(*p) for p in points]))

    start = (8, -4.4)
    view('Palm Drive', *start, 0, -6)
    view('Club', 6.53, 6.84, 38, 4)
    view('Baggage claim', 17.45, 25.81, 120, 11)
    view('Apron', 43.35, 2.296, -46, -3)
    view('Hangar', 33.43, 17.96, 61, -3)
    view('Manta Works', 51.42, 20.43, 63)
    view('Archive', 69, 5.18, 0, 8)
    view('Salt lounge', -12.96, 12.76, 119, 7)
    for name, x, z in JETS:
        view(name+' cabin', x+3.29, z-.06, -90, 6, DECK)

    view('Crew entry', -11.45, 14.48, 0, 4)
    view('Pier passage', -24.25, 21.14, -18, 5)
    view('Pier lockers', 4.39, 19.53, -49, 6)
    view('Freight entrance', 66.315, -6.86, 0, 3)
    view('Freight exit', 58.17, 14.48, 180, 4)

    walk('Arrivals to club duffle', start, (8, 2), (8, 5.5), (8, 9.8), (11.2, 11.95))
    walk('Club to carousel', (8, 9.8), (6.15, 12.6), (6.15, 17.2), (6.15, 22.5), (7.23, 22.5))
    walk('Marigold case to hangar', (22.15, 25.42), (26.76, 25.42),
         (26.76, 18.45), (29, 18.45), (33.5, 18.45))
    walk('Across the apron', (8, 9.8), (14, 9.8), (21.9, 9.8), (25, 9.8),
         (25, .46), (30, .46), (39.897, .46), (39.897, 3.6))
    walk('Hangar to Manta Works', (42.417, 18.78), (46.22, 18.78), (50.27, 18.78),
         (50.27, 20.88), (57.55, 20.88), (57.55, 27.48))
    walk('Hangar tail service', (30.83, 18.45), (30.83, 21.95), (31.2, 24),
         (31.2, 27), (33.4, 27.5))
    walk('Hangar nose service', (48.22, 18.78), (48.22, 22.1), (48.22, 24.37),
         (46.74, 24.97), (46.5, 26.26), (41.5, 26.26))
    walk('Quay to freight aisle', (58.17, 14), (58.17, 11.4), (58.17, 9.76),
         (58.17, 7.43), (58.17, 4))
    walk('Freight to archive', (66.315, -6.62), (66.315, -.4), (66.315, 4.1),
         (69, 4.1), (69, 6.99), (69, 9.71))
    walk('Pomelo cargo entrance', (50.45, 4), (56, 4), (60.15, 4), (66.315, 4))
    walk('Salt and Citrus', (6.15, 13), (2.96, 13), (-2.5, 13), (-10.36, 13.11),
         (-12.96, 12.76), (-13.36, 10.17), (-16.52, 10.17), (-17.8, 13.5), (-21.25, 13.5))
    walk('Crew house to pier', (-10.36, 13.11), (-11.45, 14), (-11.45, 19),
         (-11.45, 23.103), (-16.25, 23.103), (-23.75, 23.103), (-30, 23.103))
    walk('Kitchen to showers', (-25.25, 13.65), (-25.25, 20),
         (-24.54, 22.7), (-24.54, 26.48), (-24.54, 28))
    walk('Bunks to promenade', (-16.06, 24), (-16.06, 31.5))
    walk('Cargo office', (66.315, -5.6), (66.315, 3.95), (63.25, 3.95))
    for name, x, z in JETS:
        sx = x+STAIR_X
        walk(name+' boarding', (sx, z-4.4), (sx, z+STAIR_START, APRON),
             (sx, z+STAIR_END, DECK), (sx, z, DECK),
             (x+.12, z, DECK), (x-2.11, z, DECK))
    return dict(spawn=feet(*start), yaw=0, boxes=collisions(footprints), links=[],
                inspections=inspections(), views=views, walks=walks)

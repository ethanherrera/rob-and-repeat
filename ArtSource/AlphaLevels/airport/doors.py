"""Airport thresholds and physical overheads. Dimensions follow the approved wall spans."""
from math import pi

from cay import DECK, JETS
from fittings import (BLUE, CREAM, GLASS, INK, LAGOON, NIGHT, PEARL, PINE, RED, STEEL,
                      SUN, Shape, frame)


# Position of the wall, ends of the wall returns, material, optional offset seam.
# The three wide cargo and maintenance bays stay open under their folded shutters.
HORIZONTAL = [
    ('Citrus entrance', 4, -22.66, -19.55, RED),
    ('Lounge entrance', 4, -8.88, -5.77, LAGOON),
    ('Terminal entrance', 4, 6.5, 9.5, LAGOON),
    ('Kitchen door', 16, -24.54, -22.42, PINE, -23.95),
    ('Crew door', 16, -11.62, -9.17, PINE),
    ('Baggage hall door', 16, 4.6, 7.7, LAGOON),
    ('Washroom door', 25.391, -25.5, -23, PINE),
    ('Changing room door', 24.98, -4.88, -2.78, PINE),
    ('Crew exit', 30, -17.58, -14.47, PINE),
    ('Baggage hall exit', 30, 5.22, 7.59, BLUE),
    ('Quay door', 30, 60.26, 63.74, BLUE),
    ('Freight exit', 11, 57.715, 61.48, PINE, 58.56),
    ('Freight entrance', -3, 64.45, 68.18, BLUE),
    ('Archive door', 5.948, 67.579, 70.421, BLUE),
]
VERTICAL = [
    ('Terrace door', -28, 8.169, 11.1, LAGOON),
    ('Pier door', -28, 24.04, 26.39, PINE),
    ('Kitchen passage', -19.012, 21.92, 24.286, PINE),
    ('Lounge door', -14.6, 8.7, 11.64, RED),
    ('Locker room door', -9.292, 21.92, 24.286, PINE),
    ('Club door', 1, 11.99, 14.09, LAGOON),
    ('Staff door', 1, 18.09, 20.65, PINE),
    ('Apron door', 15, 8.3, 11.45, LAGOON),
    ('Hangar door', 30, 17.25, 20.82, RED, 18.47),
    ('Workshop door', 49, 17.3, 20.2, BLUE, 18.56),
    ('Loading door', 54, 1.647, 6.521, PINE),
    ('Office door', 65, 2.6, 5.3, PINE),
    ('Service door', 66.83, 19.526, 22.02, BLUE),
    ('Side exit', 73, 2.74, 5.77, PINE),
    ('Workshop exit', 73, 20.16, 22.89, BLUE),
]


def pocket(kit, n, side, label, line, left, right, trim, seam=None):
    middle = (left+right)/2
    seam = middle if seam is None else seam
    t = frame(line, seam, 0, pi/2) if side else frame(seam, line)
    top, bottom = 2.535, .047
    header = 3.37
    if (line == 73 and left > 16) or (line == 30 and left > 60):
        header = 6.2
    elif line in (30, 49) and side:
        header = 5.75
    gap = right-left-.214
    jamb = Shape()
    jamb.box(middle-seam, 0, (header+top)/2, gap, .187, header-top, PEARL)
    jamb.box(middle-seam, 0, header-.43, gap, .24, .43, trim)
    jamb.box(middle-seam, 0, top+.076, gap+.127, .273, .156, INK)
    jamb.box(middle-seam, 0, top+.142, gap+.112, .278, .046, trim)
    kit.solid('Door header', t, (middle-seam, 0, (header+top)/2), (gap, .25, header-top))
    action = kit.action(label, 'door', t, (0, 0, 1.09), radius=2.25)
    public = trim == LAGOON or n in (1, 16, 18)
    for s, edge in ((-1, left), (1, right)):
        width = abs(edge-seam)-.154
        x = s*(width/2+.001)
        h = top-bottom
        jamb.box(s*(width+.024), 0, top/2, .065, .241, top, INK)
        leaf = Shape()
        # Recess the glazing between stiles. Flush pulls on the two faces
        # stay inside the wall thickness for the whole pocket travel.
        for sign in (-1, 1):
            leaf.box(x+sign*(width/2-.039), 0, h/2+bottom, .078, .085, h, INK)
        if s < 0:
            leaf.box(0, 0, h/2+bottom, .009, .061, h-.012, NIGHT)
        inside = width-.156
        sill = .365 if public else 1.28
        head = 2.388 if public else 1.931
        leaf.box(x, 0, (sill+bottom)/2, inside, .068, sill-bottom, trim)
        leaf.box(x, 0, (top+head)/2, inside, .068, top-head, trim)
        leaf.box(x, 0, (sill+head)/2, inside, .019, head-sill,
                 STEEL if label in ('Washroom door', 'Changing room door') else GLASS)
        leaf.box(x, 0, .158, inside-.016, .074, .147, STEEL)
        if public:
            leaf.box(x, 0, 1.062, inside, .037, .082, trim)
            leaf.box(x, 0, 1.135, inside, .035, .024, CREAM)
        else:
            for z in (sill, head):
                leaf.box(x, 0, z, inside, .078, .061, INK)
        for sign in (-1, 1):
            leaf.box(.12*s, .045*sign, 1.086, .088, .033, .362, INK)
            leaf.box(.12*s, .068*sign, 1.086, .038, .028, .282, CREAM if public else SUN)
        kit.part(action, f'Gate{n}{"A" if s<0 else "B"}', leaf, t,
                 slide=(s*(width+.045), 0, 0), box=((x, 0, bottom+h/2), (width+.002, .089, h)))
    jamb.build(label+' frame', t)


def aircraft_door(kit, name, x, y):
    t = frame(x+3.091, y, 0)
    trim = RED if name == 'Sunfish' else LAGOON
    hatch = Shape()
    # A plug door following the original cabin cross section. The outer skin
    # parks over the adjacent hull, leaving the landing as wide as the stairs.
    profile = [(-1.714, DECK+.021), (-1.714, 2.237), (-1.714, 2.571),
               (-1.714, 2.854), (-1.504, 3.155), (-1.057, 3.407)]
    for i, ((a, z), (b, h)) in enumerate(zip(profile, profile[1:])):
        hatch.add([(u, v+d, k) for v, k in ((a, z), (b, h))
                   for u, d in ((-.854, -.041), (.854, -.041), (.854, .041), (-.854, .041))],
                  [(0, 3, 2, 1), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5),
                   (2, 3, 7, 6), (3, 0, 4, 7)], trim if i == 1 else PEARL)
    hatch.box(0, -1.714, 2.065, 1.707, .089, .055, SUN)
    for s in (-1, 1):
        hatch.box(.458, -1.714+s*.044, 2.393, .313, .013, .143, INK)
        hatch.box(.458, -1.714+s*.056, 2.393, .232, .017, .052, SUN)
    action = kit.action(name+' cabin door', 'door', t, (.458, -1.714, 2.393), radius=2.35)
    kit.part(action, name+'Hatch', hatch, t, slide=(-1.805, 0, 0),
             box=((0, -1.686, 2.446), (1.708, .146, 1.921)))


def thresholds(kit):
    for i, spec in enumerate(HORIZONTAL, 1):
        pocket(kit, i, False, *spec)
    for i, spec in enumerate(VERTICAL, len(HORIZONTAL)+1):
        pocket(kit, i, True, *spec)
    for name, x, y in JETS:
        aircraft_door(kit, name, x, y)

"""West landing and island boundary. All coordinates are Unity metres, Y up."""
from math import atan2, cos, degrees, hypot, sin

# Cross sections through the existing board ends and the edge of the stone shelf.
# The shelf ends in the 17 mm joint between boards 10 and 11. Keep all 14 boards.
AXIS = 24.688
HALF_WIDTH = 3.115/2
HALF_OPENING = 1.35
WALL = -32.1
TIP = -36.3505
BREAK = -35.335
LAND = -32.7835
PLANES = ((TIP, -.242, BREAK, .006), (BREAK, .006, LAND, .083))
PROMENADE = ('Pier approach', LAND-.04, AXIS-HALF_WIDTH, -30.57, AXIS+HALF_WIDTH, .0365)
GUARD_TOP = 9.0  # Above the nearby roofs plus a full 1.2 m jump.
GUARD_BASE = -1.5


def height(x):
    for x0, h0, x1, h1 in PLANES:
        if x0-.00001 <= x <= x1+.00001:
            return h0+(x-x0)*(h1-h0)/(x1-x0)
    raise ValueError(f'Outside the cedar deck at {x}')


def fit_mesh(scene):
    """Cut the white return at the dock only. Keep the source blend untouched."""
    from fittings import PEARL, separate

    rim = scene.objects['Rim promenade']
    old = len(rim.data.polygons)
    shape = separate(rim, lambda x, y, z: (x, y, z) != (WALL, 9.5, .256))
    assert len(shape.faces) == old-6
    for z0, z1 in ((-17.1215, AXIS-HALF_OPENING), (AXIS+HALF_OPENING, 36.1215)):
        shape.box(WALL, (z0+z1)/2, .256, .41, z1-z0, .494, PEARL)
    rim.data = shape.mesh(rim.name)

    # Follow the two planes with the original planks, preserving their colours,
    # thicknesses, seams, six mooring lights and the existing supports underneath.
    landing = scene.objects['Landing • cedar boards']
    mesh = landing.data
    for i in range(14):
        plank = mesh.vertices[8*i:8*i+8]
        assert len(plank) == 8 and abs(max(v.co.z for v in plank)-(.083-.025*i)) < .0001
        for v in plank:
            x = (landing.matrix_world @ v.co).x
            assert abs(x-(LAND-.256*i-.1195)) < .12
            v.co.z = height(x) - (.166 if v.co.z < -.025*i else 0)
    mesh.update()


def boundaries(box, boxes, vec):
    """Keep the four island sides closed except for the guarded dock entrance."""
    def guard(name, x0, z0, x1, z1):
        box(name, (x0+x1)/2, (z0+z1)/2, x1-x0, z1-z0, GUARD_TOP, GUARD_BASE)

    for z in (-17.2, 35.73):
        guard('Promenade kerb', -32.16, z-.21, 75.76, z+.21)
    guard('Sea wall', 75.295, -17.41, 75.705, 35.89)
    for z0, z1 in ((-17.41, AXIS-HALF_OPENING), (AXIS+HALF_OPENING, 35.89)):
        guard('Sea wall', WALL-.205, z0, WALL+.205, z1)

    # The last pair of rails overlaps the wall returns at the land joint.
    # Inner edges cover the lamp caps without intruding into the turning area.
    for side in (-1, 1):
        edge = AXIS+side*HALF_WIDTH
        for x0, x1, clear in ((TIP-.15, LAND, 1.265), (LAND-.01, WALL, HALF_OPENING)):
            inner = AXIS+side*clear
            guard('Pier side', x0, min(inner, edge), x1, max(inner, edge))
    guard('Pier end', TIP-.15, AXIS-HALF_WIDTH, TIP, AXIS+HALF_WIDTH)

    # Roll about Unity Z. Offset the centres by half the slab thickness
    # along the downward normal so the TOP surfaces meet at the joint.
    for x0, h0, x1, h1 in PLANES:
        run, rise = x1-x0, h1-h0
        angle = atan2(rise, run)
        half = .083
        boxes.append(dict(name='Cedar pier', roll=degrees(angle),
                          center=vec((x0+x1)/2+half*sin(angle), AXIS,
                                     (h0+h1)/2-half*cos(angle)),
                          size=vec(hypot(run, rise), HALF_WIDTH*2, half*2)))


def routes(view, walk):
    view('Cedar pier', -31.27, AXIS, -90, 15)
    route = [(-30, AXIS), (-31.45, AXIS), (WALL, AXIS),
             *((x, AXIS, height(x)) for x in (-33, -34.5, BREAK, -35.85))]
    walk('Pier to mooring', *route)
    walk('Pier return', *reversed(route))
    # The crew passage lands south of the ramp. Turn on solid pavement and
    # take a different lane back to the same door without a link or a jump.
    walk('Pier door to dock', (-26.85, 23.103), (-29.65, 23.103), (-31.2, AXIS-.6),
         (-32.5, AXIS-.64), (-35.84, AXIS-.64, height(-35.84)),
         (-35.84, AXIS+.64, height(-35.84)), (-32.48, AXIS+.64),
         (-31.22, AXIS+.64), (-29.65, 23.103), (-26.85, 23.103))

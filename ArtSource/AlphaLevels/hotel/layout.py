"""The Maravelle. All plan dimensions use Studio metres (east, north, elevation)."""
from math import atan2, cos, degrees, hypot, sin

HEIGHT = 3.6
STOPS = ("Lobby", "Guest rooms", "Penthouse", "Pool terrace")
LIFT = (-4.5, 13.98)
CAR = .09
BAR = (11.362, 10.21)  # clear of the stair pier even with the cabinet open
KEY_HEIGHT = 1.29
LEFT, RIGHT = 8.212, 9.788
START, TURN = 11.82, 14.8


def controls(level):
    """Three destinations on the glass car's rear rail, left to right."""
    targets = [n for n in range(len(STOPS)) if n != level]
    return zip((-.84, 0, .84), targets)


def vec(east, north, up):
    return dict(x=round(east, 5), y=round(up, 5), z=round(north, 5))


def feet(floor, x, y, rise=0):
    return vec(x, y, floor * HEIGHT + rise + .03)


def layout(floors):
    boxes, links, inspections, views, walks = [], [], [], [], []

    def box(name, x, y, bottom, w, d, h, pitch=0, yaw=0):
        boxes.append(dict(name=name, center=vec(x, y, bottom + h/2),
                          size=vec(w, d, h), pitch=round(pitch, 6), yaw=yaw))

    def slab(name, left, right, near, far, surface, thickness=.25):
        box(name, (left+right)/2, (near+far)/2, surface-thickness,
            right-left, far-near, thickness)

    def ramp(name, x, front, rear):
        # Offset along local down so the TOP face joins the flat landings exactly.
        pitch = atan2(front-rear, TURN-START)
        half = .08
        box(name, x, (START+TURN)/2 - half*sin(pitch),
            (front+rear)/2 - half*cos(pitch) - half, 1.58,
            hypot(TURN-START, rear-front), 2*half, degrees(pitch))

    def inspect(floor, label, x, y, height, detail, radius=1.85):
        assert len(label) < 34 and len(detail) < 88, label
        inspections.append(dict(label=label, at=vec(x, y, floor*HEIGHT+height),
                                detail=detail, radius=radius))

    def view(name, level, x, y, yaw, pitch=0, rise=0):
        views.append(dict(name=name, at=feet(level, x, y, rise), yaw=yaw, pitch=pitch))

    def walk(name, level, *points):
        walks.append(dict(name=name, points=[feet(level, *p) for p in points]))

    # The whole pier is available. Keep both entry rugs, the crosswalk and both
    # side promenades connected without a hidden step at the hotel threshold.
    slab("Waterfront quay", -15.8, 15.8, -8.53, 17.99, -.14)
    slab("Valet walk", -12.13, 12.13, -3.38, .03, 0)
    for x in (-15.7, 15.7):
        box("Promenade rail", x, 4.7, -.24, .2, 26.6, 2.7)
    for y in (-8.47, 17.86):
        box("Quay edge", 0, y, -.24, 31.45, .22, 2.7)
    for x in (-13.345, 13.264):
        box("Promenade lamp", x, -3.261, -.15, .32, .32, 3.6)
    for x, y in [(13.427,.642), (13.593,7.641), (13.506,14.838),
                 (-13.685,9.089), (-13.679,.234)]:
        box("Promenade palm", x, y, -.15, .68, .68, 5.46)
    for side in (-1, 1):
        box("Waterfront facade", 12.29*side, 8, -.15, .81, 16.2, 3.6)
        for y in (.039, 15.998):
            box("Corner pier", 12.059*side, y, -.15, .85, 1.05, 3.6)
    box("Rear seawall", 0, 16.15, -.15, 24.6, .28, 3.64)
    box("Valet canopy", 0, -1.45, 2.54, 5.82, 3.14, .46)
    # Awnings, balcony undersides and fascia over the public pavement.
    for x, w in ((-7.536,8.6), (4.585,2.69), (9.136,3.332)):
        box("Striped awning", x, -.632, 2.5315, w, .966, .073, pitch=-17.876)
        box("Awning valance", x, -1.074, 2.242, w, .075, .234)
    for x, w in ((-8.746,6.181), (-2.516,5.941), (3.516,5.906), (9.209,5.117)):
        box("Balcony soffit", x, -.596, 3.225, w, 1.43, .37)
    for x in (-11.731,11.73):
        box("Facade fin", x, -.325, -.07, .365, .56, 11.524)
    for x, w in ((-4.5,8.396), (9,3.798)):
        box("Roof canopy", x, 13.827, 14.213, w, 4.58, .517)
    box("Luggage trolley", -3.821, 8.592, 0, 1.49, .78, 2.07, yaw=9.167)
    box("Housekeeping cart", 8.355, 9.786, 0, 1.54, .72, 1.64, yaw=15.699)

    for board in floors:
        level, code = board["id"], board["code"]
        z = level * HEIGHT
        # The Studio plan records the two travel cores as single blockers.
        # Replace these with the physical outlines, walkable treads and cabs.
        for name, x, y, w, d, h, *_ in board["solids"]:
            if name in ("Glass lift", "Service stairs"):
                continue
            # Extend perimeter guards vertically so jumping from deck chairs
            # cannot put the visitor outside the parapet or onto the water.
            if name in ("Pool", "Pool railing"):
                h = 3.6
            # Three cabinets now face into their rooms. Mirror their asymmetric
            # footprints too, including the projecting hardware.
            if name.startswith("Dressing mirror") and abs(x)>10:
                x += -.01 if x > 0 else .01
            if level==3 and name.startswith("Butler"):
                x, y = BAR[0]-.02725, BAR[1]
            if name.startswith("Fluted light column"):
                w = d = .56  # the wide capital is overhead
            box(code+" "+name, x, y, z, w, d, h)
        for door in board["doors"]:
            w, d = (.28,1.61) if door["vertical"] else (1.61,.28)
            box(code+" "+door["name"]+" transom",door["x"],door["y"],z+2.42,w,d,1.11)
            for side in (-1, 1):
                a = .798 * side
                dx, dy, w, d = (0,a,.32,.065) if door["vertical"] else (a,0,.065,.32)
                box(code+" "+door["name"]+" jamb",door["x"]+dx,door["y"]+dy,z,w,d,2.54)

        # Split the plate around the return flight so it has full headroom.
        # The underside of each 311 mm structural plate forms the ceiling of
        # the floor below. Leave the stair penetration open up to its guard.
        slab(code+" floor", -12.27, 12.27, -.27, START, z, .311)
        slab(code+" west wing", -12.27, 7.43, START, 16.27, z, .311)
        slab(code+" east wing", 10.57, 12.27, START, 16.27, z, .311)
        slab(code+" rear sill", 7.43, 10.57, 15.73, 16.27, z, .311)
        if level < 3:
            for x in (-4.61, 1.352, 9.046):
                box(code+" chandelier", x, 9.997, z+2.97, 1.41, 1.41, .37)
            for x in (-11.83,11.83):
                for y in (2,6,10,14):
                    box(code+" pilaster", x, y, z+.319, .092, 3.52, 2.89)
        if level < 3:
            ramp(code+" first flight", LEFT, z, z+1.8)
            ramp(code+" return flight", RIGHT, z+3.6, z+1.8)
            slab(code+" half landing", 7.4, 10.6, TURN, 15.77, z+1.8, .2)
        box(code+" stair back", 9, 15.826, z, 3.238, .055, 3.5)
        box(code+" stair divider", 9, 13.303, z-.1, .22, 2.79, 3.7)
        box(code+" landing rail", 9, 15.704, z, 3.22, .14, 3.6)
        if level == 0:
            box("Under stair rail", RIGHT, 11.972, 0, 1.56, .12, 2.35)
        if level == 3:
            box("Roof stair guard", LEFT, 11.87, z, 1.56, .17, 2.35)
            for x in (-7.36, -1.692, 7.358, 10.718):
                box("Roof pier", x, 13.527, z, .27, 4.77, 3.6)
            for y in (2.222, 5.533):
                box("Parasol canopy", 6.979, y, z+1.953, 2.48, 2.48, .44)
            for y in (2.658, 6.253):
                box("Swim ladder", 2.465, y, z, .357, .752, .925)

        x, y = LIFT
        slab(code+" cab floor", x-1.53, x+1.53, y-1.27, y+1.18, z+CAR, CAR)
        box(code+" cab canopy", x, y, z+2.56, 3, 2.31, .18)
        box(code+" lift lintel", x, y-1.27, z+2.55, 3.3, .34, 1.04)
        box(code+" cab back", x, y+1.19, z, 3.5, .33, 3.6)
        for side in (-1, 1):
            box(code+" cab wall", x+1.554*side, y, z, .334, 2.5, 3.6)
            box(code+" lift jamb", x+1.326*side, y-1.285, z, .92, .432, 3.6)
        for offset, target in controls(level):
            links.append(dict(label="Lift to "+STOPS[target], radius=2.02,
                              at=vec(x+offset, y+.928, z+KEY_HEIGHT),
                              to=feet(target, x, y, CAR), yaw=180))

    inspect(0, "Luggage trolley", -3.591, 8.294, .764,
            "Three buckled cases ride on red felt. A tag hangs from the green one.")
    inspect(0, "Reception desk", -9.151, 7.078, 1.114,
            "The brass bell sits between the register and a pair of terminals.")
    inspect(0, "Lost property console", -4.52, 1.714, .982,
            "The polished ledge beside the orchids is bare.")
    inspect(0, "Porter’s trunk", -10.584, 12.209, .51,
            "Leather straps run around the body and over the brass rim.")
    inspect(0, "Coat check trunk", 2.27, 11.872, .49,
            "A pair of brass clasps holds down the padded lid.")
    inspect(0, "Housekeeping cart", 8.171, 9.515, .944,
            "Folded linen fills both sides of the cart.")
    inspect(0, "Key pigeonholes", -8.021, 10.165, 1.558,
            "Small brass hooks line the slots behind reception.")
    inspect(1, "Palm 101 trunk", -10.968, 3.443, .56,
            "The trunk sits on its own between the bathing alcove and the bed.")
    inspect(1, "Hibiscus 102 trunk", -2.649, 4.34, .55,
            "Two beds share one trunk. Its straps are still fastened.")
    inspect(1, "Blue 103 trunk", 5.509, 3.642, .557,
            "The brass latches face the reading nook across the room.")
    inspect(1, "Laundry drum", 8.801, 1.599, .586,
            "The glass porthole is sealed. The drum has stopped turning.")
    inspect(2, "Penthouse safe", 1.311, 1.635, .79,
            "A steel door sits flush in its frame. The handle rests beside the keyhole.")
    inspect(2, "Library trunk", -5.046, 6.515, .54,
            "The lid has a wine-red inset and a pair of catches.")
    inspect(2, "Pantry cabinet", 10.879, 6.544, .872,
            "Two narrow handles meet below a row of stemmed glasses.")
    inspect(2, "Writing desk", 3.015, 6.602, .898,
            "A shallow drawer runs beneath the writing surface.")
    inspect(3, "Cabana trunk", 2.99, 11.746, .55,
            "The brass rim catches the light from the pool.")
    inspect(3, "Towel press", -10.446, 14.587, 1.12,
            "Fresh towels fill the open shelves at the quiet end of the terrace.")
    inspect(3, "Pool bar cabinet", BAR[0]-.409, BAR[1], .9,
            "The wooden doors sit just below the stone counter.")

    # Every lamp stands on a matching two-drawer chest with the pulls on +Z.
    for board in floors[1:3]:
        for name, x, y, w, d, *_ in board["solids"]:
            if not name.startswith("Porcelain bedside lamp"):
                continue
            if board["id"] == 2:
                room, split = "Penthouse", -1.204
            elif x < -5.616:
                room, split = "Palm 101", -9.116
            elif x < .497:
                room, split = "Hibiscus 102", None
            else:
                room, split = "Blue 103", 3.186
            side = "" if split is None else (" west" if x < split else " east")
            inspect(board["id"], room+side+" nightstand", x, y+d/2+.015, .52,
                    "Two shallow drawers share a stone top beneath the lamp.", 1.62)

    view("Waterfront", 0, .05, -7.74, 0, -21, -.14)
    view("Grand lobby", 0, .35, 1.236, -25, 3)
    view("Glass lift", 0, -6.24, 8.72, 21, 0)
    view("Lift controls", 1, -4.5, 13.44, 0, 10, CAR)
    view("Service stair", 1, 9.32, 8.34, -4, -6)
    view("Guest gallery", 1, 3.196, 10.813, -116, 4)
    view("Palm 101", 1, -7.489, 5.76, -154, 7)
    view("Penthouse", 2, 1.127, 5.077, -164, 11)
    view("Strongbox", 2, 1.58, 2.843, -170, 28)
    view("Rooftop pool", 3, 8.821, 8.222, -108, 6)
    walk("Crosswalk to luggage", 0, (0,-7.42,-.14), (0,-3.62,-.14),
         (0,-2.96), (0,1.24), (0,6.32), (-3.62,7.43))
    walk("Luggage to lift", 0, (-3.62,7.43), (-5.36,7.43), (-5.36,10.86),
         (-4.5,11.66), (-4.5,13.98,CAR))
    walk("Service entrance", 0, (9.14,-2.57), (9.14,3.4), (9.76,7.5), (9.76,10.92))
    walk("Crossing to side door", 0, (0,-7.42,-.14), (0,-5.34,-.14),
         (9.14,-5.34,-.14), (9.14,-3.75,-.14), (9.14,-2.57))
    walk("Promenade circuit", 0, (9.14,-5.34,-.14), (14.8,-5.34,-.14),
         (14.8,17.02,-.14), (-14.81,17.02,-.14), (-14.81,-5.34,-.14), (0,-5.34,-.14))
    walk("Reception to porter", 0, (-9.15,6.31), (-5.36,6.31), (-5.36,10.91),
         (-6.1,11.31), (-9.34,11.31), (-9.34,12.6))
    for floor, name in enumerate(STOPS[:-1]):
        walk(name+" stairs", floor, (RIGHT,10.9), (LEFT,11), (LEFT,START), (LEFT,TURN,1.8),
             (LEFT,15.18,1.8), (RIGHT,15.18,1.8), (RIGHT,TURN,1.8),
             (RIGHT,START,3.6), (RIGHT,10.9,3.6))
    walk("Guest lift to Palm 101", 1, (*LIFT,CAR), (-4.5,9.75), (-7.722,9.75),
         (-7.722,5.28), (-7.722,4.094), (-9.89,4.094))
    walk("Adjoining suites", 1, (-9.89,4.094), (-5.616,4.094), (-4.5,4.63), (-2.65,5.13))
    walk("Palm bedside", 1, (-9.89,4.094), (-10.54,3.92), (-10.54,2.27))
    walk("Hibiscus bedside", 1, (-2.65,5.13), (-4.26,5.13), (-4.26,3.177),
         (-2.56,3.177), (-2.56,2.2))
    walk("Guest landing to Blue 103", 1, (RIGHT,10.9), (RIGHT,9.67),
         (4.688,9.67), (4.688,6.94), (4.688,3.76))
    walk("Laundry", 1, (RIGHT,10.9), (9.117,9.01), (9.117,6.21), (8.8,2.71))
    walk("Penthouse lift to safe", 2, (*LIFT,CAR), (-4.5,9.72), (1.311,9.72),
         (1.311,5.637), (1.311,2.52))
    walk("Pantry to library", 2, (RIGHT,10.9), (9.006,9.74), (9.006,4.326),
         (5.995,4.326), (1.311,4.326), (-3.438,4.326), (-4.68,4.326), (-4.68,5.92))
    walk("Pantry to spa", 2, (9.006,8.7), (9.006,5.3), (9.017,3.466), (9.017,2.47))
    walk("Roof lift to cabana", 3, (*LIFT,CAR), (-4.5,9.51), (2.99,9.51), (2.99,10.89))
    walk("Poolside", 3, (RIGHT,10.9), (8.82,8.64), (3.17,8.64), (3.17,3.82))
    walk("South pool deck", 3, (3.17,3.82), (3.17,2.03), (2.93,1.44),
         (2.93,.78), (2.32,.78), (-10.44,.78))
    walk("West pool deck", 3, (-10.44,.78), (-10.55,1.12), (-10.99,1.75),
         (-10.99,7.99), (-9.54,8.15), (-9.36,9.55), (-4.5,9.51))
    return dict(spawn=walks[0]["points"][0], yaw=0, boxes=boxes, links=links,
                inspections=inspections, views=views, walks=walks)

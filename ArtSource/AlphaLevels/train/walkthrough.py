"""Export the parked Copperlark and its physical tour in metres."""
import json
from pathlib import Path
import sys

HERE = Path(__file__).resolve().parent
sys.dont_write_bytecode = True


DECK = .01
ROOF = 3.006
# Clear the landing 85 cm inside the two sleeping compartments and at the
# gangway. Keep the headboard against the window and the sliders in place.
BERTH_SCALE = .78
PARTITION_INSET = .21
TRUNK_INSET = .10


def berth_depth(z):
    return 1.635 + (z-1.635)*BERTH_SCALE


def v(x, y, z):
    return dict(x=round(x, 4), y=round(y, 4), z=round(z, 4))


def feet(x, z, floor=DECK):
    return v(x, floor+.03, z)


def layout(geometry):
    from seating import add_layout, replaces
    boxes, links, inspections, views, walks = [], [], [], [], []

    def box(name, x, z, width, depth, height, base=DECK):
        boxes.append(dict(name=name, center=v(x, base+height/2, z), size=v(width, height, depth)))

    def slab(name, x, z, width, depth, top=DECK):
        box(name, x, z, width, depth, .2, top-.2)

    def view(name, x, z, yaw, pitch, level=DECK):
        views.append(dict(name=name, at=feet(x, z, level), yaw=yaw, pitch=pitch))

    def inspect(name, x, z, h, detail, radius=1.48):
        assert len(name) < 34 and len(detail) < 88
        inspections.append(dict(label=name, at=v(x, h, z), radius=radius, detail=detail))

    def walk(name, *points):
        walks.append(dict(name=name, points=[feet(*p) for p in points]))

    # Measured in the Studio study. Close off the cab at the original console
    # and adjust the duffle stand to its actual silhouette in this scene.
    for x, z, w, d, h, kind in geometry["solids"]:
        if replaces(kind, x):
            continue
        if kind == "Jamb" and x > 70:
            continue
        if kind == "Luggage" and abs(x+5.73) < .01:
            w, d, h = .68, .56, .91
        if kind == "Motor":
            w, d, h = 2.27, 1.16, 1.83
        if kind == "Berth":
            # Include the projecting drawer pull below the quilt.
            z, d = berth_depth(1.215), .85*BERTH_SCALE
        if kind == "Screen":
            d = .16
            if x > 21:
                x -= PARTITION_INSET/2
                w -= PARTITION_INSET
        if kind == "Cabin" and x > 22:
            x -= PARTITION_INSET
            w = .168  # include the two wainscot rails
        if kind == "Luggage" and abs(x-21.48) < .01:
            x -= TRUNK_INSET
        if kind == "Mail shutter":
            z, d = 1.531, .232
        box(kind, x, z, w, d, h)
    box("Panoramic window", -23.42, 0, .22, 3.8, 2.36)
    slab("Engine aisle", 62.79, 0, 12.58, 3.78)
    box("Engine ceiling", 62.71, 0, 12.43, 3.61, .27, 2.344)
    box("Cab roof", 69.38, 0, 1.19, 3.37, .24, 2.294)
    box("Windshield", 69.83, 0, .19, 3.37, 1.18, 1.16)
    for x in (57.75, 60.29, 62.83, 65.37, 67.91):
        box("Service light", x, 0, .38, 1.73, .15, 2.20)
    for side in (-1, 1):
        box("Engine casing", 62.8, 1.75*side, 12.6, .2, 2.4)
        box("Cab side", 69.38, 1.14*side, 1.21, .64, 1.2)
        box("Cab return", 68.88, 1.51*side, .24, .54, 1.25, 1.086)

    # Timber platform, gap plates, train and bellows form one level route.
    slab("Platforms", 16, -4.18, 80, 4.3)
    box("Platform edge", -24, -2.02, 1.05, .1, 1.1)
    for x in (-24, 56):
        box("End rail", x, -4.19, .11, 4.38, 1.3)
    for x in (8.344, 24.344):
        box("Signal lamp", x, -3.893, .28, .28, 5.3)
        box("Signal lantern", x, -3.893, .69, .69, .93, 4.50)
    for car, hatch in zip(geometry["cars"], geometry["hatches"]):
        x, name = car["x"], car["name"]
        door = x-6.56
        slab(name, x, 0, 15, 3.8)
        box("Coach ceiling", x, 0, 15, 3.79, .47, 2.385)
        box("Gangway ceiling", x+8, 0, 1.08, 1.5, .24, 2.157)
        box("Gangway track", x+7.23, 0, .16, 2.50, .1, 2.286)
        box("Boarding track", x-5.973, -2.025, 2.24, .166, .08, 2.287)
        for lamp in (-6.5, -4, -1.5, 1, 3.5, 6):
            box("Ceiling lamp", x+lamp, 0, .60, .60, .28, 2.115)
        slab("Boarding plate", door, -1.92, 1, .48)
        box("Mountain side", x, 1.82, 15, .35, 2.38)
        box("Boarding jamb", x-7.27, -1.84, .46, .38, 2.38)
        box("Platform side", x+.69, -1.84, 13.62, .38, 2.38)
        slab("Gangway", x+8, 0, 1.02, 1.49)
        for sign in (-1, 1):
            box("Bellows", x+8, sign*.69, 1.05, .31, 2.27)
        box("Platform edge", x+8, -2.02, 1.05, .1, 1.1)
        # Bellwick spans two bays with one station board and two stairways.
        for side in (-1, 1):
            box("Gaslight", x+5.474*side, -5.952, .37, .37, 3.19)
        if x != -16:
            box("Station board", x, -5.827, 2.146, .247, .50, 1.662)
            for side in (-1,1):
                box("Sign post", x+.922*side, -5.827, .082, .14, 2.395)
        box("Bench", x+3.016, -5.623, 1.98, .60, 1.03)
        fixture = {
            -16:("Parcel stand", .90, .90, 1.36), 0:("Parcel stand", .90, .90, 1.36),
            16:("Timber stack", 1.48, 1.12, .78), 32:("Life ring", 1.04, .19, 1.42),
            48:("Planter", 1.13, 1.13, 2.13)
        }[x]
        box(fixture[0], x+6.805, -5.441, *fixture[1:])
        box("Depot", x+1.21, -8.666, 5.40, 2.82, 3.21, -.034)
        if x == 32:
            box("Pier canopy", x+1.21, -8.07, 6, 4.62, .26, 3.22)
            for side in (-1,1):
                box("Canopy upright", x+1.21+2.692*side, -6.075, .118, .118, 3.19)
        box("Timber rail", x-5.56, -6.274, 4.88, .1, 1.08)
        box("Timber rail", x+3.3, -6.274, 9.4, .1, 1.08)
        sx = x-2.243
        for n in range(5):
            slab("Station step", sx, -6.349-.338*n, 1.70, .35, .044-.092*n)
        for side in (-1, 1):
            box("Stair rail", sx+.857*side, -7.066, .1, 1.76, 1.55, -.4)
        slab("Lower landing", sx, -8.615, 1.686, 1.51, -.324)
        for side in (-1, 1):
            box("Landing side", sx+.796*side, -8.556, .1, 1.51, 1.1, -.324)
        box("Lower rail", sx, -9.291, 1.65, .1, 1.1, -.324)

        # Restrict the roof to the catwalk, clear of raised vents, fold-up
        # hatches and the ends of the rounded roof. Bridge width is 1.05 m.
        slab("Roof " + name, x, 0, 15.02, 1.16, ROOF)
        if x != 48:
            slab("Footbridge", x+8, 0, 1.02, 1.05, ROOF)
        hx = hatch["x"]
        links.append(dict(label="Climb to the roof", at=v(hx, 1.16, 1.35),
                          to=feet(hx, 0, ROOF), yaw=90, radius=1.53))
        links.append(dict(label="Descend to " + name, at=v(hx, 3.55, .94),
                          to=feet(hx, 0), yaw=90, radius=1.45))
    for x in geometry["cabins"]:
        box("Cabin track", x, -.267, 2.70, .16, .1, 2.286)
        for side in (-1,1):
            box("Cabin reveal", x+.658*side, -.351, .084, .069, 2.30)
    for side in (-1, 1):
        box("Catwalk edge", 16, .59*side, 79, .12, .45, ROOF)
    for x in (7.091, 23.091):
        for side in (-1, 1):
            box("Bridge lantern", x, .459*side, .124, .124, .235, ROOF)
    for x in (-23.45, 55.375):
        box("Catwalk stop", x, 0, .12, 1.28, 1.4, ROOF)

    inspect("Bar hatbox", -11.05, .78, .8, "A rose-colored case sits on a folding stand opposite the walnut bar.")
    inspect("Dining duffle", -5.76, -.99, .83, "A narrow stand holds the green canvas bag beside the first booth.")
    inspect("Pantry cupboards", 4.82, -.66, .74, "Six brass pulls run below the stack of plates and the coffee urns.")
    inspect("Cabin 1 tool case", 10.86, .32, .8, "The orange case faces the blue settee in the day compartment.", 1.2)
    inspect("Cabin 2 vanity case", 17.06, .32, .8, "Brass ribs protect the corners of a small pink case.", 1.2)
    inspect("Cabin 3 silk trunk", 21.14, .32, .8, "A violet trunk stands at the head of the last berth.", 1.2)
    inspect("Parlor trolley", 29.54, .78, .63, "Two strapped cases fit between the trolley’s brass rails.")
    inspect("Blue 7", 34.677, .83, .97, "A white seven marks the blue lid. Two brass clasps flank the wooden handle.")
    inspect("Mail cart", 46.34, -.79, .63, "Two cases sit on the low cart opposite the mail shutter.")
    for x, side, label in ((43.392, 1, "Rear window rack"), (43.392, -1, "Rear platform rack"),
                           (49.318, 1, "Forward window rack"), (49.318, -1, "Forward platform rack"),
                           (52.35, 1, "Front luggage rack")):
        inspect(label, x, .77*side, 1.02, "Nine valises fill three shelves, each with its brass handle toward the aisle.", 1.23)
    inspect("Strongbox", 52.68, -.71, .81, "The last stand holds a dark strongbox across from the luggage rack.")
    inspect("Crew case", 68.276, .81, .82, "A copper-colored case sits beside the gauges at the end of the engine aisle.")

    for i, x in enumerate(geometry["cabins"][1:], 2):
        inspect(f"Cabin {i} berth drawer", x-.639, .8, .313,
                "Two brass pulls sit low on the walnut drawer under the bed.", 1.22)
    for name, x in (("Observation", -16), ("Dining", 0)):
        inspect(name + " parcel stand", x+6.805, -5.03, 1.18,
                "Two sealed parcels share the narrow stand beside the platform rail.", 1.38)

    view("Bellwick", -9.93, -4.25, 52, 6)
    view("Observation", -9.61, 0, -91, 5)
    view("Dining", -6.48, -.19, 87, 4)
    view("Sleeper", 10.24, -1.06, 85, 5)
    view("Berth", 16, -1.28, 0, 17)
    view("Blue 7", 33.56, -.05, 44, 25)
    view("Mail", 41.36, 0, 90, 5)
    view("Engine", 57.42, 0, 90, 5)
    view("Crew case", 67.94, -.22, 24, 25)
    view("Catwalk", 2.62, -.07, 87, 9, ROOF)
    view("Crown Pass", 54.2, -3.65, -60, 2)
    walk("Board at Bellwick", (-9.93, -4.25), (-6.56, -3.43), (-6.56, -1.3), (-6.56, 0))
    walk("Lounge", (-6.56, 0), (-11.05, 0), (-17.16, 0), (-22.47, 0), (-22.56, -3))
    walk("Dining and sleeper", (-6.47, 0), (4.82, 0), (9.22, 0), (9.22, -1.04),
         (11.92, -1.04), (16, -1.04), (20.08, -1.04), (22.78, -1.04),
         (22.78, 0), (25.53, 0), (29.54, 0), (34.677, 0))
    for i, x in enumerate(geometry["cabins"]):
        walk("Cabin " + str(i+1), (x-1.4, -1.04), (x, -1.04), (x, .22),
             (x+(-.42 if i == 0 else .42), .22))
    walk("Baggage to crew case", (34.677, 0), (41.53, 0), (46.34, 0), (52.68, 0),
         (57.4, 0), (64, 0), (68.276, 0))
    walk("Roof bridges", *((x, 0, ROOF) for x in (-22.47, -6.47, 9.53, 25.53, 41.53, 54.9)))
    walk("Parlor landing to Blue 7", (25.53, 0), (29.54, 0), (34.677, 0))
    walk("All platforms", *((x, -3) for x in (-22.56, -6.56, 9.44, 25.44, 41.44, 55)))
    for car in geometry["cars"][2:5]:
        x = car["x"]-6.56
        walk("Board " + car["name"], (x, -3), (x, -1.1), (x, 0))
    for car in geometry["cars"][:5]:
        x, sx = car["x"], car["x"]-2.243
        walk(car["name"] + " station steps", (sx, -8.6, -.324), (sx, -7.701, -.324),
             (sx, -6.349, .044), (sx, -5.7), (sx, -3))
        if car["id"] in (0, 1):
            walk(car["name"] + " parcels", (x+6.805, -3), (x+6.805, -3.65), (x+6.805, -4.2))
    add_layout(geometry, box, walk)
    return dict(spawn=views[0]["at"], yaw=views[0]["yaw"], boxes=boxes, links=links,
                inspections=inspections, views=views, walks=walks)


if __name__ == "__main__":
    import bpy
    sys.path[:0] = [str(HERE), str(HERE.parent)]
    from alpha_export import export
    from check import check

    bpy.ops.wm.open_mainfile(filepath=str(HERE / "Copperlark.blend"), load_ui=False, use_scripts=False)
    geometry = json.loads(bpy.data.texts["Measured geometry.json"].as_string())
    from fittings import fit
    tour = layout(geometry)
    moving = fit(tour, geometry)
    objects = [o for o in bpy.context.scene.objects if o.type in ("MESH", "FONT", "CURVE")]
    check(tour)
    export("train", objects, tour, moving=moving)

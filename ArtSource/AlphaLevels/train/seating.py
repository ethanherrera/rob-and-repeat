"""Copperlark seating geometry and Unity walk targets, in metres.

X runs toward the engine. Plane coordinates below are Blender X/Y (Unity X/Z).
Every pair has an aisle-side entrance and a transverse back at each end.
"""
from dataclasses import dataclass
from math import pi

TOP = 1.45
BACK = .128
BOOTH_SCALE = .815


@dataclass(frozen=True)
class Row:
    # The gap lies along X between cushion fronts. Width spans the seat
    # from aisle to window. Depth includes the solid back.
    coach: str
    x: float
    z: float
    gap: float
    depth: float
    width: float

    @property
    def end(self):
        return self.gap/2 + self.depth

    def seat(self, side):
        return self.x + side*(self.gap+self.depth)/2

    def back(self, side):
        return self.x + side*(self.end-BACK/2)


def replaces(kind, x):
    return kind in ("Banquette", "Table", "Velvet") or (kind == "Berth" and x < 13)


def rows(geometry):
    # Keep the observation, dining and day suite centre lines. In the parlor
    # distribute all fourteen chairs around the fixed trolley and Blue 7.
    for x, z, _, _, _, kind in geometry["solids"]:
        side = 1 if z > 0 else -1
        if kind == "Banquette":
            yield Row("Observation", x, side*1.079, .90, .655, 1.04)
        elif kind == "Table":
            yield Row("Dining", x, side*1.072, .858, .522, 1.068)
        elif kind == "Berth" and x < 13:
            yield Row("Day suite", x, 1.148, .888, .550, .922)
    for x in (27.25, 30.71, 34.17, 37.63):
        yield Row("Parlor", x, -1.079, 1.00, .748, 1.04)
    for x, gap in ((27.34, .93), (32.23, 1.12), (37.18, 1.12)):
        yield Row("Parlor", x, 1.079, gap, .748, 1.04)


def add_layout(geometry, box, walk):
    lanes = {}
    for row in rows(geometry):
        lanes.setdefault((row.coach, row.z), []).append(row)
        for k in (-1, 1):
            box("Seat back", row.back(k), row.z, BACK, row.width, TOP-.01)
            box("Seat base", row.seat(k), row.z, row.depth, row.width, .783)
        if row.coach == "Dining":
            sign = 1 if row.z > 0 else -1
            box("Window table", row.x, sign*1.434, .758, .36, .795)
            box("Table lamp", row.x, sign*1.521, .168, .168, .544, .8)

    # Retain a separate approach to the gap behind adjoining backs. Where
    # the piano, cart or luggage breaks a row there is no through gap.
    # Neighbouring pairs are at most 3.46 m apart, separated pairs at least 4.89 m.
    counts = {}
    for (coach, z), group in lanes.items():
        previous = None
        for row in sorted(group, key=lambda r: r.x):
            entries = []
            if previous and row.x-previous.x < 3.6:
                gap = row.x-row.end-previous.x-previous.end
                assert gap >= .75
                entries.append(((previous.x+previous.end+row.x-row.end)/2, z))
            spot = (.85 if z > 0 else -.85) if coach == "Dining" else z
            entries.append((row.x, spot))
            for x, end in entries:
                counts[coach] = counts.get(coach, 0)+1
                name = f"Cover {coach} {counts[coach]:02d}"
                if coach == "Day suite":
                    walk(name, (x, -1.04), (x, .22), (x, end))
                else:
                    # Approach the last booth along the middle of the gap
                    # between its seat and the fully opened pantry doors.
                    start = .12 if coach == "Dining" and x > 3 else 0
                    walk(name, (x, start), (x, end))
            previous = row


def dining(mesh):
    # Keep the original brass lamp, both place settings and the upholstered
    # seats. Shorten the table towards the window, keeping the crockery round.
    assert len(mesh.vertices) == 832
    # The Studio mesh contains the pedestal and cloth, then two repeated
    # 324-vertex seat and table settings, followed by the lamp.
    for v in mesh.vertices:
        i = v.index
        p = v.co
        if 388 <= i < 712:
            i -= 324  # second setting and opposite seat
        if 80 <= i < 216:
            p.x *= BOOTH_SCALE
            p.y = p.y*1.055-.062
            if i >= 104 and i < 184:
                p.z = .33+(p.z-.33)*1.258
        elif i < 48:
            scale = .58 if i >= 24 else 1
            p.x *= scale
            p.y = .30+p.y*scale
        elif i < 80:
            p.x *= BOOTH_SCALE
            p.y = .30+p.y*.358
        elif i < 320:
            x = .253 if p.x > 0 else -.253
            p.x = x*BOOTH_SCALE+(p.x-x)*.70
            p.y = .278+(p.y+.116)*.70
        elif i < 388:
            x = .245 if p.x > 0 else -.245
            p.x = x*BOOTH_SCALE+(p.x-x)*.72
            p.y = .413+(p.y-.188)*.72
        else:
            p.x *= .565
            p.y = .387+(p.y-.287)*.565
    mesh.update()


def lounge(template, row, sofa):
    # Split the long blue settee at its central cushion to make two facing
    # window seats. The parlor retains all its channel-tufted armchairs.
    from fittings import trim
    if sofa:
        assert len(template.data.vertices) == 120
        trim(template, [*range(48, 72), *range(96, 120)])
    else:
        assert len(template.data.vertices) == 104
        template.data = template.data.copy()
    mesh = template.data
    for v in mesh.vertices:
        p = v.co
        if sofa:
            if v.index < 16:
                p.x *= .443
            elif v.index < 48:
                p.x += -.624 if p.x > 0 else .624
            else:
                p.x *= 1.075
            p.x *= row.width/1.04
            p.y = (p.y-.025)*row.depth/.973
            if 8 <= v.index < 16 or v.index >= 56:
                p.z = .24+(p.z-.24)*1.449
        else:
            p.x *= 1.159
            p.y = (p.y-.041)*row.depth/.828
            if v.index >= 48:
                p.z = .333+(p.z-.333)*1.103
    mesh.update()
    return mesh


def furnish(geometry):
    import bpy
    from mathutils import Matrix
    from fittings import pieces, Joinery, PINE, WOOD, GOLD
    all_rows = list(rows(geometry))
    booths = pieces("Juniper")
    assert len(booths) == 7 and len({b.data for b in booths}) == 1
    dining(booths[0].data)
    chairs = pieces("Armchair")
    assert len(chairs) == 14
    grouped = {"Observation": pieces("Settee"), "Day suite": pieces("Day suite • settee")}
    frames = {}
    for row in all_rows:
        frame = frames.setdefault(row.coach, Joinery())
        if row.coach in grouped:
            src = min(grouped[row.coach], key=lambda o: abs(o.matrix_world.translation.x-row.x)
                      +abs(o.matrix_world.translation.y-row.z))
            assert abs(src.matrix_world.translation.x-row.x) < .01
            lounge(src, row, True)
            other = src.copy()
            src.users_collection[0].objects.link(other)
            pair = (src, other)
        elif row.coach == "Parlor":
            pair = (chairs.pop(), chairs.pop())
            mesh = lounge(pair[0], row, False)
            pair[1].data = mesh
        for j, k in enumerate((-1, 1)):
            if row.coach != "Dining":
                pair[j].matrix_world = (Matrix.Translation((row.seat(k), row.z, 0))
                                        @ Matrix.Rotation(-k*pi/2, 4, 'Z'))
            # The high solid back and its cap share dimensions with the box.
            # A narrow brass bead sits on the outward face of each back.
            x = row.back(k)
            face = PINE if row.coach == "Dining" else WOOD
            frame.board(x, row.z, .706, BACK, row.width, 1.392, face)
            frame.board(x, row.z, 1.426, BACK, row.width, .048, GOLD)
            frame.board(x+k*.065, row.z, 1.309, .012, row.width-.098, .022, GOLD)
    for name, frame in frames.items():
        frame.mesh(name+" seat backs", bevel=.005)
    bpy.context.view_layer.update()

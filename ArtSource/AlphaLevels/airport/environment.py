"""Remove top-down study graphics, fit physical roof spans and clean the imported scenery."""
from math import pi

import bpy

from cay import JETS
from fittings import frame, separate


def clean(scene):
    panels = {'CLUB.001', 'KITEFIN    /    BAGGAGE', 'SKIMMER   02', 'CITRUS   ROOM',
              'SALT   LOUNGE', 'POMELO   CARGO', 'MANTA   WORKS', 'SALT bay', 'PIER bay',
              'QUAY bay', 'FREIGHT bay', 'Carousel direction'}
    # The mounted flight board is the only in-world type. Its three rows
    # use the packed upright face at an 8 cm cap height.
    board = {'KF 7': 'KF 107', 'POMELO': 'Pomelo', 'NEXT': '08:50',
             'KF 2': 'KF 202', 'CAY CLUB': 'Cay Club', 'STAY': '09:15',
             'KF 9': 'KF 309', 'MIRAGE': 'Mirage', 'LATE': '10:40'}
    for obj in list(scene.objects):
        if obj.type != 'FONT':
            continue
        if obj.parent and obj.parent.name.startswith('Flipboard') and obj.data.body in board:
            obj.data.body = board[obj.data.body]
            obj.data.size = .149
            obj.location.y = -.196
        else:
            bpy.data.objects.remove(obj, do_unlink=True)
    for obj in list(scene.objects):
        name = obj.name
        if name in panels or name.startswith(('Pickup chevrons ', 'Espresso service', 'Pomelo bowl')):
            bpy.data.objects.remove(obj, do_unlink=True)
            continue
        if name.startswith('Canopy •'):
            keep = lambda x, y, z: z < 3.7
        elif name.startswith('Hangar •'):
            keep = lambda x, y, z: y > -.46
        elif name.startswith('Quay mast •'):
            keep = lambda x, y, z: z < 1.1
        elif name.startswith('Doze • reading lamp'):
            keep = lambda x, y, z: z != 1.67
        elif name == 'Collectors gallery • tide runner':
            keep = lambda x, y, z: y > -2.6
        elif name == 'Coral shelf • central club':
            keep = lambda x, y, z: (x, y) not in {(8, 2.2), (48.7, 18.78), (35.5, 1.26)}
        elif name == 'Citrus conference table':
            keep = lambda x, y, z: z < .91
        elif name.startswith('Tulip table'):
            keep = lambda x, y, z: z < .8
        else:
            continue
        obj.data = separate(obj, keep).mesh(name)
    # Both flights of stairs reference the same mesh. The original .286 m
    # treads overlapped at every .281 m pitch. Trim at the back of the riser.
    mesh = scene.objects['Shell steps • seven'].data
    assert mesh == scene.objects['Sunfish stairs'].data
    for step in range(7):
        for vertex in list(mesh.vertices)[16*step:16*step+8]:
            if vertex.co.y > -.857+step*.281:
                vertex.co.y -= .0051
    # Finish the handrail above the final post, short of the sliding cabin skin.
    assert len(mesh.vertices) == 272
    for offset in (112, 192):
        for v in mesh.vertices[offset+40:offset+60]:
            v.co.y -= .075
            if v.co.z > 2:
                v.co.z -= .052
        for v in mesh.vertices[offset+70:offset+80]:
            v.co.y -= .19
            v.co.z -= .132
    mesh.update()


def clear_sweeps(kit):
    """Move a few fixtures together with their boxes to clear the actual leaf arcs."""
    def shift(name, solid, dx, dy, stop=None):
        obj = kit.objects[name]
        x, y, _ = obj.matrix_world.translation
        candidates = [b for b in kit.boxes if b['name'] == solid and
                      abs(b['center']['x']-x) < .01 and abs(b['center']['z']-y) < .01]
        assert len(candidates) == 1, (name, candidates)
        box = candidates[0]
        obj.location.x += dx
        obj.location.y += dy
        for v in [box['center']] + ([kit.stops[stop-1]['at']] if stop else []):
            v['x'] = round(v['x']+dx, 5)
            v['z'] = round(v['z']+dy, 5)
        return box

    # The washroom partition originally met the centre of the pier doorway.
    # Retain a 1.23 m return at its east end and leave a metre clear in front.
    wall = next(o for o in kit.objects if o.name.startswith('Banded wall') and
                abs(o.location.x+26.75) < .001 and abs(o.location.y-25.391) < .001)
    assert wall.data.users == 1
    for v in wall.data.vertices:
        if v.co.x < 0:
            v.co.x += 1.27
    wall.data.update()
    box = next(b for b in kit.boxes if b['name'] == 'Wall' and
               b['center']['x'] == -26.75 and b['center']['z'] == 25.391)
    box['center']['x'] += .635
    box['size']['x'] = round(box['size']['x']-1.27, 5)

    shift('Sail palm • 4', 'Palm tub', -.231, -3.96)
    shift('Annex planter.009', 'Planter', .756, -2.484)
    shift('Annex planter.011', 'Planter', 16.66, -11.44)
    # Place the counter on the accessible side of the washroom partition.
    linen = shift('Swell • pressed linen', 'Linen station', 0, -.99)
    linen['center']['y'], linen['size']['y'] = .765, 1.53
    shift('Sunfish • pearl trunk', 'Pearl chest', .091, 0, 9)
    shift('Cabin strongbox', 'Skimmer strongbox', .235, 0, 10)
    shift('Sorbet service chest', 'Tool chest', -.66, 0, 51)
    shift('Sorbet service chest.002', 'Tool chest', 1.33, 0, 53)
    shift('Sorbet service chest.010', 'Tooling', -.32, 0, 60)
    bpy.context.view_layer.update()


def overhead(kit):
    # The open slots between the lantern roof halves are intentional skylights.
    for x1, y1, x2, y2, z, gap in [
            (1, 4, 15, 16, 3.37, 2.491), (-14.6, 4, 1, 16, 3.37, 2.071),
            (-28, 4, -14.6, 16, 3.37, 2.071), (-28, 16, 1, 30, 3.37, 1.771),
            (1, 16, 30, 30, 3.37, 4.26), (30, 16, 49, 30, 5.75, 3.391),
            (49, 16, 73, 30, 6.2, 4.019), (54, -3, 73, 11, 3.37, 2.162)]:
        t = frame((x1+x2)/2, (y1+y2)/2, z)
        w, d = x2-x1, y2-y1
        half = (d-gap)/2
        for s in (-1, 1):
            kit.solid('Ceiling', t, (0, s*(gap+half)/2, .216), (w+.382, half+.013, .352))
            kit.solid('Eave', t, (0, s*(d/2+.203), .132), (w+.813, .437, .704))
            kit.solid('Verge', t, (s*(w/2+.17), 0, .108), (.412, d+.441, .728))
        ribs = int(w/2.013)
        for i in range(ribs+1):
            kit.solid('Ceiling beam', t, (.418-w/2+i*(w-.836)/ribs, 0, -.029),
                      (.153, d+.152, .201))

    for x, y, w, angle in ((8, 4, 3.238, 0), (15, 9.881, 3.339, pi/2),
                            (-7.324, 4, 3.337, 0), (-21.105, 4, 3.337, 0),
                            (66.315, -3, 3.877, 0)):
        kit.solid('Porch canopy', frame(x, y, 0, angle), (0, -.785, 3.414), (w+2.087, 1.96, .46))
    kit.solid('Bell desk canopy', frame(-14.52, -.59), (0, 0, 3.32), (5.5, 2.55, .29))
    for x, h, w in ((39.416, 5.61, 14.185), (59.113, 6.16, 15.391)):
        t = frame(x, 15.989, h)
        kit.solid('Hangar shutter', t, (0, .046, -.161), (w, .71, .87))
        for s in (-1, 1):
            kit.solid('Shutter guide', t, (s*(w/2+.52), 0, -h/2), (.63, .44, h))

    for name, x, y in JETS:
        t = frame(x, y)
        kit.solid(name+' ceiling', t, (.235, 0, 3.565), (8.65, 1.85, .294))
        kit.solid(name+' door lintel', t, (3.091, -.924, 3.412), (1.732, .105, .112))
        for offset, length, side in ((.235, 8.65, 1), (-.93, 6.317, -1), (4.257, .606, -1)):
            kit.solid(name+' headliner', t, (offset, 1.114*side, 3.245), (length, .411, .406))
            kit.solid(name+' window rail', t, (offset, 1.419*side, 2.914), (length, .261, .38))
        kit.solid(name+' fin', t, (-6.705, 0, 4.18), (1.98, .209, 2.22))
        for side in (-1, 1):
            kit.solid(name+' stabilizer', t, (-7.233, 1.58*side, 3.08), (1.447, 2.803, .152))
            kit.solid(name+' winglet', t, (-3.733, 6.61*side, 1.42), (1.141, .126, .705))

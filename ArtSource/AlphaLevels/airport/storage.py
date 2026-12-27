"""Empty, operable storage. Keep the study's fitted fronts, clasps and hardware."""
from math import atan2, pi

import bmesh
import bpy

from cay import vec
from fittings import (BLUE, CREAM, GOLD, INK, LAGOON, MINT, NIGHT, PAPER, PEARL, PINE,
                      PLUM, RED, SAND, STEEL, SUN, WALNUT, WOOD, Shape, frame, separate)


def numbered(name, index):
    return f'{name}.{index:03}' if index else name


def duffle(kit):
    ob = kit.objects['CompactDuffle.001']
    t = frame(*ob.matrix_world.translation)
    ob.matrix_world = t
    # Weld the imported triangle soup so both webbing straps and the soft
    # pockets can be separated from the zip flap as whole sewn parts.
    mesh = bmesh.new()
    mesh.from_mesh(ob.data)
    bmesh.ops.remove_doubles(mesh, verts=list(mesh.verts), dist=.0001)
    mesh.to_mesh(ob.data)
    mesh.free()
    top = Shape()
    base = separate(ob, lambda x, y, z: top if z > .091 else True if z or y else None)
    base.tray(.52, .27, -.124, .085, .016, '486B63', '608579', .041)
    top.box(0, 0, .105, .52, .27, .038, '486B63', .04)
    for s in (-1, 1):
        for y in (-.135, .135):
            base.box(.133*s, y, -.019, .038, .011, .206, '1C3033')
        top.box(.133*s, 0, .107, .038, .281, .045, '1C3033')
    ob.data = base.mesh(ob.name)
    action = kit.action('Club duffle', 'lid', t, (.139, 0, .136), 1)
    kit.part(action, 'DuffleFlap', top, t, pivot=(0, .146, .085), turn=(-88, 0, 0))


def luggage(kit):
    names = ['Citrus ring case', 'Reef satchel', 'M7 • Marigold', *[f'Spool • {i:02}' for i in range(1, 11)]]
    for idx, name in zip((2, 3, *range(21, 32)), names):
        ob = kit.objects[name]
        # Face each handle outwards, even around the two curved belt returns.
        angle = pi if 21 <= idx <= 24 else -pi/2 if idx == 25 else pi/2 if idx == 31 else 0
        t = frame(*ob.matrix_world.translation, angle)
        ob.matrix_world = t
        shell = ob.data.materials[0]
        strap = INK if idx == 21 else PAPER
        top = Shape()
        body = separate(ob, lambda x, y, z: top if z >= .374 else True if y < -.3 or z < .06 else None)
        body.tray(.844, .575, .026, .199, .032, shell, STEEL, .098)
        for side in (-1, 1):
            body.box(0, .286*side, .175, .696, .018, .049, INK)
            body.box(.421*side, 0, .175, .018, .43, .049, INK)
        top.box(0, 0, .283, .844, .575, .163, shell, .098)
        top.box(0, 0, .201, .753, .483, .014, STEEL, .074)
        for s in (-1, 1):
            for k in (-1, 1):
                body.box(s*.245, k*.293, .113, .043, .014, .172, strap)
            top.box(s*.245, 0, .286, .043, .594, .168, strap)
            body.box(s*.174, .296, .187, .102, .035, .042, INK)
        ob.data = body.mesh(name)
        label = {2: 'Pink case', 3: 'Green case', 21: 'Yellow case'}.get(idx, kit.stops[idx-1]['label'])
        act = kit.action(label, 'lid', t, (0, -.367, .191), idx)
        kit.part(act, f'Case{idx}', top, t, pivot=(0, .314, .2), turn=(-86, 0, 0))


def cabin_chests(kit):
    for idx, name, w, d, color, height in (
            (9, 'Sunfish • pearl trunk', .952, 1.48, PLUM, .846),
            (10, 'Cabin strongbox', .79, 1.19, INK, .844)):
        ob = kit.objects[name]
        t = ob.matrix_world.copy()
        lid = Shape()
        fixed = separate(ob, lambda x, y, z: lid if z > height else True if x > .44 else None)
        fixed.tray(w, d, .002, height, .066, color, WALNUT if idx == 9 else STEEL, .093)
        lid.box(0, 0, height-.009, w-.14, d-.14, .026, CREAM if idx == 9 else PLUM, .061)
        ob.data = fixed.mesh(name)
        at = (.544, 0, .61) if idx == 9 else (.486, 0, .461)
        act = kit.action(kit.stops[idx-1]['label'], 'lid', t, at, idx)
        kit.part(act, f'Trunk{idx}', lid, t, pivot=(-w/2-.015, 0, height), turn=(0, -76, 0))


def seat_lockers(kit, ob, index):
    # Wall centre line, unit vector into the room, station along the wall.
    # Keep both bunk-room banks together beside the entrance.
    wall, nx, ny, station = [
        (30, 0, -1, 3.43), (1, 1, 0, 22.18),
        (30, 0, -1, -7.388), (30, 0, -1, -4.692), (30, 0, -1, -1.968),
        (16, 0, 1, -17.38), (16, 0, 1, -14.8), (73, -1, 0, 26.291)
    ][index-13]
    box, = [b for b in kit.boxes if b['name'] == 'Lockers'
            and abs(b['center']['x']-ob.location.x) < .01
            and abs(b['center']['z']-ob.location.y) < .01]
    # 144 mm from the wall axis to its trim, 10 mm installation gap.
    inset = .144+.010+.611/2
    x = wall+nx*inset if nx else station
    y = wall+ny*inset if ny else station
    floor = .05
    ob.location = (x, y, floor)
    ob.rotation_euler.z = atan2(nx, -ny)
    box['center'] = vec(x+.035*nx, y+.035*ny, floor+1.024)
    box['size'] = vec(.681 if nx else 2.38, .681 if ny else 2.38, 2.048)
    bpy.context.view_layer.update()


def cabinet_handles(parts):
    if not parts[0]['node'].startswith('Cabinet'):
        return
    galley = len(parts) == 3
    a, b = (part['pivot'] for part in parts[:2])
    # Local X follows the row of hinges. Pulls sit just outside each face.
    dx, dz = (round((b[k]-a[k]) / (.557 if galley else .585)) for k in ('x','z'))
    assert abs(dx) + abs(dz) == 1
    side, front, height = (.2515, .047, .623) if galley else (.455, .067, .923)
    return [dict(x=round(p['x']-side*dx+front*dz, 5), y=round(p['y']+height, 5),
                 z=round(p['z']-side*dz-front*dx, 5))
            for p in (part['pivot'] for part in parts)]


def cupboards(kit):
    # The original bank of four vented doors has one inspection per bank.
    # Split the pulls after installing all banks to preserve job action indices.
    for idx in range(11, 21):
        galley = idx < 13
        if galley:
            name = ('Sunfish' if idx == 11 else 'Skimmer')+' • service galley'
            xs = [-.557, 0, .557]
            w, d, h, panel, skin = 1.83, .779, .821, .503, '7B322C' if idx == 11 else '173E5A'
            handle, front = (0, -.444, .623), -.397
        else:
            name = numbered('Tide lockers', idx-13)
            xs = [-.88+i*.585 for i in range(4)]
            w, d, h, panel, skin = 2.38, .611, 2.048, .548, INK
            handle, front = (.109, -.378, .923), -.311
        ob = kit.objects[name]
        if not galley:
            seat_lockers(kit, ob, idx)
        t = ob.matrix_world.copy()
        panels = [Shape() for x in xs]

        def split(x, y, z):
            if y < front+.012 and z < h:
                return panels[min(range(len(xs)), key=lambda i: abs(xs[i]-x))]
            if galley and z >= .86 and (z < .95 or x < 0):
                return True

        body = separate(ob, split)
        for z in (.0185, h-.0185):
            body.box(0, 0, z, w, d, .037, skin)
        body.box(0, d/2-.026, h/2, w-.024, .052, h-.097, STEEL if not galley else WOOD)
        for a, b in zip(xs, xs[1:]):
            body.box((a+b)/2, .019, h/2, .032, d-.046, h-.094, skin)
        for s in (-1, 1):
            body.box(s*(w/2-.038), .015, h/2, .076, d-.033, h-.094, skin)
        body.box(0, .024, h*(.47 if galley else .736), w-.1, d-.105, .032, CREAM if galley else BLUE)
        ob.data = body.mesh(name)
        act = kit.action('Galley cabinet' if galley else 'Locker', 'lid', t, handle, idx)
        if not galley:
            kit.stops[idx-1]['at'] = act['at']
        for i, (x, leaf) in enumerate(zip(xs, panels)):
            kit.part(act, f'Cabinet{idx}Leaf{i}', leaf, t,
                     pivot=(x+panel/2, front, 0), turn=(0, 0, 81))


def tools(kit):
    for idx, k in enumerate([3, 0, 1, 2, *range(4, 11)], 50):
        ob = kit.objects[numbered('Sorbet service chest', k)]
        t = ob.matrix_world.copy()
        drawer = Shape()
        body = separate(ob, lambda x, y, z: drawer if y < -.45 and z > .9 else
                        True if z < 1.25 and z != .662 else None)
        body.box(0, 0, .54, 1.781, .899, .735, RED)
        for s in (-1, 1):
            body.box(.846*s, 0, 1.013, .09, .898, .211, RED)
        body.box(0, .424, 1.013, 1.61, .049, .211, WALNUT)
        drawer.tray(1.57, .809, .924, 1.046, .019, STEEL, NIGHT, .035, y=-.021)
        ob.data = body.mesh(ob.name)
        act = kit.action('Tool drawer', 'drawer', t, (.07, -.507, 1.014), idx)
        kit.part(act, f'ToolDrawer{idx}', drawer, t, slide=(0, -.522, 0))


def archive(kit):
    for idx, tag in enumerate(('Reef', 'Kelp', 'Foam')):
        number = 61+2*idx
        ob = kit.objects['Blue drawer • '+tag]
        t = ob.matrix_world.copy()
        drawer = Shape()
        fixed = fixed_bay(ob, drawer)
        drawer.box(.815, 0, .777, .087, 1.126, .613, '146489', .032)
        drawer.tray(1.429, 1.088, .508, 1.046, .039, LAGOON, STEEL, .067, x=.063)
        ob.data = fixed.mesh(ob.name)
        act = kit.action('Blue drawer', 'drawer', t, (.98, 0, .901), number)
        kit.part(act, 'Drawer'+tag, drawer, t, slide=(.67, 0, 0))

        ob = kit.objects['Sunbox • '+tag]
        t = ob.matrix_world.copy()
        lid = Shape()
        fixed = separate(ob, lambda x, y, z: lid if z >= 1.17 else True if x < -.86 or z == .327 else None)
        fixed.box(0, 0, .236, 1.671, 1.293, .41, INK, .139)
        fixed.tray(1.703, 1.321, .441, 1.116, .071, '9F421C', WALNUT, .139)
        lid.box(0, 0, 1.105, 1.549, 1.163, .033, WOOD, .093)
        fixed.box(-.868, 0, .995, .127, .328, .073, GOLD)
        ob.data = fixed.mesh(ob.name)
        act = kit.action('Brass chest', 'lid', t, (-.918, 0, 1.005), number+1)
        kit.part(act, 'Sunbox'+tag, lid, t, pivot=(.884, 0, 1.118), turn=(0, 78, 0))


def fixed_bay(ob, drawer):
    fixed = separate(ob, lambda x, y, z: drawer if x >= .86 else True if z > 1 or z == .327 else None)
    fixed.box(0, 0, .235, 1.671, 1.293, .408, INK, .139)
    fixed.box(-.793, 0, .78, .098, 1.316, .675, INK)
    for s in (-1, 1):
        fixed.box(.04, s*.615, .78, 1.615, .089, .675, '146489', .035)
    return fixed



def counters(kit):
    for idx, (name, w, d, top, color, front, label) in enumerate([
            ('Swell • pressed linen', 2.246, .793, .967, PINE, -1, 'Linen drawer'),
            ('Salt café', 6.334, .998, .895, LAGOON, -1, 'Counter drawer'),
            ('Crew kitchenette', 6.178, 1.396, .895, PINE, 1, 'Kitchen drawer'),
            ('Island console.003', 3.85, 1.3, .784, LAGOON, -1, 'Baggage drawer')], 4):
        ob = kit.objects[name]
        t = ob.matrix_world.copy()
        base = separate(ob, lambda x, y, z: True if (top < z < 1.6) or
                        (name in ('Crew kitchenette', 'Salt café') and (z == .37 or
                         (z == .656 and (front > 0 or abs(x) > .795)))) else None)
        # Fit drawer boxes under the existing work surfaces. Leave a reveal
        # around each moving front, and retain the cafe's reeded woodwork.
        low = .444 if idx != 7 else .339
        center = (top+low)/2
        base.box(0, 0, (low+.02)/2, w, d, low-.02, color, .112)
        base.box(0, -front*(d/2-.032), center, 1.56, .061, top-low, WALNUT)
        for s in (-1, 1):
            base.box(s*(w+1.56)/4, 0, center, (w-1.56)/2, d, top-low, color, .054)
        drawer = Shape()
        drawer.tray(1.5, d-.141, low+.024, top-.051, .036, WOOD, SAND, .051, y=-front*.009)
        drawer.box(0, front*(d/2-.024), center, 1.54, .082, top-low-.021, color, .025)
        if idx == 5:
            for j in range(-2, 3):
                drawer.box(j*.302, front*(d/2+.03), center, .037, .07, top-low-.031, WOOD)
        drawer.box(0, front*(d/2+.078), center+.069, .525, .069, .058, CREAM, .019)
        for s in (-1, 1):
            drawer.box(s*.211, front*(d/2+.036), center+.069, .044, .059, .061, INK)
        ob.data = base.mesh(name)
        act = kit.action(label, 'drawer', t, (0, front*(d/2+.105), center+.069), idx)
        if idx in (4, 6):
            kit.stops[idx-1]['at'] = act['at']
        kit.part(act, f'Counter{idx}', drawer, t, slide=(0, front*min(.58, d*.6), 0))


def van(kit):
    ob = kit.objects['Puffer • freight van']
    t = ob.matrix_world.copy()
    doors = [Shape(), Shape()]
    fixed = separate(ob, lambda x, y, z: doors[int(y > 0)] if x < -2.7 and z > 1 else
                     True if z != 1.685 else None)
    fixed.box(.934, 0, 1.69, .141, 2.089, 2.01, PEARL)
    fixed.box(-.886, 0, .724, 3.573, 2.089, .085, STEEL)
    for s in (-1, 1):
        fixed.box(-.886, .995*s, 1.715, 3.576, .1, 1.923, PEARL)
        for z in (1.14, 2.08):
            fixed.box(-.883, s*.929, z, 3.4, .041, .095, STEEL)
    ob.data = fixed.mesh(ob.name)
    act = kit.action('Van doors', 'lid', t, (-2.773, 0, 1.48), 8, 2.35)
    for i, leaf in enumerate(doors):
        s = 2*i-1
        leaf.box(-2.663, s*.475, 1.725, .096, .939, 1.897, PEARL)
        leaf.box(-2.717, s*.199, 1.708, .046, .048, 1.746, STEEL)
        leaf.box(-2.758, s*.14, 1.48, .06, .201, .061, INK)
        kit.part(act, f'VanLeaf{i}', leaf, t, pivot=(-2.701, s*.945, 0), turn=(0, 0, -s*96))


def baggage_carts(kit):
    for idx in range(32, 37):
        name = 'Whistler • baggage dolly' if idx == 32 else 'Dolly park '+str(idx-32)
        ob = kit.objects[name]
        t = ob.matrix_world.copy()
        front = -1 if idx == 32 else 1
        lid = Shape()
        base = separate(ob, lambda x, y, z: lid if z > 1.23 else None if z == 1.055 else True)
        base.tray(1.009, .665, .884, 1.182, .038, WOOD, SAND, .071)
        lid.box(0, 0, 1.205, 1.016, .671, .044, WOOD, .069)
        lid.box(0, front*.343, 1.176, .183, .038, .086, SAND)
        ob.data = base.mesh(name)
        act = kit.action('Baggage carton', 'lid', t, (0, front*.345, 1.183), idx)
        kit.part(act, f'Carton{idx}', lid, t, pivot=(0, -front*.336, 1.183), turn=(front*89, 0, 0))


def freight(kit):
    # Open the accessible face of each top crate. A front hatch keeps the
    # opening visible at eye level and never lifts another crate off the stack.
    for idx, (n, angle) in enumerate([
            (2, pi), (4, -pi/2), (5, pi), (6, pi), (7, pi), (10, 0), (11, 0),
            (14, 0), (17, pi), (20, 0), (23, pi), (26, 0), (29, 0)], 37):
        ob = kit.objects[numbered('Citrus crate', n)]
        t = frame(*ob.matrix_world.translation, angle)
        ob.matrix_world = t
        leaf = Shape()
        fixed = separate(ob, lambda x, y, z: True if z > .9 or
                         (y > .55 and z in (.132, .511)) else None)
        fixed.box(0, 0, .09, 1.225, 1.17, .1, WOOD, .058)
        fixed.box(0, 0, .87, 1.228, 1.17, .108, 'CA8351', .058)
        fixed.box(0, .545, .48, 1.14, .08, .675, WALNUT)
        for s in (-1, 1):
            fixed.box(s*.566, 0, .48, .09, 1.169, .674, 'CA8351')
            fixed.box(.458*s, 0, .946, .113, 1.221, .066, CREAM)
            fixed.box(.458*s, .584, .483, .113, .056, .926, CREAM)
            fixed.box(.458*s, 0, .047, .113, 1.22, .057, CREAM)
            leaf.box(.458*s, -.591, .48, .113, .045, .671, CREAM)
        leaf.box(0, -.549, .48, 1.032, .074, .663, 'CA8351')
        leaf.box(0, -.597, .418, 1.07, .044, .095, WOOD)
        leaf.box(0, -.607, .738, .24, .06, .071, STEEL)
        ob.data = fixed.mesh(ob.name)
        act = kit.action('Freight crate', 'lid', t, (0, -.637, .738), idx, 2.2)
        kit.part(act, f'Freight{idx}', leaf, t, pivot=(0, -.597, .145), turn=(87, 0, 0))


def install(kit):
    duffle(kit)
    luggage(kit)
    counters(kit)
    van(kit)
    cabin_chests(kit)
    cupboards(kit)
    baggage_carts(kit)
    freight(kit)
    tools(kit)
    archive(kit)
    assert sorted(a['inspection'] for a in kit.actions if 'inspection' in a) == list(range(1, 67))

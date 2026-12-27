"""Fit the local opening-night study to its surveyed wall bays, in metres."""
from copy import deepcopy
from math import dist, pi, radians

# Door order and IDs are stable. Adjacent leaves use a common clear span and head.
# The centre is measured along the bay's axis, east or north.
PROCESSION = (2.8, 3.04)
GALLERY = (1.8, 2.55)
FREIGHT = (1.5, 2.34)
PRIVATE = (1.16, 2.34)
BAYS = [
    (0, PROCESSION), (-11.5, GALLERY), (0, PROCESSION), (-11.5, GALLERY),
    (0, PROCESSION), (9.5, GALLERY), (19.5, GALLERY), (9.5, GALLERY),
    (-20.5, GALLERY), (-9.5, GALLERY), (-20.5, FREIGHT), (-4.5, GALLERY),
    (13.5, FREIGHT), (-13.5, FREIGHT), (-7.5, FREIGHT), (-3.475, FREIGHT),
    (7.5, FREIGHT), (20.2, PRIVATE), (1.5, GALLERY), (13.5, FREIGHT),
    (11.5, FREIGHT), (15, FREIGHT), (-8.5, PRIVATE), (-5.5, PRIVATE),
    (16.5, FREIGHT), (-7, GALLERY), (-1.2, GALLERY), (3.9, GALLERY),
    (8, GALLERY), (15.5, FREIGHT), (-7, GALLERY), (-1.2, GALLERY),
    (7.5, GALLERY), (11.5, FREIGHT), (15.5, FREIGHT), (2.5, GALLERY),
    (7.5, GALLERY), (12, PRIVATE), (16, PRIVATE), (2.5, GALLERY),
]
# Turn into each private room, keeping the clear aisle on the latch side.
SWING = {18: 90, 23: 90, 24: 90, 38: 90, 39: -90}

# Indices address the linked instances in the original survey. Keep their order
# so existing inspection references and moving-node names remain stable.
PLACEMENTS = {
    # Free the orchid axis and the café's north entrance.
    17: (-14.1, -3.08, 0), 26: (24.4, -.85, 0), 29: (15.17, 17.25, 0),
    28: (-5.83,-8.88,0), 30: (-3.9, -5.16, 0), 31: (-17.55, 6.57, 0), 32: (-12.45, 6.57, 0),
    33: (13.73, 5.62, 0), 35: (11.22, -.62, 0),
    # Keep both crossed aisles in the shop and café open.
    40: (4.84, -16.52, 0), 42: (12.28, -6.14, -90), 43: (9.37, -9.49, 180),
    44: (-8.92, -9.28, 180), 45: (-13.57, -5.42, 0),
    46: (-9.1, -5.42, 0), 47: (-13.57, -8.54, 0),
    48: (-20.46, -8.5, 90), 49: (-18.15, -4.52, 0), 50: (-20.12, -4.75, 0),
    # Keep drawer banks on uninterrupted walls and their pulls facing the aisle.
    51: (9.52, 9.32, 0), 53: (9.03, 17.23, 0), 56: (5.67, 17.44, 0),
    57: (-7.5, 19.44, 0), 58: (-13.5, 19.42, 0), 59: (19, 17.44, 0),
    60: (-13.5, 16.73, 0), 61: (-5.71, 16.5, -90),
    62: (12.87, 17.27, 0), 63: (18.53, 11.14, 0), 64: (18.53, 15.14, 0),
    65: (21.51, 11.63, -90), 66: (21.61, 16.12, -90),
    # Four consignments around a clear cross aisle. Stage the fifth on the quay.
    68: (-22.82, 16.08, 0), 69: (-21.12, 16.08, 0), 70: (-28.65, 11.34, 0),
    71: (-22.23, 11, 0), 72: (-19.42, 16.08, 0), 73: (-11.30, 13.99, 0),
    74: (-9.02, 13.99, 0), 93: (-14.52, -12.7, 0),
}


def middle(span):
    return tuple((a+b)/2 for a,b in zip(span['a'], span['b']))


def refit(site):
    """Resize both wall ends around every opening, including their corner returns."""
    site['walls'] = [w for w in site['walls'] if w['kind'] != 'display']
    assert len(site['doors']) == len(BAYS)
    for door, (centre, (width, head)) in zip(site['doors'], BAYS):
        axis = int(door['a'][0] == door['b'][0])
        for end, neighbour, sign in [('a','b',-1), ('b','a',1)]:
            wall, = [w for w in site['walls'] if w[neighbour]==door[end]
                     and w['a'][1-axis]==w['b'][1-axis]]
            wall[neighbour][axis] = door[end][axis] = centre+sign*width/2
            assert wall['a'][axis] < wall['b'][axis]
        door['head'] = head
    for index,(x,y,angle) in PLACEMENTS.items():
        site['props'][index].update(x=x, y=y, angle=angle)


def hang_art(parts):
    """Move complete works including inlaid curves, which have world-space origins."""
    from mathutils import Matrix, Vector
    starts = [i for i,o in enumerate(parts) if o.name.split('.')[0]=='Frame']
    # North wall in Prints, the Orchid recess, the reverse hang in Prints,
    # and two studies by the reading table. Leave the labs to their shelving.
    locations = [(x,10,-1,.105) for x in (-22.63,-18.34,-15.85,-13.45,-11.05,-8.65)]
    locations += [(19.5,-10,1,.13)]
    locations += [(x,6,1,.105) for x in (-17.55,-12.45)]
    locations += [(11.67,10,-1,.105),(9.52,10,-1,.105),(-24,8,1,.13)]
    assert len(locations)==len(starts)
    for i,(start,(x,y,side,thickness)) in enumerate(zip(starts,locations)):
        group = parts[start:start+(31 if parts[start+2].data.body.endswith('I V') else 18)]
        scale = .78
        setback = side*(thickness+.0375*scale)
        angle = pi if i in (7,8) else 0
        if i==11:  # West return, facing down the gallery aisle.
            x, angle = x+setback, pi/2
        else:
            y += setback
        move = (Matrix.Translation((x,y,2.09 if i in (9,10) else 1.91))
                @ Matrix.Rotation(angle,4,'Z')
                @ Matrix.Scale(scale,4) @ Matrix.Translation(-group[0].matrix_world.translation))
        for obj in group:
            obj.matrix_world = move @ obj.matrix_world
    # The three round studies in Soundings must also fit between the two doors.
    drums = [i for i,o in enumerate(parts) if o.name.startswith('Drum') and abs(o.dimensions.x-2.74)<.001]
    assert len(drums)==3
    ribs = [o for o in parts if o.name.split('.')[0]=='Hull rib']
    bays = [sum(v[0] for v in o.bound_box)/8 for o in ribs]
    assert len(bays)==6
    for i,left,right in zip(drums,bays[1:4],bays[2:5]):
        # Centre each porthole between the vaulted ribs, with its back
        # still seated on the face of the wall.
        move = (Matrix.Translation(((left+right)/2,5.815,3.63))
                @ Matrix.Diagonal((.72,1,.72,1))
                @ Matrix.Translation(-parts[i].matrix_world.translation))
        for obj in parts[i:i+55]:
            obj.matrix_world = move @ obj.matrix_world
    for obj,y in zip([o for o in parts if o.name.startswith('Marine clocks')], (.75,2.14,3.53)):
        obj.location.y = y


def crowns(site, high, rooms):
    """Mitre a continuous brass picture rail at each room's own ceiling height."""
    import bpy
    from mathutils import Vector
    from vesper import section
    original = [o for o in high if o.name.split('.')[0]=='Cornice']
    brass = original[0].active_material

    def add(name, path, h, loop):
        # Both edges are inside the room. The rear edge beds into the plaster.
        verts,faces = [],[]
        for p,normal in path:
            for distance,alt in ((.085,-.27),(.166,-.27),(.166,-.155),(.085,-.155)):
                verts.append((*tuple(p+distance*normal),h+alt))
        for i in range(len(path) if loop else len(path)-1):
            for j in range(4):
                a,b = i*4,((i+1)%len(path))*4
                k = (j+1)%4
                faces.append((a+j,a+k,b+k,b+j))
        if not loop:
            faces.extend([(3,2,1,0),(4,5,6,7)])
        mesh = bpy.data.meshes.new(name)
        mesh.from_pydata(verts,[],faces)
        mesh.materials.append(brass)
        mesh.update()
        section(5).objects.link(bpy.data.objects.new(name,mesh))

    for key, room in rooms.items():
        if key=='entry':  # Full-height motor track in the low wind lobby.
            continue
        pts = list(map(Vector,room['poly']))
        normals = [(b-a).normalized().orthogonal() for a,b in zip(pts,pts[1:]+pts[:1])]
        path = []
        for i,p in enumerate(pts):
            a,b = normals[i-1],normals[i]
            path.append((p,(a+b)/(1+a.dot(b))))
        add('Cornice | '+room['name'],path,room['h'],True)
    # Preserve the outside frieze, including the loading and café entrances.
    for span in site['walls']+site['doors']:
        if len(span['rooms'])!=1 or span['rooms']==['entry']:
            continue
        room = rooms[span['rooms'][0]]
        a,b = (Vector(span[k]) for k in ('a','b'))
        n = (b-a).normalized().orthogonal()
        if n.dot(Vector(room['center'])-a)>0:
            a,b,n = b,a,-n
        add('Frieze',[(a,n),(b,n)],room['h'],False)
    return original


def revise(site):
    """One-time conversion of the editable local scene. No new Studio dependencies."""
    if 'head' in site['doors'][0]:
        return
    import bpy
    from vesper import section
    old = deepcopy(site)
    refit(site)
    low, caps, high = (list(section(n).objects) for n in (3,4,5))
    hang_art(high)
    rooms = {r['id']:r for r in site['rooms']}
    paints = {k:bpy.data.objects[r['name']+' | ceiling'].active_material for k,r in rooms.items()}

    def finish(obj, span):
        # Opposite faces can belong to galleries with different paint. Use
        # material indices on the existing faces instead of overlay planes.
        from mathutils import Vector
        if len(span['rooms'])!=2:
            return
        obj.data = obj.data.copy()
        for key in span['rooms']:
            direction = Vector(rooms[key]['center'])-Vector(middle(span))
            material = paints[key]
            if material.name not in obj.data.materials:
                obj.data.materials.append(material)
            for poly in obj.data.polygons:
                if abs(poly.normal.y)>.99 and (obj.rotation_euler.to_matrix()@poly.normal).xy.dot(direction)>0:
                    poly.material_index = obj.data.materials.find(material.name)

    def near(seq, name, pos):
        result, = [o for o in seq if o.name.split('.')[0]==name and dist(o.location.xy,pos)<.001]
        return result

    def stretch(obj, span, old_span):
        obj.location.xy = middle(span)
        obj.dimensions.x += dist(span['a'],span['b'])-dist(old_span['a'],old_span['b'])

    # The three former freestanding sign supports had no function in the tour.
    cut = crowns(site,high,rooms)
    for i, previous in enumerate(old['walls']):
        pos = middle(previous)
        parts = [near(low,n,pos) for n in ('Panelled dado','Skirt','Dado pinstripe','Dado rail')]
        if previous['kind']=='glass':
            finish(near(high,'Window head',pos),previous)
        else:
            parts.append(near(high,'Upper wall',pos))
        if previous['kind']=='display':
            cut.extend(parts+[caps[i]])
            continue
        span = site['walls'][i]
        for obj in parts:
            stretch(obj,span,previous)
            if obj.name.startswith(('Panelled dado','Upper wall')):
                finish(obj,span)
        # Section cuts are hidden in the full scene so use their source spans.
        cap = caps[i]
        assert abs(cap.dimensions.x-dist(previous['a'],previous['b'])-.045)<.001
        cap.location.xy = middle(span)
        cap.dimensions.x = dist(span['a'],span['b'])+.045

    for i,(door,prev) in enumerate(zip(site['doors'],old['doors']),1):
        pos, h = middle(prev), door['head']
        for end in ('a','b'):
            for seq in (low,high):
                jamb = near(seq,'Jamb',prev[end])
                jamb.location.xy = door[end]
                if seq is high:
                    jamb.dimensions.z = h-1.1
                    jamb.location.z = (h+1.1)/2
        for name in ('Sill','Sill inlay'):
            stretch(near(low,name,pos),door,prev)
        header = near(high,'Architrave',pos)
        header.location.z = h+header.dimensions.z/2
        # Cover both jamb tops. Seat the plaster strictly above the exposed
        # brass soffit so the two never compete for the same underside.
        header.location.xy = middle(door)
        header.dimensions.x = dist(door['a'],door['b'])+.137
        if i==1:
            lintel = near(high,'Lintel',middle(old['doors'][1])).copy()
            section(5).objects.link(lintel)
            lintel.location.xy = middle(door)
        else:
            lintel = near(high,'Lintel',pos)
            lintel.location.xy = middle(door)
        roof = max(rooms[k]['h'] for k in door['rooms'])
        underside = h+.077
        # Use one assignment. A second axis write before a depsgraph update
        # would restore the original width of the evaluated mesh.
        lintel.dimensions = (dist(door['a'], door['b'])+.018,lintel.dimensions.y,roof-underside)
        lintel.location.z = (roof+underside)/2
        finish(lintel,door)

    for obj in list(section(5).objects):
        if obj.name.startswith(('Upper wall','Lintel','Window head')):
            # Straight butt joints need square ends, particularly where one
            # room has a lower ceiling and the roof behind it is exposed.
            obj.modifiers.clear()
        if obj.name=='Goods door':
            obj.location.y = 13.5
        if obj.name.startswith('Goods jamb'):
            obj.location.x *= .945/1.24
        if obj.name.startswith(('Enamel sign','Display board','Roller shutter','Service fascia')):
            cut.append(obj)
        if obj.type=='FONT' and obj.data.body!='V E S P E R':
            cut.append(obj)
    for obj in set(cut):
        bpy.data.objects.remove(obj,do_unlink=True)
    for before,after in zip(old['props'],site['props']):
        obj, = [o for o in section(7).objects if dist(o.location.xy,(before['x'],before['y']))<.001]
        obj.location.xy = after['x'],after['y']
        obj.rotation_euler.z = radians(after['angle'])
    bpy.context.view_layer.update()

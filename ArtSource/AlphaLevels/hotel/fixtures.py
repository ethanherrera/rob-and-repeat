"""In-memory ROB-116 adaptations of the packed Maravelle master.

Keep the Studio metre axes up to the layout boundary. In local coordinates
a cabinet faces -Y, its hinge runs along Z and a trunk hinge along X.
"""
from collections import defaultdict
from math import pi

import bmesh
import bpy
from mathutils import Matrix, Vector

from layout import BAR, HEIGHT, LIFT, vec

INK, WOOD, OAK = '102B36', 'A75937', '603432'
BRASS, GOLD, WINE = 'D79546', 'FFCA65', '812137'
JADE, PINE = '0C6768', '163C3B'


def point(obj, x, y, z):
    return vec(*(obj.matrix_world @ Vector((x, y, z))))


def direction(obj, x, y, z):
    # Float32 quadrant rotations leave tiny residual components at 90°.
    axis = obj.matrix_world.to_quaternion() @ Vector((x, y, z))
    return vec(*(0 if abs(c) < .0001 else c for c in axis))


def islands(mesh):
    """The Studio kit packs loose primitives into linked meshes."""
    bm = bmesh.new()
    bm.from_mesh(mesh)
    bm.verts.index_update()
    for v in bm.verts:
        if v.tag:
            continue
        v.tag = True
        group = [v]
        for p in group:
            for e in p.link_edges:
                q = e.other_vert(p)
                if not q.tag:
                    q.tag = True
                    group.append(q)
        lo = Vector([min(p.co[i] for p in group) for i in range(3)])
        hi = Vector([max(p.co[i] for p in group) for i in range(3)])
        yield [p.index for p in group], (lo+hi)/2, hi-lo
    bm.free()


def split(obj, classify):
    """Keep original bevels, materials and pulls on every separated component.

    Classifier returns a moving part name, 'body' for fixed parts, or None
    for a solid primitive to be replaced with hollow joinery.
    """
    groups = defaultdict(set)
    for indices, pos, size in islands(obj.data):
        key = classify(*pos, *size)
        if key:
            groups[key].update(indices)
    result = {}
    for key, keep in groups.items():
        piece = obj.copy()
        piece.name = obj.name+' '+key
        obj.users_collection[0].objects.link(piece)
        bm = bmesh.new()
        bm.from_mesh(obj.data)
        bmesh.ops.delete(bm, geom=[v for v in bm.verts if v.index not in keep],
                         context='VERTS')
        piece.data = obj.data.copy()
        bm.to_mesh(piece.data)
        bm.free()
        result[key] = piece
    # Keep the original transform as the reference for local measurements.
    obj.data = bpy.data.meshes.new(obj.name+' origin')
    return result


class Joinery:
    """Assemble small bevelled panels in the reference object's local axes."""

    def __init__(self):
        self.bm = bmesh.new()
        self.paints = []

    def panel(self, x, y, z, w, d, h, paint):
        assert min(w, d, h) > 0
        if paint not in self.paints:
            self.paints.append(paint)
        transform = Matrix.Translation((x,y,z)) @ Matrix.Diagonal((w,d,h,1))
        verts = bmesh.ops.create_cube(self.bm, size=1, matrix=transform)['verts']
        for vert in verts:
            for face in vert.link_faces:
                face.material_index = self.paints.index(paint)

    def drum(self, y, length, radius, paint):
        if paint not in self.paints:
            self.paints.append(paint)
        matrix = Matrix.Translation((0,y,.526)) @ Matrix.Rotation(pi/2,4,'X')
        verts = bmesh.ops.create_cone(self.bm, cap_ends=True, segments=32,
            radius1=radius, radius2=radius, depth=length, matrix=matrix)['verts']
        for vert in verts:
            for face in vert.link_faces:
                face.material_index = self.paints.index(paint)

    def make(self, ref, name, bevel=.003):
        mesh = bpy.data.meshes.new(name)
        for code in self.paints:
            mesh.materials.append(bpy.data.materials['Swatch_'+code])
        self.bm.to_mesh(mesh)
        self.bm.free()
        obj = bpy.data.objects.new(name, mesh)
        bpy.context.scene.collection.objects.link(obj)
        obj.matrix_world = ref.matrix_world if hasattr(ref, 'matrix_world') else ref
        if bevel:
            edge = obj.modifiers.new('Rounded edge', 'BEVEL')
            edge.width, edge.segments = bevel, 1
        return obj


def recess(shell, cutter, origin, axis, depth):
    """Mill a single shell before the bevel pass, then verify the empty depth."""
    bpy.context.view_layer.update()
    tool = cutter.make(shell, 'Recess tool', bevel=0)
    cut = shell.modifiers.new('Recess', 'BOOLEAN')
    cut.operation = 'DIFFERENCE'
    cut.solver = 'EXACT'
    cut.object = tool
    # The shells are separate rounded prisms. Bake just the subtraction.
    edges = [m for m in shell.modifiers if m.type == 'BEVEL']
    for m in edges:
        m.show_viewport = False
    bpy.context.view_layer.update()
    graph = bpy.context.evaluated_depsgraph_get()
    shell.data = bpy.data.meshes.new_from_object(shell.evaluated_get(graph))
    shell.modifiers.remove(cut)
    bpy.data.objects.remove(tool, do_unlink=True)
    for m in edges:
        m.show_viewport = True
    bpy.context.view_layer.update()
    hit, p, _, _ = shell.ray_cast(origin, axis)
    assert hit and abs((p-Vector(origin)).length-depth)<.001, (shell.name, p)


def stair_surfaces(scene):
    """Separate the coloured caps from the solid risers on all three flights."""
    for obj in [o for o in scene.objects if o.name.startswith('Switchback')]:
        mesh = obj.data
        count = 0
        for ids, (x,y,z), (w,d,h) in islands(mesh):
            if abs(w-1.465) < .001 and abs(h-.22) < .001:
                # A 290 mm going. Avoid adjacent side-face overlap and stop
                # the oak 50 mm below the walking face, inside the 56 mm cap.
                for i in ids:
                    v = mesh.vertices[i].co
                    v.y = y + (v.y-y)*.289/d
                    if v.z > z:
                        v.z -= .05
                count += 1
            elif abs(w-3.1) < .001 and abs(h-.19) < .001:
                # The last oak step also intersected the landing's top face.
                for i in ids:
                    v = mesh.vertices[i].co
                    if v.z > z:
                        v.z -= .017
            elif abs(w-1.486) < .001 and abs(z-1.772) < .001:
                # Last left cap terminates at the landing bullnose.
                for i in ids:
                    v = mesh.vertices[i].co
                    if v.y > y:
                        v.y = 1.104
        assert count == 20
        mesh.update()


def slab_edges(scene):
    """Give each visible finish its own face on the two shaft reveals.

    Studio cuts the plate, its inset brass strip and the tile course to the
    same rectangle. In first person all three edges are seen from inside the
    stair. Seat the tile on the structure and project the strip by 12 mm.
    """
    for obj in scene.objects:
        if obj.name.startswith('Terrazzo'):
            for v in obj.data.vertices:
                p = v.co
                if abs(p.z + .055) < .0001:
                    p.z = -.096
                elif min(abs(p.z+.2485),abs(p.z+.1975)) < .0001:
                    for axis, bounds in enumerate((((-6.08,-2.92),(7.43,10.57)),
                                                   ((12.74,15.18),(11.82,15.73)))):
                        for start, end in bounds:
                            if abs(p[axis]-start) < .0001:
                                p[axis] += .012
                            elif abs(p[axis]-end) < .0001:
                                p[axis] -= .012
            obj.data.update()
        elif obj.name.startswith(('Carpet','Border')):
            # Stop the landing mat just short of the long gallery runner.
            if (3 < obj.matrix_world.translation.z < 8 and
                    abs(obj.bound_box[0][1]+obj.bound_box[6][1]-22.094) < .001):
                for v in obj.data.vertices:
                    v.co.y = 11.457-(11.457-v.co.y)*.74
                obj.data.update()
        elif obj.name.startswith(('Portals and illuminated','Rising sun lintel')):
            # End the portal below the upper floor finish.
            if obj.matrix_world.translation.z < 10:
                for v in obj.data.vertices:
                    if v.co.z > 3.25:
                        v.co.z = 3.25 + (v.co.z-3.25)*.72
                obj.data.update()
        elif obj.name.startswith('Ocean Drive'):
            for ids, (x,y,z), (w,d,h) in islands(obj.data):
                if abs(y+.596) < .001 and abs(d-1.43) < .001 and abs(h-.16) < .001:
                    # Coral fascia sits exactly between the cream slab and
                    # the brass lip, including the rounded ends of each bay.
                    level = round(z/HEIGHT)*HEIGHT
                    for i in ids:
                        v = obj.data.vertices[i].co
                        v.z = level-(.227 if v.z > z else .337)
                elif abs(abs(x)-12.25)<.001 and abs(w-.717) < .001:
                    for i in ids:
                        obj.data.vertices[i].co.x += .015 if x > 0 else -.015
                elif abs(z-14.54)<.001 and abs(d-4.692)<.001:
                    for i in ids:
                        v = obj.data.vertices[i].co
                        if v.z < z:
                            v.z = 14.483
            obj.data.update()


def restrained_type(scene):
    """One brass marquee at the entrance. Engraved destinations on the cab rail."""
    plain = bpy.data.curves.new('Engraving', 'FONT').font
    remove = []
    for obj in scene.objects:
        name = obj.name
        if name.startswith('Hall crest'):
            remove.append(obj)
        elif name.startswith('Lift key bezel'):
            obj.scale = (.377,.046,.236)
            obj.location.yz = (1.07,1.331)
        elif name.startswith('Lift key panel'):
            obj.scale = (.36,.055,.22)
            obj.location.yz = (1.023,1.331)
        elif name.startswith('Lift button light'):
            obj.scale = (.044,.044,.009)
            obj.location.y = .941
        elif name.startswith('Lift button'):
            obj.scale = (.066,.066,.052)
            obj.location.y = .971
        elif obj.type == 'FONT':
            if name.startswith('Lift to '):
                obj.data.font = plain
                obj.data.body = obj.data.body.title()
                obj.data.size = .05
                obj.data.extrude = .001
                obj.location.yz = (.993,1.387)
            elif obj.data.body == 'M A R A V E L L E' and obj.location.y < -3:
                obj.data.font = plain
                obj.data.size = .245
                obj.data.extrude = .004
                obj.location.y = -3.167
                backing = Joinery()
                backing.panel(0,-3.111,2.748,2.85,.062,.313,BRASS)
                backing.panel(0,-3.15,2.748,2.816,.023,.286,INK)
                backing.make(Matrix.Identity(4),'Marquee enamel')
            else:
                remove.append(obj)
    bpy.data.batch_remove(ids=remove)
    assert sum(o.type == 'FONT' for o in scene.objects) == 13


class Actions:
    def __init__(self, layout):
        self.data = layout
        self.data['actions'] = []
        self.moving = {}

    def part(self, node, objects, **motion):
        assert node not in self.moving and objects
        self.moving[node] = objects
        return dict(node=node, **motion)

    def action(self, label, at, parts, kind='lid', inspection=None, **opts):
        if inspection:
            original = self.data['inspections'][inspection-1]
            label = label or original['label']
            opts['inspection'] = inspection
        assert label and len(label) < 34
        self.data['actions'].append(dict(label=label, at=at, radius=2.1,
                                         kind=kind, parts=parts, **opts))

    def room_doors(self, scene, floors):
        by_id = {o['door']:o for o in scene.objects if o.get('door')}
        for board in floors:
            for door in board['doors']:
                key, name = door['id'], door['name']
                obj = by_id[key]
                x, y, z = door['x'], door['y'], HEIGHT*board['id']
                dx, dy = (0,1) if door['vertical'] else (1,0)
                # Clear the brass threshold and lintel by 3 mm.
                obj.location, obj.scale = (x,y,.046), (1,.61,.98)
                if name.isnumeric():
                    name = 'Room '+name
                    # A full-width pocket would pass through the end wall of
                    # the suite. Stack two leaves on parallel tracks instead.
                    follower = obj.copy()
                    obj.users_collection[0].objects.link(follower)
                    obj.location.xy = x-.374,y-.046
                    follower.location.xy = x+.374,y+.046
                    obj.scale.xy = follower.scale.xy = (.506,.281)
                    # Only the leading panel carries pulls.
                    panels = split(follower,lambda a,b,c,w,d,h: 'body' if abs(b)<.09 else None)
                    leaves = []
                    for panel, suffix, travel in ((obj, '', 1.54), (panels['body'],'Rear',.792)):
                        px, py = panel.location.xy
                        leaves.append(self.part('Hotel'+key+suffix,[panel],slide=vec(travel,0,0),
                            box=dict(center=vec(px,py,z+1.231),size=vec(.769,.061,2.37))))
                    at = vec(x-.624,y,z+1.153)
                else:
                    if key == 'D13':
                        name = 'Laundry'
                    leaves = [self.part('Hotel'+key,[obj],slide=vec(1.54*dx,1.54*dy,0),
                        box=dict(center=vec(x,y,z+1.231),size=vec(1.519,.108,2.37),yaw=-90*dy))]
                    at = vec(x-.497*dx,y-.497*dy,z+1.153)
                self.action(name+' door',at,leaves,'door')
                if key in ('D10', 'D12'):
                    # The two recessed foyers have a short return instead of
                    # a continuous wall. Enclose the pocket behind the return.
                    end = x+1.61
                    pocket = Joinery()
                    pocket.panel((x+1.13+end)/2,y,z+1.68,end-x-1.13,.225,3.36,'28465D')
                    pocket.make(Matrix.Identity(4), name+' door pocket')
                    self.data['boxes'].append(dict(name=name+' door pocket',
                        center=vec((x+1.13+end)/2,y,z+1.68),size=vec(end-x-1.13,.225,3.36)))

    def glass_doors(self, scene):
        templates = {}
        for level in range(4):
            leaves = []
            for o in scene.objects:
                if not o.name.startswith('Sliding brass stile'):
                    continue
                if round(o.matrix_world.translation.z/HEIGHT) != level:
                    continue
                sign = -1 if o.parent.location.x < 0 else 1
                side = 'West' if sign < 0 else 'East'
                templates[sign] = o.data
                o.parent.location.x = sign*.45
                x, y = LIFT
                center = vec(x+sign*.45,y-1.257,level*HEIGHT+1.312)
                leaves.append(self.part('Car'+str(level)+side, [o], slide=vec(sign*.84,0,0),
                    box=dict(center=center, size=vec(.89,.085,2.53))))
            assert len(leaves) == 2
            # A stationary observation car awaits the visitor at each stop.
            self.action('Lift doors', vec(x,y-1.257,level*HEIGHT+1.33),
                        leaves, 'door', startOpen=True)

        for label, key, cx, half, height in (
                ('Main entrance','Main',0,1.30,2.49),
                ('Service entrance','Service',9.1495,1.24,2.34)):
            leaves = []
            for sign, side in ((-1,'West'),(1,'East')):
                obj = bpy.data.objects.new(label+' '+side,templates[sign])
                scene.collection.objects.link(obj)
                obj.scale = ((half-.008)/.89,1,height/2.54)
                x, y = cx+sign*half/2, -.209
                obj.location = (x,y,.032)
                leaves.append(self.part(key+side,[obj],slide=vec(sign*(half+.025),0,0),
                    box=dict(center=vec(x,y,.032+height/2),size=vec(half-.008,.087,height))))
            header = Joinery()
            header.panel(cx,y,height+.088,half*2,.188,.11,BRASS)
            header.panel(cx,y,(3.49+height+.143)/2,half*2,.15,3.49-height-.143,INK)
            header.make(Matrix.Identity(4),label+' header')
            self.data['boxes'].append(dict(name=label+' header',
                center=vec(cx,y,(height+.033+3.49)/2),size=vec(2*half,.19,3.49-height-.033)))
            self.action(label, vec(cx,y,1.24),leaves,'door')


    def trunk(self, obj, index):
        # Keep the original rounded, inset lid and its catches. The original
        # straps pierced the whole solid block, so wrap separate strips around
        # the new walls and across the top instead.
        groups = split(obj, lambda x,y,z,w,d,h: 'lid' if z > .57 or y < -.34 else None)
        base, lid = Joinery(), Joinery()
        base.panel(0,0,.054,1.33,.635,.066,WOOD)
        base.panel(0,0,.092,1.227,.529,.012,WINE)
        for side in (-1,1):
            base.panel(.641*side,0,.331,.048,.633,.491,WOOD)
            base.panel(0,.293*side,.331,1.236,.049,.491,WOOD)
            for strap in (-.416,.416):
                base.panel(strap,.326*side,.312,.055,.02,.525,OAK)
            lid.panel(.416*side,0,.66,.055,.673,.018,OAK)
            lid.panel(.416*side,-.343,.544,.055,.025,.225,OAK)
            base.panel(.416*side,.341,.547,.1,.024,.079,BRASS)
        base.make(obj,'Trunk lining')
        part = self.part('Trunk'+str(index), [groups['lid'],lid.make(obj,'Lid straps')],
                         pivot=point(obj,0,.334,.579),turn=direction(obj,86,0,0))
        self.action(None, point(obj,0,-.365,.48), [part], inspection=index)

    def nightstand(self, obj, index):
        # Both trays slide independently in their runners. Offset the travel
        # so the lower tray and its lining remain visible from standing height.
        def classify(x,y,z,w,d,h):
            if y < -.24:
                return 'Upper' if z > .43 else 'Lower'
            if h < .42:
                return 'body'
        pieces = split(obj, classify)
        case = Joinery()
        case.panel(0,.222,.417,.637,.036,.416,WOOD)
        case.panel(0,-.01,.226,.632,.451,.039,WOOD)
        for s in (-1,1):
            case.panel(.303*s,-.01,.428,.031,.457,.365,WOOD)
        case.panel(0,-.01,.429,.577,.44,.014,WOOD)
        case.make(obj, 'Bedside carcass')
        parts = []
        for key, z, travel in [('Upper',.522,.24),('Lower',.337,.365)]:
            tray = Joinery()
            tray.panel(0,-.019,z-.066,.548,.416,.018,WINE)
            for s in (-1,1):
                tray.panel(s*.265,-.02,z+.002,.018,.413,.122,WOOD)
            tray.panel(0,.181,z+.002,.513,.018,.122,WOOD)
            tray.panel(0,-.267,z,.042,.018,.042,BRASS)
            parts.append(self.part('Bedside'+str(index)+key,
                [pieces[key],tray.make(obj,'Drawer tray')],slide=direction(obj,0,-travel,0)))
        self.action(None,point(obj,0,-.30,.522),parts,'drawer',index)

    def cupboard(self, obj, index):
        def classify(x,y,z,w,d,h):
            if y < -.30:
                return 'Left' if x < 0 else 'Right'
            if z > 1.4:
                return 'body'
        pieces = split(obj, classify)
        case = Joinery()
        case.panel(0,.286,.704,1.614,.051,1.402,PINE)
        case.panel(0,-.018,.06,1.61,.58,.112,PINE)
        case.panel(0,-.018,1.357,1.61,.58,.07,PINE)
        case.panel(0,-.009,.73,.06,.53,1.216,PINE)
        for z in (.484,.911):
            case.panel(0,.004,z,1.515,.508,.039,WOOD)
            case.panel(0,-.253,z,1.507,.009,.021,BRASS)
        parts = []
        for s, name in ((-1,'Left'),(1,'Right')):
            case.panel(s*.782,-.025,.73,.05,.568,1.232,PINE)
            parts.append(self.part('Cupboard'+str(index)+name, [pieces[name]],
                pivot=point(obj,s*.756,-.342,.72),turn=vec(0,0,-s*92)))
        case.make(obj,'Lined shelves')
        self.action(None,point(obj,0,-.39,.79),parts,inspection=index)

    def desk(self, obj):
        split(obj,lambda x,y,z,w,d,h: None if abs(z-.729)<.001 else 'body')
        case = Joinery()
        case.panel(0,.27,.733,1.476,.048,.2,OAK)
        for s in (-1,1):
            case.panel(s*.72,-.025,.732,.04,.54,.2,OAK)
        case.make(obj,'Desk runners')
        tray = Joinery()
        tray.panel(0,-.302,.733,1.38,.04,.173,OAK)
        tray.panel(0,-.023,.66,1.36,.518,.025,WINE)
        tray.panel(0,.221,.738,1.36,.025,.134,WOOD)
        for s in (-1,1):
            tray.panel(s*.667,-.035,.738,.027,.49,.134,WOOD)
            tray.panel(s*.093,-.344,.739,.026,.057,.023,BRASS)
        tray.panel(0,-.373,.739,.21,.023,.026,GOLD)
        part = self.part('WritingDrawer',[tray.make(obj,'Writing drawer')],slide=direction(obj,0,-.395,0))
        self.action(None,point(obj,0,-.391,.739),[part],'drawer',15)

    def suitcase(self, obj):
        # The red upper case is accessible. The lower case supports it and the
        # green case stands upright alongside. Leave the brass frame intact.
        def classify(x,y,z,w,d,h):
            if -.55 < x < .1 and .79 < z < 1.19 and abs(y) < .24:
                return None
            return 'body'
        split(obj,classify)
        # Place the top case squarely on the rack, independently of the cart
        # yaw. Its short lid now swings on one world axis.
        pivot = obj.matrix_world @ Vector((-.222,-.003,.779))
        ref = Matrix.Translation(pivot)
        body, lid = Joinery(), Joinery()
        rose = 'D64742'
        body.panel(0,0,.018,.564,.358,.036,rose)
        body.panel(0,0,.038,.51,.308,.01,WINE)
        for s in (-1,1):
            body.panel(.27*s,0,.126,.024,.354,.187,rose)
            body.panel(0,.166*s,.126,.521,.025,.187,rose)
            for x in (-.176,.176):
                body.panel(x,.183*s,.115,.034,.013,.208,OAK)
                lid.panel(x,.186*s,.264,.034,.018,.083,OAK)
            lid.panel(.176*s,-.197,.221,.053,.019,.065,BRASS)
            lid.panel(.176*s,0,.311,.034,.361,.013,OAK)
            lid.panel(.069*s,0,.336,.018,.034,.064,BRASS)
        body.panel(0,-.182,.19,.56,.012,.017,INK)
        body.make(ref,'Valet case lining')
        lid.panel(0,0,.263,.567,.361,.085,rose)
        lid.panel(0,0,.216,.51,.298,.012,WINE)
        lid.panel(0,0,.37,.161,.034,.026,OAK)
        lid.panel(0,-.194,.212,.079,.025,.049,GOLD)
        part = self.part('ValetCase',[lid.make(ref,'Valet case lid')],
            pivot=vec(*(pivot+Vector((0,.183,.22)))),turn=vec(87,0,0))
        self.action('Suitcase',vec(*(pivot+Vector((0,-.206,.214)))),[part],inspection=1)

    def counter(self, obj, desk):
        # Both pulls face +Y. The reception drawer opens on the staff side.
        # The smaller tray fits between the console's existing brass columns.
        if desk:
            g = split(obj,lambda x,y,z,w,d,h: 'shell' if abs(h-.902)<.001 else 'body')
            cutter = Joinery()
            cutter.panel(0,.29,.796,1.04,.66,.246,INK)
            recess(g['shell'],cutter,(0,.7,.796),(0,-1,0),.74)
            index, width, y, z, name = 2, 1.01, .505, .796, 'Reception'
        else:
            index, width, y, z, name = 3, .509, .27, .779, 'Console'
            cabinet = Joinery()
            cabinet.panel(0,-.249,z,.562,.028,.211,WOOD)
            cabinet.panel(0,0,z-.095,.562,.5,.024,WOOD)
            for s in (-1,1):
                cabinet.panel(.268*s,0,z,.026,.5,.195,WOOD)
            cabinet.make(obj,'Lost property cabinet')
        tray = Joinery()
        tray.panel(0,y,z,width,.036,.21 if desk else .16,OAK)
        tray.panel(0,y-.259,z-.067,width-.031,.483,.019,WINE)
        tray.panel(0,y-.481,z,width-.034,.022,.128,WOOD)
        for s in (-1,1):
            tray.panel((width/2-.02)*s,y-.246,z,.022,.458,.13,WOOD)
            tray.panel(.072*s,y+.033,z,.021,.043,.022,BRASS)
        tray.panel(0,y+.059,z,.184,.019,.021,GOLD)
        part = self.part(name+'Tray',[tray.make(obj,name+' drawer')],slide=direction(obj,0,.373,0))
        self.action('Reception drawer' if desk else 'Lost property drawer',
                    point(obj,0,y+.069,z),[part],'drawer',index)

    def washer(self, obj, key):
        def classify(x,y,z,w,d,h):
            if h > 1:
                return 'shell'
            if z < .94:
                return 'door'
            return 'controls'
        groups = split(obj, classify)
        cutter = Joinery()
        cutter.drum(-.21,.872,.346,'384554')
        recess(groups['shell'],cutter,(0,-.72,.526),(0,1,0),.946)
        # The steel drum has a recessed back, rolled rings and three lifters.
        drum = Joinery()
        for y,radius,paint in ((.211,.344,'596269'),(.198,.301,'384554'),
                               (.185,.261,'676D72'),(.172,.151,'262B32')):
            drum.drum(y,.016,radius,paint)
        drum.panel(0,-.153,.199,.086,.547,.051,'A2AAA2')
        for s in (-1,1):
            drum.panel(.325*s,-.153,.526,.057,.547,.086,'596269')
        drum.panel(.358,-.56,.526,.043,.076,.134,'FCF4DC.005')
        drum_parts = split(drum.make(obj,'Drum liner'),
            lambda x,y,z,w,d,h: 'pull' if y < -.5 else 'body')
        part = self.part('Washer'+key,[groups['door'],drum_parts['pull']],
            pivot=point(obj,-.402,-.548,.526),turn=vec(0,0,98))
        self.action('Laundry drum' if key=='Center' else key+' washer',
                    point(obj,.358,-.599,.526),[part],inspection=11 if key=='Center' else None)

    def vanity(self, obj, key):
        def classify(x,y,z,w,d,h):
            if abs(h-.461)<.001:
                return None
            if y < -.30:
                return 'Left' if x < 0 else 'Right'
            return 'body'
        pieces = split(obj, classify)
        base = Joinery()
        base.panel(0,0,.139,1.136,.584,.043,PINE)
        base.panel(0,0,.555,1.136,.584,.046,PINE)
        base.panel(0,.265,.345,1.132,.044,.38,PINE)
        base.panel(0,.021,.377,.047,.566,.338,PINE)
        parts = []
        for sign, side in ((-1,'Left'), (1,'Right')):
            base.panel(.55*sign,0,.345,.037,.582,.38,PINE)
            parts.append(self.part('Vanity'+key+side, [pieces[side]],
                pivot=point(obj,.533*sign,-.332,.348), turn=vec(0,0,-sign*90)))
        base.make(obj,'Vanity cabinet')
        self.action('Vanity cabinet',point(obj,.219,-.37,.464),parts)

    def strongbox(self, scene):
        door = scene.objects['Penthouse strongbox / Door']
        handle = scene.objects['Penthouse strongbox / Handle']
        part = self.part('SafeDoor',[door,*door.children_recursive],
                         pivot=point(door,0,0,0),turn=vec(0,0,-100))
        self.action(None,point(handle,0,.06,0),[part],inspection=12)


def prepare_actions(scene, floors, data):
    stair_surfaces(scene)
    slab_edges(scene)
    restrained_type(scene)
    actions = Actions(data)
    actions.room_doors(scene, floors)
    actions.glass_doors(scene)
    actions.strongbox(scene)
    kits = defaultdict(list)
    for obj in scene.objects:
        if obj.type == 'MESH':
            kits[obj.data.get('kit_id')].append(obj)
    # Face the pool and clear the stair pier with the leaf both open and shut.
    for cabinet in kits['hutch']:
        if cabinet.matrix_world.translation.z > 10:
            cabinet.location.xy = BAR
            cabinet.rotation_euler.z = -pi/2
    for basin in kits['vanity']:
        if abs(basin.location.x)>10:
            basin.rotation_euler.z += pi
    bpy.context.view_layer.update()

    def nearest(obj, candidates):
        at = obj.matrix_world.translation
        def score(i):
            p = data['inspections'][i-1]['at']
            return (p['x']-at.x)**2 + (p['y']-at.z)**2 + (p['z']-at.y)**2
        return min(candidates, key=score)

    for o in kits['chest']:
        actions.trunk(o,nearest(o,(4,5,8,9,10,13,16)))
    for o in kits['nightstand']:
        actions.nightstand(o,nearest(o,range(19,26)))
    for o in kits['hutch']:
        actions.cupboard(o,nearest(o,(14,18)))
    actions.desk(kits['write'][0])
    actions.suitcase(kits['bell'][0])
    actions.counter(kits['reception'][0], True)
    actions.counter(scene.objects['Orchid console'], False)
    machines = sorted(kits['washer'], key=lambda o:o.location.x)
    for obj, key in zip(machines, ('West','Center','East')):
        actions.washer(obj,key)
    for obj, key in zip(sorted(kits['vanity'],key=lambda o:o.location.x),
                        ('Palm','Hibiscus','Blue','Spa')):
        actions.vanity(obj,key)
    bpy.context.view_layer.update()
    return actions.moving

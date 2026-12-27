"""Build Vesper's moving joinery on the realized Blender scene, in metres.

A local frame has +X along the front, -Y towards the visitor and +Z up. Keep
the editable, linked Studio furniture intact on disk. Only the exported scene
gets recesses, hardware, moving parts and the single exterior wordmark.
"""
from collections import defaultdict
from math import atan2, cos, degrees, dist, radians, sin
from mathutils import Vector

import bpy
from museum_layout import DRAWERS, vec
from museum_rooms import SWING

BRASS, GOLD, INK, OAK = 'C7833E', 'FFBD55', '0E1823', '925B3F'
TEAL, SEA, STEEL, GLASS = '164549', '237A77', '294956', '7CCADD'


def base(obj):
    return obj.name.split('.')[0]


def paint(code):
    name = 'Swatch_' + code
    mat = bpy.data.materials.get(name)
    if mat is None:
        mat = bpy.data.materials.new(name)
        rgb = [int(code[i:i+2], 16)/255 for i in (0, 2, 4)]
        mat.diffuse_color = tuple(c**2.2 for c in rgb) + (1,)
        if mat.node_tree:
            for shader in mat.node_tree.nodes:
                if shader.type=='BSDF_PRINCIPLED':
                    shader.inputs['Base Color'].default_value = mat.diffuse_color
    return mat


class Frame:
    def __init__(self, x, y, angle):
        self.x, self.y, self.angle = x, y, angle
        self.c, self.s = cos(radians(angle)), sin(radians(angle))

    def local(self, obj):
        x, y, z = obj.matrix_world.translation
        x, y = x-self.x, y-self.y
        return x*self.c+y*self.s, y*self.c-x*self.s, z

    def at(self, x, y, h):
        return vec(self.x+x*self.c-y*self.s, h, self.y+x*self.s+y*self.c)

    def slide(self, x, y):
        return dict(slide=vec(x*self.c-y*self.s, 0, x*self.s+y*self.c))

    def hinge(self, x, y, h, yaw):
        return dict(pivot=self.at(x, y, h), turn=vec(0, yaw, 0))


class Joinery:
    """Batch each rigid assembly into one small, multi-material mesh."""
    def __init__(self, frame):
        self.frame = frame
        self.verts, self.faces, self.codes = [], [], []

    def board(self, color, x, y, h, width, depth, height):
        assert min(width, depth, height) > 0, (color, width, depth, height)
        start = len(self.verts)
        for k in (-1, 1):
            for i, j in ((-1,-1), (1,-1), (1,1), (-1,1)):
                self.verts.append((x+i*width/2, y+j*depth/2, h+k*height/2))
        for face in ((3,2,1,0), (4,5,6,7), (0,1,5,4), (1,2,6,5), (2,3,7,6), (3,0,4,7)):
            self.faces.append(tuple(start+i for i in face))
        self.codes.extend([color]*6)

    def build(self, name):
        mesh = bpy.data.meshes.new(name)
        mesh.from_pydata(self.verts, [], self.faces)
        palette = dict.fromkeys(self.codes)
        for code in palette:
            palette[code] = len(mesh.materials)
            mesh.materials.append(paint(code))
        mesh.polygons.foreach_set('material_index', [palette[c] for c in self.codes])
        mesh.update()
        obj = bpy.data.objects.new(name, mesh)
        obj.location = self.frame.x, self.frame.y, 0
        obj.rotation_euler.z = radians(self.frame.angle)
        bpy.context.scene.collection.objects.link(obj)
        return obj

    def shell(self, color, x, y, w, d, lo, hi, t, top=True):
        """Empty carcass. The open side faces local -Y, with an optional top."""
        self.board(color, x, y, lo+t/2, w, d, t)
        if top:
            self.board(color, x, y, hi-t/2, w, d, t)
        height = hi-lo-(2 if top else 1)*t
        h = lo+t+height/2
        for sign in (-1, 1):
            self.board(color, x+sign*(w-t)/2, y, h, t, d, height)
        self.board(color, x, y+(d-t)/2, h, w-2*t, t, height)
        if not top:
            self.board(color, x, y-(d-t)/2, h, w-2*t, t, height)

    def pull(self, x, y, z, width, side=-1):
        for s in (-1, 1):
            self.board(BRASS, x+s*(width/2-.018), y+side*.017, z, .024, .044, .024)
        self.board(GOLD, x, y+side*.044, z, width, .023, .023)


def fit_wall_joints(objects):
    """Trim the Studio end allowance only at straight butt joints.

    Soundings and the other angled corners still need their returns. At a
    straight seam, two different paints were fighting over the same 55–60 mm
    strip, particularly at the two-tone junction west of the lab window.
    """
    ends = defaultdict(list)
    for obj in objects:
        allowance = {'Panelled dado': .06, 'Upper wall': .055, 'Lintel': .018, 'Window head': 0}.get(base(obj))
        if allowance is None:
            continue
        axis = obj.matrix_world.to_3x3().col[0].normalized()
        half = (obj.dimensions.x-allowance)/2
        for side in (-1, 1):
            end = obj.location + side*axis*half
            key = (base(obj)=='Panelled dado', round(end.x,4), round(end.y,4))
            ends[key].append((obj,axis*side,allowance/2))
    shift = defaultdict(lambda: Vector((0,0,0)))
    trims = defaultdict(float)
    for runs in ends.values():
        for obj, direction, extra in runs:
            if any(direction.dot(other)<-.9999 for _,other,_ in runs):
                shift[obj] -= direction*(extra/2)
                trims[obj] += extra
    for obj, trim in trims.items():
        obj.location += shift[obj]
        obj.dimensions.x -= trim
    print(len(trims), 'wall and lintel meshes trimmed to straight joints', flush=True)


def quiet_signs(objects):
    # The gilded entrance marquee is bolted to the front fascia. Remove all
    # other text including the repeated door headers, lab numbers and decals.
    cut = {'Enamel sign', 'Display board', 'Rental sign', 'Dock lane',
           'Quay mosaic', 'Enamel tide', 'Consignment slip', 'Gallery notice',
           'Service fascia', 'Colour card', 'Walk border', 'Works bay'}
    sign, = [o for o in objects if base(o)=='Rental sign']
    keep = []
    for obj in objects:
        if obj.type == 'FONT':
            if obj.data.body != 'V E S P E R' or obj.location.z < 3:
                continue
        if base(obj) in cut:
            continue
        # Three pickup markers on the quay and a second circle on the
        # vestibule carpet used to sit below now-removed floor lettering.
        if base(obj)=='Hoop' and 0 < obj.location.z < .05 and 2.2 < obj.dimensions.x < 3.1:
            continue
        if base(obj)=='Compass rose' and obj.dimensions.x > 2 and obj.dimensions.z < .02:
            continue
        if base(obj) == 'Drum' and dist(obj.location.xy, sign.location.xy) < .62:
            continue
        if base(obj) in ('Noticeboard','WallClock'):
            # The office kits are now centred on solid south walls.
            obj.location.y += .105-min((obj.matrix_world@Vector(v)).y for v in obj.bound_box)%1
        if base(obj) == 'Cube' and obj.active_material.name == 'Swatch_7CCADD':
            # Keep a narrow flat at the edge of each thin, beveled sheet.
            for mod in obj.modifiers:
                if mod.type == 'BEVEL':
                    mod.width = min(mod.width, .36*min(obj.dimensions))
        keep.append(obj)
    words = [o for o in keep if o.type == 'FONT']
    assert len(words) == 1 and abs(words[0].dimensions.y-.31) < .01
    fascia, = [o for o in keep if base(o)=='Museum sign']
    # Mount the 31 cm channel letters flush to the south face of the fascia.
    words[0].location.y = fascia.location.y-(fascia.dimensions.y+words[0].dimensions.z)/2
    return keep


class Museum:
    def __init__(self, objects, level):
        self.objects = quiet_signs(objects)
        self.groups = defaultdict(list)
        for obj in self.objects:
            self.groups[base(obj)].append(obj)
        # The Belljaw's 23 ivory collars shared their end planes with
        # the darker vertebral cores. Seat those cores inside their collars.
        collars = self.groups['Vertebral collar']
        for bone in self.groups['Centrum']:
            ring = min(collars, key=lambda o: dist(o.location, bone.location))
            axis = bone.location-ring.location
            assert abs(axis.length-(bone.dimensions.z-ring.dimensions.z)/2)<.0001
            bone.location += axis.normalized()*.007
            bone.dimensions.z -= .006
        self.removed = set()
        self.moving = {}
        self.level = level
        self.actions = level['actions'] = []

    def action(self, label, kind, at, inspection=None):
        assert len(label) < 34
        a = dict(label=label, at=at, kind=kind, radius=2.2 if kind=='door' else 1.9, parts=[])
        if inspection:
            a['inspection'] = inspection
        self.actions.append(a)
        return a

    def part(self, action, name, pieces, **motion):
        assert name not in self.moving and pieces
        self.moving[name] = pieces
        action['parts'].append(dict(node=name, **motion))

    def doors(self, site):
        heights = {r['id']: r['h'] for r in site['rooms']}
        for i, door in enumerate(site['doors'], 1):
            a, b = door['a'], door['b']
            x, y = (a[0]+b[0])/2, (a[1]+b[1])/2
            angle = degrees(atan2(b[1]-a[1], b[0]-a[0]))
            frame = Frame(x, y, angle)
            header, = [o for o in self.groups['Architrave'] if dist(o.location.xy, (x,y)) < .002]
            lintel, = [o for o in self.groups['Lintel'] if dist(o.location.xy,(x,y))<.002]
            assert abs(lintel.dimensions.x-dist(a,b))<.001,(i,lintel.dimensions.x,dist(a,b))
            head = header.location.z-header.dimensions.z/2
            roof = max(heights[r] for r in door['rooms'])
            self.level['boxes'].append(dict(name='Lintel', center=frame.at(0,0,(head+roof)/2),
                                            size=vec(dist(a,b), roof-head, header.dimensions.y),
                                            yaw=-angle))
            assert abs(head-door['head']) < .001
            rooms = set(door['rooms'])
            freight = 'dock' in rooms
            staff = rooms & {'walk','prep','store','lab','office','files','staff','bell'}
            private = i in SWING or 'store' in rooms
            color = STEEL if freight else TEAL if staff else '4A2524' if private else '142E4B'
            powered = i in (1,3)
            label = ('Loading doors' if freight else 'Museum doors' if powered
                     else 'Office door' if i in (18,38,39) else 'Restroom door' if i==24
                     else 'Cloakroom door' if i==23 else 'Staff doors' if staff else 'Gallery doors')
            hinged = i in SWING
            hinge = -1 if i==38 else 1
            width = dist(a,b)-.152 if hinged else dist(a,b)/2-.076
            latch = -hinge*(width/2-.114) if hinged else 0
            action = self.action(label, 'door', frame.at(latch, 0, 1.08))
            if powered:
                action['autoClose'] = True
                motor = Joinery(frame)
                for face in (-1,1):
                    motor.board(STEEL,0,face*.198,head+.051,5.55,.081,.116)
                    motor.board(INK,0,face*.252,head+.049,.286,.051,.083)
                    motor.board(SEA,0,face*.282,head+.046,.127,.012,.027)
                self.objects.append(motor.build('Entrance drive'))
            leaves = ((hinge,'L'),) if hinged else ((-1,'L'),(1,'R'))
            for side, suffix in leaves:
                mid = 0 if hinged else side*(.004+width/2)
                height = head-.055
                centre = .044+height/2
                part = Joinery(frame)
                board = part.board
                # Framed glazing, or a recessed opaque panel for private rooms.
                st = min(.10, width*.15)
                bottom = .77 if freight else .63 if staff else .46
                top = head-.155
                for s in (-1, 1):
                    board(color, mid+s*(width-st)/2, 0, centre, st, .072, height)
                clear = width-2*st
                board(color, mid, 0, (.044+bottom)/2, clear, .068, bottom-.044)
                board(color, mid, 0, (head-.011+top)/2, clear, .068, head-.011-top)
                board(color if private or freight else GLASS, mid, 0, (top+bottom)/2,
                      clear, .022, top-bottom)
                for h in (bottom, top):
                    board(BRASS, mid, 0, h, clear+.01, .079, .035)
                if freight or private:
                    for h in ([.96,1.24,1.52,1.80,2.08] if freight else [top-.24,top-.18,top-.12]):
                        board(INK, mid, 0, h, clear*.88, .033, .022)
                elif not staff:
                    board(BRASS, mid, 0, top-.27, clear, .035, .023)
                    board(BRASS, mid, 0, top-.135, .021, .035, .25)
                for face in (-1, 1):
                    board(BRASS, mid, face*.039, .153, width-.024, .012, .14)
                    if hinged:
                        board(BRASS, latch, face*.042, 1.08, .064, .021, .151)
                        board(BRASS, latch, face*.058, 1.08, .032, .059, .035)
                        board(GOLD, latch+hinge*.052, face*.082, 1.08, .145, .027, .027)
                        for h in (.28,1.15,head-.28):
                            board(BRASS, side*(width/2-.015), face*.038,h,.031,.015,.114)
                        continue
                    handle = side*(st/2+.005)
                    for h in (.92,1.24):
                        board(BRASS, handle, face*.051, h, .035, .046, .035)
                    board(GOLD, handle, face*.08, 1.08, .027, .031, .365)
                name = f'Portal{i}{suffix}'
                box = dict(center=frame.at(mid,0,centre), size=vec(width,height,.08),yaw=-angle)
                motion = (frame.hinge(hinge*width/2,0,0,SWING[i]) if hinged
                          else frame.slide(side*(width+.021), 0))
                self.part(action, name, [part.build(name+'Joinery')], box=box, **motion)

    def fittings(self, frame, *names, w=2, d=2):
        return [o for n in names for o in self.groups[n]
                if abs(frame.local(o)[0]) < w/2+.025 and abs(frame.local(o)[1]) < d/2+.09]

    def crates(self, frame, i, front):
        box, = self.fittings(frame, 'Transit box')
        self.removed.add(box)
        body = Joinery(frame)
        body.shell('CF8E4D', 0, 0, 1.287, 1.189, .03, 1.232, .065, top=False)
        body.board(OAK, 0, 0, .103, 1.149, 1.053, .024)
        # At the north parapet the south side faces a tree. Mount that
        # crate's latch on the west cheek, hinged about its east edge.
        west = frame.y > 21
        latch = Frame(frame.x,frame.y,-90) if west else frame
        edge = .657 if west else .677
        clasp = Joinery(latch)
        clasp.board(OAK, 0, front*(.615 if west else .622), 1.111, .20,
                    .035 if west else .062, .119)
        clasp.board(INK, 0, front*(edge-.016), 1.107, .18, .024, .125)
        self.objects.append(clasp.build('Catch plate'))
        self.objects.append(body.build('Packing crate'))
        lid = Joinery(frame)
        lid.board('CF8E4D', 0, 0, 1.285, 1.286, 1.189, .097)
        hardware = Joinery(latch)
        hardware.board(OAK, 0, front*(edge-.037), 1.266, .13, .035, .112)
        hardware.board(BRASS, 0, front*(edge-.012), 1.227, .11, .024, .192)
        hardware.pull(0, front*edge, 1.24, .22, front)
        pieces = self.fittings(frame, 'Strap','Compass rose','Batten','Corner block')
        move = []
        for o in pieces:
            if base(o) == 'Corner block':
                o.dimensions.z = 1.132
                o.location.z = .605
            elif base(o) == 'Strap' and o.dimensions.z > .5:
                o.dimensions.z = 1.135
                o.location.z = .6
                o.location.y = frame.y+front*.648
            elif base(o) == 'Compass rose':
                o.location.z += .012
                move.append(o)
            elif o.location.z > 1.1:
                if base(o) == 'Strap':
                    o.location.z += .004
                move.append(o)
        assert len(move) == 5
        action = self.action('Transit crate', 'lid', latch.at(0, front*(edge+.044), 1.24), i)
        self.part(action, f'Crate{i}', [lid.build('Strapped lid'), hardware.build('Catch'), *move],
                  pivot=latch.at(0, -front*(.69 if west else .64), 1.171),
                  turn=vec(0,0,-83) if west else vec(-front*83,0,0))

    def glass_case(self, frame, i):
        glass = [o for o in self.fittings(frame, 'Cube', w=.58, d=.59)
                 if o.location.z > 1.1]
        assert len(glass) == 13, (len(glass), i)
        cap = Joinery(frame)
        cap.board(BRASS, 0, -.275, .952, .54, .024, .036)
        cap.pull(0, -.286, .952, .165)
        action = self.action('Exhibit case', 'lid', frame.at(0, -.33, .952), i)
        self.part(action, f'Glass{i}', [cap.build('Canopy catch'), *glass],
                  pivot=frame.at(0, .277, .899), turn=vec(74,0,0))

        # Open the independent lower cupboard as well as the glass hood.
        plinth = [o for o in self.fittings(frame, 'Cube',w=.58,d=.59) if .14<o.location.z<.82]
        assert len(plinth)==5
        self.removed.update(o for o in plinth if o.dimensions.x>.1)
        body = Joinery(frame)
        body.shell('751B35',0,.008,.55,.534,.104,.90,.03)
        body.board('071A22',0,.006,.444,.498,.469,.024)
        self.objects.append(body.build('Pedestal cabinet'))
        action = self.action('Pedestal doors','lid', frame.at(0,-.308,.477))
        for side, suffix in ((-1,'L'),(1,'R')):
            knob, = [o for o in plinth if o.dimensions.x<.1 and side*frame.local(o)[0]>0]
            leaf = Joinery(frame)
            leaf.board('071A22',side*.127,-.274,.477,.249,.031,.65)
            leaf.board('751B35',side*.127,-.291,.477,.231,.008,.628)
            self.part(action,f'Pedestal{i}'+suffix,[knob,leaf.build('Pedestal front')],
                      **frame.hinge(side*.251,-.288,0,-side*85))

    def lockers(self, frame, i, f):
        w, d = f['w'], f['d']
        pieces = self.fittings(frame, 'Enamel panel','Clothes locker','Tag','Pull', w=w,d=d)
        body = Joinery(frame)
        for j in range(4):
            x = (j-1.5)*w/4
            local = [o for o in pieces if abs(frame.local(o)[0]-x)<.15]
            container, = [o for o in local if base(o)=='Clothes locker']
            self.removed.add(container)
            width = container.dimensions.x
            body.shell(STEEL, x, .012, width, d-.024, .009,1.983,.032)
            for h in (.32, 1.57):
                body.board('688C8F', x, .012, h, width-.06, d-.073, .033)
            body.board(BRASS, x, 0, 1.467, width-.057,.025,.025)
            action = self.action('Locker', 'lid', frame.at(x+.135,-d/2-.06,1.005),
                                 i if j==1 else None)
            self.part(action, f'Locker{i}P{j}', [o for o in local if o!=container],
                      **frame.hinge(x-(width-.042)/2, -d/2-.02, 0, 84))
        self.objects.append(body.build('Locker compartments'))

    def counters(self, frame, i, f):
        """Reuse each drawer face, card, holder and finger pull on a real tray."""
        w, d = f['w'], f['d']
        bench, = self.fittings(frame, 'Workbench', w=w, d=d)
        faces = self.fittings(frame, 'Drawer', w=w, d=d)
        faces.sort(key=lambda obj: (abs(frame.local(obj)[0]), -obj.location.z))
        hardware = self.fittings(frame, 'Card holder', 'Card', 'Finger pull', w=w,d=d)
        assert len(faces) in (2,4,6)
        body = Joinery(frame)
        self.removed.add(bench)
        width, depth, _ = bench.dimensions
        body.shell('164549' if f['type']=='basin' else '4A2524', 0, .016,
                   width, depth-.032, .146,.927,.032)
        if len(faces) > 2:
            body.board(OAK, 0, .016, .558, width-.065, depth-.101, .019)
        for x in sorted({round(frame.local(o)[0],4) for o in faces})[1:]:
            body.board(OAK, x-(faces[0].dimensions.x+.068)/2, .016,
                       .55, .025, depth-.103, .717)
        self.objects.append(body.build('Counter carcass'))
        for j, face in enumerate(faces):
            x,y,z = frame.local(face)
            bits = [o for o in hardware if abs(frame.local(o)[0]-x)<.01 and abs(o.location.z-z)<.08]
            assert len(bits) == 3
            drawer = Joinery(frame)
            depth_in = min(.61, depth-.092)
            drawer.shell('C6905D', x, y+.025+depth_in/2, face.dimensions.x-.069, depth_in,
                         z-face.dimensions.z*.41, z+.018, .021, top=False)
            # The outer fronts retain their original pulls, attached by short brass lugs.
            for sign in (-1,1):
                drawer.board(BRASS, x+.105*sign, y-.041, z-.051, .018, .04, .023)
            action = self.action('Counter drawer' if f['type'] in ('hire','books','ticket','coffee')
                                 else 'Drawer', 'drawer', frame.at(x,y-.097,z-.051),
                                 i if j==0 and f['type']!='ticket' else None)
            self.part(action, f'Tray{i}P{j}', [face, *bits, drawer.build('Wooden tray')],
                      **frame.slide(0,-min(.405,depth_in*.71)))
        if f['type']=='ticket':
            register, = self.groups['Register']
            self.removed.add(register)
            body = Joinery(frame)
            body.shell(STEEL, -.85, 0, .77,.52,1.043,1.283,.032)
            self.objects.append(body.build('Till shell'))
            till = Joinery(frame)
            till.board(SEA,-.85,-.268,1.16,.714,.035,.165)
            till.shell(INK,-.85,-.052,.677,.412,1.09,1.2,.015,top=False)
            for x in (-1, -.85, -.7):
                till.board(STEEL,x,-.052,1.147,.011,.383,.085)
            till.pull(-.85,-.285,1.16,.22)
            action = self.action('Cash drawer','drawer',frame.at(-.85,-.33,1.16),i)
            action['register'] = True
            self.part(action,'CashDrawer',[till.build('Till tray')], **frame.slide(0,-.382))

    def travel_case(self, frame, i):
        # The wall-backed case has a fixed top and two short outward doors.
        self.removed.update(self.groups['Travel case'])
        body = Joinery(frame)
        body.shell(INK, 0,.023,1.1,.994,.025,1.58,.078)
        body.board(STEEL, 0,0,.04,1.14,1.057,.08)
        body.board(BRASS, 0,-.525,.086,1.13,.014,.024)
        for z in (.54, 1.04):
            body.board(STEEL, 0,.023,z,.952,.893,.056)
            body.board('792434', 0,.023,z+.034,.91,.855,.018)
        self.objects.append(body.build('Fitted travel case'))
        action = self.action('Travel case','lid',frame.at(0,-.59,1.144),i)
        action['radius'] = 2.2
        for side, name in ((-1,'TravelDoor'),(1,'TravelRight')):
            leaf = Joinery(frame)
            leaf.board(STEEL,side*.237,-.51,.79,.466,.071,1.382)
            leaf.board(TEAL,side*.237,-.549,.79,.385,.011,1.28)
            for z in (.33,1.28):
                leaf.board(BRASS,side*.448,-.55,z,.055,.024,.15)
            for z in (1.064,1.224):
                leaf.board(BRASS,side*.052,-.57,z,.029,.05,.029)
            leaf.board(GOLD,side*.052,-.596,1.144,.026,.027,.19)
            self.part(action,name,[leaf.build('Travel case door')],
                      **frame.hinge(side*.471,-.545,0,-side*89))

    def key_cabinet(self, frame, i):
        # Recess the original pegboard behind paired, glazed, brass-framed doors.
        self.removed.update(self.groups['Key cabinet'])
        board = self.fittings(frame, 'Key board','Tide tag','Drum',w=1.27,d=.38)
        assert len(board)==21, len(board)
        for obj in board:
            obj.location.x += .222
        body = Joinery(frame)
        body.shell('4A2524', 0,0,1.27,.38,.015,1.77,.046)
        body.board(TEAL,0,.036,1.19,1.19,.11,.891)
        body.board(OAK,0,0,.726,1.187,.33,.052)
        body.board(OAK,0,0,.344,1.187,.33,.037)
        self.objects.append(body.build('Key cabinet shell'))
        action = self.action('Key cabinet','lid',frame.at(0,-.255,1.22),i)
        for side, suffix in ((-1,'L'),(1,'R')):
            leaf = Joinery(frame)
            x = .3*side
            for sign in (-1,1):
                leaf.board(OAK,x+sign*.265,-.202,.886,.066,.041,1.684)
            leaf.board(TEAL,x,-.2,.4,.468,.036,.71)
            leaf.board(GLASS,x,-.2,1.208,.464,.007,.891)
            for z in (.759,1.685):
                leaf.board(BRASS,x,-.202,z,.465,.043,.06)
            leaf.board(GOLD,side*.036,-.246,1.22,.027,.055,.225)
            self.part(action,'KeyDoor'+suffix,[leaf.build('Key door')],
                      **frame.hinge(.599*side,-.225,0,-side*85))

    def archive(self, frame, i, f):
        """Slide each shallow archival tray out of its original colored sleeve."""
        boxes = self.fittings(frame,'Acid-free box',w=f['w'],d=f['d'])
        tags = self.fittings(frame,'Card','Card ink',w=f['w'],d=f['d'])
        assert len(boxes)==8 and len(tags)==16
        rack = Joinery(frame)
        for j, obj in enumerate(sorted(boxes,key=lambda o: frame.local(o))):
            x, y, z = frame.local(obj)
            w = obj.dimensions.x
            self.removed.add(obj)
            from alpha_export import swatch
            color = swatch(obj.active_material)
            # The sleeve holds up the existing lid while the tray is out.
            tray = Joinery(frame)
            for side in (-1,1):
                rack.board(color, x+side*(w-.022)/2, y, z-.014, .022,.472,.328)
            rack.board(color,x,y+.225,z-.014,w-.045,.023,.329)
            tray.shell('C6905D', x,y-.012,w-.058,.43,z-.174,z-.041,.015,top=False)
            tray.board(color, x,y-.222,z-.034,w-.05,.03,.278)
            extension = max(0, f['d']/2-.265)
            if extension:
                tray.board(color, x, y-.235-extension/2, z-.034, w-.056, extension+.004, .268)
            tray.pull(x,y-.237-extension,z-.098,.171)
            pair = [t for t in tags if abs(frame.local(t)[0]-x)<.01 and abs(t.location.z-z)<.05]
            assert len(pair)==2
            for tag in pair:
                tag.location.y -= frame.c*extension
            action = self.action('Archive tray','drawer',frame.at(x,y-.28-extension,z-.098),
                                 i if j==3 else None)
            self.part(action,f'Archive{i}P{j}',[tray.build('Archive tray'),*pair],
                      **frame.slide(0,-.344))
        self.objects.append(rack.build('Archive sleeves'))

    def office(self, frame, i):
        # Only the solid dummy plinth inside the desk is removed. Its three
        # separate original game meshes already include pulls, bottoms and rails.
        import bmesh
        desk, = self.fittings(frame,'Desk')
        # Square the swivel chair to the desk so the archive trays behind it
        # still have a full standing aisle with all the cabinets open.
        chair, = self.fittings(frame,'SwivelChair')
        chair.rotation_euler.z = radians(180)
        chair.location.xy = frame.x+.18, frame.y+.31
        mesh = desk.data.copy()
        desk.data = mesh
        bm = bmesh.new()
        try:
            bm.from_mesh(mesh)
            plug = {v for face in bm.faces if mesh.materials[face.material_index].name.startswith(
                'Swatch_163C3B') for v in face.verts}
            assert len(plug)==24
            bmesh.ops.delete(bm,geom=list(plug),context='VERTS')
            bm.to_mesh(mesh)
            mesh.update()
        finally:
            bm.free()
        body = Joinery(frame)
        body.shell(TEAL,-.827,.469,.459,.691,.107,.706,.021)
        self.objects.append(body.build('Desk drawer frame'))
        for j in (1,2,3):
            drawer, = self.fittings(frame,'DeskDrawer'+str(j))
            x,y,h = frame.local(drawer)
            end = Joinery(frame)
            end.board('694333',x,y+.61,h,.375,.018,.123)
            action = self.action('Desk drawer','drawer',frame.at(x,y-.05,h+.027),
                                 i if j==3 else None)
            self.part(action,f'Desk{i}P{j}',[drawer,end.build('Back rail')],**frame.slide(0,-.379))

    def filing(self, frame, i):
        cabinet, = self.fittings(frame,'FilingCabinet')
        self.removed.add(cabinet)
        # The game filing cabinet is a single baked mesh with a solid core.
        # Preserve the enamel colors and face spacing, with four empty runners.
        cx, cy, _ = cabinet.location
        frame = Frame(cx,cy,180)
        body = Joinery(frame)
        body.shell('66817B',0,0,.47,.655,.029,1.263,.022)
        body.board(TEAL,0,0,.041,.442,.619,.082)
        for j in range(4):
            h = .219+.295*j
            if j:
                body.board(STEEL,0,0,h-.1475,.433,.65,.017)
            tray = Joinery(frame)
            tray.shell('66817B',0,-.018,.396,.598,h-.116,h+.049,.015,top=False)
            tray.board('758B80',0,-.337,h,.417,.038,.273)
            tray.board('58656C',0,-.364,h+.044,.152,.018,.069)
            tray.board('EDDFBC',0,-.374,h+.044,.125,.008,.042)
            tray.pull(0,-.356,h-.042,.153)
            action = self.action('Filing drawer','drawer',frame.at(0,-.40,h-.042),
                                 i if j==3 else None)
            self.part(action,f'File{i}P{j}',[tray.build('File tray')], **frame.slide(0,-.389))
        self.objects.append(body.build('Filing cabinet shell'))

    def storage(self, survey):
        from museum_layout import inspections
        owners = []
        assert inspections(survey, owners) == self.level['inspections']
        for i, f in enumerate(owners, 1):
            frame = Frame(f['x'], f['y'], f['angle'])
            t = f['type']
            if t == 'crate':
                front = 1 if self.level['inspections'][i-1]['at']['z'] > f['y'] else -1
                self.crates(frame, i, front)
            elif t == 'case':
                self.glass_case(frame, i)
            elif t in ('lockers','cabinet'):
                self.lockers(frame, i, f)
            elif t in DRAWERS or t == 'ticket':
                self.counters(frame, i, f)
            elif t == 'rack':
                self.key_cabinet(frame, i)
            elif t == 'ruby':
                self.travel_case(frame, i)
            elif t == 'shelves':
                self.archive(frame, i, f)
            elif t == 'desk':
                if owners[i-2] is f:
                    self.filing(frame, i)
                else:
                    self.office(Frame(f['x'], f['y'], 180), i)


def assemble(survey, level, objects):
    fit_wall_joints(objects)
    bpy.context.view_layer.update()
    museum = Museum(objects, level)
    museum.doors(survey)
    museum.storage(survey)
    bpy.context.view_layer.update()
    return [obj for obj in museum.objects if obj not in museum.removed], museum.moving

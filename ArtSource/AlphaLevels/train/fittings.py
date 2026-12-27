"""Fit working doors and empty storage to the parked scene in memory.

All joinery below is in Blender metres. Only the action records change axes.
The source .blend stays editable and never receives the exporter's batches.
"""
import bmesh
import bpy
from mathutils import Vector
from math import pi
from pathlib import Path
from walkthrough import BERTH_SCALE, PARTITION_INSET, TRUNK_INSET, berth_depth, v

GOLD, BRASS, WOOD = "E8B96E", "C58D39", "693523"
INK, LINING, PINE = "192936", "163B3F", "205451"
GLASS = "Swatch_7CCADD"


def unity(p):
    return v(p[0], p[2], p[1])


def pieces(prefix):
    return sorted((o for o in bpy.context.scene.objects if o.type == 'MESH'
                   and o.name.startswith(prefix)), key=lambda o: tuple(o.matrix_world.translation))


def trim(obj, indices):
    # Studio batches consist of independent solids. Cut only the selected
    # components on a private mesh, preserving authored bevels and UVs.
    mesh = obj.data.copy()
    bm = bmesh.new()
    bm.from_mesh(mesh)
    bm.verts.ensure_lookup_table()
    bmesh.ops.delete(bm, geom=[bm.verts[i] for i in indices], context="VERTS")
    bm.to_mesh(mesh)
    bm.free()
    obj.data = mesh


class Joinery:
    """A small bevelled mesh, with the original study's enamel materials."""
    def __init__(self):
        self.coords, self.faces, self.colors = [], [], []

    def board(self, x, y, z, w, d, h, paint):
        assert min(w, d, h) > 0
        n = len(self.coords)
        for k in (-1, 1):
            for a, b in ((-1,-1), (1,-1), (1,1), (-1,1)):
                self.coords.append((x+a*w/2, y+b*d/2, z+k*h/2))
        for face in ((3,2,1,0), (4,5,6,7), (0,1,5,4), (1,2,6,5), (2,3,7,6), (3,0,4,7)):
            self.faces.append(tuple(n+i for i in face))
            self.colors.append(paint)

    def mesh(self, name, at=(0,0,0), angle=0, bevel=.004):
        mesh = bpy.data.meshes.new(name)
        mesh.from_pydata(self.coords, [], self.faces)
        palette = list(dict.fromkeys(self.colors))
        for paint in palette:
            mat = paint if paint == GLASS else "Enamel " + paint
            mesh.materials.append(bpy.data.materials[mat])
        mesh.polygons.foreach_set("material_index", [palette.index(c) for c in self.colors])
        mesh.update()
        obj = bpy.data.objects.new(name, mesh)
        bpy.context.scene.collection.objects.link(obj)
        obj.location = at
        obj.rotation_euler.z = angle
        if bevel:
            edge = obj.modifiers.new("Edge catch", "BEVEL")
            edge.width = bevel
            edge.segments = 1
        return obj

    def tray(self, x, y, bottom, w, d, h, color, wall=.025, lining=LINING):
        self.board(x, y, bottom+wall/2, w, d, wall, color)
        self.board(x, y, bottom+wall+.005, w-2*wall, d-2*wall, .01, lining)
        for sign in (-1,1):
            self.board(x+sign*(w-wall)/2, y, bottom+(h+wall)/2, wall, d, h-wall, color)
            self.board(x, y+sign*(d-wall)/2, bottom+(h+wall)/2, w-2*wall, wall, h-wall, color)


def separate_seams():
    """Keep bevelled enamel returns off the plane of the adjoining timber."""
    # These are shared datablocks. Apply each adjustment only once.
    for mesh in {o.data for o in bpy.context.scene.objects if o.type=="MESH"}:
        verts = mesh.vertices
        if mesh.name.startswith("Inlaid walls"):
            # The ends of every colour strip originally shared the same
            # cross section. Cut them back at each doorway and gangway.
            inset = {"693523":.005, "9D3242":.009, "163B3F":.012,
                     "CB4632":.017, "0F2230":.023, "E8B96E":.014,
                     "492720":.018, "EBD7AC":.009}
            assert len(verts)==2048
            for i in range(160,len(verts),8):
                block = verts[i:i+8]
                lo,hi = min(v.co.x for v in block),max(v.co.x for v in block)
                pigment = mesh.materials[mesh.polygons[(i//8)*6].material_index].name.split()[-1]
                if abs(hi-lo-.46)<.0001 or abs(hi-lo-13.46)<.0001 or abs(hi-lo-13.47)<.0001:
                    gap = inset.get(pigment,.004)
                    for vtx in block:
                        vtx.co.x += gap if vtx.co.x < (hi+lo)/2 else -gap
                if pigment=="117975" and hi-lo>13:
                    for vtx in block:
                        vtx.co.y *= .996
        elif mesh.name.startswith("Gangway • rain cover"):
            # Overhang the flexible side ribs by 2 mm on either end.
            for vert in verts:
                center = (vert.index//8-5)*.099
                vert.co.x += .002 if vert.co.x>center else -.002
        elif mesh.name.startswith("Gangway • bellows"):
            # Metal gangway tread above the ends of the timber floorboards.
            for vert in verts[:8]:
                vert.co.z += .004
        elif mesh.name.startswith(("Chassis • underframe","E-17 • traction skirt")):
            for vert in verts:
                if abs(abs(vert.co.x)-7.435)<.0001 and vert.co.z>-.36:
                    vert.co.x *= .999
        elif mesh.name.startswith("Crown • clerestory"):
            # Cut the walkway and metal rails short of the solid end cap.
            for vert in [*verts[88:112], *verts[284:308], *verts[436:]]:
                if abs(abs(vert.co.x)-7.5)<.0001:
                    vert.co.x *= .999
        elif mesh.name.startswith("Platform •"):
            # Stop the deck fascia just inside the timber end-grain.
            for vert in verts[:8]:
                vert.co.x *= .999
            for vert in verts[104:120]:
                vert.co.x *= .9995
            for vert in verts[248:256]:
                vert.co.x *= .99925


def simplify():
    # Actual place boards face the platform. Retain one Bellwick board for
    # its two bays, the locomotive identity, and the mark on the Blue 7 lid.
    # Narrow station enamel uses upright railway lettering. Keep the only
    # cabin-scale numeral on the owner's luggage badge.
    font = bpy.data.fonts.load(str(Path.home()/"projects/Rob and Repeat Studio/fonts/Barlow-SemiBold.ttf"))
    remove = []
    for obj in bpy.context.scene.objects:
        parent = obj.parent.name if obj.parent else ""
        if parent.startswith(("Signs ", "Roof waymark ")):
            remove.append(obj)
        elif obj.type == "FONT":
            x, y, z = obj.matrix_world.translation
            if parent == "Hinge • seven" and obj.data.body == "7" and obj.location.z > 0:
                obj.scale *= .45
            elif parent.startswith("E-17") and y < 0 and obj.data.body == "17":
                obj.data = obj.data.copy()
                obj.data.font = font
                obj.scale *= .344
                obj.location.y = -1.969
                obj.location.z = .48
                plate = Joinery()
                plate.board(x,-1.948,.48,.364,.036,.186,INK)
                plate.mesh("E-17 number plate")
            elif parent in ("BELLWICK","GLASSWATER","PINE ARCH","CROWN PASS") and y > -5.82:
                obj.data = obj.data.copy()
                obj.data.font = font
                obj.data.space_character = 1.18
                obj.location.y = -1.518
                obj.scale *= .56
            else:
                remove.append(obj)
        elif obj.name.startswith("Sign • BELLWICK") and obj.matrix_world.translation.x < -8:
            remove.append(obj)
        elif obj.name.startswith("Sign •"):
            obj.data = obj.data.copy()
            for vert in obj.data.vertices:
                vert.co.x *= .58
                if vert.co.z>1:
                    vert.co.z = 1.906 + (vert.co.z-1.906)*.61
        elif obj.name.startswith("Carriage livery • Parlor"):
            trim(obj, [*range(312,328),*range(640,656)])
        elif obj.name.startswith("Carriage livery • Baggage"):
            trim(obj, [*range(680,688),*range(1368,1376)])
        elif obj.name == "Mail shutter":
            trim(obj,range(88,96))
        elif obj.name.startswith("Depot • station side"):
            trim(obj,range(344,352))
        elif obj.name.startswith(("Night • carpet","Meridian • carpet","Bower • corridor",
                                  "Plum • runner","Mail • runner")):
            # Keep the woven selvedge. Use just one small woven medallion
            # per carpet instead of a line of markers down the walking route.
            assert len(obj.data.vertices)==856
            trim(obj, [*range(40,424),*range(472,856)])
        elif obj.name.startswith("Runner • berth"):
            # Remove the C1/C2/C3 mounting plates as well as the lettering.
            trim(obj, range(40,48))
        elif obj.name.startswith("Ladder"):
            mesh = obj.data
            trim(obj, range(len(mesh.vertices)-8, len(mesh.vertices)))
        elif obj.name.startswith("Stairs •"):
            # Keep treads and threshold. Remove oversized directional arrows.
            trim(obj, range(48,64))
            for vert in obj.data.vertices:
                if vert.index >= 40:
                    vert.co.z += .003
                if vert.index < 40:
                    course = vert.index // 8
                    # Separate neighbouring timber caps and the landing lip.
                    outer = .159 if course==4 else .167
                    vert.co.y = -2.148-.338*course + (.167 if vert.index%8 in (2,3,6,7) else -outer)
        elif obj.name.startswith("Valley door"):
            # The fixed mountainside is behind the ladder, never a usable exit.
            trim(obj, range(24,32))
    bpy.data.batch_remove(ids=remove)


def sleeper_landing():
    # Move the end partition with its mouldings and lamps. Shorten only the
    # adjoining screen from its free end, keeping the sliding door jamb fixed.
    wall = pieces("Partition")[-1]
    screen = pieces("Screen")[-1]
    assert abs(wall.matrix_world.translation.x-22.12) < .01
    assert abs(screen.matrix_world.translation.x-21.41) < .01
    wall.location.x -= PARTITION_INSET
    screen.scale.x *= 1-PARTITION_INSET/screen.dimensions.x
    screen.location.x -= PARTITION_INSET/2
    # Keep the whole case, stand and hinge together, clear even at 88 degrees.
    bpy.data.objects["Luggage silk"].location.x -= TRUNK_INSET
    bpy.context.view_layer.update()


class Workshop:
    def __init__(self, tour):
        self.moving = {}
        self.tour = tour
        self.actions = tour["actions"] = []
        self.used = set()

    def part(self, node, objects, slide=None, pivot=None, turn=None, box=None):
        assert node not in self.moving and node.isalnum() and node[0].isalpha()
        assert objects and not self.used.intersection(objects)
        self.moving[node] = objects
        self.used.update(objects)
        data = dict(node=node)
        if slide is not None:
            data["slide"] = unity(slide)
        else:
            data.update(pivot=unity(pivot), turn=turn)
        if box:
            data["box"] = dict(center=unity(box[0]), size=unity(box[1]))
        return data

    def action(self, label, at, parts, kind="door", index=None, radius=2.05, auto_close=False):
        data = dict(label=label, at=unity(at), radius=radius, kind=kind, parts=parts)
        if index is not None:
            data["inspection"] = index
        if auto_close:
            data["autoClose"] = True
        self.actions.append(data)

    def doors(self, geometry):
        # Reuse the two sill strips of each real slider. Frame the original
        # inset with an actual glazed opening and brass pulls on both sides.
        sliders = pieces("Bellwick slider")
        assert len(sliders) == 5
        for car, leaf in zip(geometry["cars"], sliders):
            i, name = car["id"]+1, car["name"]
            x, y = car["x"]-6.50, -2.025
            trim(leaf, range(32))
            leaf.location.x = -6.50
            leaf.location.z = .045
            stop = Joinery()
            stop.board(-.582,.079,1.158,.054,.22,2.282,WOOD)
            stop.board(-.582,-.037,1.16,.058,.027,2.27,BRASS)
            stop.board(.528,.116,1.158,.05,.124,2.27,WOOD)
            stop.board(.527,0,2.327,2.241,.159,.078,INK)
            stop.board(.527,-.082,2.316,2.239,.016,.025,GOLD)
            stop.mesh("Boarding track", (x,y,0))
            panel = self.panel(1.106, "9D3242", -.36, .56)
            obj = panel.mesh("Boarding leaf", (x,y,0))
            part = self.part(f"Board{i}", [obj, leaf], slide=(1.098,0,0),
                             box=((x,y,1.161), (1.106,.132,2.246)))
            self.action(name+" door", (x-.36,y,1.07), [part], radius=2.35)
            self.pair(f"Vestibule{i}", name+" gangway", car["x"]+7.230, 0, True)
        for i, x in enumerate(geometry["cabins"], 1):
            self.pair(f"Cabin{i}", f"Cabin {i} door", x, -.267, False)

    @staticmethod
    def panel(width, paint, handle, glass):
        panel = Joinery()
        b = panel.board
        b(0,0,.586,width,.062,1.096,paint)
        b(0,0,2.109,width,.062,.35,paint)
        b(0,0,1.534,glass,.022,.8,GLASS if paint != "67263A" else "4D9890")
        for sign in (-1,1):
            b(sign*(width+glass)/4,0,1.534,(width-glass)/2,.062,.8,paint)
            # Wrap the bead over the cut edge. Its inside face sits 11 mm
            # in front of the stile on the reveal, even at grazing angles.
            b(sign*(glass/2+.001),0,1.534,.024,.075,.791,BRASS)
            b(0,0,1.534+sign*.401,glass+.032,.081,.024,GOLD)
            b(0,sign*.034,.577,width-.123,.015,.761,WOOD)
            b(0,sign*.044,.583,width-.163,.012,.692,paint)
            b(handle,sign*.036,1.067,.102,.02,.209,INK)
            b(handle,sign*.056,1.067,.034,.027,.157,GOLD)
        return panel

    def pair(self, stem, label, x, y, gangway):
        # The two leaves stow over the existing jambs. Their glass keeps
        # visibility down the length of the train when the doors are shut.
        width = .603 if gangway else .654
        track = Joinery()
        track.board(0,0,2.332,4*width+.085,.15,.077,WOOD)
        track.board(0,0,2.295,4*width+.042,.16,.018,BRASS)
        if not gangway:
            for k in (-1,1):
                track.board(k*.658,-.084,1.159,.084,.069,2.302,WOOD)
        track.mesh("Sliding door track",(x,y,0),pi/2 if gangway else 0)
        parts = []
        for sign, suffix in ((-1,"Left"),(1,"Right")):
            offset = sign*(width/2+.002)
            panel = self.panel(width, PINE if gangway else "67263A", sign*(.09-width/2), width-.178)
            ox, oy = (x,y+offset) if gangway else (x+offset,y)
            obj = panel.mesh(label, (ox,oy,0), pi/2 if gangway else 0)
            d = sign*(width+.026)
            size = (.139,width,2.246) if gangway else (width,.139,2.246)
            parts.append(self.part(stem+suffix, [obj], slide=(0,d,0) if gangway else (d,0,0),
                                   box=((ox,oy,1.161),size)))
        self.action(label, (x,y,1.07), parts, auto_close=gangway)

    def trunks(self):
        # Each case and its lid already have a local hinge in the study.
        # Retain all clasp, corner and handle geometry. Hollow out the core.
        slots = {"hat":1, "linen":4, "jewel":5, "silk":6, "seven":8, "bullion":15, "attache":16}
        for tag, index in slots.items():
            trunk = bpy.data.objects["Trunk "+tag]
            hinge = bpy.data.objects["Hinge • "+tag]
            case, = [o for o in trunk.children if o.name.startswith("Case •")]
            lid = [o for o in hinge.children_recursive if o.type in ("MESH","FONT","CURVE")]
            assert len(case.data.vertices) == 128 and lid
            x, y, z = trunk.matrix_world.translation
            yaw = trunk.matrix_world.to_euler().z
            paint = case.data.materials[0].name.split()[-1]
            trim(case, range(24))
            low, high = Joinery(), Joinery()
            low.tray(0,0,.004,.836,.526,.224,paint,.029)
            for k in (-1,1):
                low.board(0,k*.253,.222,.85,.036,.035,GOLD)
                low.board(k*.409,0,.222,.038,.468,.035,GOLD)
                low.board(0,k*.229,.141,.764,.01,.154,LINING)
                low.board(k*.27,.264,.232,.12,.024,.036,BRASS)
                high.board(0,-.262+k*.203,.002,.71,.011,.008,BRASS)
                high.board(k*.35,-.262,.002,.012,.398,.008,BRASS)
            if tag == "seven":
                for j in range(-4,5):
                    low.board(j*.081,0,.048,.078,.422,.016,"205451")
                for k in (-1,1):
                    low.board(k*.21,0,.057,.019,.433,.009,BRASS)
            low.mesh("Empty travel case", (x,y,z), yaw)
            high.board(0,-.262,.006,.776,.461,.014,"0C3981" if tag=="seven" else LINING)
            pivot = hinge.matrix_world.translation
            lid.append(high.mesh("Lid lining",pivot,yaw,.0015))
            # Blender local X is the hinge. Its positive direction maps to a
            # Unity X or Z rotation depending on which way the handle faces.
            axis = (trunk.matrix_world.to_3x3() @ Vector((1,0,0))).normalized()
            turn = v(88*round(axis.x), 0, 88*round(axis.y))
            part = self.part("Lid"+tag.capitalize(),lid,pivot=pivot,turn=turn)
            grip = trunk.matrix_world @ Vector((0,-.319,.163))
            self.action(self.tour["inspections"][index-1]["label"],grip,[part],"lid",index)

    def duffle(self):
        # The canvas bag has two sets of straps. Keep one, straighten it
        # on its folding stand and let the zip flap carry both soft handles.
        bag = bpy.data.objects["Case • Dining duffle"]
        bag.parent.rotation_euler.z = 0
        trim(bag,range(2208,2400))
        flap = bag.copy()
        bag.users_collection[0].objects.link(flap)
        for obj, upper in ((bag,False),(flap,True)):
            bm = bmesh.new()
            bm.from_mesh(bag.data if not upper else flap.data)
            res = bmesh.ops.bisect_plane(bm, geom=bm.verts[:]+bm.edges[:]+bm.faces[:],
                    plane_co=(0,0,.061), plane_no=(0,0,1), dist=.00001,
                    clear_inner=upper,clear_outer=not upper)
            cut = [e for e in res["geom_cut"] if isinstance(e,bmesh.types.BMEdge) and e.is_boundary]
            faces = bmesh.ops.holes_fill(bm, edges=cut)["faces"]
            for face in faces:
                face.material_index = 2
            if not upper:
                top = max(faces,key=lambda f:f.calc_area())
                assert top.calc_area() > .08
                bmesh.ops.inset_individual(bm,faces=[top], thickness=.019, depth=0)
                result = bmesh.ops.extrude_face_region(bm,geom=[top])
                bmesh.ops.delete(bm,geom=[top],context='FACES_ONLY')
                bmesh.ops.translate(bm,verts=[p for p in result["geom"] if isinstance(p,bmesh.types.BMVert)],
                                    vec=(0,0,-.105))
            bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
            mesh = obj.data.copy()
            bm.to_mesh(mesh)
            bm.free()
            obj.data = mesh
        x,y,z = bag.parent.matrix_world.translation
        z += bag.location.z+.061
        flap.location.z += .001
        part = self.part("CanvasFlap",[flap],pivot=(x,y-.137,z),turn=v(-94,0,0))
        self.action("Dining duffle",(x,y+.137,z),[part],"lid",2)

    def drawers(self):
        for i, bed in enumerate(pieces("Berth"),2):
            # Retain the quilt, trim, posts and mattress above the original
            # solid plinth. A recessed box spans the two bronze pulls.
            x, y, z = bed.matrix_world.translation
            mesh = bed.data
            pulls = [p.index for p in mesh.vertices if abs(p.co.y+.421)<.019 and abs(p.co.z-.313)<.024]
            assert len(pulls)==16
            trim(bed,list(range(8))+pulls)
            frame, drawer = Joinery(), Joinery()
            frame.board(0,0,.061,2.02,.797,.108,WOOD)
            frame.board(0,.367,.316,1.91,.062,.412,INK)
            for k in (-1,1):
                frame.board(k*.96,0,.303,.1,.797,.407,WOOD)
                drawer.board(k*.639,-.421,.313,.513,.033,.04,BRASS)
                for a in (-1,1):
                    drawer.board(k*.639+a*.212,-.399,.313,.036,.052,.036,GOLD)
            drawer.tray(0,-.024,.128,1.774,.679,.305,"986543",.026)
            drawer.board(0,-.373,.3,1.809,.057,.363,WOOD)
            drawer.board(0,-.403,.422,1.717,.008,.011,GOLD)
            # Narrow the berth along the window. Move the drawer and frame
            # with the quilt, retaining the existing pull travel and height.
            y = berth_depth(y)
            bed.location.y = y
            support = frame.mesh("Bed frame",(x,y,z))
            obj = drawer.mesh("Underbed drawer",(x,y,z))
            for piece in (bed, support, obj):
                piece.scale.y = BERTH_SCALE
            part = self.part(f"Drawer{i}",[obj],slide=(0,-.264,0))
            self.action(f"Cabin {i} berth drawer",(x-.639,y-.437*BERTH_SCALE,.313),[part],"drawer",i+15)

    def pantry(self):
        pantry, = pieces("Pantry •")
        x,y,z = pantry.matrix_world.translation
        # Preserve the countertop, plates, coffee urns and metal sink.
        cut = [p.index for p in pantry.data.vertices if p.index<8 or
               (p.co.y>.414 and .1<p.co.z<.84 and abs(p.co.x)<1.64)]
        assert len(cut)==104
        trim(pantry,cut)
        frame = Joinery()
        frame.board(0,-.405,.451,3.251,.064,.87,WOOD)
        frame.board(0,0,.061,3.303,.869,.111,INK)
        for j in range(4):
            frame.board((j-1.5)*1.072,0,.489,.09,.857,.778,WOOD)
        for i,label in enumerate(("Plate cupboard","Pantry cupboards","Coffee cupboard")):
            cx = (i-1)*1.072
            frame.board(cx,0,.415,.982,.77,.033,"986543")
            frame.board(cx,.386,.415,.982,.019,.036,BRASS)
            parts = []
            for k,suffix in ((-1,"Left"),(1,"Right")):
                leaf = Joinery()
                hx = x+cx+k*.482
                leaf.board(-k*.239,0,.493,.474,.046,.745,PINE)
                leaf.board(-k*.239,.025,.455,.392,.018,.551,LINING)
                leaf.board(-k*.394,.052,.741,.123,.061,.037,GOLD)
                for h in (.242,.738):
                    leaf.board(0,.003,h,.023,.059,.092,BRASS)
                pivot = (hx,y+.427,0)
                obj = leaf.mesh(label,pivot)
                parts.append(self.part(f"Cupboard{i}{suffix}",[obj],pivot=pivot,turn=v(0,84*k,0)))
            self.action(label,(x+cx,y+.502,.741),parts,"lid",3 if i==1 else None)
        frame.mesh("Pantry shelves",(x,y,z))


    def service(self):
        # Keep wheels, brass rails and decks. Each separate case has its own
        # latch and folds away from the passenger aisle.
        carts = [o for o in pieces("Service") if len(o.data.polygons) == 158]
        assert len(carts)==2
        for cart in carts:
            x,y,z = cart.matrix_world.translation
            side = 1 if y>0 else -1
            index = 7 if y>0 else 9
            trim(cart, range(len(cart.data.vertices)-48,len(cart.data.vertices)))
            for j, paint in enumerate((PINE,"9A4327")):
                cx = x-.386+j*.748
                base, cap = Joinery(), Joinery()
                base.tray(0,0,.253,.701,.629,.362,paint)
                cap.board(0,0,.677,.701,.629,.117,paint)
                cap.board(0,0,.618,.668,.566,.011,LINING)
                for k in (-1,1):
                    base.board(k*.216,0,.433,.058,.656,.356,"492720")
                    cap.board(k*.216,0,.677,.057,.657,.127,"492720")
                    cap.board(k*.216,-side*.333,.618,.071,.017,.093,BRASS)
                base.board(0,-side*.342,.526,.209,.073,.041,GOLD)
                base.mesh("Trolley case",(cx,y,0))
                obj = cap.mesh("Trolley lid",(cx,y,0))
                part = self.part(f"Cart{index}Case{j}",[obj],pivot=(cx,y+side*.313,.617),
                                 turn=v(side*89,0,0))
                label = ("Parlor" if side>0 else "Mail")+(" green case" if j==0 else " red case")
                self.action(label,(cx,y-side*.353,.595),[part],"lid",index if j==0 else None)

    def racks(self):
        # The centre valise on each rack slides out on two runners, stopping
        # short of the through aisle. Keep the rest strapped in place.
        for rack in pieces("Mail rack"):
            x,y,z = rack.matrix_world.translation
            side = 1 if y>0 else -1
            idx = min(range(10,15), key=lambda i:
                      abs(self.tour["inspections"][i-1]["at"]["x"]-x) +
                      abs(self.tour["inspections"][i-1]["at"]["z"]-y))
            # Four posts, two rails, then the nine six-piece luggage groups.
            assert len(rack.data.vertices) == 63*8
            trim(rack,range(30*8,36*8))
            drawer = Joinery()
            drawer.tray(0,.034,.746,.763,.688,.462,WOOD,.026)
            drawer.board(0,-.317,1.062,.767,.03,.029,GOLD)
            for k in (-1,1):
                drawer.board(k*.229,-.321,.977,.053,.036,.458,"492720")
                drawer.board(k*.324,-.328,1.102,.053,.048,.096,BRASS)
                drawer.board(k*.109,-.361,1.013,.036,.093,.044,BRASS)
            drawer.board(0,-.402,1.012,.249,.038,.037,GOLD)
            drawer.board(0,.033,.815,.019,.611,.093,BRASS)
            obj = drawer.mesh("Sliding valise",(x,y,0),0 if side>0 else pi)
            part = self.part(f"Valise{idx}",[obj],slide=(0,-side*.327,0))
            self.action("Rack valise",(x,y-side*.414,1.012),[part],"drawer",idx)

    def parcels(self):
        for stand in pieces("Parcel cart"):
            x,y,z = stand.matrix_world.translation
            index = 19 if x<0 else 20
            # Two fitted parcels share one stand. Fold each lid back toward
            # the timber rail, with the paper band and clasp attached.
            trim(stand,range(len(stand.data.vertices)-16,len(stand.data.vertices)))
            for j,dx in enumerate((-.201,.201)):
                base, lid = Joinery(), Joinery()
                base.tray(0,0,1.112,.33,.73,.19,"AE825E",.019)
                lid.board(0,0,1.332,.336,.735,.058,"EBD7AC")
                for k in (-1,1):
                    base.board(0,k*.366,1.198,.048,.009,.17,WOOD)
                    lid.board(0,k*.367,1.335,.048,.014,.064,WOOD)
                lid.board(0,0,1.364,.048,.745,.009,WOOD)
                lid.board(0,.376,1.302,.064,.017,.039,GOLD)
                base.mesh("Parcel box",(x+dx,y,0))
                obj = lid.mesh("Parcel lid",(x+dx,y,0))
                part = self.part(f"Parcel{index}Lid{j}",[obj],pivot=(x+dx,y-.364,1.302),
                                 turn=v(-89,0,0))
                self.action("Parcel box",(x+dx,y+.37,1.3),[part],"lid",index if j==0 else None)


def fit(tour, geometry):
    from seating import furnish
    separate_seams()
    simplify()
    furnish(geometry)
    sleeper_landing()
    shop = Workshop(tour)
    shop.doors(geometry)
    shop.trunks()
    shop.duffle()
    shop.drawers()
    shop.pantry()
    shop.service()
    shop.racks()
    shop.parcels()
    bpy.context.view_layer.update()
    print("Copperlark",len(shop.actions),"actions",len(shop.moving),"moving parts",flush=True)
    lettering = {o.data.body:round(o.dimensions.y,3) for o in bpy.context.scene.objects if o.type=="FONT"}
    print("Retained lettering and height in metres",lettering,flush=True)
    assert set(lettering)=={"BELLWICK","PINE ARCH","GLASSWATER","CROWN PASS","7","17"}
    assert max(lettering.values()) < .16 and lettering["7"] < .085
    assert {a.get("inspection",0) for a in shop.actions}==set(range(21)), [(a["label"],a.get("inspection")) for a in shop.actions]
    return shop.moving

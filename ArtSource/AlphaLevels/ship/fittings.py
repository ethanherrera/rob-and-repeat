"""In-memory refit of AlphaShip.blend for the interactive alpha exporter."""
from collections import defaultdict
import math
import re

import bpy
import bmesh
from sundog import SOFFIT, STAIRS, vec
from cargo import center, fit_interior, islands

INK = '122133'
STEEL = '536E76'
BRASS = 'FAB632'
TRIM = 'A5CFCA'
TEAL = '12696D'
IVORY = 'FFF4DA'
TINT = {'A1':STEEL,'C7':TEAL,'H2':'7E4D31','U3':'853B62','D9':'363748'}


def split(obj, classify):
    """Partition the Studio batch by disconnected solid, retaining detail and transforms."""
    source = obj.data
    bm = bmesh.new()
    bm.from_mesh(source)
    parts = defaultdict(list)
    for island in islands(bm):
        parts[classify(*center(island))].extend(v.index for v in island)
    bm.free()
    assert None in parts, obj.name
    detached = {}
    # None keeps the original component, False discards it. Named parts move.
    for key,indices in parts.items():
        if key is False:
            continue
        saved = set(indices)
        group = bmesh.new()
        group.from_mesh(source)
        bmesh.ops.delete(group, geom=[v for v in group.verts if v.index not in saved],
                         context='VERTS')
        mesh = source.copy()
        group.to_mesh(mesh)
        group.free()
        if key is None:
            obj.data = mesh
        else:
            target = obj.copy()
            target.name = key
            target.data = mesh
            obj.users_collection[0].objects.link(target)
            detached[key] = target
    return detached


class Shapes:
    """Build a few enamel plates in Studio coordinates without scene operators."""
    def __init__(self):
        self.parts = []

    def add(self,x,y,z,w,d,h,paint):
        assert min(w,d,h)>0
        self.parts.append((x,y,z,w,d,h,paint))

    def tub(self,x,y,z,w,d,h,paint,wall=.028):
        self.add(x,y,z+wall/2,w,d,wall,INK)
        for j in (-1,1):
            self.add(x+j*(w-wall)/2,y,z+(h+wall)/2,wall,d,h-wall,paint)
            self.add(x,y+j*(d-wall)/2,z+(h+wall)/2,w-2*wall,wall,h-wall,paint)

    def mesh(self, name):
        objmesh = bpy.data.meshes.new(name)
        bm = bmesh.new()
        paints = list(dict.fromkeys(part[-1] for part in self.parts))
        for color in paints:
            objmesh.materials.append(bpy.data.materials['Enamel '+color if color!='glass' else 'Swatch_7CCADD'])
        for x,y,z,w,d,h,color in self.parts:
            for vert in bmesh.ops.create_cube(bm,size=1)['verts']:
                vert.co = (x+w*vert.co.x, y+d*vert.co.y, z+h*vert.co.z)
                for face in vert.link_faces:
                    face.material_index = paints.index(color)
        bm.to_mesh(objmesh)
        bm.free()
        obj = bpy.data.objects.new(name,objmesh)
        bpy.context.scene.collection.objects.link(obj)
        return obj


def close_seams(scene, fixed):
    # Cover the deck joints above the long sightlines. End each liner flush
    # with the stair cutouts and overlap the existing underside by 10 mm.
    for a,b,c,d in SOFFIT:
        fixed.add((a+b)/2,(c+d)/2,-.2475,b-a,d-c,.075,'427072')

    # The original steps touch only at the nosing and the grated gangway
    # has narrow slits. A steel web beneath each flight closes the light gaps.
    def web(x,w,y0,z0,y1,z1):
        plate = Shapes()
        plate.add(0,0,0,w,math.hypot(y1-y0,z1-z0),.086,STEEL)
        o = plate.mesh('Stair underside')
        o.location = (x,(y0+y1)/2,(z0+z1)/2-.067)
        o.rotation_euler.x = math.atan2(z1-z0,y1-y0)

    for x in STAIRS:
        web(x,2.39,-4,0,2,-3.2)
    web(-22.28,1.72,-5,0,2.1,5.42)
    web(-19.5,2.98,-21,-2.13,-10,-.13)

    # Trim the bridge landing to meet the top tread and white bridge deck.
    deck = scene.objects['Deckhouse | paired funnels and exterior steps'].data
    landing = [v.co for v in deck.vertices if
               any(abs(v.co.x-x)<.001 for x in (-23.565,-21.275))
               and any(abs(v.co.y-y)<.001 for y in (2.09,4.19))]
    assert len(landing)==8
    for p in landing:
        p.x = max(p.x,-23.35)
        p.y = max(p.y,2.1)
    deck.update()


def simplify(scene, fixed):
    # A single small registry name on the transom. Only working bays
    # retain an equipment number, on a riveted side plate. No route typography.
    face = next(f for f in bpy.data.fonts if 'Barlow' in f.name and 'Condensed' not in f.name)
    for o in list(scene.objects):
        if o.type!='FONT':
            continue
        if o.data.body=='S U N D O G' and o.location.y<0:
            o.location = (-36.009,0,-1.45)
            o.rotation_euler = (math.pi/2,0,-math.pi/2)
            o.data.body = 'SUNDOG'
            o.data.font = face
            o.data.size = .47
            o.scale.x = 1
        elif re.fullmatch(r'SDG \d+',o.data.body) and o.parent and o.parent.name in TINT:
            o.data.font = face
            o.data.size = .093
            o.location.y = -1.239
            x,y,z = o.parent.location+o.location
            fixed.add(x,y+.016,z,.54,.025,.133,INK)
            for d in (-1,1):
                fixed.add(x+d*.244,y+.002,z,.013,.006,.013,STEEL)
        else:
            bpy.data.objects.remove(o,do_unlink=True)
    # Keep the ladder handholds, but strip the signal boards and floor arrows.
    split(scene.objects['Boarding signals'],
          lambda x,y,z: None if z==6.82 and abs(y+5)<.6 else False)
    for name in ['Forward stair board','Load slots and drum margins']:
        bpy.data.objects.remove(scene.objects[name],do_unlink=True)
    split(scene.objects['Deck | painted lanes and twin stairwells'],
          lambda x,y,z: False if 0 < z < .03 else None)
    split(scene.objects['Lower guide marks • pipe rack'],
          lambda x,y,z: False if z < -3 else None)
    split(scene.objects['Hold | floor and sixteen treads each end'],
          lambda x,y,z: False if z == -3.18 else None)
    split(scene.objects['Overside fittings | braided mooring'],
          lambda x,y,z: False if -1.98 < z < -1.96 and y < -20 else None)


def box(x,y,z,w,d,h):
    return dict(center=vec(x,y,z), size=vec(w,d,h))


class Fittings:
    def __init__(self, data):
        self.actions = data['actions'] = []
        self.inspections = {p['label']:i for i,p in enumerate(data['inspections'],1)}
        self.moving = {}
        self.fixed = Shapes()

    def part(self, node, objs, **transform):
        assert node not in self.moving
        self.moving[node] = objs
        return dict(node=node,**transform)

    def action(self, label, kind, at, parts, replaces=None):
        action = dict(label=label,kind=kind,at=vec(*at),radius=2.2 if kind=='door' else 1.8,
                      parts=parts)
        if replaces:
            action['inspection'] = self.inspections[replaces]
        self.actions.append(action)

    def cargo_doors(self, code, front, y, z):
        # Every cargo entrance faces -X. Fold A1 farther back to keep the aft
        # stair lane open. Stop U3 just short of the roof crossover rail.
        swing = {'A1':140,'U3':80}.get(code,90)
        leaves = []
        for side,d in [('left',-1),('right',1)]:
            leaf = bpy.context.scene.objects[code+' | '+side]
            split(leaf,lambda x,y,z: False if z==1.91 else None)
            # Seat the existing cam brackets in the door skin and fasten the
            # outside bar with two short steel mounting feet.
            for v in leaf.data.vertices:
                if -.13<v.co.x<-.048:
                    v.co.x += .013
            leaf.data.update()
            # Keep the rod profile, without bevels down each long facet.
            for modifier in leaf.modifiers:
                if modifier.type=='BEVEL':
                    modifier.limit_method = 'ANGLE'
                    modifier.angle_limit = math.radians(45)
            px,py = front+.015,y+d*1.06
            leaf.location = (px-leaf.parent.location.x,py-y,.031)
            leaf.rotation_euler.z = 0
            leaf.scale = (1,.95,.982)
            hardware = Shapes()
            # Seal the daylight between the leaves. The seal moves with the left leaf.
            if d<0:
                hardware.add(px,y,z+1.317,.098,.052,2.26,INK)
            for offset in (.329,.551):
                hardware.add(px-.093,y+d*offset,z+1.2,.119,.036,.052,STEEL)
            hardware.add(px+.052,y+d*.424,z+1.2,.022,.36,.07,BRASS)
            for h in (.42,1.31,2.14):
                self.fixed.add(front-.011,y+d*1.09,z+h,.14,.096,.17,STEEL)
            node = code+side.title()
            # Pivot in the exterior hinge straps. Fit collision to the panel
            # and locking rods, without extending the pull across the jamb.
            leaves.append(self.part(node,[leaf,hardware.mesh(node+'Grip')],
                pivot=vec(front-.032,py,z),turn=vec(0,0,d*swing),
                box=box(front-.01,y+d*.515,z+1.317,.18,1.01,2.28)))
        self.action(code+' cargo doors','door',(front-.067,y-.424,z+1.2),leaves)

    def sliders(self, node, label, x, y, bottom, top, width, glass=False):
        parts = []
        h = top-bottom
        mid = (bottom+top)/2
        w = width/2
        for d,side in [(-1,'Left'),(1,'Right')]:
            center = y+d*w/2
            leaf = Shapes()
            color = IVORY if glass else TEAL
            leaf.add(x,center,bottom+.49,.078,w-.012,.98,color)
            leaf.add(x,center,top-.09,.078,w-.012,.18,color)
            for q in (-1,1):
                leaf.add(x,center+q*(w/2-.061),bottom+.4+h/2,.078,.11,h-1.16,color)
            # The insert meets the inner edges of the two 110 mm stiles.
            # Overlap here leaves coincident faces when the panel retracts.
            leaf.add(x,center,mid+.4,.028,w-2*(.061+.055),h-1.16,'glass' if glass else STEEL)
            for q in (-1,1):
                leaf.add(x+q*.047,center,bottom+.17,.018,w-.048,.19,INK)
                leaf.add(x+q*.055,y+d*.112,bottom+1.095,.038,.089,.33,INK)
                leaf.add(x+q*.079,y+d*.112,bottom+1.095,.034,.038,.24,BRASS)
            name = node+side
            parts.append(self.part(name,[leaf.mesh(name)],slide=vec(0,d*(w+.06),0),
                         box=box(x,center,mid,.192,w-.008,h)))
        self.fixed.add(x,y,top+.04,.117,width*2+.2,.075,STEEL)
        self.action(label,'door',(x,y-.11,bottom+1.095),parts)

    def lockbox(self, code, back, y, z, lid):
        x = back-.56
        self.fixed.tub(x,y,z+.20,.627,1.21,.581,TINT[code])
        # The three insets were separated by only half a millimetre.
        for v in lid.data.vertices:
            # Seat the dark strip inside the silver lip, clear of the end faces.
            if abs(v.co.y)>.63 and round(v.co.z,4) in (.7825,.8435):
                v.co.y = math.copysign(.624,v.co.y)
            if abs(v.co.z-.954)<.001 or abs(v.co.z-.964)<.0001:
                v.co.z += .004
        lid.data.update()
        grip = Shapes()
        grip.add(x-.352,y,z+.811,.059,.314,.048,BRASS)
        part = self.part(code+'Lid',[lid,grip.mesh(code+'LidGrip')],
                         pivot=vec(x+.266,y,z+.865),turn=vec(0,-83,0))
        self.action(code+' lockbox','lid',(x-.381,y,z+.811),[part],code+' lockbox')

    def rack_drawer(self,code,x,y,z,d,slot,replaces):
        # Slide a genuine open tray out of the sleeve. The lower shelf and the
        # side racks remain fixed, with the moving pull on the aisle side.
        cy = y+d*.782
        self.fixed.add(x,cy,z+1.791,.85,.576,.063,TRIM)
        self.fixed.add(x,cy+d*.26,z+1.596,.739,.039,.31,INK)
        for side in (-1,1):
            self.fixed.add(x+side*.391,cy,z+1.60,.043,.56,.32,INK)
            self.fixed.add(x+side*.328,cy,z+1.443,.042,.48,.010,STEEL)
        tray = Shapes()
        tray.tub(x,cy-d*.024,z+1.448,.72,.474,.134,TINT[code],.023)
        tray.add(x,y+d*.508,z+1.596,.725,.035,.291,TINT[code])
        tray.add(x,y+d*.483,z+1.625,.25,.017,.083,INK)
        tray.add(x,y+d*.464,z+1.632,.204,.031,.04,BRASS)
        name = code+'Tray'+str(slot)
        part = self.part(name,[tray.mesh(name)],slide=vec(0,-.31*d,0))
        self.action(code+' freight drawer','drawer',(x,y+d*.444,z+1.63),[part],replaces)

    def freight(self,code,x,y,z,length):
        front,back = x-length/2,x+length/2
        self.cargo_doors(code,front,y,z)
        primary = {'A1':'A1 freight cases','C7':'C7 cable crates',
                   'D9':'D9 bonded cases','U3':'U3 transit cases'}
        # The A1 parcel stack is taped shut and remains an inspection. H2 has
        # a removable slatted bin rather than a drawer in the first position.
        direction = 1 if code=='A1' else -1
        slots = [(3.66,-direction,None)]
        if code in primary:
            slots.append((1.70,direction,primary[code]))

        def cut(u,v,h):
            along = u+length/2
            if along>length-.99 and abs(v)<.91:
                if abs(h-.49)<.001:
                    return False
                if .78<h<1:
                    return code+'Lid'
                if h==1.45:
                    return False
            if any(abs(along-pos)<.36 and v*d>0 and 1.56<h<1.8 for pos,d,_ in slots):
                return False
        fittings = bpy.context.scene.objects[code+' | lockbox, ratchets, shipping labels']
        pieces = split(fittings,cut)
        self.lockbox(code,back,y,z,pieces[code+'Lid'])
        for i,(pos,d,replaces) in enumerate(slots):
            self.rack_drawer(code,front+pos,y,z,d,i,replaces)

        def shelf(u,v,h):
            if h==.126:
                return False
            if code=='H2' and abs(u+length/2-1.7)<.47 and v<0 and h>.90:
                return 'ProduceBin'
        shelves = bpy.context.scene.objects['Parcel shelves '+code]
        pieces = split(shelves,shelf)
        fit_interior(code,length,fittings.data,shelves.data,
                     pieces['ProduceBin'].data if code=='H2' else None)
        if code in ('D9','U3'):
            # Four stacks on each rack. Feet sit directly under both straps
            # where the old three-case stacks had 32 mm of daylight per tier.
            for d in (-1,1):
                for i in range(4):
                    for dx in (-.293,.293):
                        cx = front+1.7+.98*i+dx
                        for h in (.536,.930):
                            self.fixed.add(cx,y+d*.78,z+h,.049,.435,.032,INK)
        if code=='H2':
            x0 = front+1.7
            grip = Shapes()
            grip.add(x0,y-.491,z+1.216,.28,.060,.063,BRASS)
            part = self.part('ProduceBin',[pieces['ProduceBin'],grip.mesh('Bin pull')],
                             slide=vec(0,.31,0))
            self.action('Produce crate','drawer',(x0,y-.46,z+1.216),[part],'H2 produce crates')

    def wheelhouse(self):
        def cut(u,v,h):
            if u < -30.4 and -1.75 < v < .3:
                if u < -30.6:
                    return False
                return 'LockerPort' if v<-.73 else 'LockerStarboard'
            if u < -29 and v > 1.22:
                return 'ChartLid' if h==6.32 else False
            if abs(v+2.87)<.01 and h<6.31:
                return False
        parts = split(bpy.context.scene.objects['Wheelhouse | navigation, manifest and tool locker'],cut)
        self.fixed.tub(-29.91,2.77,5.44,1.12,2.94,.833,'B77845',.054)
        for y in (1.71,3.83):
            self.fixed.add(-30.48,y,6.273,.14,.156,.087,INK)
        trim = Shapes()
        trim.add(-29.28,2.77,6.305,.063,.49,.065,INK)
        lid = self.part('ChartLid',[parts['ChartLid'],trim.mesh('Chart pull')],
                        pivot=vec(-30.528,2.77,6.32),turn=vec(0,83,0))
        self.action('Chart chest','lid',(-29.25,2.77,6.305),[lid],'Chart chest')

        # Vented double locker. Move the actual ten vents and both brass pulls.
        self.fixed.add(-31,-.73,6.52,.051,1.859,2.16,INK)
        for i in range(4):
            self.fixed.add(-30.76,-.73,5.47+i*.696,.44,1.94,.052,STEEL)
        doors = []
        for d,name in [(-1,'LockerPort'),(1,'LockerStarboard')]:
            self.fixed.add(-30.76,-.73+d*.952,6.52,.448,.045,2.16,STEEL)
            leaf = Shapes()
            leaf.add(-30.524,-.73+d*.48,6.518,.048,.943,2.11,STEEL)
            doors.append(self.part(name,[parts[name],leaf.mesh(name+'Panel')],
                         pivot=vec(-30.50,-.73+d*.955,6.52),turn=vec(0,0,-d*93)))
        self.action('Bridge locker','lid',(-30.43,-1.16,6.61),doors,'Bridge locker')

        self.fixed.add(-25.05,-2.87,5.87,.055,.857,.87,INK)
        for d in (-1,1):
            self.fixed.add(-25.74,-2.87+d*.457,5.87,1.36,.057,.87,INK)
        for i,title in enumerate(('Lower','Middle','Upper')):
            z = 5.63+.26*i
            self.fixed.add(-25.73,-2.87,z-.13,1.41,.876,.023,INK)
            for d in (-1,1):
                self.fixed.add(-25.76,-2.87+d*.333,z-.109,1.28,.045,.020,STEEL)
            drawer = Shapes()
            drawer.tub(-25.95,-2.87,z-.099,.96,.78,.187,STEEL)
            drawer.add(-26.46,-2.87,z,.07,.829,.231,STEEL)
            drawer.add(-26.517,-2.87,z+.023,.053,.264,.045,BRASS)
            name = 'Helm'+title
            part = self.part(name,[drawer.mesh(name)],slide=vec(-.46,0,0))
            self.action(title+' helm drawer','drawer',(-26.54,-2.87,z+.023),
                        [part],'Helm drawers' if i==2 else None)


def refit(scene,data,containers):
    tour = Fittings(data)
    close_seams(scene,tour.fixed)
    simplify(scene,tour.fixed)
    for code,x,y,z,length in containers:
        if code:
            tour.freight(code,x,y,z,length)
    tour.wheelhouse()
    tour.sliders('Bridge','Wheelhouse doors',-24.54,3.22,5.511,7.676,1.82,True)
    tour.sliders('Hold','Hold doors',.315,2.665,-3.15,-.797,2.41)
    tour.sliders('Pump','Pump passage doors',.315,-4.1,-3.15,-.797,1.66)
    tour.fixed.mesh('Ship | surrounds and empty cabinets')
    bpy.context.view_layer.update()
    from compartments import separate_compartments
    pulls = {'LockerPort': [vec(-30.43,z,6.61) for z in (-1.16,-.30)]}
    separate_compartments(tour.actions, lambda parts: pulls.get(parts[0]['node']))
    return tour.moving

"""Orthographic sheet generated directly from the editable Sundog scene."""
import json
from math import cos, hypot, sin, tau
from pathlib import Path
import sys

import bpy
from mathutils import Matrix, Vector

HERE = Path(__file__).resolve().parent
OUTPUT = HERE.parents[1]/'FloorPlans/AlphaShip.png'
DATA = json.loads((HERE.parents[2]/'Assets/Resources/AlphaLevels/ship/Layout.json').read_text())
W, H = 2400, 2050
UNIT = 26
CX, CY = W/2, 478
bpy.ops.wm.open_mainfile(filepath=str(HERE/'AlphaShip.blend'), load_ui=False, use_scripts=False)
scene = bpy.context.scene
art = [o for o in scene.objects if o.type in {'MESH','FONT'}]
font = next(f for f in bpy.data.fonts if 'Barlow' in f.name and 'Condensed' not in f.name)
sport = next(f for f in bpy.data.fonts if 'Condensed' in f.name)
marks = bpy.data.collections.new('Plan | printed key')
scene.collection.children.link(marks)


def xyz(x, y, z):
    return ((x-CX)/UNIT,(CY-y)/UNIT,z)


def ink(code):
    mat = bpy.data.materials.new('Print '+code)
    if not mat.node_tree:
        mat.use_nodes = True
    node = mat.node_tree.nodes.new('ShaderNodeEmission')
    node.inputs[0].default_value = tuple((v/255)**2.2 for v in bytes.fromhex(code))+(1,)
    mat.node_tree.links.new(node.outputs[0], mat.node_tree.nodes.get('Material Output').inputs[0])
    return mat


NIGHT, FRAME, PAPER, GOLD, MINT = map(ink, ['081D2A','123748','FFF5DC','FFB526','50F2CA'])
vertices, faces, colors = [], [], []


def polygon(points, color, layer):
    offset = len(vertices)
    vertices.extend(xyz(x,y,layer) for x,y in points)
    faces.append(tuple(range(offset,len(vertices))))
    colors.append(color)


def rect(l,t,r,b,color,layer=55):
    polygon([(l,t),(r,t),(r,b),(l,b)],color,layer)


def print_object(data):
    o = bpy.data.objects.new(data.name,data)
    marks.objects.link(o)
    o.visible_shadow = o.visible_diffuse = o.visible_glossy = False
    return o


def text(x,y,body,size,color=PAPER,align='CENTER',condensed=False):
    data = bpy.data.curves.new(body,'FONT')
    data.body = body
    data.font = sport if condensed else font
    data.size = size/UNIT
    data.resolution_u = 4
    data.align_x, data.align_y = align,'CENTER'
    data.materials.append(color)
    print_object(data).location = xyz(x,y,59)


def stroke(a, b, width, color, layer):
    x,y = a
    u,v = b
    span = hypot(u-x,v-y)
    dx,dy = (v-y)*width/(2*span),(x-u)*width/(2*span)
    polygon([(x+dx,y+dy),(u+dx,v+dy),(u-dx,v-dy),(x-dx,y-dy)],color,layer)


def dot(point, color=GOLD, radius=8):
    x,y = point
    for r,c,z in [(radius+4,NIGHT,53),(radius,color,54)]:
        polygon([(x+r*cos(tau*i/24),y+r*sin(tau*i/24)) for i in range(24)],c,z)


def label(point, x, y, body, width, color=GOLD):
    stroke(point,(x,y),5,NIGHT,51)
    stroke(point,(x,y),2,color,52)
    dot(point,color,9)
    rect(x-width/2,y-23,x+width/2,y+23,NIGHT)
    rect(x-width/2,y+21,x+width/2,y+25,color,56)
    text(x,y,body,30,color)


def dashed(points, color=MINT):
    for a,b in zip(points,points[1:]):
        d = hypot(b[0]-a[0],b[1]-a[1])
        if d < 1:
            continue
        n = max(1,round(d/25))
        for i in range(n):
            def pos(f):
                return tuple(x+(y-x)*(i+f)/n for x,y in zip(a,b))
            stroke(pos(.10),pos(.90),10,NIGHT,47)
            stroke(pos(.20),pos(.80),5,color,48)


def scale(x,y,px,metres):
    width = px*metres
    rect(x-14,y-50,x+width+14,y+18,NIGHT)
    text(x+width/2,y-29,str(metres)+' m',26)
    for i in range(metres):
        rect(x+px*i,y-6,x+px*(i+1),y+5,MINT if i%2==0 else PAPER,56)


class Panel:
    def __init__(self, origin, center, px):
        self.origin,self.center,self.px = origin,center,px

    def __call__(self, x,y):
        cx,cy = self.center
        u,v = self.origin
        return cx+(x-u)*self.px,cy-(y-v)*self.px

    def place(self, match):
        # Linked duplicates, no saved second model or plan geometry in the FBX.
        transform = Matrix.Translation(xyz(*self(0,0),28)) @ Matrix.Scale(self.px/UNIT,4)
        for item in art:
            root = item
            while root.parent:
                root = root.parent
            group = next(iter(item.users_collection)).name[:2]
            if match(group,root,item):
                o = item.copy()
                o.parent = None
                o.matrix_world = transform @ item.matrix_world
                marks.objects.link(o)

    def walk(self, name, start=0, end=None):
        path = next(w['points'] for w in DATA['walks'] if w['name']==name)
        dashed([self(p['x'],p['z']) for p in path[start:end]])

    def checks(self, low, high):
        for item in DATA['inspections']:
            at = item['at']
            if low < at['y'] < high and at['x'] > -20:
                dot(self(at['x'],at['z']),GOLD,6)


deck = Panel((0,0),(CX,CY),UNIT)
roof = Panel((-4,-3.62),(1660,1056),38)
hold = Panel((-4,0),(802,1655),32)
bridge = Panel((-27.8,0),(1978,1655),32)
rect(0,0,W,110,NIGHT,45)
text(70,50,'SUNDOG',95,GOLD,'LEFT',True)
text(415,54,'PIER 07',40,PAPER,'LEFT')
text(1200,54,'WEATHER DECK     /     72 × 20 m',40)
dashed([(1586,54),(1665,54)])
text(1682,54,'WALK',30,MINT,'LEFT')
dot((1865,54),GOLD,9)
text(1890,54,'INSPECT',30,GOLD,'LEFT')
text(2325,54,'BOW   >',39,MINT,'RIGHT')
deck.walk('Pier 07 to boarding')
deck.walk('Aft ladder approach')
deck.walk('A1 freight')
deck.walk('Bridge flight',end=-1)
deck.walk('Weather deck to bow')
deck.walk('Starboard passage',start=1,end=-1)
deck.walk('Stern moorings')
deck.walk('D9 via forward crosswalk')
deck.walk('Forward ladder to C7',end=-1)
dashed([deck(11.5,-7.42),deck(11.5,-5.35)])
deck.checks(.3,2.3)
for x,y,u,v,title,w,c in [
    (-24.78,3.2,398,164,'WHEELHOUSE',248,MINT),
    (-16.5,-2.25,736,164,'A1   FREIGHT',224,GOLD),
    (2.48,-2.25,1250,164,'U3   UPPER BAY',274,GOLD),
    (13.8,3.25,1610,164,'D9   BONDED CASES',332,GOLD),
    (30,2,2012,164,'BOW WINCHES',252,PAPER),
    (-19.5,-4.8,515,804,'AFT STAIRS',218,MINT),
    (-16.77,-5,825,804,'AFT LADDER',228,MINT),
    (-4,-5,1126,804,'CATWALK',202,PAPER),
    (8.77,-5,1390,804,'FORE LADDER',244,MINT),
    (11.5,-4.8,1652,804,'FORE STAIRS',222,MINT),
    (13.8,-5.35,1972,804,'C7   CABLE REELS',318,GOLD),
    (-19.5,-16,341,919,'GANGWAY',215,MINT),
    (DATA['spawn']['x'],DATA['spawn']['z'],308,1090,'PIER 07    /    START',329,MINT)]:
    label(deck(x,y),u,v,title,w,c)
scale(181,1182,UNIT,10)

# The upper run has a crossing at U3. Omit the third tier and crane jibs here.
rect(968,864,2350,1220,NIGHT,21)
rect(974,870,2344,1214,FRAME,21.1)
roof.place(lambda g,r,o: r.name=='U3' or (g=='11' and (r.type!='EMPTY' or
           (r.location.x<9 and r.location.y<0 and r.location.z>2.5))))
text(1022,908,'STACK ROOFS',37,PAPER,'LEFT')
text(2296,908,'+5.24 m',31,MINT,'RIGHT')
roof.walk('Roof crossing')
roof.walk('U3 upper bay',end=-1)
roof.checks(5.5,7.4)
for x,name in [(-16.05,'AFT'),(8.05,'FORE')]:
    u,v = roof(x,-5)
    dot((u,v),MINT,9)
    text(u,1176,name,27,MINT)

# Cut away the deck and lift the bridge lid without modifying either original.
rect(0,1264,W,H,NIGHT,21)
rect(42,1282,1550,2018,FRAME,21.1)
rect(1576,1282,2358,2018,FRAME,21.1)
hold.place(lambda g,r,o: g=='04' or r.name=='H2')
bridge.place(lambda g,r,o: g in ('20','23'))
text(93,1335,'LOWER HOLD',44,PAPER,'LEFT')
text(1499,1335,'−3.20 m',34,MINT,'RIGHT')
text(1627,1335,'WHEELHOUSE',44,PAPER,'LEFT')
text(2307,1335,'+5.42 m',34,MINT,'RIGHT')
hold.walk('Hold through both chambers')
hold.walk('Ballast passage')
hold.walk('H2 cold bay',end=-1)
hold.checks(-3,-1.2)
bridge.walk('Bridge flight',start=2)
bridge.walk('Bridge lockers')
for point,x,y,body,width,col in [
    (hold(-19.5,1),260,1410,'AFT STAIRS',210,MINT),
    (hold(-5.8,5.31),675,1410,'H2   PRODUCE CRATES',360,GOLD),
    (hold(11.5,1),1322,1410,'FORE STAIRS',226,MINT),
    (hold(-10,-6.43),446,1956,'BALLAST PUMP',270,PAPER),
    (hold(.6,-4.1),954,1956,'SIDE PASSAGE',258,MINT),
    (bridge(-30.42,-.73),1763,1956,'LOCKER',174,GOLD),
    (bridge(-26.52,-2.87),2138,1956,'HELM DRAWERS',262,GOLD),
    (bridge(-29.23,2.77),1830,1410,'CHART CHEST',245,GOLD)]:
    label(point,x,y,body,width,col)
scale(1290,1973,32,5)

# Draw the print layer as a single mesh above the physical scene.
mesh = bpy.data.meshes.new('Key and path marks')
mesh.from_pydata(vertices,[],faces)
palette = list(dict.fromkeys(colors))
for c in palette:
    mesh.materials.append(c)
mesh.polygons.foreach_set('material_index',[palette.index(c) for c in colors])
mesh.update()
print_object(mesh)
camera = scene.objects['05 | Loading plan']
camera.location = xyz(W/2,H/2,135)
camera.data.ortho_scale = W/UNIT
scene.camera = camera
sun = scene.objects['Orange hour']
sun.data.energy = 4.1
sun.data.color = (1,.79,.56)
sun.rotation_euler = Vector((23,34,-48)).to_track_quat('-Z','Y').to_euler()
rim = scene.objects['Horizon'].data
rim.energy, rim.color = 1.4,(.63,.81,1)
scene.world.node_tree.nodes.get('Background').inputs['Strength'].default_value = .69
scene.view_settings.exposure = .28
scene.render.resolution_x, scene.render.resolution_y = W,H
scene.cycles.samples = 5
scene.cycles.max_bounces = 3
scene.render.image_settings.file_format = 'PNG'
scene.render.image_settings.color_mode = 'RGB'
scene.render.filepath = str(OUTPUT)
bpy.ops.render.render(write_still=True)

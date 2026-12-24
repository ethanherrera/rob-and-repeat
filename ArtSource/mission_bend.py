"""From project root: blender -b -t 2 -P ArtSource/mission_bend.py.
Plan coordinates in metres, east and south. Buildings face local south.
Write the district scenery and its simple collision volumes together.
"""
import bpy, math, json, random
from math import sin, cos, pi
from pathlib import Path
from collections import defaultdict
from mathutils import Euler, Vector
bpy.ops.wm.read_factory_settings(use_empty=True)
res=Path.cwd()/'Assets/Resources'
font=bpy.data.fonts.load(str(res/'JobUI/BarlowCondensed-ExtraBoldItalic.ttf'))
random.seed(129)
meshes=defaultdict(lambda:([],[],[]))
solids=[]
marker=None
ink='203438'; glass='365667'; teal='186860'; red='B44C34'; gold='E8A046'
sand='DCCAAA'; chalk='FFF1CF'; light='LFFE6A1'; wood='995C39'; iron='4D5559'
grass='829862'; brick='9C5543'; road='53545A'; walk='C3B9A3'
def place(x,y,a=0):
    global ox,oy,angle
    ox,oy,angle=x,y,a
def point(x,y):
    return ox+x*cos(angle)-y*sin(angle),oy+x*sin(angle)+y*cos(angle)
def add(v,f,color):
    # Same axes as store.py. Group into tiles for frustum culling.
    x,y=point(*v[0][:2])
    verts,faces,colors=meshes[marker or (int(x//36),int(y//36))]
    n=len(verts)
    for u,w,h in v:
        a,b=point(u,w)
        verts.append((-a,b,h))
    faces.extend(tuple(n+i for i in poly) for poly in f)
    colors.extend([color]*len(f))
def solid(x,y,z,w,d,h,a=0):
    X,Y=point(x,y)
    solids.append(dict(x=round(X,3),z=round(-Y,3),y=z,w=w,d=d,h=h,yaw=round(math.degrees(angle+a),3)))
def box(x,y,z,w,d,h,col,block=False,a=0):
    vs=[]
    for u,v in [(-1,-1),(1,-1),(1,1),(-1,1)]:
        for t in [-1,1]:
            vs.append((x+(u*w*cos(a)-v*d*sin(a))/2,y+(u*w*sin(a)+v*d*cos(a))/2,z+t*h/2))
    add(vs,[tuple(reversed(face)) for face in [(0,2,3,1),(2,4,5,3),(4,6,7,5),(6,0,1,7),(0,6,4,2),(1,3,5,7)]],col)
    if block: solid(x,y,z,w,d,h,a)
def roundpart(x,y,levels,col,n=9,depth=1):
    v=[];f=[]
    for z,r in levels:
        v.extend((x+cos(t*2*pi/n)*r,y+sin(t*2*pi/n)*r*depth,z) for t in range(n))
    for k in range(len(levels)-1):
        for i in range(n):
            a=k*n+i;b=k*n+(i+1)%n
            f.append((a,a+n,b+n,b))
    add(v,f+[tuple(range(n)),tuple(reversed(range(len(v)-n,len(v))))],col)
def sign(s,x,y,z,size,col=chalk):
    bpy.ops.object.text_add()
    ob=bpy.context.object
    ob.data.font=font;ob.data.body=s;ob.data.align_x='CENTER';ob.data.align_y='CENTER'
    ob.data.size=size;ob.data.resolution_u=2;ob.data.extrude=.012
    bpy.ops.object.convert(target='MESH')
    add([(x+p.co.x,y+p.co.z,z+p.co.y) for p in ob.data.vertices],
        [tuple(q.vertices) for q in ob.data.polygons],col)
    bpy.data.objects.remove(ob,do_unlink=True)
def strip(points,w,z,col):
    # Shared mitres avoid gaps between the segments of the bend.
    dirs=[math.atan2(v-y,u-x) for (x,y),(u,v) in zip(points,points[1:])]
    prev=None
    for i,(x,y) in enumerate(points):
        a,b=dirs[max(0,i-1)],dirs[min(i,len(dirs)-1)]
        t=(a+b)/2;r=w*.5/cos((b-a)/2)
        ends=[(x-s*r*sin(t),y+s*r*cos(t),z) for s in (-1,1)]
        if prev:add(prev+ends,[(0,1,3,2)],col)
        prev=ends
def street(points,w,z):
    strip(points,w+5.2,z,walk);strip(points,w+.38,z+.009,sand);strip(points,w,z+.016,road)
place(0,0)
# Preserve one level collision plane but leave the shop's tiled floor visible.
box(110,75,-.21,350,280,.38,grass)
solid(110,75,-.19,350,280,.38)
for x,y,w,d in [(15.55,63,51.1,21),(66,63,28,21),(46.55,55.5,10.9,6),(46.55,72.75,10.9,1.5),(44.6,60.45,7,3.9),(177,35,93,18),(55,103,51,39),(197.1,77,50.8,44),(163.6,85.7,16.2,26.6),(163.6,55.8,16.2,1.6),(88,99,30,34)]:
    box(x,y,.003,w,d,.01,walk)
for pts in [[(-2,55.5),(68,55.5)],[(26,55),(26,77)],[(70,83),(70,140)],[(35,116),(118,116)],[(154,79),(224,79)],[(70,50),(86,42),(133,22),(152,22),(184,26),(220,26)],[(88,44),(95,62)],[(152,22),(152,49)]]:
    strip(pts,3.9,.017,'938F85')
for u,v in [(110,72),(154,56),(149,111),(115,104),(170,83)]:strip([(u,v),(131.5,83.2)],2.6,.022,sand)
strip([(85,43),(96,22),(122,22),(134,22)],2.1,.024,sand)
street([(-6,29),(43,29),(53,30),(61,33),(66,38),(68,45),(68,79)],6.2,.028)
street([(30,79),(30,164)],6.8,.03)
street([(99.5,70),(111,99),(116,107),(122,112),(131,115),(141,115),(176,106),(194,104),(230,104)],6.7,.032)
main=[(-15,79.2),(69,79.2),(76,78.6),(83,76.6),(146,51.9),(153,49.8),(160,49.2),(232,49.2)]
street(main,9.6,.055)
strip(main,.29,.08,gold);strip(main,.105,.085,road)
for x,y,a in [(30,79.2,0),(68,79.2,0),(99.5,70,-.374)]:
    place(x,y,a);box(0,0,.09,8,.6,.01,road)
    for j in (-5,5):
        for i in range(10):box(j,i-.45*10,.085,2.35,.43,.01,chalk)
place(0,0)
for i in range(10):box(155,44.7+i,.085,2.35,.43,.01,chalk)
def store(x,y,w,name,color,a=0,depth=11.6,h=5.3):
    place(x,y,a)
    box(0,-depth/2,h/2,w,depth,h,sand,True)
    box(0,-depth/2,h,w+.24,depth+.28,.3,ink)
    box(0,-depth/2,h+.18,w+.38,depth+.42,.13,color)
    box(0,-depth/2,.36,w+.1,depth+.1,.62,color)
    box(0,-depth/2,h-.49,w+.12,depth+.11,.14,color)
    box(0,.09,1.84,w-.58,.2,2.6,ink)
    for i in range(8):
        u=(i-3.5)*(w-.8)/8
        box(u,.207,1.86,(w-.8)/8-.07,.045,2.27,glass)
        box(u,.234,2.74,(w-.8)/8-.08,.022,.36,'66818B')
        if i in (3,4):
            box(u,.24,.44,(w-.8)/8-.07,.05,.75,ink)
            box(u,.27,1.58,.085,.09,.64,gold)
        else:box(u,.26,1.06,(w-.8)/8-.08,.04,.09,sand)
    box(0,.18,4.18,w+.1,.52,1.67,color)
    box(0,.49,3.42,w+.27,.78,.15,gold)
    sign(name,0,.47,4.23,min(1.6,w*1.45/len(name)),light)
    if name not in ('CORNER SHOP','ROYALE','8/12 MARKET'):
        for j in range(16):
            box((j-7.5)*w/16,.61,3.28,w/16,1.25,.26,color if j%2 else chalk)
    if name=='8/12 MARKET':
        for i,col in enumerate([teal,gold,red]):box(0,.52,3.18+i*.12,w,.15,.115,col)
    if name=='ROYALE':
        for u in (-6,-4,4,6):box(u,.32,1.85,.15,.4,3.1,gold)
    for side in (-1,1):
        box(side*(w/2-.21),.16,1.86,.45,.53,3.25,color)
        for j in range(3):box(side*(w/2+.015),-2-3*j,2.6,.045,1.83,1.25,glass)
    box(-w*.21,-depth-.04,1.26,1.4,.1,2.46,iron)
    box(-w*.21,-depth-.11,2.6,1.65,.27,.11,ink)
    box(w*.22,-4,h+.64,2,2.4,1,iron)
for x,w,n,col in [(4,10,'TAILOR',ink),(17,13.4,'DINER',red),(34,10,'BARBER',teal),(46,10,'CORNER SHOP','C86C31'),(59,10,'DELI',ink)]:
    if n!='CORNER SHOP':
        store(x,72,w,n,col)
        continue
    # Runtime CornerSales faces the original sidewalk. Only the exterior trim belongs here.
    place(x,72)
    for u,v,width,depth in [(0,-4.8,9.96,9.96),(4.08,-11.61,3.96,3.66)]:
        box(u,v,3.51,width,depth,.18,teal)
        box(u,v,3.64,width+.08,depth+.08,.08,gold)
    box(0,.14,2.98,9.86,.16,.46,chalk)
    for u in (-4.77,-.98,.98,4.77):box(u,.09,1.29,.105,.12,2.58,teal)
    box(0,.24,3.96,9.98,.42,1.1,col)
    box(0,.41,3.39,10,.78,.12,gold)
    sign(n,0,.47,3.98,1.23,light)
place(76.9,79.1,-.374)
for off,w,n,col in [(15,10,'BOOKS',red),(31.7,10,'CAFÉ',ink),(46.2,16,'ROYALE','7B3147'),(60.8,10,'FLORIST',teal),(71.4,10,'SALON',brick)]:
    place(76.9,79.1,-.374)
    # RoyaleShowroom supplies the real frontage and back rooms on this angled lot.
    if n!='ROYALE':store(*point(off,-7.8),w,n,col,-.374)
for x,n,col in [(167,'CLINIC',teal),(183,'BAKERY',red),(195,'LAUNDRY',ink),(214,'DENTAL',brick)]:store(x,42,10,n,col)
# MarketSales includes the sign and doors. Its entrance is 1 m east of the lot center.
store(178,56.6,10,'PIZZA',red,pi)
store(45,86.8,13.4,'HARDWARE',ink,pi)
store(60,86.8,10,'PRINT SHOP',teal,pi)
for i,t in enumerate(['GYM','DENTIST','PET SHOP','BAKERY']):store(177+i*13.8,96,13.4,t,[ink,teal,red,brick][i])

def window(x,y,z,w):
    box(x,y,z,w,.12,1.45,ink)
    box(x,y+.07,z,w-.16,.04,1.27,glass)
    box(x,y+.1,z,.07,.05,1.3,chalk)
    box(x,y+.11,z-.73,w+.16,.25,.1,chalk)
def house(x,y,a,i):
    place(x,y,a)
    wall=[sand,'D69C71','89A39B','E9D7B8'][i%4]
    roof=[brick,'5F7276',wood][i%3]
    box(0,0,1.65,7.4,6.6,3.3,wall,True)
    box(0,0,3.28,8.15,7.25,.21,chalk)
    add([(-4,-3.6,3.38),(4,-3.6,3.38),(4,3.6,3.38),(-4,3.6,3.38),(-2,0,4.97),(2,0,4.97)],
        [(0,4,5,1),(1,5,2),(2,5,4,3),(0,3,4)],roof)
    box(-2.4,-1.7,4.28,.72,.8,1.65,brick)
    box(-2.4,-1.7,5.14,.82,.9,.17,ink)
    box(0,3.32,1.2,1.25,.13,2.4,teal)
    box(.42,3.43,1.06,.11,.09,.11,gold)
    box(0,3.85,2.56,2.2,1.35,.17,roof)
    for side in [-1,1]:box(side*.97,4.35,1.28,.14,.14,2.56,chalk)
    window(2.2,3.32,1.7,1.76)
    if i%2:
        box(-2.2,3.8,1.55,3,2,3.1,wall,True)
        box(-2.2,3.85,3.16,3.4,2.5,.2,roof)
        window(-2.2,4.83,1.7,1.83)
    else:window(-2.2,3.32,1.7,1.76)
    box(0,5.05,.014,1.44,3.5,.023,walk)
    box(5,0,.013,2.75,13,.022,walk)
    for j in range(5):box(-3+j*1.3,-3.35,2.83,.73,.14,.32,ink)
def hedge(x,y,w,a=0):
    place(x,y,a)
    box(0,0,.57,w,.94,1.12,'49683E',True)
    solids[-1]['cover']=True
    for i in range(int(w)):box(i-w/2+.5,0,1.06,1.04,1.05,random.uniform(.3,.65),'789448')
def tree(x,y,palm=False):
    place(x,y,random.random()*pi)
    h=random.uniform(4.3,6.6) if palm else random.uniform(2.7,3.6)
    roundpart(0,0,[(0,.32),(h,.16)],wood)
    solid(0,0,h*.5,.48,.48,h)
    if palm:
        for j in range(10):
            place(x,y,j*pi/5)
            t=h+(j%2)*.6
            add([(0,0,h),(-.53,1.3,t+.45),(0,2.8,t-.39),(.53,1.3,t+.45),(0,1.4,t+.69)],
                [(0,1,4),(1,2,4),(2,3,4),(3,0,4),(4,1,0),(4,2,1),(4,3,2),(4,0,3)],['62914F','44734A'][j%2])
    else:
        for u,v,r,col in [(-.68,0,1.8,'517648'),(.84,.3,1.56,'66964E'),(0,-.5,1.62,'85A353')]:
            z=h+r*.28+(.92 if v<0 else 0)
            roundpart(u,v,[(z-r*.75,r*.56),(z,r),(z+r*.68,r*.63),(z+r,.16)],col,7)
def fence(x,y,w,a=0):
    place(x,y,a)
    for j in range(round(w/.32)):box(j*.32,0,.87,.3,.105,1.74,wood)
    for h in (.4,1.42):box(w/2,0,h,w,.18,.13,'79503A')
    solid(w/2,0,.87,w,.17,1.74)
def row(x,y,a,n):
    for j in range(n):
        place(x,y,a)
        def local(u,v):
            place(x,y,a)
            return point(j*12.8+u,v)
        house(*local(0,0),a,j+int(x))
        tree(*local(-4.56,5.3),j%3==0)
        hedge(*local(-2.4,5.7),2.6,a)
        fence(*local(-6.1,-10),12.8,a)
        fence(*local(-6.1,-10),10,a+pi/2)
row(5,19,0,5);row(51,39,pi,5);row(17,132.4,-pi/2,4)
row(216,115,pi,4);row(164,124,pi-.24,3)
def apartments(x,y,a,n):
    for j in range(n):
        place(x,y,a)
        dx=6.2*j
        box(dx,0,5.6,6.2,8.6,11.2,'C9A684',True)
        box(dx,0,11.21,6.29,8.9,.42,sand)
        box(dx,0,11.65,2,2,.74,iron)
        box(dx,4.35,1.31,1.65,.13,2.62,teal)
        for h in (1.65,4.94,8.43):
            for u in (-1.86,1.86):window(dx+u,4.34,h,1.62)
            box(dx,4.45,h+1.5,6.2,.58,.15,brick)
# The bank replaces the apartment courtyard south of Mission Avenue.
apartments(116,128,pi,4)

def vehicle(x,y,a,i):
    place(x,y,a)
    paint=['BE5438','567889','F1D6A4','3B5250','9B886F'][i%5]
    box(0,0,.65,1.87,4.24,.77,paint)
    length=2.96 if i%2 else 2.28
    box(0,-.28,1.18,1.68,length,.63,glass)
    box(0,-.28,1.52,1.73,length+.02,.1,paint)
    box(0,0,1.2,1.72,.13,.61,paint)
    solid(0,0,.55,1.89,4.24,1)
    solid(0,-.28,1.26,1.72,length,.6)
    for s in (-1,1):
        box(0,s*2.13,.43,1.91,.14,.16,iron)
        box(0,s*2.14,.69,.43,.05,.22,chalk)
        for t in (-1,1):
            box(t*.67,s*2.13,.84,.42,.07,.21,light if s>0 else red)
            for r,start,end,col in [(.39,.8,1.02,ink),(.205,1.02,1.05,'A0A39D')]:
                pts=[(t*u,s*1.34+r*cos(k*pi/6),.43+r*sin(k*pi/6)) for u in (start,end) for k in range(12)]
                polys=[(k,k+12,(k+1)%12+12,(k+1)%12) for k in range(12)]+[tuple(range(23,11,-1))]
                add(pts,[poly if t>0 else tuple(reversed(poly)) for poly in polys],col)
            box(t*.95,s*.61,.93,.042,.3,.05,ink)
            box(t*.84,s*length*.49-.28,1.21,.12,.12,.62,paint)
for x,y,n in [(38,108,8),(38,124,8),(185,60,6),(185,75,9)]:
    place(0,0)
    box(x+1.7*n,y,.019,n*3.4,6,.015,road)
    for j in range(n+1):box(x+j*3.4,y,.032,.09,5.5,.009,chalk)
    for j in range(n):
        if j%3!=1:vehicle(x+j*3.4+1.7,y,pi if j%2 else 0,j+1)
for i,(x,y,a) in enumerate([(5,75.5,0),(42,75.5,0),(54,75.5,0),(81,81.8,-.374),(135,52.4,-.374),(19,83,0),(177,45.6,0),(64,44,pi/2),(32,124,pi/2)]):
    vehicle(x,y,a+pi/2,i)
for x,y in [(22,53),(32,58),(73.8,114),(92,117.6),(107.5,40.5),(188,81),(201,81)]:
    place(x,y);box(0,0,.61,2.12,1.1,1.22,teal,True);box(0,0,1.28,2.23,1.17,.16,ink)
    for i in range(5):box(i*.4-.8,.57,.61,.1,.07,.86,'367D68')
for x,y in [(14,85),(28,85),(51,85),(58,85),(74,85),(153,43),(171,43),(192,43),(215,43),(112,87),(129,108),(157,92),(153,80),(142,70),(22,73),(39,73),(61,73),(87,68),(108,60),(141,47)]:
    place(x,y);roundpart(0,0,[(0,.24),(.7,.21),(.8,.11),(5.2,.084)],ink)
    box(0,.52,5.22,.15,1.25,.12,ink);box(0,1,5.14,.48,.85,.11,light)
    solid(0,0,2.6,.27,.27,5.2)
for j,(x,y) in enumerate([(73,28),(79,35),(81,28),(75,61),(144,64),(146,74),(117,84),(128,101),(135,104),(144,93),(151,96),(158,101),(162,94),(161,75),(141,66),(122,71),(75,88),(101,103),(65,102),(125,126),(131,126),(137,127)]):
    tree(x,y,j%3==0)
for i in range(20):tree(67+7.7*i,14+(i%3),i%4==0)
for x,y,w in [(37,130,25),(175,75,6),(83,119,6),(170,99,19),(155,28,13),(181,28,10),(38,102,13),(75,68,4)]:hedge(x,y,w)
place(131.5,83.2)
roundpart(0,0,[(.01,9),(.04,9)],sand,30)
roundpart(0,0,[(0,4.9),(.45,4.9),(.59,5)],'B8A88B',28)
roundpart(0,0,[(.59,4.67),(.61,4.67)],'60AEAC',28)
roundpart(0,0,[(.6,1.4),(1.3,.54),(1.86,2.2),(2,2.2),(2,.5),(3,.22),(3.46,.99),(3.61,.99)],sand,16)
solid(0,0,1.85,2,2,3.7)
for j in range(24):
    t=j*pi/12
    solid(4.75*cos(t),4.75*sin(t),.32,.5,1.32,.64,t)
for x,y in [(125,76),(137,76),(125,90),(137,90),(15,73)]:
    place(x,y);box(0,0,.52,2.6,.6,.14,wood);box(0,-.25,.91,2.6,.1,.64,wood)
    for u in (-1,1):box(u,0,.27,.12,.52,.54,ink)
    solid(0,0,.56,2.6,.6,1.12)
# Fence the play area and add a non-playable skyline beyond it.
for x,y,w,a in [(-1,10,222,0),(-1,140,222,0),(-1,10,130,pi/2),(221,10,130,pi/2)]:
    place(x,y,a);box(w/2,0,1.32,w,.38,2.65,'867568');solid(w/2,0,6,w,.4,12)
    for j in range(0,w,5):box(j,0,1.39,.51,.54,2.8,sand)
    for j in range(0,w,10):
        h=random.uniform(7,29)
        offset=-16 if y==10 and a==0 or x==221 else 16
        box(j,offset,h/2,9,12,h,random.choice(['807D84','9D9091','616979']))
        for floor in range(4,int(h),3):
            box(j,offset-math.copysign(6,offset),floor,8,.12,1.24,'526170')
        box(j+1,offset,h+.85,4,6,1.7,iron)
# Short, broken groups along exposed routes. Keep the path junctions and exit circles open.
# x, south, length, angle. The dense core is solid, the outer leaf tips are cosmetic.
banks=[
    # Diner, shop crossings and the parking approach
    (9,73.7,3,0),(24,85.6,4,0),(35.9,90,4,90),(36,99.3,3,90),
    (62,99.6,4,0),(64.6,112,3,0),(40,119.6,3,0),(58,119.6,4,0),
    (72.9,93,4,90),(72.9,103.6,3,90),(75,94,4,90),(101,99,3,90),
    # Palma Plaza, between the radial paths
    (118,70,4,-21),(129,66,5,-21),(138,63,3,-21),
    (113,80,4,68),(117.5,91,5,68),(123,100,3,28),
    (132,107,5,7),(142,104,4,-14),(154,101.5,4,-14),
    (143,88,4,0),(154,86.8,5,0),(166,90,4,90),
    (149,78,4,0),(151,68,4,90),(165,75,5,0),
    # Back of the shops, garden path and east parking
    (75,40,4,18),(82,36,4,26),(93,27,3,-60),(104,25.5,5,0),
    (118,18.7,4,0),(133,18.4,4,0),(144,26,4,0),(160,20,5,5),
    (176,21,4,6),(191,22,5,0),(204,22,3,0),(216,22,4,0),
    (185,66,3,90),(197,68,5,0),(214,59,4,90),(190,99.4,4,0),
    (208,99.4,4,0),(85,124,4,90),(103,120,4,0)
]
low_trees=[
    (23,87),(35.7,96),(64,104),(72.8,100),(75,108),(100.7,87),
    (116,72),(126,68),(135,65),(115.8,81),(120,94),(132,103),
    (143,101),(149,89),(164,87),(152.5,74),(150,63),(175,74),
    (77,38),(84,31),(101,27),(112,18),(139,18),(164,18),
    (183,20),(199,20),(211,21),(218,66),(183,99),(201,99),(88,126)
]
def bush_bank(x,y,w,degrees):
    place(x,y,math.radians(degrees))
    box(0,0,.57,w,.94,1.14,'426640',True)
    solids[-1]['cover']=True
    for j in range(w):
        u=j-(w-1)/2
        for side in (-1,1):
            h=random.uniform(1.18,1.39)
            col=random.choice(['598045','648C4C','74984F','537A47'])
            roundpart(u,side*.15,[(.09,.42),(.62,.61),(h-.22,.55),(h,.29)],col,7,depth=.72)

# Use a separate seed so edits to the planting never change vehicles or the skyline.
random.seed(873)
for bank in banks:bush_bank(*bank)
for x,y in low_trees:
    place(x,y,random.random()*pi)
    h=random.uniform(2.4,2.65)
    roundpart(0,0,[(0,.43),(.7,.33),(h,.22)],wood)
    solid(0,0,h*.5,.58,.58,h)
    for u,v,dz,r,col in [(-.65,.1,0,1.3,'477443'),(.55,.25,.16,1.45,'65914B'),(0,-.5,.8,1.3,'82A255')]:
        z=h+dz
        roundpart(u,v,[(z-.68,r*.47),(z,r),(z+.8,r*.82),(z+1.17,r*.35)],col,7)

# Return markers visible at ground level.
for marker,x,y in [("Parking Exit",51.6,116),("Garden Exit",208.6,26.3)]:
    place(x,y)
    box(0,0,2.54,2.12,.14,.78,ink)
    for a in (0,pi):
        place(x,y,a)
        sign('EXIT',0,.09,2.54,.87,'LFFC445')
    place(x,y)
    for j in range(16):
        a=j*pi/8;box(1.7*cos(a),1.7*sin(a),.13,.16,.54,.07,'LFFC445',a=a)
marker=None
exec((Path(__file__).parent/'BankPreview/district.py').read_text())
# The bank library brings its own Swatch names into this Blender session.
# Unity resolves paint by exact hex name. Do not let Blender append .001.
for source in bpy.data.materials:
    if source.name.startswith('Swatch_'):source.name='Source_'+source.name
materials={}
for key,(verts,faces,colors) in meshes.items():
    mesh=bpy.data.meshes.new('Block')
    mesh.from_pydata(verts,[],faces)
    obj=bpy.data.objects.new(key if isinstance(key,str) else 'Block %d %d'%key,mesh)
    bpy.context.collection.objects.link(obj)
    palette=list(dict.fromkeys(colors))
    for color in palette:
        if color not in materials:
            mat=bpy.data.materials.new('Swatch_'+color)
            mat.diffuse_color=tuple((v/255)**2.2 for v in bytes.fromhex(color[-6:]))+(1,)
            materials[color]=mat
        mesh.materials.append(materials[color])
    for poly,col in zip(mesh.polygons,colors):poly.material_index=palette.index(col)
    mesh.update()
bpy.ops.export_scene.fbx(filepath=str(res/'MissionBend.fbx'),object_types={'MESH'},axis_forward='-Z',axis_up='Y',bake_anim=False)
(res/'MissionBendCollision.json').write_text(json.dumps(dict(solids=solids),indent=1)+'\n')

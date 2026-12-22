"""Build the store in metres. Helpers take Unity coordinates, Y up, front toward -Z."""
import bpy, math, random
from math import sin, cos, pi
from pathlib import Path
from collections import defaultdict

bpy.ops.wm.read_factory_settings(use_empty=True)
rng = random.Random(22)
parts = defaultdict(lambda: ([], [], []))
group = 'Shop'
ink, steel, cream, white = '242938','596269','EBD7AC','FCF4DC'
pine, orange, wood = '205451','D96532','986543'
glow = 'LFFF7DC'
def aisle_height(room):
    # Use the same top for the mesh, line of sight, gunfire and crouch cover.
    import json
    data = json.loads((Path.cwd() / f'Assets/Resources/Rooms/{room}.room.json').read_text())
    heights = {s['height'] for s in data['solids'] if s['label'] == 'Shelves'}
    top, = heights
    return top

def add(vertices, faces, color):
    v,f,c = parts[group]
    n=len(v)
    v.extend((-x,-z,y) for x,y,z in vertices)
    f.extend(tuple(n+i for i in reversed(face)) for face in faces)
    c.extend([color]*len(faces))

def box(x,y,z,w,h,d,col,tilt=0):
    v=[]
    for a,b in [(-1,-1),(1,-1),(1,1),(-1,1)]:
        for t in [-1,1]:
            j,k=b*h/2,t*d/2
            v.append((x+a*w/2,y+j*cos(tilt)-k*sin(tilt),z+k*cos(tilt)+j*sin(tilt)))
    add(v,[(0,2,3,1),(2,4,5,3),(4,6,7,5),(6,0,1,7),(0,6,4,2),(1,3,5,7)],col)

def rings(x,z,levels,col,n=10):
    v=[];f=[]
    for y,w,d,*offset in levels:
        for i in range(n):
            a=(i+.5)*2*pi/n
            v.append((x+w*cos(a),y,z+d*sin(a)+(offset[0] if offset else 0)))
    for k in range(len(levels)-1):
        for i in range(n):
            a=k*n+i;b=k*n+(i+1)%n
            f.append((a,a+n,b+n,b))
    add(v,f+[tuple(range(n)),tuple(reversed(range(len(v)-n,len(v))))],col)

# Floor, walls, shopfront, parking lot and twilight skyline.
box(0,-.09,0,22,.15,28,'595359')
group='CornerSales'
for i in range(16):
    for j in range(16):
        box(-4.5+.6*i,-.023,-4.5+.6*j,.597,.045,.597,rng.choice(['C9BDA9','D3C5B0','CCBFA9']))
box(-4.85,1.65,0,.1,3.3,9.6,cream)
# Glazed side wall, dark mullions and a layered evening skyline.
box(4.85,1.65,3.54,.1,3.3,2.52,cream)
box(4.85,.42,-1.26,.1,.84,7.08,cream)
box(4.85,2.87,-1.26,.1,.86,7.08,cream)
for z in [-4.78,-3.02,-1.26,.5,2.26]:
    box(4.79,1.65,z,.14,1.66,.087,ink)
for y in [.86,1.15,2.42]:
    box(4.79,y,-1.26,.11,.06,7.1,ink)
group='Shop'
for i in range(13):
    h=1.2+.5*sin(i*3.4)
    box(10,h/2,i*1.55-7,1.8,h,1.56,'39354C')
    for j in range(2):
        box(9.08,h-.28,i*1.55-7+j*.5,.05,.27,.23,'LFFB36D')
for z in [-2.7,3.3,6.4]:
    box(7.6,1.47,z,.067,2.94,.067,ink)
    box(7.48,2.95,z,.42,.083,.19,'LFFBA6A')
    box(7.6,.01,z,3.5,.02,.09,cream)
group='CornerSales'
# BackOfficeLarge supplies the rest of the wall and the staff doorway.
box(-1.31,1.65,4.85,6.98,3.3,.1,cream)
for y,h,col in [(.42,.84,pine),(2.67,.22,pine),(2.49,.06,orange),(.08,.15,ink)]:
    # Project the kick plate beyond the wall panels to avoid coplanar faces.
    thickness = .06 if col == ink else .025
    for x in [-4.79,4.79]:box(x,y,0,thickness,h,9.6,col)
    spans = [(-1.31,6.98),(2.86,1.36),(4.71,.18)] if y < 2.3 else [(0,9.6)]
    for x,w in spans:box(x,y,4.77,w,h,thickness,col)
box(0,3.36,0,9.7,.12,9.7,'D8CFBD')
for i in range(-3,4):
    box(i*1.2,3.291,0,.019,.02,9.6,'908979')
    box(0,3.291,i*1.2,9.6,.02,.019,'908979')
for x in [-3,-.6,1.8]:
    for z in [-3,-.6,1.8, 4.2]:
        box(x,3.25,z,1.18,.09,.47,steel)
        box(x,3.193,z,1.12,.032,.41,glow)
for side in [-1,1]:
    x=side*2.85
    box(x,.25,-4.8,3.9,.5,.15,pine)
    box(x,2.95,-4.8,3.9,.7,.15,pine)
    for y in [.52,1.05,2.6]:box(x,y,-4.8,3.9,.065,.1,ink)
    for i in range(4):box(side*(.9+1.3*i),1.55,-4.8,.09,3.1,.19,ink)
box(0,2.96,-4.8,1.8,.7,.15,pine)
box(0,2.58,-4.8,1.8,.09,.17,ink)
group='Shop'
box(0,.0,-5.55,12,.04,1.45,'AAA399')
for i in range(-6,7):
    box(i*2.4,.002,-9,.09,.01,4,cream)
    h=rng.uniform(2.1,4.2)
    box(i*2.4,h/2,-13,2.4,h,2,'484461')
    for j in range(3):box(i*2.4+j*.55-.55,1.6,-11.98,.32,.55,.03,rng.choice(['LFCAD61','302E49']))
for x in [-4,3.7]:
    box(x,2,-9,.09,4,.09,ink)
    box(x,4,-9,.6,.12,.42,'LFFB368')
group='CornerSales'
# Coolers
colors=['C74130','DB9434','307879','A54757','628736','485D97']
for x in [-3.9,-2.57,-1.24,.09,1.42,2.75]:
    box(x,1.12,4.25,1.33,2.24,.86,ink)
    box(x,1.16,3.808,1.21,1.83,.03,'426377')
    for dx in [-.604,.604]:box(x+dx,1.18,3.66,.025,1.86,.04,glow)
    for j in range(5):
        y=.26+j*.352
        box(x,y,3.675,1.2,.035,.32,'ABB7BA')
        for i in range(7):
            a=x+(i-3)*.161
            rings(a,3.68,[(y+.02,.057,.057),(y+.207,.057,.057),(y+.24,.03,.03),(y+.29,.03,.03)],colors[(i//3+j)%6],8)
            box(a,y+.136,3.62,.078,.044,.008,cream)
    box(x+.55,1.13,3.47,.04,.47,.04,steel)
# Two stocked aisles
top=aisle_height("CornerSales")
for x in [-3.55,-1.46]:
    for z in [-.3,1.55]:
        box(x,(top-.05)/2,z,.08,top-.05,1.84,steel)
        for j in range(3):
            y=.13+j*.357
            box(x,y,z,.92,.045,1.84,cream)
            box(x,y-.03,z,.93,.04,1.84,orange)
            for side in [-1,1]:
                for i in range(9):
                    a=x+side*.29;b=z+(i-4)*.2
                    h=rng.choice([.235,.278,.304])
                    box(a,y+h/2+.024,b,.266,h,.185,colors[(i//3+j+int(z*2))%6])
                    box(a+side*.134,y+h*.66,b,.009,.047,.146,white)
                    box(a+side*.134,y+h*.4,b,.009,.024,.09,cream)
                    box(a,y+h*.69,b-.094,.195,.043,.008,cream)
                    box(a,y+h*.38,b-.095,.094,.05,.01,orange)
                    for t in range(3):
                        box(a+side*.135,y+h*.32+t*.018,b-.045,.012,.009,.056-.012*t,white)
        box(x,(top-.05)/2,z-.929,.93,top-.05,.034,pine)
        box(x,top-.025,z-.013,.93,.05,1.866,cream)
        for j in range(3):box(x,top-.24-j*.155,z-.953,.69-j*.12,.083,.02,[orange,white,cream][j])
# Counter and staff-facing register
box(2.71,.515,.25,4.06,1.03,.83,pine)
for i in range(49):box(.73+i*.082,.51,-.18,.022,.93,.022,'306662')
box(2.71,.08,.25,4.09,.16,.89,ink)
box(2.71,.983,.25,4.13,.055,.9,orange)
box(2.71,1.045,.25,4.19,.09,.99,cream)
for x in [3.18,3.67,4.16]:
    box(x,1.19,.24,.45,.19,.42,wood)
    for i in range(5):
        box(x+(i-2)*.081,1.31,.22,.072,.18,.22,colors[i],-.15)
        box(x+(i-2)*.081,1.34,.095,.059,.028,.012,cream)
group='Till'
x=1.53
box(x,1.185,.17,.85,.185,.62,ink)
box(x,1.33,.18,.81,.13,.58,'D6BB93')
box(x,1.46,.24,.79,.13,.48,cream,-.30)
box(x,1.56,.414,.78,.31,.17,cream)
box(x,1.614,.322,.65,.126,.025,'172A29')
for j in range(4):
    for i in range(7):
        box(x+(i-3)*.089,1.482+j*.025,.015+j*.081,.076,.05,.065,orange if i==6 else ink,-.30)
group='Drawer'
box(x,1.125,.15,.8,.035,.554,ink)
box(x,1.174,-.135,.82,.144,.036,'434044')
box(x,1.168,-.159,.165,.028,.03,steel)
for i in range(5):box(x+(i-2)*.196,1.162,.15,.014,.065,.538,steel)
for z in [.15,.41]:box(x,1.162,z,.79,.064,.015,steel)
for i in range(8):
    group='Bundle'+str(i)
    a=x+((i%4)-1.5)*.196;b=.023+(i//4)*.248
    box(a,1.177,b,.155,.057,.205,'88A063')
    box(a,1.207,b,.126,.005,.174,'436348')
    box(a,1.211,b,.104,.005,.155,'94A970')
    box(a,1.18,b,.16,.069,.05,'F6DF9F')
# Clerk
group='Clerk'
x=2.62;z=1.17
skin='A96545'; hair='30242A'
for s in [-1,1]:
    box(x+s*.113,.51,z,.2,1.01,.23,ink)
    box(x+s*.113,.075,z-.045,.21,.15,.34,hair)
    a=x+s*.286
    rings(a,z,[(.92,.058,.065,-.08),(1.17,.071,.078),(1.39,.075,.08)],skin)
    rings(a,z,[(.79,.049,.046,-.09),(.89,.064,.068,-.09),(.95,.055,.063,-.08)],skin)
    rings(a,z,[(1.23,.093,.105),(1.43,.107,.122),(1.495,.07,.09)],pine)
    rings(a,z,[(1.233,.094,.106),(1.261,.095,.107)],orange)
rings(x,z,[(.93,.239,.167),(1.12,.233,.163),(1.4,.296,.179),(1.48,.28,.135),(1.53,.119,.102)],pine,12)
rings(x,z,[(1.47,.094,.091),(1.65,.085,.083)],skin)
rings(x,z,[(1.493,.163,.137),(1.55,.107,.107)],'123C38')
box(x+.136,1.389,z-.16,.115,.049,.022,cream)
rings(x,z,[(1.565,.072,.092,-.035),(1.628,.126,.128,-.021),(1.756,.148,.15),(1.874,.132,.139),(1.9,.094,.11)],skin,12)
rings(x,z,[(1.796,.154,.155),(1.89,.163,.168),(1.952,.122,.133),(1.97,.073,.085)],hair,12)
for s in [-1,1]:
    box(x+s*.139,1.695,z,.044,.081,.055,skin)
    box(x+s*.052,1.727,z-.14,.056,.018,.012,white)
    box(x+s*.052,1.728,z-.148,.021,.021,.008,hair)
    box(x+s*.054,1.76,z-.146,.081,.016,.018,hair)
    box(x+s*.139,1.783,z-.04,.021,.083,.085,hair)
rings(x,z-.145,[(1.675,.027,.032),(1.745,.011,.008)],'975337',5)
box(x,1.635,z-.15,.077,.009,.009,hair)
# Street frontage, service lane and painted perimeter curbs.
group='Street'
for side in (-1,1):
    box(0,.002,(-11.52 if side<0 else 12.85),18,.024,.09,'E8BB66')
    box(side*8.93,.002,.67,.09,.024,24.4,'E8BB66')
    for i in range(20):
        z=-10.95+i*1.23
        box(side*9.15,.045,z,.31,.12,1.21,'A59A95')
    for i in range(15):
        box(-8.4+i*1.2,.045,-11.76 if side<0 else 13.09,1.18,.12,.3,'A59A95')
# Wrap the road markings around the service side.
for i in range(10):
    box(-6.95,-.005,-9.7+i*2.3,.095,.009,1.18,'E9DEC4')
for i in range(8):
    box(-8+i*2.23,-.005,10.68,1.18,.009,.095,'E9DEC4')
for x,z,w,d in [(-4.96,.04,.14,9.76),(-1.29,4.98,6.5,.14),(2.1,6.75,.14,3.68),
                (4.08,8.7,3.96,.14),(6.06,6.75,.14,3.92),(4.97,-.04,.14,9.52)]:
    box(x,.026,z,w,.082,d,'AFA89B')
# Cap the exposed storefront, office and rear walls.
for x,z,w,d in [(0,0,9.96,9.96),(4.08,6.81,3.96,3.66)]:
    box(x,3.43,z,w,.13,d,pine)
    box(x,3.53,z,w+.04,.074,d+.04,orange)
    box(x,3.6,z,w+.08,.08,d+.08,ink)
for x in (-4.77,-.91,.91,4.77):
    box(x,1.68,-4.89,.105,3.35,.115,pine)
box(0,2.98,-4.94,9.86,.45,.15,cream)
for x in (-3.1,0,3.1):
    box(x,2.64,-4.98,1.86,.055,.12,'LFFF1C1')
for x in (-4.5,-1.32,1.86):
    box(x,1.66,4.93,.11,3.32,.08,pine)
for z in (-4.36,-1.46,1.46,4.36):
    box(-4.92,1.66,z,.06,3.32,.115,pine)
    box(-4.98,2.61,z,.085,.16,.57,'LFFDA8B')
# Neighboring blocks continue beyond the invisible boundary on the newly visible sides.
sky=random.Random(71)
for i in range(13):
    for west in (True,False):
        p=i*2.3-13.8
        h=sky.choice((3.3,4.7,6.1,7.5))
        x,z=(-11.7,p) if west else (p,15.3)
        box(x,h/2-.1,z,2.32,h+.2,2.32,sky.choice(('474258','39354C','51455B')))
        box(x,h,z,2.37,.17,2.37,ink)
        for row in range(int(h/1.4)):
            for offset in (-.57,.1,.77):
                shade=sky.choice(('LFFBB76','292B43','292B43','LFFDC96'))
                if west:box(x+1.17,1.1+row*1.4,z+offset,.045,.62,.38,shade)
                else:box(x+offset,1.1+row*1.4,z-1.17,.38,.62,.045,shade)
# Continuous sunset behind all four streets, including the view straight up.
skyline=['LFE995F','LE67B6E','LC96178','L984E72','L70486D','L594668','L493F65','L453B65']
for i,col in enumerate(skyline):
    low=-3 if i==0 else 1+i*1.18
    high=35 if i==7 else 1+(i+1)*1.18
    for j in range(48):
        a,b=j*pi/24,(j+1)*pi/24
        vertices=[(32*cos(t),y,32*sin(t)) for t,y in [(a,low),(a,high),(b,high),(b,low)]]
        add(vertices,[(3,2,1,0)],col)
box(0,35,0,66,.1,66,'L453B65')
box(0,-.14,0,34,.1,36,'595359')
# The exit badge faces the player. Its footprint stays fixed on the asphalt.
group='ExitRing'
for j in range(12):
    a=j*pi/6
    points=[(r*cos(t),.007,r*sin(t)) for r,t in [(.83,a),(.83,a+.43),(.93,a+.43),(.93,a)]]
    add(points,[(0,1,2,3),(3,2,1,0)],'LFFC445')
group='ExitBadge'
def face(points,z,col):
    add([(x,y,z) for x,y in points],[tuple(range(len(points)))],col)
for radius,z,col in [(.54,0,'LFFC445'),(.487,-.006,'132224')]:
    face([(radius*cos((i+.5)*pi/8),radius*sin((i+.5)*pi/8)) for i in range(15,-1,-1)],z,col)
for x,y,w,h in [(-.236,0,.052,.534),(-.073,.244,.34,.052),(-.073,-.244,.34,.052),(.075,.178,.05,.14),(.075,-.178,.05,.14),(.073,0,.29,.058)]:
    box(x,y,-.016,w,h,.01,'LFFF5DE')
face([(.18,.142),(.348,0),(.18,-.142)],-.023,'LFFC445')
face([(-.11,-.58),(.11,-.58),(0,-.7)],-.015,'LFFC445')

# Merge geometry by movable part. Material names carry the palette into Unity.
materials={}
for name,(vertices,faces,cols) in parts.items():
    mesh=bpy.data.meshes.new(name)
    mesh.from_pydata(vertices,[],faces)
    obj=bpy.data.objects.new(name,mesh)
    bpy.context.collection.objects.link(obj)
    palette=list(dict.fromkeys(cols))
    for color in palette:
        if color not in materials:
            mat=bpy.data.materials.new('Swatch_'+color)
            mat.diffuse_color=tuple((v/255)**2.2 for v in bytes.fromhex(color[-6:]))+(1,)
            materials[color]=mat
        mesh.materials.append(materials[color])
    for poly,col in zip(mesh.polygons,cols):poly.material_index=palette.index(col)
    mesh.update()
    if name in ('Drawer','Clerk') or name.startswith('Bundle'):
        edge=obj.modifiers.new("Soft edges",'BEVEL')
        edge.width=.004
        edge.segments=1
        edge.limit_method='ANGLE'
        edge.angle_limit=.7
out=Path(__file__).resolve().parents[1]/'Assets/Resources/CornerShop.fbx'
exec((Path(__file__).with_name('room_export.py')).read_text())
export_site('CornerShop',{'CornerSales':(0,0,['CornerSales'])})

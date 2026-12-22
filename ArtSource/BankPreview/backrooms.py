"""From project root: blender -b -t 3 --factory-startup --python-exit-code 1 -P ArtSource/BankPreview/backrooms.py"""
from pathlib import Path
source=Path('ArtSource/BankPreview/build.py').read_text()
exec(source[:source.index("wall(-10.71")])
exec(source[source.index("start('02"):source.index("vault=append")])
dest=dest/'Backrooms'
dest.mkdir(exist_ok=True)
s.cycles.samples=5
teal=mat('296A69');bluegrey=mat('3A515C');peach=mat('ED7954');sand=mat('E9D7AB');cloud=mat('AEC1B7');grey=mat('829299');leaf=mat('49845B');lime=mat('88AC5C');clay=mat('BB543C')
def roomlight(x,y,power=110,c=(.72,.91,1)):
 light(x,y,3.12,power,2.4);b.context.object.data.color=c
 B(x,y,3.27,1.43,.34,.07,black);B(x,y,3.22,1.36,.28,.04,lit)
def run(x1,x2,y,col=teal):
 x=(x1+x2)/2;w=x2-x1
 for z,h,d,m in [(1.68,3.36,.14,sand),(.58,1.16,.16,col),(1.17,.065,.18,peach),(.1,.2,.18,black),(3.25,.18,.18,col)]:
  B(x,y,z,w,d,h,m)
def side(x,a,d,col=teal):
 for z,h,w,m in [(1.68,3.36,.14,sand),(.58,1.16,.16,col),(1.17,.065,.18,peach),(.1,.2,.18,black),(3.25,.18,.18,col)]:
  B(x,(a+d)/2,z,w,d-a,h,m)
def sign(x,y,z,msg,w=1.6,col=teal):
 B(x,y,z,w,.071,.37,col,.012);text(msg,x,y-.048,z,.173,cream)
def officefront(a,d,y,x,label,col=teal):
 run(a,x-.64,y,col);run(x+.64,d,y,col);door(x,y,1.28,label)
def palm(x,y):
 cyl(x,y,.28,.34,.55,clay);hoop(x,y,.55,.34,.038,peach);cyl(x,y,.556,.31,.02,oak)
 for j in range(3):
  u=x+.12*cos(j*2.1);v=y+.12*sin(j*2.1);h=1.12+j*.37
  cyl(u,v,(h+.54)/2,.033,h-.54,wood)
  for k in range(9):
   ang=k*2*pi/9+j;size=.55+.14*(k%3)
   me=b.data.meshes.new('Palm frond')
   me.from_pydata([(0,0,0),(-.125,size*.45,.23),(0,size,-.18+.15*(k%3)),(.125,size*.45,.23),(0,size*.49,.28)],[],[(0,1,4),(1,2,4),(2,3,4),(3,0,4)])
   ob=b.data.objects.new('Palm frond',me);b.context.collection.objects.link(ob);ob.location=u,v,h;ob.rotation_euler.z=ang;me.materials.append(leaf if k%2 else lime)
start('08  Sunset lobby')
wall(0,8.55,3.55)
for a in [-1,1]:
 palm(a*1.48,7.53);palm(a*8.47,2)
 for k in range(9):B(a*6.12,-.16,2.63-k*.197,9.38,.145,.036,wood).rotation_euler.x=.31
B(0,8.45,1.8,3.25,.09,2.41,brass);B(0,8.385,1.8,3.16,.055,2.32,green)
cyl(0,8.33,2.23,.52,.04,peach).rotation_euler.x=pi/2
for j in range(4):B(0,8.293,1.85+j*.117,1.12,.025,.062-j*.011,green)
text('R O Y A L E',0,8.28,1.42,.385,cream);text('S A N   R O S A R I O',0,8.28,1.06,.143,gold)
b.ops.object.light_add(type='SUN',location=(0,-4,6));sun=b.context.object;sun.data.energy=5;sun.data.color=(1,.67,.41);sun.data.angle=.045;sun.rotation_euler=Vector((.52,1,-.385)).to_track_quat('-Z','Y').to_euler()
start('09  Staff passages')
B(0,18.99,-.116,22,10,.18,black)
for x in range(-11,11):
 for j in range(10):
  if j<3 and (x< -5 or 5<=x<8):continue
  B(x+.5,14.5+j,-.026,.991,.991,.05,cloud if (x+j)%2 else stone)
B(0,19,3.47,22,10,.16,sand)
side(-11,17.7,24);side(11,14,27.7)
for x,y in [(-3.42,15.9),(3.48,15.9),(-8,18.7),(-3.5,18.7),(1,18.7),(6,18.7),(9.6,18.7),(-4.48,21.7),(-8,23.1),(-1,23),(4.4,23),(9,23)]:roomlight(x,y)
# Rear loop narrowed by the records cage and the counting room.
for a,d,x in [(-11,-5.6,-9.8),(-3.4,2.4,.86),(4.4,11,8.8)]:
 officefront(a,d,19.72,x,'CASH OFFICE' if a==-11 else 'FILES' if a<0 else 'BREAK ROOM',bluegrey)
for x in [-5.6,-3.4,2.4,4.4]:side(x,19.72,22.17,bluegrey)
run(-3.4,2.4,22.17,bluegrey)
run(4.4,6,22.17);run(7.28,11,22.17);door(6.64,22.17,1.28,'STAFF')
# A return wall blocks the straight sightline from the west corridor.
run(-5.6,-3.4,19.72,bluegrey)
side(2.4,17.72,18.12)
# The cash office opens onto the protected approach through a second door.
officefront(-11,-5.6,22.17,-6.6,'CLEARING',bluegrey)
for x in [-10.3,-8.82]:
 B(x,21.53,.48,1.38,.73,.95,teal);B(x,21.53,.976,1.41,.78,.07,wood)
roomlight(-8.4,20.95);roomlight(-.5,20.86);roomlight(7.72,20.85,128,(1,.71,.47))
for x in [2.55,3.25,3.95]:B(x,20.94,.009,.36,.076,.012,peach)
for x in [-9.5,-3.37,3.44,9.5]:B(x,12.82,.034,1.54,.088,.01,brass)
for x,y in [(-3.46,17.1),(3.46,14.8),(-4.45,22.5),(3.46,21.95)]:B(x,y,.01,1.6,.11,.012,peach)
start('10  Security control')
for x in [-2.5,2.5]:side(x,14,17.7,bluegrey)
run(-2.5,2.5,17.7,bluegrey)
officefront(-2.5,2.5,14,1.48,'SECURITY',bluegrey)
B(-.87,15.83,.014,3,3.42,.02,bluegrey)
B(-.42,17.11,.39,3.92,.81,.77,teal);B(-.42,17.11,.804,3.96,.9,.066,wood)
B(-.36,17.56,1.81,4.04,.10,1.89,black)
sign(-.37,17.41,2.58,'CCTV    /    CONTROL    01',3.42,black)
roomlight(-.4,15.28,83,(.4,.82,1))
importprop('SecurityCamera',-2.12,17.48,2.87,pi)
importprop('SilentAlarm',1.09,16.89,.85,pi)
with b.data.libraries.load(str(root/'ArtSource/BackOffice/BackOffice.blend')) as (a,z):
 z.objects=['CCTVMonitor','SwivelChair','FilingCabinet','StockRack','DeliveryBoxes','Keyboard','Noticeboard','ShiftLedger','Coffee','WallClock','ManilaFolders','WindowBlinds','Radiator']
props={o.name.split('.')[0]:o for o in z.objects}
def prop(n,x,y,z=0,angle=0):
 o=props[n].copy();b.context.collection.objects.link(o);o.location=x,y,z;o.rotation_euler.z=angle;o['source_blend']='BackOffice/BackOffice.blend';return o
for i in range(5):
 for j in range(3):prop('CCTVMonitor',-1.71+i*.672,17.23,.844+j*.49)
prop('SwivelChair',-.44,15.85,0,-.48);prop('Keyboard',-.41,16.84,.85);prop('Coffee',.52,16.87,.85);prop('ShiftLedger',-1.35,16.85,.85)
prop('Noticeboard',-2.385,15.55,1.87,pi/2)
for x in [1.91,2.2]:
 B(x,17.18,1.16,.29,.7,2.3,black)
 for j in range(13):
  B(x,16.82,.25+.147*j,.265,.035,.121,bluegrey);B(x-.075,16.792,.25+.147*j,.036,.018,.025,lit if j%4 else peach)
start('11  Service and records')
sign(-4.47,19.597,2.22,'<    CLEARING      /      02',1.98,bluegrey)
sign(-4.47,19.597,1.79,'RECORDS      >',1.98,teal)
prop('Noticeboard',-2.36,19.59,1.78)
prop('Radiator',-4.46,19.49,.08,pi/2)
prop('WallClock',-5.99,19.58,2.28)
importprop('SecurityCamera',-3.33,19.58,2.82,pi)
prop('FilingCabinet',-5.13,20.28,0,pi)
prop('ManilaFolders',-5.13,20.28,1.263,pi)
prop('FilingCabinet',-4.41,20.28,0,pi)
prop('ManilaFolders',-4.41,20.28,1.263,pi)
sign(-2.29,23.88,1.7,'<   02',1.04,bluegrey)
for x in [-2.97,-2.27,-1.57,-.87,-.17,.53,1.23,1.93]:
 prop('FilingCabinet',x,21.72);prop('ManilaFolders',x,21.71,1.263)
for x in [8.2]:side(x,14,17.7)
officefront(8.2,11,14,9.49,'LOCKERS');run(8.2,11,17.7)
for i in range(5):
 x=8.56+i*.51
 B(x,17.27,1.08,.49,.63,2.16,bluegrey);B(x,16.939,1.1,.45,.04,2,teal)
 for j in range(4):B(x,16.91,1.85-j*.06,.29,.02,.02,black)
 B(x-.15,16.89,1.07,.052,.06,.17,brass)
roomlight(9.55,15.7)
prop('Noticeboard',6.59,19.84,1.8,pi)
for x in [5.09,5.95,6.81,7.67]:
 B(x,20.23,.45,.82,.72,.89,teal);B(x,20.23,.927,.86,.76,.062,cream)
prop('Coffee',6.83,20.33,.96)
cyl(9.77,21,.41,.14,.8,black);cyl(9.77,21,.844,.71,.07,wood)
for x in [8.7,10.61]:prop('SwivelChair',x,21,0,pi/2 if x>9 else -pi/2)
start('12  Rear wing')
B(3.8,25.85,-.09,14.4,3.7,.15,stone);B(3.8,25.85,3.46,14.4,3.7,.18,sand)
officefront(-3.4,1.5,24,-.56,'OPERATIONS')
side(1.5,24,27.7);run(-3.4,11,27.7);side(6.5,24,27.7)
officefront(1.5,6.5,24,2.73,'INTERVIEW');officefront(6.5,11,24,9.6,'DELIVERIES')
for x in [-.84,4.24,8.8]:roomlight(x,25.63,139,(1,.78,.56))
for x in [3.11,4.01,4.91]:prop('SwivelChair',x,26.91,0,pi);prop('SwivelChair',x,24.91)
B(4,25.92,.78,3.04,1.08,.11,wood,.045)
for x in [2.93,5.07]:B(x,25.92,.38,.12,.88,.74,black)
prop('ShiftLedger',4.42,25.92,.84);prop('Coffee',3.1,25.85,.84)
prop('WallClock',4,27.58,2.11)
prop('StockRack',10.51,25.84);prop('DeliveryBoxes',10.51,25.84,.198,-pi/2)
prop('Noticeboard',8.58,27.58,1.91)
prop('FilingCabinet',-2.89,26.89);prop('ManilaFolders',-2.89,26.89,1.263)
prop('FilingCabinet',-2.89,26.16);prop('ManilaFolders',-2.89,26.16,1.263)
prop('Noticeboard',-2.42,22.05,1.84)
prop('ShiftLedger',5.23,20.19,.97)
prop('Coffee',9.7,21,.89)
prop('WindowBlinds',4.01,27.58,1.72,pi/2)
prop('Radiator',4.01,27.51,.04,pi/2)
prop('StockRack',-10.69,23.05);prop('DeliveryBoxes',-10.69,23.05,.198,-pi/2)

prop('SwivelChair',-1.03,25.91);prop('FilingCabinet',.89,27.14);prop('Noticeboard',-1,27.56,2)
prop('StockRack',7.28,26.4);prop('DeliveryBoxes',7.28,26.4,.198,-pi/2)
for i in range(3):
 for j in range(2):
  x=8.21+.76*i;z=.30+.59*j;B(x,27.08,z,.73,.71,.58,wood,.015);B(x,27.08,z+.291,.12,.71,.012,cream);B(x,26.72,z,.26,.02,.13,paper)
append('13  Operations','Garage/Banana/BananaDesk.blend',-1.04,26.99)
for n,x in [('RoyaleRestroom',-9.1),('RoyaleJanitor',-5.79),('RoyaleOffice',6.3)]:
 append(n,'Jewelry/Showroom/'+n+'.blend',x,14.1 if n=='RoyaleOffice' else 14)
vault=append('14  Reserve','Vault/RoyaleVault.blend',-7.2,24)
for x in [-9.2,-5.2]:roomlight(x,25.6)
start('15  Cash handling')
for j,o in enumerate(sorted([o for o in vault.objects if o.name.startswith('WestBundle')],key=lambda o:o.name)[:18]):
 duplicate=o.copy();b.context.collection.objects.link(duplicate);duplicate.location+=Vector((-.48, -4.22,.069))
prop('ShiftLedger',-8.76,21.53,1.02)
start('16  Studio')
B(0,14,-.32,180,180,.17,black)
exec(source[source.index('def camera('):source.index('overview=camera(')])
cams=[camera('Lobby',(-1,1.06,1.62),(.14,8,1.49),17),camera('Security',(1.55,14.28,1.6),(-.48,16.89,1.41),19),camera('Staff hall',(-3.42,14.35,1.61),(-4.18,19.8,1.54),19),camera('Clearing',(-6.54,20.15,1.6),(-7.13,24,1.39),23)]
overview=camera('Cutaway',(3,-3,56),(0,13.8,1.25),32.7,True)
s.camera=cams[0];s.render.resolution_x=1280;s.render.resolution_y=760
b.ops.file.pack_all();b.ops.wm.save_as_mainfile(filepath=str(dest/'RoyaleBackrooms.blend'),compress=True)
def render(cam,w,h):
 s.camera=cam;s.render.resolution_x=w;s.render.resolution_y=h;s.render.filepath=str(dest/(cam.name+'.png'));b.ops.render.render(write_still=True)
for cam in cams:
 if '--' in sys.argv and cam.name not in sys.argv:continue
 if cam.name=='Clearing':
  for o in s.objects:
   if 'CLEARING hinge' in o.name:o.rotation_euler.z=pi/2
 render(cam,1280,760)
for o in list(s.objects):
 if o.type=='LIGHT':o.hide_render=True
 if o.type not in ('MESH','FONT'):continue
 if o.users_collection[0].name in ('05  Ceiling','04  Windows and main entrance') or o.name=='Roof':o.hide_render=True
 if o.matrix_world.translation.z>3.05 and o.dimensions.z<.65:o.hide_render=True
for x in [-7,0,7]:
 for y in [3,12,21,27]:light(x,y,10,1190,7)
s.world.node_tree.nodes['Background'].inputs[1].default_value=1.2
render(overview,1480,1640)
# A separate, straight-down Blender camera for the review plan.
plan=camera('Plan',(0,13.84,45),(0,13.84,0),29.9,True)
start('17  Plan key')
for x,y,msg in [(-7.2,24.98,'RESERVE'),(-.96,25.26,'OPERATIONS'),(4,25.42,'INTERVIEW'),(8.78,25,'DELIVERIES'),(-8.42,20.56,'CASH OFFICE'),(-.5,20.55,'RECORDS'),(7.55,20.68,'BREAK ROOM'),(-9.1,15.25,'RESTROOM'),(-5.79,15.26,'SUPPLY'),(0,15.24,'SECURITY'),(6.3,15.19,'MANAGER'),(9.6,15.23,'LOCKERS'),(-5.1,9.86,'TELLERS'),(5.1,9.86,'TELLERS'),(0,3.1,'LOBBY'),(0,.51,'ENTRANCE')]:
 w=.208*len(msg)+.59
 B(x,y,3.94,w,.594,.035,black);B(x-w/2+.055,y,3.97,.101,.594,.029,peach if msg in ['SECURITY','RESERVE','CASH OFFICE'] else gold)
 text(msg,x+.045,y,3.99,.388,lit);b.context.object.rotation_euler=(0,0,0);b.context.object.visible_shadow=False
render(plan,1340,1680)

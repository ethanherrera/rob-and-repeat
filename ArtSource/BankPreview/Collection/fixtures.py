"""Standalone bank hardware and displays. Run from project root."""
from pathlib import Path
source=Path('ArtSource/BankPreview/build.py').read_text()
exec(source[:source.index("start('01  Banking hall")])
exec(source[source.index('def camera('):source.index('overview=camera(')])
dest=dest/'Collection'
s.cycles.samples=4
s.world.node_tree.nodes['Background'].inputs[0].default_value=(.55,.63,.73,1)
s.world.node_tree.nodes['Background'].inputs[1].default_value=.72
slate=mat('29414A');mint=mat('67C7AF');coral=mat('DE6242');steel=mat('79939B',.42);teal=mat('236D63')
def disc(x,y,z,r,m):
 cyl(x,y,z,r,.012,m).rotation_euler.x=pi/2
def tag(t,x,y,z,h,m=cream):
 text(t,x,y,z,h,m);b.context.object.data.extrude=.0005
exec((dest/'bank_cash.py').read_text())
cash_mesh=load_cash()
start('01  Staff lockers')
for i in range(3):
 x=-2.3+i*.41
 B(x,0,.99,.41,.45,1.98,green,.014)
 for j in range(2):
  z=.54+j*.93
  B(x,-.235,z,.385,.035,.898,teal,.01)
  for k in range(4):B(x,-.256,z+.24+k*.033,.23,.012,.014,black)
  B(x-.122,-.265,z,.052,.035,.151,brass,.009);disc(x-.122,-.289,z+.034,.016,black)
  tag('0'+str(i+1+3*(1-j)),x,-.257,z+.108,.065)
start('02  Safe deposit boxes')
B(-.47,0,1,1.45,.49,2,black,.018)
for i in range(4):
 for j in range(8):
  x=-.992+i*.348;z=.183+j*.233;y=-.263-(.23 if (i,j)==(2,4) else 0)
  B(x,y+.19,z,.337,.41,.22,steel,.009)
  B(x,y-.022,z,.324,.024,.199,brass,.009)
  B(x,y-.038,z+.032,.166,.015,.052,black)
  tag(str(101+i+4*(7-j)),x,y-.048,z+.032,.042)
  for a in [-1,1]:
   disc(x+a*.108,y-.05,z-.04,.023,gold);B(x+a*.108,y-.059,z-.04,.005,.006,.021,black)
start('03  Brochure stand')
x=.71
B(x,0,.036,.58,.4,.072,black,.015);B(x,0,.76,.55,.12,1.45,green,.015)
tag('R O Y A L E',x,-.064,1.365,.078,gold)
for j in range(3):
 z=.32+j*.34
 for i,m in enumerate([coral,mint,cream]):
  u=x+(i-1)*.157
  B(u,-.102,z+.083,.146,.069,.244,m)
  disc(u,-.143,z+.131,.037,green);tag('R',u,-.153,z+.131,.044)
  for k in range(3):B(u,-.14,z+.036+.014*k,.106,.005,.006,green)
 B(x,-.109,z-.044,.54,.18,.036,wood)
 B(x,-.187,z,.54,.02,.064,brass)
start('05  Sorting table')
B(2,0,.55,1.56,.77,1.1,green,.02);B(2,0,1.109,1.64,.87,.021,cream)
start('06  Note counter')
x=2.397
B(x,-.06,1.204,.436,.39,.17,slate,.023);B(x,.028,1.337,.428,.222,.195,ivory,.026)
for a in [-1,1]:B(x+a*.19,-.067,1.283,.054,.382,.252,cream,.014)
B(x,-.088,1.357,.302,.025,.122,black)
tag('00240',x,-.104,1.357,.067,mint)
for a in [-1,1]:
 cyl(x+a*.079,-.124,1.287,.028,.096,black).rotation_euler.y=pi/2
pack(x,.025,1.436).rotation_euler.z=pi/2
start('07  Staff reader')
x=2.64
B(x,.28,1.36,.162,.087,.48,black,.015);B(x,.231,1.387,.134,.02,.196,green,.01)
B(x,.215,1.45,.092,.013,.014,mint)
tag('STAFF',x,.215,1.404,.032)
for i in range(3):B(x,.215,1.35-i*.017,.032+i*.014,.01,.007,cream)
start('08  Cash sorting')
for i in range(3):
 for j in range(2):pack(1.58+i*.188,-.29+j*.224,1.12)
start('09  Catalogue')
B(0,0,-.055,60,60,.1,slate)
for x in (-3,2,4):
 light(x,-3,5,390,4)
light(0,2,4,550,3)
cams=[camera('Fittings',(3,-13,5),(0,0,.98),6.28,True),camera('Cash desk',(2.71,-2.19,2.02),(1.98,-.11,1.266),41)]
s.camera=cams[0];s.render.resolution_x=1800;s.render.resolution_y=829
b.ops.file.pack_all();b.ops.wm.save_as_mainfile(filepath=str(dest/'RoyaleFixtures.blend'),compress=True)
for i,c in enumerate(cams):
 s.camera=c
 if i:s.render.resolution_x=1440;s.render.resolution_y=880
 s.render.filepath=str(dest/(c.name+'.png'));b.ops.render.render(write_still=True)

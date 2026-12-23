"""Blender LTS from project root. Review frames 1 (closed) and 70 (open)."""
from pathlib import Path
src=Path('ArtSource/BankPreview/Collection/fixtures.py').read_text()
exec(src[:src.index("start('01  Staff lockers")])
exec(source[source.index('def append('):source.index('vault=append')])
dest=dest/'Loot';dest.mkdir(exist_ok=True)
s.cycles.samples=4;s.render.resolution_x=1120;s.render.resolution_y=760
s.render.image_settings.file_format='PNG'
s.timeline_markers.new('Secured',frame=1);s.timeline_markers.new('Open',frame=70);s.frame_end=70
cams=[]
def shot(name,pos,target,lens):
 o=camera(name,pos,target,lens);cams.append(o);return o
def travel(o,d):
 o.keyframe_insert('location',frame=1);o.location+=Vector(d);o.keyframe_insert('location',frame=70)
def table(x,w=2):
 B(x,0,-.07,w,1.7,.14,wood,.015);B(x,0,-.012,w-.04,1.66,.024,brass)
 B(x,0,.001,w-.055,1.645,.006,green)
 for i in [-1,1]:B(x+i*(w/2-.08),0,.006,.003,1.55,.002,brass)
 light(x-1,-1,2.6,110,2);light(x+1,.7,2,95,1.6)
def tray(name,x,y,z,w,d,h):
 p=rig(name,x,y,z)
 def part(a,v,c,l,r,k,m):
  o=B(x+a,y+v,z+c,l,r,k,m,.007);bind(o,p)
 part(0,0,.008,w,d,.016,black)
 for a in (-1,1):part(a*(w/2-.007),0,h/2,.014,d,h,slate)
 part(0,d/2-.008,h/2,w,.016,h,slate)
 part(0,-d/2,h/2,w+.012,.025,h,teal)
 part(0,-d/2-.018,h/2,w-.02,.012,h-.026,green)
 part(0,-d/2-.04,h/2,.12,.037,.021,brass)
 return p
exec((dest.parent/'teller.py').read_text())
def colors(c):
 for o in c.objects:
  for slot in o.material_slots:
   v=slot.material.name.split('.')[0].removeprefix('Swatch_')
   if len(v)==6:slot.material=mat(v,.18)
   elif v.startswith('L'):slot.material=lit
for x,size in [(5,'Small'),(10,'Large')]:
 c=append('02  '+size+' safe','Safes/Safe'+size+'.blend',x,0);colors(c)
 case=next(o for o in c.objects if not o.parent);case.rotation_euler.z=pi
 door=next(o for o in c.objects if o.name.split('.')[0]=='Door')
 door.keyframe_insert('rotation_euler',frame=1);door.rotation_euler.z=1.92;door.keyframe_insert('rotation_euler',frame=70)
 table(x,2.4)
 for i in range(3):
  for j in range(2):
   for k in range(3):pack(x+(i-1)*.166,-.115+j*.213,.083+k*.069)
 if size=='Large':
  for i in range(3):
   for j in range(3):
    for k in range(2):bar(x+(i-1)*.159,-.166+j*.081,.489+k*.057)
 shot(size, (x-.69,-2.15,1.21),(x+.24,0,.42 if size=='Large' else .28),36 if size=='Large' else 45)
start('03  Private deposits')
table(15)
for i in range(-1,2):
 for j in range(3):
  x=15+i*.42;z=.013+j*.186
  B(x,0,z,.42,.462,.015,slate)
  for a in [-1,1]:B(x+a*.206,0,z+.093,.008,.462,.186,black)
  p=tray('Deposit '+str(105+i-3*(j-1)),x,0,z+.01,.389,.43,.16)
  bind(B(x,-.247,z+.126,.37,.015,.065,brass),p)
  tag(str(105+i-3*(j-1)),x,-.257,z+.125,.044,black);bind(b.context.object,p)
  for a in [-1,1]:
   disc(x+a*.136,-.261,z+.125,.019,black);bind(b.context.object,p)
   bind(B(x+a*.136,-.268,z+.125,.004,.004,.018,gold),p)
  if i==0 and j==1:
   for a in (-1,1):pack(x+a*.086,-.083,z+.03,p)
   travel(p,(0,-.39,0))
B(15,0,.58,1.26,.49,.028,brass,.01)
shot('Deposits',(15.57,-1.64,1.34),(15,-.12,.27),43)
start('04  Armoured courier case')
table(20)
B(20,0,.072,.716,.449,.132,black,.021)
B(20,0,.141,.702,.44,.014,slate)
for a in [-1,1]:
 B(20+a*.343,0,.193,.026,.444,.08,black)
 B(20,a*.214,.193,.697,.022,.08,black)
 for j in [-1,1]:B(20+a*.334,j*.203,.08,.062,.061,.15,steel,.011)
 B(20+a*.204,-.237,.135,.071,.033,.078,brass,.008)
 B(20+a*.105,-.262,.096,.028,.088,.027,steel)
B(20,-.308,.095,.24,.04,.036,black,.009)
for i in range(3):
 for j in range(2):pack(20+(i-1)*.214,(j-.5)*.181,.149).rotation_euler.z=pi/2
p=rig('Case hinge',20,.218,.234)
for a,m in [(0,black),(-.036,teal),(.036,green)]:
 bind(B(20,0,.264+a,.72 if a==0 else .654,.454 if a==0 else .39,.062 if a==0 else .012,m,.016),p)
for rot,h in [(pi,.22),(0,.308)]:
 tag('R O Y A L E',20,0,h,.083,gold);o=b.context.object;o.rotation_euler.x=rot;bind(o,p)
p.keyframe_insert('rotation_euler',frame=1);p.rotation_euler.x=-1.82;p.keyframe_insert('rotation_euler',frame=70)
shot('Courier',(20.59,-1.31,1.06),(20,0,.299),41)
c=append('05  Reserve','Vault/RoyaleVault.blend',30,0);colors(c)
match_cart_cash(c.objects,cash_mesh)
for o in c.objects:
 if o.name.split('.')[0] in ['Wheel','VaultDoor']:
  o.keyframe_insert('location',frame=1);o.location.y+=.55;o.keyframe_insert('location',frame=24);o.location.x-=2.2;o.keyframe_insert('location',frame=70)
for x in [28,32]:light(x,1.6,3.06,210,2.3)
light(30,-2,3.7,450,3)
B(30,2.54,.44,1.35,.68,.88,green,.035);B(30,2.54,.9,1.39,.72,.05,brass,.013)
tag('R E S E R V E',30,2.19,.45,.14,gold)
for k in range(4):
 for i in range(7-k):
  for j in range(4):bar(30+(i-3+k*.5)*.163,2.36+j*.103,.926+k*.057)
shot('Vault',(30,-4.2,1.62),(30,.1,1.52),29)
inside=shot('VaultInterior',(30,.42,1.62),(30,2.51,1.21),12)
above=shot('Cutaway',(31,-3,10),(30,1.7,.92),8.8);above.data.type='ORTHO';above.data.ortho_scale=8.8
s.frame_set(70);s.camera=cams[0]
b.ops.file.pack_all();b.ops.wm.save_as_mainfile(filepath=str(dest/'RoyaleLoot.blend'),compress=True)
for cam in cams:
 if '--' in sys.argv and cam.name not in sys.argv:continue
 s.camera=cam
 if cam==above:
  for o in c.objects:
   if o.name.split('.')[0] in ('Entrance','Roof','VaultDoor','Wheel'):o.hide_render=True
 for frame in ([70] if cam in (inside,above) else [1,70]):
  s.frame_set(frame);s.render.filepath=str(dest/(cam.name+('Open' if frame==70 else 'Closed')+'.png'));b.ops.render.render(write_still=True)

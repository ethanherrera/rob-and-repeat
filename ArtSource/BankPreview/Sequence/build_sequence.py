"""Run from repo root with blender -b -t 3 --factory-startup -P ArtSource/BankPreview/Sequence/build_sequence.py"""
from pathlib import Path
src=Path('ArtSource/BankPreview/backrooms.py').read_text()
exec(src[:src.index('cams=[camera')])
dest=dest.parent/'Sequence'
s.cycles.samples=5
s.render.resolution_x=1440;s.render.resolution_y=810
red=mat('CD3A28');rubber=mat('223039');steel=mat('AABAC2',.6)
def label(t,x,y,z,h,m=cream):
 text(t,x,y,z,h,m);b.context.object.data.extrude=.00035
def rod(a,d,r,m):
 v=Vector(d)-Vector(a);o=cyl(*((Vector(a)+Vector(d))/2),r,v.length,m);o.rotation_euler=v.to_track_quat('Z','Y').to_euler();return o
def disc(x,y,z,r,m):
 rod((x,y,z),(x,y-.008,z),r,m)
def lamp(x,y,z,p,t):
 light(x,y,z,p,.65);o=b.context.object;o.rotation_euler=(Vector(t)-o.location).to_track_quat('-Z','Y').to_euler()
start('17   Supply • maintenance kit')
x,y,z=-5.79,15.98,.93
B(x,y,z-.05,1.68,.69,.1,wood,.016)
for a in [-1,1]:B(x+a*.71,y,.44,.12,.56,.88,teal)
B(x,y,z+.068,.61,.32,.136,red,.012)
B(x,y,z+.14,.616,.326,.02,rubber)
B(x,y,z+.151,.58,.29,.012,bluegrey)
B(x,y+.16,z+.28,.61,.033,.28,red,.012)
B(x,y+.14,z+.28,.564,.01,.236,clay)
label('R O Y A L E',x,y+.13,z+.304,.065)
label('SERVICE   /   04',x,y+.13,z+.239,.027)
for a in [-1,1]:
 B(x+a*.21,y-.169,z+.105,.053,.016,.074,steel)
 B(x+a*.21,y-.18,z+.115,.037,.009,.04,black)
 B(x+a*.103,y-.182,z+.067,.025,.05,.031,black)
B(x,y-.207,z+.067,.22,.028,.029,rubber,.009)
for a in [-1,1]:
 def pt(u,v):return (x+u,y+a*v,z+.186)
 rod(pt(-.17,.064),pt(.078,0),.013,steel)
 rod(pt(-.176,.066),pt(-.008,.022),.022,peach)
 rod(pt(-.177,.067),pt(-.151,.060),.023,rubber)
 rod(pt(.07,.009),pt(.153,.022),.023,steel)
 rod(pt(.15,.022),pt(.194,.009),.014,silver)
cyl(x+.075,y,z+.189,.036,.049,steel);cyl(x+.075,y,z+.217,.016,.01,black)
for j in range(3):hoop(x+.4+j*.064,y-.1,z+.023,.037,.011,brass)
prop('Coffee',x-.48,y+.07,z)
lamp(x-.22,y-.33,1.94,14,(x,y,1))
kit=camera('Kit',(x+.24,y-.83,1.79),(x,y,1.13),37)
start('18   Security • relay panel')
x,y,z=-.42,16.62,1.29
B(x,y+.058,z,1.22,.114,.9,teal,.024)
B(x,y,z,1.171,.015,.849,steel,.009)
B(x,y-.015,z,1.145,.023,.827,rubber,.01)
label('R  /  04     RESERVE',x-.266,y-.033,z+.335,.061)
label('ALARM',x+.378,y-.033,z+.335,.05,peach)
disc(x+.49,y-.034,z+.335,.019,peach)
for j in range(15):B(x,y-.032,z+.26-j*.042,.81,.003,.002,bluegrey)
for j in range(19):B(x-.378+j*.042,y-.032,z-.034,.002,.003,.59,bluegrey)
cuts=[]
for i,(end,col) in enumerate(zip([2,0,3,1],[mat('FF765B'),mat('65CCE9'),mat('FFC041'),mat('8ED99C')])):
 a=z+.195-i*.153;d=z+.195-end*.153
 for k,h in [(-1,a),(1,d)]:
  B(x+k*.42,y-.049,h,.087,.042,.088,grey,.008)
  disc(x+k*.42,y-.075,h,.033,black);disc(x+k*.42,y-.086,h,.02,brass)
 label('ABCD'[i],x-.514,y-.043,a,.06)
 label(['3','1','4','2'][i],x+.515,y-.043,d,.062)
 yy=y-.1-i*.025
 path=[(-.42,a),(-.32,a),(-.26+i*.102,a+.038),(-.12+i*.102,d-.038),(.31,d-.038),(.42,d)]
 for j in range(len(path)-1):
  u,h=path[j];v,g=path[j+1]
  segment=rod((x+u,yy,h),(x+v,yy,g),.015,col)
  if j==0:
   segment.name='Intact '+'ABCD'[i]
   parts=[]
   for base,tip,offset in [(u,u+.028,-.012),(v,v-.026,.012)]:
    parts.append(rod((x+base,yy,h),(x+tip,yy-.011,h+offset),.015,col))
    parts.append(rod((x+tip,yy-.011,h+offset),(x+tip+(tip-base)*.31,yy-.014,h+offset*1.3),.007,brass))
   for part in parts:part.hide_render=True;part.hide_viewport=True;part.name='Cut '+'ABCD'[i]
   cuts.append((segment,parts))
  bead(x+v,yy,g,.015,col)
 for k,h in [(-1,a),(1,d)]:rod((x+k*.42,y-.086,h),(x+k*.42,yy,h),.015,col)
for k in [-1,1]:
 for l in [-1,1]:disc(x+k*.55,y-.04,z+l*.385,.01,silver)
lamp(x+.5,15.68,2.16,28,(x,y,z))
panel=camera('Relay',(x,15.33,z),(x,y,z),27)
note=start('19   Records • handwritten seal')
x,y,z=-.87,21.30,1.49
# Upright folder behind a curled, adhesive-backed sheet.
B(x,y+.024,z,.41,.018,.32,mat('B88149'),.008)
B(x+.105,y+.024,z+.163,.16,.013,.034,mat('B88149'),.008)
B(x,y+.011,z,.397,.008,.303,cream)
B(x,y+.005,z-.025,.41,.006,.269,mat('E2AE6D'))
b.ops.object.empty_add(type='PLAIN_AXES',location=(x,y,z))
pad=b.context.object;pad.name='Daily seal • sticky note';pad.rotation_euler.y=-.075
yellow=mat('FFE969');ink=mat('192D54')
verts=[];faces=[]
for j in range(17):
 for i in range(17):
  lift=max(0,(j-12)/4)**2*(.007+.018*(i/16)**4)
  verts.append(((i-8)*.013,-lift,(8-j)*.013+lift*.22))
  if i*j:
   k=len(verts)-1;faces.append((k-17,k-18,k-1,k))
mesh=b.data.meshes.new('Curled paper');mesh.from_pydata(verts,[],faces)
sheet=b.data.objects.new('Lemon paper',mesh);note.objects.link(sheet);mesh.materials.append(yellow)
sheet.parent=pad;sheet.modifiers.new('Paper thickness','SOLIDIFY').thickness=.0005
# Keep the lettering as geometry so the preview never distributes a system font.
hand=b.data.fonts.load('/System/Library/Fonts/Supplemental/Bradley Hand Bold.ttf')
for title,u,v,w,tilt in [('Daily Seal',0,.048,.168,.018),('7',-.054,-.023,.041,-.07),('2',0,-.025,.04,.04),('4',.054,-.021,.044,-.06)]:
 label(title,0,0,0,.05,ink);o=b.context.object;o.data.font=hand;o.data.extrude=.00005
 b.ops.object.convert(target='MESH');o=b.context.object;o.parent=pad;o.location=(u,-.0015,v);o.rotation_euler.y=tilt
 scale=w/o.dimensions.x;o.scale=(scale,scale,scale)
b.data.batch_remove(ids=[t for t in b.data.curves if not t.users and hasattr(t,'font') and t.font==hand])
b.data.fonts.remove(hand,do_unlink=True)
lamp(x-.37,y-.3,1.94,5,(x,y,z))
seal=camera('Seal',(x+.072,y-.54,1.55),(x,y,z-.009),39)
start('20   Clearing • wheel')
for o in s.objects:
 if 'CLEARING hinge' in o.name:o.rotation_euler.z=-pi/2
lamp(-6.6,22.67,2.39,55,(-7.2,24,1.31))
wheel=camera('WheelClose',(-7.2,23.02,1.31),(-7.2,24,1.31),12)
for side in [-1,1]:
 u=-7.2+side*2.28
 B(u,27.06,1.55,2.5,.084,2.73,green,.015)
 for n in range(13):B(u+(n-6)*.19,27,1.55,.036,.04,2.64,teal)
 for h in [.25,2.85]:B(u,26.97,h,2.5,.04,.042,brass)
opened=camera('Inside',(-7.2,23.38,1.55),(-7.2,26,1.17),21)
for o in vault.objects:
 if o.name.split('.')[0] in ['Wheel','VaultDoor']:
  o.keyframe_insert('location',frame=1);o.location.y+=.55;o.keyframe_insert('location',frame=24);o.location.x-=2.2;o.keyframe_insert('location',frame=70)
s.frame_set(1);s.camera=kit
b.ops.file.pack_all();b.ops.wm.save_as_mainfile(filepath=str(dest/'ThreeStages.blend'),compress=True)
for cam in [kit,panel,seal,wheel,opened]:
 if '--' in sys.argv and cam.name not in sys.argv:continue
 s.frame_set(70 if cam==opened else 1);s.camera=cam;s.render.filepath=str(dest/(cam.name+'.png'));b.ops.render.render(write_still=True)

if '--' not in sys.argv or 'Cut' in sys.argv:
 s.camera=panel;s.frame_set(1)
 for i,(segment,parts) in enumerate(cuts):
  segment.hide_render=True
  for part in parts:part.hide_render=False
  s.render.filepath=str(dest/('Cut'+'ABCD'[i]+'.png'));b.ops.render.render(write_still=True)
  for part in parts:part.hide_render=True
  segment.hide_render=False

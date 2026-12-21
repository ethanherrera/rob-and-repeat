from pathlib import Path
root=Path.cwd()
src=(root/'ArtSource/Garage/build.py').read_text()
exec(src[:src.index("box(0,0,-.09,6.7")])
out=root/'ArtSource/Garage'
# Table, local top at .8
for x in [-.76,.76]:
 for y in [-.325,.325]:
  box(x,y,.39,.075,.075,.78,base,.006)
  box(x,y,.049,.084,.084,.098,dark,.006)
 box(x,0,.18,.054,.65,.045,base,.004)
box(0,.31,.19,1.54,.055,.07,base,.006)
box(0,0,.69,1.61,.72,.128,walnut,.009)
for x in [-.393,.393]:
 box(x,-.367,.697,.766,.027,.105,wood,.005)
 box(x,-.389,.699,.128,.025,.026,ink,.005)
box(0,0,.767,1.75,.846,.066,'AE7149',.012)
for i in range(5):box(0,-.411+i*.166,.8003,1.72,.0018,.0005,'865031')
box(0,-.043,.804,.78,.607,.008,'343F40',.007)
# Enamel manual typewriter
teal='227B74';bright='46958A';black='19232A';brass='E5AB59'
box(0,-.04,.847,.605,.47,.075,black,.029)
box(0,-.048,.87,.591,.46,.064,teal,.025)
box(0,-.157,.912,.515,.218,.033,ink,.01,(12,0,0))
for side in [-1,1]:
 box(side*.275,-.147,.915,.045,.245,.076,teal,.014,(12,0,0))
 box(side*.266,.062,.975,.06,.225,.164,teal,.02)
 cylinder(side*.102,.084,1.037,.083,.024,black,32)
 cylinder(side*.102,.084,1.052,.067,.007,steel,32)
 cylinder(side*.102,.084,1.057,.025,.009,black,24)
 cylinder(side*.102,.084,1.063,.009,.006,brass)
box(0,-.001,1.006,.555,.065,.099,teal,.016)
# Royale maker's plate
gold='FFE09A'
box(0,-.036,1.007,.306,.008,.081,'D39C4B',.004)
box(0,-.0405,1.007,.297,.003,.072,'381528',.0014)
bpy.ops.object.text_add(location=(.032,-.044,1.007),rotation=(1.57079633,0,0))
o=bpy.context.object
o.data.font=bpy.data.fonts.load('/System/Library/Fonts/Supplemental/Brush Script.ttf')
o.data.body='Royale'
o.data.resolution_u=8
bpy.ops.object.convert(target='MESH')
o=bpy.context.object
for axis,size in enumerate((.181,.061)):
 vals=[v.co[axis] for v in o.data.vertices]
 lo,hi=min(vals),max(vals)
 for v in o.data.vertices:v.co[axis]=((v.co[axis]-lo)/(hi-lo)-.5)*size
finish(o,gold)
tips=[(-.027,.014),(0,.023),(.027,.014)]
points=[tips[0],(-.012,.003),tips[1],(.012,.003),tips[2],(.021,-.012),(-.021,-.012)]
mesh=bpy.data.meshes.new('Royale crown')
mesh.from_pydata([(x-.096,-.044,1.007+z) for x,z in points],[],[tuple(reversed(range(len(points))))])
crown=bpy.data.objects.new('Royale crown',mesh)
bpy.context.collection.objects.link(crown)
finish(crown,gold)
box(-.096,-.044,.989,.043,.002,.005,gold,.0008)
for x,z in tips:cylinder(x-.096,-.044,1.007+z,.0034,.002,gold,16,'Y')
for side in (-1,1):cylinder(side*.139,-.044,1.007,.003,.002,brass,12,'Y')
box(0,.123,.985,.569,.141,.084,deep,.01)
for row,letters in enumerate(['ZXCVBNM,./','ASDFGHJKL;','QWERTYUIOP','1234567890']):
 for j,ch in enumerate(letters):
  x=(j-4.5)*.045+(row%2-.5)*.013;y=-.213+row*.046;z=.924+row*.01
  cylinder(x,y,z,.019,.022,black,12)
  cylinder(x,y,z+.012,.016,.006,cream,12)
  bpy.ops.object.text_add(location=(x,y,z+.0155));o=bpy.context.object;o.data.body=ch;o.data.align_x='CENTER';o.data.align_y='CENTER';o.data.size=.017;o.data.resolution_u=1;bpy.ops.object.convert(target='MESH');finish(bpy.context.object,ink)
box(0,-.26,.918,.286,.03,.024,black,.007)
cylinder(0,.153,1.109,.047,.625,black,24,'X')
cylinder(0,.091,1.113,.009,.603,trim,12,'X')
for x in [-.335,.335]:
 cylinder(x,.153,1.109,.035,.048,ink,16,'X',b=.003)
 cylinder(x,.153,1.109,.022,.051,trim,16,'X')
 box(x*.84,.149,1.064,.042,.116,.13,bright,.01)
rod((-.29,.153,1.143),(-.371,.149,1.182),.009,trim)
rod((-.371,.149,1.182),(-.402,.036,1.185),.009,trim)
box(-.399,.044,1.185,.037,.065,.014,black,.005)
box(0,.136,1.21,.386,.005,.218,'FFF3CD',.001,(-17,0,0))
for i in range(5):
 z=1.247-i*.016
 for j in range(3):
  width=rng.uniform(.033,.093)
  if i==4 and j>0:continue
  box(-.157+j*.106+width/2,.131+(z-1.21)*.305,z,width,.002,.003,'746E60')
for x in [-.15,.15]:cylinder(x,.091,1.113,.016,.04,black,12,'X')
# Papers, pencil, lamp and ledgers.
for i in range(4):box(.593,-.124,.805+i*.003,.297,.391,.003,paper if i<3 else white,.002,(0,0,-13+i*5))
for j in range(8):box(.59,-.016-j*.023,.816,.199 if j!=7 else .115,.003,.001,'939286',r=(0,0,2))
box(.539,.018,.816,.103,.012,.001,red)
rod((.675,-.29,.823),(.738,-.054,.823),.008,gold,6)
rod((.67,-.31,.823),(.675,-.29,.823),.007,red,6)
rod((.738,-.054,.823),(.742,-.038,.823),.005,wood,6)
for z,col in [(.831,walnut),(.88,'395456'),(.928,red)]:
 box(.573,.222,z,.348,.211,.047,col,.005)
 box(.573,.113,z,.16,.002,.025,cream)
 box(.573,.111,z,.103,.001,.004,steel)
for i in range(3):box(-.593,-.17,.809+i*.005,.298,.296,.005,[walnut,tan,'D6B277'][i],.002,(0,0,-9+i*2))
box(-.61,-.11,.823,.175,.065,.002,white,r=(0,0,-5))
box(-.61,-.11,.825,.123,.009,.001,ink,r=(0,0,-5))
cylinder(-.638,.226,.822,.122,.043,deep,24,r2=.096,b=.004)
rod((-.638,.226,.843),(-.721,.26,1.24),.014,deep)
rod((-.721,.26,1.24),(-.498,.097,1.44),.015,deep)
cylinder(-.721,.26,1.24,.031,.044,brass,12,'Y')
cylinder(-.498,.097,1.36,.143,.156,teal,20,r2=.061,b=.004)
cylinder(-.498,.097,1.444,.054,.032,deep,20)
cylinder(-.498,.097,1.28,.145,.013,brass,24)
cylinder(-.498,.097,1.272,.135,.008,'LFFF4BE',24)
desk=group('RoyaleDesk',(0,0,0))
bpy.ops.wm.save_as_mainfile(filepath=str(out/'RoyaleDesk.blend'),compress=True)
# Unity faces the desk from +Z. Keep the pivot at floor level.
bpy.ops.export_scene.fbx(filepath=str(root/'Assets/Resources/RoyaleDesk.fbx'),object_types={'MESH'},axis_forward='-Z',axis_up='Y',apply_scale_options='FBX_SCALE_UNITS',use_triangles=True,bake_anim=False)

"""Build the staff side inside the original teller window, local front towards -Y."""
station=start('01  Teller cash drawer')
with b.data.libraries.load(str(dest.parent.parent/'Sequence/ThreeStages.blend')) as (a,z):
 z.collections=['02  Teller counters']
for o in list(z.collections[0].objects):
 if abs(o.location.x-5.08)>1.09 or not 8<o.location.y<9 or abs(o.location.z-.556)<.001:continue
 station.objects.link(o);o["original_window"]=True
 o.location=Vector((5.08-o.location.x,8.55-o.location.y,o.location.z));o.rotation_euler.z+=pi
# Split the solid base around an actual drawer cavity. Keep the customer fascia.
B(0,0,.435,2.19,.83,.87,green,.009)
B(0,.277,.96,2.19,.275,.18,green)
for a in [-1,1]:
 B(a*.746,0,.96,.698,.83,.18,green)
 B(a*.746,-.421,.56,.613,.017,.857,brass)
 B(a*.746,-.434,.56,.592,.018,.836,oak)
 B(a*.746,-.446,.56,.545,.014,.782,green)
 B(a*.746,-.463,.899,.173,.026,.025,brass,.009)
 B(a*.388,-.142,.901,.016,.545,.028,steel)
B(0,-.426,.455,.75,.022,.724,oak)
B(0,-.442,.455,.718,.016,.686,teal)
for j in range(3):
 B(0,-.454,.24+j*.224,.675,.015,.202,green)
 B(0,-.47,.282+j*.224,.157,.026,.024,brass,.008)
p=tray('Drawer slide',0,-.156,.882,.766,.523,.152)
for i in range(4):
 for j in range(2):pack((i-1.5)*.184,-.292+j*.217,.901,p)
 if i<3:bind(B((i-1)*.184,-.184,.944,.009,.44,.083,slate),p)
bind(B(0,.038,.944,.73,.009,.082,slate),p)
travel(p,(0,-.495,0))
# Reuse the existing monitor and keyboard on the employee side.
before=set(station.objects)
x=1.66
B(x,.12,1.14,.31,.24,.04,black);B(x,.19,1.34,.082,.065,.39,steel)
B(x,.12,1.54,.65,.06,.407,black,.02);B(x,.084,1.54,.604,.018,.356,teal)
tag('ROYALE',x,.07,1.622,.071)
for j in range(4):B(x,.07,1.55-j*.04,.42-j*.035,.007,.013,mint)
B(x,-.145,1.14,.47,.16,.035,black,.009)
for i in range(12):
 for j in range(4):B(x-.203+i*.037,-.196+j*.035,1.164,.031,.026,.012,steel)
for o in set(station.objects)-before:o.location+=Vector((-2.267,-.146,.032))
B(.65,-.19,1.167,.446,.328,.029,oak,.012)
B(.65,-.19,1.19,.395,.295,.017,paper)
for j in range(6):B(.65,-.245+j*.031,1.2,.29,.003,.002,steel)
B(.65,-.077,1.202,.139,.039,.009,brass)
tag('05',0,-.033,2.456,.198,cream)
start('01b  Teller studio')
B(0,0,-.05,6,6,.095,slate)
light(-1,-1.7,3.3,260,2.2);light(1.4,.7,3.4,215,2)
shot('Teller',(.635,-1.61,1.68),(0,-.54,1.006),40)
shot('Counter',(1.49,-3.74,1.85),(0,0,1.28),33)

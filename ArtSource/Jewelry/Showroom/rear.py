# Royale's purpose-built staff wing, in showroom coordinates.
def module(c,x,y):
 delta=Vector((x,y,0))
 for o in c.objects:
  if not o.parent:o.location-=delta
 b.context.view_layer.update()
 b.data.libraries.write(str(base/(c.name+'.blend')),{c},compress=True)
 for o in c.objects:
  if not o.parent:o.location+=delta
 b.context.view_layer.update()
def trim(x,y,w):
 for z,h,m in [(.1,.18,black),(.24,.025,brass),(.97,.08,oak),(1.03,.025,gold),(3.13,.09,brass)]:
  B(x,y,z,w,.052,h,m)
def cabinet(x,y,w,h,d=.63):
 B(x,y,h/2,w,d,h,oak,.015)
 for a in [-1,1]:
  u=x+a*w/4
  B(u,y-d/2,h*.54,w*.46,.04,h*.8,brass)
  B(u,y-d/2-.022,h*.54,w*.46-.024,.02,h*.8-.024,green)
  B(u-a*w*.15,y-d/2-.05,h*.62,.034,.046,.129,gold)
 B(x,y,h,w+.04,d+.06,.042,brass)
def shell(name,x,w,dx,opening,title):
 c=start(name)
 B(x,13.85,-.07,w,3.7,.14,stone)
 for i in range(8):
  for j in range(8):B(x-w/2+(i+.5)*w/8,12+(j+.5)*.4625,.001,w/8-.006,.456,.012,ivory if (i+j)%2 else paper)
 B(x,13.85,3.425,w,3.7,.14,ivory)
 for u in [x-w/2+.045,x+w/2-.045]:
  B(u,13.85,1.68,.09,3.7,3.36,green)
  for z in [.2,1.02,3.1]:B(u,13.85,z,.113,3.7,.037,brass)
 B(x,15.64,1.68,w,.12,3.36,green);trim(x,15.56,w)
 for a,d in [(x-w/2,dx-opening/2),(dx+opening/2,x+w/2)]:
  u=(a+d)/2;B(u,12,1.68,d-a,.14,3.36,green);trim(u,11.913,d-a)
  B(u,11.91,1.97,d-a-.18,.04,1.55,brass);B(u,11.879,1.97,d-a-.22,.03,1.51,green)
  B(u,11.808,2.13,.15,.14,.52,brass);B(u,11.72,2.13,.1,.06,.43,lit)
 door(dx,12,opening,title)
 for o in c.objects:
  if 'hinge' in o.name:o['locked']=title=='OFFICE'
 for r,z in [(.51,3.2),(.4,3.1)]:hoop(x,13.86,z,r,.02,lit);hoop(x,13.86,z+.035,r,.019,brass)
 light(x,13.76,3.04,147,2.45)
 return c
# A runner and paired brass inlays tie the two sides of the corridor together.
hall=start('RoyaleHall')
B(2.79,11,-.063,10.42,2,.125,ivory)
for w,d,z,m in [(10.1,1.32,.008,velvet),(9.98,1.21,.014,brass),(9.92,1.15,.021,wine)]:B(2.79,11,z,w,d,.01,m)
for x in [-2.42,8.04]:
 B(x,11,1.68,.14,2,3.36,green)
 for z in [.2,1,2.9]:B(x,11,z,.17,2,.052,brass)
B(2.79,11,3.43,10.45,2,.14,ivory)
for y in [10.24,11.76]:B(2.79,y,3.32,10.42,.053,.08,brass)
for x in [-1,1.55,4.1,6.65]:
 cyl(x,11,3.27,.294,.115,brass);cyl(x,11,3.2,.254,.058,lit);light(x,11,3.14,75,1.7)
for a,d in [(-.25,5.44),(6.72,7.94)]:
 for z in [.21,1.02,2.9]:B((a+d)/2,10.095,z,d-a,.042,.044,brass)
importprop('SecurityCamera',7.95,11,2.81,pi/2)
module(hall,2.79,10)
c=shell('RoyaleRestroom',-.52,3.8,-.56,1.08,'RESTROOM')
# Stone vanity, oval inset mirror and brass fittings.
cabinet(.41,15.21,1.45,.83)
B(.41,15.21,.87,1.54,.74,.067,paper,.023)
for r,z,m in [(.26,.915,cream),(.224,.939,stone),(.19,.951,paper),(.028,.965,brass)]:cyl(.41,15.19,z,r,.029,m)
cyl(.41,15.456,1.054,.025,.28,brass);B(.41,15.36,1.184,.047,.23,.045,gold)
mirror=mat('729497',.78,.14)
for y,r,m in [(15.53,.53,brass),(15.488,.49,mirror)]:
 o=cyl(.41,y,1.98,r,.054,m);o.rotation_euler.x=pi/2;o.scale.y=1.21
for x in [-.23,1.05]:
 B(x,15.48,2,.072,.1,.72,brass);B(x,15.418,2,.054,.042,.61,lit)
for j in range(3):B(.97,15.1,.935+j*.062,.292,.24,.06,paper,.02)
cyl(-.125,15.175,1.008,.061,.208,green);cyl(-.125,15.175,1.127,.034,.04,gold)
B(-.81,14.6,.955,.083,1.92,1.91,velvet);B(-.81,14.6,1.92,.105,1.94,.042,brass)
B(-.81,13.65,.963,.097,.054,1.94,brass)
B(-1.57,15.31,.702,.604,.32,.77,paper,.043)
for r,z,h,m in [(.217,.233,.44,paper),(.304,.45,.134,paper),(.25,.527,.031,stone),(.218,.539,.023,cream)]:
 o=cyl(-1.57,14.86,z,r,h,m);o.scale.y=1.17
B(-1.57,15.14,.97,.125,.043,.055,brass)
module(c,-.52,12)
c=shell('RoyaleJanitor',2.79,2.82,2.78,1.08,'SUPPLIES')
cabinet(2.79,15.2,2.28,.78)
for u in [1.66,3.92]:B(u,15.2,1.7,.06,.57,1.89,brass)
for z in [1.34,1.99,2.61]:
 B(2.79,15.21,z,2.31,.62,.068,oak);B(2.79,14.894,z,2.31,.028,.052,brass)
for i in range(6):
 u=1.91+i*.35
 cyl(u,15.16,1.018,.118,.397,[ivory,green,wine][i%3]);cyl(u,15.16,1.247,.057,.084,brass)
 B(u,15.036,1.03,.14,.015,.125,paper)
 for j in range(3):B(u,15.19,1.445+j*.14,.32,.39,.129,paper if i%2 else stone,.035)
for i in range(3):
 u=2.06+.73*i;B(u,15.23,2.248,.65,.48,.41,wood,.018);B(u,15.23,2.474,.68,.51,.047,brass);B(u,14.98,2.259,.28,.027,.125,black);text(['POLISH','GLOVES','CLOTHS'][i],u,14.96,2.26,.056)
for x in [1.71,1.99]:cyl(x,13.98,.871,.024,1.72,brass);B(x,13.98,.084,.27,.205,.16,ivory,.026)
cyl(1.96,13.29,.217,.24,.415,green);hoop(1.96,13.29,.43,.239,.015,gold);cyl(1.96,13.29,.428,.218,.012,black)
for z in [.29,.88]:B(3.71,13.83,z,.61,.73,.57,oak);B(3.71,13.83,z+.264,.635,.75,.059,brass);B(3.71,13.449,z,.29,.03,.13,wine);text('ROYALE',3.71,13.427,z,.062)
module(c,2.79,12)
c=shell('RoyaleOffice',6.1,3.8,6.1,.98,'OFFICE')
B(6.07,13.98,.017,2.92,2.51,.019,brass);B(6.07,13.98,.032,2.84,2.43,.018,velvet)
# Appraisal bench and velvet-lined sample tray.
cabinet(4.82,15.03,.7,.774,.83)
B(6.13,15.03,.4,.138,.83,.78,oak);B(5.47,15.03,.805,2.04,.91,.087,wood,.026);B(5.47,14.567,.796,2.02,.019,.027,brass)
B(5.49,14.944,.86,1.04,.54,.022,green)
for i in range(3):B(5.38+i*.03,14.98,.883+i*.007,.355,.284,.006,paper).rotation_euler.z=.15*i
B(6.101,14.88,.884,.426,.314,.076,brass);B(6.101,14.88,.926,.406,.293,.014,wine)
for i in range(3):hoop(5.98+i*.12,14.88,.95,.04,.008,gold);bead(5.98+i*.12,14.92,.967,.017,[ice,ruby,jade][i])
cyl(4.76,15.04,.89,.139,.07,brass);cyl(4.76,15.04,1.15,.023,.54,brass)
B(4.82,15.04,1.42,.412,.233,.145,green,.062);B(4.82,15.04,1.35,.34,.2,.028,lit)
cyl(5.48,14.056,.327,.06,.568,brass);cyl(5.48,14.056,.062,.32,.048,black)
B(5.48,14.056,.58,.66,.61,.144,wine,.064);B(5.48,13.789,.936,.68,.145,.752,wine,.063)
for x in [5.16,5.8]:B(x,13.785,.94,.033,.154,.612,brass)
B(5.5,15.519,2.015,1.92,.075,1.45,brass);B(5.5,15.467,2.015,1.845,.046,1.375,black)
jewel(5.5,15.405,2.25,.286);text('R O Y A L E',5.5,15.41,1.807,.254,gold);text('A P P R A I S A L S',5.5,15.41,1.562,.096)
cabinet(7.12,15.177,1.028,.426,.703)
for z in [1.414,2.017]:
 B(7.135,15.36,z,1.155,.39,.054,wood);B(7.135,15.159,z,1.15,.022,.041,brass)
 for i in range(5):
  u=6.73+i*.194;h=.314+.036*(i%3)
  B(u,15.338,z+.03+h/2,.167,.289,h,[wine,green,oak][i%3]);B(u,15.187,z+.184,.084,.015,.108,gold)
importprop('SafeSmall',7.12,15.18,.45)
importprop('SecurityCamera',7.46,15.525,2.76,pi)
module(c,6.1,12.1)

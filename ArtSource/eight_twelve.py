"""8/12 Market. Run from project root with Blender, like store.py."""
import bpy as b
from pathlib import Path
root=Path.cwd()
src=(root/'ArtSource/store.py').read_text()
exec(src[:src.index('# Floor, walls')])
colors=['C74130','DB9434','307879','A54757','628736','485D97']
group='Floor';navy='163337';teal='11635E';red='C73522';gold='F6AD32';chalk='FFF0CB';mint='77B5A2';char='263238';moss='456B61';tile='CDC6B2';grey='8F958E';sky='608998'
def B(x,y,z,w,d,h,c):box(-x,z,-y,w,h,d,c)
def C(x,y,z,r,h,c,n=12):rings(-x,-y,[(z-h/2,r,r),(z+h/2,r,r)],c,n)
font=b.data.fonts.load(str(root/'Assets/Resources/JobUI/BarlowCondensed-ExtraBoldItalic.ttf'))
bold=b.data.fonts.load(str(root/'Assets/Resources/JobUI/Barlow-ExtraBold.ttf'))
def T(txt,x,y,z,height,c,angle=0,flat=False,strong=False):
 b.ops.object.text_add(location=(x,y,z),rotation=(0 if flat else pi/2,0,angle*pi/180))
 o=b.context.object;o.name=group+' Type '+txt;o.data.font=bold if strong else font;o.data.body=txt;o.data.align_x='CENTER';o.data.align_y='CENTER';o.data.size=height;o.data.extrude=.002;o.data.resolution_u=3;o["swatch"]=c
def wall(x,y,w,d):
 B(x,y,1.68,w,d,3.36,'E6D6B6')
 for z,h,col in [(.39,.78,teal),(.83,.085,gold),(.925,.105,red),(.08,.16,navy),(3.12,.23,teal)]:
  B(x,y,z,w+.025,d+.025,h,col)
def run(a,b,y):wall((a+b)/2,y,b-a,.14)
def door(x,y,name,col):
 for i in [-1,1]:B(x+i*.59,y,1.15,.09,.21,2.3,navy)
 B(x,y,2.3,1.26,.21,.095,navy);B(x,y,2.855,1.17,.14,1.01,'E6D6B6')
 B(x,y-.095,2.57,1.17,.05,.31,navy);T(name,x,y-.13,2.57,.187,chalk,strong=True)
silver='C3CBC5'
# Each room owns its front openings. Shared boundary walls are built once.
for group,left,right,front,rear in [
 ('Floor',-8,8,0,10),('Hall',-2.42,8,10,12),
 ('Washroom',-2.42,1.38,12,15.69),('Janitor',1.38,4.2,12,15.69)]:
 w=right-left;d=rear-front
 B((left+right)/2,(front+rear)/2,-.12,w,d,.22,grey)
 if front>0:B((left+right)/2,(front+rear)/2,3.43,w,d,.14,'DBD4BF')
 for i in range(math.ceil(w*2)):
  for j in range(math.ceil(d*2)):
   dx=min(.5,w-i*.5);dy=min(.5,d-j*.5)
   col=('9FAEA2' if front==12 else 'B5B6AA') if front else ('D8CEB5' if (i+j)%2 else 'E6DABF')
   B(left+i*.5+dx/2,front+j*.5+dy/2,-.014,dx-.007,dy-.007,.032,col)
group='Outer';wall(-8.05,5,.14,10.1);wall(8.05,5,.14,10);run(-8.1,-2.4,10)
group='Hall';wall(-2.42,11,.14,2);wall(8.05,11,.14,2)
group='Washroom';wall(-2.42,13.84,.14,3.7);run(-2.47,1.38,15.69)
wall(1.38,13.84,.12,3.67);run(-2.42,-1.15,12);run(.03,1.38,12);door(-.56,12,'RESTROOM',teal)
group='Janitor';run(1.38,4.25,15.69);wall(4.21,13.84,.12,3.67)
run(1.38,2.19,12);run(3.37,4.21,12);door(2.78,12,'JANITOR','956744')
group='Hall front';run(-.24,5.48,10);run(6.66,8,10);door(6.07,10,'STAFF ONLY',teal)
B(-1.32,10,2.87,2.16,.14,1,'E6D6B6');B(-1.32,9.89,2.64,2.12,.1,.5,navy);T('RESTROOM',-1.32,9.825,2.655,.29,white)
for x in [-2.37,-.27]:B(x,10,1.18,.09,.2,2.36,navy)
B(2.54,9.9,2.63,5.24,.12,.64,red);T('FRESH  ALL  DAY',2.54,9.83,2.64,.52,chalk)
group='Exterior'
B(0,0,-.118,54,40,.19,'4C4B54');B(0,-.88,-.075,19,1.94,.15,'ABA395')
for i in range(-8,9):B(i,-.88,.004,.012,1.9,.008,grey)
for x in [-7.8,-5.18,-2.56,2.56,5.18,7.8]:
 B(x,-4.33,-.016,.088,4.52,.01,'DBC78F');B(x+1.23,-2.39, .055,1.56,.19,.17,'CCA456')
for x in [-7.15,-3.1,1.1,6.95]:
 C(x,-1.33,.43,.099,.86,gold);C(x,-1.33,.71,.101,.084,navy);C(x,-1.33,.06,.153,.12,char)
for x in [-1.92,-1.26,-.60,.06]:B(x,-4.32,-.016,.4,4.76,.011,'E8D7AD')
for x in [-9.3,9.3]:
 C(x,-2,2.68,.065,5.6,char);B(x,-2,5.48,.88,.38,.12,char);B(x,-2,5.406,.77,.34,.04,'LFFE7A0')
for i in range(19):
 x=-28+i*3.25;h=rng.uniform(2.7,8)
 B(x,19,h/2,3.23,2,h,'393649')
 for j in range(3):
  for k in range(int(h/1.6)):B(x-1+j,17.97,.9+k*1.53,.55,.03,.69,rng.choice(['LFFBA60','574968','242839']))
group='Front'
for left,right in [(-8.12,-2.12),(.12,8.12)]:
 x=(left+right)/2;w=right-left
 B(x,0,.28,w,.19,.56,teal);B(x,0,2.92,w,.21,.88,cream)
 for k in range(round(w/2)+1):B(left+2*k,0,1.52,.083,.18,2.94,navy)
 for z in [.55,1.06,2.49]:B(x,0,z,w,.17,.069,navy)
 B(x,-.098,.39,w,.018,.085,gold)
for x in [-7.84,-2.18,.18,7.85]:B(x,0,1.64,.32,.51,3.28,navy)
B(-1,0,2.91,2.24,.21,.91,teal);B(-1,-.111,2.64,2.18,.022,.28,red);T('OPEN  24  HOURS',-1,-.129,2.64,.188,white,strong=True)
B(0,-.29,3.68,16.66,1.32,1.22,navy)
for z,h,col in [(3.18,.13,red),(3.3,.084,gold),(4.21,.115,red)]:B(0,-.958,z,16.65,.03,h,col)
for x in [-6,-3,0,3,6]:B(x,-.54,3.049,1.4,.16,.036,glow)
B(-1,-1,3.8,3.33,.22,1.56,cream);B(-1,-1.13,3.8,3.13,.08,1.38,red)
T('8/12',-1,-1.189,3.85,1.51,'LFFF1BF')
T('MARKET',2.46,-.982,3.78,.96,'LFFF1BF',strong=True)
T('COFFEE   •   GROCERY',-5.5,-.982,3.75,.35,'LFFF1BF',strong=True)
for x,t,col in [(-6.1,'HOT COFFEE',red),(3.12,'2 FOR $5',teal),(6.98,'COLD DRINKS',red)]:
 B(x,-.1,1.59,1.41,.036,.85,col);B(x,-.122,1.26,1.41,.012,.11,gold);T(t,x,-.126,1.66,.265,white)
B(-1,.75,.016,2.85,1.32,.032,navy);T('8/12',-1,.76,.04,.82,white,0,True)
group='Ceiling';B(0,5,3.43,16.16,10,.14,'DBD4BF')
for x in range(-8,9):B(x,5,3.352,.014,10,.022,grey)
for y in range(11):B(0,y,3.352,16,.016,.021,grey)
for x,y in [(x,y) for x in [-6.45,-3.75,-1,1.73,4.45,7] for y in [1.6,5.2,8.65]]+[(-1.2,11),(2.75,11),(6.3,11),(-.4,14),(2.8,14)]:
 group="Ceiling" if y<10 else "Hall" if y<12 else "Washroom" if x<1 else "Janitor"
 B(x,y,3.28,1.66,.46,.13,grey);B(x,y,3.205,1.54,.4,.026,glow)
group='Aisles'
top=aisle_height('MarketSales')
for i,(x,label) in enumerate(zip([-5.52,-2.65,.36],['SNACKS','PANTRY','CANDY'])):
 B(x,5.05,(top-.07)/2,.09,4.35,top-.07,grey);B(x,5.05,.095,1.04,4.35,.19,navy)
 for j in range(3):
  z=.21+j*.34;B(x,5.05,z,1.03,4.34,.054,chalk)
  for side in [-1,1]:
   for k in range(20):
    y=3.06+k*.21;u=x+side*.32
    if k%4==0:col=rng.choice(colors+[gold,red,teal]);h=rng.uniform(.19,.29)
    if rng.random()<.05:continue
    B(u,y,z+h/2+.03,.31,.193,h,col);B(u+side*.157,y,z+.15,.01,.147,.067,chalk)
    if k%3==0:B(x+side*.519,y,z,.012,.119,.042,gold)
 B(x,5.05,top-.035,1.04,4.493,.07,teal)
 for y in [2.85,7.25]:B(x,y,(top-.07)/2,1.04,.093,top-.07,teal)
 B(x,2.795,.42,1,.025,.077,gold);T('0'+str(i+1),x,2.79,.91,.61,chalk);T(label,x,2.79,.56,.204,chalk,strong=True)
group='Chillers'
for i in range(4):
 x=-7.24+i*1.285;B(x,9.56,1.25,1.28,.78,2.5,navy);B(x,9.14,1.22,1.13,.1,1.97,'43606A')
 for j in range(5):
  z=.32+j*.354;B(x,8.97,z,1.12,.36,.035,silver)
  for k in range(7):
   u=x+(k-3)*.148;col=colors[(i+j+k//4)%6]
   C(u,8.92,z+.148,.066,.25,col);C(u,8.92,z+.154,.067,.078,chalk);C(u,8.92,z+.285,.042,.055,col)
 for u in [x-.581,x+.581]:B(u,8.78,1.29,.027,.034,1.98,glow)
 B(x,8.8,.143,1.28,.09,.28,char);B(x,8.83,2.45,1.285,.2,.295,teal)
T('COLD  DRINKS',-5.31,8.714,2.45,.32,glow)
group='Service'
def counter(x,y,w,d):
 B(x,y,.534,w,d,1.068,teal);B(x,y,1.052,w+.08,d+.06,.076,chalk)
 for z,col in [(.11,navy),(.86,gold),(.94,red)]:B(x,y-d/2-.01,z,w,.03,.075,col)
counter(5.55,3.77,4.54,1);counter(7.36,5.35,.86,2.14);counter(2.54,9.41,4.84,.85)
T('8/12',5.43,3.232,.52,.72,chalk)
for x in [3.75,7.21]:
 B(x,3.64,1.19,.72,.47,.2,wood)
 for i in range(6):B(x+(i-2.5)*.108,3.64,1.31,.093,.37,.116,colors[i])
for x in [.72,1.72,3.69,4.43]:
 B(x,9.42,1.51,.62,.54,.84,char);B(x,9.11,1.8,.62,.1,.31,red if x<2 else teal);T('8/12',x,9.045,1.8,.236,white)
 B(x,9.1,1.17,.61,.22,.056,silver);C(x,9.038,1.57,.061,.165,silver)
for x in [2.3,2.51,2.72,2.93]:
 for j in range(7):C(x,9.27,1.19+j*.034,.081,.157,white if j%2 else red)
group='Hanging'
for x in [4.39,6.37]:C(x,3.76,2.99,.018,.63,char)
B(5.38,3.76,2.55,2.66,.16,.59,teal);B(5.38,3.661,2.296,2.66,.042,.075,gold);T('CHECKOUT',5.38,3.66,2.586,.39,white,strong=True)
group='Washroom'
B(-1.57,14.93,.29,.44,.72,.58,white);C(-1.57,14.62,.465,.316,.143,white);C(-1.57,14.62,.541,.217,.017,sky);B(-1.57,15.29,.692,.61,.26,.81,white)
B(-.81,14.6,.957,.081,1.9,1.91,moss);B(.45,15.24,.48,1.2,.61,.96,wood);B(.45,15.24,.99,1.28,.73,.105,white);C(.45,15.19,1.044,.237,.015,grey);C(.45,15.49,1.16,.04,.27,silver);B(.45,15.57,1.78,1.14,.08,.91,sky)
group='Janitor'
for j in range(4):
 z=.21+.5*j;B(2.82,15.22,z,2.46,.59,.079,wood)
 for i in range(7):
  u=1.81+i*.334;C(u,15.21,z+.21,.134,.34,rng.choice([gold,white,mint]));C(u,15.21,z+.415,.06,.09,red)
for x in [1.65,3.97]:B(x,15.22,.99,.085,.63,1.98,steel)
for x in [1.82,2.22]:C(x,13.98,.85,.024,1.7,wood);B(x,13.98,.098,.39,.18,.176,white)
B(2.18,13.3,.26,.64,.53,.485,gold);B(2.18,13.3,.51,.51,.42,.018,char)
for j in range(2):B(3.72,13.82,.31+j*.62,.68,.83,.61,'AE7E51');B(3.72,13.82,.31+j*.62,.136,.834,.619,cream)
group='Hall';B(6.1,11.92,2.49,1.45,.1,.31,navy);T('OFFICE',6.1,11.86,2.493,.248,white,strong=True)
# Convert signage to geometry so players need no installed fonts.
b.context.view_layer.update()
for o in list(b.context.scene.objects):
    mesh=b.data.meshes.new_from_object(o.evaluated_get(b.context.evaluated_depsgraph_get()))
    group=o.name.split(' Type ')[0]
    vertices=[o.matrix_world@v.co for v in mesh.vertices]
    v,f,c=parts[group]
    base=len(v)
    v.extend(vertices)
    for poly in mesh.polygons:
        f.append(tuple(base+i for i in poly.vertices))
        c.append(o['swatch'])
    b.data.objects.remove(o,do_unlink=True)
# Centre the entrance on the same street as Corner Shop.
for v,_,_ in parts.values():
    v[:]=[(-x-1,4.8-y,z) for x,y,z in v]
group='Street'
for side in (-1,1):
    box(side*11.9,.01,1.32,.14,.05,26,'E8BB66')
    box(0,.01,1.32+side*12.92,23.8,.05,.14,'E8BB66')
    for i in range(13):
        h=rng.uniform(4,9)
        box(side*15,h/2,i*2.4-12,3,h,2.38,'393649')
        for j in range(3):
            box(side*13.48,1.4+j*1.6,i*2.4-12,.05,.71,1.1,rng.choice(['LFFBA60','574968']))
exec(src[src.index('# Continuous sunset'):src.index('# Merge geometry')])
exec(src[src.index("group='Till'"):src.index('# Clerk')])
exec(src[src.index('# Merge geometry'):src.index('out=Path')])
exec((root/'ArtSource/room_export.py').read_text())
export_site('EightTwelve',{
 'MarketSales':(1,-4.8,['Floor','Outer','Front','Ceiling','Aisles','Chillers','Service','Hanging']),
 'BackHall':(3.79,5.2,['Hall','Hall front']),
 'Restroom':(.48,7.2,['Washroom']),
 'Janitor':(3.79,7.2,['Janitor'])
})

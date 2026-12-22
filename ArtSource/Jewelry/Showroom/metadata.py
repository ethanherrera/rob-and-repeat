from pathlib import Path
import json
base=Path(__file__).parent
rooms=Path('Assets/Resources/Rooms')
def read(n):return json.loads((rooms/(n+'.room.json')).read_text())
def anchor(role,x,y,z):return dict(role=role,x=x,y=y,z=z)
sales=read('MarketSales');hall=read('BackHall')
sales.update(model='Rooms/RoyaleShowroom',canopyWidth=16.26,canopyProjection=.3,solids=[],anchors=[],routes=[])
hall.update(model='Rooms/RoyaleHall',solids=hall['solids'][:3])
for room in [sales,hall]:
 for door in room['openings']:
  if door['role']=='public':door.update(role='private')
  if door['role'] in ['private','staff','office']:door.update(locked=True,lock='cylinder')
sales['openings'][0]['x']=0
hall['anchors'][0]['role']='privatePatrol'
hall['anchors'].append(anchor('camera',5.16,2.81,1))
sales['anchors']=[anchor(*v) for v in [('register',3.83,1.1,7.9),('cashier',3.83,0,9),('alarmButton',4.18,.937,8.312),('camera',4.55,2.82,9.88),('cameraWest',-6.88,2.82,9.88),('cameraSide',-7.82,2.84,5)]]
def solid(label,x,z,w,d,h,b=0,*,cover=False):
 sales['solids'].append(dict(label=label,x=x,z=z,width=w,depth=d,height=h,bottom=b,**({'cover':True} if cover else {})))
solid('Ceiling',0,5,16.2,10,.14,3.36)
solid('Checkout',3.83,7.9,1.27,.74,1.1,cover=True)
for a in [-1,1]:
 solid('Wall',a*8.06,5,.14,10,3.36)
 solid('Window',a*4.54,0,6.92,.2,3.36)
 for z in [1.25,3.75,6.25,8.75]:solid('Wall display',a*7.7,z,.61,2.11,2.8)
for x,w in [(-5.16,5.68),(2.605,5.85),(7.305,1.39)]:solid('Wall',x,10,w,.16,3.36)
for x,w in [(0,2.08),(-1.32,2),(6.07,1.08)]:solid('Lintel',x,0 if x==0 else 10,w,.18,1.12,2.24)
sales['fixtures']=[]
def case(n,x,z,y=0):
 w,d,h={'Island':(.7,1.8,1.1),'Counter':(1.2,.6,1.1),'Pedestal':(.55,.55,1.37)}[n]
 solid(n,x,z,w,d,h+y,cover=True)
 sales['fixtures'].append(dict(stackId='case-%02d'%(len(sales['fixtures'])+1),target=n+' JewelryStack',asset=n,x=x,z=z,y=y,yaw=90 if n=='Island' else 0,breakablePanels=['top','front','left','right','rear']))
for a in [-1,1]:
 for z in [3,6.42]:case('Island',a*5,z,.045)
 for z in [2.2,5.32]:case('Pedestal',a*2.48,z)
case('Pedestal',0,5.33)
for x in [-6.37,-5.16,-3.95,1.38,2.59]:case('Counter',x,7.9,.045 if x<0 else 0)
# Separate room models with standard connector and footprint contracts.
wing={}
for role,name,size,width,depth,dx,opening in [
 ('restroom','RoyaleRestroom','Utility',3.8,3.69,-.04,1.08),
 ('janitor','RoyaleJanitor','Closet',2.82,3.69,-.01,1.08),
 ('office','RoyaleOffice','Office',3.8,3.7,0,.98)]:
 office=role=='office'
 door=dict(role=role,edge='front',x=dx,width=opening,locked=office)
 if office:door['lock']='cylinder'
 room=wing[role]=dict(model='Rooms/'+name,sizeType=size,width=width,depth=depth,height=3.3 if office else 3.36,front=0,
  openings=[door],anchors=[anchor('approach',dx,0,.75)],collisionParts=[],solids=[],routes=[])
 def block(n,x,z,w,d,h,b=0,*,cover=False):
  room['solids'].append(dict(label=n,x=round(x,4),z=round(z,4),width=round(w,4),depth=d,height=h,bottom=b,**({'cover':True} if cover else {})))
 block('Roof',0,depth/2,width,depth,.14,3.36)
 block('Rear wall',0,depth-.06,width,.12,3.36)
 for side in (-1,1):
  block('Side wall',side*(width/2-.045),depth/2,.09,depth,3.36)
  w=width/2-opening/2-dx*side
  block('Entrance',side*(width/2-w/2),-.1 if office else 0,w,.14,3.36)
 block('Lintel',dx,-.1 if office else 0,opening,.16,1.1,2.26)
 if office:
  room['canopyProjection']=.41 # Hall sconces and the recessed jamb
  room['anchors'] += [anchor('SafeSmall',1.02,.45,3.08),anchor('camera',1.36,2.76,3.425),anchor('glassPanel',1.8,1.55,1.65),anchor('appraisalTray',.001,.926,2.78)]
  block('Appraisal bench',-.63,2.93,2.04,.91,.85,cover=True)
  block('Chair',-.62,1.956,.68,.68,1.32)
  block('Safe cabinet',1.02,3.077,1.07,.77,.45)
  block('Records',1.035,3.26,1.16,.4,1.1,1.38)
 elif role=='restroom':
  room['anchors'] += [anchor('sink',.93,0,3.21),anchor('toilet',-1.05,0,2.86)]
  block('Vanity',.93,3.21,1.54,.74,.94,cover=True)
  block('Divider',-.29,2.6,.105,1.92,1.94)
  block('Toilet',-1.05,2.99,.62,1.03,1.09)
 else:
  room['anchors'].append(anchor('shelf',0,0,3.2))
  block('Supplies',0,3.2,2.32,.69,2.65)
  block('Mops',-.94,1.98,.56,.21,1.74)
  block('Bucket',-.83,1.29,.5,.5,.45)
  block('Cases',.92,1.83,.64,.75,1.2,cover=True)
for room in [sales,hall,*wing.values()]:
 for door in room['openings']:
  z=.4 if door['edge']=='front' else room['depth']-.4
  for box in room['solids']:
   assert box['bottom']>=2 or abs(box['x']-door['x'])>=(box['width']+door['width'])/2-.001 or abs(box['z']-z)>=box['depth']/2+.39,(box,door)
 (base/(room['model'].split('/')[-1]+'.room.json')).write_text(json.dumps(room,indent=2)+'\n')
for d in hall['openings']:
 room=sales if d['edge']=='front' else wing[d['role']]
 other=next(o for o in room['openings'] if o['role']==d['role'])
 assert d['width']==other['width']
 print(d['role'],round(2.79+d['x']-other['x'],3))

import bpy as b, math, random
from math import pi,sin,cos
from mathutils import Vector
from pathlib import Path
out=Path(__file__).parent
b.ops.wm.read_factory_settings(use_empty=True)
s=b.context.scene;s.render.engine='CYCLES';s.cycles.samples=6;s.cycles.max_bounces=5;s.cycles.use_denoising=True;s.render.film_transparent=True;s.view_settings.look='AgX - Medium High Contrast'
s.world=b.data.worlds.new('Studio');s.world.node_tree.nodes['Background'].inputs[0].default_value=(.64,.73,.85,1)
def mat(c,metal=0,rough=.42,glass=False):
 m=b.data.materials.new(c);v=tuple((x/255)**2.2 for x in bytes.fromhex(c))+(1,);m.diffuse_color=v;p=m.node_tree.nodes['Principled BSDF'];p.inputs['Base Color'].default_value=v;p.inputs['Metallic'].default_value=metal;p.inputs['Roughness'].default_value=rough
 if glass:
  t=m.node_tree.nodes.new('ShaderNodeBsdfTransparent');t.inputs[0].default_value=(.91,.99,1,1);mix=m.node_tree.nodes.new('ShaderNodeMixShader');mix.inputs[0].default_value=.88;link=m.node_tree.links.new;link(p.outputs[0],mix.inputs[1]);link(t.outputs[0],mix.inputs[2]);link(mix.outputs[0],m.node_tree.nodes['Material Output'].inputs[0])
 return m
gold=mat('FFBC4B',.76,.23);brass=mat('CF9045',.53);silver=mat('E1F6FF',.78,.19);green=mat('11403E');black=mat('102027');cream=mat('FFEBC4');wood=mat('824638');wine=mat('742138');ruby=mat('E91646',.33,.15);jade=mat('00C996',.38,.16);ice=mat('ABF7FF',.42,.1);blue=mat('2462F9',.44,.2);glass=mat('7CCADD',.15,.13,True);edge=mat('8AD0D6',.26,.21)
def done(m,r=0):
 o=b.context.object;o.data.materials.append(m)
 if r:q=o.modifiers.new('Edge','BEVEL');q.width=r;q.segments=2
 return o
def box(x,y,z,w,d,h,m,r=.003):
 b.ops.mesh.primitive_cube_add(size=1,location=(x,y,z));o=b.context.object;o.dimensions=(w,d,h);b.ops.object.transform_apply(location=False,rotation=False,scale=True);return done(m,r)
def cyl(x,y,z,r,h,m):
 b.ops.mesh.primitive_cylinder_add(vertices=20,radius=r,depth=h,location=(x,y,z));return done(m,.001)
def bead(x,y,z,r,m):
 b.ops.mesh.primitive_ico_sphere_add(subdivisions=1,radius=r,location=(x,y,z));return done(m)
def hoop(x,y,z,r,t,m):
 b.ops.mesh.primitive_torus_add(major_segments=24,minor_segments=8,major_radius=r,minor_radius=t,location=(x,y,z));return done(m)
def piece(i,x,y,z,k=1):
 def base(a,b,c):return x+a*k,y+b*k,z+c*k
 if i==0:
  hoop(*base(0,0,.019),.027*k,.005*k,gold).rotation_euler.x=1.15
  bead(*base(0,-.01,.048),.014*k,ice)
  for a in [-1,1]:bead(*base(.018*a,-.008,.039),.006*k,gold)
 if i in [1,5]:
  for j in range(24):
   a=j*pi/12;bead(*base(.059*cos(a),.072*sin(a),.009),k*(.008 if i==1 else .009),gold if i==1 else cream)
  cyl(*base(0,-.081,.012),.023*k,.012*k,gold if i==1 else silver);bead(*base(0,-.081,.021),.019*k,jade if i==1 else blue)
 if i==2:
  for j in range(-6,7):
   box(*base(0,.013*j,.009),.046*k,.012*k,.012*k,brass,.001);box(*base(0,.013*j,.016),.021*k,.011*k,.005*k,gold,.001)
  cyl(*base(0,0,.024),.04*k,.021*k,gold);cyl(*base(0,0,.035),.033*k,.004*k,black)
  for j in range(12):bead(*base(.028*cos(j*pi/6),.028*sin(j*pi/6),.038),.0025*k,cream)
  for j in [-1,1]:box(*base(j*.008,.007,.039),.003*k,.024*k,.002*k,gold,.0003).rotation_euler.z=-j*.84
 if i==3:
  for a in [-1,1]:
   bead(*base(.025*a,.027,.01),.009*k,ice);box(*base(.025*a,.008,.008),.005*k,.034*k,.005*k,gold)
   cyl(*base(.025*a,-.02,.01),.02*k,.01*k,gold);bead(*base(.025*a,-.02,.02),.017*k,ruby).scale.y=1.3
 if i==4:
  hoop(*base(0,0,.018),.052*k,.013*k,gold)
  for j in range(12):bead(*base(.052*cos(j*pi/6),.052*sin(j*pi/6),.03),.006*k,ice)
def light(p,w,size):
 b.ops.object.light_add(type='AREA',location=p);o=b.context.object;o.data.energy=w;o.data.shape='DISK';o.data.size=size;o.rotation_euler=(-Vector(p)).to_track_quat('-Z','Y').to_euler()
light((-2,-3,4),360,3);light((2,1,3),270,2);light((-1,2,1.6),120,1)
b.ops.object.camera_add();cam=s.camera=b.context.object;cam.data.type='ORTHO';cam.data.clip_start=.001
def render(n,w,p,t,px):
 cam.location=p;cam.rotation_euler=(Vector(t)-Vector(p)).to_track_quat('-Z','Y').to_euler();cam.data.ortho_scale=w;s.render.resolution_x=s.render.resolution_y=px;s.render.resolution_percentage=100;s.render.filepath=str(out/(n+'.png'))
 b.ops.object.select_all(action='DESELECT')
 for o in s.objects:
  if o.type=='MESH':o.select_set(True)
 b.context.view_layer.objects.active=b.context.selected_objects[0];o=b.context.object;o.name=n
 b.ops.wm.save_as_mainfile(filepath=str(out/(n+'.blend')),compress=True)
 b.ops.render.render(write_still=True)
 b.ops.object.delete()
for i,n in enumerate(['Solitaire','Emerald','Royale','Ruby','Bangle','Pearls']):
 piece(i,0,0,0);render(n,[.088,.24,.21,.125,.155,.24][i],(.18,-.36,.22 if i==0 else .67),(0,0,.026 if i==0 else .01),384)
def shard(pts):
 me=b.data.meshes.new('Glass');me.from_pydata(pts,[],[(0,1,2),(2,1,0)]);o=b.data.objects.new('Shard',me);s.collection.objects.link(o);me.materials.append(glass)
 for j in range(3):
  a=Vector(pts[j]);v=Vector(pts[j-1])-a;bar=box(*(a+v/2),.003,.003,v.length,edge,0);bar.rotation_euler=v.to_track_quat('Z','Y').to_euler()
def display(i,broken=False):
 w,d,h,g=[(.55,.55,.90,.47),(1.2,.6,.77,.33),(1.8,.7,.76,.34)][i];c=[wine,green,wood][i]
 box(0,0,.055,w-.07,d-.07,.11,black);box(0,0,h/2+.04,w,d,h-.08,c,.012)
 for z in [.115,h-.053,h]:box(0,0,z,w+.012,d+.012,.018,brass)
 for j in range(i+1):
  x=w*((j+.5)/(i+1)-.5);a=w/(i+1)-.048
  box(x,-d/2-.004,h*.53,a,.012,h-.25,black);box(x,-d/2-.012,h*.53,a-.02,.01,h-.27,c)
  for t in [-1,1]:box(x+t*.035,-d/2-.022,h*.53,.042,.009,.042,brass).rotation_euler.y=.785
 box(0,0,h+.02,w-.025,d-.025,.03,cream);box(0,0,h+.04,w-.07,d-.07,.02,black)
 for a in [-1,1]:
  for t in [-1,1]:box(a*(w/2-.014),t*(d/2-.014),h+g/2,.019,.019,g,brass)
  box(a*(w/2-.012),0,h+g/2,.005,d-.02,g,glass);box(a*(w/2-.012),0,h+g,.012,d,.013,edge)
  box(0,a*d/2,h+g,w,.009,.013,edge)
  if not broken or a==1:box(0,a*d/2,h+g/2,w-.03,.005,g,glass)
 box(0,0,h+g,w-.02,d-.01,.006,glass)
 for j in range(i+1):
  x=w*((j+.5)/(i+1)-.5);z=h+.07
  box(x,0,z,w/(i+1)-.105,d-.15,.04,c,.012)
  if i==0 or j==1:
   box(x,0,z+.048,.26,.22,.07,cream,.015);box(x,0,z+.092,.22,.19,.026,black);piece(0 if i==0 else 4,x,0,z+.107,2 if i==0 else 1.4)
  else:
   for f in [-1,1]:
    for t in [-1,1]:
     box(x+.104*f,.108*t,z+.036,.19,.196,.036,cream,.009);piece(([3,2,1,5] if j==0 else [2,4,3,0])[(f+1)+(t+1)//2],x+.104*f,.108*t,z+.062,.88)
 if broken:
  random.seed(14);y=-d/2
  for a,b1 in [(0,w/2),(w/2,0)]:
   for sign in [-1,1]:
    for l in [0,1]:
     u=sign*(w/2-.012);v=h+g*l;shard([(u,y,v),(u-sign*random.uniform(.12,.32),y,v),(u,y,v+(1-2*l)*.128)])
  for j in range(24):
   x=random.uniform(-.62,.62);y=random.uniform(-.75,-.33);r=random.uniform(.025,.092);shard([(x,y,.006),(x+r,y+.012,.008),(x+.012,y+r,.018)])
for i,n in enumerate(['Pedestal','Counter','Island','Broken']):
 display(i%3 if i!=3 else 1,i==3);render(n,[1.65,1.94,2.35,2.08][i],(2,-4,2.65),(0,-.08 if i==3 else 0,.64 if i==0 else .55),720)

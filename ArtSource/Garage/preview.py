from pathlib import Path
import bpy as b
from mathutils import Vector
out=Path(__file__).resolve().parents[2]/'Builds/Garage'
b.ops.wm.open_mainfile(filepath=str(out/'Garage.blend'))
s=b.context.scene
s.world=b.data.worlds.new('Afternoon');s.world.color=(.12,.15,.18)
s.render.engine='CYCLES';s.cycles.samples=10;s.cycles.use_denoising=True;s.cycles.max_bounces=4
s.render.resolution_x=1440;s.render.resolution_y=810;s.render.resolution_percentage=100;s.view_settings.look='AgX - Medium High Contrast'
def aim(o,target):o.rotation_euler=(Vector(target)-o.location).to_track_quat('-Z','Y').to_euler()
def lamp(pos,target,n,w,color):
 b.ops.object.light_add(type='AREA',location=pos)
 o=b.context.object;o.data.energy=n;o.data.size=w;o.data.color=color;aim(o,target)
for y in [-1.04,1.09]:lamp((0,y,3.036),(0,y,0),80,1.5,(.85,.94,1))
for y in [-2.74,-.92,.92,2.74]:lamp((-3.018,y,2.4),(.2,y-.6,.2),134,1.32,(1,.76,.49))
lamp((2.1,3.33,2.51),(2,3.6,1.3),16,.56,(1,.83,.61))
b.ops.object.camera_add()
cam=s.camera=b.context.object
def shot(n,p,target,f):
 cam.location=p;aim(cam,target);cam.data.lens=f;s.render.filepath=str(out/(n+'.png'));b.ops.render.render(write_still=True)
shot('Arrival',(-1.63,-2.3,1.62),(.18,3.4,1.35),20)
shot('Corner',(2.61,2.42,1.62),(-.5,-3.23,1.33),20)
for name in ['Roof','ShopLights','Rear','East','Conduit','TinSign','Blockwork']:b.data.objects[name].hide_render=True
cam.data.type='ORTHO';cam.data.ortho_scale=14.2
shot('Layout',(6.5,-11,10.4),(0,0,1),25)

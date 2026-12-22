"""blender -b -t 3 -P ArtSource/bags.py. Export runtime meshes and transparent inventory art."""
from pathlib import Path
import bpy,uuid,re,math
from mathutils import Vector
dest=Path.cwd()/'Assets/Resources'
src=Path(__file__).with_name('duffle.py').read_text()
def metadata(path,template):
 p=Path(str(path)+'.meta')
 if not p.exists():p.write_text(re.sub('guid: [0-9a-f]+','guid: '+uuid.uuid4().hex,Path(str(template)+'.meta').read_text(),count=1))
def build(name,dimensions,body,face,detail,tier):
 ns={};exec(src[:src.index('part((0,0,0)')],ns)
 ns.update(canvas=body,pocket=face,trim=detail)
 part=ns['part'];dark='17252B';gold='E5B95E'
 if 'Duffle' in name:
  exec(src[src.index('part((0,0,0)'):src.index('bpy.ops.object.select_all')],ns)
  for side in [-1,1]:
   for i in range(tier):part((-.026+i*.026,side*.156,-.023),(.014,.006,.018),gold,.002)
   if tier==3:
    for x in [-.192,.192]:
     part((x,side*.132,-.018),(.069,.045,.127),face,.014)
     part((x,side*.155,.015),(.063,.008,.009),detail)
 else:
  w,d,h=dimensions
  part((0,0,0),(w,d,h),body,min(d,h)*.21)
  part((0,0,-h*.05),(w+.004,d+.004,.012),gold,.005)
  part((0,0,h*.48),(w*.91,d*.88,.016),face,.008)
  for x in [-w*.34,w*.34]:
   part((x,0,.003),(.021,d+.011,h+.013),dark,.007)
   part((x,-d*.52,0),(.027,.014,.032),gold)
   part((x,-d*.56,0),(.014,.007,.017),dark)
  if tier>1:
   part((0,-d*.5-.031,0),(w*.36,.021,.022),dark,.008)
   for a in [-1,1]:part((a*w*.17,-d*.5-.016,0),(.016,.04,.02),gold)
  for s in [-1,1]:
   for t in [-1,1]:
    part((s*.021,t*.021,h*.5+.01),(.064,.009,.007),gold,.002)
    bpy.context.object.rotation_euler.z=-s*t*math.pi/4
  for i in range(tier):part(((i-(tier-1)/2)*.018,-.057,h*.5+.01),(.012,.006,.006),gold,.002)
 bpy.ops.object.select_all(action='SELECT');bpy.ops.object.join();ob=bpy.context.object;ob.name=name
 for m in ob.data.materials:
  m.diffuse_color=tuple((x/255)**2.2 for x in bytes.fromhex(m.name[-6:]))+(1,)
  shader=m.node_tree.nodes.get('Principled BSDF')
  shader.inputs['Base Color'].default_value=m.diffuse_color
  shader.inputs['Metallic'].default_value=.62 if m.name.endswith('E5B95E') else .02
  shader.inputs['Roughness'].default_value=.43
 bpy.ops.object.origin_set(type='ORIGIN_GEOMETRY',center='BOUNDS');ob.location=(0,0,0);ob.dimensions=dimensions
 bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
 path=dest/(name+'.fbx')
 bpy.ops.export_scene.fbx(filepath=str(path),object_types={'MESH'},axis_forward='-Z',axis_up='Y',bake_anim=False)
 metadata(path,dest/'CompactDuffle.fbx')
 s=bpy.context.scene;s.render.engine='CYCLES';s.cycles.samples=10;s.render.film_transparent=True
 s.render.resolution_x=s.render.resolution_y=512;s.render.resolution_percentage=100
 s.view_settings.look="AgX - Medium High Contrast";s.world=bpy.data.worlds.new('Studio');s.world.color=(.44,.5,.6)
 for pos,power in [((-1,-2,3),170),((2,1,2),95),((1,-2,1),45)]:
  bpy.ops.object.light_add(type='AREA',location=pos);l=bpy.context.object;l.data.energy=power;l.data.shape='DISK';l.data.size=2;l.rotation_euler=(-Vector(pos)).to_track_quat('-Z','Y').to_euler()
 bpy.ops.object.camera_add(location=(1.4,-2.5,1.55 if 'Duffle' in name else 2.95))
 cam=s.camera=bpy.context.object;cam.rotation_euler=(-cam.location).to_track_quat('-Z','Y').to_euler();cam.data.type='ORTHO';cam.data.ortho_scale=dimensions[0]*1.28
 path=dest/'JobUI'/(name+'.png');s.render.filepath=str(path);bpy.ops.render.render(write_still=True);metadata(path,dest/'JobUI/Duffle.png')
build('StandardDuffle',(.68,.36,.39),'315170','517799','E88239',2)
build('ProDuffle',(.79,.42,.46),'242733','414656','ED9D25',3)
build('JewelPouch',(.23,.17,.075),'652336','9D3650','',1)
build('JewelRoll',(.30,.15,.095),'103D37','206055','',2)
build('JewelCase',(.44,.30,.145),'191D29','343448','',3)

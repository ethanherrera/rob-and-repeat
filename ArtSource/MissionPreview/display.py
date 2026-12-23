"""Run with Blender -b -t 2 -P ArtSource/MissionPreview/display.py from the project root."""
from pathlib import Path
here=Path(__file__).resolve().parent
R=here.parents[1]; A=here/'art'
src=R/'ArtSource/Garage/build.py'
exec(compile(src.read_text().split('# Empty single bay')[0],str(src),'exec'))
bpy.ops.wm.open_mainfile(filepath=str(R/'ArtSource/Garage/Garage.blend'))
sc=bpy.context.scene
room=list(sc.objects)
for o in room:o.hide_render=True
sc.render.engine='CYCLES';sc.cycles.samples=7;sc.cycles.max_bounces=4;sc.cycles.use_denoising=True
sc.view_settings.view_transform='AgX';sc.view_settings.look='AgX - Medium High Contrast'
sc.world=bpy.data.worlds.new('Daylight');sc.world.color=(.44,.48,.54)
sc.render.resolution_percentage=100;sc.render.film_transparent=True
sc.render.image_settings.file_format='PNG';sc.render.image_settings.color_mode='RGBA'
font=bpy.data.fonts.load(str(R/'Assets/Resources/JobUI/BarlowCondensed-ExtraBoldItalic.ttf'))
def label(t,p,size,c):
    bpy.ops.object.text_add(location=p,rotation=(pi/2,0,pi))
    o=bpy.context.object;o.data.body=t;o.data.font=font;o.data.align_x=o.data.align_y='CENTER';o.data.size=size
    bpy.ops.object.convert(target='MESH');finish(bpy.context.object,c)
def aim(o,target):o.rotation_euler=(V(target)-o.location).to_track_quat('-Z','Y').to_euler()
def lamp(p,target,n,w,color=(1,.86,.64)):
    bpy.ops.object.light_add(type='AREA',location=p)
    o=bpy.context.object;o.data.energy=n;o.data.size=w;o.data.color=color;aim(o,target);return o
bpy.ops.object.camera_add()
cam=sc.camera=bpy.context.object;cam.data.clip_start=.005
def render(name,pos,target,lens=40,size=(1440,810),ortho=0):
    cam.location=pos;aim(cam,target);cam.data.lens=lens;cam.data.type='ORTHO' if ortho else 'PERSP'
    if ortho:cam.data.ortho_scale=ortho
    sc.render.resolution_x,sc.render.resolution_y=size
    sc.render.filepath=str(A/(name+'.png'));bpy.ops.render.render(write_still=True)
brass='FFBC45';hi='FFE594';jade='1FA889';ruby='BE2541'
for col in [brass,hi]:
    shader=material(col).node_tree.nodes['Principled BSDF'];shader.inputs['Metallic'].default_value=.54;shader.inputs['Roughness'].default_value=.26
def jewel(x,y,z,r,c):
    bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=1,radius=r,location=(x,y,z));finish(bpy.context.object,c)
# Coronation band, open peaks and individually set stones
for z,h,r,c in [(.028,.05,.142,brass),(.006,.012,.15,hi),(.055,.012,.15,hi),(.027,.018,.145,'922C40')]:
    cylinder(0,0,z,r,h,c,32,b=.002)
cylinder(0,0,.068,.125,.07,'8D2138',24,r2=.10)
for i in range(12):
    t=i*pi/6
    def pt(theta,r,z):return V((sin(theta)*r,cos(theta)*r,z))
    high=.195 if i%2==0 else .145
    a=pt(t-pi/12,.144,.053);b=pt(t+pi/12,.144,.053);tip=pt(t,.165,high)
    for u in [0,.5,1]:
        base=a.lerp(b,u)
        rod(base,tip,.009,brass,8)
    jewel(*tip,.016,hi)
    jewel(*pt(t,.151,.028),.013,jade if i%2 else ruby)
    jewel(*pt(t,.161,.103),.025 if i%2==0 else .017,ruby if i%2 else jade)
crown=group('Royale Crown',(0,0,0))
box(0,0,.151,.202,.041,.298,'EAD5A4',.004)
for y in [-.025,.025]:box(0,y,.151,.216,.009,.302,'A52E2B',.004)
box(.106,0,.151,.018,.056,.305,'721D26',.006)
for z in [.019,.282]:
    box(0,.030,z,.19,.002,.004,brass)
    box(.106,0,z,.019,.058,.009,brass)
box(0,.031,.19,.148,.003,.073,'60222B',.002)
label('ACCOUNTS',(0,.034,.194),.041,hi)
label('8 / 12',(0,.033,.101),.035,cream)
ledger=group('Red ledger',(0,0,0))
box(0,0,.079,.27,.015,.155,'212831',.003)
for sign in [-1,1]:rod((sign*.132,.009,.15),(0,.01,.068),.002,steel)
cylinder(0,.013,.07,.025,.009,ruby,10,'Y');cylinder(0,.019,.07,.012,.003,brass,6,'Y')
envelope=group('Sealed envelope',(0,0,0))
for z,r,h,c in [(.019,.122,.038,ink),(.046,.104,.016,brass),(.065,.092,.028,green),(.123,.036,.093,brass),(.178,.074,.021,hi)]:
    cylinder(0,0,z,r,h,c,12,b=.003)
box(0,0,.26,.196,.133,.17,brass,.016);box(0,.068,.26,.158,.01,.137,walnut,.007)
box(0,.078,.26,.142,.014,.124,brass,.004)
cylinder(.016,.094,.26,.043,.024,hi,12,'Y');cylinder(.016,.11,.26,.025,.012,walnut,12,'Y')
box(-.048,.099,.26,.013,.024,.075,hi,.004)
cup=group('Golden safe',(0,0,0))
objects=[ledger,crown,envelope,cup]
lights=[lamp((.5,.5,.75),(0,0,.12),15,.5),lamp((-.35,-.3,.6),(0,0,.1),10,.4,(.7,.87,1))]
for o,name,h,scale in zip(objects,['ledger','crown','envelope','safe'],[.15,.105,.08,.17],[.4,.425,.365,.43]):
    for other in objects:other.hide_render=other!=o
    render(name,(-.35,1,.46),(0,0,h),size=(560,560),ortho=scale)
for l in lights:l.hide_render=True
for o in room+objects:o.hide_render=False
x=1.62;y=-3.53
box(x,-3.764,1.49,2.14,.066,1.48,walnut,.012)
box(x,-3.722,1.49,2.035,.022,1.39,deep,.005)
for z in [.79,1.44,2.21]:
    box(x,y,z,2.16,.5,.066,wood,.009)
    box(x,y+.251,z,2.16,.008,.014,brass)
for i in [-1,1]:
    box(x+i*1.043,y,1.49,.074,.484,1.46,walnut,.009)
for i in range(3):
    u=x+(1-i)*.64
    for z in [1.478,.827]:
        cylinder(u,y,z+.026,.205,.052,ink,24,b=.006)
        cylinder(u,y,z+.054,.193,.01,brass,24)
        box(u,y+.204,z+.041,.293,.034,.083,walnut,.004)
        box(u,y+.225,z+.041,.274,.009,.068,'D5A756',.003)
    label(['RED LEDGER','ROYALE CROWN','BLACK ENVELOPE'][i],(u,y+.231,1.52),.043,ink)
    label(['','SAFECRACKER',''][i],(u,y+.231,.87),.042,ink)
    for z in [1.393,2.164]:
        box(u,y,z,.325,.082,.015,'LFFF3CB',.002)
        lamp((u,y+.085,z-.024),(u,y-.08,z-.53),3.2,.28)
for o,u,z in zip(objects,[x+.64,x,x-.64,x],[1.54]*3+[.889]):o.location=(u,y,z)
group('Walnut trophy cabinet',(x,y,0))
sc.render.film_transparent=False
sc.world.color=(.11,.14,.17)
for q in [-1.04,1.09]:lamp((0,q,3.036),(0,q,0),94,1.5,(.85,.94,1))
for q in [-2.74,-.92,.92,2.74]:lamp((-3.018,q,2.4),(.2,q-.6,.2),132,1.32)
lamp((2.4,-1,2.65),(1.6,-3.5,1.4),52,1.7)
render('shelf',(1.64,-1.17,1.6),(1.62,-3.55,1.48),26)
crown.hide_render=True
render("bare",(1.64,-1.17,1.6),(1.62,-3.55,1.48),26)
crown.hide_render=False
render('room',(-.35,.35,1.63),(.43,-3.4,1.39),22)
bpy.ops.file.pack_all()
bpy.ops.wm.save_as_mainfile(filepath=str(here/'The Collection.blend'),compress=True)
for n in ['Roof','North','East','Blockwork','ShopLights']:
    if n in sc.objects:sc.objects[n].hide_render=True
render('layout',(6.4,8.4,8.9),(0,0,1),ortho=14.5)

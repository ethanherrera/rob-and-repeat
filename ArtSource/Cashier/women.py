"""From the Unity root: blender -b -P ArtSource/Cashier/women.py"""
import bpy as b, re, uuid
from pathlib import Path
from math import radians,cos,sin,pi
from mathutils import Vector
root=Path.cwd()
assets=root/'Assets'
models=assets/'Robbery/Cashier'
resources=assets/'Resources'

def meta(path,source):
    target=Path(str(path)+'.meta')
    if not target.exists():
        target.write_text(re.sub(r'guid: [a-f0-9]+','guid: '+uuid.uuid4().hex,Path(str(source)+'.meta').read_text(),count=1))
    return re.search(r'guid: (\w+)',target.read_text())[1]

def mat(code):
    name='Swatch_'+code
    return b.data.materials.get(name) or b.data.materials.new(name)

def block(pos,size,code,edge=.01,angle=0):
    b.ops.mesh.primitive_cube_add(size=1,location=pos)
    obj=b.context.object
    obj.dimensions=size
    b.ops.object.transform_apply(location=False,rotation=False,scale=True)
    obj.rotation_euler.y=radians(angle)
    mod=obj.modifiers.new('Edge','BEVEL')
    mod.width=edge
    mod.segments=1
    b.ops.object.modifier_apply(modifier=mod.name)
    obj.data.materials.append(mat(code))
    parts.append(obj)

def join(obj):
    b.ops.object.select_all(action='DESELECT')
    for part in parts+[obj]: part.select_set(True)
    b.context.view_layer.objects.active=obj
    b.ops.object.join()
    parts.clear()

def reshape(obj,fn):
    world=obj.matrix_world
    inv=world.inverted()
    for v in obj.data.vertices:
        p=world@v.co
        fn(p)
        v.co=inv@p

def face(p):
    p.x*=.86 if p.z<1.64 else .97
    if p.z>1.84: p.z=1.84+(p.z-1.84)*.72
    if p.y>.16 and p.z<1.75: p.y-=.008

def jacket(p):
    p.x*=.96-.14*max(0,1-abs(p.z-1.09)/.31)

parts=[]
for name,style,skin,hair,light,shirt,trim in [
    ('CashierWoman','pony','AE6847','37232B','59333B','205451','D96532'),
    ('CustomerWomanA','bob','E2A478','853C27','B65B32','205451','6C2927'),
    ('CustomerWomanB','curls','784531','251C29','392A33','205451','203249'),
    ('CustomerWomanC','bun','DB956D','E0A251','FFCB7B','205451','74442C'),
    ('RoyaleAssociateWomanA','bun','8B513A','211B26','382838','152438','DBAE57'),
    ('RoyaleAssociateWomanB','bob','C88861','472223','72352B','462436','DBAE57')]:
    b.ops.wm.open_mainfile(filepath=str(root/'ArtSource/Cashier/Cashier.blend'))
    b.context.scene.frame_set(1)
    objects=b.data.objects
    customer=name.startswith('Customer')
    royale=name.startswith('Royale')
    for old,new in [('205451',shirt),('123C38','101621' if royale else trim if customer else '123C38'),('D96532',trim),('A96545',skin),('30242A',hair)]:
        if old!=new and not b.data.materials.get('Swatch_'+new):
            b.data.materials['Swatch_'+old].name='Swatch_'+new
    torso=objects['Torso']
    if customer or royale:
        import bmesh
        bm=bmesh.new()
        bm.from_mesh(torso.data)
        bmesh.ops.delete(bm,geom=[f for f in bm.faces if f.material_index in (4,5)],context='FACES')
        bm.to_mesh(torso.data)
        bm.free()
    reshape(torso,jacket)
    # The original leather shares the hair swatch. Keep shoes neutral.
    for shoe in ('ShoeL','ShoeR'):
        for slot in objects[shoe].material_slots:
            if slot.material.name=='Swatch_'+hair: slot.material=mat('30242A')
    for side in ('L','R'):
        def sleeve(p):
            p.x*=.943
        reshape(objects['Sleeve'+side],sleeve)
    if royale:
        for s in [-1,1]:
            block((s*.052,.174,1.412),(.032,.015,.234),'F8E9CA',.004,s*24)
        block((0,.182,1.32),(.052,.018,.052),'EBB955',.006,45)
        block((-.144,.167,1.402),(.084,.021,.032),'F7CB70',.005)
        join(torso)
    if customer:
        # Keep the same tintable main swatch as the store's other customers.
        for obj in objects:
            if obj.type=='MESH':
                for slot in obj.material_slots:
                    if slot.material.name=='Swatch_D96532': slot.material=mat(trim)
    head=objects['Head']
    reshape(head,face)
    for s,k in [(-1,'R'),(1,'L')]:
        eye=objects['Eye'+k]
        block((s*.06,.153,1.741),(.058,.009,.007),'251C29',.002,s*5)
        join(eye)
        for v in objects['Brow'+k].data.vertices: v.co.z*=.64
    for s in [-1,1]:
        block((s*.152,.028,1.666),(.026,.032,.03),'F4C568',.008)
        block((s*.136,.084,1.805),(.046,.099,.142),hair,.02,-s*7)
    block((0,-.068,1.778),(.347,.235,.281),hair,.064)
    block((-.055,.135,1.857),(.207,.066,.084),light,.026,17)
    block((.094,.128,1.864),(.121,.075,.083),hair,.026,-25)
    if style=='bob':
        block((0,-.091,1.698),(.365,.198,.296),hair,.05)
        for s in [-1,1]:
            block((s*.157,.031,1.735),(.082,.204,.34),hair,.032,-s*5)
            block((s*.174,.115,1.74),(.031,.042,.253),light,.015,-s*5)
    elif style=='curls':
        for i in range(13):
            a=2*pi*i/13
            block((.178*cos(a),-.042,1.817+.156*sin(a)),(.135,.266,.14),light if i%3==0 else hair,.046,i*29)
        for i in range(5):
            block(((i-2)*.071,.119,1.867+.026*(i%2)),(.101,.105,.101),hair,.032,i*17)
    elif style=='bun':
        block((0,-.143,1.929),(.217,.188,.181),hair,.056)
        block((0,-.123,1.879),(.202,.17,.039),'DEA84A',.016)
    else:
        block((0,-.204,1.82),(.122,.126,.107),trim,.026)
        for i in range(4):
            block((.021*(-1)**i,-.244,1.788-i*.081),(.135-.012*i,.132,.132),hair if i%2==0 else light,.038,(-1)**i*15)
    join(head)
    for k in ['LipL','LipR','Mouth']:
        objects[k].data.materials[0]=mat('782F38')
    model=models/(name+'.fbx')
    b.ops.export_scene.fbx(filepath=str(model),apply_scale_options='FBX_SCALE_UNITS',object_types={'MESH'},axis_forward='-Z',axis_up='Y',bake_anim=False,use_triangles=True)
    mid=meta(model,models/'RoyaleAssociateA.fbx')
    template=resources/'CashierActor.prefab'
    prefab=resources/(name+'.prefab')
    data=template.read_text().replace('6839f9408cad4434cbe170496c653df8',mid).replace('value: CashierActor','value: '+name)
    prefab.write_text(data+'  femaleVoice: 1\n'+('  jewelryWorker: 1\n' if royale else ''))
    meta(prefab,template)
meta(resources/'PatrolOfficerWoman.fbx',resources/'PatrolOfficer.fbx')

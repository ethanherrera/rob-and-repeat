"""Bake the approved walk-through shell into San Rosario's static tiles.
Called by mission_bend.py. Blender +Y goes south here, +X goes west.
"""
from mathutils import Matrix
import re
def branch():
    place(88,85.5)
    with bpy.data.libraries.load(str(Path.cwd()/'ArtSource/BankPreview/Collection/RoyaleReview.blend')) as (src,dst):
        dst.scenes=src.scenes[:1]
    scene=dst.scenes[0]
    original=bpy.context.window.scene
    bpy.context.window.scene=scene
    scene.frame_set(1)
    deps=bpy.context.evaluated_depsgraph_get()
    deps.update()
    # Keep room furniture and the teller modules, never the posed review actors.
    skip={'16  Studio','06  Interior lights','17   Supply • maintenance kit'}
    bounds=[]
    def rect(x,y,z,w,d,h,cover=False):
        solid(-x,y,z,w,d,h)
        if cover:solids[-1]['cover']=True
    def color(m):
        name=m.name.split('.')[0].removeprefix('Swatch_')
        if name=='FFF4CB':return 'LFFF4CB'
        if re.fullmatch('L?[0-9A-Fa-f]{6}',name):return name.upper()
        return ''.join('%02X'%round(max(0,min(1,v))**(1/2.2)*255) for v in m.diffuse_color[:3])
    def bake(o,world,group):
        if o.type not in ('MESH','FONT','CURVE') or o.hide_render:return
        if o.parent and 'hinge' in o.parent.name:return
        if group.startswith('04 ') and abs(world.translation.x)<1.1 and world.translation.z<2.8:return
        if group.startswith('14 ') and o.name in ('Wheel','VaultDoor'):
            world=Matrix.Translation((-2.2,.55,0))@world
        if o.name=='Daily Seal':return
        if o.get('loot')=='Bullion':
            # Omit the sub-millimetre engraving on stacked scenery bars.
            x,y,z=world.translation
            box(-x,y,z+.064,.15,.074,.055,'FFBC4B')
            return
        ev=o.evaluated_get(deps)
        mesh=ev.to_mesh()
        if not mesh or not mesh.polygons:
            ev.to_mesh_clear();return
        coords=[world@v.co for v in mesh.vertices]
        lo=Vector([min(v[i] for v in coords) for i in range(3)])
        hi=Vector([max(v[i] for v in coords) for i in range(3)])
        x,y,z=(lo+hi)*.5
        w,d,h=hi-lo
        if abs(x)>12 or y<-.6 or y>28.2:
            ev.to_mesh_clear();return
        # Same axis conversion as add(). Batch by room to cull the back wing.
        verts,faces,colors=meshes[(-100,int((y+1)//7))]
        n=len(verts)
        verts.extend((v.x-88,v.y+85.5,v.z+.036) for v in coords)
        palette=[color(m) if m else chalk for m in mesh.materials]
        for f in mesh.polygons:
            faces.append(tuple(n+i for i in f.vertices))
            colors.append(palette[f.material_index] if palette else chalk)
        ev.to_mesh_clear()
        if group.startswith('14 ') and o.name not in ('VaultDoor','Wheel'):return
        if group=='station' or o.type!='MESH' or hi.z<.14 or lo.z>3.33:return
        # Ignore trim and small loose objects. Furniture tops block from the floor.
        if h<.055 or max(w,d)<.25 and h<.6 or min(w,d)<.016:return
        if h<.26 and max(w,d)>1.9 and lo.z<1.4:return
        if 'Palm frond' in o.name:return
        base=0 if lo.z<1.1 and w>.39 and d>.34 else max(0,lo.z)
        bounds.append((x,y,(base+hi.z)/2,w,d,hi.z-base))
    # Thin duplicate swatches and lettering are particularly costly at district scale.
    for o in scene.objects:
        if o.type=='FONT':
            o.data.resolution_u=2
            o.data.extrude=0
            o.data.bevel_depth=0
    deps.update()
    for o in scene.objects:
        group=o.users_collection[0].name
        if o.name.startswith('Staff drawer '):
            for part in o.instance_collection.objects:
                bake(part,o.matrix_basis@(part.parent.matrix_basis@part.matrix_basis if part.parent else part.matrix_basis),'station')
            rect(o.location.x,8.55,.56,2.19,.94,1.12,True)
        elif (group[:2].isdigit() or group.startswith('Royale') or group=='Reserve bullion') and group not in skip:
            bake(o,o.matrix_basis.copy() if not o.parent else o.matrix_world.copy(),group)
    for v in json.loads((res/'Rooms/RoyaleVault.room.json').read_text())['solids']:
        rect(v['x']-7.2,v['z']+24,v['bottom']+v['height']/2,v['width'],v['depth'],v['height'],v['cover'])
    # Collapse overlapping casing, kickboards and wall panels.
    keep=[]
    for x,y,z,w,d,h in sorted(bounds,key=lambda part:-part[3]*part[4]*part[5]):
        if any(abs(x-a)+w/2<=u/2+.04 and abs(y-b)+d/2<=v/2+.04 and
               abs(z-c)+h/2<=t/2+.045 for a,b,c,u,v,t in keep):continue
        keep.append((x,y,z,w,d,h))
        rect(*(round(n,4) for n in (x,y,z+.036,w,d,h)))
    # A continuous exterior cornice seals the seams between modular rooms.
    box(0,13.85,3.62,22.45,28.08,.22,ink,True)
    box(0,13.85,3.79,22.53,28.16,.12,gold)
    box(0,13.85,3.96,22.42,28.05,.23,teal)
    assert any(y>25 for x,y,z,w,d,h in bounds)
    box(0,-.31,2.86,22.32,.65,.085,gold)
    # Collection is a source, not another export scene.
    bpy.context.window.scene=original
    bpy.data.scenes.remove(scene)
branch()

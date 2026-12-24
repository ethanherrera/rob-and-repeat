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
    with bpy.data.libraries.load(str(Path.cwd()/'ArtSource/Safes/SafeLarge.blend')) as (src,dst):
        dst.objects=['SafeLarge','Door']
    large,leaf=dst.objects
    for part in (large,leaf):scene.collection.objects.link(part)
    large.location=(8.2,26.21,.01)
    large.rotation_euler.z=3.14159265
    scene.frame_set(1)
    deps=bpy.context.evaluated_depsgraph_get()
    deps.update()
    # Keep room furniture and the teller modules, never the posed review actors.
    skip={'16  Studio','06  Interior lights'}
    bounds=[]
    def rect(x,y,z,w,d,h,cover=False):
        solid(-x,y,z,w,d,h)
        if cover:solids[-1]['cover']=True
    def color(m):
        name=m.name.split('.')[0].removeprefix('Swatch_')
        if name=='FFF4CB':return 'LFFF4CB'
        if re.fullmatch('L?[0-9A-Fa-f]{6}',name):return name.upper()
        return ''.join('%02X'%round(max(0,min(1,v))**(1/2.2)*255) for v in m.diffuse_color[:3])
    def bake(o,world,group,node=None):
        if group.startswith('18 ') and o.name.startswith(('Intact ','Cut ')):
            node=o.name.split('.')[0].replace(' ','')
            o.hide_viewport=False
        if o.type not in ('MESH','FONT','CURVE') or (o.hide_render and not node):return
        if o.parent and 'hinge' in o.parent.name:return
        if group.startswith('04 ') and abs(world.translation.x)<1.1 and world.translation.z<2.8:return
        if group.startswith('15 ') and 'Bundle' in o.name:node='OfficeCash'+str(int(world.translation.x>-9.66))
        if group=='RoyaleOffice' and o.name in ('Door','Handle','KeyCylinder'):node='ManagerDoor'
        if group.startswith('14 '):
            if o.name in ('Wheel','VaultDoor'):node='ReserveDoor'
            if 'Bundle' in o.name:node=o.name.split('Bundle')[0]+'Cash'+str(int(o.name[-2:])//10)
        if group.startswith('17 ') and o.name.startswith('Cylinder'):node='Cutters'
        if group.startswith('19 ') and o.parent and o.name not in ('Daily Seal','Lemon paper'):return
        if o.get('loot')=='Bullion':node='ReserveGold'+str(round((world.translation.z-.93)/.056))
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
        verts,faces,colors=meshes[node or (-100,int((y+1)//7))]
        n=len(verts)
        if node:
            verts.extend(tuple(v) for v in coords)
        else:verts.extend((v.x-88,v.y+85.5,v.z+.036) for v in coords)
        palette=[color(m) if m else chalk for m in mesh.materials]
        for f in mesh.polygons:
            faces.append(tuple(n+i for i in f.vertices))
            colors.append(palette[f.material_index] if palette else chalk)
        ev.to_mesh_clear()
        if node or group.startswith('14 '):return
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
                drawer=None
                if part.parent and part.parent.name.startswith('Drawer slide'):
                    drawer=('Notes' if part.get('loot') or 'Cash' in part.name else 'Tray')+o.name[-2:]
                bake(part,o.matrix_basis@(part.parent.matrix_basis@part.matrix_basis if part.parent else part.matrix_basis),'station',drawer)
            rect(o.location.x,8.55,.56,2.19,.94,1.12,True)
        elif (group[:2].isdigit() or group.startswith('Royale') or group=='Reserve bullion') and group not in skip:
            bake(o,o.matrix_basis.copy() if not o.parent else o.matrix_world.copy(),group)
    bake(large,large.matrix_world,'Deliveries')
    bake(leaf,leaf.matrix_world,'Deliveries','CourierDoor')
    bundle=scene.objects['WestBundle00']
    for x,y,z,name in [(7.32,17.14,.565,'ManagerCash'),(8.2,26.17,.107,'CourierCash')]:
        for i in range(3):
            for j in range(2):
                m=bundle.matrix_world.copy()
                m.translation=(x+(i-1)*.17,y,z+j*.069)
                bake(bundle,m,'Notes',name+str(j if name=='ManagerCash' else i))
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

def trim_static_joints(tiles):
    """Give each coplanar patch one owner, keeping the smaller trim first."""
    planes = {}
    for key, (verts, faces, colors) in tiles.items():
        if not isinstance(key, tuple) or key[0] != -100:
            continue
        for index, face in enumerate(faces):
            if len(face) != 4:
                continue
            points = [verts[i] for i in face]
            for axis in range(3):
                depth = points[0][axis]
                if any(abs(p[axis]-depth) > .00001 for p in points):
                    continue
                u, v = (axis+1)%3, (axis+2)%3
                xs, ys = ({round(p[a],5) for p in points} for a in (u,v))
                if len(xs)!=2 or len(ys)!=2:
                    continue
                l,r = sorted(xs)
                b,t = sorted(ys)
                if (r-l)*(t-b)<.0001:
                    continue
                a,c,d = points[:3]
                forward = (c[u]-a[u])*(d[v]-a[v]) > (c[v]-a[v])*(d[u]-a[u])
                plane = axis,round(depth,4),forward
                planes.setdefault(plane,[]).append(((r-l)*(t-b), (l,b,r,t), key, index, depth))
                break
    trimmed = 0
    for (axis,_,forward), group in planes.items():
        prior = []
        for _, rect, key, index, depth in sorted(group, key=lambda item:item[0]):
            pieces = [rect]
            for x,y,X,Y in prior:
                if X<=rect[0] or Y<=rect[1] or x>=rect[2] or y>=rect[3]:
                    continue
                result = []
                for l,b,r,t in pieces:
                    left,bottom,right,top = max(l,x),max(b,y),min(r,X),min(t,Y)
                    if left>=right or bottom>=top:
                        result.append((l,b,r,t))
                        continue
                    for part in ((l,b,left,t),(right,b,r,t),(left,b,right,bottom),(left,top,right,t)):
                        if part[2]>part[0] and part[3]>part[1]:
                            result.append(part)
                pieces = result
            prior.append(rect)
            if pieces == [rect]:
                continue
            trimmed += 1
            verts,faces,colors = tiles[key]
            faces[index] = None
            for l,b,r,t in pieces:
                start = len(verts)
                for x,y in ((l,b),(r,b),(r,t),(l,t)):
                    verts.append((depth,x,y) if axis==0 else (y,depth,x) if axis==1 else (x,y,depth))
                ids = tuple(range(start,start+4))
                faces.append(ids if forward else ids[::-1])
                colors.append(colors[index])
    for key,(verts,faces,colors) in tiles.items():
        if isinstance(key,tuple) and key[0]==-100:
            colors[:] = [color for face,color in zip(faces,colors) if face]
            faces[:] = [face for face in faces if face]
    return trimmed

print("Trimmed bank static faces:",trim_static_joints(meshes))
assert trim_static_joints(meshes)==0, "Overlapping bank static faces remain"

"""Read the finished Sundog FBX. Check depth conflicts without a Unity process."""
from pathlib import Path
import argparse
import json
import re
import sys
from collections import Counter

import bpy
import numpy as np
from mathutils import Matrix, Vector
from mathutils.bvhtree import BVHTree

HERE = Path(__file__).resolve().parent
sys.path.insert(0,str(HERE))
sys.dont_write_bytecode = True
from check import OUTPUT, xyz


def read_world(root):
    """Use actual triangles and face swatches, including rotated and bevelled parts."""
    data = json.loads((root/'Layout.json').read_text())
    bpy.ops.wm.read_factory_settings(use_empty=True)
    result = bpy.ops.import_scene.fbx(filepath=str(root/'World.fbx'),use_anim=False)
    assert result=={'FINISHED'}
    nodes = {p['node'] for a in data['actions'] for p in a['parts']}
    objects = {o.name:o for o in bpy.context.scene.objects if o.type=='MESH'}
    assert len(nodes)==37 and nodes<=objects.keys()
    assert all(re.fullmatch(r'ship_\d+',n) for n in objects.keys()-nodes)
    triangles,paints,owners = [],[],{}
    offset = 0
    for name,o in objects.items():
        mesh = o.data
        n = len(mesh.loop_triangles)
        assert n and len(mesh.uv_layers)==1,name
        corners = np.empty(n*3,dtype=np.int32)
        points = np.empty(len(mesh.vertices)*3,dtype=np.float32)
        loop = np.empty(n*3,dtype=np.int32)
        uv = np.empty(len(mesh.loops)*2,dtype=np.float32)
        mesh.vertices.foreach_get('co',points)
        mesh.loop_triangles.foreach_get('vertices',corners)
        mesh.loop_triangles.foreach_get('loops',loop)
        mesh.uv_layers[0].uv.foreach_get('vector',uv)
        # Undo the common exporter's half turn to recover Studio XYZ metres.
        mat = np.asarray(o.matrix_world)
        pts = (points.reshape(-1,3)@mat[:3,:3].T+mat[:3,3]) * [-1,-1,1]
        triangles.append(pts[corners].reshape(-1,3,3))
        assert np.isfinite(uv).all() and (uv>=0).all() and (uv<1).all(),name
        cells = (32*uv.reshape(-1,2)[loop]).astype(int)
        slots = (cells[:,0]+32*cells[:,1]).reshape(-1,3)
        assert np.all(slots==slots[:,:1]),name
        paints.append(slots[:,0])
        if name in nodes:
            owners[name] = slice(offset,offset+n)
        offset += n
    paints = np.concatenate(paints)
    assert set(paints)==set(range(len(data['palette'])))
    world = np.concatenate(triangles)
    assert np.isfinite(world).all()
    return data,world,paints,owners


def cargo_arcs(data,faces,owners):
    """Sweep the imported leaves and their hardware against the real surroundings."""
    low,high = faces.min(axis=1),faces.max(axis=1)
    def tree(triangles):
        points = triangles.reshape(-1,3).tolist()
        return BVHTree.FromPolygons(points,np.arange(len(points)).reshape(-1,3).tolist(),
                                    all_triangles=True)
    count = 0
    for a in data['actions']:
        if not a['label'].endswith(' cargo doors'):
            continue
        for side,part in zip((-1,1),a['parts']):
            node = part['node']
            x,z,y = xyz(part['pivot'])
            pivot = np.array([x,y,z])
            front = a['at']['x']+.067
            middle = a['at']['z']+.424
            leaf = faces[owners[node]]-pivot
            radius = np.linalg.norm(leaf[:,:,:2],axis=2).max()
            extent = np.array([radius,radius,0])
            limit = pivot + [0,0,leaf[:,:,2].max()] + extent
            start = pivot + [0,0,leaf[:,:,2].min()] - extent
            nearby = ((low<=limit)&(high>=start)).all(axis=1)
            for other in a['parts']:
                nearby[owners[other['node']]] = False
            fixed = faces[nearby]
            # Contact with the three hinge straps is required at every pose.
            straps = []
            for h in (.42,1.31,2.14):
                delta = fixed-[front-.011,middle+side*1.09,z+h]
                straps.append((abs(delta)<=[.0701,.0481,.0851]).all(axis=(1,2)))
            assert all(mask.sum()==12 for mask in straps),node
            hinge = np.logical_or.reduce(straps)
            scene = tree(fixed-pivot)
            # Only the flexible centre seal on the left leaf bridges the seam.
            seal = (abs(abs(leaf[:,:,1]+y-middle)-.026)<.0001).all(axis=1)
            assert seal.sum()==(12 if side<0 else 0),node
            angle = part['turn']['y']
            for t in np.linspace(0,angle,2*abs(angle)+1):
                moving = leaf@np.asarray(Matrix.Rotation(-np.deg2rad(t),3,'Z')).T
                assert (side*(moving[~seal,:,1]+y-middle)).min()>0,(node,'seam',t)
                hits = [j for _,j in tree(moving).overlap(scene)]
                assert all(mask[hits].any() for mask in straps),(node,'detached',t)
                assert hinge[hits].all(),(node,'collision',t,fixed[hits][~hinge[hits]][0])
                count += 1
            assert moving[:,:,0].max()+x<front,(node,'not parked outside')
    print(count,'cargo leaf poses clear of neighbouring geometry, all hinges seated.')


def open_parts(data,faces,owners):
    """Apply the Unity part transforms in Studio axes without changing the FBX."""
    def studio(v):
        x,z,y = xyz(v)
        return np.array([x,y,z])
    for action in data['actions']:
        for part in action['parts']:
            section = owners[part['node']]
            if 'slide' in part:
                faces[section] += studio(part['slide'])
            else:
                axis = studio(part['turn'])
                angle = np.linalg.norm(axis)
                assert angle and np.count_nonzero(axis)==1
                rotation = Matrix.Rotation(-np.deg2rad(angle),3,Vector(axis/angle))
                origin = studio(part['pivot'])
                faces[section] = (faces[section]-origin)@np.asarray(rotation).T+origin


def regions(data):
    """A separate search around every loaded shell and its neighbours."""
    count = 0
    for b in data['boxes']:
        if b['name']!='Sealed cargo' and not b['name'].endswith(' floor'):
            continue
        x,z,y = xyz(b['center'])
        length,height,_ = xyz(b['size'])
        z -= height/2
        count += 1
        yield b['name']+str(count), (x-length/2-.22,y-1.31,z-.005), (x+length/2+.20,y+1.31,z+2.69)
    assert count==40
    yield 'Roof rails',(-16.99,-6.4,5.18),(9,-1,7.91)
    yield 'Wheelhouse fittings',(-31.12,-4.68,5.432),(-24.9,4.57,7.82)


def candidates(faces,normals,limit):
    # A ray/triangle intersection test can skip exactly coplanar triangles.
    # Sweep intervals instead, sorted by the dominant axis of each normal.
    low,high = faces.min(axis=1),faces.max(axis=1)
    axis = np.argmax(np.abs(normals),axis=1)
    side = axis + 3*(normals[np.arange(len(faces)),axis]<0)
    for bucket in range(6):
        ids = np.flatnonzero(side==bucket)
        if not len(ids):
            continue
        k = bucket%3
        ids = ids[np.argsort(low[ids,k])]
        stop = np.searchsorted(low[ids,k],high[ids,k]+limit,side='right')
        for start in range(0,len(ids),128):
            first = np.arange(start,min(start+128,len(ids)))
            n = stop[first]-first-1
            a = np.repeat(first,n)
            b = np.arange(len(a))+np.repeat(stop[first]-np.cumsum(n),n)
            a,b = ids[a],ids[b]
            near = ((low[a]<=high[b]+limit)&(low[b]<=high[a]+limit)).all(axis=1)
            if near.any():
                yield a[near],b[near]


def conflicts(faces,limit=.0005):
    # Test both oriented planes. Opposing normals at a proper joint don't
    # compete for the same pixel. Work in metres at the actual FBX precision.
    edges = np.roll(faces,-1,axis=1)-faces
    normals = np.cross(edges[:,0],edges[:,1])
    normals /= np.maximum(np.linalg.norm(normals,axis=1)[:,None],1e-15)
    for a,b in candidates(faces,normals,limit):
        parallel = np.sum(normals[a]*normals[b],axis=1)>.9999999
        a,b = a[parallel],b[parallel]
        depths = np.einsum('ij,ikj->ik',normals[a],faces[b]-faces[a,:1])
        keep = np.max(np.abs(depths),axis=1)<=limit
        a,b = a[keep],b[keep]
        # Separating axes in the face plane. Shared edges and corner contacts
        # have zero overlap and should never be reported as duplicate finishes.
        mask = np.ones(len(a),dtype=bool)
        for left,right in ((a,b),(b,a)):
            for j in range(3):
                normal = np.cross(normals[left],edges[left,j])
                distance = np.einsum('ij,ikj->ik',normal,faces[right]-faces[left,j:j+1])
                mask &= distance.max(axis=1)>np.linalg.norm(normal,axis=1)*.00002
        yield from zip(a[mask],b[mask])


def inspect(data,faces,paints,owners):
    bounds = faces.min(axis=1),faces.max(axis=1)
    seen = set()
    hits = Counter()
    examples = {}
    for area,low,high in regions(data):
        subset = np.flatnonzero(((bounds[0]<=high)&(bounds[1]>=low)).all(axis=1))
        assert len(subset),area
        for i,j in conflicts(faces[subset]):
            a,b = sorted((subset[i],subset[j]))
            if (a,b) in seen:
                continue
            seen.add((a,b))
            codes = tuple(sorted((data['palette'][paints[a]],data['palette'][paints[b]])))
            owner = next((n for n,r in owners.items() if r.start<=a<r.stop or r.start<=b<r.stop),area.split()[0])
            key = (owner,*codes)
            hits[key]+=1
            examples[key] = (faces[a].mean(axis=0).round(4),faces[b].mean(axis=0).round(4))
    print(len(faces),'triangles,',len(owners),'moving assemblies,',len(seen),'overlapping triangle pairs')
    for k,count in hits.most_common(6):
        print(count,k,examples[k])
    return seen


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--report',type=Path,metavar='SHIP_DIRECTORY',
                        help='Measure another payload without enforcing the clean export check.')
    parser.add_argument('--open',action='store_true',help='Also report the fully open pose.')
    args = parser.parse_args(sys.argv[sys.argv.index('--')+1:] if '--' in sys.argv else [])
    data,faces,paints,owners = read_world(args.report or OUTPUT)
    print('Closed, 40 shells plus roof and wheelhouse')
    overlap = inspect(data,faces,paints,owners)
    if args.open:
        if not args.report:
            cargo_arcs(data,faces,owners)
        print('Open, including the hold slider beside H2')
        open_parts(data,faces,owners)
        overlap |= inspect(data,faces,paints,owners)
    if not args.report:
        assert not overlap,'Check cargo for competing finish faces'


if __name__=='__main__':
    main()

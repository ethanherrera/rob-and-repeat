"""Fit the original container panels together for export in the alpha tour."""
from collections import defaultdict
from math import copysign

import bmesh


def islands(bm):
    """Studio batches contain disconnected solids with shared materials."""
    for first in bm.verts:
        if first.tag:
            continue
        solid = [first]
        first.tag = True
        for v in solid:
            for e in v.link_edges:
                other = e.other_vert(v)
                if not other.tag:
                    other.tag = True
                    solid.append(other)
        yield solid


def center(solid):
    return tuple(round(sum(v.co[i] for v in solid)/len(solid),5) for i in range(3))


def shape(mesh, edit):
    bm = bmesh.new()
    bm.from_mesh(mesh)
    bm.normal_update()
    omit = set()
    for solid in islands(bm):
        faces = {f for v in solid for f in v.link_faces}
        edit(solid,faces,omit,*center(solid))
    bmesh.ops.delete(bm,geom=list(omit),context='FACES')
    bm.to_mesh(mesh)
    bm.free()
    mesh.update()


def skin(mesh, covered):
    half = round(max(v.co.x for v in mesh.vertices))
    working = 'open end' in mesh.name
    assert half in (3,6), mesh.name
    def fit(solid,faces,omit,x,y,z):
        if z==1.3 and x>0 and y==0:
            # A full-height rear wall used to share the dark plinth, lid and
            # post planes. End it at those parts instead of layering the colours.
            for v in solid:
                v.co.y = copysign(1.08,v.co.y)
                v.co.z = .138 if v.co.z<1 else 2.47
        elif abs(y)==1.15 and z in (.09,1.3,2.51):
            # Keep the castings proud of the side rails. Leave room for the
            # door skins at the hinge end when both leaves are parked.
            for v in solid:
                if working and x<0 and abs(v.co.y)<1.11:
                    v.co.y = copysign(1.11 if z==1.3 else 1.106,y)
                if z==1.3:
                    v.co.z = .138 if v.co.z<1 else 2.47
                else:
                    if abs(v.co.y)>1.22:
                        v.co.y = copysign(1.242,y)
                    v.co.z = max(.008,min(2.592,v.co.z))
        elif z==1.3 and abs(y)==1.157:
            for v in solid:
                v.co.x = copysign(half-.15,v.co.x)
                v.co.z = .138 if v.co.z<1 else 2.47
        elif z in (.16,2.46) and abs(y)==1.19:
            for v in solid:
                v.co.x = copysign(half-.12,v.co.x)
        elif z==1.3 and abs(y)==1.19:
            # Three exposed faces on each pressed rib. The rails hide both
            # ends, and the folded back is completely inside the side panel.
            omit.update(f for f in faces if abs(f.normal.z)>.9 or f.normal.y*y<0)
            for v in solid:
                if abs(v.co.y)<1.19:
                    v.co.y = copysign(1.188,y)
                v.co.z = .23 if v.co.z<1 else 2.39
        elif z==2.61:
            omit.update(f for f in faces if covered or f.normal.z<-.9)
            for v in solid:
                v.co.z = max(2.6,v.co.z)
    shape(mesh,fit)


def fittings(mesh, covered):
    def fit(solid,faces,omit,x,y,z):
        if z>2.6 and covered:
            omit.update(faces)
        elif z==2.614:
            # The inboard edge used to sit flush with the roof crossover.
            for v in solid:
                v.co.x += copysign(.012,x) if abs(v.co.x)<abs(x) else -copysign(.012,x)
            omit.update(f for f in faces if f.normal.z<-.9)
    shape(mesh,fit)


def fit_interior(code,length,cases,shelves,bin_mesh=None):
    """Keep the full door sweep free, including the reverse side of the pulls."""
    def rack(solid,faces,omit,x,y,z):
        if abs(y)==1.087 and z in (.21,1.355,2.32):
            for v in solid:
                v.co.x = max(v.co.x,-length/2+1.135)
        elif abs(y) in (1.072,1.092) and z in (1.72,1.736):
            for v in solid:
                v.co.y += copysign(.046,y)

    def stack(solid,faces,omit,x,y,z):
        if abs(y)!=.78:
            return
        if code in ('D9','U3') and z==.339 and max(v.co.x for v in solid)-x<.03:
            for v in solid:
                if v.co.z<z:
                    v.co.z = .155
        elif z in (.45,1.03):
            # A taped parcel sits on the floor or the lower carton's band.
            for v in solid:
                if v.co.z<z:
                    v.co.z = .155 if z<1 else .735
        elif code=='H2' and z in (.209,.58,.951):
            # Recess the slatted bin floor between its two end boards.
            for v in solid:
                v.co.x = x+copysign(.4005,v.co.x-x)

    shape(cases,rack)
    shape(shelves,stack)
    if bin_mesh:
        shape(bin_mesh,stack)


def finish(scene):
    # The Studio file links the same skin at multiple heights. Keep those
    # links and only split a family when a higher tier covers the whole roof.
    shells = [o for o in scene.objects if o.type=='MESH' and o.data.name.startswith('ISO ')]
    assert len(shells)==40
    families = defaultdict(lambda: defaultdict(list))
    for o in shells:
        p = o.parent.location
        covered = any((q.parent.location.xy-p.xy).length<.001 and
                      abs(q.parent.location.z-p.z-2.6)<.001 for q in shells)
        tags, = [c for c in o.parent.children if c.type=='MESH'
                 and c.data.name.startswith('End caps, vents and freight tags')]
        families[skin,o.data][covered].append(o)
        families[fittings,tags.data][covered].append(tags)
    for (operation,source),variants in families.items():
        for covered,objects in variants.items():
            mesh = source.copy()
            operation(mesh,covered)
            for o in objects:
                o.data = mesh

    # Keep the non-slip treads a little inside the edge of the steel bridge.
    grate = scene.objects['Ladders | paired roof crossing'].data
    for v in grate.vertices:
        if abs(v.co.z-5.335)<.031 and abs(abs(v.co.x+4)-.75)<.001:
            v.co.x = -4+copysign(.737,v.co.x+4)
    grate.update()

    # Butt the two returns together at U3 without overlapping their top faces.
    rail = scene.objects['U3 | grating and return rails'].data
    for v in rail.vertices:
        if abs(v.co.y+1.02)<.001 and abs(v.co.x+1.50)<.034:
            v.co.y = -1.0735
        if abs(v.co.z-6.269)<.0001:
            v.co.z = 6.277
    rail.update()

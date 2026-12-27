"""Kitefin's movable fittings. Work in Blender's east, north, up coordinates throughout."""
from math import cos, pi, sin

import bpy
from mathutils import Matrix, Vector

from cay import vec


INK, NIGHT, STEEL, PEARL, PAPER = '19243D', '111B2E', '506687', 'FDF6DE', 'FFFDF5'
MINT, LAGOON, CYAN, BLUE = '43E1C7', '058782', '0AB8B9', '0E4773'
SUN, GOLD, RED, ROSE, PLUM = 'FFB128', 'FFE220', 'F34939', 'E93361', '672D58'
SAND, WOOD, WALNUT, CREAM, PINE = 'E5CAA4', 'B56940', '783B32', 'EBD7AC', '205451'
GLASS = '7CCADD'


def paint(code):
    if not isinstance(code, str):
        return code
    m = bpy.data.materials.get('Paint • '+code) or bpy.data.materials.get('Swatch_'+code)
    if not m:
        m = bpy.data.materials.new('Swatch_'+code)
        m.diffuse_color = (*((a/255)**2.2 for a in bytes.fromhex(code)), 1.)
    return m


def frame(x, y, z=0., angle=0.):
    return Matrix.Translation((x, y, z)) @ Matrix.Rotation(angle, 4, 'Z')


def point(transform, p):
    return vec(*(transform @ Vector(p)))


def direction(transform, v):
    return vec(*(transform.to_3x3() @ Vector(v)))


def bounds(transform, center, size):
    # All moving physical barriers are axis aligned, including the north/south pockets.
    return dict(center=point(transform, center),
                size={k: abs(a) for k, a in direction(transform, size).items()})


def rounded(x, y, w, d, r):
    if not r:
        return [(x-w/2, y-d/2), (x+w/2, y-d/2), (x+w/2, y+d/2), (x-w/2, y+d/2)]
    return [(x+i*(w/2-r)+r*cos(pi*(k+l/3)/2), y+j*(d/2-r)+r*sin(pi*(k+l/3)/2))
            for k, (i, j) in enumerate(((1, 1), (-1, 1), (-1, -1), (1, -1))) for l in range(4)]


class Shape:
    """Merge independent solids into a single object for each moving part."""
    def __init__(self):
        self.verts, self.faces, self.colors = [], [], []

    def add(self, vertices, faces, color):
        offset = len(self.verts)
        self.verts.extend(vertices)
        for face in faces:
            self.faces.append(tuple(offset+i for i in face))
            self.colors.append(color)

    def box(self, x, y, z, w, d, h, color, r=0):
        assert min(w, d, h) > 0 and min(w, d) > 2*r
        edge = rounded(x, y, w, d, r)
        n = len(edge)
        sides = [(i, (i+1)%n, (i+1)%n+n, i+n) for i in range(n)]
        self.add([(u, v, k) for k in (z-h/2, z+h/2) for u, v in edge],
                 [tuple(reversed(range(n))), tuple(range(n, 2*n)), *sides], color)

    def tray(self, w, d, bottom, top, wall, color, lining, r=.06, x=0, y=0):
        # A hollow shell with a continuous return lip, lining and recessed bottom.
        outer = rounded(x, y, w, d, r)
        inner = rounded(x, y, w-2*wall, d-2*wall, max(.007, r-wall))
        n = len(outer)
        assert len(inner) == n and top-bottom > wall
        levels = ((outer, bottom), (outer, top), (inner, top), (inner, bottom+wall))
        faces = [(i+s, (i+1)%n+s, (i+1)%n+n+s, i+n+s)
                 for s in (0, n, 2*n) for i in range(n)]
        self.add([(u, v, k) for edge, k in levels for u, v in edge],
                 [tuple(reversed(range(n))), *faces, tuple(range(3*n, 4*n))], color)
        self.colors[-n-1:] = [lining]*(n+1)

    def mesh(self, name):
        mesh = bpy.data.meshes.new(name)
        mesh.from_pydata(self.verts, [], self.faces)
        slots = {}
        for code in dict.fromkeys(self.colors):
            slots[code] = len(mesh.materials)
            mesh.materials.append(paint(code))
        mesh.polygons.foreach_set('material_index', [slots[c] for c in self.colors])
        mesh.update()
        assert len(mesh.polygons) and not mesh.validate(), name
        return mesh

    def build(self, name, transform):
        obj = bpy.data.objects.new(name, self.mesh(name))
        bpy.context.scene.collection.objects.link(obj)
        obj.matrix_world = transform
        return obj


def separate(obj, choose):
    """Route whole disconnected Studio primitives into new leaves, retaining their paint."""
    mesh = obj.data
    roots = list(range(len(mesh.vertices)))

    def find(i):
        while roots[i] != i:
            roots[i] = roots[roots[i]]
            i = roots[i]
        return i

    for edge in mesh.edges:
        a, b = edge.vertices
        roots[find(b)] = find(a)
    groups = {}
    for v in mesh.vertices:
        groups.setdefault(find(v.index), []).append(v.index)
    fixed = Shape()
    mapping = {}
    for indices in groups.values():
        coords = [tuple(mesh.vertices[i].co) for i in indices]
        x, y, z = [(min(axis)+max(axis))/2 for axis in zip(*coords)]
        dst = choose(round(x, 4), round(y, 4), round(z, 4))
        if not dst:
            continue
        if dst is True:
            dst = fixed
        for i, v in zip(indices, coords):
            mapping[i] = (dst, len(dst.verts))
            dst.verts.append(v)
    for p in mesh.polygons:
        if p.vertices[0] in mapping:
            dst = mapping[p.vertices[0]][0]
            dst.faces.append(tuple(mapping[i][1] for i in p.vertices))
            dst.colors.append(mesh.materials[p.material_index])
    return fixed


class Kit:
    def __init__(self, scene, layout):
        self.objects = scene.objects
        self.boxes = layout['boxes']
        self.stops = layout['inspections']
        self.actions = layout['actions'] = []
        self.moving = {}

    def solid(self, name, transform, center, size):
        self.boxes.append(dict(name=name, **bounds(transform, center, size)))

    def action(self, label, kind, transform, handle, index=None, radius=2.):
        act = dict(label=label, kind=kind, at=point(transform, handle), radius=radius, parts=[])
        if index is not None:
            act['inspection'] = index
        self.actions.append(act)
        return act

    def part(self, act, name, shape, transform, *, slide=None, pivot=None, turn=None, box=None):
        assert name not in self.moving and name.isalnum() and name[0].isalpha()
        obj = shape.build(name, transform)
        self.moving[name] = [obj]
        spec = dict(node=name)
        if slide is not None:
            spec['slide'] = direction(transform, slide)
        else:
            spec['pivot'] = point(transform, pivot)
            # Swapping Blender Y/Z reverses handedness. A local hinge vector
            # needs both a basis change and a sign change in Unity.
            spec['turn'] = {k: round(a, 3) for k, a in direction(transform, -Vector(turn)).items()}
            assert sum(bool(a) for a in spec['turn'].values()) == 1, spec
        if box:
            spec['box'] = bounds(transform, *box)
        act['parts'].append(spec)
        return obj

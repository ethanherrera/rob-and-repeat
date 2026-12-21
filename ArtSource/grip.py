"""Build a right glove around KitchenKnife's grip in millimetres, blade along +X."""
import bpy, bmesh
from math import cos, sin, pi
from mathutils import Vector
from pathlib import Path

bpy.ops.wm.read_factory_settings(use_empty=True)
verts, faces, colors = [], [], []
leather, seam, pad, cuff, fabric = '303845','151C26','485362','252C37','344F52'

def tube(points, color, axis=(1,0,0), sides=12):
    """Sweep elliptical sections along the knuckles or forearm."""
    start = len(verts)
    for i,(x,y,z,w,h) in enumerate(points):
        tangent = Vector(points[min(i+1,len(points)-1)][:3])-Vector(points[max(i-1,0)][:3])
        v = tangent.cross(Vector(axis)).normalized()
        u = v.cross(tangent).normalized()
        for j in range(sides):
            a = 2*pi*j/sides
            verts.append(tuple((Vector((x,y,z))+u*w*cos(a)+v*h*sin(a))*.001))
        n = start+i*sides
        if i:
            for j in range(sides):
                a,b = n+j,n+(j+1)%sides
                faces.append((a-sides,b-sides,b,a))
                colors.append(color)
    faces.extend([tuple(range(start,start+sides)),tuple(range(n,n+sides))])
    colors.extend([color,color])

# Palm, heel of the hand and a reinforced cuff.
tube([(-76,-22,-21,29,27),(-47,-22,-12,33,34),(-20,-23,-5,29,36),
      (14,-22,-3,25,34),(36,-21,-4,19,28),(45,-20,-8,10,17)],leather,(0,1,0))
# Four curled fingers with separate padded sections and a recessed joint.
for x,r in [(-37,10),(-15,11),(8,11.5),(32,11.5)]:
    tube([(x,-32,-7,r,13),(x,-20,-22,r,14),(x,0,-25,r,12),
          (x,17,-18,r,12),(x,22,-5,r,11),(x,20,7,r-1,10),(x,13,13,r-3,7)],seam)
    tube([(x,-17,-23,r+.4,14),(x,0,-26,r+.4,13),(x,14,-20,r,13)],leather)
    tube([(x,16,-19,r,12),(x,22,-8,r,12),(x,22,0,r-1,11)],leather)
    tube([(x,22,2,r-1,11),(x,19,10,r-1,10),(x,12,15,r-3,6)],pad)
# Thumb crosses the curled fingers toward the blade bolster.
tube([(-45,-15,3,23,22),(-32,0,13,19,21),(-17,17,19,16,17),
      (3,27,19,14,15),(19,30,13,13,14),(32,29,7,11,12),(37,26,5,7,8)],leather,(0,0,1))
tube([(3,28,20,14,15),(16,31,15,13,15),(28,31,10,11,13),(35,29,7,8,9)],pad,(0,0,1))

def export_part(name):
    mesh=bpy.data.meshes.new(name)
    mesh.from_pydata(verts,[],faces)
    palette=list(dict.fromkeys(colors))
    for code in palette:
        mat=bpy.data.materials.get('Swatch_'+code) or bpy.data.materials.new('Swatch_'+code)
        mat.diffuse_color=tuple((v/255)**2.2 for v in bytes.fromhex(code))+(1,)
        mesh.materials.append(mat)
    for poly,code in zip(mesh.polygons,colors):
        poly.material_index=palette.index(code)
    bm=bmesh.new()
    bm.from_mesh(mesh)
    bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces))
    bm.to_mesh(mesh)
    bm.free()
    obj=bpy.data.objects.new(name,mesh)
    bpy.context.collection.objects.link(obj)
    verts.clear()
    faces.clear()
    colors.clear()

export_part('RightGrip')
# Separate at the wrist so the sleeve can follow a moving elbow.
tube([(-62,-22,-15,30,28),(-80,-23,-22,33,31),(-97,-25,-30,34,33)],cuff,(0,1,0))
tube([(-77,-23,-21,34,32),(-83,-24,-24,35,33)],seam,(0,1,0))
tube([(-89,-25,-27,39,39),(-99,-25,-31,44,43),(-110,-25,-35,42,41),
      (-125,-26,-40,48,47),(-149,-27,-48,46,45),(-220,-34,-76,56,54),(-510,-50,-188,69,67)],fabric,(0,1,0))
export_part('Sleeve')
out=Path(__file__).resolve().parents[1]/'Assets/Resources/RightGrip.fbx'
bpy.ops.export_scene.fbx(filepath=str(out),object_types={'MESH'},axis_forward='-Z',axis_up='Y',
                         bake_anim=False,apply_scale_options='FBX_SCALE_UNITS',use_triangles=True)

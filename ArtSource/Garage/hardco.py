"""Hard Co. master artwork. Outlines are shared between SVG and the enamel plate."""
from pathlib import Path
navy='122831';amber='FFB22D';ivory='FFF3D9'
shapes=[]
def shape(color,*paths):
 shapes.append((color,[[tuple(map(float,p.split(','))) for p in path.split()] for path in paths]))
shape(amber,'62,4 112,32 112,90 62,118 12,90 12,32',
 '32,38 50,28 50,52 74,52 74,28 92,38 92,84 74,94 74,70 50,70 50,94 32,84')
shape(ivory,'136,22 156,22 156,51 174,51 174,22 194,22 194,100 174,100 174,69 156,69 156,100 136,100')
shape(ivory,'202,100 218,22 251,22 267,100 246,100 244,86 225,86 223,100','228,69 241,69 236,40 233,40')
shape(ivory,'275,22 321,22 333,34 333,63 323,73 337,100 314,100 303,76 295,76 295,100 275,100','295,39 310,39 313,42 313,56 310,59 295,59')
shape(ivory,'344,22 388,22 403,37 403,85 388,100 344,100','364,40 378,40 383,45 383,77 378,82 364,82')
shape(ivory,'431,22 458,22 466,30 466,42 451,42 451,36 449,34 440,34 438,36 438,63 440,65 449,65 451,63 451,56 466,56 466,69 458,77 431,77 423,69 423,30')
shape(ivory,'481,22 509,22 517,30 517,69 509,77 481,77 473,69 473,30','490,34 500,34 502,36 502,63 500,65 490,65 488,63 488,36')
shape(ivory,'524,63 538,63 538,77 524,77')
shape(amber,'423,87 538,87 531,100 423,100')
def svg(path,mark=False,plate=False):
 w=124 if mark else 550
 pad=20 if plate else 0
 art=[f'<svg xmlns="http://www.w3.org/2000/svg" viewBox="{-pad} {-pad} {w+2*pad} {122+2*pad}" role="img" aria-label="Hard Co.">']
 if plate:art.append(f'<rect x="-20" y="-20" width="{w+40}" height="162" rx="12" fill="#{navy}"/>')
 for color,paths in shapes[:1] if mark else shapes:
  if not plate and color==ivory:color=navy
  d=''.join('M'+' '.join('%g,%g'%p for p in pts)+'Z' for pts in paths)
  art.append(f'<path fill="#{color}" fill-rule="evenodd" d="{d}"/>')
 Path(path).write_text('\n'.join(art+['</svg>']))
if __name__=='__main__':
 svg('HardCo.svg');svg('HardCo-Mark.svg',True);svg('HardCo-Badge.svg',plate=True)

def badge(width,front,height,finish):
    """Place the mark on a front-facing plate. Preserve counters as real holes."""
    import bpy
    from math import pi
    for color,paths in shapes:
        curve=bpy.data.curves.new('Hard Co.','CURVE')
        curve.dimensions='2D'
        curve.fill_mode='BOTH'
        for points in paths:
            outline=curve.splines.new('POLY')
            outline.points.add(len(points)-1)
            for p,(x,y) in zip(outline.points,points):
                p.co=((x-275)*width/550,(61-y)*width/550,0,1)
            outline.use_cyclic_u=True
        obj=bpy.data.objects.new('Enamel',curve)
        bpy.context.collection.objects.link(obj)
        bpy.ops.object.select_all(action='DESELECT')
        obj.select_set(True)
        bpy.context.view_layer.objects.active=obj
        obj.location=(0,front,height)
        obj.rotation_euler.x=pi/2
        bpy.ops.object.convert(target='MESH')
        finish(obj,color)

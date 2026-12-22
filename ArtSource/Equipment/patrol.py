import random
"""Build both officer appearances. Run from Unity root with blender -b -P ArtSource/Equipment/patrol.py."""
from pathlib import Path
import bpy, sys
women = "--women" in sys.argv
from math import pi,sin,cos,radians as rad
from mathutils import Vector as V,Euler,Matrix
root=Path(__file__).resolve().parents[2]
helpers=(root/'ArtSource/Garage/build.py').read_text()
exec(helpers[helpers.index('bpy.ops.wm.read_factory_settings'):helpers.index('# Empty single bay')])
navy='1A304D';blue='315477';trim='517698';gold='F0B946';black='101C28';metal='8DABB2';hair='352C2A'
def badge(x,y,z,r):
    cylinder(x,y,z,r,.007,gold,6,'Y')
    cylinder(x,y-.005,z,.55*r,.006,navy,6,'Y')
    cylinder(x,y-.009,z,.29*r,.004,gold,6,'Y')
def uniform():
    box(0,0,.843,.49,.3,.136,black,.024)
    box(0,-.161,.846,.122,.023,.078,metal,.009)
    for s in [-1,1]:
        box(.237*s,-.056,.815,.105,.193,.211,black,.016)
        box(.237*s,-.151,.851,.097,.023,.065,steel,.007)
    box(0,0,1.131,.484,.324,.52,blue,.048)
    box(0,-.173,1.143,.048,.022,.42,navy,.008)
    for s in [-1,1]:
        box(s*.126,-.17,1.136,.134,.022,.102,navy,.006)
        box(s*.126,-.186,1.173,.138,.01,.03,trim)
        box(s*.075,-.167,1.354,.142,.034,.079,navy,.008,(0,-s*25,0))
    badge(.12,-.188,1.265,.049)
    box(-.123,-.184,1.242,.12,.018,.029,gold)
    box(-.19,-.182,1.313,.07,.056,.098,black,.01)
    for i in range(3):box(-.19,-.211,1.324-.013*i,.047,.005,.005,steel)
    rod((-.202,-.18,1.35),(-.222,-.18,1.46),.009,black)
    box(.236,-.138,.79,.109,.132,.157,black,.016)
    group('Uniform',(0,0,.88))
    box(.237,-.166,.901,.068,.127,.061,gold,.009)
    box(.237,-.092,.916,.069,.102,.048,black,.005)
    box(.237,-.181,.838,.051,.05,.083,gold,.004)
    group('StunGun',(.237,-.166,.901))
def officer(skin,tag):
    box(0,0,1.411,.185,.19,.145,skin,.03)
    if women:
        box(0,-.017,1.656,.334,.347,.326,skin,.064)
        box(0,-.028,1.543,.257,.315,.197,skin,.049)
        box(0,.104,1.633,.346,.151,.278,hair,.043)
        for s in [-1,1]:
            box(s*.154,-.088,1.691,.053,.183,.166,hair,.019,(0,-s*10,0))
            box(s*.151,-.174,1.705,.054,.046,.135,hair,.017,(0,s*13,0))
            box(s*.173,.019,1.57,.06,.134,.177,hair,.024,(0,s*9,0))
            box(s*.073,-.206,1.646,.086,.008,.009,black,.002,(0,s*5,0))
            box(s*.179,-.068,1.555,.02,.025,.021,metal,.006)
        box(-.048,-.182,1.729,.192,.051,.056,hair,.017,(0,-11,0))
        if tag=='A':
            box(0,.202,1.587,.212,.183,.193,hair,.06)
        else:
            for i in range(3):
                box(.017*(-1)**i,.208,1.625-i*.078,.115,.126,.119,hair,.032,(0,12*(-1)**i,0))
    else:
        box(0,-.017,1.627,.352,.347,.382,skin,.065)
    for s in [-1,1]:
        box(.18*s,-.026,1.595,.052,.083,.091,skin,.018)
        box(.077*s,-.193,1.622,.072,.014,.046,white,.008)
        box(.072*s,-.202,1.623,.034,.01,.042,black,.005)
        box(.076*s,-.196,1.673,.108,.016,.011 if women else .019,hair,.005,(0,-s*8,0))
    box(0,-.209,1.575,.052,.059,.068,skin,.01)
    box(0,-.194,1.508,.104,.011,.014,"76373C" if women else hair,.004)
    box(0,.034,1.743,.369,.323,.16,hair,.04)
    cylinder(0,-.01,1.82,.225,.136,navy,12,r2=.249,b=.019)
    cylinder(0,-.01,1.778,.23,.037,black,12)
    box(0,-.218,1.759,.351,.138,.034,navy,.016)
    badge(0,-.248,1.83,.043)
    if not women and tag=='B':box(0,-.193,1.535,.125,.013,.027,hair,.006)
    group('Head'+tag,(0,0,1.435))
    for s,k in [(-1,'L'),(1,'R')]:
        box(.316*s,-.024,.957,.132,.169,.25,skin,.028,(-10,0,0))
        box(.315*s,-.06,.775,.134,.16,.167,black,.029)
        box(.27*s,-.118,.79,.062,.087,.103,black,.016)
        box(.31*s,-.05,.899,.151,.177,.048,black,.012)
        group('Forearm'+k+tag,(s*.312,0,1.09))
uniform()
for s,k in [(-1,'L'),(1,'R')]:
    x=s*.121
    box(x,0,.657,.204,.228,.39,navy,.036)
    box(x+s*.092,0,.64,.048,.165,.144,blue,.01)
    group('Thigh'+k,(x,0,.82))
    box(x,-.045,.091,.194,.346,.172,black,.038)
    box(x,-.054,.034,.2,.353,.06,black,.018)
    box(x,0,.342,.176,.209,.427,navy,.03)
    box(x,.002,.166,.186,.22,.068,steel,.015)
    group('Shin'+k,(x,0,.49))
    box(.29*s,0,1.225,.174,.241,.312,blue,.036,(0,-s*7,0))
    box(.312*s,0,1.096,.176,.245,.042,navy,.006)
    box(.295*s,-.123,1.263,.11,.012,.034,gold,.006)
    group('Sleeve'+k,(.29*s,0,1.34))
officer('995C40','A')
if women: hair='763A26'
officer('D79866','B')
sc.cursor.location=(0,0,0)
bpy.ops.object.select_all(action='SELECT')
bpy.ops.export_scene.fbx(filepath=str(root/'Assets/Resources'/('PatrolOfficerWoman.fbx' if women else 'PatrolOfficer.fbx')),object_types={'MESH'},axis_forward='-Z',axis_up='Y',apply_scale_options='FBX_SCALE_UNITS',use_triangles=True,bake_anim=False)

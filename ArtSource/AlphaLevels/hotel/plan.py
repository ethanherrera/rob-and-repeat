"""Set the annotated Maravelle plan from orthographic Blender plates and layout metres."""
from math import cos, hypot, sin
from pathlib import Path
import json
import os

from PIL import Image, ImageDraw, ImageFont

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[2]
FONTS = Path(os.environ.get('MARAVELLE_FONTS', ROOT.parent/'Rob and Repeat Studio/fonts'))
DATA = json.loads((ROOT/'Assets/AlphaLevels/hotel/Layout.json').read_text())
OUT = ROOT/'ArtSource/FloorPlans/AlphaHotel.png'
WALKS = {v['name']: [(p['x'],p['z']) for p in v['points']] for v in DATA['walks']}
INK, DEEP, LINE = '#09252D', '#041A22', '#30616A'
PAPER, MUTED, GOLD = '#FFF5DE', '#AFD0CD', '#FFD278'
LIFT, STAIRS = '#72F6DD', '#FF997D'
canvas = Image.new('RGB', (3040, 2932), INK)
draw = ImageDraw.Draw(canvas)


def text(x, y, words, size, color=PAPER, heavy=False, anchor='lm'):
    face = ImageFont.truetype(str(FONTS / ('Barlow-ExtraBold.ttf' if heavy else
                                        'Barlow-SemiBold.ttf')), size)
    draw.text((x, y), words, fill=color, font=face, anchor=anchor)


def pin(x, y, n, r=21):
    draw.ellipse((x-r-2, y-r-2, x+r+2, y+r+2), fill=DEEP)
    draw.ellipse((x-r+1, y-r+1, x+r-1, y+r-1), fill=GOLD)
    text(x, y-1, str(n), r+3, DEEP, True, 'mm')


def tag(point, words, color=PAPER, size=26):
    x, y = point
    f = ImageFont.truetype(str(FONTS/'Barlow-ExtraBold.ttf'), size)
    hw = round(draw.textlength(words, font=f)/2)+13
    h = round(size*.83)
    draw.rounded_rectangle((x-hw, y-h, x+hw, y+h), 7, fill=INK, outline=color, width=2)
    draw.text((x,y-1), words, fill=color, font=f, anchor='mm')


def lane(points, color, dotted=False):
    if dotted:
        for (x,y),(u,v) in zip(points,points[1:]):
            n = max(1, round(hypot(u-x,v-y)/19))
            for j in range(n+1):
                a, b = x+(u-x)*j/n, y+(v-y)*j/n
                draw.ellipse((a-7,b-7,a+7,b+7), fill=DEEP)
                draw.ellipse((a-4,b-4,a+4,b+4), fill=color)
    else:
        for width, tone in ((12,DEEP), (6,color)):
            draw.line(points, fill=tone, width=width, joint='curve')


def arrow(x,y,angle):
    shape = [(x+cos(a+angle)*r, y+sin(a+angle)*r)
             for r,a in ((22,0),(17,2.39),(9,3.14159),(17,-2.39))]
    draw.polygon(shape, fill=PAPER, outline=DEEP, width=2)


def header():
    text(80,54,'ROB & REPEAT     /     EXPLORATION ALPHA',27,GOLD,True)
    text(77,124,'THE MARAVELLE',85,PAPER,True)
    text(964,74,'Four floors, each 24 × 16 m',35,PAPER,True)
    text(964,126,'The glass lift serves every floor. The stairs connect adjacent floors.',28,MUTED)
    lane([(2007,69),(2088,69)],LIFT)
    text(2110,67,'Lift route',28,PAPER,True)
    lane([(2007,127),(2088,127)],STAIRS,True)
    text(2110,125,'Stair route',28,PAPER,True)
    pin(2403,69,1,19)
    text(2438,67,'Inspect a fixture',28,PAPER,True)
    text(2382,125,'No pickups or NPCs',27,MUTED)
    text(2910,55,'N',32,PAPER,True,'mm')
    draw.line((2910,92,2910,145),fill=PAPER,width=4)
    arrow(2910,93,-1.5708)
    draw.line((80,193,2960,193),fill=LINE,width=3)


ROOMS = [
    [(-9.15,13.8,'Porter'), (2.39,13.74,'Coat check'), (-9.44,8.68,'Reception'),
     (-7.83,3.15,'Lounge'), (1.46,5.53,'Lobby'), (8.85,6.21,'Housekeeping'),
     (0,-1.9,'Main entrance'), (9.13,-1.9,'Service door'), (0,17.03,'Waterfront walk')],
    [(-9.81,13.43,'Reading nook'), (3.34,14.28,'Lounge'), (.79,10.77,'Guest corridor'),
     (-8.76,2.46,'Palm 101'), (-2.15,5.82,'Hibiscus 102'), (2.93,3.51,'Blue 103'),
     (9.05,4.82,'Laundry')],
    [(-7.54,3.58,'Library'), (-1.12,3.56,'Bedroom'), (10.57,5.24,'Pantry'),
     (8.69,1.64,'Spa'), (.53,10.76,'Gallery'), (3.48,14.18,'Private lounge')],
    [(-3.93,4.54,'Rooftop pool'), (6.91,3.81,'Sun deck'), (3.02,14.09,'Cabana'),
     (-10.22,13.28,'Towels'), (-.12,10.81,'Terrace')]]
ROUTES = [
    (['Crosswalk to luggage','Luggage to lift'],['Service entrance','Crossing to side door']),
    (['Guest lift to Palm 101','Adjoining suites'],['Guest landing to Blue 103','Laundry']),
    (['Penthouse lift to safe'],['Pantry to library','Pantry to spa']),
    (['Roof lift to cabana'],['Poolside','South pool deck','West pool deck'])]


def plan(level, left, top, legend, start):
    code = 'G1PR'[level]
    label = ['Lobby and waterfront', 'Guest rooms', 'Penthouse', 'Pool terrace'][level]
    scale = 40 if level == 0 else 56
    cx = left+700
    floor_y = 4.75 if level == 0 else 8
    plate = Image.open(HERE/'.plates'/f'plate{level}.png').convert('RGBA')
    if level == 0:
        plate = plate.resize((33*scale, 28*scale), Image.Resampling.LANCZOS)
    assert plate.size == ((1320,1120) if level == 0 else (1400,952))
    card_top = top+79
    origin_y = card_top+plate.height/2+scale*floor_y

    def pt(x,y):
        return round(cx+scale*x), round(origin_y-scale*y)

    draw.rounded_rectangle((left,top,left+62,top+59),radius=7,fill=GOLD)
    text(left+31,top+26,code,42,DEEP,True,'mm')
    text(left+88,top+25,label,48,PAPER,True)
    text(left+952,top+27,('Ground level' if not level else f'+{3.6*level:.1f} m'),
         30,MUTED,True,'rm')
    length = 5*scale
    x = left+1396-length
    y = top+36
    draw.line((x,y,x+length,y),fill=PAPER,width=4)
    for t in range(6):
        draw.line((x+t*scale,y-12 if t in (0,5) else y-6,x+t*scale,y+4),fill=PAPER,width=3)
    text(x-20,top+27,'5 m',26,PAPER,True,'rm')
    canvas.paste(plate,(cx-plate.width//2,card_top),plate)
    for i, routes in enumerate(ROUTES[level]):
        for name in routes:
            lane([pt(*p) for p in WALKS[name]], (LIFT,STAIRS)[i], bool(i))
    for x,y,words in ROOMS[level]:
        tag(pt(x,y),words, size=24 if not level else 26)
    tag(pt(-4.5,13.96), 'Glass lift', LIFT)
    tag(pt(9,13.96), 'Stairs', STAIRS)
    if level == 0:
        sx,sy = pt(DATA['spawn']['x'], DATA['spawn']['z'])
        arrow(sx,sy,-1.5708)
        text(sx+35,sy,'Start',30,PAPER,True)
    if level == 1:
        tag(pt(-5.616,4.094), 'Adjoining',LIFT,21)
    fixtures = [p for p in DATA['inspections'] if int(p['at']['y']/3.6)==level]
    for i, p in enumerate(fixtures):
        number = start+i
        pin(*pt(p['at']['x'],p['at']['z']),number)
        x,y = left+29+467*(i%3), legend+54*(i//3)
        pin(x,y,number,18)
        text(x+33,y-1,p['label'],27)
    return start+len(fixtures)


header()
index = plan(0,80,240,1476,1)
index = plan(1,1560,240,1320,index)
draw.line((1560,1473,2960,1473),fill=LINE,width=2)
text(1564,1510,'OPEN CONNECTIONS',24,GOLD,True)
text(1564,1554,'Walk between Palm 101 and Hibiscus 102 through the adjoining door.',28,MUTED)
text(1564,1590,'The service entrance and main entrance both lead back to the crossing.',28,MUTED)
draw.line((80,1630,2960,1630),fill=LINE,width=3)
index = plan(2,80,1676,2754,index)
index = plan(3,1560,1676,2754,index)
text(1564,2826,'Walk around the pool on all four sides. The water is outside the walking route.',28,MUTED)
assert index == len(DATA['inspections'])+1
draw.line((80,2872,2960,2872),fill=LINE,width=2)
text(80,2901,'MARAVELLE     /     HOTEL',23,GOLD,True)
text(2960,2901,'Plans face north. Heights are measured from the lobby floor.',23,MUTED,False,'rm')
canvas.save(OUT, dpi=(180,180))
print(OUT, canvas.size, len(DATA['inspections']), 'pins')

"""Annotate the two orthographic Blender renders with the exported tour positions."""
from functools import lru_cache
import json
from math import dist
from pathlib import Path

from PIL import Image, ImageDraw, ImageFont

HERE = Path(__file__).resolve().parent
STILLS = HERE / ".stills"
FONTS = Path.home() / "projects/Rob and Repeat Studio/fonts"
tour = json.loads((HERE.parents[2] / "Assets/Resources/AlphaLevels/train/Layout.json").read_text())
inspections = {p["label"]: p["at"] for p in tour["inspections"]}
ladders = [p["at"] for p in tour["links"][::2]]
bays = [w["points"][-1] for w in tour["walks"] if w["name"].startswith("Cover ")]
navy, panel, line = "#0C2027", "#14323B", "#34545E"
cream, silver, mint, brass, blue = "#FFF1D9", "#BCD4DB", "#73EDC2", "#FFCA72", "#99D5FF"
L, R = 112, 3184
art = Image.new("RGB", (3296, 2944), navy)
draw = ImageDraw.Draw(art)


@lru_cache(None)
def font(size, style="bold"):
    name = {"bold": "Barlow-ExtraBold", "text": "Barlow-SemiBold",
            "display": "BarlowCondensed-ExtraBoldItalic"}[style]
    return ImageFont.truetype(str(FONTS / (name + ".ttf")), size)


def text(x, y, message, size, color=cream, style="bold", anchor="lm"):
    draw.text((x, y), message, fill=color, font=font(size, style), anchor=anchor)


def tag(x, y, title, color, size=32):
    half = draw.textlength(title, font=font(size)) / 2 + 15
    draw.rounded_rectangle((x-half, y-24, x+half, y+24), 9, navy, color, 2)
    text(x, y-2, title, size, color, anchor="mm")


def dot(x, y, color, radius=12):
    draw.ellipse((x-radius, y-radius, x+radius, y+radius), color, navy, 4)


def cover(x, y):
    # A shield distinguishes each crouch position from the fixture dots.
    draw.polygon([(x-15, y-12), (x, y-16), (x+15, y-12), (x+14, y+4),
                  (x+10, y+11), (x, y+18), (x-10, y+11), (x-14, y+4)], blue, navy, 4)


def ladder(x, y):
    draw.rounded_rectangle((x-19, y-23, x+19, y+23), 7, navy, mint, 2)
    for dx in (-8, 8):
        draw.line((x+dx, y-14, x+dx, y+14), mint, 3)
    for dy in (-9, 0, 9):
        draw.line((x-8, y+dy, x+8, y+dy), mint, 3)


def entrance(x, y):
    draw.polygon([(x-22,y+10), (x,y-15), (x+22,y+10), (x+11,y+19),
                  (x,y+6), (x-11,y+19)], mint, navy, 3)


def path(points, color=mint):
    for a, b in zip(points, points[1:]):
        length = dist(a, b)
        for start in range(0, round(length), 32):
            ends = [tuple(m+(n-m)*t/length for m, n in zip(a, b))
                    for t in (start, min(length, start+19))]
            draw.line(ends, navy, 10)
            draw.line(ends, color, 5)


def paste(img, xy):
    art.paste(img, xy, img.getchannel("A") if img.mode == "RGBA" else None)


# The same type family, enamel colors and car numbers as the Studio study.
text(L, 69, "VESPER RANGE RAILWAY", 37, brass)
text(L-4, 155, "COPPERLARK", 135, cream, "display")
text(930, 92, "Board the dining car at Bellwick. Crouch between seats for cover from both ends.", 47)
path([(932, 177), (1030, 177)])
text(1050, 174, "Walking route", 37, silver, "text")
entrance(1380, 175)
text(1421, 174, "Board here", 37, silver, "text")
ladder(1698, 176)
text(1740, 174, "Roof ladder", 37, silver, "text")
dot(2042, 176, brass, 16)
text(2075, 174, "Inspect", 37, silver, "text")
cover(2291, 176)
text(2323, 174, "Crouch cover", 37, silver, "text")
for i in range(5):
    draw.rectangle((R-320+i*64, 164, R-256+i*64, 182), cream if i%2 == 0 else line)
text(R-342, 172, "5 m", 34, cream, anchor="rm")

cars = ("Observation", "Dining", "Sleeper", "Parlor", "Baggage", "E-17 engine")
stations = ("Bellwick", "Bellwick", "Pine Arch", "Glasswater", "Crown Pass")
cutaway = Image.open(STILLS / "cutaway.png")
assert cutaway.size == (6144, 864)
for row, top in enumerate((409, 1449)):
    left = -24+row*48
    cy = top+160

    def point(x, z):
        return (round(L+(x-left)*64), round(cy-z*64))

    def mark(label, short, above=True, shift=0, tint=brass, yoff=None):
        pos = inspections.pop(label)
        x, y = point(pos["x"], pos["z"])
        tx, ty = x+shift, cy+(yoff if yoff is not None else (-199 if above else 151))
        draw.line((x,y,tx,ty), navy, 8)
        draw.line((x,y,tx,ty), tint, 4)
        dot(x, y, tint, 12)
        tag(tx, ty, short, tint)

    draw.line((L, top-171, R, top-171), line, 3)
    draw.rounded_rectangle((L, top-2, R, top+864), 17, panel)
    paste(cutaway.crop((row*3072, 0, (row+1)*3072, 864)), (L, top))
    for col in range(3):
        i = row*3+col
        x = L+1024*col
        text(x+8, top-111, f"0{i+1}", 55, brass, "display")
        text(x+91, top-111, cars[i].upper(), 62, cream, "display")
        if col:
            draw.line((x-18, top-135, x-18, top-80), line, 3)
        if i < 5:
            tx, ty = point(i*16-16+1.21, -8.75)
            tag(tx, ty, stations[i].upper(), cream, 37)

    # Every bright, dashed segment follows the centre of a walkable aisle.
    if row == 0:
        hall = [(-22.56,0),(9.22,0),(9.22,-1.04),(22.78,-1.04),(22.78,0),(24,0)]
        for cx in (11.92,16,20.08):
            path([point(cx,-1.04), point(cx,.23)])
        start = point(tour["spawn"]["x"], tour["spawn"]["z"])
        path([start, point(-6.56,-3.43), point(-6.56,-3)])
        dot(*start, mint, 18)
        tag(start[0]-95, start[1], "START", mint)
    else:
        hall = [(24,0),(68.276,0)]
    path([point(*p) for p in hall])
    path([point(max(left,-22.56),-3), point(min(left+48,55),-3)])
    for i in range(row*3, min(row*3+3,5)):
        hx = ladders[i]["x"]
        door = hx-.09
        path([point(door,-3), point(door,0)])
        entrance(*point(door,-1.93))
        ladder(*point(hx,1.35))
        sx = i*16-16-2.243
        path([point(sx,-3), point(sx,-8.6)])
    for bay in bays:
        if left <= bay["x"] < left+48:
            cover(*point(bay["x"], bay["z"]))
    if row == 0:
        mark("Bar hatbox", "Hatbox")
        mark("Dining duffle", "Duffle", False, 88)
        mark("Pantry cupboards", "Cupboards", False, -16)
        mark("Cabin 1 tool case", "C1   Tool case", shift=68)
        mark("Cabin 2 vanity case", "C2   Vanity", shift=-31)
        mark("Cabin 3 silk trunk", "C3   Silk trunk")
        for cabin in (2, 3):
            mark(f"Cabin {cabin} berth drawer", "Drawer", False, -56)
        for car in ("Observation", "Dining"):
            mark(car + " parcel stand", "Parcels", False, -35, yoff=469)
        text(R-120, cy+529, "NEXT", 31, silver, anchor="mm")
        text(R-120, cy+582, "04   Parlor", 40, mint, anchor="mm")
    else:
        mark("Parlor trolley", "Trolley")
        mark("Blue 7", "BLUE 7", tint=blue)
        mark("Rear window rack", "Rack", shift=24)
        mark("Forward window rack", "Rack")
        mark("Front luggage rack", "Rack")
        mark("Rear platform rack", "Rack", False, 15)
        mark("Forward platform rack", "Rack", False, -20)
        mark("Mail cart", "Mail cart", False)
        mark("Strongbox", "Strongbox", False, 35)
        mark("Crew case", "Crew case")
        paste(Image.open(STILLS / "Blue7.png"), (R-905, top+360))
        text(R-905, top+323, "BLUE 7", 42, blue)
        text(R-105, top+323, "Car 04   Parlor window", 36, silver, "text", "rm")

assert not inspections, inspections
draw.line((L, 2350, R, 2350), line, 3)
text(L, 2426, "ROOF ACCESS", 74, cream, "display")
text(R, 2425, "Five ladders reach the catwalk. Four bridges lead to the striped barrier.", 41,
     silver, "text", "rm")
roof = Image.open(STILLS / "roof.png")
assert roof.size == (3072, 160)
paste(roof.crop((0,0,3072,145)), (L, 2541))
path([(L+48,2621), (L+2530,2621)])
for i, title in enumerate(cars):
    text(L+256+i*512, 2504, title, 39, cream if i < 5 else silver, anchor="mm")
    if i < 5:
        ladder(round(L+32*(24+ladders[i]["x"])), 2587)
        if i < 4:
            x = L+512*(i+1)
            draw.line((x,2650,x,2728), mint, 3)
            tag(x, 2736, "Bridge " + str(i+1), mint, 30)
tag(L+2808, 2736, "Fan deck closed", silver, 30)
draw.line((L,2805,R,2805), line, 3)
for x, dims, text_ in ((L, "95 m", "train length"), (740, "15 × 3.8 m", "coach body"),
                       (1590, "1 m", "between cars"), (2240, "16 × 4.37 m", "platform bay")):
    text(x, 2870, dims, 49, brass)
    text(x+draw.textlength(dims,font=font(49))+20, 2872, text_, 38, silver, "text")
art.save(HERE.parents[1] / "FloorPlans/AlphaTrain.png", compress_level=8)

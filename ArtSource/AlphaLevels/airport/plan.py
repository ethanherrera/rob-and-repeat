"""Annotate the native north-up Blender cutaway with floor openings and Unity targets."""
from base64 import b64encode
from html import escape
import json
import os
from pathlib import Path
import subprocess
from tempfile import TemporaryDirectory

from cay import passages

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[2]
ART = HERE.parents[1]
LAYOUT = json.loads((ROOT/'Assets/Resources/AlphaLevels/airport/Layout.json').read_text())
PLAN = ART / 'FloorPlans/AlphaAirport.png'
W, H, HEADER = 3000, 1525, 182
INK, PAPER, GOLD, CORAL, MINT = '#112637', '#fff4d8', '#ffb52a', '#c33f26', '#5df2ce'
svg = [f'<svg xmlns="http://www.w3.org/2000/svg" xmlns:xlink="http://www.w3.org/1999/xlink" '
       f'width="{W}" height="{H+HEADER}" font-family="Barlow ExtraBold" fill="{PAPER}">']
put = svg.append


def xy(x, z):
    return W/2+(x-21.75)*25, HEADER+H/2+(9.25-z)*25


def text(x, y, label, size, fill=PAPER, anchor='middle', attrs=''):
    put(f'<text x="{x}" y="{y}" text-anchor="{anchor}" font-size="{size}" fill="{fill}" '
        f'{attrs}>{escape(label)}</text>')


def rect(x, y, w, h, color=INK, radius=0):
    put(f'<rect x="{x}" y="{y}" width="{w}" height="{h}" rx="{radius}" fill="{color}"/>')


def label(x, z, title, width, size=24, fill=INK, color=PAPER):
    u, v = xy(x, z)
    rect(u-width/2, v-size*.84+3, width, size*1.68, '#00000050', 6)
    rect(u-width/2, v-size*.84, width, size*1.68, fill, 6)
    text(u, v+size*.34, title, size, color)


def marker(u, v, scale=1):
    put(f'<g transform="translate({u} {v}) scale({scale})">'
        f'<circle cy="1" r="10" fill="{INK}"/><circle r="7" fill="{GOLD}" '
        f'stroke="{PAPER}" stroke-width="2.5"/></g>')


def door(u, v, horizontal=False, scale=1):
    put(f'<g transform="translate({u} {v}) rotate({90 if horizontal else 0}) scale({scale})">'
        f'<path d="M-7 -8 L0 -16 L7 -8 M0 -14 V14 M-7 8 L0 16 L7 8" fill="none" '
        f'stroke="{INK}" stroke-width="8" stroke-linecap="round" stroke-linejoin="round"/>'
        f'<path d="M-7 -8 L0 -16 L7 -8 M0 -14 V14 M-7 8 L0 16 L7 8" fill="none" '
        f'stroke="{MINT}" stroke-width="3.7" stroke-linecap="round" stroke-linejoin="round"/></g>')


def stair(u, v):
    put(f'<g transform="translate({u} {v})"><path d="M-12 12 L0 0 L12 12 M-12 0 L0 -12 L12 0" '
        f'fill="none" stroke="{INK}" stroke-width="10" stroke-linejoin="round"/>'
        f'<path d="M-12 12 L0 0 L12 12 M-12 0 L0 -12 L12 0" fill="none" '
        f'stroke="{GOLD}" stroke-width="5" stroke-linejoin="round"/></g>')


def start(u, v):
    put(f'<g transform="translate({u} {v})"><circle r="22" fill="{CORAL}" stroke="{PAPER}" '
        f'stroke-width="4"/><path d="M0 -14 L12 10 L0 5 L-12 10 Z" fill="{PAPER}"/></g>')


rect(0, 0, W, HEADER)
text(64, 47, 'ROB & REPEAT    ALPHA AIRPORT', 26, GOLD, 'start', 'letter-spacing="3.6"')
rect(61, 63, 304, 98, CORAL)
text(71, 143, 'KITEFIN', 100, PAPER, 'start', 'font-family="Barlow Condensed ExtraBold" font-style="italic"')
text(380, 143, 'CAY', 100, PAPER, 'start', 'font-family="Barlow Condensed ExtraBold" font-style="italic"')
text(677, 82, '107 × 52.5 m', 40, PAPER, 'start')
text(677, 126, 'No NPCs or pickups', 27, MINT, 'start')
start(1125, 94)
text(1166, 104, 'Start', 32, PAPER, 'start')
door(1389, 94, False, 1.24)
text(1424, 104, 'Passage', 32, PAPER, 'start')
stair(1754, 94)
text(1790, 104, 'Boarding steps', 32, PAPER, 'start')
marker(2120, 94, 1.6)
text(2156, 104, f"{len(LAYOUT['inspections'])} fixtures", 32, PAPER, 'start')
for n in range(4):
    rect(2535+62.5*n, 99, 62.5, 12, PAPER if n%2 == 0 else MINT)
for n, value in enumerate(['0', '5', '10 m']):
    x = 2535+125*n
    rect(x-1.5, 88, 3, 23, PAPER)
    text(x, 75, value, 24)
text(2901, 60, 'N', 29)
put(f'<path d="M2901 71 L2924 138 L2901 122 L2878 138 Z" fill="{PAPER}"/>'
    f'<path d="M2901 71 L2901 122 L2878 138 Z" fill="{MINT}"/>')

plate = b64encode((HERE/'.cutaway.png').read_bytes()).decode()
put(f'<image x="0" y="{HEADER}" width="{W}" height="{H}" xlink:href="data:image/png;base64,{plate}"/>')
north, east = passages(LAYOUT)
for x, z in north:
    door(*xy(x, z))
for x, z in east:
    door(*xy(x, z), horizontal=True)
for box in LAYOUT['boxes']:
    if box['name'].endswith('boarding steps'):
        stair(*xy(box['center']['x'], box['center']['z']))
for item in LAYOUT['inspections']:
    marker(*xy(item['at']['x'], item['at']['z']))

for tag in [
        (-24.57, 27.35, 'SHOWERS', 133, 22), (-23.67, 21.38, 'CREW GALLEY', 183),
        (-14.14, 23.52, 'CREW BUNKS', 174), (-4.44, 26.91, 'LOCKERS', 122, 22),
        (-4.17, 20.24, 'CREW LOUNGE', 186), (15.96, 26.78, 'BAGGAGE HALL', 215),
        (17.05, 22.5, 'CAROUSEL  07', 169, 21), (25.14, 17.95, 'LOADING', 124, 22),
        (42.48, 27.27, 'SKIMMER HANGAR', 246), (58.32, 20.99, 'MANTA WORKS', 216),
        (69.96, 24.4, 'SERVICE', 116, 21), (-21.21, 6.12, 'CITRUS ROOM', 190),
        (-6.95, 6.05, 'SALT LOUNGE', 181), (6.22, 12.74, 'EXECUTIVE CLUB', 209, 22),
        (22.85, 5.08, 'APRON', 126), (58.9, 2.29, 'POMELO CARGO', 212),
        (69, 12.63, 'MANTA ARCHIVE', 228), (-30, 21.88, 'PIER', 74, 20),
        (61.85, 33.19, 'QUAY', 94, 22), (8.7, -14.57, 'PALM DRIVE', 178)]:
    label(*tag)
label(41.3, 19.14, 'KF2   SKIMMER', 180, 22, '#05635e')
label(40.1, 3.43, 'KF7   SUNFISH', 181, 22, '#ae3826')
label(8, 1.88, 'ENTRANCE', 158, 24, CORAL)
start(*xy(LAYOUT['spawn']['x'], LAYOUT['spawn']['z']))
put('</svg>')

# Resolve the same Barlow files used by the game without installing system fonts.
with TemporaryDirectory(dir=HERE) as tmp:
    conf = Path(tmp) / 'fonts.conf'
    fonts = ROOT / 'Assets/Resources/JobUI'
    conf.write_text(f'<fontconfig><dir>{escape(str(fonts))}</dir><cachedir>{escape(tmp)}</cachedir></fontconfig>')
    output = Path(tmp) / PLAN.name
    subprocess.run(['rsvg-convert', '--output', str(output)], input=''.join(svg).encode(),
                   check=True, env=dict(os.environ, FONTCONFIG_FILE=str(conf), PANGOCAIRO_BACKEND='fc'))
    output.replace(PLAN)
print(PLAN)

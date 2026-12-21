"""Bake the static part of the Robme page for the game's linear IMGUI canvas."""
from pathlib import Path
from tempfile import TemporaryDirectory
import subprocess
import sys

source = Path(__file__).resolve().parent / 'RobmeShop.html'
output = Path.cwd() / 'Assets/Resources/JobUI/RobmeShop.png'
# Leave the live balance, price, feedback and button to Robbery.Robme.
page = source.read_text().replace('$2,400', '')
if '--zip-tie' in sys.argv or '--lockpick' in sys.argv:
    import base64, re
    output = output.with_name('RobmeZipTie.png')
    art = base64.b64encode(source.with_name('ZipTie.svg').read_bytes()).decode()
    page = re.sub(r'data:image/png;base64,[^"]+', 'data:image/svg+xml;base64,'+art, page)
    page = page.replace('bags / cash-duffle','gear / zip-tie').replace('RM–CD01','RM–ZT01')
    page = page.replace('FOREST GREEN','GRAPHITE').replace('#447761','#344152')
    page = page.replace('BAGS &amp; CARRY','FIELD GEAR').replace('CASH DUFFLE','ZIP TIE')
    page = re.sub('<p>.*?</p>', '<p>Hold E near a surrendered civilian for 2 seconds.<br>Stops police calls for the rest of the job.</p>', page)
    page = page.replace('CASH CAPACITY','USES').replace('$1,000','Single use').replace('2 × 2','1 × 1')
    page = re.sub('<rect x="2" y="6".*?</svg>', '<path d="M3 17L12 26L29 6"/></svg>', page)

    if '--lockpick' in sys.argv:
        output = output.with_name('RobmeLockpick.png')
        art = base64.b64encode((source.parents[2]/'Equipment/Icons/HookPick.png').read_bytes()).decode()
        page = re.sub(r'data:image/svg\+xml;base64,[^"]+', 'data:image/png;base64,'+art, page)
        page = page.replace('zip-tie','lockpick').replace('ZIP TIE','LOCKPICK').replace('RM–ZT01','RM–LP01')
        page = re.sub('<p>.*?</p>', '<p>Pick the staff door or safe. Each miss costs<br>one pick. Unlocking costs one more.</p>', page)

css = '.balance{margin-right:110px}.price,button{visibility:hidden}'
# IMGUI presents the bitmap as linear values. Use the same sRGB conversion as Robbery.Tint.
values = [i / 255 for i in range(256)]
curve = ' '.join(str(round(x/12.92 if x <= .04045 else ((x+.055)/1.055)**2.4, 7)) for x in values)
channels = ''.join(f'<feFunc{c} type="table" tableValues="{curve}"/>' for c in 'RGB')
conversion = ('<svg width="0" height="0" style="position:absolute"><defs>'
              '<filter id="linear" color-interpolation-filters="sRGB">'
              f'<feComponentTransfer>{channels}</feComponentTransfer></filter></defs></svg>')
page = page.replace('</style>', css + 'main{filter:url(#linear)}</style>' + conversion)
with TemporaryDirectory() as folder:
    target = Path(folder) / 'page.html'
    target.write_text(page)
    subprocess.run([sys.argv[1], '--headless', '--disable-gpu', '--window-size=1440,810',
                    '--virtual-time-budget=1500', f'--screenshot={output}', target.as_uri()], check=True)

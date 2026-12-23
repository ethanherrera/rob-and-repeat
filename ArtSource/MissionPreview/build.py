"""Assemble a private offline review from project art. Run with python3."""
from pathlib import Path
import mimetypes,base64,json
p=Path(__file__).resolve().parent
r=p.parents[1]; ui=r/'Assets/Resources/JobUI'; out=r/'Builds/Previews/Missions'
out.mkdir(parents=True,exist_ok=True)
def data(f):
    return 'data:'+mimetypes.guess_type(f.name)[0]+';base64,'+base64.b64encode(f.read_bytes()).decode()
files=[*sorted((p/'art').glob('*.png')),ui.parent/'BananaDesktop.png']
files += [ui/(s+'.png') for s in 'R19 ProDuffle StandardDuffle Duffle Lockpicks Bangle Ruby Emerald Solitaire Pearls Royale Receipt Flag JewelPouch'.split()]
files += [ui/'Guide'/(s+'.png') for s in '812till SafeOpen CaseArmed hall 812sales exit'.split()]
files += [ui/(s+'.jpg') for s in 'EightTwelve RoyaleBrief ShopFront'.split()]
html=(p/'mock.html').read_text().replace('__ART__',json.dumps({f.stem:data(f) for f in files}))
for i,name in enumerate(['Barlow-SemiBold','Barlow-ExtraBold','BarlowCondensed-ExtraBoldItalic']):
    html=html.replace('FONT'+str(i),data(ui/(name+'.ttf')))
(out/'Preview.html').write_text(html)

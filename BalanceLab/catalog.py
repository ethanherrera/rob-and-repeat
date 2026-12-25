"""Read Unity metadata directly. The dashboard never writes to Assets."""
import csv, json, re, struct, wave
from model import ROOT, CS, HERE, read

RES=ROOT/'Assets/Resources'
ECON=ROOT/'Docs/Research/Gameplay/Economy'


def image(key):
    for ext in ('.png','.jpg'):
        p=RES/'JobUI'/(key+ext)
        if p.is_file(): return '/'+p.relative_to(ROOT).as_posix()


def items():
    goods=read('Goods')
    rows=[]
    def add(key,name,group,icon,source,price=None,**extra):
        rows.append(dict(id=key,name=name,group=group,art=image(icon),source=source,price=price,**extra))
    for g in goods['items']:
        sources=[]
        for s in goods['sources']:
            pool=s['pool']
            if g['id'] in pool:
                sources.append(f"{s['site']} / {s['fixture']} ({s['count']} draws, {pool.count(g['id'])/len(pool):.0%} each)")
        add(g['id'],g['name'],'Goods','Goods/'+g['id'],' · '.join(sources) or 'Mission or trade',g['price'],stack=g['limit'])
    for j in read('Jewelry')['items']:
        gold=j['id']=='GoldBar'
        add(j['id'],j['title'],'Jewelry',j['id'],'Bank reserve' if gold else 'Royale displays',j['price'],
            rarity=j['rarity'],stack=1,**({'raid value':'$1,000–1,500 per bar'} if gold else {}))
    for b in read('Bags')['bags']:
        add(b['id'],b['title'],'Bags',b['icon'],'Robme',b['price'],cells=f"{b['width']} × {b['height']}",
            capacity=(str(b['capacity'])+' pieces' if b['jewelry'] else '$'+str(b['capacity'])))
    for w in json.loads((RES/'WeaponLoadout.json').read_text())['weapons']:
        add(w['id'],w['name'],'Weapons',w['icon'].split('/')[-1],'Starter loadout',model=w['model'])
    shop=(CS/'GarageInventory.cs').read_text()
    prices=dict(re.findall(r'(\w+)Price\s*=\s*(\d+)',shop))
    shot,pill=re.search(r'MedicinePrice\(bool shot\)\s*=>\s*shot\s*\?\s*(\d+)\s*:\s*(\d+)',shop).groups()
    for key,name,art,cost in [('lockpick','Lockpick','HookPick',prices.get('Tool')),('zip_tie','Zip tie','ZipTie',prices.get('Tool')),
        ('ibuprofen','Ibuprofen','Ibuprofen',pill),('adrenaline','Adrenaline','Adrenaline',shot)]:
        add(key,name,'Supplies',art,'Robme' if cost else 'Robme trade',int(cost) if cost else None)
    for key,name,icon,source in [('reserve_cutters','Reserve cutters','ReserveCutters','Robme / 1 diamond ring'),
        ('staff_key','Staff key','StaffKey','Staff pockets'),('staff_keycard','Staff keycard','StaffKeycard','Staff pockets'),
        ('red_ledger','Red ledger','red_ledger','8/12 safe'),('royale_crown','Royale crown','royale_crown','Royale')]:
        add(key,name,'Access',icon,source)
    add('cash_100','Cash stack','Cash','Bill','Registers, safes and bank',100,capacity='$200')
    add('cash_50','Cash change','Cash','Bill','Cash split or change',50,capacity='$200')
    for key,name,model,price in [('pistol_bullet','10 bullets','R19Casing','Bullet'),('pistol_magazine','Pistol magazine','R19EmptyMagazine','Magazine')]:
        add(key,name,'Supplies','R19','Robme' if price in prices else 'Robme trade',int(prices[price]) if price in prices else None)
        rows[-1]['art']=thumbnail(RES/'Parts'/(model+'.fbx'))
    return rows


def thumbnail(p):
    name=p.relative_to(ROOT).as_posix().replace('/','__')+'.png'
    dest=HERE/'.local/models'/name
    if dest.is_file() and dest.stat().st_mtime>=p.stat().st_mtime: return '/models/'+name


def audio_info(p):
    try:
        with wave.open(str(p)) as f:
            return dict(seconds=round(f.getnframes()/f.getframerate(),3),channels=f.getnchannels(),hz=f.getframerate())
    except (wave.Error,EOFError):
        # Python 3.11 wave rejects WAVE_FORMAT_EXTENSIBLE and IEEE float.
        with p.open('rb') as f:
            if f.read(12)[8:]!=b'WAVE': return {}
            while len(header:=f.read(8))==8:
                name,size=struct.unpack('<4sI',header)
                if name==b'fmt ' and size>=16:
                    _,channels,hz,rate=struct.unpack('<HHII',f.read(12))
                    size-=12
                    if not rate: return {}
                elif name==b'data' and 'rate' in locals():
                    return dict(seconds=round(size/rate,3),channels=channels,hz=hz)
                f.seek(size+size%2,1)
        return {}


def assets():
    audio=(CS/'AudioCatalog.cs').read_text()
    cue_block=audio.split('enum Cue')[1].split('}')[0]
    routes={}
    for chunk in audio.split('Route(this Cue cue)')[1].split('};')[0].split(','):
        for cue in re.findall(r'Cue\.(\w+)',chunk): routes[cue]=chunk.split('.')[-1].strip()
    categories={'fbx':'Models','png':'Images','jpg':'Images','wav':'Audio','json':'Data','cs':'Scripts',
                'unity':'Scenes','prefab':'Prefabs','ttf':'Fonts','shader':'Shaders'}
    for p in sorted((ROOT/'Assets').rglob('*')):
        if not p.is_file() or p.suffix=='.meta' or p.name.startswith('.') or p.is_symlink(): continue
        ext=p.suffix[1:].lower()
        key=p.relative_to(ROOT).as_posix()
        row=dict(name=p.stem,path=key,group=categories.get(ext,'Other'),type=ext.upper(),size=p.stat().st_size,
                 meta=p.with_name(p.name+'.meta').exists())
        if ext=='fbx': row['art']=thumbnail(p)
        if ext in ['png','jpg']: row['art']='/'+key
        if ext=='wav':
            row['audio']='/'+key
            row['route']=routes.get(p.stem,'World') if re.search(r'\b'+re.escape(p.stem)+r'\b',cue_block) else 'Unmapped'
            row.update(audio_info(p))
            row['loop']=('Cue.'+p.stem) in audio.split('Loops(this Cue cue)')[1].split(';')[0].replace(' or ',' ').split()
        yield row


def chapter():
    source=(CS/'MissionCareer.cs').read_text()
    block=re.search(r'Chapter\s*=\s*\{([^}]+)\}',source)
    keys=re.findall(r'Objective\.(\w+)',block[1]) if block else []
    available={m['key'] for m in read('Missions')['missions']}
    if not keys or len(set(keys))!=len(keys) or not set(keys)<=available:
        raise ValueError('Check chapter membership in MissionCareer.cs')
    return keys


def pacing():
    target=json.loads((HERE/'targets.json').read_text())['chapterMinutes']
    if type(target) is not int or target<=0: raise ValueError('Invalid chapter target')
    return dict(chapterMinutes=target,chapter=chapter())


def catalog(study_dir=ECON):
    missions=read('Missions')['missions']
    targets=pacing()
    for m in missions:
        m['art']=image(m['art'])
        m['group']='Main missions' if m['key'] in targets['chapter'] else 'Optional challenges'
    trades=[]
    for file in ('SupplyRequest','Barter'):
        for line in (CS/(file+'.cs')).read_text().splitlines():
            match=re.search(r'new\("([^"]+)","([^"]+)",',line)
            if not match: continue
            normalized=re.sub(r'\((?:Barter\.)?Ring,','("Solitaire",',line)
            costs=re.findall(r'\("([^"]+)",(\d+)\)',normalized)
            kind='Robme' if file=='Barter' else 'Mission' if 'Objective.' in line else 'Repeatable'
            trades.append(dict(name=match[1],reward=match[2],costs=costs,kind=kind))
    return dict(targets=targets,items=items(),missions=missions,assets=list(assets()),trades=trades,
                loot={n:read(n) for n in ['Corner','Market','Royale','Jewelry','Goods']},
                studies={s:list(csv.DictReader((study_dir/(s+'.csv')).read_text().splitlines())) for s in ('availability','shopping','cash','extraction')})

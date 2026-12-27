"""Read-only Unity career summaries. Never persist the original envelope."""
import base64, hashlib, json, math, os, re, sqlite3, uuid
from contextlib import closing
from datetime import datetime
from pathlib import Path

SAVES=Path(os.environ.get('RR_LAB_SAVES',Path.home()/'Library/Application Support/ethanherrera/Rob and Repeat/Saves'))
LIMIT=8*1024*1024

def number(n):
    if type(n) not in (int,float) or not -1<=n<=1e12 or not math.isfinite(n):
        raise ValueError('Invalid statistic')
    return n

def token(s):
    if not isinstance(s,str) or not re.fullmatch(r'[A-Za-z0-9_.-]{1,128}',s):
        raise ValueError('Invalid statistic key')
    return s

def summary(envelope):
    payload=envelope['payload']
    if base64.b64encode(hashlib.sha256(payload.encode()).digest()).decode()!=envelope['checksum']:
        raise ValueError('Invalid checksum')
    data=json.loads(payload)
    identity=hashlib.sha256(uuid.UUID(data['careerId']).bytes).hexdigest()
    utc=data['savedUtc']
    if not re.fullmatch(r'\d{4}-\d{2}-\d{2}T\d{2}:\d{2}:\d{2}(?:\.\d{1,7})?Z',utc):
        raise ValueError('Invalid save time')
    stamp=datetime.fromisoformat(utc[:19]+'+00:00').timestamp()+float('0'+utc[19:-1])
    p=data['progress']
    s=p['statistics']
    if s['schema']!=1: raise ValueError('Unsupported statistics')
    def values(row,fields):
        return {k:number(row[k]) for k in fields.split()}
    def rows(field,limit,fields,key=None):
        source=s[field]
        if not isinstance(source,list) or len(source)>limit: raise ValueError('Invalid history')
        return [dict(values(r,fields),**({key:token(r[key])} if key else {})) for r in source]
    result=values(s,'garageSeconds raidSeconds inventorySeconds shoppingSeconds planningSeconds chapterSeconds')
    result.update(values(p,'raids escapes deaths arrests abandons kills heads locks safes pickedUp extracted jewels spent sales peak'))
    result.update(partial=s['partialHistory'] is not False,chapter=[token(k) for k in s['chapter']],
                  missions=rows('missions',128,'unlocked completed firstRaid lastRaid','key'),
                  raidsHistory=rows('robberies',100,'number seconds heatSeconds kills heads cash jewelry goods stores damage attacks hits visited locks safes','outcome'),
                  metrics=rows('metrics',512,'count value seconds','key'),
                  cells=rows('cells',4096,'x z seconds'))
    for raid, saved in zip(result['raidsHistory'], s['robberies']):
        destination=saved.get('destination') or ''
        if destination not in ('','airport','hotel','train','ship','museum'):
            raise ValueError('Invalid destination')
        raid['destination']=destination
    if not 0<len(result['chapter'])<=128 or result['chapterSeconds']>result['garageSeconds']+result['raidSeconds']:
        raise ValueError('Invalid chapter')
    return identity,stamp,result

def slots():
    return [SAVES/name for name in ('career.json','career-2.json','career-3.json')]

def version():
    def modified(path):
        try: return path.stat().st_mtime_ns
        except OSError: return 0
    return [modified(p) for p in slots()]

def snapshots(db,action=None,data=None):
    careers={}
    with closing(sqlite3.connect(db)) as conn,conn:
        conn.execute('CREATE TABLE IF NOT EXISTS careers (id TEXT PRIMARY KEY, saved REAL, summary TEXT)')
        if action=='import':
            key,stamp,row=summary(data)
            conn.execute('INSERT INTO careers VALUES (?,?,?) ON CONFLICT(id) DO UPDATE SET saved=excluded.saved,summary=excluded.summary WHERE excluded.saved>careers.saved',(key,stamp,json.dumps(row)))
        if action=='forget':
            conn.execute('DELETE FROM careers WHERE id=?',(data['id'],))
        for key,stamp,raw in conn.execute('SELECT * FROM careers'):
            careers[key]=(stamp,dict(json.loads(raw),source='Imported',id=key))
    for i,path in enumerate(slots(),1):
        try:
            if path.is_symlink() or path.stat().st_size>LIMIT: continue
            key,stamp,row=summary(json.loads(path.read_bytes()))
            if key not in careers or stamp>=careers[key][0]:
                careers[key]=(stamp,dict(row,source=f'Slot {i}',id=key if key in careers and careers[key][1]['id'] else None))
        except (OSError,ValueError,TypeError,KeyError,AttributeError,RecursionError,OverflowError):
            continue
    return [dict(row,date=datetime.utcfromtimestamp(stamp).strftime('%Y-%m-%d %H:%M')) for stamp,row in sorted(careers.values(),key=lambda pair:-pair[0])]

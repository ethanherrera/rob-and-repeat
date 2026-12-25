"""Seeded, offline policy experiment. All monetary amounts are game dollars."""
import json, hashlib, re
from pathlib import Path
from random import Random
from statistics import mean
from collections import Counter

HERE = Path(__file__).resolve().parent
ROOT = HERE.parent
LOOT = ROOT/'Assets/Resources/Loot'
CS = ROOT/'Assets/Robbery'
DEFAULT = json.loads((HERE/'scenario.json').read_text())
SITES = list(DEFAULT['routes'])
NAMES = ['First extraction', 'Market extraction', 'Cutters acquired', 'Vault attempted', 'Vault extracted']


def read(name):
    return json.loads((LOOT/(name+'.json')).read_text())


def fingerprint():
    h = hashlib.sha256()
    for p in [Path(__file__), HERE/'scenario.json', *sorted(LOOT.glob('*.json')),
              *(CS/(s+'.cs') for s in ('MissionBend.Bank','Barter','SupplyRequest','Store.Royale','FenceMarket','LootBudget','Merchandise','ItemInstance'))]:
        h.update(p.read_bytes())
    return h.hexdigest()[:12]


def validate(c):
    def number(n, a, b):
        if type(n) is not int or not a <= n <= b:
            raise ValueError(f'Expected a whole number from {a} to {b}')
    if set(c)!=set(DEFAULT) or set(c['routes'])!=set(SITES) or c['strategy'] not in ['Vault','Circuit','Market','Royale']:
        raise ValueError('Unknown scenario')
    for k,a,b in [('seed',0,9999999),('careers',100,3000),('raids',5,50),('garage',0,30),
                  ('carry',0,100),('ring',0,100),('vault',0,100)]:
        number(c[k],a,b)
    for r in c['routes'].values():
        number(r['minutes'],1,90)
        number(r['escape'],0,100)
        number(r['cost'],0,10000)
        number(r['payout'],0,300)


def sources():
    goods, jewelry = read('Goods'),read('Jewelry')
    prices={i['id']:i['price'] for i in goods['items']+jewelry['items']}
    pools={p['id']:[e['item'] for e in p['entries'] for _ in range(e['weight'])] for p in jewelry['tables']}
    slots=[s for case in read('Royale')['cases'] for s in case['slots']]
    premium=[i for i,t in enumerate(slots) if t=='Premium']
    if not premium: raise ValueError('No premium slot for guaranteed ring')
    return prices,pools,slots,premium,goods['sources']


def bank_rules():
    """Read the authored fixture counts. Reject unfamiliar layouts instead of guessing."""
    source=(CS/'MissionBend.Bank.cs').read_text()
    def extract(pattern,text=source):
        m=re.search(pattern,text)
        if not m: raise ValueError('Check bank fixture syntax in MissionBend.Bank.cs')
        return m
    cash=int(extract(r'CashLimit\s*=\s*(\d+)',(CS/'ItemInstance.cs').read_text())[1])
    drawers=extract(r'foreach\s*\(float x in new\[\]\{([^}]+)\}')[1].split(',')
    teller=len(drawers)*int(extract(r'Add\(Fixture.Drawer,[^;]+?,(\d+)\);')[1])
    safes=sum(map(int,re.findall(r'Safe\("[^"]+",[^;]+?,(\d+)\);',source)))
    carts=re.findall(r'Add\(Fixture.Cart,[^;]+?,(\d+)\).layers=Layers\("([^"]+)"',source)
    office=sum(int(n) for n,name in carts if name=='OfficeCash')
    reserve=sum(int(n) for n,name in carts if name!='OfficeCash')
    bars=int(extract(r'Add\(Fixture.Bullion,[^;]+?,(\d+)\)')[1])
    lo,hi,step=map(int,extract(r'barValue=.*?Next\((\d+),\s*(\d+)\)\s*\*\s*(\d+)').groups())
    if min(safes,office,reserve,bars,step)<=0 or hi<=lo: raise ValueError('Invalid bank loot')
    return dict(teller=teller,safes=safes,office=office,reserve=reserve,cash=cash,bars=bars,
                low=lo*step,high=(hi-1)*step,step=step)


def samples(seed, bank, count=1400):
    # Common draws across scenarios keep a change to cost from rerolling stock.
    rng=Random(seed)
    prices,pools,slots,premium,goods=sources()
    stock={s:[r['pool'] for r in goods if r['site']==s for _ in range(r['count'])] for s in SITES}
    cash={s:[read(s)[k] for k in ['register','safe']] for s in SITES[:-1]}
    result={s:[] for s in SITES}
    public_cash=sum(bank[k] for k in ("teller","office","safes"))*bank["cash"]
    for _ in range(count):
        for s,rows in cash.items():
            money=sum(rng.randrange(r.get('minimum',r['dollars']),r.get('maximum',r['dollars'])+1,50) for r in rows)
            goods_value=sum(prices[rng.choice(pool)] for pool in stock[s])
            if s=='Royale':
                forced=rng.choice(premium)
                goods_value+=sum(prices[rng.choice(pools[t])] for i,t in enumerate(slots) if i!=forced)
            result[s].append((money,goods_value))
        bar=rng.randrange(bank['low'],bank['high']+1,bank['step'])
        result['Bank'].append((public_cash,bank['bars']*bar))
    return result,prices['Solitaire']


def percentiles(values):
    if not values: return [None]*3
    v=sorted(values)
    return [v[round((len(v)-1)*p/10)] for p in (1,5,9)]


def simulate(c):
    validate(c)
    bank=bank_rules()
    vault_cash=bank['reserve']*bank['cash']
    draws,ring_price=samples(c['seed'],bank)
    r=c['routes']
    roll=Random(c['seed']+1)
    n=c['careers']
    points=[[] for _ in range(c['raids']+1)]
    events={k:[] for k in NAMES}
    visits=Counter()
    escapes=0
    times=[]
    for _ in range(n):
        balance=elapsed=stage=0
        kit=False
        hit={}
        points[0].append(0)
        for i in range(c['raids']):
            mode=c['strategy']
            if mode=='Vault':
                site=['Corner','Market','Bank' if kit else 'Royale'][stage]
            elif mode=='Circuit':
                site=SITES[i%4]
            else: site=mode
            visits[site]+=1
            route=r[site]
            elapsed+=route['minutes']+c['garage']
            balance-=route['cost']
            money,goods=roll.choice(draws[site])
            safe,found,opened=[roll.randrange(100) for _ in range(3)]
            rate=70+sum(roll.randrange(21) for _ in range(3))
            attempt=site=='Bank' and kit
            if attempt:
                kit=False
                hit.setdefault(NAMES[3],elapsed-c['garage'])
            if safe < route['escape']:
                escapes+=1
                hit.setdefault(NAMES[0],elapsed)
                if site=='Corner': stage=max(stage,1)
                if site=='Market':
                    stage=2
                    hit.setdefault(NAMES[1],elapsed)
                if site=='Royale' and found<c['ring']:
                    if mode=='Royale' or kit: balance+=round(ring_price*rate/100)
                    else:
                        kit=True
                        hit.setdefault(NAMES[2],elapsed)
                if site=='Bank':
                    if attempt and opened<c['vault']:
                        money+=vault_cash
                        hit.setdefault(NAMES[4],elapsed)
                    else: goods=0
                balance+=round((money+goods*rate/100)*c['carry']/100*route['payout']/100)
            points[i+1].append(balance)
        times.append(elapsed)
        for name,t in hit.items(): events[name].append(t)
    # Standalone expected return. Bank assumes a prepared kit, charged at ring opportunity cost.
    bench={}
    for s in SITES:
        a=r[s]
        value=mean(x+y*(c['vault']/100 if s=='Bank' else 1) for x,y in draws[s])
        gross=(value+(vault_cash*c['vault']/100 if s=='Bank' else 0))*c['carry']/100*a['payout']/100
        if s=='Royale': gross+=ring_price*c['ring']/100
        net=gross*a['escape']/100-a['cost']-(ring_price if s=='Bank' else 0)
        bench[s]=dict(net=round(net),minute=round(net/(a['minutes']+c['garage']),1),visits=visits[s],haul=round(gross))
    return dict(config=c,hash=fingerprint(),series=[percentiles(v) for v in points],
                events=[dict(name=k,reach=round(len(v)*100/n,1),times=percentiles(v)) for k,v in events.items()],
                bench=bench,minutes=percentiles(times),escape=round(100*escapes/n/c['raids'],1),
                negative=round(100*sum(v<0 for v in points[-1])/n,1))


if __name__=='__main__':
    print(json.dumps(simulate(DEFAULT),indent=2))

"""Run with python3 Docs/Research/Gameplay/Economy/simulate.py from the project root."""
from pathlib import Path
from random import Random
from collections import Counter
from statistics import mean
import json,csv
out=Path(__file__).parent
def read(name):return json.loads(Path('Assets/Resources/Loot',name+'.json').read_text())
goods=read('Goods')
jewels=read('Jewelry')
prices={r['id']:r['price'] for r in goods['items']+jewels['items']}
pools={pool['id']:[e['item'] for e in pool['entries'] for _ in range(e['weight'])] for pool in jewels['tables']}
slots=[slot for case in read('Royale')['cases'] for slot in case['slots']]
premium=[i for i,p in enumerate(slots) if p=='Premium']
N=50000
rng=Random(1224)
runs={k:[] for k in ('Corner','Market','Both','Royale')}
def stock(site):
 return Counter(rng.choice(row['pool']) for row in goods['sources'] if row['site']==site for _ in range(row['count']))
def score(x):
 return (sum(prices[k]*v for k,v in x.items()),int(x['energy']>=3 and x['cigarettes']>=2 and x['lighter']>=1),int(x['cigarettes']>=2 and x['lighter']>=1),int(x['batteries']>=2 and x['board']>=1),x['Royale'],x['Solitaire'])
for _ in range(N):
 a,b=stock('Corner'),stock('Market')
 guaranteed=rng.choice(premium)
 j=Counter('Solitaire' if i==guaranteed else rng.choice(pools[t]) for i,t in enumerate(slots))
 for site,x in zip(runs,(a,b,a+b,j)):runs[site].append(score(x))
rows=[]
for site,data in runs.items():
 values,shopping,picks,bypass,watches,rings=zip(*data)
 v=sorted(values)
 rows.append([site,round(mean(v),2),v[N//10],v[N//2],v[N*9//10],*[round(mean(col)*100,2) for col in (shopping,picks,bypass)],round(mean(watches),2),min(rings)])
with (out/'availability.csv').open('w') as f:
 w=csv.writer(f,lineterminator='\n');w.writerow('site mean_base p10 median p90 shopping_pct picks_pct bypass_pct mean_watches min_rings'.split());w.writerows(rows)
with (out/'extraction.csv').open('w') as f:
 w=csv.writer(f,lineterminator='\n');w.writerow('site escape_probability mean_revenue_per_attempt p10 median p90'.split())
 for site,data in runs.items():
  for rate in (.4,.65,.9):
   vals=sorted((v[0]*(70+sum(rng.randrange(21) for _ in range(3)))+50)//100 if rng.random()<rate else 0 for v in data)
   w.writerow([site,rate,round(mean(vals),2),vals[N//10],vals[N//2],vals[N*9//10]])
assert min(v[5] for v in runs["Royale"])>=1
print((out/'availability.csv').read_text())

# Starter route: raid until a complete hand-in, keeping extracted items in the stash.
rng=Random(4724)
with (out/'shopping.csv').open('w') as f:
 w=csv.writer(f,lineterminator='\n');w.writerow('site escape_probability attempts median p90 complete_in_three_pct'.split())
 for site in ('Corner','Market','Both'):
  attempts=[]
  for attempt in range(5000):
   stash=Counter()
   for i in range(1,1001):
    if rng.random()<.65:
     if site!='Market':stash.update(stock('Corner'))
     if site!='Corner':stash.update(stock('Market'))
    if score(stash)[1]:break
   attempts.append(i)
  attempts.sort()
  w.writerow([site,.65,round(mean(attempts),2),attempts[2500],attempts[4500],round(sum(i<=3 for i in attempts)*100/len(attempts),2)])
print((out/'shopping.csv').read_text())
with (out/'cash.csv').open('w') as f:
 w=csv.writer(f,lineterminator='\n');w.writerow('site source mean p10 median p90'.split())
 for site in ('Corner','Market','Royale'):
  config=read(site)
  for key in ['register','safe']:
   source=config[key]
   lo,hi=(source.get(k,source['dollars']) for k in ('minimum','maximum'))
   assert hi<=source['count']*200
   sample=sorted(rng.randrange(lo,hi+1,50) for _ in range(N))
   w.writerow([site,key,round(mean(sample),2),sample[N//10],sample[N//2],sample[N*9//10]])
print((out/'cash.csv').read_text())

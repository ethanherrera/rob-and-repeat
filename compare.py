"""Run against the evidence directory with Python 3.11+. Image dimensions from the original PNG IHDR."""
from pathlib import Path
from hashlib import sha256
from collections import Counter,defaultdict
import csv,struct
root=Path(__file__).resolve().parent
if root.name=='tools':root=root.parent
def table(phase,name):
    with (root/phase/(name+'.tsv')).open() as f:
        return list(csv.DictReader(f,delimiter='\t'))
def compare(before,after,excluded):
    assert set(before)==set(after)
    for k in before.keys()-set(excluded):
        assert before[k]==after[k],(k,before,after)
    assert [s for s in before['items'].split(',') if s!='lockpick']==after['items'].split(','),(before,after)
    assert 'lockpick' not in after['items']
def check():
    counts=Counter()
    picks=Counter()
    keys=defaultdict(list)
    cards=defaultdict(list)
    seeds=set()
    before,after=[table(s,'pockets') for s in ('before','after')]
    assert len(before)==len(after)==3072
    for b,a in zip(before,after,strict=True):
        compare(b,a,['picks','items'])
        assert int(b['picks'])==b['items'].split(',').count('lockpick')
        assert int(a['picks'])==0
        assert b['role']=='CUSTOMER' or b['picks']=='0'
        name=a['source']
        k=name,int(a['seed'])
        assert 0<=k[1]<128
        counts[name]+=1
        picks[name]+=int(b['picks'])
        if a['key']=='True': keys[k].append(a['index'])
        if a['card']=='True': cards[k].append(a['index'])
        seeds.add((name,k[1],a['index']))
    assert len(seeds)==3072
    assert set(keys)==set(cards)=={(mode+'-royale',s) for mode in ('single','district') for s in range(128)}
    assert all(len(v)==1 and v[0] in ['0','1'] for v in [*keys.values(),*cards.values()])
    same=sum(keys[k]==cards[k] for k in keys)
    assert same==136
    assert sum(picks.values())==542
    for name in counts:print(name,counts[name],'actors,',picks[name],'grants removed')
    print('PASS',len(before),'matched actors,',len({s[:2] for s in seeds}),'visits,',sum(picks.values()),'picks to zero. Same cash, order, credentials and next RNG.')
    print('Royale',len(keys),'visits,',same,'same employee,',len(keys)-same,'split.')
    captures=set()
    for b,a in zip(table('before','screens'),table('after','screens'),strict=True):
        compare(b,a,['cells','items'])
        change=1 if a['role']=='CUSTOMER' else 0
        assert int(b['cells'])-int(a['cells'])==change==int('lockpick' in b['items'])
        assert (a['resolution'],a['frames'])==('1920x1080','3')
        captures.add(a['capture'])
        for phase in ('before','after'):
            data=(root/phase/(a['capture']+'.png')).read_bytes()
            assert data[:8]==b'\x89PNG\r\n\x1a\n'
            assert struct.unpack('>II',data[16:24])==(1920,1080)
        print(a['capture'],'seed',a['seed'],'index',a['index'],b['items'],'->',a['items'])
    assert len(captures)==10
    print('PASS ten 1920x1080 pairs. Identical seed, index, camera, timing and next RNG. Six customers and four access controls.')
if __name__=='__main__': check()

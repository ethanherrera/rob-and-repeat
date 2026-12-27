import base64, hashlib, json, tempfile, unittest
from pathlib import Path
from unittest.mock import patch
import careers
from catalog import chapter

def fixture(day=1, destination=None):
    stats=dict(schema=1,partialHistory=False,garageSeconds=1800,raidSeconds=3600,
               inventorySeconds=500,shoppingSeconds=20,planningSeconds=30,chapterSeconds=5400,
               chapter=chapter(),missions=[dict(key='Till',unlocked=0,completed=90,firstRaid=0,lastRaid=1)],
               robberies=[dict(number=1,seconds=140,heatSeconds=3,kills=0,heads=0,cash=100,jewelry=0,goods=1,
                               stores=1,damage=0,attacks=0,hits=0,visited=1,locks=0,safes=0,outcome='Escaped')],
               metrics=[dict(key='corner',count=1,value=0,seconds=140)],cells=[dict(x=-1,z=3,seconds=4)])
    if destination is not None:
        stats['robberies'][0]['destination']=destination
    progress=dict.fromkeys('raids escapes deaths arrests abandons kills heads locks safes pickedUp extracted jewels spent sales peak'.split(),0)
    progress.update(raids=day,escapes=day,statistics=stats)
    payload=json.dumps(dict(careerId='aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa',savedUtc=f'2026-12-{day:02}T10:00:00.0000000Z',
                            inventory='PRIVATE INVENTORY',progress=progress))
    return dict(payload=payload,checksum=base64.b64encode(hashlib.sha256(payload.encode()).digest()).decode())

class CareerTests(unittest.TestCase):
    def test_destinations_and_older_history(self):
        for key in (None,'airport','hotel','train','ship','museum'):
            history=careers.summary(fixture(destination=key))[2]['raidsHistory']
            self.assertEqual(history[0]['destination'],key or '')
        with self.assertRaises(ValueError):
            careers.summary(fixture(destination='unknown'))

    def test_slots_import_latest_only_and_forget(self):
        with tempfile.TemporaryDirectory() as tmp,patch.object(careers,'SAVES',Path(tmp)):
            db=Path(tmp)/'db'
            first=careers.version()
            path=Path(tmp)/'career.json'
            path.write_text(json.dumps(fixture()))
            (Path(tmp)/'career-2.json').write_text('bad')
            (Path(tmp)/'career.backup.json').write_text(json.dumps(fixture(3)))
            self.assertNotEqual(first,careers.version())
            self.assertEqual(careers.snapshots(db)[0]['source'],'Slot 1')
            self.assertNotIn(b'PRIVATE INVENTORY',db.read_bytes())
            careers.snapshots(db,'import',fixture(2))
            rows=careers.snapshots(db,'import',fixture())
            self.assertEqual(len(rows),1)
            self.assertEqual(rows[0]['raids'],2)
            self.assertNotIn(b'PRIVATE INVENTORY',db.read_bytes())
            self.assertNotIn(b'aaaaaaaa-aaaa',db.read_bytes())
            self.assertEqual(careers.snapshots(db,'forget',{'id':rows[0]['id']})[0]['source'],'Slot 1')
            path.unlink()
            self.assertEqual(careers.snapshots(db),[])

    def test_checksum(self):
        broken=fixture()
        broken['payload']+=' '
        with self.assertRaises(ValueError): careers.summary(broken)

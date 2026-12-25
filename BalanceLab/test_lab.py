from copy import deepcopy
import json, tempfile, unittest
from pathlib import Path
from unittest.mock import patch
from catalog import catalog
from model import DEFAULT, HERE, SITES, ROOT, simulate, fingerprint
import server


class Cases(unittest.TestCase):
    def setUp(self):
        self.c=deepcopy(DEFAULT)
        self.c.update(careers=100,raids=8)

    def test_repeatable_and_baseline(self):
        result=simulate(DEFAULT)
        self.assertEqual(result,simulate(DEFAULT))
        baseline=json.loads((HERE/'baseline.json').read_text())
        if baseline['hash']==fingerprint(): self.assertEqual(result,baseline)
        self.assertEqual(sum(r['visits'] for r in result['bench'].values()),DEFAULT['careers']*DEFAULT['raids'])

    def test_failure_cost_and_unreached(self):
        self.c['routes']['Corner']['escape']=0
        result=simulate(self.c)
        self.assertEqual(result['series'][-1],[-400]*3)
        self.assertEqual(result['negative'],100)
        self.assertEqual(result['events'][-1]['times'],[None]*3)
        self.assertEqual(result['bench']['Bank']['visits'],0)

    def test_vault_sequence_and_retry(self):
        for route in self.c['routes'].values():route['escape']=100
        self.c.update(ring=100,vault=100)
        r=simulate(self.c)
        self.assertEqual([e['times'][1] for e in r['events']],[6,14,25,38,40])
        self.assertEqual(r['bench']['Bank']['visits'],300)
        self.c['vault']=0
        self.assertEqual(simulate(self.c)['events'][-1]['reach'],0)
        self.c['ring']=0
        self.assertEqual(simulate(self.c)['bench']['Bank']['visits'],0)

    def test_one_change_keeps_draws(self):
        self.c['strategy']='Market'
        first=simulate(self.c)
        self.c['routes']['Market']['cost']+=100
        second=simulate(self.c)
        self.assertEqual(first['events'],second['events'])
        self.assertEqual(first['series'][-1][1]-second['series'][-1][1],800)
        self.c['routes']['Market']['payout']=0
        self.assertEqual(simulate(self.c)['series'][-1],[-1600]*3)

    def test_bounds(self):
        self.c['careers']=999999
        with self.assertRaises(ValueError):simulate(self.c)

    def test_catalog_and_trade_links(self):
        c=catalog()
        ids={i['id'] for i in c['items']}
        self.assertEqual(len(ids),len(c['items']))
        for t in c['trades']:
            self.assertTrue(t['costs'])
            for item,_ in t['costs']:self.assertIn(item,ids)
        self.assertTrue(any(t['kind']=='Robme' and t['reward']=='Reserve cutters' and ('Solitaire','1') in t['costs'] for t in c['trades']))
        keys={m['key'] for m in c['missions']}
        for m in c['missions']:
            self.assertIn(m['requires'],keys|{''})
            self.assertTrue(m['art'])
        for a in c['assets']:
            if a.get('audio'):
                self.assertGreater(a['seconds'],0)
                self.assertNotEqual(a['route'],'Unmapped')
        for i in c['items']:
            if i['art'] and i['art'].startswith('/Assets/'):self.assertTrue((ROOT/i['art'][1:]).is_file())

    def test_local_history(self):
        with tempfile.TemporaryDirectory() as tmp, patch.object(server,'DB',Path(tmp)/'test.sqlite'):
            one=server.records('save',dict(config=self.c,title='A',hash=fingerprint()))
            self.assertEqual(one[0]['run'],simulate(self.c))
            with self.assertRaises(ValueError):server.records('save',dict(config=self.c,title='B',hash='old'))
            two=server.records('log',dict(site=SITES[0],outcome='Killed',minutes=3.5,net=-50))
            self.assertEqual(len(two),2)
            self.assertEqual(server.records('delete',dict(id=two[0]['id'])),one)

    def test_live_endpoint(self):
        from http.server import ThreadingHTTPServer
        from threading import Thread
        from urllib.request import urlopen
        import sync
        with tempfile.TemporaryDirectory() as tmp, patch.object(server.careers,'SAVES',Path(tmp)), patch.object(server,'DB',Path(tmp)/'db'), \
             patch.object(server,'sync',sync.Sync()), patch.object(sync.Sync,'execute'):
            with ThreadingHTTPServer(('127.0.0.1',0),server.Handler) as http:
                thread=Thread(target=http.serve_forever,daemon=True)
                thread.start()
                try:
                    url=f'http://127.0.0.1:{http.server_port}/api/'
                    with urlopen(url+'data',timeout=15) as response:
                        data=json.load(response)
                    self.assertIn('shopping',data['studies'])
                    self.assertEqual(len(data['policies']),6)
                    self.assertIn(data['studySource'],('live','reference'))
                    self.assertEqual(data['bank']['bars'],4)
                    with urlopen(url+'state',timeout=5) as response:
                        self.assertIn('version',json.load(response))
                finally:
                    http.shutdown()
                    thread.join()

    def test_workspace_detects_changes(self):
        import sync
        with tempfile.TemporaryDirectory() as tmp:
            db=Path(tmp)/'db'
            first=sync.snapshot(db)
            db.write_text('new record')
            self.assertNotEqual(first,sync.snapshot(db))
            self.assertEqual(sync.snapshot(db),sync.snapshot(db))

    def test_bank_fixtures_feed_model(self):
        from model import bank_rules
        with patch('model.bank_rules',return_value={**bank_rules(),'reserve':25}):
            rich=simulate(self.c)['bench']['Bank']['net']
        self.assertGreater(rich,simulate(self.c)['bench']['Bank']['net'])

    def test_chapter_target_and_log(self):
        from catalog import pacing
        self.assertEqual(len(set(pacing()['chapter'])),16)
        with tempfile.TemporaryDirectory() as tmp, patch.object(server,'DB',Path(tmp)/'db'):
            for outcome,minutes in [('Completed',86),('Stopped early',35)]:
                server.records('chapter',dict(outcome=outcome,minutes=minutes))
            self.assertEqual([r['minutes'] for r in server.records()],[35,86])
            self.assertEqual(server.records()[0]['chapter'],pacing()['chapter'])
            for invalid in [0,-1,'NaN','1.5']:
                with self.assertRaises(ValueError):
                    server.records('chapter',dict(outcome='Completed',minutes=invalid))
            self.assertEqual(len(server.records()),2)

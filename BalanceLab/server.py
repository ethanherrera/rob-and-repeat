"""Single-user localhost server. Only structured local experiments and observations are writable."""
import careers
import argparse, json, mimetypes, sqlite3
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer
from urllib.parse import unquote, urlsplit
from contextlib import closing
from model import ROOT,HERE,SITES,bank_rules,simulate,fingerprint
from catalog import catalog, pacing
from sync import Sync
from compare import compare
from functools import lru_cache
import io, csv


@lru_cache(maxsize=2)
def policy_table(version,defaults):
    out=io.StringIO()
    compare(out,json.loads(defaults))
    rows=list(csv.DictReader(io.StringIO(out.getvalue())))
    if any(r['inputs']!=version for r in rows):
        raise ValueError('Inputs changed during comparison. Retrying.')
    return rows


sync=Sync()

DB=HERE/'.local/lab.sqlite3'


def records(action=None, data=None):
    DB.parent.mkdir(exist_ok=True)
    with closing(sqlite3.connect(DB)) as db, db:
        db.execute('CREATE TABLE IF NOT EXISTS records (id INTEGER PRIMARY KEY, kind TEXT, stamp TEXT DEFAULT CURRENT_TIMESTAMP, payload TEXT)')
        if action=='delete':
            db.execute('DELETE FROM records WHERE id=?',(int(data['id']),))
        if action=='save':
            title=str(data['title']).strip()[:60]
            if not title: raise ValueError('Give this run a name')
            run=simulate(data['config'])
            if run['hash']!=data['hash']: raise ValueError('Game data changed. Run again before saving.')
            db.execute('INSERT INTO records(kind,payload) VALUES (?,?)',('run',json.dumps(dict(title=title,run=run))))
        if action=='chapter':
            target=pacing()
            duration=int(data['minutes'])
            if str(duration)!=str(data['minutes']) or not 1<=duration<=10080:
                raise ValueError('Enter whole minutes from 1 to 10080')
            if data['outcome'] not in ('Completed','Stopped early'):
                raise ValueError('Unknown chapter outcome')
            entry=dict(minutes=duration,outcome=data['outcome'],hash=fingerprint(),**target)
            db.execute('INSERT INTO records(kind,payload) VALUES (?,?)',('chapter',json.dumps(entry)))
        if action=='log':
            if data['site'] not in SITES or data['outcome'] not in ['Escaped','Killed','Arrested','Abandoned']:
                raise ValueError('Unknown route or outcome')
            minutes=float(data['minutes'])
            net=int(data['net'])
            if not 0<minutes<=600 or abs(net)>10000000: raise ValueError('Check minutes and cash')
            entry=dict(site=data['site'],outcome=data['outcome'],minutes=minutes,net=net,hash=fingerprint())
            db.execute('INSERT INTO records(kind,payload) VALUES (?,?)',('raid',json.dumps(entry)))
        return [dict(id=i,kind=k,date=t,**json.loads(p)) for i,k,t,p in db.execute('SELECT * FROM records ORDER BY id DESC')]


class Handler(BaseHTTPRequestHandler):
    def log_request(self,code='-',size='-'):
        if self.path!='/api/state' or code!=200: super().log_request(code,size)

    def send(self,data,code=200,mime='application/json'):
        if not isinstance(data,bytes): data=json.dumps(data,allow_nan=False).encode()
        self.send_response(code)
        self.send_header('Content-Type',mime)
        self.send_header('Content-Length',str(len(data)))
        self.send_header('X-Content-Type-Options','nosniff')
        self.send_header('Cache-Control','no-cache')
        self.send_header('Content-Security-Policy',"default-src 'self'; style-src 'self' 'unsafe-inline'; frame-ancestors 'none'; object-src 'none'")
        self.end_headers()
        try: self.wfile.write(data)
        except (BrokenPipeError,ConnectionResetError): pass

    def local(self):
        return self.headers.get('Host') in [f'{h}:{self.server.server_port}' for h in ['127.0.0.1','localhost']]

    def do_GET(self):
        if not self.local(): return self.send_error(403)
        path=unquote(urlsplit(self.path).path)
        if path in ('/api/state','/api/data'):
            try:
                state=sync.check(DB,force=path=='/api/data',retry=self.path.endswith('?retry=1'))
                state=dict(state,saveVersion=careers.version())
                if path=='/api/state': return self.send(state)
                current=json.loads((HERE/'scenario.json').read_text())
                live=simulate(current)
                policies=policy_table(live['hash'],json.dumps(current,sort_keys=True))
                return self.send(dict(**catalog(sync.source),baseline=json.loads((HERE/'baseline.json').read_text()),
                                      bank=bank_rules(),live=live,policies=policies,careers=careers.snapshots(DB),records=records(),**state))
            except (ValueError,OSError,KeyError,IndexError,AttributeError,TypeError,ZeroDivisionError) as e:
                return self.send({'error':f'Check game definitions: {e}'},422)
        if path.startswith('/Assets/'):
            parent=ROOT/'Assets'
            file=parent/path[8:]
            if file.suffix.lower() not in ['.png','.jpg','.wav','.ttf']: return self.send_error(404)
        elif path.startswith('/models/'):
            parent=HERE/'.local/models'
            file=parent/path[8:]
        else:
            parent=HERE/'web'
            file=parent/('index.html' if path=='/' else path[1:])
        if not file.resolve().is_relative_to(parent.resolve()) or not file.is_file(): return self.send_error(404)
        self.send(file.read_bytes(),mime=mimetypes.guess_type(file)[0] or 'application/octet-stream')

    def do_POST(self):
        if not self.local() or self.headers.get('Origin')!='http://'+self.headers['Host'] or self.headers.get_content_type()!='application/json':
            return self.send_error(403)
        try:
            length=int(self.headers.get('Content-Length',0))
            if not 0<length<=(careers.LIMIT if self.path=='/api/import' else 16384): return self.send_error(413)
            data=json.loads(self.rfile.read(length))
            if self.path in ('/api/import','/api/forget'):
                try: return self.send(careers.snapshots(DB,self.path[5:],data))
                except (ValueError,TypeError,KeyError,AttributeError,RecursionError,OverflowError,OSError):
                    return self.send({'error':'Choose a valid career saved with playtime tracking.'},400)
            if self.path=='/api/run': return self.send(simulate(data))
            if self.path in ['/api/save','/api/delete','/api/log','/api/chapter']: return self.send(records(self.path[5:],data))
            self.send_error(404)
        except (ValueError,KeyError,TypeError,OverflowError,AttributeError,RecursionError) as e: self.send({'error':str(e)},400)


if __name__=='__main__':
    args=argparse.ArgumentParser()
    args.add_argument('--port',type=int,default=8742)
    server=ThreadingHTTPServer(('127.0.0.1',args.parse_args().port),Handler)
    print(f'Balance Lab at http://127.0.0.1:{server.server_port}',flush=True)
    server.serve_forever()

"""Poll only while a dashboard is open. Serialize background work across tabs."""
import hashlib, json, os, shutil, subprocess, sys, tempfile, threading, time
from pathlib import Path
from model import ROOT,HERE,LOOT
from catalog import ECON,thumbnail

CACHE=HERE/'.local'
STUDIES=CACHE/'studies'
STUDY_NAMES=('availability','shopping','cash','extraction')


def study_inputs():
    return [ECON/'simulate.py',*(LOOT/(s+'.json') for s in ('Goods','Jewelry','Corner','Market','Royale'))]


def study_key():
    h=hashlib.sha256()
    for p in study_inputs(): h.update(p.read_bytes())
    return h.hexdigest()[:16]


def build_study(key):
    # A simultaneous edit cannot mix two versions of the game tables in a report.
    with tempfile.TemporaryDirectory(dir=CACHE) as work:
        work=Path(work)
        loot=work/'Assets/Resources/Loot'
        loot.mkdir(parents=True)
        for p in study_inputs():
            shutil.copyfile(p,(work if p.suffix=='.py' else loot)/p.name)
        if study_key()!=key: return
        with (CACHE/'studies.log').open('w') as log:
            subprocess.run([sys.executable,'-I','simulate.py'],cwd=work,stdout=log,
                           stderr=subprocess.STDOUT,check=True,timeout=180)
        if study_key()!=key: return
        STUDIES.mkdir(exist_ok=True)
        for name in STUDY_NAMES:
            (work/(name+'.csv')).replace(STUDIES/(name+'.csv'))
        (STUDIES/'key').write_text(key)


def preview_key():
    h=hashlib.sha256()
    missing=False
    for p in sorted((ROOT/'Assets').rglob('*.fbx')):
        if p.is_symlink(): continue
        if not thumbnail(p):
            missing=True
            h.update(f'{p}:{p.stat().st_mtime_ns}'.encode())
    return h.hexdigest() if missing else None


def render_models():
    blender=os.getenv('BLENDER') or shutil.which('blender') or '/Applications/Blender.app/Contents/MacOS/Blender'
    with (CACHE/'models.log').open('w') as log:
        subprocess.run([blender,'-b','-t','2','--factory-startup','--disable-autoexec',
                        '--python-exit-code','1','-P',str(HERE/'render.py')],
                       stdout=log,stderr=subprocess.STDOUT,check=True,timeout=900)


def snapshot(db):
    h=hashlib.sha256()
    paths=[db,HERE/'targets.json',HERE/'scenario.json',HERE/'baseline.json',*ECON.glob('*.csv'),ECON/'simulate.py']
    for root,dirs,files in os.walk(ROOT/'Assets'):
        dirs[:]=[d for d in dirs if not d.startswith('.')]
        paths.extend(Path(root)/f for f in files if not f.startswith('.'))
    for p in sorted(paths):
        try: st=p.stat()
        except FileNotFoundError: continue
        h.update(f'{p}:{st.st_mtime_ns}:{st.st_size}'.encode())
    revision=subprocess.run(['git','rev-parse','--short','HEAD'],cwd=ROOT,
                            capture_output=True,text=True).stdout.strip()
    h.update(revision.encode())
    return h.hexdigest()[:16],revision


class Sync:
    def __init__(self):
        self.lock=threading.Lock()
        self.running=''
        self.failures={}
        self.generation=0
        self.latest=None
        self.checked=0
        self.source=ECON

    def execute(self,kind,key,job):
        try:
            job()
        except Exception as error:
            print(f'{kind}: {error}',flush=True)
            with self.lock: self.failures[kind]=key
        finally:
            with self.lock:
                self.running=''
                self.generation+=1
                self.checked=0

    def check(self,db,force=False,retry=False):
        with self.lock:
            if retry: self.failures.clear()
            now=time.monotonic()
            if not force and self.latest and now-self.checked<1: return self.latest
            CACHE.mkdir(exist_ok=True)
            version,rev=snapshot(db)
            key=study_key()
            fresh=(STUDIES/'key').exists() and (STUDIES/'key').read_text()==key and all(
                (STUDIES/(n+'.csv')).exists() for n in STUDY_NAMES)
            self.source=STUDIES if fresh else ECON
            todo=[]
            if not fresh: todo.append(('studies',key,lambda:build_study(key)))
            preview=preview_key()
            if preview: todo.append(('models',preview,render_models))
            errors=[]
            for kind,token,job in todo:
                if self.failures.get(kind)==token:
                    errors.append(kind)
                elif not self.running:
                    self.running=kind
                    threading.Thread(target=self.execute,args=(kind,token,job),daemon=True).start()
            self.checked=now
            self.latest=dict(version=f'{version}-{self.generation}',revision=rev,
                             updating=self.running,failed=errors,studySource='live' if fresh else 'reference')
            return self.latest

# rts/tools/Solstice/setup.py
"""Assemble the local Unity worktree from two authenticated release archives. No network, commit or push."""
from pathlib import Path
from zipfile import ZipFile
from tempfile import TemporaryDirectory
import csv,hashlib,json,re,shutil,subprocess,sys

root=Path(__file__).resolve().parents[3]
downloads=Path(sys.argv[1]).resolve() if len(sys.argv)>1 else Path.home()/'Downloads'
releases=[
 ('RTSGame-Unity-V11.zip','263f1677dd91a4ca449413c9fea6ef9afeb5741bc3820932adb055559165940c','Playback.patch'),
 ('Solstice-Unity-V18.zip','f744533909070702eb667eb9e02091dff37ff70aec63d2a34753ef7aa09fcf31','V11-to-V18.patch')]
game=Path('rts/src/Game')
assets=game/'Assets'
# The PC branch can already have the archives plus local scene, terrain and Wave edits.
# Apply only the presentation delta in that case. Never rerun a full import over those edits.
timing = assets/'Resources/ElementalTiming.csv'
patch_file = Path(__file__).with_name('shot-timing.patch')

def check_delays():
    """Fail before changing files if data and presentation disagree."""
    with (root/timing).open(encoding='utf-8-sig', newline='') as f:
        rows = list(csv.DictReader(f))
    if len(rows) != 18 or len({r['id'] for r in rows}) != 18:
        raise SystemExit('Expected 18 unique shot profiles.')
    for row in rows:
        unit = root/'rts/data/units'/(row['id'].replace('.', '/')+'.json')
        definition = json.loads(re.sub(r'//.*', '', unit.read_text(encoding='utf-8-sig')))
        if row['hit_delay_ticks'] != '2' or definition['weapon']['hit_delay_ticks'] != 2:
            raise SystemExit('Expected original two-tick delay for '+row['id'])

def retime(directory):
    """Use Git's atomic context checks, including on an already patched worktree."""
    command = ['git','apply','--ignore-space-change']
    patch = str(patch_file.resolve())
    if subprocess.run(command+['--reverse','--check',patch],cwd=directory,capture_output=True).returncode == 0:
        return
    subprocess.run(command+['--check',patch],cwd=directory,check=True)
    subprocess.run(command+[patch],cwd=directory,check=True)

check_delays()
if sys.argv[1:] == ['--timing-only']:
    retime(root)
    print('Original two-tick timings verified. Existing Unity presentation updated.')
    raise SystemExit(0)

if subprocess.check_output(['git','status','--porcelain','--',str(assets)],cwd=root):
    raise SystemExit('Use a fresh worktree with no pending changes under Assets.')
with TemporaryDirectory(prefix='solstice-') as tmp:
    stage=Path(tmp)
    subprocess.run(['git','init','-q'],cwd=stage,check=True)
    for name,sha,patch in releases:
        source=downloads/name
        if not source.is_file() or hashlib.sha256(source.read_bytes()).hexdigest()!=sha:
            raise SystemExit('Missing or different release: '+str(source))
        with ZipFile(source) as z:
            data=z.read(patch)
            for line in data.decode().splitlines():
                if line.startswith('--- a/rts/src/Game/'):
                    path=Path(line[6:])
                    if not (stage/path).exists():
                        (stage/path).parent.mkdir(parents=True,exist_ok=True)
                        shutil.copyfile(root/path,stage/path)
            # The branch already includes timing and simulation. Apply just the Game hunks.
            subprocess.run(['git','apply','--include=rts/src/Game/*','-'],input=data,cwd=stage,check=True)
            for member in z.namelist():
                # The legacy atlas ships a slower table. Keep the one checked into the branch.
                if member == 'Assets/Resources/ElementalTiming.csv':
                    continue
                if member.startswith('Assets/') and not member.endswith(('.meta','/')):
                    out=stage/game/member
                    out.parent.mkdir(parents=True,exist_ok=True)
                    out.write_bytes(z.read(member))
    retime(stage)
    files=[p.relative_to(stage) for p in (stage/assets).rglob('*') if p.is_file()]
    for p in files:
        target=root/p
        if not target.resolve().is_relative_to(root/assets) or target.is_symlink():
            raise SystemExit('Unexpected output location: '+str(target))
        if target.exists() and target.read_bytes()!=(stage/p).read_bytes():
            subprocess.run(['git','ls-files','--error-unmatch','--',str(p)],cwd=root,stdout=subprocess.DEVNULL,check=True)
    for p in files:
        (root/p).parent.mkdir(parents=True,exist_ok=True)
        shutil.copyfile(stage/p,root/p)
    print('Verified both archives and installed',len(files),'Unity files. Existing .meta files preserved.')

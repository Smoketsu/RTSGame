# rts/tools/Solstice/setup.py
"""Assemble the local Unity worktree from two authenticated release archives. No network, commit or push."""
from pathlib import Path
from zipfile import ZipFile
from tempfile import TemporaryDirectory
import hashlib,shutil,subprocess,sys

root=Path(__file__).resolve().parents[3]
downloads=Path(sys.argv[1]).resolve() if len(sys.argv)>1 else Path.home()/'Downloads'
releases=[
 ('RTSGame-Unity-V11.zip','263f1677dd91a4ca449413c9fea6ef9afeb5741bc3820932adb055559165940c','Playback.patch'),
 ('Solstice-Unity-V18.zip','f744533909070702eb667eb9e02091dff37ff70aec63d2a34753ef7aa09fcf31','V11-to-V18.patch')]
game=Path('rts/src/Game')
assets=game/'Assets'
if not (root/assets/'Resources/ElementalTiming.csv').is_file():
    raise SystemExit('Start from the Solstice review branch.')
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
                if member.startswith('Assets/') and not member.endswith(('.meta','/')):
                    out=stage/game/member
                    out.parent.mkdir(parents=True,exist_ok=True)
                    out.write_bytes(z.read(member))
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

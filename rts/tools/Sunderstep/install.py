"""Install Sunderstep beside existing maps. Run with Unity closed."""
import hashlib,argparse,json,os,struct,tempfile
from pathlib import Path

def verify(grid,blob):
    def check(ok,reason):
        if not ok: raise ValueError('Invalid Sunderstep bake: '+reason)
    m=json.loads(grid)
    check(m['id']=='sunderstep' and m['width_tiles']==m['height_tiles']==96,'map ID or size')
    check(m['core']=={'x':48,'y':48,'radius_tiles':6},'Core')
    raw=bytes(int(c)+(8 if r=='R' else 0) for c,r in zip(''.join(m['height_rows']),''.join(m['ramp_rows'])))
    check(len(raw)==9216 and raw==raw[::-1],'symmetry')
    header=b'SOL2'+raw+bytes([len(m['resource_fields'])])+b''.join(bytes([f['x'],f['y'],int(f['kind']=='rare')]) for f in m['resource_fields'])
    check(blob.startswith(header),'terrain or fields')
    size,nv,nf=struct.unpack_from('<iii',blob,len(header))
    offset=len(header)+12+size*size*3+nv*12
    check(size==2304 and nv>0 and nf>=36864 and len(blob)==offset+18*nf,'size')
    for i,(a,b,c,tile,kind) in enumerate(struct.iter_unpack('<IIIHB3x',memoryview(blob)[offset:])):
        check(max(a,b,c)<nv and tile<9216 and kind<=9,'triangle')
        if i<36864:check(kind==0 and tile==i//4,'ramp fan order')
        else:check(kind!=0,'duplicate floor')
    return nv,nf

def hook(data):
    old=b'if (g.Map.Id != "prototype_1v1" || g.Width != Width || g.Height != Width) return null;'
    new=b'if ((g.Map.Id != "prototype_1v1" && g.Map.Id != "sunderstep") || g.Width != Width || g.Height != Width) return null;'
    reader=b'var data = Resources.Load<TextAsset>("Solstice");'
    select=b'var data = Resources.Load<TextAsset>(g.Map.Id == "sunderstep" ? "Sunderstep" : "Solstice");'
    if data.count(new)==1 and data.count(select)==1:return data
    if data.count(old)!=1 or data.count(reader)!=1 or b'"sunderstep"' in data:
        raise ValueError('Unexpected SolsticeSurface.cs. Use the two edits in integration.diff for your branch.')
    return data.replace(old,new).replace(reader,select)

def main():
    args=argparse.ArgumentParser(description=__doc__)
    args.add_argument('root',type=Path,help='RTSGame checkout')
    args.add_argument('--check',action='store_true',help='Validate only')
    args.add_argument('--data-only',action='store_true',help='Install the simulation map and scripts only')
    a=args.parse_args()
    src=Path(__file__).resolve().parent
    root=a.root.resolve()/'rts'
    asset=root/'src/Game/Assets'
    view=asset/'Scripts/Terrain/SolsticeSurface.cs'
    resources=asset/'Resources'
    if not (root/'data/maps/prototype_1v1.json').is_file():raise ValueError('Choose the RTSGame root.')
    files={root/'data'/p.relative_to(src):p.read_bytes() for pattern in ('maps/sunderstep.json','scripts/sunderstep_*.json') for p in src.glob(pattern)}
    if len(files)!=18:raise ValueError('Expected the map and seventeen scripts.')
    if not a.data_only:
        baked=src/'art/Sunderstep.bytes'
        if not baked.is_file():raise ValueError('Run source/canyon.py or copy the matching Sunderstep.bytes into the art folder.')
        mesh=baked.read_bytes()
        print('Verified %d vertices and %d triangles.'%verify(files[root/'data/maps/sunderstep.json'],mesh))
    before=None
    release_one={'data/maps/sunderstep.json': '8ea85f8d7a953160290ce231b904afbfd7602f6e2643e6b2b5a74e0d466114fa', 'src/Game/Assets/Resources/Sunderstep.bytes': '1105fa5784fe54d1974c88f7aa6da5c0d48a9f74ba797950de5db0ef0fc38da8'}
    if not a.data_only:
        if not all(p.is_file() for p in (view,resources/'SolsticeSurface.shader',resources/'Solstice.bytes')):
            raise ValueError('The full install needs the V18 presentation files. Use --data-only for a headless checkout.')
        files[resources/'Sunderstep.bytes']=mesh
        before=view.read_bytes()
        files[view]=hook(before)
    todo={}
    for p,b in files.items():
        old=p.read_bytes() if p.exists() else None
        clean=old.replace(b'\r\n',b'\n') if old and p.suffix=='.json' else old
        if old==b or (p.suffix=='.json' and clean==b.replace(b'\r\n',b'\n')):continue
        prior=old is not None and release_one.get(p.relative_to(root).as_posix())==hashlib.sha256(clean).hexdigest()
        if old is not None and not prior and (p!=view or old!=before):raise ValueError('Local edits at '+str(p))
        if not p.parent.is_dir():raise ValueError('Missing folder '+str(p.parent))
        todo[p]=old
        print('Update',p.relative_to(root))
    if not todo:print('Already installed.');return
    if a.check:return
    with tempfile.TemporaryDirectory(dir=root) as d:
        staged=Path(d)
        for p in todo:(staged/p.name).write_bytes(files[p])
        done=[]
        try:
            for p,old in todo.items():
                if (p.read_bytes() if p.exists() else None)!=old:raise RuntimeError('Changed while staging: '+str(p))
                os.replace(staged/p.name,p)
                done.append(p)
        except BaseException:
            for p in reversed(done):
                if todo[p] is None:p.unlink()
                else:p.write_bytes(todo[p])
            raise
    print('Sunderstep installed.')
if __name__=='__main__':main()

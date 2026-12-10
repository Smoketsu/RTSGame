# rts/docs/reports/fire_vs_water/mixfights.py
# Prints mean-of-both-seats margins (first side's value left minus the other's) for the mix pairs of a scratch fight sweep: usage mixfights.py <fights.jsonl> ...
import json, sys
PAIRS = [('fire_ai_mix','water_ai_mix'),('fire_game_vw','water_game_vf'),('fire_game_vw','water_ai_mix'),('fire_ai_mix','water_game_vf'),('earth_game_vw','water_game_ve')]
for p in sys.argv[1:]:
    F=[json.loads(l) for l in open(p)]
    out=[]
    for case in ('flat','flooded'):
        for a,b in PAIRS:
            ms=[]
            for f in F:
                if f['case']!=case: continue
                if (f['seat0'],f['seat1'])==(a,b): ms.append(f['left0']-f['left1'])
                if (f['seat0'],f['seat1'])==(b,a): ms.append(f['left1']-f['left0'])
            out.append('%s %s-%s %s' % (case,a,b,' / '.join('%+.3f'%m for m in ms)+(' mean %+.3f'%(sum(ms)/len(ms)) if ms else '')))
    print('==',p); print('\n'.join(out))

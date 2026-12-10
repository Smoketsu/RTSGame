# rts/docs/reports/fire_vs_water/compare.py
# Paired comparison of fire_vs_water variants against the control on the same games (base seed 7701042219): usage compare.py <variant> ...
# Prints, per variant: games, Fire wins, games flipped each way against the control, medians of army supply at 180/300/450 s, workers lost, Burnout casts, end tick; also checks the control against the re-measure records.
import json, sys, statistics as st, os
S='/tmp/claude-0/-home-user-RTSGame/939578b4-ce89-5084-a935-f29030da5d28/scratchpad/firewater/out'
REF='/home/user/RTSGame/rts/docs/reports/remeasure_p009_p011/fire_vs_water/balance.jsonl'
def load(p): return {r['game']:r for r in (json.loads(l) for l in open(p)) if 'matchup' in r}
def side(r,f): return 0 if r['slot0']==f else 1
def fw(r): return r['result']=='slot%d'%side(r,'fire')
def med(x): x=[v for v in x if v is not None]; return st.median(x) if x else None
ref=load(REF)
ctl=load(os.path.join(S,'control','balance.jsonl'))
same=sum(1 for g,r in ctl.items() if (r['result'],r['end_tick'],r['state_hash'])==(ref[g]['result'],ref[g]['end_tick'],ref[g]['state_hash']))
print('control games %d, identical to re-measure (result, end tick, state hash): %d; content digest %s vs %s' % (len(ctl), same, next(iter(ctl.values()))['content_digest'], ref[0]['content_digest']))
def row(name, R, base):
    gs=sorted(R); n=len(gs)
    w=sum(fw(R[g]) for g in gs)
    up=sum(1 for g in gs if fw(R[g]) and not fw(base[g])); down=sum(1 for g in gs if not fw(R[g]) and fw(base[g]))
    S_=lambda g,f: R[g]['summary%d'%side(R[g],f)]
    a=lambda f,i: med([S_(g,f)['army_supply'][i] for g in gs])
    print('%-10s n=%d FireWins=%d (base %d; Water->Fire %d, Fire->Water %d) | Water army 180/300/450 %s/%s/%s | Fire army %s/%s/%s | Water workers lost %s | Fire workers lost %s | Burnout %s | Water income_60@300 %s | end %s' % (
        name,n,w,sum(fw(base[g]) for g in gs),up,down,a('water',0),a('water',1),a('water',2),a('fire',0),a('fire',1),a('fire',2),
        med([S_(g,'water')['worker_losses'] for g in gs]),med([S_(g,'fire')['worker_losses'] for g in gs]),
        med([S_(g,'fire')['mechanics'].get('burnout',0) for g in gs]), med([S_(g,'water')['income_60'][1] for g in gs]), med([R[g]['end_tick'] for g in gs])))
row('control',ctl,ctl)
for v in sys.argv[1:]:
    p=os.path.join(S,v,'balance.jsonl')
    if not os.path.exists(p): continue
    R=load(p); base={g:(ctl[g] if g in ctl else ref[g]) for g in R}
    row(v,R,base)

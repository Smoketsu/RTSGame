# rts/docs/reports/fire_vs_water/cells.py
# Compares one faction's side across --balance cells: usage cells.py <balance.jsonl>:<faction> ...
import json, sys, statistics as st
def med(x): x=[v for v in x if v is not None]; return st.median(x) if x else None
def load(p): return [json.loads(l) for l in open(p) if '"matchup"' in l]
for arg in sys.argv[1:]:
    path, fac = arg.rsplit(':',1)
    recs = load(path); S=[]; wins=0
    for r in recs:
        k = 0 if r['slot0']==fac else 1
        if r['slot0']==r['slot1']: k=0
        s = r['summary%d'%k]; S.append((r,s,k))
        wins += r['result']=='slot%d'%k
    n=len(S)
    print('==',path.split('/')[-3:-1],fac,'games',n,'wins',wins)
    inc = [[s['income'][b][0] if b<len(s['income']) else None for (r,s,k) in S] for b in range(0,20,2)]
    print(' income common per bucket (med, every 2nd 30s?):', [med(c) for c in inc])
    print(' income_60 med:', [med([s['income_60'][i] for (r,s,k) in S]) for i in range(3)])
    print(' army_supply med:', [med([s['army_supply'][i] for (r,s,k) in S]) for i in range(3)])
    print(' workers med:', [med([s['workers'][i] for (r,s,k) in S]) for i in range(3)])
    print(' worker_losses med, pre-ov:', med([s['worker_losses'] for (r,s,k) in S]), med([s['worker_losses_pre_overrun'] for (r,s,k) in S]))
    print(' overrun_second med (None->excluded), count:', med([s['overrun_second'] for (r,s,k) in S]), sum(s['overrun_second'] is not None for (r,s,k) in S))
    print(' drop-offs: 2nd depot tick med', med([s['drop_off_ticks'][1] if len(s['drop_off_ticks'])>1 else None for (r,s,k) in S]),' count med', med([len(s['drop_off_ticks']) for (r,s,k) in S]), ' lost med', med([sum(1 for a,b in s['drop_off_life'] if b!=-1) for (r,s,k) in S]))
    tr={}
    for (r,s,k) in S:
        for u,c in s['trained'].items(): tr[u]=tr.get(u,0)+c
    print(' trained per game:', {u:round(c/n,1) for u,c in sorted(tr.items())})
    mech={}
    for (r,s,k) in S:
        for u,c in s['mechanics'].items(): mech[u]=mech.get(u,0)+c
    print(' mechanics per game:', {u:round(c/n,1) for u,c in sorted(mech.items())})
    print(' spent common med', med([s['spent_common'] for (r,s,k) in S]), 'army common med', med([s['spent']['army'][0] for (r,s,k) in S]),'producers', [med([s['producers'][i] for (r,s,k) in S]) for i in range(3)])
    print(' end tick med', med([r['end_tick'] for (r,s,k) in S]), 'hq_moves games', sum(1 for (r,s,k) in S if s['hq_moves']))

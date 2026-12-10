# rts/docs/reports/fire_vs_water/trade.py
# Whole-game value lost by each side (cost_common + cost_rare of every unit lost, workers and structures split out) from a traced rejected_<cell>.jsonl: usage trade.py <rejected.jsonl> <factionA> <factionB>
import json, sys, re, glob, statistics as st
U='/home/user/RTSGame/rts/data/units'
cost={}; kind={}
for p in glob.glob(U+'/*/*.json'):
    t=re.sub(r'^\s*//.*$','',open(p).read(),flags=re.M); u=json.loads(t)
    cost[u['id']]=u.get('cost_common',0)+u.get('cost_rare',0)
    kind[u['id']]='worker' if 'can_gather' in u else ('struct' if u.get('speed_tiles_per_second',0)==0 else 'army')
path,a,b=sys.argv[1:4]
rows=[]
for l in open(path):
    d=json.loads(l); sides={}
    for lu in d['lost_units']:
        for k,v in lu.items():
            f=k.split('.')[0]; s=sides.setdefault(f,{'army':0,'worker':0,'struct':0})
            s[kind.get(k,'struct')]+=v*cost.get(k,0)
    rows.append(sides)
for f in (a,b):
    print(f,'median value lost army/worker/struct:',[st.median(r.get(f,{}).get(x,0) for r in rows) for x in ('army','worker','struct')])
ratio=[r.get(b,{}).get('army',0)/max(1,r.get(a,{}).get('army',0)) for r in rows]
print('median army value lost ratio %s/%s: %.3f' % (b,a,st.median(ratio)))

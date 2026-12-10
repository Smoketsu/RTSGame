# rts/docs/reports/fire_vs_water/compare2.py
# Paired comparison of a variant cell against the re-measure records of the same games (base seed 7701042219): usage compare2.py <out folder> <matchup>
# Prints Fire wins in the variant and the re-measure on the same game indices, flips each way, two-sided sign-test p, and Fire / other army supply at 300 and 450 s (medians).
import json, sys, statistics as st, math
REF='/home/user/RTSGame/rts/docs/reports/remeasure_p009_p011/%s/balance.jsonl'
def load(p): return {r['game']:r for r in (json.loads(l) for l in open(p)) if 'matchup' in r}
folder, m = sys.argv[1:3]
R=load(folder+'/balance.jsonl'); ref=load(REF%m)
def side(r,f): return 0 if r['slot0']==f else 1
fw=lambda r: r['result']=='slot%d'%side(r,'fire')
other=[f for f in m.split('_vs_') if f!='fire'][0]
gs=sorted(R); up=sum(1 for g in gs if fw(R[g]) and not fw(ref[g])); dn=sum(1 for g in gs if not fw(R[g]) and fw(ref[g]))
k=min(up,dn); n=up+dn; p=min(1.0,2*sum(math.comb(n,i) for i in range(k+1))/2**n) if n else 1.0
med=lambda x: st.median(x)
a=lambda RR,f,i: med([RR[g]['summary%d'%side(RR[g],f)]['army_supply'][i] for g in gs if RR[g]['summary%d'%side(RR[g],f)]['army_supply'][i] is not None] or [0])
print('%s %s n=%d Fire wins %d (re-measure same games %d); flips to Fire %d, to %s %d, sign p %.4f; Fire army 300/450 %s/%s (was %s/%s); %s army %s/%s (was %s/%s); end tick %s (was %s)' % (
  folder.split('/')[-1], m, len(gs), sum(fw(R[g]) for g in gs), sum(fw(ref[g]) for g in gs), up, other, dn, p,
  a(R,'fire',1), a(R,'fire',2), a(ref,'fire',1), a(ref,'fire',2), other, a(R,other,1), a(R,other,2), a(ref,other,1), a(ref,other,2),
  med([R[g]['end_tick'] for g in gs]), med([ref[g]['end_tick'] for g in gs])))

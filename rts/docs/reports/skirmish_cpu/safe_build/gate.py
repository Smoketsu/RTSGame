# rts/docs/reports/skirmish_cpu/safe_build/gate.py: analysis of the safe_build evaluation (reads the --out files and the 48 --raid-trace files in the scratch folder S, prints the decision-rule rows and writes paired_rows.csv). Run as python3 -I gate.py with S set below; depends on ana.py of the depot_defence report (not copied; it only parses the trace lines). Reads files, changes no game.
import json,sys,re,statistics as st,collections,csv
S='/tmp/claude-0/-home-user-RTSGame/939578b4-ce89-5084-a935-f29030da5d28/scratchpad/safe_build'
sys.path.insert(0,S+'/py')
from ana import *
ARMS=['aggressive_s5','aggressive_s5_rxdd','aggressive_s5_rxds']
SH={'aggressive_s5':'ctl','aggressive_s5_rxdd':'std','aggressive_s5_rxds':'cand'}
def seeded(p,f):
    out={}
    for l in open('%s/O/seeded/%s_%s.jsonl'%(S,p,f)):
        d=json.loads(l)
        m={x['number']:x for x in d['parts']}
        cov=d['raid_observation']['completed_coverage']
        out[d['game']]=dict(d1=m[1]['passed'],loss=int(m[2]['metric'].split('=')[1]),l_ok=m[2]['passed'],hash=d['final_hash'],seed=d['seed'],cov=cov['passed'],covwhy=cov.get('reason'))
    return out
def single(p,f,g):
    fn='%s/O/single/%s_%s_%d.jsonl'%(S,p,f,g)
    a=analyse(fn); L=load(fn)
    sd=[d for d in L if d['type']=='static_defences' and d['s']<=330]
    a['towers330']=len(sd[-1]['list'].split(',')) if sd and sd[-1]['list'] else 0
    ar=[d for d in L if d['type']=='army' and d['s']<=330]
    a['army330']=ar[-1]['army_supply'] if ar else None
    a['idle']=round(sum(w['idle'] for w in a['waves']),2)
    a['inc1']=a['waves'][0]['inc'][2]; a['inc2']=a['waves'][1]['inc'][2]
    a['builders']=sum(1 for d in L if d['type']=='worker_death' and d['order']['build']!='None')
    a['ref_counts']=collections.Counter(d['reason'] for d in L if d['type']=='defence_refusal')
    a['ordered']=[o['reason'] for o in a['orders']]
    txt=open(fn.replace('.jsonl','.txt')).read()
    m=re.search(r'p1=(PASS|FAIL) .*?p2=(PASS|FAIL) max_workers_lost_in_wave=(\d+)',txt)
    a['resp']=(m.group(1)=='PASS',int(m.group(3)))
    return a
def med(x): return st.median(x)
data={}
for f in ('skai','water'):
    for p in ARMS:
        sdd=seeded(p,f)
        data[(f,p)]=[dict(s=sdd[g],t=single(p,f,g)) for g in range(8)]
mism=0
for k,v in data.items():
    for g,r in enumerate(v):
        if r['t']['resp']!=(r['s']['d1'],r['s']['loss']): mism+=1; print('MISMATCH',k,g,r['t']['resp'],r['s'])
print('traced vs seeded mismatches',mism,'of',len(data)*8)
rows=[['faction','game','seed','arm','p1_defence_nearby','p2_worst_wave_losses','both_pass','completed_coverage','final_hash','idle_worker_s','income_after_wave1','income_after_wave2','builders_killed','worker_deaths','defences_330s','army_330s','orders_by_note']]
verdict={}
for f in ('skai','water'):
    print('\n###',f)
    ctrl=data[(f,'aggressive_s5')]; stdv=data[(f,'aggressive_s5_rxdd')]; cand=data[(f,'aggressive_s5_rxds')]
    for p in ARMS:
        v=data[(f,p)]
        for g,r in enumerate(v):
            rows.append([f,g,r['s']['seed'],SH[p],int(bool(r['s']['d1'])),r['s']['loss'],int(bool(r['s']['d1'] and r['s']['l_ok'])),{True:1,False:0,None:'NA'}[r['s']['cov']],r['s']['hash'],r['t']['idle'],r['t']['inc1'],r['t']['inc2'],r['t']['builders'],r['t']['deaths'],r['t']['towers330'],r['t']['army330'],';'.join(r['t']['ordered'])])
    def both(r): return bool(r['s']['d1'] and r['s']['l_ok'])
    res={}
    for p in ARMS:
        v=data[(f,p)]
        res[p]=dict(both=sum(both(r) for r in v),defn=sum(bool(r['s']['d1']) for r in v),lossn=sum(bool(r['s']['l_ok']) for r in v),
          cov=sum(r['s']['cov'] is True for r in v),covna=sum(r['s']['cov'] is None for r in v),deaths=sum(r['t']['deaths'] for r in v),builders=sum(r['t']['builders'] for r in v),
          idle=med([r['t']['idle'] for r in v]),i1=med([r['t']['inc1'] for r in v]),i2=med([r['t']['inc2'] for r in v]),hashes=len(set(r['s']['hash'] for r in v)),
          metric=len(set((r['s']['loss'],bool(r['s']['d1']),r['t']['idle'],r['t']['inc1'],r['t']['inc2']) for r in v)),
          tw=sum(r['t']['towers330'] for r in v),ar=sum(r['t']['army330'] for r in v),
          refs=sum((r['t']['ref_counts'] for r in v),collections.Counter()),orders=collections.Counter(o for r in v for o in r['t']['ordered']))
        print(SH[p],{k:(dict(x) if isinstance(x,collections.Counter) else x) for k,x in res[p].items()})
    c,s_,d=res['aggressive_s5'],res['aggressive_s5_rxdd'],res['aggressive_s5_rxds']
    pr1=[a['t']['inc1']/b['t']['inc1'] for a,b in zip(cand,ctrl) if b['t']['inc1']]; pr2=[a['t']['inc2']/b['t']['inc2'] for a,b in zip(cand,ctrl) if b['t']['inc2']]
    rule=dict(a=d['both']>=6,b1=d['i1']/c['i1']>=0.9,b2=d['i2']/c['i2']>=0.9,c=d['cov']>=s_['cov'],d=(d['builders']<s_['builders']) if s_['builders']>0 else d['builders']==0)
    print('RULE',f,'a: cand both %d/8 ->%s'%(d['both'],rule['a']),'| b: wave1 %s/%s=%.3f (median of ratios %.3f) ->%s, wave2 %s/%s=%.3f (median of ratios %.3f) ->%s'%(d['i1'],c['i1'],d['i1']/c['i1'],med(pr1),rule['b1'],d['i2'],c['i2'],d['i2']/c['i2'],med(pr2),rule['b2']),'| c: coverage cand %d vs std %d ->%s'%(d['cov'],s_['cov'],rule['c']),'| d: builders cand %d vs std %d ->%s'%(d['builders'],s_['builders'],rule['d']))
    # paired differences cand vs std
    print('paired cand vs std: loss better/worse/equal',sum(a['s']['loss']<b['s']['loss'] for a,b in zip(cand,stdv)),sum(a['s']['loss']>b['s']['loss'] for a,b in zip(cand,stdv)),sum(a['s']['loss']==b['s']['loss'] for a,b in zip(cand,stdv)),
      '| identical final hash cand==std in',sum(a['s']['hash']==b['s']['hash'] for a,b in zip(cand,stdv)),'games')
    verdict[f]=rule
w=csv.writer(open(S+'/paired.csv','w',newline='')); w.writerows(rows)
print('\nALL RULE PASS',all(all(r.values()) for r in verdict.values()))

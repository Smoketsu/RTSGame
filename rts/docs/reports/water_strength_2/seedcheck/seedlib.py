# rts/docs/reports/water_strength_2/seedcheck/seedlib.py
# Helper of the P-013 options A and C re-measure; see README.md in this folder. Part of rts/docs/reports/water_strength_2.
import numpy as np, re, subprocess, sys
M=(1<<64)-1
def fnv(s):
    h=0xCBF29CE484222325
    for b in s.encode(): h=((h^b)*0x100000001B3)&M
    return h
def game_seed(base,mp,mu,g):
    x=base^fnv(mp+"/"+mu)^g
    z=(x+0x9E3779B97F4A7C15)&M
    z=((z^(z>>30))*0xBF58476D1CE4E5B9)&M
    z=((z^(z>>27))*0x94D049BB133111EB)&M
    return z^(z>>31)
def vec_seeds(bases,mp,mu,games):
    b=np.array(bases,dtype=np.uint64)[:,None]
    g=np.arange(games,dtype=np.uint64)[None,:]
    x=b^np.uint64(fnv(mp+"/"+mu))^g
    with np.errstate(over='ignore'):
        z=x+np.uint64(0x9E3779B97F4A7C15)
        z=(z^(z>>np.uint64(30)))*np.uint64(0xBF58476D1CE4E5B9)
        z=(z^(z>>np.uint64(27)))*np.uint64(0x94D049BB133111EB)
        z=z^(z>>np.uint64(31))
    return z.ravel()
RAID=["response_worker_raid_%s"%f for f in ("skai","water","earth","fire")]
FACS=("skai","water","earth","fire")
def cells():
    out=[("prototype_1v1",s) for s in RAID]
    for mp in ("prototype_1v1","greybox_1v1"):
        for a in FACS:
            for b in FACS: out.append((mp,"%s_vs_%s"%(a,b)))
    return out
def spent_bases(root):
    out=subprocess.run("grep -rniIE seed %s/rts/docs %s/rts/tools %s/rts/tests %s/rts/data/ai_eval.json"%(root,root,root,root),shell=True,capture_output=True,text=True).stdout
    nums=set(int(x) for x in re.findall(r"\b[0-9]{4,20}\b",out) if int(x)<(1<<64))
    nums|={6083519274027,4417268905531,5290317746113,20261128,20261219,20261223}
    return sorted(nums)

# rts/docs/reports/fire_fm/bars.py
# Throwaway analysis of sweep/fights.jsonl, sweep/hq_floor.jsonl and sweep_noscorch/fights.jsonl for bars FB-1 to FB-6 (fire_faction.md F-M). Run from this folder: python3 bars.py > bars_out.txt
import json

def load(folder):
    return [json.loads(l) for l in open(folder + '/fights.jsonl')]

def pair(recs, e, o, v):
    """Fights of e against o at army value v: list of (seat of e, margin = e left minus o left, result, reason, mismatch)."""
    res = []
    for r in recs:
        if r['army_value'] != v:
            continue
        for seat in (0, 1):
            if r['seat%d' % seat] == e and r['seat%d' % (1 - seat)] == o:
                le, lo = r['left%d' % seat], r['left%d' % (1 - seat)]
                res.append((seat, round(le - lo, 3), r['result'], r['reason'], r['mismatch']))
    return res

def mean(p):
    return round(sum(x[1] for x in p) / len(p), 3) if p else None

FIRE = ['fire.ember_slinger', 'fire.slagfist', 'fire.skyburner', 'fire.magma_mortar', 'fire.pyroclast']
recs = load('sweep')
print('--- FB-1 fire_ai_mix at 1500 (each row: seat, margin, result, reason, mismatch)')
fb1 = {}
for o in ('skai_ai_mix', 'water_ai_mix', 'earth_ai_mix'):
    p = pair(recs, 'fire_ai_mix', o, 1500)
    fb1[o] = mean(p)
    print(o, p, 'mean', fb1[o])
for v in (750, 1200):
    for o in ('skai_ai_mix', 'water_ai_mix', 'earth_ai_mix'):
        print('  (not a bar)', v, o, pair(recs, 'fire_ai_mix', o, v), 'mean', mean(pair(recs, 'fire_ai_mix', o, v)))
print('--- FB-2 slagfist vs shellback 1500'); p = pair(recs, 'fire.slagfist', 'water.shellback', 1500); print(p, 'mean', mean(p))
print('--- FB-3 skyburner vs roc_rider 1500'); p = pair(recs, 'fire.skyburner', 'skai.roc_rider', 1500); print(p, 'mean', mean(p))
print('--- FB-4 (cross-faction pairs at 1500, not mismatched; wins = mean margin > 0, loses < 0)')
for u in FIRE:
    others = sorted({r['seat%d' % s] for r in recs for s in (0, 1)} - {u})
    w, l = [], []
    for o in others:
        if o.startswith('fire') or o.endswith('_mix'):
            continue
        p = [x for x in pair(recs, u, o, 1500) if not x[4]]
        if not p:
            continue
        m = sum(x[1] for x in p) / len(p)
        (w if m > 0 else l).append((o, round(m, 2)))
    print(u, 'WINS', len(w), 'LOSES', len(l), 'first win', w[:1], 'first loss', l[:1])
print('--- FB-5 rooted-HQ trials (seconds to kill, 20 ticks per second; None = HQ survived)')
h = [json.loads(l) for l in open('sweep/hq_floor.jsonl')]
rows = []
for r in h:
    if r['hq_state'] == 'rooted':
        t = r['ttk_ticks'] / 20.0 if r['death_tick'] >= 0 else None
        rows.append((r['attacker_faction'], r['unit'], r['count'], r['defender_hq'], t))
for x in rows:
    if x[0] == 'fire' or x[3] in ('fire.caldera',):
        print(x)
print('all defenders:', sorted({x[3] for x in rows}))
print('--- FB-6 scorch effect')
ns = load('sweep_noscorch')
tot = []
for o in ('skai_ai_mix', 'water_ai_mix', 'earth_ai_mix'):
    a = mean(pair(recs, 'fire_ai_mix', o, 1500)); b = mean(pair(ns, 'fire_ai_mix', o, 1500))
    print(o, 'shipped', a, 'scorch_units empty', b, 'diff', round(a - b, 3)); tot.append(a - b)
print('mean of three differences', round(sum(tot) / 3, 3))
print('--- FB-5 second clause: attackers under 15 s on the rooted Caldera, and the same attacker on the rooted Great Aerie')
tt = {(x[1], x[2], x[3]): x[4] for x in rows}
for (u, c, d), t in sorted(tt.items()):
    if d == 'fire.caldera' and (t is None or t < 15.0):
        print(u, c, 'Caldera', t, 'Great Aerie', tt.get((u, c, 'skai.great_aerie')), 'Grand Shell', tt.get((u, c, 'water.grand_shell')), 'Titan', tt.get((u, c, 'earth.titan')))

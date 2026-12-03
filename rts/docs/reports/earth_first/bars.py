# rts/docs/reports/earth_first/bars.py
# Throwaway analysis of sweep/fights.jsonl and sweep/hq_floor.jsonl for bars EB-1 to EB-6 (earth_faction.md E-M). Run from this folder: python3 bars.py
import json
recs = [json.loads(l) for l in open('sweep/fights.jsonl')]


def pair(e, o, v):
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


def show(e, o, v):
    p = pair(e, o, v)
    m = sum(x[1] for x in p) / len(p) if p else None
    print(e, 'vs', o, v, p, 'mean', None if m is None else round(m, 3))


show('earth.lancer', 'skai.roc_rider', 1500)
show('earth.bruiser', 'water.grasper', 1500)
show('earth.sentinel', 'water.grasper', 1500)
show('water.grasper', 'earth.sentinel', 1500)
for u in ['earth.sentinel', 'earth.bruiser', 'earth.lancer', 'earth.guardian', 'earth.siege_beast']:
    wins, loss = set(), set()
    for r in recs:
        if r['army_value'] != 1500 or r['mismatch']:
            continue
        for seat in (0, 1):
            me, o = r['seat%d' % seat], r['seat%d' % (1 - seat)]
            if me != u or o.startswith('earth'):
                continue
            le, lo = r['left%d' % seat], r['left%d' % (1 - seat)]
            if le > lo:
                wins.add(o)
            elif lo > le:
                loss.add(o)
    print(u, 'wins', sorted(wins), 'loses', sorted(loss))
for v in (1500, 1200, 750):
    for o in ('skai_ai_mix', 'water_ai_mix'):
        show('earth_ai_mix', o, v)

# EB-4: per Earth unit, cross-faction unit pairs at 1500 (not mismatched): mean margin over both seats; wins = mean > 0, loses = mean < 0.
print('--- EB-4')
for u in ['earth.sentinel', 'earth.bruiser', 'earth.lancer', 'earth.guardian', 'earth.siege_beast']:
    others = sorted({r['seat%d' % s] for r in recs for s in (0, 1)} - {u})
    w, l = [], []
    for o in others:
        if o.startswith('earth') or o.endswith('_mix'):
            continue
        p = [x for x in pair(u, o, 1500) if not x[4]]
        if not p:
            continue
        m = sum(x[1] for x in p) / len(p)
        (w if m > 0 else l).append((o, round(m, 2)))
    print(u, 'WINS', len(w), 'LOSES', len(l), 'first win', w[:1], 'first loss', l[:1])
# EB-6: seconds to kill (20 ticks per second) per rooted-HQ trial; None when the HQ survived.
print('--- EB-6')
h = [json.loads(l) for l in open('sweep/hq_floor.jsonl')]
for r in h:
    if r['hq_state'] == 'rooted':
        print(r['attacker_faction'], r['unit'], r['count'], r['defender_hq'], r['ttk_ticks'] / 20.0 if r['death_tick'] >= 0 else None)

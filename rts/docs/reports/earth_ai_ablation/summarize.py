# rts/docs/reports/earth_ai_ablation/summarize.py
# Throwaway: one summary row per balance.jsonl (Earth slots only) for the Earth AI ablation (P-011): wins, army supply at 180/300/450 s, Guardians, raises, workers lost, spend, bank, by opening.
# Usage: python3 summarize.py <label>=<path/to/balance.jsonl> ...   (optional --first N: only games 0..N-1, for paired cuts of a longer run)
import json, math, statistics as st, sys
from collections import defaultdict

def wilson(w, n, z=1.96):
    p = w / n; d = 1 + z * z / n; c = (p + z * z / (2 * n)) / d
    h = z * math.sqrt(p * (1 - p) / n + z * z / (4 * n * n)) / d
    return '%.0f-%.0f' % (100 * (c - h), 100 * (c + h))

def rows(path, first):
    out = []
    for l in open(path):
        g = json.loads(l)
        if 'matchup' not in g or g['game'] >= first:
            continue
        s = 0 if g['slot0'] == 'earth' else 1
        e = g['summary%d' % s]
        out.append(dict(game=g['game'], won=g['result'] == 'slot%d' % s, opening=g.get('opening%d' % s, '-'), army=e['army_supply'],
                        guard=e['trained'].get('earth.guardian', 0), raise_=e['mechanics'].get('raise_ground', 0), wl=e['worker_losses'],
                        spire=e['completed'].get('earth.gravity_spire', 0), vault=e['completed'].get('earth.resonance_vault', 0),
                        research=sum(e['spent']['research']), army_c=e['spent']['army'][0], army_r=e['spent']['army'][1],
                        struct=sum(e['spent']['structure']), static=sum(e['spent']['static_defence']), bank=e['bank_mean'],
                        plans=e['first_tick'].get('earth.guardian_plans'), g1=e['first_tick'].get('earth.guardian'), end=g['end_tick'], hash=g['state_hash'], prod=e['producers'][1]))
    return out

first = 10 ** 9
args = sys.argv[1:]
if args and args[0] == '--first':
    first = int(args[1]); args = args[2:]
med = lambda xs: st.median(xs) if xs else None
print('%-10s %5s %8s %7s %16s %6s %6s %6s %6s %6s %7s %7s %6s %6s' % ('variant', 'n', 'wins', 'wilson', 'army180/300/450', 'guard', 'raise', 'wl_med', 'spire', 'resrch', 'armyC', 'armyR', 'bank', 'endtk'))
for a in args:
    label, path = a.split('=', 1)
    r = rows(path, first)
    n = len(r); w = sum(x['won'] for x in r)
    army = [med([x['army'][i] for x in r if x['army'][i] is not None]) for i in range(3)]
    print('%-10s %5d %8s %7s %16s %6.2f %6.2f %6.1f %6.2f %6.0f %7.0f %7.0f %6.0f %6.0f' % (label, n, '%d/%d' % (w, n), wilson(w, n), '/'.join(str(v) for v in army),
          st.mean(x['guard'] for x in r), st.mean(x['raise_'] for x in r), med([x['wl'] for x in r]), st.mean(x['spire'] for x in r),
          st.mean(x['research'] for x in r), st.mean(x['army_c'] for x in r), st.mean(x['army_r'] for x in r), st.mean(x['bank'] for x in r), med([x['end'] for x in r])))
    by = defaultdict(list)
    for x in r:
        by[x['opening']].append(x)
    print('           Forge Rings (producers) at 300 s mean %.2f' % st.mean(x['prod'] for x in r if x['prod'] is not None))
    print('           by opening: ' + '; '.join('%s %d/%d army450 %s' % (o, sum(x['won'] for x in v), len(v), med([x['army'][2] for x in v if x['army'][2] is not None])) for o, v in sorted(by.items())))
    pl = [x['plans'] for x in r if x['plans']]; g1 = [x['g1'] for x in r if x['g1']]
    if pl:
        print('           guardian_plans first tick median %s (n %d); first Guardian median %s (n %d)' % (med(pl), len(pl), med(g1), len(g1)))

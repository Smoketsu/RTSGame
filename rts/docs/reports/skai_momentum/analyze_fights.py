# rts/docs/reports/skai_momentum/analyze_fights.py
# Reads fights/<variant>_<off|on>/fights.jsonl and prints margins (non-Skai value left minus Skai value left, mean of both
# seats; positive = non-Skai wins) for the AI mixes at 750/1200/1500 and the main single-unit pairs at 1500, plus the mean
# over all cross-faction Skai fights at 1500 and winner flips against shipped. Usage: python3 analyze_fights.py <dir>
import json, sys, os
D = sys.argv[1]
VARS = ['shipped', 'D', 'D2', 'S', 'DS']
def load(v, k):
    p = f'{D}/fights/{v}_{k}/fights.jsonl'
    if not os.path.exists(p): return None
    return {r['fight']: r for r in map(json.loads, open(p))}
def fac(side): return side.split('.')[0] if '.' in side else side.split('_')[0]
def margin(recs, val, other, skai):
    a = recs.get(f'flat/{val}/{other}/{skai}'); b = recs.get(f'flat/{val}/{skai}/{other}')
    if not a or not b: return None
    return ((a['left0'] - a['left1']) + (b['left1'] - b['left0'])) / 2
def winner(m): return 0 if abs(m) < 1e-9 else (1 if m > 0 else -1)
R = {(v, k): load(v, k) for v in VARS for k in ('off', 'on')}
avail = [v for v in VARS if R[(v, 'off')] and R[(v, 'on')]]
print('variants:', avail)
print('\n## AI mixes against skai_ai_mix (margin off / on)')
print('| Value | Mix | ' + ' | '.join(avail) + ' |')
for val in (750, 1200, 1500):
    for mix in ('earth_ai_mix', 'fire_ai_mix', 'water_ai_mix'):
        cells = [f"{margin(R[(v,'off')], val, mix, 'skai_ai_mix'):+.3f} / {margin(R[(v,'on')], val, mix, 'skai_ai_mix'):+.3f}" for v in avail]
        print(f'| {val} | {mix} | ' + ' | '.join(cells) + ' |')
PAIRS = [(s, o) for s in ('skai.windrunner', 'skai.talon_archer') for o in ('earth.bruiser', 'earth.lancer', 'earth.sentinel', 'fire.slagfist', 'fire.skyburner', 'fire.ember_slinger', 'water.grasper', 'water.shellback', 'water.ink_lobber')]
PAIRS += [('skai.roc_rider', o) for o in ('earth.lancer', 'fire.skyburner', 'fire.ember_slinger', 'water.spoutling')]
print('\n## Single-unit pairs at 1500 (margin off / on, non-Skai view)')
print('| Skai unit | Other | ' + ' | '.join(avail) + ' |')
for s, o in PAIRS:
    cells = []
    for v in avail:
        a, b = margin(R[(v, 'off')], 1500, o, s), margin(R[(v, 'on')], 1500, o, s)
        cells.append('n/a' if a is None else f'{a:+.3f} / {b:+.3f}')
    print(f'| {s} | {o} | ' + ' | '.join(cells) + ' |')
print('\n## All cross-faction fights with a Skai side at 1500 (both seats): mean Skai margin and winner flips against shipped')
for k in ('off', 'on'):
    base = R[('shipped', k)]
    keys = [f for f, r in base.items() if r['army_value'] == 1500 and r['case'] == 'flat' and (fac(r['seat0']) == 'skai') != (fac(r['seat1']) == 'skai')]
    for v in avail:
        rv = R[(v, k)]
        def sk(r):  # Skai left minus other left
            return (r['left0'] - r['left1']) if fac(r['seat0']) == 'skai' else (r['left1'] - r['left0'])
        mean = sum(sk(rv[f]) for f in keys) / len(keys)
        diff = sum(1 for f in keys if rv[f]['state_hash'] != base[f]['state_hash'])
        fl_for = sum(1 for f in keys if winner(sk(base[f])) <= 0 < winner(sk(rv[f])))
        fl_against = sum(1 for f in keys if winner(sk(base[f])) >= 0 > winner(sk(rv[f])))
        skwins = sum(1 for f in keys if sk(rv[f]) > 0)
        print(f'kite {k} {v}: fights {len(keys)}, Skai mean margin {mean:+.4f}, Skai wins {skwins}, records changed {diff}, flips to Skai {fl_for}, flips away from Skai {fl_against}')

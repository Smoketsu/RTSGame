# rts/docs/reports/p012_remeasure/analyze_p012.py
# Analysis of the P-012 option A re-measure: reads the --balance records of the shipped-data run ("on") and the dousing-off control ("off") from a scratch folder, plus the traced rejection records, and prints the tables of README.md. Usage: python3 analyze_p012.py <scratch folder>. Folder layout: <scratch>/on/<cell>/balance.jsonl, <scratch>/off/<cell>/balance.jsonl, <scratch>/rej_on_fire_vs_water.jsonl. Prints to stdout.
import json, math, statistics as st, sys
from collections import Counter

# Scratch folder holding the records. Unit: path.
S = sys.argv[1]

def wilson(w, n, z=1.96):
    """95 percent Wilson interval of w wins in n games, in percent. w: 0..n; n: 1 or more."""
    p = w / n; d = 1 + z * z / n
    c = (p + z * z / (2 * n)) / d
    h = z * math.sqrt(p * (1 - p) / n + z * z / (4 * n * n)) / d
    return round(100 * (c - h), 1), round(100 * (c + h), 1)

def sign_p(a, b):
    """Two-sided exact sign test p for a flips one way and b the other. a, b: 0 or more."""
    n = a + b
    if n == 0:
        return 1.0
    k = min(a, b)
    return min(1.0, 2 * sum(math.comb(n, i) for i in range(k + 1)) / 2 ** n)

def load(tag, cell):
    """Records of one cell keyed by game index. tag: on or off."""
    rows = [json.loads(l) for l in open('%s/%s/%s/balance.jsonl' % (S, tag, cell))]
    return {g['game']: g for g in rows if 'matchup' in g}

def fire_win(g):
    """True when the Fire slot won. g: one record of fire_vs_water."""
    return g['result'] == 'slot%d' % (0 if g['slot0'] == 'fire' else 1)

def fire_slot(g):
    """Slot index (0 or 1) of Fire in a fire_vs_water record."""
    return 0 if g['slot0'] == 'fire' else 1

def med(xs):
    xs = [x for x in xs if x is not None]
    return st.median(xs) if xs else None

# ---- fire_vs_water, shipped data
on = load('on', 'fire_vs_water'); off = load('off', 'fire_vs_water')
n = len(on)
w = sum(fire_win(g) for g in on.values())
print('fire_vs_water shipped: games', n, 'Fire wins', w, 'Wilson', wilson(w, n), 'Water wins', n - w, 'undecided', sum(1 for g in on.values() if g['result'] not in ('slot0', 'slot1')))
print('median end tick', med([g['end_tick'] for g in on.values()]))
dous = [g['summary%d' % fire_slot(g)]['mechanics'].get('burnout_doused', 0) for g in on.values()]
casts = [g['summary%d' % fire_slot(g)]['mechanics'].get('burnout', 0) for g in on.values()]
print('burnout_doused per Fire slot-game: mean %.2f median %s min %d max %d; games with >=1: %d of %d (bar 3: >=54)' % (st.mean(dous), med(dous), min(dous), max(dous), sum(1 for d in dous if d > 0), n))
print('Burnout casts per Fire slot-game: mean %.1f median %s min %d; use share %.3f' % (st.mean(casts), med(casts), min(casts), sum(1 for c in casts if c > 0) / n))
print('doused per cast (sum): %.3f' % (sum(dous) / sum(casts)))
print('doused events on the Water slot (should be 0):', sum(g['summary%d' % (1 - fire_slot(g))]['mechanics'].get('burnout_doused', 0) for g in on.values()))
for tag, d in (('on', on), ('off', off)):
    wa = [g['summary%d' % (1 - fire_slot(g))]['army_supply'][2] for g in d.values()]
    fa = [g['summary%d' % fire_slot(g)]['army_supply'][2] for g in d.values()]
    print(tag, 'army supply at 450 s (median): Water', med(wa), 'Fire', med(fa))
print('Fire wins by opening (shipped / dousing off):')
for tag, d in (('on', on), ('off', off)):
    c = Counter(); cw = Counter()
    for g in d.values():
        o = g['opening%d' % fire_slot(g)]; c[o] += 1; cw[o] += fire_win(g)
    print(' ', tag, {k: '%d of %d' % (cw[k], c[k]) for k in sorted(c)})
try:
    rej = [json.loads(l) for l in open(S + '/rej_on_fire_vs_water.jsonl')]
    tot = [Counter(), Counter()]; mism = 0
    for r in rej:
        g = on[r['game']]
        for slot_of_trace, txt in enumerate(r['rejected']):
            who = 'Fire' if slot_of_trace == fire_slot(g) else 'Water'
            for part in txt.split(','):
                part = part.strip()
                if part in ('-', ''):
                    continue
                k, _, v = part.rpartition(':'); tot[0 if who == 'Fire' else 1][k] += int(v)
        # trace winner against the record
        if r['outcome'] and ('slot %d' % (0 if fire_win(g) == (fire_slot(g) == 0) else 1)) not in r['outcome'][0]:
            mism += 1
    print('rejected commands, Fire:', dict(tot[0]), ' Water:', dict(tot[1]), ' trace winner mismatches vs record:', mism, 'of', len(rej))
except FileNotFoundError:
    print('rejections: file missing')

# ---- paired control
print('\nPaired, fire_vs_water, shipped against dousing off')
to_water = to_fire = 0
for k in sorted(on):
    a, b = fire_win(on[k]), fire_win(off[k])
    if a and not b: to_fire += 1
    if b and not a: to_water += 1
w0 = sum(fire_win(g) for g in off.values())
print('Fire wins off', w0, 'Wilson', wilson(w0, n), '| shipped', w)
print('games Fire won only with dousing off (douse flips Fire->Water):', to_water, '; Fire won only with dousing on:', to_fire, '; sign p', round(sign_p(to_water, to_fire), 4))
print('identical result in', sum(1 for k in on if on[k]['result'] == off[k]['result']), 'of', n, '; identical end tick', sum(1 for k in on if on[k]['end_tick'] == off[k]['end_tick']), '; identical play signature', sum(1 for k in on if on[k]['play_signature'] == off[k]['play_signature']))
print('median end tick off', med([g['end_tick'] for g in off.values()]), '; Burnout casts median off', med([g['summary%d' % fire_slot(g)]['mechanics'].get('burnout', 0) for g in off.values()]), '; doused in off run', sum(g['summary%d' % fire_slot(g)]['mechanics'].get('burnout_doused', 0) for g in off.values()))
print('content digests on/off:', {g['content_digest'] for g in on.values()}, {g['content_digest'] for g in off.values()})

# ---- collateral cells
print('\nCollateral, shipped against dousing off')
for cell in ('fire_vs_skai', 'earth_vs_fire', 'fire_vs_fire'):
    a = load('on', cell); b = load('off', cell)
    diff = [k for k in sorted(a) if (a[k]['result'], a[k]['end_tick'], a[k]['play_signature']) != (b[k]['result'], b[k]['end_tick'], b[k]['play_signature'])]
    hd = sum(1 for k in a if a[k]['state_hash'] != b[k]['state_hash'])
    ds = sum(g[s]['mechanics'].get('burnout_doused', 0) for g in a.values() for s in ('summary0', 'summary1'))
    print(cell, 'games', len(a), 'differing (result, end tick, play signature):', diff, '; state hashes differing', hd, '; doused events (shipped)', ds, '; first-named wins', sum(1 for g in a.values() if g['result'] == 'slot%d' % (0 if g['slot0'] == cell.split('_vs_')[0] else 1)) if cell.split('_vs_')[0] != cell.split('_vs_')[1] else sum(1 for g in a.values() if g['result'] == 'slot0'))
